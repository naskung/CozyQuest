#!/usr/bin/env python3
"""Films the running game through its bridge (127.0.0.1:47777), to show a behaviour in motion.

    python3 Tools/film_game.py ask <cmd> ['{json args}']          one bridge command, the reply printed (no image data)
    python3 Tools/film_game.py record <folder> <seconds> [fps] [width]
                                                                 screenshots without the HUD into folder/f0000.jpg…
    python3 Tools/film_game.py webp <out.webp> <folder>[:caption] …  the folders' frames one after another as an animated
                                                                 WebP (plays in Chrome and VS Code), a caption bar on each

Between takes move the clock with `ask skip_time '{"minutes":10}'` (over 20 village minutes at once snaps the townsfolk to
where the hour puts them), and set `ask camera '{"zoom":6.5}'` again before each (a mouse wheel over Unity changes it).
Captions use the game's own Thai-capable font. Talks to the game the way the MCP server does (cozyquest_mcp.ask).
"""
import base64, json, os, sys, time

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from cozyquest_mcp import ask, ROOT  # noqa: E402

FONTS = os.path.join(ROOT, "Assets", "CozyQuest", "Imported", "Fonts")


def record(folder, seconds, fps=3.0, width=720):
    os.makedirs(folder, exist_ok=True)
    k = len([f for f in os.listdir(folder) if f.endswith(".jpg")])
    start = time.time()
    while time.time() - start < seconds:
        t = time.time()
        shot = ask("screenshot", {"width": width, "hide_hud": True})
        if shot.get("data"):
            with open(os.path.join(folder, "f%04d.jpg" % k), "wb") as f:
                f.write(base64.b64decode(shot["data"]))
            k += 1
        time.sleep(max(0.0, 1.0 / fps - (time.time() - t)))
    return k


def webp(out, takes, size=(640, 400), frame_ms=200):
    from PIL import Image, ImageDraw, ImageFont
    font = ImageFont.truetype(os.path.join(FONTS, "Mitr-SemiBold.ttf"), 20)
    frames = []
    for take in takes:
        folder, _, caption = take.partition(":")
        for name in sorted(f for f in os.listdir(folder) if f.endswith(".jpg")):
            im = Image.open(os.path.join(folder, name)).resize(size, Image.LANCZOS).convert("RGBA")
            if caption:
                bar = Image.new("RGBA", im.size, (0, 0, 0, 0))
                draw = ImageDraw.Draw(bar)
                draw.rectangle((0, size[1] - 40, size[0], size[1]), fill=(40, 28, 18, 175))
                draw.text((14, size[1] - 34), caption, font=font, fill=(255, 240, 210, 255))
                im = Image.alpha_composite(im, bar)
            frames.append(im.convert("RGB"))
    frames[0].save(out, save_all=True, append_images=frames[1:], duration=frame_ms, loop=0, quality=72, method=4)
    return len(frames)


if __name__ == "__main__":
    if len(sys.argv) < 3:
        sys.exit(__doc__)
    what = sys.argv[1]
    if what == "ask":
        reply = ask(sys.argv[2], json.loads(sys.argv[3]) if len(sys.argv) > 3 else {})
        if isinstance(reply, dict):
            reply.pop("data", None)
        print(json.dumps(reply, ensure_ascii=False)[:3000])
    elif what == "record":
        print(record(sys.argv[2], float(sys.argv[3]), float(sys.argv[4]) if len(sys.argv) > 4 else 3.0,
                     int(sys.argv[5]) if len(sys.argv) > 5 else 720), "frames")
    elif what == "webp":
        print(webp(sys.argv[2], sys.argv[3:]), "frames")
    else:
        sys.exit(__doc__)
