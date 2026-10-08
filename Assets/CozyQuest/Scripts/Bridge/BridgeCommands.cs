using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CozyQuest
{
    /// <summary>What the game bridge can be asked, each done the way a player would do it: walking with the wanderer's own
    /// motor, swinging the tool in hand, using what is in reach, eating from the bag. A few helpers for testing (the time,
    /// the vitals, a teleport) are named as such. Positions are metres: x east, z north, y up; the village's middle is
    /// (0, 0). Things found by "nearby" carry an id the other commands take.</summary>
    public static class BridgeCommands
    {
        public const string Version = "1";
        static VillagePlayer player;
        static readonly Dictionary<int, Component> things = new Dictionary<int, Component>();

        public static VillagePlayer Player
        {
            get
            {
                if (!player) player = UnityEngine.Object.FindAnyObjectByType<VillagePlayer>();
                return player;
            }
        }
        public static PlayerToolbelt Belt => Player ? Player.GetComponent<PlayerToolbelt>() : null;
        static VillagePlayer Need()
        {
            VillagePlayer p = Player;
            if (!p) throw new BridgeError("The village is not loaded (no wanderer in the scene).");
            return p;
        }

        public static IEnumerator Run(string cmd, Dictionary<string, object> a, Action<object> reply)
        {
            IEnumerator work = null;
            switch (cmd)
            {
                case "hello": reply(Hello()); break;
                case "state": reply(State()); break;
                case "inventory": reply(Inventory()); break;
                case "nearby": reply(Nearby(a)); break;
                case "messages": reply(Messages(a)); break;
                case "walk_to": work = WalkTo(a, reply); break;
                case "face": Face(Need(), Target(a, out _)); reply(State()); break;
                case "select_tool": work = SelectTool(a, reply); break;
                case "use_tool": work = UseTool(a, reply); break;
                case "interact": work = Interact(a, reply); break;
                case "eat": reply(Eat(a)); break;
                case "sleep": work = Sleep(reply); break;
                case "save": reply(Save(a)); break;
                case "screenshot": work = Screenshot(a, reply); break;
                case "set_time": reply(SetTime(a)); break;
                case "skip_time": work = SkipTime(a, reply); break;
                case "set_vitals": reply(SetVitals(a)); break;
                case "teleport": work = Teleport(a, reply); break;
                case "camera": reply(CameraView(a)); break;
                case "render": reply(Render(a)); break;
                case "spawn_monster": reply(SpawnMonster(a)); break;
                default: throw new BridgeError("There is no command \"" + cmd + "\".");
            }
            if (work != null) while (work.MoveNext()) yield return work.Current;
        }

        // ---- Arguments.
        static bool Has(Dictionary<string, object> a, string key) => a.TryGetValue(key, out object v) && v != null;
        static float F(Dictionary<string, object> a, string key, float fallback) =>
            a.TryGetValue(key, out object v) && v != null ? Convert.ToSingle(v, System.Globalization.CultureInfo.InvariantCulture) : fallback;
        static int I(Dictionary<string, object> a, string key, int fallback) => Mathf.RoundToInt(F(a, key, fallback));
        static bool B(Dictionary<string, object> a, string key, bool fallback) => a.TryGetValue(key, out object v) && v is bool b ? b : fallback;
        static string S(Dictionary<string, object> a, string key) => a.TryGetValue(key, out object v) && v != null ? Convert.ToString(v, System.Globalization.CultureInfo.InvariantCulture) : null;
        static Dictionary<string, object> O(params object[] pairs)
        {
            var d = new Dictionary<string, object>();
            for (int i = 0; i + 1 < pairs.Length; i += 2) d[(string)pairs[i]] = pairs[i + 1];
            return d;
        }
        static float R(float v, int places = 1) => (float)Math.Round(v, places);
        static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);
        /// <summary>Where a command is aimed: {"id": …} from nearby, or {"x": …, "z": …}.</summary>
        static Vector3 Target(Dictionary<string, object> a, out Component thing)
        {
            thing = null;
            if (Has(a, "id"))
            {
                thing = Thing(I(a, "id", 0));
                return thing.transform.position;
            }
            if (Has(a, "x") && Has(a, "z")) return new Vector3(F(a, "x", 0f), Player ? Player.transform.position.y : 0f, F(a, "z", 0f));
            throw new BridgeError("Give an id (from nearby) or x and z.");
        }
        static Component Thing(int id)
        {
            if (things.TryGetValue(id, out Component c) && c && c.gameObject.activeInHierarchy) return c;
            throw new BridgeError("Nothing with id " + id + " is about any more; ask nearby again.");
        }
        static string Compass(Vector3 from, Vector3 to)
        {
            Vector3 d = Flat(to - from);
            if (d.sqrMagnitude < .01f) return "here";
            string[] names = { "north", "north-east", "east", "south-east", "south", "south-west", "west", "north-west" };
            float angle = Mathf.Repeat(Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg + 22.5f, 360f);
            return names[(int)(angle / 45f) % 8];
        }

        // ---- Looking.
        static object Hello()
        {
            VillagePlayer p = Player;
            return O("game", "CozyQuest", "bridge", Version, "scene", UnityEngine.SceneManagement.SceneManager.GetActiveScene().name,
                "village_loaded", p != null, "language", Lang.Current, "editor", Application.isEditor, "unity", Application.unityVersion);
        }
        static object State()
        {
            VillagePlayer p = Need();
            PlayerToolbelt belt = Belt;
            PlayerVitals vitals = PlayerVitals.Active;
            VillageClock clock = VillageClock.Active;
            var hud = UnityEngine.Object.FindAnyObjectByType<VillageHud>();
            ToolStack hand = belt ? belt.StackAt(belt.SelectedSlot) : null;
            Vector3 at = p.transform.position;
            var buffs = new List<object>();
            if (PlayerBuffs.Active)
                foreach (Buff buff in Enum.GetValues(typeof(Buff)))
                    if (PlayerBuffs.Has(buff)) buffs.Add(O("buff", buff.ToString(), "name", PlayerBuffs.Name(buff), "minutes_left", Mathf.RoundToInt(PlayerBuffs.Active.Left(buff))));
            IInteractable near = p.Interactor ? p.Interactor.Current : null;
            PlayerWallet wallet = p.Wallet ? p.Wallet : p.GetComponent<PlayerWallet>();
            return O(
                "position", at, "facing", p.model ? Mathf.RoundToInt(p.model.eulerAngles.y) : 0, "facing_compass", p.model ? Compass(at, at + p.model.forward) : "",
                "grounded", p.Grounded, "seated", p.Seated, "busy", p.InputLocked, "chunk", WorldGrid.Id(WorldGrid.ChunkOf(at)),
                "place", hud && hud.location ? hud.location.text : null,
                "in_hand", hand != null && belt ? hand.kind.ToString() : "empty hands", "in_hand_name", hand != null && belt ? belt.ToolName(hand) : null,
                "selected_slot", belt && belt.SelectedSlot >= 0 ? belt.SelectedSlot + 1 : 0,
                "vitals", vitals ? (object)O("health", R(vitals.Health), "food", R(vitals.Food), "water", R(vitals.Water), "rest", R(vitals.Rest),
                    "mood", vitals.Mood.ToString().ToLowerInvariant(), "mood_name", PlayerVitals.MoodName(vitals.Mood), "fainting", vitals.Fainting) : null,
                "buffs", buffs,
                "time", clock ? (object)O("day", clock.Day, "season", clock.Season.ToString().ToLowerInvariant(), "year", clock.Year, "clock", clock.Clock,
                    "hour", R(clock.Hour, 2), "night", clock.Night > .5f) : null,
                "coins", wallet ? wallet.Coins : 0,
                "bag", p.Bag ? (object)O("carried", p.Bag.Total, "capacity", p.Bag.capacity, "kinds", p.Bag.Kinds.Count) : null,
                "can_use", near != null ? VillageKeys.Say(near.Prompt) : null,
                "message", belt ? VillageKeys.Say(belt.Message) : null);
        }
        static object Inventory()
        {
            VillagePlayer p = Need();
            PlayerToolbelt belt = Belt;
            var bag = new List<object>();
            if (p.Bag)
                foreach (string key in p.Bag.Kinds)
                {
                    bool food = Goods.Nourishes(key, out Nutrition meal);
                    bag.Add(O("item", key, "name", Items.Label(key, null), "count", p.Bag.Count(key), "price", Goods.Price(key),
                        "eat", food ? (object)O("food", meal.food, "water", meal.water, "health", meal.health, "rest", meal.rest,
                            "buff", meal.hours > 0f ? meal.buff.ToString() : null, "hours", meal.hours) : null));
                }
            var quick = new List<object>();
            var stowed = new List<object>();
            if (belt)
            {
                for (int i = 0; i < belt.items.Length; i++)
                    if (belt.items[i] != null) quick.Add(O("slot", i + 1, "tool", belt.items[i].kind.ToString(), "name", belt.ToolName(belt.items[i]), "amount", belt.items[i].amount, "in_hand", belt.SelectedSlot == i));
                foreach (ToolStack stack in belt.backpackItems) if (stack != null) stowed.Add(O("tool", stack.kind.ToString(), "name", belt.ToolName(stack), "amount", stack.amount));
            }
            return O("bag", bag, "quick_slots", quick, "tools_in_backpack", stowed,
                "carried", p.Bag ? p.Bag.Total : 0, "capacity", p.Bag ? p.Bag.capacity : 0);
        }
        /// <summary>Everything worth knowing about within a radius: trees, rocks, berry bushes, things lying on the ground,
        /// water, plots, furnishings and anything else that can be used, nearest first.</summary>
        static object Nearby(Dictionary<string, object> a)
        {
            VillagePlayer p = Need();
            float radius = Mathf.Clamp(F(a, "radius", 12f), 1f, 40f);
            int limit = Mathf.Clamp(I(a, "limit", 30), 1, 100);
            string only = S(a, "kind");
            Vector3 at = p.transform.position;
            var found = new List<(float d, Dictionary<string, object> entry)>();
            var seen = new HashSet<Component>();
            foreach (Collider hit in Physics.OverlapSphere(at, radius, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide))
            {
                Component c = Classify(hit, out string kind, out Dictionary<string, object> about);
                if (!c || !seen.Add(c) || c.GetComponentInParent<VillagePlayer>()) continue;
                if (!string.IsNullOrEmpty(only) && kind != only) continue;
                Vector3 where = c.transform.position;
                float d = Flat(where - at).magnitude;
                about["id"] = c.GetInstanceID(); about["kind"] = kind; about["position"] = where;
                about["distance"] = R(d); about["direction"] = Compass(at, where);
                if (c is IInteractable use && use.CanInteract(p)) about["can_use"] = VillageKeys.Say(use.Prompt);
                things[c.GetInstanceID()] = c;
                found.Add((d, about));
            }
            // The creatures (they have no colliders): the vale's and the wide lands'.
            if (string.IsNullOrEmpty(only) || only == "monster")
                foreach (Monster m in Monster.All)
                {
                    if (!m || !m.Alive) continue;
                    float d = Flat(m.transform.position - at).magnitude;
                    if (d > radius) continue;
                    var about = new Dictionary<string, object>
                    {
                        ["id"] = m.GetInstanceID(), ["kind"] = "monster", ["name"] = m.Name, ["monster"] = m.Kind != null ? m.Kind.id : m.kind,
                        ["level"] = m.Kind != null ? m.Kind.level : 1, ["health"] = R(m.Health), ["max_health"] = R(m.maxHealth), ["chasing"] = m.Chasing,
                        ["flies"] = m.flies, ["position"] = m.transform.position, ["distance"] = R(d), ["direction"] = Compass(at, m.transform.position),
                    };
                    things[m.GetInstanceID()] = m;
                    found.Add((d, about));
                }
            found.Sort((x, y) => x.d.CompareTo(y.d));
            var list = new List<object>();
            for (int i = 0; i < found.Count && i < limit; i++) list.Add(found[i].entry);
            return O("position", at, "radius", radius, "count", found.Count, "things", list);
        }
        static Component Classify(Collider hit, out string kind, out Dictionary<string, object> about)
        {
            about = new Dictionary<string, object>();
            if (hit.GetComponentInParent<ChunkTree>() is ChunkTree wild && wild.Id != null)
            { kind = "tree"; about["state"] = wild.IsStump ? "stump" : "standing"; about["blows_left"] = wild.Hits; return wild; }
            if (hit.GetComponentInParent<ChoppableTree>() is ChoppableTree tree)
            { kind = "tree"; about["state"] = tree.IsStump ? "stump" : "standing"; about["blows_left"] = tree.Hits; return tree; }
            if (hit.GetComponentInParent<BreakableRock>() is BreakableRock rock)
            { kind = "rock"; about["state"] = rock.Broken ? "broken" : "whole"; about["blows_left"] = rock.Left; return rock; }
            if (hit.GetComponentInParent<BerryBush>() is BerryBush bush && bush.Kind != null)
            {
                kind = "berry_bush"; about["berry"] = bush.Kind.id; about["name"] = bush.Name; about["ripe"] = bush.Ripe; about["thorny"] = bush.Kind.thorny;
                about["state"] = bush.Ripe ? "ripe" : bush.Picked ? "picked" : "out of season";
                return bush;
            }
            if (hit.GetComponentInParent<GroundItem>() is GroundItem thing)
            {
                kind = "ground_item"; about["name"] = thing.Name; about["item"] = thing.isTool ? thing.tool.ToString() : thing.item; about["amount"] = thing.amount;
                about["gathers_when_walked_over"] = thing.gather;
                return thing;
            }
            if (hit.GetComponentInParent<DrinkingWater>() is DrinkingWater water) { kind = "water"; about["name"] = Lang.T(water.place); return water; }
            if (hit.GetComponentInParent<VillageWell>() is VillageWell well) { kind = "well"; return well; }
            if (hit.GetComponentInParent<FarmPlot>() is FarmPlot plot)
            {
                kind = "plot"; about["crop"] = plot.Sown ? plot.CropId : null; about["ripe"] = plot.Ripe; about["growth"] = R(plot.Growth, 2);
                return plot;
            }
            if (hit.GetComponentInParent<FurnitureInstance>() is FurnitureInstance piece) { kind = "furniture"; about["furniture"] = piece.id; about["name"] = piece.Name; return piece; }
            if (hit.GetComponentInParent(typeof(IInteractable)) is Component other) { kind = "usable"; about["type"] = other.GetType().Name; return other; }
            kind = null;
            return null;
        }
        /// <summary>For testing: brings one of the wide lands' creatures in a few metres in front of the wanderer (a kind's id
        /// such as "big_orc.plain", or a body's, or none for one fitting the land there).</summary>
        static object SpawnMonster(Dictionary<string, object> a)
        {
            VillagePlayer p = Need();
            WildMonsters wild = WildMonsters.Active;
            if (!wild) throw new BridgeError("The wide lands' creatures are not in the scene.");
            string id = S(a, "kind");
            MonsterKind kind = string.IsNullOrEmpty(id) ? MonsterKinds.All[UnityEngine.Random.Range(0, MonsterKinds.All.Length)] : MonsterKinds.Find(id);
            if (kind == null && !string.IsNullOrEmpty(id)) foreach (MonsterKind k in MonsterKinds.All) if (k.body.id == id) { kind = k; break; }
            if (kind == null) throw new BridgeError("There is no creature called \"" + id + "\".");
            Vector3 facing = p.model ? Vector3.ProjectOnPlane(p.model.forward, Vector3.up).normalized : Vector3.forward;
            Vector3 at = p.transform.position + facing * F(a, "distance", 5f);
            if (Solidity.Floor(at + Vector3.up * 4f, 1f, 9f, 6f, out float y)) at.y = y;
            Monster m = wild.Bring(kind, at);
            if (!m) throw new BridgeError("That creature could not be brought in.");
            things[m.GetInstanceID()] = m;
            return O("id", m.GetInstanceID(), "monster", kind.id, "name", m.Name, "level", kind.level, "health", R(m.maxHealth), "position", m.transform.position);
        }
        static object Messages(Dictionary<string, object> a)
        {
            GameBridge bridge = GameBridge.Active;
            int since = I(a, "since", 0);
            var list = new List<object>();
            if (bridge) foreach (GameBridge.Note note in bridge.Notes) if (note.index > since) list.Add(O("index", note.index, "clock", note.clock, "text", note.text));
            return O("messages", list, "last", bridge ? bridge.NoteCount : 0);
        }

        // ---- Moving.
        /// <summary>Walks (or runs) to a point or a thing with the wanderer's own motor, stepping round what is in the way;
        /// stops within "within" metres, when stuck, or after "timeout" seconds.</summary>
        static IEnumerator WalkTo(Dictionary<string, object> a, Action<object> reply)
        {
            VillagePlayer p = Need();
            Vector3 target = Target(a, out Component thing);
            float within = F(a, "within", thing ? 1.3f : .4f), timeout = Mathf.Clamp(F(a, "timeout", 40f), 1f, 180f);
            bool run = B(a, "run", false), arrived = false, stuck = false;
            float started = Time.time, still = 0f, dodge = 0f, side = 1f;
            int dodges = 0;
            Vector3 last = p.transform.position, start = last;
            if (p.Seated) Homestead.Stand(null);
            try
            {
                while (true)
                {
                    if (thing) target = thing.transform.position;
                    Vector3 to = Flat(target - p.transform.position);
                    if (to.magnitude <= within) { arrived = true; break; }
                    if (Time.time - started > timeout) break;
                    Vector3 way = to.normalized;
                    // Stuck against something: slip off to one side for a moment, the other side the next time.
                    if (dodge > 0f) { way = Quaternion.Euler(0f, 80f * side, 0f) * way; dodge -= Time.deltaTime; }
                    p.Autopilot = way; p.AutopilotRun = run;
                    yield return null;
                    float moved = Flat(p.transform.position - last).magnitude;
                    last = p.transform.position;
                    if (p.InputLocked || p.PickingUp) continue;
                    still = moved < .6f * Time.deltaTime ? still + Time.deltaTime : 0f;
                    if (still > .45f && dodge <= 0f)
                    {
                        if (++dodges > 8) { stuck = true; break; }
                        still = 0f; dodge = .55f + .15f * dodges; side = -side;
                    }
                }
            }
            finally { p.Autopilot = null; p.AutopilotRun = false; }
            for (int i = 0; i < 12; i++) yield return null;
            Vector3 end = p.transform.position;
            reply(O("arrived", arrived, "stuck", stuck, "position", end, "distance_left", R(Flat(target - end).magnitude),
                "walked", R(Flat(end - start).magnitude), "seconds", R(Time.time - started), "can_use", p.Interactor && p.Interactor.Current != null ? VillageKeys.Say(p.Interactor.Current.Prompt) : null));
        }
        static void Face(VillagePlayer p, Vector3 target)
        {
            Vector3 to = Flat(target - p.transform.position);
            if (to.sqrMagnitude > .0001f && p.model) p.model.rotation = Quaternion.LookRotation(to.normalized);
        }
        static IEnumerator Teleport(Dictionary<string, object> a, Action<object> reply)
        {
            VillagePlayer p = Need();
            Vector3 to = Target(a, out Component thing);
            if (thing) to += Flat(p.transform.position - to).normalized * 1.2f;
            // The ground there is loaded first (the wide lands' hills stand high), then found from above them.
            WorldStreamer.Active?.Prepare(to);
            Physics.SyncTransforms();
            float y = 0f;
            foreach (RaycastHit hit in Physics.RaycastAll(new Vector3(to.x, 200f, to.z), Vector3.down, 400f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                if (!hit.collider.GetComponentInParent<VillagePlayer>() && !hit.collider.isTrigger && (hit.collider is not MeshCollider mc || mc.sharedMesh == null || mc.sharedMesh.name != "Deep water walls")) y = Mathf.Max(y, hit.point.y);
            p.TeleportTo(new Vector3(to.x, Has(a, "y") ? F(a, "y", 0f) : y + .06f, to.z));
            for (int i = 0; i < 10; i++) yield return null;
            reply(State());
        }

        // ---- Doing.
        static IEnumerator SelectTool(Dictionary<string, object> a, Action<object> reply)
        {
            VillagePlayer p = Need();
            PlayerToolbelt belt = Belt;
            string name = S(a, "tool");
            if (Has(a, "slot"))
            {
                int slot = I(a, "slot", 0);
                if (slot == 0) belt.Stow(true);
                else if (!belt.SelectSlot(slot - 1)) throw new BridgeError("Quick slot " + slot + " is empty.");
            }
            else if (!string.IsNullOrEmpty(name))
            {
                if (name.Equals("none", StringComparison.OrdinalIgnoreCase) || name.Equals("empty", StringComparison.OrdinalIgnoreCase)) belt.Stow(true);
                else
                {
                    if (!Enum.TryParse(name.Replace(" ", "").Replace("_", ""), true, out ToolKind kind))
                        throw new BridgeError("There is no tool called \"" + name + "\". Tools: " + string.Join(", ", Enum.GetNames(typeof(ToolKind))));
                    if (!belt.Select(kind))
                    {
                        // Out of the backpack into the last quick slot, as dragging it there would.
                        int stowed = Array.FindIndex(belt.backpackItems, s => s != null && s.kind == kind);
                        if (stowed < 0 || !belt.MoveBackpackToEquipment(stowed, PlayerToolbelt.QuickSlotCount - 1) || !belt.Select(kind))
                            throw new BridgeError("The wanderer has no " + name + ".");
                    }
                }
            }
            else throw new BridgeError("Give a tool (Axe, Hoe, Pickaxe…, or none) or a slot (1–10, 0 for empty hands).");
            // The tool is fetched from where it rides.
            yield return new WaitForSeconds(.75f);
            ToolStack hand = belt.StackAt(belt.SelectedSlot);
            reply(O("in_hand", hand != null ? hand.kind.ToString() : "empty hands", "name", hand != null ? belt.ToolName(hand) : null, "slot", belt.SelectedSlot + 1));
        }
        /// <summary>Uses the tool in hand on what is in front (like pressing the tool key), a number of times, facing a point
        /// or a thing first.</summary>
        static IEnumerator UseTool(Dictionary<string, object> a, Action<object> reply)
        {
            VillagePlayer p = Need();
            PlayerToolbelt belt = Belt;
            bool aim = Has(a, "id") || Has(a, "x") && Has(a, "z");
            Vector3 target = aim ? Target(a, out _) : Vector3.zero;
            int times = Mathf.Clamp(I(a, "times", 1), 1, 20);
            if (belt.SelectedSlot < 0) throw new BridgeError("The wanderer's hands are empty: select_tool first.");
            var results = new List<object>();
            for (int i = 0; i < times; i++)
            {
                if (aim) Face(p, target);
                bool used = belt.UseSelected();
                results.Add(O("used", used, "message", VillageKeys.Say(belt.Message)));
                // Let the swing finish before the next.
                yield return new WaitForSeconds(.7f);
            }
            reply(O("tool", belt.StackAt(belt.SelectedSlot)?.kind.ToString(), "results", results, "position", p.transform.position));
        }
        /// <summary>Uses what is in reach (like pressing {Use}): the nearest thing, or the one given by id.</summary>
        static IEnumerator Interact(Dictionary<string, object> a, Action<object> reply)
        {
            VillagePlayer p = Need();
            PlayerToolbelt belt = Belt;
            IInteractable use;
            string what;
            if (Has(a, "id"))
            {
                Component thing = Thing(I(a, "id", 0));
                use = thing as IInteractable ?? thing.GetComponentInParent(typeof(IInteractable)) as IInteractable;
                if (use == null) throw new BridgeError(thing.GetType().Name + " cannot be used with {Use}; try use_tool.");
                Collider nearest = thing.GetComponentInChildren<Collider>();
                float d = nearest ? Vector3.Distance(nearest.ClosestPoint(p.transform.position + Vector3.up), p.transform.position + Vector3.up) : Flat(thing.transform.position - p.transform.position).magnitude;
                if (d > 2.6f) throw new BridgeError("That is " + d.ToString("0.0") + " m away: walk_to it first.");
                Face(p, thing.transform.position);
                what = thing.GetType().Name;
            }
            else
            {
                use = p.Interactor ? p.Interactor.Current : null;
                if (use == null) throw new BridgeError("There is nothing in reach to use. Walk up to something (nearby lists what is about).");
                what = use.GetType().Name;
            }
            if (!use.CanInteract(p)) throw new BridgeError(what + " cannot be used now (\"" + VillageKeys.Say(use.Prompt) + "\").");
            string prompt = VillageKeys.Say(use.Prompt);
            p.Interactor.Use(use);
            yield return new WaitForSeconds(.5f);
            reply(O("used", what, "prompt", prompt, "message", VillageKeys.Say(belt.Message), "now", VillageKeys.Say(use.Prompt), "busy", p.InputLocked));
        }
        /// <summary>Eats or drinks something from the bag, by its key or its name ("bilberry", "carrot", "goods.soup").</summary>
        static object Eat(Dictionary<string, object> a)
        {
            VillagePlayer p = Need();
            string wanted = S(a, "item");
            if (string.IsNullOrEmpty(wanted)) throw new BridgeError("Say what to eat (an item or name from inventory).");
            string key = null;
            foreach (string kind in p.Bag.Kinds)
            {
                if (!Goods.Nourishes(kind, out _)) continue;
                if (kind == wanted || Items.Plain(kind) == wanted || kind == Goods.Item(wanted) || Items.Name(kind, null).Equals(wanted, StringComparison.OrdinalIgnoreCase)) { key = kind; break; }
            }
            if (key == null) throw new BridgeError("There is no \"" + wanted + "\" to eat in the bag.");
            if (!Homestead.Eat(p, key)) throw new BridgeError("Could not eat " + key + ".");
            PlayerVitals v = PlayerVitals.Active;
            return O("ate", Items.Label(key, null), "message", VillageKeys.Say(Belt.Message), "left", p.Bag.Count(key),
                "vitals", v ? (object)O("health", R(v.Health), "food", R(v.Food), "water", R(v.Water), "rest", R(v.Rest), "mood", v.Mood.ToString().ToLowerInvariant()) : null);
        }
        static IEnumerator Sleep(Action<object> reply)
        {
            VillagePlayer p = Need();
            if (!CottageBed.SleepAnywhere(p, 8f)) throw new BridgeError("The wanderer cannot sleep just now.");
            float waited = 0f;
            yield return null;
            while (p.InputLocked && waited < 20f) { waited += Time.unscaledDeltaTime; yield return null; }
            reply(State());
        }
        static object Save(Dictionary<string, object> a)
        {
            int slot = Mathf.Clamp(I(a, "slot", 1), 1, SaveGame.Slots - 1);
            if (!SaveGame.Save(slot)) throw new BridgeError("The game could not be saved.");
            return O("saved", slot, "summary", SaveGame.Summary(slot));
        }
        static IEnumerator Screenshot(Dictionary<string, object> a, Action<object> reply)
        {
            int width = Mathf.Clamp(I(a, "width", 960), 240, 1920);
            bool hideHud = B(a, "hide_hud", false);
            var hud = UnityEngine.Object.FindAnyObjectByType<VillageHud>();
            Canvas canvas = hud ? hud.GetComponent<Canvas>() : null;
            bool shown = canvas && canvas.enabled;
            if (hideHud && canvas) canvas.enabled = false;
            yield return new WaitForEndOfFrame();
            Texture2D shot = ScreenCapture.CaptureScreenshotAsTexture();
            if (hideHud && canvas) canvas.enabled = shown;
            int height = Mathf.Max(1, Mathf.RoundToInt(shot.height * (width / (float)shot.width)));
            RenderTexture small = RenderTexture.GetTemporary(width, height, 0);
            Graphics.Blit(shot, small);
            RenderTexture before = RenderTexture.active;
            RenderTexture.active = small;
            var picture = new Texture2D(width, height, TextureFormat.RGB24, false);
            picture.ReadPixels(new Rect(0, 0, width, height), 0, 0); picture.Apply();
            RenderTexture.active = before;
            RenderTexture.ReleaseTemporary(small);
            byte[] jpeg = picture.EncodeToJPG(85);
            UnityEngine.Object.Destroy(shot); UnityEngine.Object.Destroy(picture);
            reply(O("mime", "image/jpeg", "width", width, "height", height, "data", Convert.ToBase64String(jpeg)));
        }

        // ---- The high isometric camera: its zoom (half the view's height, metres) and angle; "zoom" sets it at once.
        static object CameraView(Dictionary<string, object> a)
        {
            var view = UnityEngine.Object.FindAnyObjectByType<VillageCamera>();
            if (!view) throw new BridgeError("There is no game camera.");
            if (Has(a, "zoom")) view.ZoomTo(F(a, "zoom", view.Wanted));
            var lens = view.GetComponent<Camera>();
            Vector3 look = -view.offset;
            return O("orthographic", lens.orthographic, "zoom", R(view.Wanted, 2), "closest", R(view.closest, 2),
                "farthest", R(view.Building ? view.buildingFarthest : view.farthest, 2), "building", view.Building,
                "pitch", R(Vector3.Angle(look, Vector3.ProjectOnPlane(look, Vector3.up))), "bearing", R(Mathf.Atan2(look.x, look.z) * Mathf.Rad2Deg));
        }

        /// <summary>For finding what makes a look: the fog on or off ("fog"), a post effect of the global volumes on or off by
        /// its type's name ("effect", "on"), and whatever renders by a name ("named", "on": the sunbeams, the pollen…). Says what
        /// is on now. Nothing is saved: it lasts until play stops.</summary>
        static object Render(Dictionary<string, object> a)
        {
            if (a.TryGetValue("fog", out object fog) && fog is bool f) RenderSettings.fog = f;
            var effects = new List<string>();
            foreach (var volume in UnityEngine.Object.FindObjectsByType<UnityEngine.Rendering.Volume>(FindObjectsSortMode.None))
                if (volume.sharedProfile)
                    foreach (var component in volume.sharedProfile.components)
                    {
                        string name = component.GetType().Name;
                        if (S(a, "effect") == name)
                        {
                            component.active = B(a, "on", component.active);
                            // One of its settings, by the field's name: a number ("value") or a colour ("colour", #RRGGBB).
                            var field = S(a, "param") != null ? component.GetType().GetField(S(a, "param")) : null;
                            object parameter = field != null ? field.GetValue(component) : null;
                            if (parameter is UnityEngine.Rendering.VolumeParameter<float> number && Has(a, "value")) number.Override(F(a, "value", number.value));
                            if (parameter is UnityEngine.Rendering.VolumeParameter<Color> tone && ColorUtility.TryParseHtmlString(S(a, "colour") ?? "", out Color c)) tone.Override(c);
                        }
                        effects.Add(name + (component.active ? "" : " (off)"));
                    }
            string named = S(a, "named");
            int found = 0;
            if (!string.IsNullOrEmpty(named))
                foreach (var r in UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                    if (r.name.Contains(named)) { r.enabled = B(a, "on", r.enabled); found++; }
            return O("fog", RenderSettings.fog, "fog_start", R(RenderSettings.fogStartDistance), "fog_end", R(RenderSettings.fogEndDistance),
                "ambient", RenderSettings.ambientMode.ToString(), "effects", effects, "named", found);
        }

        // ---- For testing.
        static object SetTime(Dictionary<string, object> a)
        {
            VillageClock clock = VillageClock.Active;
            if (!clock) throw new BridgeError("There is no clock in this scene.");
            Season season = clock.Season;
            string named = S(a, "season");
            if (!string.IsNullOrEmpty(named) && !Enum.TryParse(named, true, out season)) throw new BridgeError("Seasons: spring, summer, autumn, winter.");
            clock.Set(I(a, "day", clock.Day), season, I(a, "year", clock.Year), Has(a, "hour") ? F(a, "hour", 9f) * 60f : clock.TimeOfDay);
            return State();
        }
        static IEnumerator SkipTime(Dictionary<string, object> a, Action<object> reply)
        {
            VillageClock clock = VillageClock.Active;
            if (!clock) throw new BridgeError("There is no clock in this scene.");
            clock.Skip(Mathf.Clamp(F(a, "minutes", 60f), 0f, 60f * 24f * 7f));
            yield return null; yield return null;
            reply(State());
        }
        static object SetVitals(Dictionary<string, object> a)
        {
            PlayerVitals v = PlayerVitals.Active;
            if (!v) throw new BridgeError("The wanderer has no vitals.");
            v.Set(F(a, "health", v.Health), F(a, "food", v.Food), F(a, "water", v.Water), F(a, "rest", v.Rest));
            return State();
        }
    }
}
