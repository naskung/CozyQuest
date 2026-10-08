using System.Collections.Generic;
using UnityEngine;

namespace CozyQuest
{
    /// <summary>The wide lands' creatures (Manas, 2026-10-05: "about 150 more kinds of monster"): wherever the wanderer goes out
    /// past the vale, a few of the kinds that live in that land are about — brought in out of sight, on loaded ground they can
    /// stand on (dry, not too steep, out of the hamlets and the village), chosen by the kind of land (MonsterKinds: each
    /// body's lands), the hour (some only by day, some by night), and how dangerous the land is there (weaker near the vale,
    /// stronger in the far reaches and up on the heights; the haunts of the abandoned houses by night); and let go again once
    /// the wanderer is well away. Each comes as its body's creature (laid out under this, inactive) in its form's look.
    /// Kinds met are remembered for the bestiary (Seen).</summary>
    public sealed class WildMonsters : MonoBehaviour
    {
        [Tooltip("Each body's creature, laid out and put away, in MonsterKinds.Bodies' order.")] public Monster[] bodies = new Monster[0];
        [Tooltip("Each kind's look (its body's atlas in its form's colour), in MonsterKinds.All's order.")] public Material[] looks = new Material[0];
        [Tooltip("At most this many about at once.")] public int most = 9;
        [Tooltip("Brought in this far from the wanderer, out of sight.")] public float near = 28f, far = 50f;
        [Tooltip("Let go once the wanderer is this far away.")] public float letGo = 85f;
        public static WildMonsters Active { get; private set; }
        readonly List<(Monster m, MonsterKind k)> about = new List<(Monster, MonsterKind)>();
        readonly Dictionary<int, Stack<Monster>> spare = new Dictionary<int, Stack<Monster>>();
        readonly HashSet<string> seen = new HashSet<string>();
        readonly List<MonsterKind> fits = new List<MonsterKind>();
        Transform wanderer;
        float next;
        public IReadOnlyList<(Monster m, MonsterKind k)> About => about;
        public IEnumerable<string> Seen => seen;
        public int SeenCount => seen.Count;

        void OnEnable() => Active = this;
        void OnDisable() { if (Active == this) Active = null; }

        void Update()
        {
            if (Time.time < next || bodies.Length == 0) return;
            next = Time.time + .4f;
            if (!wanderer) { var p = PlayerVitals.Active ? PlayerVitals.Active.transform : null; if (!p) { var v = FindAnyObjectByType<VillagePlayer>(); p = v ? v.transform : null; } wanderer = p; }
            if (!wanderer || !WideLands.Loaded) return;
            Vector3 me = wanderer.position;
            // Those dead and gone, far behind, or out of their hours unseen, go back.
            for (int i = about.Count - 1; i >= 0; i--)
            {
                var (m, k) = about[i];
                bool gone = !m || !m.gameObject.activeSelf;
                float apart = m ? Flat(m.transform.position - me) : 999f;
                if (!gone && (apart > letGo || !Awake(k.body) && !m.Chasing && apart > 30f)) { m.gameObject.SetActive(false); gone = true; }
                if (!gone) { if (apart < m.sight + 3f) seen.Add(k.id); continue; }
                if (m) Give(m, k);
                about.RemoveAt(i);
            }
            if (about.Count >= Budget(me)) return;
            // Out on the wide lands (not in the vale, a hamlet or the water), bring one in.
            if (!WideLands.Inside(me.x, me.z) || EnvironmentRules.OnOwnGround(me.x, me.z)) return;
            for (int tries = 0; tries < 4; tries++)
            {
                float a = Random.value * Mathf.PI * 2f, r = Random.Range(near, far);
                Vector3 at = me + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * r;
                if (!Stand(ref at)) continue;
                MonsterKind kind = Choose(at);
                if (kind == null) continue;
                Bring(kind, at);
                return;
            }
        }
        /// <summary>How many may be about here: fewer near the vale, more out in the far reaches and by night.</summary>
        int Budget(Vector3 me)
        {
            int danger = MonsterKinds.Danger(me);
            bool night = VillageClock.Active && (VillageClock.Active.Hour < 6f || VillageClock.Active.Hour >= 19.5f);
            return Mathf.Min(most, 3 + danger + (night ? 2 : 0));
        }
        static bool Awake(MonsterBody b)
        {
            if (b.hours == MonsterHours.Any) return true;
            float h = VillageClock.Active ? VillageClock.Active.Hour : 12f;
            bool night = h < 6f || h >= 19.5f;
            return b.hours == MonsterHours.Night ? night : !night;
        }
        // Somewhere a creature can stand: loaded ground on the lands, dry, not a cliff, out of every safe place, room for it.
        bool Stand(ref Vector3 at)
        {
            if (!WideLands.Inside(at.x, at.z) || EnvironmentRules.OnOwnGround(at.x, at.z) || MonsterSpawner.Safe(at)) return false;
            if (WorldStreamer.Active && !WorldStreamer.Active.Roams(at, 2f)) return false;
            if (!Monster.WildOpen(at) || WideLands.Has(at.x, at.z, LandFlag.Path) || WideLands.Slope(at.x, at.z) > .6f) return false;
            if (!Solidity.Floor(at + Vector3.up * 4f, 1f, 9f, 6f, out float y)) return false;
            at.y = y;
            return Solidity.Room(at + Vector3.up * .05f, .45f, 1.2f);
        }
        /// <summary>A kind fit for this spot: of its land (or of the abandoned house it is by, at night), about at this hour, and
        /// no stronger than the land is dangerous; the rare ones seldom.</summary>
        MonsterKind Choose(Vector3 at)
        {
            Biome land = WideLands.BiomeAt(at.x, at.z);
            int danger = MonsterKinds.Danger(at);
            bool ruin = WideLands.Has(at.x, at.z, LandFlag.Ruin) || NearRuin(at);
            fits.Clear();
            foreach (MonsterKind k in MonsterKinds.All)
            {
                MonsterBody b = k.body;
                if (!Awake(b) || k.level > danger + 1 || k.level < danger - 3) continue;
                bool home = System.Array.IndexOf(b.lands, land) >= 0 || b.ruins && ruin && b.hours != MonsterHours.Day;
                if (!home) continue;
                if (k.form == "golden" && Random.value > .25f) continue;
                if (b.rare && Random.value > .3f) continue;
                fits.Add(k);
            }
            return fits.Count > 0 ? fits[Random.Range(0, fits.Count)] : null;
        }
        static bool NearRuin(Vector3 at)
        {
            if (WideLands.Places == null) return false;
            foreach (WideLandsPlaces.Ruin r in WideLands.Places.ruins) { float dx = at.x - r.x, dz = at.z - r.z; if (dx * dx + dz * dz < 30f * 30f) return true; }
            return false;
        }

        /// <summary>Brings one of a kind in at a point: its body's creature from the pool (or a fresh copy), in its form's
        /// look and size, with its kind's strength.</summary>
        public Monster Bring(MonsterKind kind, Vector3 at)
        {
            int body = MonsterKinds.BodyIndex(kind.body);
            if (body < 0 || body >= bodies.Length || !bodies[body]) return null;
            Monster m = spare.TryGetValue(body, out var stack) && stack.Count > 0 ? stack.Pop() : null;
            if (!m)
            {
                m = Instantiate(bodies[body], transform);
                m.name = bodies[body].name;
            }
            int index = System.Array.IndexOf(MonsterKinds.All, kind);
            Material look = index >= 0 && index < looks.Length ? looks[index] : null;
            if (look)
                foreach (Renderer r in m.GetComponentsInChildren<Renderer>(true))
                {
                    if (m.bar && r.transform.IsChildOf(m.bar)) continue;
                    var materials = r.sharedMaterials;
                    for (int i = 0; i < materials.Length; i++) materials[i] = look;
                    r.sharedMaterials = materials;
                }
            m.transform.localScale = bodies[body].transform.localScale * kind.scale;
            m.Become(kind);
            m.gameObject.SetActive(true);
            m.Revive(at);
            about.Add((m, kind));
            return m;
        }
        void Give(Monster m, MonsterKind k)
        {
            int body = MonsterKinds.BodyIndex(k.body);
            m.gameObject.SetActive(false);
            if (!spare.TryGetValue(body, out var stack)) spare[body] = stack = new Stack<Monster>();
            stack.Push(m);
        }
        /// <summary>Lets every creature about go (the checks, a long jump in time).</summary>
        public void Clear()
        {
            foreach (var (m, k) in about) if (m) Give(m, k);
            about.Clear();
        }
        public void RestoreSeen(IEnumerable<string> ids) { seen.Clear(); if (ids != null) foreach (string id in ids) seen.Add(id); }
        static float Flat(Vector3 v) => Mathf.Sqrt(v.x * v.x + v.z * v.z);
    }
}
