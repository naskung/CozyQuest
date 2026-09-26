using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Random = UnityEngine.Random;

namespace CozyQuest
{
    /// <summary>A noisy or threatening event that nearby wildlife can notice.</summary>
    public enum WildlifeStimulus { PlayerApproach, ToolImpact, TreeFall }

    /// <summary>The village's wild things: fish in the pond, birds, insects and small animals, a hundred kinds in all.
    /// A handful of each is about near the wanderer at once, chosen from the kinds that are out at this hour and in this
    /// season, and each keeps to its habits: fish swim under the pond's surface, butterflies drift from flower to flower,
    /// dragonflies dart over the water, songbirds hop and peck and fly to the treetops when you come close, rabbits hop,
    /// fireflies glow after dark. They are drawn straight from their meshes (no scene objects), come and go gently, and
    /// the first time you see a kind up close it is noted: the bug net catches insects.</summary>
    public sealed class Wildlife : MonoBehaviour
    {
        public CreatureCatalog catalog;
        [Tooltip("Vertex-coloured, like every prop.")] public Material material;
        [Tooltip("Additive, for the fireflies' glow.")] public Material glowMaterial;
        public VillagePlayer player;
        public MeadowFarming field;
        [Tooltip("Tree crowns birds perch on.")] public Transform[] trees = new Transform[0];
        [Tooltip("Where moths gather at night.")] public Transform[] lamps = new Transform[0];
        public ParticleSystem splash;
        [Tooltip("Without a streamed world, creatures keep inside this half-width of the meadow.")] public float meadowHalf = 20.5f;
        [Header("How many at once")]
        public int fish = 9, birds = 9, insects = 16, animals = 5;
        public static Wildlife Active { get; private set; }
        /// <summary>Creatures come within this far of the wanderer, and go beyond Far.</summary>
        public const float Near = 24f, Far = 32f;
        /// <summary>The first time a kind comes this close, it is noted as seen.</summary>
        public const float SpotRange = 7f;
        public event Action<CreatureType> Spotted;
        /// <summary>For the checks: note sightings without saying so on the tool line.</summary>
        public bool Quiet { get; set; }
        public int Alive => live.Count;
        /// <summary>How many creatures have been alerted since this wildlife keeper started. Useful for play checks and tuning.</summary>
        public int AlertCount { get; private set; }
        public IReadOnlyCollection<string> Seen => seen;
        public bool HasSeen(string id) => seen.Contains(id);
        /// <summary>For the checks: every creature about now.</summary>
        public IEnumerable<CreatureType> About() { foreach (Critter c in live) yield return c.type; }

        sealed class Critter
        {
            public CreatureType type;
            public Vector3 pos, from, goal, centre;
            public Vector3 perchLocal, danger;
            public float yaw, pitch, clock, wait, grow, t, span, arc, radius, phase, hopEnd, life = 60f, frightened, huntRest, nextCall;
            public int state, token;
            public bool leaving;
            public Transform perch;
        }
        readonly List<Critter> live = new List<Critter>();
        readonly HashSet<string> seen = new HashSet<string>();
        readonly List<CreatureType> choice = new List<CreatureType>();
        RenderParams draw, glow;
        Camera view;
        float nextThink;
        FishingWater Pond => FishingWater.All.Count > 0 ? FishingWater.All[0] : null;
        float Ground => field && field.meadow ? field.meadow.bounds.max.y : 0f;

        void OnEnable() { Active = this; }
        void OnDisable() { if (Active == this) Active = null; }
        void Start()
        {
            // The first sighting of a kind is noted on the tool line.
            Spotted += type => { if (!Quiet) player?.GetComponent<PlayerToolbelt>()?.Say(Lang.F("wild.spotted", Items.CreatureName(type.id), seen.Count, catalog ? catalog.creatures.Length : 0)); };
            view = player && player.view ? player.view.GetComponent<Camera>() : Camera.main;
            draw = new RenderParams(material) { shadowCastingMode = ShadowCastingMode.Off, receiveShadows = true, camera = view, layer = gameObject.layer };
            glow = new RenderParams(glowMaterial) { shadowCastingMode = ShadowCastingMode.Off, receiveShadows = false, camera = view, layer = gameObject.layer };
        }

        /// <summary>Lets tools, falling trees and future NPCs make nearby creatures react without knowing their species.</summary>
        public static void Alert(Vector3 at, float radius, WildlifeStimulus stimulus = WildlifeStimulus.PlayerApproach)
        {
            if (Active) Active.Startle(at, radius, stimulus);
        }
        void Startle(Vector3 at, float radius, WildlifeStimulus stimulus)
        {
            if (radius <= 0f) return;
            foreach (Critter c in live)
            {
                if (c.leaving || c.type.group == CreatureGroup.Fish) continue;
                float distance = Flat(c.pos - at);
                if (distance > radius) continue;
                float duration = Mathf.Lerp(1.6f, 5.2f, 1f - distance / radius);
                Frighten(c, at, duration);
            }
        }

        // ---- Who is about.
        void Update()
        {
            if (!catalog || !player) return;
            float dt = Time.deltaTime;
            Vector3 me = player.transform.position;
            VillageClock clock = VillageClock.Active;
            float hour = clock ? clock.Hour : 12f;
            if (Time.time >= nextThink)
            {
                nextThink = Time.time + .4f;
                Season season = clock ? clock.Season : Season.Spring;
                // Those out of their hour or season, or left far behind, go; then any group short of its number gains one.
                // Each also moves on after a while, so who is about keeps changing.
                foreach (Critter c in live) if (!c.leaving && (!c.type.About(hour, season) || Flat(c.pos - me) > Far || c.clock > c.life)) c.leaving = true;
                foreach (CreatureGroup group in new[]{ CreatureGroup.Fish, CreatureGroup.Bird, CreatureGroup.Insect, CreatureGroup.Animal })
                    if (Count(group) < Wanted(group, hour, season)) Spawn(group, hour, season, me);
            }
            for (int i = live.Count - 1; i >= 0; i--)
            {
                Critter c = live[i];
                c.clock += dt;
                c.grow = Mathf.MoveTowards(c.grow, c.leaving ? 0f : 1f, dt / .6f);
                if (c.leaving && c.grow <= 0f) { live.RemoveAt(i); continue; }
                Step(c, dt, me);
                AnimalCall(c, hour);
                if (!c.leaving && c.grow > .9f && !seen.Contains(c.type.id) && Flat(c.pos - me) < SpotRange && Mathf.Abs(c.pos.y - me.y) < 4f)
                {
                    seen.Add(c.type.id);
                    Spotted?.Invoke(c.type);
                }
            }
        }

        /// <summary>Returns a creature's current role, including compatibility defaults for older catalogue assets.</summary>
        public static CreatureInstinct InstinctOf(CreatureType type)
        {
            if (type == null) return CreatureInstinct.Ambient;
            if (type.instinct != CreatureInstinct.Ambient) return type.instinct;
            return type.id switch
            {
                "fox" => CreatureInstinct.Predator,
                "rabbit" or "squirrel" or "mouse" or "frog" or "toad" => CreatureInstinct.Prey,
                "hedgehog" or "turtle" => CreatureInstinct.Forager,
                _ => CreatureInstinct.Ambient,
            };
        }
        int Count(CreatureGroup group) { int n = 0; foreach (Critter c in live) if (c.type.group == group && !c.leaving) n++; return n; }
        int Wanted(CreatureGroup group, float hour, Season season)
        {
            bool night = hour < 6f || hour >= 20f;
            switch (group)
            {
                case CreatureGroup.Fish: return Pond && Flat(PondCentre - player.transform.position) < Far + 6f ? fish : 0;
                case CreatureGroup.Insect: return season == Season.Winter ? 1 : night ? insects / 2 : season == Season.Autumn ? insects * 2 / 3 : insects;
                case CreatureGroup.Bird: return night ? 2 : season == Season.Winter ? birds * 2 / 3 : birds;
                default: return animals;
            }
        }
        Vector3 PondCentre
        {
            get
            {
                FishingWater pond = Pond;
                if (!pond || pond.outline.Length == 0) return Vector3.one * 9999f;
                Vector2 sum = Vector2.zero; foreach (Vector2 p in pond.outline) sum += p;
                sum /= pond.outline.Length;
                return new Vector3(sum.x, Ground, sum.y);
            }
        }
        void Spawn(CreatureGroup group, float hour, Season season, Vector3 me)
        {
            choice.Clear(); float total = 0f;
            foreach (CreatureType type in catalog.creatures)
                if (type.group == group && type.frames.Length > 0 && type.About(hour, season) && Lives(type, hour)) { choice.Add(type); total += type.weight; }
            if (choice.Count == 0) return;
            float roll = Random.value * total;
            CreatureType pick = choice[choice.Count - 1];
            foreach (CreatureType type in choice) { roll -= type.weight; if (roll <= 0f) { pick = type; break; } }
            if (!Place(pick, me, out Vector3 at)) return;
            if (OnGround(pick)) at.y = SurfaceAt(at);
            var c = new Critter { type = pick, pos = at, goal = at, from = at, centre = at, yaw = Random.Range(0f, 360f), phase = Random.value * 10f, wait = Random.Range(.5f, 2f),
                life = pick.group == CreatureGroup.Fish ? Random.Range(90f, 180f) : Random.Range(40f, 100f) };
            // Birds come in from out of sight rather than appearing on the grass.
            if (pick.move == CreatureMove.Songbird) { c.state = 1; c.from = at + new Vector3(Random.Range(-1f, 1f), 0f, Random.Range(-1f, 1f)).normalized * 14f + Vector3.up * 7f; c.pos = c.from; c.goal = at; Fly(c, at); }
            if (pick.move == CreatureMove.Soar) c.radius = Random.Range(4f, 8f);
            live.Add(c);
        }

        // Calls belong to the creatures that make them, with a cooldown per creature. The scene's meadow loop fills
        // the broad ambience; these are the occasional nearby details a player notices while exploring.
        void AnimalCall(Critter c, float hour)
        {
            if (Time.time < c.nextCall || c.leaving || c.frightened > 0f) return;
            VillageSoundBank bank = VillageSounds.Bank;
            if (bank == null) return;
            VillageSoundBank.Sound sound = null;
            float wait = 0f, gain = .7f;
            bool day = hour >= 5f && hour < 19.5f;
            string id = c.type.id;
            if (id == "frog" || id == "toad")
            {
                if (hour >= 5f && hour < 18f) return;
                sound = bank.frog; wait = Random.Range(8f, 18f); gain = id == "toad" ? .5f : .65f;
            }
            else if (id == "owl" || id == "barnowl")
            {
                if (hour >= 6f && hour < 20f) return;
                sound = bank.owl; wait = Random.Range(42f, 86f); gain = .5f;
            }
            else if (id == "fox")
            {
                if (hour >= 7f && hour < 18f) return;
                sound = bank.fox; wait = Random.Range(55f, 105f); gain = .42f;
            }
            else if (id is "crow" or "magpie" or "jay") { if (!day) return; sound = bank.crow; wait = Random.Range(25f, 60f); gain = .5f; }
            else if (id is "pigeon" or "turtledove") { if (!day) return; sound = bank.dove; wait = Random.Range(20f, 45f); gain = .5f; }
            else if (id == "woodpecker") { if (!day) return; sound = bank.woodpecker; wait = Random.Range(18f, 40f); gain = .55f; }
            else if (id is "mallard" or "swan") { if (!day) return; sound = bank.duck; wait = Random.Range(20f, 50f); gain = id == "swan" ? .35f : .5f; }
            else if (id == "squirrel") { if (!day) return; sound = bank.squirrel; wait = Random.Range(25f, 55f); gain = .45f; }
            else if (id == "cicada") { if (!day || VillageClock.CurrentSeason != Season.Summer) return; sound = bank.cicada; wait = Random.Range(14f, 30f); gain = .35f; }
            else if (id is "cricket" or "grasshopper") { if (id == "cricket" ? day && hour < 18f : !day) return; sound = bank.cricket; wait = Random.Range(10f, 22f); gain = .35f; }
            else if (id is "honeybee" or "bumblebee" or "carpenterbee") { sound = bank.bee; wait = Random.Range(8f, 18f); gain = .3f; }
            else if (c.type.group == CreatureGroup.Fish) { if (Random.value > .2f) { c.nextCall = Time.time + Random.Range(20f, 40f); return; } sound = bank.fish; wait = Random.Range(40f, 90f); gain = .4f; }
            else if (c.type.move == CreatureMove.Songbird)
            {
                if (hour < 5f || hour >= 19f) return;
                sound = bank.songbird; wait = Random.Range(12f, 30f); gain = c.state == 2 ? .75f : .55f;
            }
            else return;
            c.nextCall = Time.time + wait;
            if (sound != null && !sound.Empty) VillageSounds.PlayAt(sound, c.pos, gain, Random.Range(.94f, 1.07f));
        }
        // Whether this kind has somewhere to be: the pond for pond things, lamps for moths at night.
        bool Lives(CreatureType type, float hour)
        {
            bool pondThing = type.move == CreatureMove.Swim || type.move == CreatureMove.Paddle || type.move == CreatureMove.Wade || type.move == CreatureMove.Skate
                || type.move == CreatureMove.Dart && type.group == CreatureGroup.Insect;
            if (pondThing) return Pond && Flat(PondCentre - player.transform.position) < Near + 6f;
            return true;
        }

        // ---- Where things live.
        bool Place(CreatureType type, Vector3 me, out Vector3 at)
        {
            for (int attempt = 0; attempt < 12; attempt++)
            {
                if (attempt < 3 && Drawn(type, me, out at))
                {
                    if (type.move != CreatureMove.Songbird) at.y += Random.Range(.4f, 1.2f);
                    if (Roams(at, 2f) && (!OnGround(type) || Clear(type, at))) return true;
                    continue;
                }
                switch (type.move)
                {
                    case CreatureMove.Swim: at = InPond(.35f, -.055f); break;
                    case CreatureMove.Paddle: case CreatureMove.Skate: at = InPond(.5f, 0f); break;
                    case CreatureMove.Wade: at = PondEdge(-.25f); break;
                    case CreatureMove.Dart: at = type.group == CreatureGroup.Insect ? InPond(.2f, Random.Range(.35f, 1.1f)) : Ring(me, 6f, Near) + Vector3.up * Random.Range(2.5f, 5f); break;
                    case CreatureMove.Soar: at = Ring(me, 4f, Near * .6f) + Vector3.up * (type.speed > 1.4f ? Random.Range(1.5f, 3f) : Random.Range(7f, 11f)); break;
                    case CreatureMove.Flutter:
                        at = type.time == FishTime.Night && lamps.Length > 0 && Random.value < .7f ? NearLamp(me) : Flower(me) + Vector3.up * Random.Range(.4f, 1.2f); break;
                    case CreatureMove.Hover: at = Flower(me) + Vector3.up * Random.Range(.35f, .9f); break;
                    case CreatureMove.Glow: at = Ring(me, 3f, Near * .7f) + Vector3.up * Random.Range(.3f, 1.4f); break;
                    case CreatureMove.Hop: at = type.id == "frog" || type.id == "toad" ? PondEdge(.5f) : Ring(me, 8f, Near); break;
                    case CreatureMove.Scurry: at = type.id == "squirrel" ? TreeFoot(me) : Ring(me, 8f, Near); break;
                    default: at = type.group == CreatureGroup.Bird ? Ring(me, 6f, Near * .8f) : Flower(me); break;
                }
                // A scarecrow or a wind spinner keeps songbirds off the ground round it.
                if (type.move == CreatureMove.Songbird && FurnitureWorld.Near(Area.Guard, at)) continue;
                if (at.x < 9000f && Roams(at, 2f) && (!OnGround(type) || Clear(type, at))) return true;
            }
            at = default; return false;
        }
        // A birdhouse, a birdbath, a hedge or a statue draws songbirds to the ground round it; a hive, a brazier or a
        // pollinator house draws butterflies, moths and bees. Half the time, when one is near the wanderer.
        bool Drawn(CreatureType type, Vector3 me, out Vector3 at)
        {
            at = default;
            bool bird = type.move == CreatureMove.Songbird, insect = type.move is CreatureMove.Flutter or CreatureMove.Hover;
            if (!bird && !insect || Random.value > .5f) return false;
            var near = FurnitureWorld.Within(me, Near, p => bird ? p.Use.area == Area.Birds : p.Use.area is Area.Insects or Area.Pollinate);
            if (near.Count == 0) return false;
            FurnitureInstance pick = near[Random.Range(0, near.Count)];
            Vector2 d = Random.insideUnitCircle.normalized * Random.Range(1f, Mathf.Clamp(pick.Use.radius * .4f, 1.5f, 4f));
            at = new Vector3(pick.transform.position.x + d.x, Ground, pick.transform.position.z + d.y);
            return !(Pond && Pond.Contains(at));
        }
        static float Flat(Vector3 v) => new Vector2(v.x, v.z).magnitude;
        // Loaded ground anywhere in the world, clear of its edge; without the streamer, the village meadow.
        bool Roams(Vector3 at, float slack)
        {
            if (WorldStreamer.Active) return WorldStreamer.Active.Roams(at, 3f - slack);
            return Mathf.Abs(at.x) <= meadowHalf + slack && Mathf.Abs(at.z) <= meadowHalf + slack;
        }
        Vector3 Ring(Vector3 me, float min, float max)
        {
            for (int i = 0; i < 10; i++)
            {
                Vector2 dir = Random.insideUnitCircle.normalized;
                var at = new Vector3(me.x + dir.x * Random.Range(min, max), Ground, me.z + dir.y * Random.Range(min, max));
                if (!Roams(at, 0f)) continue;
                if (Pond && Pond.Contains(at)) continue;
                if (Physics.CheckSphere(at + Vector3.up * .35f, .3f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) continue;
                if (WorldStreamer.Active && WorldStreamer.Active.Undergrowth(at, 0f)) continue;
                return at;
            }
            return Vector3.one * 9999f;
        }
        Vector3 Flower(Vector3 me)
        {
            if (field && field.tufts.Length > 0)
                for (int i = 0; i < 8; i++)
                {
                    Transform tuft = field.tufts[Random.Range(0, field.tufts.Length)];
                    if (tuft && tuft.gameObject.activeInHierarchy && Flat(tuft.position - me) < Near) return new Vector3(tuft.position.x, Ground, tuft.position.z);
                }
            return Ring(me, 3f, Near * .8f);
        }
        Vector3 NearLamp(Vector3 me)
        {
            Transform lamp = lamps[Random.Range(0, lamps.Length)];
            return lamp && Flat(lamp.position - me) < Near ? lamp.position + Random.insideUnitSphere * .8f : Flower(me) + Vector3.up;
        }
        Vector3 TreeFoot(Vector3 me)
        {
            for (int i = 0; i < 8 && trees.Length > 0; i++)
            {
                Transform tree = trees[Random.Range(0, trees.Length)];
                if (!tree || !tree.gameObject.activeInHierarchy || Flat(tree.position - me) > Near) continue;
                Vector2 off = Random.insideUnitCircle.normalized * 1.1f;
                var foot = new Vector3(tree.position.x + off.x, Ground, tree.position.z + off.y);
                if (Physics.CheckSphere(foot + Vector3.up * .3f, .22f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) continue;
                return foot;
            }
            return Ring(me, 6f, Near);
        }
        // A treetop to perch on: the top of a standing crown. The local point keeps a perched bird on its branch while it sways.
        bool Perch(Vector3 near, out Transform branch, out Vector3 at)
        {
            branch = null; at = default;
            float best = float.MaxValue;
            for (int i = 0; i < 6 && trees.Length > 0; i++)
            {
                Transform tree = trees[Random.Range(0, trees.Length)];
                if (!tree || !tree.gameObject.activeInHierarchy) continue;
                Renderer crown = tree.GetComponentInChildren<Renderer>();
                if (!crown || !crown.enabled) continue;
                Bounds b = crown.bounds;
                var top = new Vector3(b.center.x + Random.Range(-.3f, .3f) * b.extents.x, b.max.y - .1f, b.center.z + Random.Range(-.3f, .3f) * b.extents.z);
                float d = Flat(top - near);
                if (d < best && d < Near) { best = d; branch = tree; at = top; }
            }
            return best < float.MaxValue;
        }
        Vector3 InPond(float fromEdge, float lift)
        {
            FishingWater pond = Pond;
            if (!pond || pond.outline.Length == 0) return Vector3.one * 9999f;
            Vector3 centre = PondCentre;
            for (int i = 0; i < 12; i++)
            {
                Vector2 r = Random.insideUnitCircle * 3.4f;
                var at = new Vector3(centre.x + r.x, 0f, centre.z + r.y);
                if (!pond.Contains(at) || pond.Edge(at) < fromEdge) continue;
                at.y = pond.transform.position.y + pond.surface + lift;
                return at;
            }
            return Vector3.one * 9999f;
        }
        // A point by the pond: out from its edge by `out` metres (negative is in the shallows).
        Vector3 PondEdge(float outward)
        {
            FishingWater pond = Pond;
            if (!pond || pond.outline.Length == 0) return Vector3.one * 9999f;
            Vector3 centre = PondCentre;
            Vector2 p = pond.outline[Random.Range(0, pond.outline.Length)];
            Vector2 dir = (p - new Vector2(centre.x, centre.z)).normalized;
            Vector2 q = p + dir * (outward + Random.Range(0f, .3f));
            var at = new Vector3(q.x, Ground, q.y);
            if (outward >= 0f && Physics.CheckSphere(at + Vector3.up * .3f, .2f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) return Vector3.one * 9999f;
            return at;
        }

        // ---- How things move.
        void Step(Critter c, float dt, Vector3 me)
        {
            c.frightened = Mathf.Max(0f, c.frightened - dt);
            float speed = c.type.speed;
            // Fresh from a wash or a bath, the wanderer can come twice as close before anything takes fright.
            float away = Flat(c.pos - me) / PlayerBuffs.Calm;
            switch (c.type.move)
            {
                case CreatureMove.Swim:
                    if (c.state == 1)
                    {
                        // A leap: out of the water and back, with a splash each way.
                        c.t += dt / .45f;
                        c.pos = Vector3.Lerp(c.from, c.goal, c.t) + Vector3.up * Mathf.Sin(Mathf.Clamp01(c.t) * Mathf.PI) * .28f;
                        c.pitch = Mathf.Lerp(-40f, 40f, c.t);
                        if (c.t >= 1f) { c.state = 0; c.pitch = 0f; Splash(c.pos, 6); }
                        break;
                    }
                    if (Seek(c, speed * .35f, dt, .15f)) c.goal = WaterGoal(c, .3f, -.055f);
                    if (Random.value < dt * .02f && Pond)
                    {
                        c.state = 1; c.t = 0f; c.from = c.pos; c.goal = c.pos + Quaternion.Euler(0f, c.yaw, 0f) * Vector3.forward * .5f;
                        if (!Pond.Contains(c.goal)) c.goal = c.pos;
                        Splash(c.pos, 5);
                    }
                    c.pitch = Mathf.Sin(c.clock * 3f + c.phase) * 4f;
                    break;
                case CreatureMove.Paddle: case CreatureMove.Skate:
                    if (c.wait > 0f) { c.wait -= dt; c.pos.y = Pond ? Pond.transform.position.y + Pond.surface + Mathf.Sin(c.clock * 1.6f) * .006f : c.pos.y; break; }
                    if (Seek(c, speed * (c.type.move == CreatureMove.Skate ? .9f : .25f), dt, .1f))
                    { c.goal = WaterGoal(c, .5f, 0f); c.wait = Random.Range(.5f, c.type.move == CreatureMove.Skate ? 1.2f : 4f); }
                    break;
                case CreatureMove.Wade:
                    c.wait -= dt;
                    if (c.wait <= 0f) { c.yaw += Random.Range(-60f, 60f); c.wait = Random.Range(2f, 6f); c.pitch = Random.value < .3f ? 35f : 0f; }
                    c.pitch = Mathf.MoveTowards(c.pitch, 0f, dt * 30f);
                    if (away < 3.5f) Leave(c);
                    break;
                case CreatureMove.Flutter: case CreatureMove.Hover:
                {
                    bool hover = c.type.move == CreatureMove.Hover;
                    if (c.state == 2) { c.wait -= dt; if (c.wait <= 0f) c.state = 0; break; }
                    if (c.wait > 0f && hover) { c.wait -= dt; c.pos += new Vector3(Mathf.Sin(c.clock * 7f), Mathf.Sin(c.clock * 5f) * .5f, Mathf.Cos(c.clock * 6f)) * .08f * dt; break; }
                    Vector3 wobble = new Vector3(Mathf.Sin(c.clock * 2.3f + c.phase), Mathf.Sin(c.clock * 3.1f + c.phase) * .6f, Mathf.Cos(c.clock * 1.9f + c.phase)) * .5f;
                    if (Drift(c, speed * (hover ? 1.4f : .7f), dt, .25f, wobble))
                    {
                        if (!hover && Random.value < .35f && !Solid(new Vector3(c.pos.x, SurfaceAt(c.pos) + .28f, c.pos.z), .05f))
                        { c.state = 2; c.wait = Random.Range(1.5f, 4f); c.pos.y = SurfaceAt(c.pos) + .28f; }
                        c.goal = c.type.time == FishTime.Night && lamps.Length > 0 && Random.value < .6f ? NearLamp(me) : Flower(c.pos) + Vector3.up * Random.Range(.35f, 1.2f);
                        if (c.goal.x > 9000f || Flat(c.goal - c.pos) > 7f) c.goal = c.pos + new Vector3(Random.Range(-2f, 2f), 0f, Random.Range(-2f, 2f));
                        c.goal = AirGoal(c, c.goal);
                        if (hover) c.wait = Random.Range(.6f, 1.6f);
                    }
                    break;
                }
                case CreatureMove.Dart:
                    if (c.wait > 0f) { c.wait -= dt; c.pos += new Vector3(Mathf.Sin(c.clock * 9f), Mathf.Sin(c.clock * 7f), Mathf.Cos(c.clock * 8f)) * .05f * dt; break; }
                    if (Drift(c, speed * 3.2f, dt, .2f))
                    {
                        c.wait = Random.Range(.4f, 1.8f);
                        c.goal = c.type.group == CreatureGroup.Insect ? InPond(.1f, Random.Range(.3f, 1.1f)) : c.pos + new Vector3(Random.Range(-4f, 4f), Random.Range(-1f, 1f), Random.Range(-4f, 4f));
                        if (c.goal.x > 9000f) c.goal = c.pos;
                        if (c.type.group != CreatureGroup.Insect) c.goal.y = Mathf.Clamp(c.goal.y, Ground + 2f, Ground + 6f);
                        c.goal = AirGoal(c, c.goal);
                    }
                    break;
                case CreatureMove.Soar:
                {
                    bool swoop = speed > 1.4f;
                    c.t += dt * speed * (swoop ? 1.6f : .8f) / Mathf.Max(1f, c.radius);
                    Vector3 next = c.centre + new Vector3(Mathf.Cos(c.t), 0f, Mathf.Sin(c.t)) * c.radius + Vector3.up * (swoop ? Mathf.Sin(c.t * 2.3f) * .8f : Mathf.Sin(c.t * .7f) * .6f);
                    // Over a roof or through a crown's trunk it would go: the circle rises instead.
                    if (Solid(next, Size(c.type).x)) { c.centre.y = Mathf.Min(c.centre.y + dt * 3f, Ground + 14f); break; }
                    Vector3 dir = next - c.pos;
                    if (dir.sqrMagnitude > 1e-6f) c.yaw = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
                    c.pos = next;
                    if (Random.value < dt * .05f) c.centre += new Vector3(Random.Range(-4f, 4f), 0f, Random.Range(-4f, 4f));
                    break;
                }
                case CreatureMove.Glow:
                    Drift(c, speed * .25f, dt, .2f, new Vector3(Mathf.Sin(c.clock * .9f + c.phase), Mathf.Sin(c.clock * 1.3f), Mathf.Cos(c.clock * .7f)) * .3f);
                    if (Flat(c.goal - c.pos) < .3f || c.wait <= 0f)
                    {
                        c.goal = c.pos + new Vector3(Random.Range(-2f, 2f), 0f, Random.Range(-2f, 2f)); c.goal.y = SurfaceAt(c.goal) + Random.Range(.3f, 1.4f);
                        c.goal = AirGoal(c, c.goal); c.wait = 4f;
                    }
                    c.wait -= dt;
                    break;
                case CreatureMove.Songbird:
                    Songbird(c, dt, me, away);
                    break;
                case CreatureMove.Hop:
                    if (c.state == 1)
                    {
                        c.t += dt / c.span;
                        c.pos = Vector3.Lerp(c.from, c.goal, Mathf.Clamp01(c.t)) + Vector3.up * Mathf.Sin(Mathf.Clamp01(c.t) * Mathf.PI) * c.arc;
                        if (c.t >= 1f) { c.state = 0; c.wait = Random.Range(.6f, 2.8f); if (c.leaving) break; }
                        break;
                    }
                    c.wait -= dt;
                    bool scared = c.frightened > 0f || away < 3f;
                    if (c.wait <= 0f || scared)
                    {
                        Vector3 threat = c.frightened > 0f ? c.danger : me;
                        Vector3 dir = scared ? (c.pos - threat).normalized : Quaternion.Euler(0f, Random.Range(-90f, 90f), 0f) * Quaternion.Euler(0f, c.yaw, 0f) * Vector3.forward;
                        dir.y = 0f;
                        float length = (c.type.group == CreatureGroup.Insect ? .7f : .9f) * speed * (scared ? 1.6f : 1f);
                        // Blocked, it tries a little to either side, then further round, before giving up this hop.
                        Vector3 to = c.pos + dir.normalized * length; bool open = CanWalk(c, to);
                        foreach (float turn in Turns) { if (open) break; to = c.pos + Quaternion.Euler(0f, turn, 0f) * dir.normalized * length; open = CanWalk(c, to); }
                        if (!open) { c.yaw += 120f; c.wait = .3f; break; }
                        to.y = SurfaceAt(to);
                        Hop(c, to, c.type.group == CreatureGroup.Insect ? .35f : .22f, .38f);
                        if (scared && away < 2f && Random.value < .3f) Leave(c);
                    }
                    break;
                case CreatureMove.Scurry: case CreatureMove.Crawl:
                {
                    bool crawl = c.type.move == CreatureMove.Crawl;
                    if (!crawl && InstinctOf(c.type) == CreatureInstinct.Predator && away >= 3.5f && Hunt(c, dt)) break;
                    bool scurryingScared = c.frightened > 0f || away < 3f;
                    if (c.wait > 0f && !(scurryingScared && !crawl)) { c.wait -= dt; break; }
                    if (!crawl && scurryingScared && Flat(c.goal - c.pos) < 1f)
                    {
                        Vector3 threat = c.frightened > 0f ? c.danger : me;
                        c.goal = FleePoint(c, threat, 5f);
                        if (away < 2f) Leave(c);
                    }
                    if (Walk(c, speed * (crawl ? .08f : 2.2f), dt, .1f))
                    {
                        c.wait = Random.Range(crawl ? 1f : .5f, crawl ? 3f : 2.5f);
                        Vector3 to = c.pos + new Vector3(Random.Range(-1f, 1f), 0f, Random.Range(-1f, 1f)).normalized * (crawl ? .3f : Random.Range(1f, 3.5f));
                        c.goal = CanWalk(c, to) ? to : c.pos;
                    }
                    break;
                }
            }
        }
        void Songbird(Critter c, float dt, Vector3 me, float away)
        {
            if (c.frightened > 0f && c.state != 1) { FlyAway(c, c.danger); return; }
            switch (c.state)
            {
                case 1: // flying from `from` to `goal` in an arc
                    c.t += dt / Mathf.Max(.3f, c.span);
                    float u = Mathf.Clamp01(c.t);
                    Vector3 next = Vector3.Lerp(c.from, c.goal, Mathf.SmoothStep(0f, 1f, u)) + Vector3.up * Mathf.Sin(u * Mathf.PI) * c.arc;
                    Vector3 d = next - c.pos;
                    if (d.sqrMagnitude > 1e-6f) c.yaw = Mathf.LerpAngle(c.yaw, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, dt * 8f);
                    c.pos = next;
                    if (u >= 1f) { c.state = c.perch || c.goal.y > SurfaceAt(c.goal) + .5f ? 2 : 0; c.wait = Random.Range(2f, c.state == 2 ? 9f : 5f); }
                    break;
                case 2: // perched
                    if (!c.perch || !c.perch.gameObject.activeInHierarchy) { Fly(c, Ring(c.pos, 4f, 12f)); break; }
                    c.pos = c.perch.TransformPoint(c.perchLocal);
                    c.wait -= dt;
                    if (Random.value < dt * .6f) c.yaw += Random.Range(-70f, 70f);
                    if (c.wait <= 0f)
                    {
                        if (c.type.time == FishTime.Night || Random.value < .4f) FlyToPerch(c, c.pos);
                        else Fly(c, Ring(me, 3f, 14f));
                    }
                    break;
                default: // on the ground: hop about and peck, fly off if the wanderer comes close
                    if (away < 3.2f) { if (Random.value < .6f) FlyToPerch(c, c.pos); else Fly(c, Ring(me, 9f, 16f)); break; }
                    c.wait -= dt;
                    c.pitch = Mathf.MoveTowards(c.pitch, Mathf.Sin(c.clock * 5f) > .85f ? 35f : 0f, dt * 220f);
                    if (c.hopEnd > 0f) { c.hopEnd -= dt; c.pos = Vector3.Lerp(c.goal, c.from, c.hopEnd / .18f) + Vector3.up * Mathf.Sin(c.hopEnd / .18f * Mathf.PI) * .05f; break; }
                    if (c.wait <= 0f)
                    {
                        if (Random.value < .2f) { if (Random.value < .5f) FlyToPerch(c, c.pos); else Fly(c, Ring(c.pos, 3f, 10f)); break; }
                        Vector3 to = c.pos + Quaternion.Euler(0f, Random.Range(0f, 360f), 0f) * Vector3.forward * .25f;
                        if (CanWalk(c, to)) { to.y = SurfaceAt(to); c.from = c.pos; c.goal = to; c.hopEnd = .18f; c.yaw = Mathf.Atan2(to.x - c.pos.x, to.z - c.pos.z) * Mathf.Rad2Deg; }
                        c.wait = Random.Range(.3f, 1.2f);
                    }
                    break;
            }
        }
        void FlyToPerch(Critter c, Vector3 near)
        {
            if (Perch(near, out Transform branch, out Vector3 at)) Fly(c, at, branch, branch.InverseTransformPoint(at));
            else Fly(c, Ring(near, 4f, 12f));
        }
        void FlyAway(Critter c, Vector3 threat)
        {
            Vector3 to = FleePoint(c, threat, 11f) + Vector3.up * Mathf.Max(2.5f, c.pos.y - Ground + 1.5f);
            Fly(c, to);
        }
        void Fly(Critter c, Vector3 to, Transform branch = null, Vector3 perchLocal = default)
        {
            if (to.x > 9000f) { Leave(c); return; }
            float distance = Vector3.Distance(c.pos, to);
            float arc = Mathf.Min(2.5f, distance * .25f);
            // An arc that would pass through a roof or a wall is flown higher; if even that is blocked, somewhere else.
            if (!ArcClear(c.pos, to, arc, branch)) { arc += 2.5f; if (!ArcClear(c.pos, to, arc, branch)) { if (branch == null) { Leave(c); return; } FlyElsewhere(c); return; } }
            c.state = 1; c.t = 0f; c.from = c.pos; c.goal = to; c.perch = branch; c.perchLocal = perchLocal;
            c.span = Mathf.Max(.5f, distance / (3.2f * c.type.speed)); c.arc = arc;
        }
        void FlyElsewhere(Critter c)
        {
            Vector3 to = Ring(c.pos, 4f, 12f);
            if (to.x < 9000f && ArcClear(c.pos, to, Mathf.Min(2.5f, Vector3.Distance(c.pos, to) * .25f), null)) Fly(c, to); else Leave(c);
        }
        void Frighten(Critter c, Vector3 threat, float duration)
        {
            c.danger = threat; c.frightened = Mathf.Max(c.frightened, duration); AlertCount++;
            if (c.type.move == CreatureMove.Songbird && c.state != 1)
            {
                VillageSoundBank bank = VillageSounds.Bank;
                if (bank != null && bank.wings != null && !bank.wings.Empty) VillageSounds.PlayAt(bank.wings, c.pos, .48f, UnityEngine.Random.Range(.95f, 1.08f));
                FlyAway(c, threat);
            }
            else if (c.type.move is CreatureMove.Flutter or CreatureMove.Hover or CreatureMove.Dart)
                c.goal = FleePoint(c, threat, 7f) + Vector3.up * Mathf.Max(.5f, c.pos.y - Ground);
            else if (c.type.move == CreatureMove.Soar)
                c.centre = FleePoint(c, threat, 8f) + Vector3.up * Mathf.Max(2f, c.centre.y - Ground);
        }
        Vector3 FleePoint(Critter c, Vector3 threat, float distance)
        {
            Vector3 direction = Vector3.ProjectOnPlane(c.pos - threat, Vector3.up);
            if (direction.sqrMagnitude < .01f) direction = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f) * Vector3.forward;
            Vector3 at = c.pos + direction.normalized * distance; at.y = SurfaceAt(at);
            if (!OnGround(c.type)) return Roams(at, 0f) ? at : Ring(c.pos, 3f, 8f);
            // On the ground: straight away if it can, else the nearest way round that is open.
            if (CanWalk(c, at)) return at;
            foreach (float turn in Turns)
            {
                Vector3 other = c.pos + Quaternion.Euler(0f, turn, 0f) * direction.normalized * distance;
                if (CanWalk(c, other)) { other.y = SurfaceAt(other); return other; }
            }
            return c.pos;
        }
        static readonly float[] Turns = { 45f, -45f, 90f, -90f, 135f, -135f };
        bool Hunt(Critter hunter, float dt)
        {
            if (hunter.huntRest > 0f) { hunter.huntRest -= dt; return false; }
            Critter prey = null; float best = 8f;
            foreach (Critter c in live)
            {
                if (c.leaving || InstinctOf(c.type) != CreatureInstinct.Prey) continue;
                float distance = Flat(c.pos - hunter.pos);
                if (distance < best) { best = distance; prey = c; }
            }
            if (prey == null) return false;
            Frighten(prey, hunter.pos, 3.5f);
            if (best < .55f) { prey.leaving = true; hunter.huntRest = Random.Range(5f, 9f); hunter.wait = 1f; return true; }
            // Prey behind a fence or a wall is left be for a while.
            if (!CanWalk(hunter, prey.pos)) { hunter.huntRest = Random.Range(3f, 6f); return false; }
            hunter.goal = prey.pos; Walk(hunter, hunter.type.speed * 1.65f, dt, .2f); return true;
        }
        void Hop(Critter c, Vector3 to, float arc, float span)
        {
            c.state = 1; c.t = 0f; c.from = c.pos; c.goal = to; c.arc = arc; c.span = span;
            c.yaw = Mathf.Atan2(to.x - c.pos.x, to.z - c.pos.z) * Mathf.Rad2Deg;
        }
        void Leave(Critter c) => c.leaving = true;
        // Moves towards the goal, turning to face it. True on arriving.
        static bool Seek(Critter c, float speed, float dt, float close, Vector3 wobble = default)
        {
            Vector3 to = c.goal + wobble - c.pos;
            if (to.magnitude <= close) return true;
            Vector3 step = to.normalized * Mathf.Min(to.magnitude, speed * dt);
            c.pos += step;
            if (new Vector2(step.x, step.z).sqrMagnitude > 1e-8f) c.yaw = Mathf.LerpAngle(c.yaw, Mathf.Atan2(step.x, step.z) * Mathf.Rad2Deg, dt * 6f);
            return Vector3.Distance(c.pos, c.goal) <= close;
        }
        // ---- Solid things and the ground: creatures walk on what is there and never through it.
        static bool OnGround(CreatureType type) => type.move is CreatureMove.Hop or CreatureMove.Scurry or CreatureMove.Crawl or CreatureMove.Songbird;
        static bool Swims(CreatureType type) => type.move is CreatureMove.Swim or CreatureMove.Paddle or CreatureMove.Skate or CreatureMove.Wade;
        readonly Dictionary<CreatureType, Vector2> sizes = new Dictionary<CreatureType, Vector2>();
        /// <summary>How wide (x, a radius) and tall (y) a creature is, from its model at its drawn scale.</summary>
        Vector2 Size(CreatureType type)
        {
            if (sizes.TryGetValue(type, out Vector2 size)) return size;
            Bounds b = type.frames.Length > 0 && type.frames[0] ? type.frames[0].bounds : new Bounds(Vector3.zero, Vector3.one * .2f);
            size = new Vector2(Mathf.Clamp(Mathf.Max(b.extents.x, b.extents.z) * type.scale * .6f, .04f, .28f), Mathf.Clamp(b.size.y * type.scale, .12f, .8f));
            sizes[type] = size;
            return size;
        }
        static bool Solid(Vector3 at, float radius) => Physics.CheckSphere(at, radius, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        /// <summary>The top of whatever a creature stands on here: the ground, a floor or deck, or the pond's raised bank.</summary>
        static readonly RaycastHit[] raised = new RaycastHit[8];
        public float SurfaceAt(Vector3 at)
        {
            float top = Ground;
            if (Physics.Raycast(new Vector3(at.x, top + .6f, at.z), Vector3.down, out RaycastHit hit, 1.2f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                && hit.normal.y > .6f && !hit.collider.GetComponentInParent<VillagePlayer>()) top = hit.point.y;
            // Raised ground (the highland) stands higher than that ray starts, so it is found from above.
            if (RaisedGround.Any)
            {
                int count = Physics.RaycastNonAlloc(new Vector3(at.x, Ground + RaisedGround.Highest, at.z), Vector3.down, raised, RaisedGround.Highest + .2f,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
                for (int i = 0; i < count; i++)
                    if (RaisedGround.Is(raised[i].collider) && raised[i].normal.y > .6f) top = Mathf.Max(top, raised[i].point.y);
            }
            FishingWater pond = Pond;
            if (pond) top = Mathf.Max(top, pond.BankHeight(at));
            return top;
        }
        /// <summary>Whether a ground creature standing here would be clear of everything solid (a spot to appear at).</summary>
        bool Clear(CreatureType type, Vector3 at)
        {
            Vector2 size = Size(type);
            at.y = SurfaceAt(at);
            return !Physics.CheckCapsule(at + Vector3.up * (size.x + .12f), at + Vector3.up * Mathf.Max(size.x + .12f, size.y - size.x), size.x * .9f,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        }
        /// <summary>Whether a creature on the ground can go straight from where it is to a point: a body its size swept
        /// along the way meets nothing solid, and the point is loaded ground, dry, and clear of the wild bushes.</summary>
        bool CanWalk(Critter c, Vector3 to)
        {
            if (!Roams(to, 0f)) return false;
            FishingWater pond = Pond;
            if (pond && pond.Contains(to) && !Swims(c.type)) return false;
            if (WorldStreamer.Active && WorldStreamer.Active.Undergrowth(to, 0f)) return false;
            Vector2 size = Size(c.type);
            Vector3 flat = new Vector3(to.x - c.pos.x, 0f, to.z - c.pos.z);
            float length = flat.magnitude;
            Vector3 low = c.pos + Vector3.up * (size.x + .1f), high = low + Vector3.up * Mathf.Max(0f, size.y - size.x * 2f - .1f);
            if (length < .001f) return !Physics.CheckCapsule(low, high, size.x * .9f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            return !Physics.CapsuleCast(low, high, size.x, flat / length, length + size.x * .5f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        }
        /// <summary>Moves a creature along the ground towards its goal, feet on whatever it crosses. Something solid just
        /// ahead stops it where it is (its goal becomes here, so it chooses again). True on arriving or stopping.</summary>
        bool Walk(Critter c, float speed, float dt, float close)
        {
            Vector3 to = c.goal - c.pos; to.y = 0f;
            bool arrived = to.magnitude <= close;
            if (!arrived)
            {
                float length = Mathf.Min(to.magnitude, speed * dt);
                Vector3 dir = to / to.magnitude;
                Vector2 size = Size(c.type);
                Vector3 low = c.pos + Vector3.up * (size.x + .1f), high = low + Vector3.up * Mathf.Max(0f, size.y - size.x * 2f - .1f);
                FishingWater pond = Pond;
                Vector3 next = c.pos + dir * length;
                if (Physics.CapsuleCast(low, high, size.x, dir, out _, length + .05f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                    || pond && pond.Contains(next) && !Swims(c.type)) { c.goal = c.pos; arrived = true; }
                else
                {
                    c.pos = next;
                    c.yaw = Mathf.LerpAngle(c.yaw, Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg, dt * 6f);
                }
            }
            // Down a step it eases; up a slope it never lags into the ground.
            float surface = SurfaceAt(c.pos);
            c.pos.y = c.pos.y < surface ? surface : Mathf.MoveTowards(c.pos.y, surface, dt * 2f);
            return arrived;
        }
        /// <summary>Seek for flying things: a step that would enter something solid is not taken, and it looks elsewhere.</summary>
        bool Drift(Critter c, float speed, float dt, float close, Vector3 wobble = default)
        {
            Vector3 before = c.pos;
            bool arrived = Seek(c, speed, dt, close, wobble);
            float floor = SurfaceAt(c.pos) + .05f;
            if (Solid(c.pos, Size(c.type).x) && !Solid(before, Size(c.type).x)) { c.pos = before; c.goal = c.pos; return true; }
            if (c.pos.y < floor) c.pos.y = floor;
            return arrived;
        }
        /// <summary>A point to fly to with nothing solid on the straight way there, or a nearby one; failing both, stay.</summary>
        Vector3 AirGoal(Critter c, Vector3 goal)
        {
            float radius = Size(c.type).x;
            for (int i = 0; i < 4; i++)
            {
                Vector3 way = goal - c.pos;
                if (way.sqrMagnitude < 1e-4f || !Physics.SphereCast(c.pos, radius, way.normalized, out _, way.magnitude, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                    && !Solid(goal, radius)) return goal;
                goal = c.pos + new Vector3(Random.Range(-2f, 2f), Random.Range(-.3f, .5f), Random.Range(-2f, 2f));
                goal.y = Mathf.Max(goal.y, SurfaceAt(goal) + .3f);
            }
            return c.pos;
        }
        /// <summary>Whether a flight arc (up to `arc` above the straight line) passes clear of roofs, walls and trees'
        /// trunks. A perch's own crown is not solid, so landing in it is fine.</summary>
        static bool ArcClear(Vector3 from, Vector3 to, float arc, Transform perch)
        {
            const int steps = 6;
            Vector3 previous = from;
            for (int i = 1; i <= steps; i++)
            {
                float u = i / (float)steps;
                Vector3 point = Vector3.Lerp(from, to, Mathf.SmoothStep(0f, 1f, u)) + Vector3.up * Mathf.Sin(u * Mathf.PI) * arc;
                if (Physics.Linecast(previous, point, out RaycastHit hit, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                    && !(perch && hit.transform.IsChildOf(perch.parent ? perch.parent : perch)) && !hit.collider.GetComponentInParent<VillagePlayer>()) return false;
                previous = point;
            }
            return true;
        }
        /// <summary>Somewhere in the pond that a fish (or duck, or strider) can reach without crossing the bank.</summary>
        Vector3 WaterGoal(Critter c, float fromEdge, float lift)
        {
            FishingWater pond = Pond;
            for (int i = 0; i < 6; i++)
            {
                Vector3 goal = InPond(fromEdge, lift);
                if (goal.x > 9000f || !pond) break;
                bool wet = true;
                for (int k = 1; k <= 8 && wet; k++) { Vector3 p = Vector3.Lerp(c.pos, goal, k / 8f); wet = pond.Contains(p) && pond.Edge(p) > fromEdge * .5f; }
                if (wet) return goal;
            }
            return c.pos;
        }
        /// <summary>For the checks: every creature on the ground or in the water that is where it should not be — sunk
        /// under the surface it stands on, inside something solid, or (for fish) out of the water. Each line says who and where.</summary>
        public int Misplaced(List<string> report = null)
        {
            int wrong = 0;
            FishingWater pond = Pond;
            foreach (Critter c in live)
            {
                if (c.leaving || c.grow < .99f) continue;
                string why = null;
                if (c.type.move == CreatureMove.Swim) { if (pond && !pond.Contains(c.pos)) why = "out of the water"; }
                else if (OnGround(c.type) && !(c.type.move == CreatureMove.Songbird && c.state != 0) && !(c.type.move == CreatureMove.Hop && c.state == 1))
                {
                    Vector2 size = Size(c.type);
                    if (c.pos.y < SurfaceAt(c.pos) - .04f) why = "under the ground";
                    else if (Physics.CheckCapsule(c.pos + Vector3.up * (size.x + .12f), c.pos + Vector3.up * Mathf.Max(size.x + .12f, size.y - size.x), size.x * .7f,
                        Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) why = "inside something";
                }
                if (why == null) continue;
                wrong++;
                report?.Add(c.type.id + " " + why + " at " + c.pos.ToString("F2"));
            }
            return wrong;
        }
        void Splash(Vector3 at, int count)
        {
            if (!splash || Flat(at - player.transform.position) > Near) return;
            var burst = new ParticleSystem.EmitParams();
            for (int i = 0; i < count; i++)
            {
                burst.position = at + new Vector3(Random.Range(-.08f, .08f), .02f, Random.Range(-.08f, .08f));
                burst.velocity = new Vector3(Random.Range(-.5f, .5f), Random.Range(.6f, 1.3f), Random.Range(-.5f, .5f));
                splash.Emit(burst, 1);
            }
        }

        // ---- Drawing: the right frame of each, at rest or on the move.
        void LateUpdate()
        {
            if (!material || live.Count == 0) return;
            if (!view) view = Camera.main;
            foreach (Critter c in live)
            {
                Mesh mesh = Frame(c);
                if (!mesh) continue;
                float size = c.type.scale * Mathf.SmoothStep(0f, 1f, c.grow);
                Matrix4x4 at = Matrix4x4.TRS(c.pos, Quaternion.Euler(c.pitch, c.yaw, 0f), Vector3.one * size);
                Graphics.RenderMesh(draw, mesh, 0, at);
                if (c.type.move == CreatureMove.Glow && glowMaterial && catalog.glow && view)
                {
                    // The glow pulses slowly; between pulses the firefly is dark.
                    float pulse = Mathf.Clamp01(Mathf.Sin(c.clock * 1.7f + c.phase) * 1.6f - .3f);
                    VillageClock clock = VillageClock.Active;
                    if (pulse > .01f) Graphics.RenderMesh(glow, catalog.glow, 0, Matrix4x4.TRS(c.pos, view.transform.rotation, Vector3.one * .35f * pulse * c.grow * (clock ? .4f + clock.Night * .6f : 1f)));
                }
            }
        }
        Mesh Frame(Critter c)
        {
            Mesh[] frames = c.type.frames;
            if (frames.Length == 1) return frames[0];
            bool moving = c.type.move switch
            {
                CreatureMove.Songbird => c.state == 1,
                CreatureMove.Hop => c.state == 1,
                CreatureMove.Flutter => c.state != 2,
                CreatureMove.Scurry or CreatureMove.Crawl => c.wait <= 0f,
                CreatureMove.Swim or CreatureMove.Paddle or CreatureMove.Wade or CreatureMove.Skate => false,
                _ => true,
            };
            if (!moving) return frames[0];
            // Wings beat fast for insects, slower for birds; legs for runners.
            float rate = c.type.group == CreatureGroup.Insect ? (c.type.move == CreatureMove.Hover || c.type.move == CreatureMove.Dart ? 24f : 9f)
                : c.type.move == CreatureMove.Soar ? 3f : 8f;
            if (c.type.move == CreatureMove.Hop) return frames[Mathf.Min(1, frames.Length - 1)];
            int count = frames.Length - 1;
            int beat = Mathf.FloorToInt((c.clock + c.phase) * rate) % (count * 2 - 1 < 1 ? 1 : count * 2 - 1);
            int index = beat < count ? beat : count * 2 - 2 - beat;
            return frames[1 + Mathf.Clamp(index, 0, count - 1)];
        }

        // ---- For the bug net, the save and the checks.
        /// <summary>Catches the nearest insect within reach of a point. The kind caught, or null.</summary>
        public CreatureType Catch(Vector3 at, float reach)
        {
            Critter best = null; float nearest = reach;
            foreach (Critter c in live)
            {
                if (c.leaving || c.type.group != CreatureGroup.Insect) continue;
                float d = Vector3.Distance(c.pos, at);
                if (d < nearest) { nearest = d; best = c; }
            }
            if (best == null) return null;
            live.Remove(best);
            if (seen.Add(best.type.id)) Spotted?.Invoke(best.type);
            return best.type;
        }
        int tokens;
        /// <summary>Puts one of a kind at a place, for the checks and the review. Returns a token to follow it by.</summary>
        public int Release(CreatureType type, Vector3 at)
        {
            if (type == null) return 0;
            if (OnGround(type)) at.y = Mathf.Max(at.y, SurfaceAt(at));
            live.Add(new Critter { type = type, pos = at, goal = at, from = at, centre = at, grow = 1f, wait = 5f, phase = Random.value * 10f, radius = 5f, token = ++tokens });
            return tokens;
        }
        public void Restore(IEnumerable<string> ids) { seen.Clear(); if (ids != null) foreach (string id in ids) seen.Add(id); }
        /// <summary>For the checks: where the most recent creature of a kind is now, if one is about.</summary>
        public bool Where(string id, out Vector3 at)
        {
            for (int i = live.Count - 1; i >= 0; i--) if (live[i].type.id == id && !live[i].leaving) { at = live[i].pos; return true; }
            at = default; return false;
        }
        /// <summary>For the checks: where a released creature is now (by its token), while it is about.</summary>
        public bool Where(int token, out Vector3 at)
        {
            foreach (Critter c in live) if (c.token == token && token > 0) { at = c.pos; return true; }
            at = default; return false;
        }
        /// <summary>For the checks: frightens every creature of a kind away from a point, as a noise there would.</summary>
        public void Scare(string id, Vector3 from, float seconds) { foreach (Critter c in live) if (c.type.id == id) Frighten(c, from, seconds); }
        /// <summary>For the checks: sends every creature of these kinds away at once, so a test starts from a known few.</summary>
        public void Clear(params string[] ids) { foreach (Critter c in live) if (Array.IndexOf(ids, c.type.id) >= 0) c.leaving = true; live.RemoveAll(c => c.leaving && Array.IndexOf(ids, c.type.id) >= 0); }
    }
}
