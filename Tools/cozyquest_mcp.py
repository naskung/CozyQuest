#!/usr/bin/env python3
"""CozyQuest MCP server: lets an AI assistant look at and play the running game.

It speaks the Model Context Protocol over stdio (JSON-RPC, a message a line) and passes each tool call to the game's
bridge (Assets/CozyQuest/Scripts/Bridge/GameBridge.cs), which listens on 127.0.0.1:47777 while the game runs in the
Unity editor or a development build. Standard library only; Python 3.8 or newer.

Registered for Claude Code in .mcp.json at the project's root. Environment:
  COZYQUEST_PORT  the bridge's port (47777)
  COZYQUEST_ROOT  the Unity project (the folder above this one)
"""
import base64
import json
import os
import socket
import subprocess
import sys
import time

PORT = int(os.environ.get("COZYQUEST_PORT") or 47777)
ROOT = os.environ.get("COZYQUEST_ROOT") or os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
PROTOCOLS = ("2025-06-18", "2025-03-26", "2024-11-05")
SERVER = {"name": "cozyquest", "title": "CozyQuest game", "version": "1.0.0"}
INSTRUCTIONS = (
    "Plays CozyQuest (Willowmere), a cozy farming and exploring game, through its running copy in Unity. "
    "Start with game_status; if the game is not running, start_game (Unity must be the window in front to notice) "
    "or ask the user to press Play. Positions are metres: x east, z north; the village's middle is (0, 0). "
    "look_around lists what is near with ids; walk_to an id or a point, then interact (the {Use} key: pick berries, "
    "drink, open doors, pick up) or select_tool and use_tool (axe on trees, pickaxe on rocks, hoe, seeds, can…). "
    "Keep the wanderer fed, watered and rested: get_state shows health, food, water, rest and mood; eat from the bag. "
    "screenshot shows the game. Tools named debug_* change the game for testing, not play."
)

POINT = {
    "id": {"type": "integer", "description": "A thing's id from look_around."},
    "x": {"type": "number", "description": "Metres east of the village's middle."},
    "z": {"type": "number", "description": "Metres north of the village's middle."},
}


def tool(name, description, properties=None, required=None, cmd=None, read_only=False, title=None):
    schema = {"type": "object", "properties": properties or {}}
    if required:
        schema["required"] = required
    entry = {"name": name, "title": title or name.replace("_", " ").capitalize(), "description": description, "inputSchema": schema}
    entry["annotations"] = {"readOnlyHint": read_only, "openWorldHint": False}
    return entry, cmd


TOOLS = [
    tool("game_status", "Whether CozyQuest is running with its game bridge, and which scene and language.", cmd="hello", read_only=True),
    tool("start_game", "Asks the open Unity editor to play the village (SampleScene) and waits for the game. Unity only notices "
         "while it is the window in front; bring_to_front brings it there (only when the user is not using the computer).",
         {"wait_seconds": {"type": "number", "description": "How long to wait for the game (default 60)."},
          "bring_to_front": {"type": "boolean", "description": "Bring Unity to the front first (macOS). Default false."}}),
    tool("stop_game", "Asks the Unity editor to stop playing.", {}),
    tool("get_state", "The wanderer now: position, facing, tool in hand, health/food/water/rest and mood, buffs, date and "
         "time, coins, bag, what {Use} would use, and the last message.", cmd="state", read_only=True),
    tool("get_inventory", "The bag (each item's key, name, count, price and what eating it gives), the quick slots and the "
         "tools stowed in the backpack.", cmd="inventory", read_only=True),
    tool("look_around", "Things near the wanderer, nearest first: trees, rocks, berry bushes, things on the ground, water, "
         "plots, furniture, anything usable and monsters (their kind, level and health), each with an id, position, distance, "
         "direction and what {Use} would do.",
         {"radius": {"type": "number", "description": "Metres (default 12, at most 40)."},
          "kind": {"type": "string", "enum": ["tree", "rock", "berry_bush", "ground_item", "water", "well", "plot", "furniture", "usable", "monster"],
                   "description": "Only this kind."},
          "limit": {"type": "integer", "description": "At most this many (default 30)."}}, cmd="nearby", read_only=True),
    tool("get_messages", "What the game has told the wanderer (the line above the hotbar), oldest first.",
         {"since": {"type": "integer", "description": "Only messages after this index (from the last call's 'last')."}},
         cmd="messages", read_only=True),
    tool("walk_to", "Walks the wanderer to a thing (id) or a point (x, z) with its own legs, stepping round what is in the "
         "way. Returns whether it arrived.",
         dict(POINT, run={"type": "boolean", "description": "Run instead of walk."},
              within={"type": "number", "description": "Stop this close, metres (default 1.3 to a thing, 0.4 to a point)."},
              timeout={"type": "number", "description": "Give up after this many seconds (default 40)."}), cmd="walk_to"),
    tool("face", "Turns the wanderer to face a thing (id) or a point (x, z).", dict(POINT), cmd="face"),
    tool("select_tool", "Takes a tool in hand: Hoe, Axe, Seeds, Sickle, WateringCan, Fertiliser, FishingRod, Hammer, Pickaxe, "
         "Shovel, BugNet, Lantern, or 'none'; or a quick slot 1-10 (0 = empty hands).",
         {"tool": {"type": "string"}, "slot": {"type": "integer"}}, cmd="select_tool"),
    tool("use_tool", "Uses the tool in hand on what is in front (the tool key): chop, break rock, till, sow, water, cut grass. "
         "Aim at a thing (id) or point (x, z) first; repeat with times (a tree takes 3 blows).",
         dict(POINT, times={"type": "integer", "description": "How many times (default 1)."}), cmd="use_tool"),
    tool("interact", "Uses what is in reach, like the {Use} key: pick a berry bush, drink water, open a door, pick up a thing, "
         "sow or pick a raised bed, use furniture. Give an id to choose (it must be within about 2.5 m).",
         {"id": POINT["id"]}, cmd="interact"),
    tool("eat", "Eats or drinks something from the bag by its key or name (e.g. 'bilberry', 'carrot', 'goods.soup'). "
         "Crops are eaten raw.", {"item": {"type": "string"}}, required=["item"], cmd="eat"),
    tool("sleep", "Sleeps until six in the morning (rest fills; the game saves itself).", cmd="sleep"),
    tool("save_game", "Saves the game to a slot (1-3).", {"slot": {"type": "integer"}}, cmd="save"),
    tool("screenshot", "A picture of the game as it is on screen now.",
         {"width": {"type": "integer", "description": "Pixels across (default 960)."},
          "hide_hud": {"type": "boolean", "description": "Without the HUD."}}, cmd="screenshot", read_only=True),
    tool("debug_set_time", "For testing: sets the date and time.",
         {"day": {"type": "integer"}, "season": {"type": "string", "enum": ["spring", "summer", "autumn", "winter"]},
          "year": {"type": "integer"}, "hour": {"type": "number"}}, cmd="set_time"),
    tool("debug_skip_time", "For testing: lets village minutes pass at once (crops grow, bars run down).",
         {"minutes": {"type": "number"}}, required=["minutes"], cmd="skip_time"),
    tool("debug_set_vitals", "For testing: sets health, food, water and rest (0-100).",
         {"health": {"type": "number"}, "food": {"type": "number"}, "water": {"type": "number"}, "rest": {"type": "number"}},
         cmd="set_vitals"),
    tool("debug_teleport", "For testing: puts the wanderer at a point (x, z) or next to a thing (id) at once.",
         dict(POINT, y={"type": "number"}), cmd="teleport"),
    tool("debug_spawn_monster", "For testing: brings one of the wide lands' 150 kinds of monster in a few metres in front of "
         "the wanderer: a kind's id ('big_orc.plain', 'fly_ghost.shadow'), a body's ('blob_green'), or none for any.",
         {"kind": {"type": "string"}, "distance": {"type": "number", "description": "Metres in front (default 5)."}}, cmd="spawn_monster"),
    tool("camera", "The high isometric camera: its zoom (half the view's height in metres; the mouse wheel's range, wider with "
         "the hammer in hand) and angle. Give zoom to set it at once, e.g. 24 for a wide screenshot, 13 for play's usual view.",
         {"zoom": {"type": "number"}}, cmd="camera"),
]
COMMANDS = {entry["name"]: cmd for entry, cmd in TOOLS}


class NotRunning(Exception):
    pass


def ask(cmd, args=None, timeout=250.0):
    """One request to the game's bridge; returns its result or raises."""
    try:
        conn = socket.create_connection(("127.0.0.1", PORT), timeout=3.0)
    except OSError:
        raise NotRunning("CozyQuest is not running (nothing on 127.0.0.1:%d). Open the project in Unity and press Play, "
                         "or call start_game." % PORT)
    with conn:
        conn.settimeout(timeout)
        request = {"id": int(time.time() * 1000) % 1000000, "cmd": cmd, "args": args or {}}
        conn.sendall((json.dumps(request, ensure_ascii=False) + "\n").encode("utf-8"))
        data = b""
        while not data.endswith(b"\n"):
            chunk = conn.recv(65536)
            if not chunk:
                raise NotRunning("The game closed the connection (it stopped playing?).")
            data += chunk
    answer = json.loads(data.decode("utf-8"))
    if not answer.get("ok"):
        raise RuntimeError(answer.get("error") or "The game refused.")
    return answer.get("result")


def text(value, error=False):
    body = value if isinstance(value, str) else json.dumps(value, ensure_ascii=False, indent=1)
    return {"content": [{"type": "text", "text": body}], "isError": error}


def unity_in_front():
    try:
        subprocess.run(["osascript", "-e", 'tell application "System Events" to set frontmost of (first process whose name is "Finder") to true'],
                       check=False, capture_output=True, timeout=5)
        subprocess.run(["osascript", "-e", 'tell application "System Events" to set frontmost of (first process whose name is "Unity") to true'],
                       check=False, capture_output=True, timeout=5)
        return True
    except (OSError, subprocess.SubprocessError):
        return False


def touch(name):
    path = os.path.join(ROOT, "Library", name)
    os.makedirs(os.path.dirname(path), exist_ok=True)
    open(path, "a").close()
    return path


def bridge_off():
    return os.path.exists(os.path.join(ROOT, "Library", "CozyQuestBridge.off"))


def start_game(args):
    try:
        return text({"already_running": True, "game": ask("hello")})
    except NotRunning:
        pass
    if bridge_off():
        return text("The game bridge is switched off in this Unity project (menu CozyQuest → Game bridge for AI (MCP)). "
                    "Ask the user to switch it on.", error=True)
    touch("CozyQuestPlay.request")
    if args.get("bring_to_front"):
        unity_in_front()
    wait = float(args.get("wait_seconds") or 60)
    deadline = time.time() + wait
    while time.time() < deadline:
        time.sleep(1.0)
        try:
            return text({"started": True, "game": ask("hello")})
        except (NotRunning, RuntimeError):
            continue
    return text("Asked Unity to play (Library/CozyQuestPlay.request), but the game did not start within %d s. Unity only "
                "notices while it is the window in front: ask the user to click Unity or press Play, or call start_game "
                "with bring_to_front." % wait, error=True)


def stop_game(args):
    touch("CozyQuestStop.request")
    deadline = time.time() + 30
    while time.time() < deadline:
        time.sleep(1.0)
        try:
            ask("hello", timeout=5)
        except (NotRunning, RuntimeError, OSError):
            return text({"stopped": True})
    return text("Asked Unity to stop (Library/CozyQuestStop.request); it is still playing. Unity notices while it is in front.", error=True)


def call(name, args):
    args = {k: v for k, v in (args or {}).items() if v is not None}
    if name == "start_game":
        return start_game(args)
    if name == "stop_game":
        return stop_game(args)
    if name not in COMMANDS:
        return text("There is no tool %r." % name, error=True)
    try:
        result = ask(COMMANDS[name], args)
    except NotRunning as e:
        return text(str(e) + (" The game bridge is also switched off in Unity (CozyQuest → Game bridge for AI (MCP))." if bridge_off() else ""), error=True)
    except (RuntimeError, OSError, ValueError) as e:
        return text(str(e), error=True)
    if name == "screenshot" and isinstance(result, dict) and result.get("data"):
        folder = os.path.join(ROOT, "Library", "CozyQuestMcp")
        os.makedirs(folder, exist_ok=True)
        path = os.path.join(folder, "screenshot.jpg")
        with open(path, "wb") as f:
            f.write(base64.b64decode(result["data"]))
        return {"content": [{"type": "image", "data": result["data"], "mimeType": result.get("mime", "image/jpeg")},
                            {"type": "text", "text": "%dx%d, saved to %s" % (result.get("width", 0), result.get("height", 0), path)}],
                "isError": False}
    return text(result)


def handle(message):
    method, mid = message.get("method"), message.get("id")
    params = message.get("params") or {}
    if method is None or (mid is None and method.startswith("notifications/")):
        return None
    try:
        if method == "initialize":
            wanted = params.get("protocolVersion")
            result = {"protocolVersion": wanted if wanted in PROTOCOLS else PROTOCOLS[0],
                      "capabilities": {"tools": {"listChanged": False}}, "serverInfo": SERVER, "instructions": INSTRUCTIONS}
        elif method == "ping":
            result = {}
        elif method == "tools/list":
            result = {"tools": [entry for entry, _ in TOOLS]}
        elif method == "tools/call":
            result = call(params.get("name"), params.get("arguments"))
        elif method == "resources/list":
            result = {"resources": []}
        elif method == "prompts/list":
            result = {"prompts": []}
        else:
            return {"jsonrpc": "2.0", "id": mid, "error": {"code": -32601, "message": "No method " + str(method)}}
    except Exception as e:  # A broken call must not take the server down.
        return {"jsonrpc": "2.0", "id": mid, "error": {"code": -32603, "message": "%s: %s" % (type(e).__name__, e)}}
    return {"jsonrpc": "2.0", "id": mid, "result": result}


def main():
    try:
        sys.stdin.reconfigure(encoding="utf-8")
        sys.stdout.reconfigure(encoding="utf-8")
    except AttributeError:
        pass
    for line in sys.stdin:
        line = line.strip()
        if not line:
            continue
        try:
            message = json.loads(line)
        except ValueError:
            out = {"jsonrpc": "2.0", "id": None, "error": {"code": -32700, "message": "Not JSON"}}
        else:
            if isinstance(message, list):
                out = [r for r in (handle(m) for m in message) if r is not None] or None
            else:
                out = handle(message)
        if out is not None:
            sys.stdout.write(json.dumps(out, ensure_ascii=False) + "\n")
            sys.stdout.flush()


if __name__ == "__main__":
    main()
