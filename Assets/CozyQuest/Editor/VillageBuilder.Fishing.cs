using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;
using static CozyQuest.Editor.Sculpt;
using Object = UnityEngine.Object;

namespace CozyQuest.Editor
{
    // Fishing: twenty-five fish in six families and the eight baits that draw them, all modelled in vertex colour and
    // kept in the fish catalogue with their icons; the rod in the hand with its float and line; the reeling bar on the
    // HUD; and the pond east of the well, with its banks, reeds, lilies and dock.
    public static partial class VillageBuilder
    {
        const string FishFolder = Root + "/Fishing";
        public const string FishCatalogPath = FishFolder + "/Fish catalogue.asset";
        const string FishIconFolder = IconFolder + "/Fish";

        enum FishBody { Common, Deep, Round, Slim, Pike, Eel, Catfish, Sturgeon, Crayfish }
        enum FishMarks { None, Bars, Spots, Stripe, Patches, Speckles }
        enum TailShape { Forked, Round, Upper, None }
        sealed class FishSpec
        {
            public string id, title;
            public FishFamily family;
            public FishTime time;
            public Seasons seasons;
            public float weight, minCm, maxCm, length;
            public int difficulty;
            public FishBody body;
            public FishMarks marks;
            public Color back, flank, belly, fin, mark;
            public bool bigFins;
        }
        static FishSpec FishOf(string id, string title, FishFamily family, int difficulty, float minCm, float maxCm, FishBody body, float length,
            string back, string flank, string belly, string fin, FishMarks marks = FishMarks.None, string mark = "3A3A30",
            FishTime time = FishTime.Any, Seasons seasons = Seasons.All, float weight = 1f) => new FishSpec
        {
            id = id, title = title, family = family, difficulty = difficulty, minCm = minCm, maxCm = maxCm, body = body, length = length,
            back = Hex(back, .55f), flank = Hex(flank, .7f), belly = Hex(belly, .45f), fin = Hex(fin, .25f), marks = marks, mark = Hex(mark, .5f),
            time = time, seasons = seasons, weight = weight,
        };

        // ---- The fish. Each family comes to its own baits; the time and the season decide who is about.
        static List<FishSpec> FishSpecs()
        {
            const Seasons Sp = Seasons.Spring, Su = Seasons.Summer, Au = Seasons.Autumn, Wi = Seasons.Winter;
            var all = new List<FishSpec>
            {
                // Common: small fry that take almost anything.
                FishOf("minnow", "Minnow", FishFamily.Common, 1, 4, 9, FishBody.Slim, .24f, "6E7F5A", "B9C2A0", "EDE6CF", "A9B08C", FishMarks.Stripe, "4A5540", weight: 6f),
                FishOf("bleak", "Bleak", FishFamily.Common, 1, 8, 15, FishBody.Slim, .27f, "7E97A6", "D6E1E6", "F2F4F0", "C8D2D0", time: FishTime.Day, weight: 4f),
                // Bottom feeders: worms.
                FishOf("loach", "Stone loach", FishFamily.Bottom, 1, 8, 20, FishBody.Eel, .28f, "8A7550", "B5A27A", "E3D8B8", "A89468", FishMarks.Speckles, "4E3E26", weight: 4f),
                FishOf("catfish", "Catfish", FishFamily.Bottom, 3, 30, 90, FishBody.Catfish, .46f, "4E4A3E", "7A7260", "D8CFB8", "5A5446", FishMarks.Speckles, "34302A", FishTime.Night, Su | Au, 1.2f),
                FishOf("bullhead", "Bullhead", FishFamily.Bottom, 2, 10, 25, FishBody.Catfish, .3f, "6A5A3E", "947E58", "E0D2AA", "7A6A4A", FishMarks.Spots, "43372A", weight: 2f),
                FishOf("tench", "Tench", FishFamily.Bottom, 2, 20, 50, FishBody.Deep, .38f, "3E5A36", "7A8A44", "C9B870", "3A4A30", time: FishTime.Twilight, seasons: Sp | Su, weight: 1.5f),
                FishOf("crayfish", "Crayfish", FishFamily.Bottom, 1, 6, 15, FishBody.Crayfish, .26f, "8A3A24", "B0553A", "D8A080", "6A2A1A", seasons: Su | Au, weight: 2.5f),
                // Carp: corn and dough.
                FishOf("carp", "Common carp", FishFamily.Carp, 3, 30, 80, FishBody.Deep, .42f, "5E5A34", "B08A44", "E6CFA0", "8A5A3A", FishMarks.Speckles, "7A5A2A", weight: 3f),
                FishOf("crucian", "Crucian carp", FishFamily.Carp, 2, 10, 30, FishBody.Round, .3f, "6A6A30", "C9A646", "EEDDA8", "A0703A", weight: 3f),
                FishOf("bream", "Bream", FishFamily.Carp, 2, 25, 60, FishBody.Round, .4f, "5A5E4A", "A8A48A", "E0DCCB", "6A6A60", weight: 2.5f),
                FishOf("koi", "Koi", FishFamily.Carp, 3, 30, 70, FishBody.Deep, .42f, "F4F0E8", "F6F2EA", "FFFFFF", "F2E6D8", FishMarks.Patches, "E0522A", FishTime.Day, Sp | Su, .8f),
                FishOf("goldcarp", "Golden carp", FishFamily.Carp, 4, 20, 50, FishBody.Deep, .38f, "E0A020", "F2C040", "FFE8A0", "E8902A", time: FishTime.Day, weight: .4f),
                // Surface feeders: crickets and flies.
                FishOf("trout", "Brown trout", FishFamily.Surface, 3, 25, 60, FishBody.Common, .4f, "6A5A3A", "C0A070", "EEE0C0", "9A7A50", FishMarks.Spots, "8A2A1E", seasons: Sp | Au, weight: 1.5f),
                FishOf("rudd", "Rudd", FishFamily.Surface, 2, 15, 35, FishBody.Common, .32f, "5A6A4A", "D8C070", "F0E8D0", "D8402A", seasons: Su, weight: 2f),
                FishOf("dace", "Dace", FishFamily.Surface, 1, 12, 25, FishBody.Slim, .28f, "6A7A80", "D0DADA", "F4F4EE", "C0C8C0", weight: 4f),
                FishOf("rainbow", "Rainbow trout", FishFamily.Surface, 4, 30, 70, FishBody.Common, .42f, "5A6A50", "D8D0C0", "F4EEE8", "A09A80", FishMarks.Stripe, "E06A7A", seasons: Sp | Au, weight: 1f),
                FishOf("sunfish", "Sunfish", FishFamily.Surface, 2, 10, 22, FishBody.Round, .26f, "4A6A5A", "7AA87A", "F0A040", "5A7A6A", FishMarks.Bars, "3A5A4A", FishTime.Day, Su, 2f),
                // Predators: cut bait.
                FishOf("perch", "Perch", FishFamily.Predator, 2, 15, 40, FishBody.Common, .34f, "4A5A2A", "A8B060", "EEE8C0", "E06A30", FishMarks.Bars, "2E3A1C", weight: 3f),
                FishOf("pike", "Pike", FishFamily.Predator, 4, 50, 120, FishBody.Pike, .54f, "3A4A2E", "6E8040", "E8E4C0", "7A6A3A", FishMarks.Spots, "D8D8A0", seasons: Au | Wi, weight: 1f),
                FishOf("zander", "Zander", FishFamily.Predator, 3, 40, 90, FishBody.Common, .46f, "5A6060", "A8B0A8", "EEEEE4", "7A8078", FishMarks.Bars, "4A5050", FishTime.Twilight, weight: 1.2f),
                FishOf("bass", "Bass", FishFamily.Predator, 3, 25, 60, FishBody.Common, .4f, "3E5A3A", "7AA060", "E8E8C8", "5A7A4A", FishMarks.Stripe, "2E4A2A", seasons: Su, weight: 1.5f),
                FishOf("eel", "Eel", FishFamily.Predator, 4, 40, 100, FishBody.Eel, .52f, "3A3A26", "6A6440", "D8CFA0", "4A4A30", time: FishTime.Night, weight: 1f),
                // The rare ones: berries and glow bait.
                FishOf("moonfish", "Moonfish", FishFamily.Rare, 4, 20, 40, FishBody.Round, .32f, "B8C8E8", "E0E8F8", "FFFFFF", "A8B8F0", FishMarks.Speckles, "FFFFFF", FishTime.Night, weight: 1f),
                FishOf("sturgeon", "Sturgeon", FishFamily.Rare, 5, 80, 200, FishBody.Sturgeon, .58f, "5A5E60", "8A8E88", "E0DCD0", "6A6E70", seasons: Wi | Sp, weight: .6f),
                FishOf("starfin", "Starfin", FishFamily.Rare, 5, 15, 30, FishBody.Common, .32f, "3A7AD0", "6AC0E8", "F8F0D8", "F0A030", FishMarks.Spots, "FFE070", FishTime.Day, weight: .5f),
            };
            foreach (FishSpec f in all) f.bigFins = f.id == "starfin" || f.id == "sunfish" || f.id == "koi" || f.id == "goldcarp";
            // Glossy scales; the moonfish shines.
            all.Find(f => f.id == "moonfish").flank.a = .95f;
            return all;
        }
        /// <summary>The baits, and the families each draws. Worms, crickets and dough are the easy ones; the rest are crafted.</summary>
        static readonly (string id, FishFamily[] draws)[] BaitSpecs =
        {
            ("worm", new[]{ FishFamily.Common, FishFamily.Bottom }),
            ("cricket", new[]{ FishFamily.Common, FishFamily.Surface }),
            ("fly", new[]{ FishFamily.Surface }),
            ("corn", new[]{ FishFamily.Common, FishFamily.Carp }),
            ("dough", new[]{ FishFamily.Carp }),
            ("cut", new[]{ FishFamily.Predator }),
            ("berry", new[]{ FishFamily.Rare, FishFamily.Carp }),
            ("glow", new[]{ FishFamily.Rare, FishFamily.Predator }),
        };

        // Piecewise-linear lookup through (t, value) pairs.
        static float Keyed(float t, float[] keys)
        {
            if (t <= keys[0]) return keys[1];
            for (int i = 2; i < keys.Length; i += 2)
                if (t <= keys[i]) return Mathf.Lerp(keys[i - 1], keys[i + 1], (t - keys[i - 2]) / Mathf.Max(1e-5f, keys[i] - keys[i - 2]));
            return keys[keys.Length - 1];
        }
        static float Hash(int a, int b, int seed) { unchecked { int h = a * 73856093 ^ b * 19349663 ^ seed * 83492791; h ^= h >> 13; h *= 1274126177; return (h & 0xFFFF) / 65535f; } }
        static int Seed(string id) { int h = 17; foreach (char c in id) h = h * 31 + c; return h; }

        // ---- A fish, head along +z, back up. Its length is spec.length; its tail is at -z.
        static Mesh FishMesh(FishSpec f)
        {
            if (f.body == FishBody.Crayfish) return CrayfishMesh(f);
            var s = new Sculpt();
            float L = f.length;
            // Half height (as a share of length) and how much wider than tall.
            (float H, float W, float[] profile) = f.body switch
            {
                FishBody.Deep => (.15f, .42f, new[]{ 0f, .26f, .15f, .5f, .35f, .9f, .55f, 1f, .72f, .92f, .86f, .7f, .95f, .4f, 1f, .07f }),
                FishBody.Round => (.2f, .36f, new[]{ 0f, .22f, .12f, .52f, .3f, .92f, .5f, 1f, .7f, .93f, .86f, .68f, .95f, .38f, 1f, .07f }),
                FishBody.Slim => (.1f, .5f, new[]{ 0f, .32f, .2f, .68f, .45f, .95f, .6f, 1f, .78f, .9f, .9f, .64f, .97f, .34f, 1f, .07f }),
                FishBody.Pike => (.085f, .62f, new[]{ 0f, .42f, .2f, .82f, .42f, 1f, .6f, .96f, .74f, .78f, .86f, .5f, .95f, .26f, 1f, .1f }),
                FishBody.Eel => (.042f, .85f, new[]{ 0f, .35f, .1f, .75f, .3f, 1f, .72f, 1f, .88f, .9f, .96f, .62f, 1f, .22f }),
                FishBody.Catfish => (.095f, .95f, new[]{ 0f, .32f, .2f, .66f, .45f, .92f, .66f, 1f, .82f, .95f, .93f, .75f, 1f, .32f }),
                FishBody.Sturgeon => (.075f, .85f, new[]{ 0f, .34f, .2f, .74f, .45f, 1f, .66f, .95f, .8f, .7f, .9f, .4f, 1f, .1f }),
                _ => (.12f, .46f, new[]{ 0f, .28f, .15f, .52f, .35f, .9f, .55f, 1f, .72f, .9f, .86f, .66f, .95f, .38f, 1f, .07f }),
            };
            bool eel = f.body == FishBody.Eel, catfish = f.body == FishBody.Catfish, sturgeon = f.body == FishBody.Sturgeon, pike = f.body == FishBody.Pike;
            float tailAt = eel ? -.5f * L : -.34f * L, head = .5f * L;
            float Height(float t) => H * L * Keyed(t, profile);
            float Width(float t) => Height(t) * W * (catfish ? 1f + .45f * t : pike && t > .8f ? 1.35f : sturgeon && t > .85f ? 1.3f : 1f);
            float Z(float t) => Mathf.Lerp(tailAt, head, t);
            float Sway(float t) => eel ? Mathf.Sin(t * 7f) * .025f * L * (1f - t) : 0f;
            float Lift(float t) => f.body == FishBody.Round || f.body == FishBody.Deep ? .06f * H * L * Mathf.Sin(t * Mathf.PI) : 0f;
            int seed = Seed(f.id);
            Color Paint(float t, float v, int ring, int side)
            {
                Color c = v > 0f ? Color.Lerp(f.flank, f.back, Mathf.SmoothStep(0f, 1f, (v - .05f) / .6f)) : Color.Lerp(f.flank, f.belly, Mathf.SmoothStep(0f, 1f, (-v - .05f) / .5f));
                switch (f.marks)
                {
                    case FishMarks.Bars: if (Mathf.Repeat(t * 6f + .3f, 1f) < .38f && v > -.35f && t > .12f && t < .8f) c = Color.Lerp(c, f.mark, .75f); break;
                    case FishMarks.Spots: if (Hash(ring, side, seed) < .22f && v > -.3f && t < .85f) c = Color.Lerp(c, f.mark, .85f); break;
                    case FishMarks.Stripe: if (Mathf.Abs(v) < .16f && t < .82f) c = Color.Lerp(c, f.mark, .7f); break;
                    case FishMarks.Patches:
                        if (Mathf.Sin(t * 11f + v * 3f + seed % 7) + Mathf.Sin(t * 5f - v * 4f) > .5f && v > -.45f) c = Color.Lerp(c, f.mark, .92f); break;
                    case FishMarks.Speckles: if (Hash(ring, side, seed) < .3f && v > -.4f) c = Color.Lerp(c, f.mark, .45f); break;
                }
                // The gill cover, and a darker lip.
                if (t > .76f && t < .8f && v > -.6f) c = Shade(c, .82f);
                if (t > .97f) c = Shade(c, .75f);
                return c;
            }
            // The body: rings of an egg-shaped section, a point at the snout.
            const int rings = 22, sides = 16;
            var ids = new int[rings + 1, sides];
            for (int r = 0; r <= rings; r++)
            {
                float t = r / (float)rings;
                float h = Height(t), w = Width(t), z = Z(t), x0 = Sway(t), y0 = Lift(t);
                for (int k = 0; k < sides; k++)
                {
                    float a = k * Mathf.PI * 2f / sides, v = Mathf.Sin(a);
                    float y = v > 0f ? h * v : h * .88f * v;
                    // A catfish and a sturgeon are flat below.
                    if ((catfish || sturgeon) && v < 0f) y *= .7f;
                    ids[r, k] = s.Point(new Vector3(x0 + w * Mathf.Cos(a), y0 + y, z), Paint(t, v, r, k));
                }
            }
            for (int r = 0; r < rings; r++)
                for (int k = 0; k < sides; k++) { int n = (k + 1) % sides; s.Quad(ids[r, k], ids[r + 1, k], ids[r + 1, n], ids[r, n]); }
            int nose = s.Point(new Vector3(Sway(1f), Lift(1f) - .1f * Height(.9f), head + .012f * L), Shade(f.flank, .7f));
            for (int k = 0; k < sides; k++) s.Triangle(ids[rings, k], nose, ids[rings, (k + 1) % sides]);
            int tail = s.Point(new Vector3(Sway(0f), Lift(0f), tailAt - .004f), f.flank);
            for (int k = 0; k < sides; k++) s.Triangle(ids[0, (k + 1) % sides], tail, ids[0, k]);
            Vector3 Surface(float t, float v, float side) => new Vector3(Sway(t) + side * Width(t) * Mathf.Sqrt(Mathf.Max(0f, 1f - v * v)), Lift(t) + Height(t) * v, Z(t));

            // Eyes, a little proud of the head.
            float eyeT = eel ? .95f : pike ? .87f : .88f, eyeR = Mathf.Max(.0075f, (f.body == FishBody.Round ? .024f : .018f) * L * (sturgeon || catfish ? .7f : 1f));
            Color iris = f.id == "tench" ? Hex("C0402A", .6f) : f.id == "moonfish" ? Hex("FFFFFF", .9f) : Hex("E8D8A0", .6f), pupil = Hex("1A1612", .9f);
            var rng = new System.Random(seed);
            foreach (float side in new[]{ -1f, 1f })
            {
                Vector3 at = Surface(eyeT, .28f, side) + new Vector3(side * eyeR * .25f, 0, 0);
                s.Blob(at, new Vector3(eyeR * .5f, eyeR, eyeR), 8, 5, rng, d => iris, .01f);
                s.Blob(at + new Vector3(side * eyeR * .35f, 0, eyeR * .08f), new Vector3(eyeR * .3f, eyeR * .62f, eyeR * .62f), 8, 5, rng, d => pupil, .01f);
            }
            Color finRoot = f.fin, finTip = Color.Lerp(f.fin, Color.white, .25f);
            finTip.a = f.fin.a;
            float fins = f.bigFins ? 1.5f : 1f;
            // The tail.
            TailShape shape = eel ? TailShape.None : catfish || f.id == "tench" || f.id == "loach" ? TailShape.Round : sturgeon ? TailShape.Upper : TailShape.Forked;
            float th = Mathf.Max(Height(0f) * 2.6f, H * L * 1.05f) * fins, tl = .17f * L * (f.bigFins ? 1.25f : 1f);
            Vector3 root = new Vector3(Sway(0f), Lift(0f), tailAt + .015f * L);
            switch (shape)
            {
                case TailShape.Forked:
                    Fan(s, root, new[]{ new Vector3(0, th * .28f, tailAt), new Vector3(0, th, tailAt - tl), new Vector3(0, th * .3f, tailAt - tl * .62f), new Vector3(0, 0, tailAt - tl * .5f),
                        new Vector3(0, -th * .3f, tailAt - tl * .62f), new Vector3(0, -th, tailAt - tl), new Vector3(0, -th * .28f, tailAt) }, finRoot, finTip); break;
                case TailShape.Round:
                    var arc = new List<Vector3>();
                    for (int i = 0; i <= 8; i++) { float a = Mathf.Lerp(-1.2f, 1.2f, i / 8f); arc.Add(new Vector3(0, Mathf.Sin(a) * th * .75f, tailAt - Mathf.Cos(a) * tl * .9f)); }
                    Fan(s, root, arc.ToArray(), finRoot, finTip); break;
                case TailShape.Upper:
                    Fan(s, root, new[]{ new Vector3(0, th * .2f, tailAt), new Vector3(0, th * 1.1f, tailAt - tl * 1.2f), new Vector3(0, th * .2f, tailAt - tl * .55f),
                        new Vector3(0, -th * .45f, tailAt - tl * .55f), new Vector3(0, -th * .2f, tailAt) }, finRoot, finTip); break;
            }
            // Fins along the back and under the tail: a strip from base to tip.
            void Ridge(float from, float to, float height, bool below, float sweep)
            {
                var bases = new List<Vector3>(); var tips = new List<Vector3>();
                for (int i = 0; i <= 6; i++)
                {
                    float t = Mathf.Lerp(from, to, i / 6f), u = i / 6f;
                    Vector3 b = Surface(t, below ? -.97f : .97f, 0f);
                    float rise = height * H * L * (eel ? 1f : Mathf.Sin(Mathf.Lerp(.25f, 1f, 1f - u) * Mathf.PI * .5f + .2f)) * fins;
                    bases.Add(b); tips.Add(b + new Vector3(0, below ? -rise : rise, -sweep * rise));
                }
                Strip(s, bases.ToArray(), tips.ToArray(), finRoot, finTip);
            }
            if (eel) { Ridge(.02f, .62f, 1.1f, false, .2f); Ridge(.02f, .48f, 1f, true, .2f); }
            else if (pike) { Ridge(.08f, .26f, 1.1f, false, .5f); Ridge(.08f, .24f, 1f, true, .5f); }
            else if (sturgeon) { Ridge(.1f, .24f, .9f, false, .5f); Ridge(.1f, .22f, .7f, true, .5f); }
            else
            {
                Ridge(f.body == FishBody.Slim ? .38f : .34f, f.id == "perch" || f.id == "zander" || f.id == "bass" || f.id == "starfin" ? .72f : .64f, f.body == FishBody.Round ? .55f : .75f, false, .45f);
                Ridge(.12f, .3f, .55f, true, .45f);
            }
            // Pectoral and pelvic fins, a pair of each.
            foreach (float side in new[]{ -1f, 1f })
            {
                Vector3 pec = Surface(.72f, -.45f, side);
                float pl = .12f * L * fins;
                Fan(s, pec + new Vector3(0, 0, .01f * L), new[]{ pec + new Vector3(side * pl * .3f, pl * .15f, -pl * .2f), pec + new Vector3(side * pl * .5f, -pl * .15f, -pl * .95f),
                    pec + new Vector3(side * pl * .15f, -pl * .45f, -pl * .7f), pec + new Vector3(side * .002f, -pl * .2f, -pl * .1f) }, finRoot, finTip);
                if (eel) continue;
                Vector3 pel = Surface(.5f, -.85f, side);
                float vl = .09f * L * fins;
                Fan(s, pel + new Vector3(0, 0, .01f * L), new[]{ pel + new Vector3(side * vl * .2f, 0, -vl * .1f), pel + new Vector3(side * vl * .45f, -vl * .5f, -vl * .9f),
                    pel + new Vector3(side * .002f, -vl * .7f, -vl * .6f) }, finRoot, finTip);
            }
            // Whiskers for the catfish and the sturgeon; the sturgeon's bony plates.
            if (catfish || sturgeon)
            {
                Color barbel = Shade(f.back, 1.2f);
                int count = sturgeon ? 4 : 6;
                for (int i = 0; i < count; i++)
                {
                    float side = i % 2 == 0 ? -1f : 1f, n = i / 2;
                    Vector3 from = sturgeon ? new Vector3(side * (.012f + n * .01f) * L, Lift(.93f) - Height(.93f) * .6f, Z(.93f))
                        : new Vector3(side * Width(.97f) * (n == 0 ? .9f : .5f), Lift(.97f) + (n == 0 ? .1f : -.6f) * Height(.97f), Z(.97f));
                    float reach = sturgeon ? .05f * L : n == 0 ? .3f * L : .12f * L;
                    Vector3 to = from + new Vector3(side * reach * .7f, -reach * .25f, -reach * .6f);
                    s.Tube(Curve(from, from + new Vector3(side * reach * .5f, 0, reach * .1f), to, 6), t => Mathf.Lerp(.0035f, .0012f, t) * L / .4f, 4, t => barbel, false);
                }
            }
            if (sturgeon)
            {
                Color bone = Hex("D8D4C4", .4f);
                for (int i = 0; i < 12; i++)
                {
                    float t = Mathf.Lerp(.25f, .82f, i / 11f);
                    foreach ((float v, float side) in new[]{ (1f, 0f), (.1f, -1f), (.1f, 1f) })
                        s.Blob(Surface(t, v, side), new Vector3(.009f, .007f, .012f) * L / .5f, 5, 3, rng, d => bone, .1f);
                }
            }
            return s.Build(f.id);
        }
        // A fin fanned out from a root point to an edge, built on both faces, its rays a shade darker.
        static void Fan(Sculpt s, Vector3 root, Vector3[] edge, Color rootColor, Color tipColor)
        {
            for (int face = 0; face < 2; face++)
            {
                int centre = s.Point(root, rootColor);
                var rim = new int[edge.Length];
                for (int i = 0; i < edge.Length; i++) rim[i] = s.Point(edge[i], i % 2 == 0 ? tipColor : Shade(tipColor, .88f));
                for (int i = 0; i < edge.Length - 1; i++)
                    if (face == 0) s.Triangle(centre, rim[i], rim[i + 1]); else s.Triangle(centre, rim[i + 1], rim[i]);
            }
        }
        // A strip fin from a row of base points to a row of tip points, both faces.
        static void Strip(Sculpt s, Vector3[] bases, Vector3[] tips, Color rootColor, Color tipColor)
        {
            for (int face = 0; face < 2; face++)
            {
                var b = new int[bases.Length]; var t = new int[tips.Length];
                for (int i = 0; i < bases.Length; i++) { b[i] = s.Point(bases[i], rootColor); t[i] = s.Point(tips[i], i % 2 == 0 ? tipColor : Shade(tipColor, .88f)); }
                for (int i = 0; i < bases.Length - 1; i++)
                    if (face == 0) s.Quad(b[i], t[i], t[i + 1], b[i + 1]); else s.Quad(b[i], b[i + 1], t[i + 1], t[i]);
            }
        }
        // A crayfish: a smooth shell, a curled, banded tail with its fan, two big claws, legs and long feelers.
        static Mesh CrayfishMesh(FishSpec f)
        {
            var s = new Sculpt(); var rng = new System.Random(5);
            float L = f.length;
            Color shell = f.back, light = f.flank, under = f.belly, dark = f.fin, eye = Hex("141010", .9f);
            s.Pillow(new Vector3(0, .05f * L, .1f * L), new Vector3(.08f * L, .065f * L, .15f * L), 2.6f, 12, 8, d => d.y > 0f ? Color.Lerp(light, shell, d.y) : under);
            s.Tube(new[]{ new Vector3(0, .06f * L, .24f * L), new Vector3(0, .055f * L, .3f * L), new Vector3(0, .05f * L, .34f * L) }, t => Mathf.Lerp(.02f, .003f, t) * L, 6, t => shell);
            for (int i = 0; i < 6; i++)
            {
                float z = -.06f * L - i * .055f * L, r = Mathf.Lerp(.075f, .04f, i / 5f) * L;
                s.Pillow(new Vector3(0, .045f * L - i * .004f * L, z), new Vector3(r, r * .7f, .034f * L), 2.4f, 10, 6, d => d.y > 0f ? (i % 2 == 0 ? shell : Shade(shell, .9f)) : under);
            }
            float fanZ = -.06f * L - 6 * .055f * L;
            for (int i = -2; i <= 2; i++)
                Fan(s, new Vector3(i * .01f * L, .03f * L, fanZ + .02f * L), new[]{ new Vector3(i * .035f * L - .018f * L, .02f * L, fanZ - .07f * L),
                    new Vector3(i * .035f * L, .022f * L, fanZ - .085f * L), new Vector3(i * .035f * L + .018f * L, .02f * L, fanZ - .07f * L) }, shell, light);
            foreach (float side in new[]{ -1f, 1f })
            {
                // Arm and claw.
                Vector3 shoulder = new Vector3(side * .06f * L, .03f * L, .2f * L), elbow = shoulder + new Vector3(side * .1f * L, 0, .08f * L), wrist = elbow + new Vector3(-side * .02f * L, .01f * L, .12f * L);
                s.Tube(new[]{ shoulder, elbow, wrist }, t => .016f * L, 6, t => shell);
                s.Blob(wrist + new Vector3(0, 0, .06f * L), new Vector3(.04f, .026f, .085f) * L, 10, 6, rng, d => d.y > 0 ? shell : light, .05f);
                s.Blob(wrist + new Vector3(-side * .03f * L, 0, .13f * L), new Vector3(.018f, .016f, .06f) * L, 8, 5, rng, d => dark, .05f);
                s.Blob(wrist + new Vector3(side * .015f * L, 0, .13f * L), new Vector3(.014f, .014f, .055f) * L, 8, 5, rng, d => dark, .05f);
                // Four walking legs.
                for (int k = 0; k < 4; k++)
                {
                    Vector3 hip = new Vector3(side * .06f * L, 0, (.14f - k * .05f) * L);
                    s.Tube(new[]{ hip, hip + new Vector3(side * .07f * L, .03f * L, -.01f * L), hip + new Vector3(side * .12f * L, -.04f * L, -.03f * L) }, t => .006f * L, 4, t => shell, false);
                }
                // Feelers and eyes.
                Vector3 socket = new Vector3(side * .025f * L, .08f * L, .25f * L);
                s.Tube(Curve(socket, socket + new Vector3(side * .12f * L, .06f * L, .25f * L), socket + new Vector3(side * .3f * L, 0, .18f * L), 8), t => Mathf.Lerp(.005f, .0015f, t) * L, 4, t => dark, false);
                s.Blob(socket + new Vector3(side * .01f * L, .012f * L, -.01f * L), Vector3.one * .012f * L, 6, 4, rng, d => eye, .02f);
            }
            return s.Build("crayfish");
        }

        // ---- Baits, each the size of a thumb, sitting on the ground.
        static Mesh BaitMesh(string id)
        {
            var s = new Sculpt(); var rng = new System.Random(Seed(id));
            switch (id)
            {
                case "worm":
                {
                    Color pink = Hex("D98A84", .45f), ring = Hex("C06A66", .45f), soil = Hex("5A4028", .05f), soilLight = Hex("7A5A38", .05f);
                    s.Blob(new Vector3(0, .012f, 0), new Vector3(.06f, .018f, .05f), 10, 5, rng, d => d.y > .3f ? soilLight : soil, .2f);
                    var coil = new List<Vector3>();
                    for (int i = 0; i <= 26; i++) { float a = i * .5f, r = .045f - i * .0011f; coil.Add(new Vector3(Mathf.Cos(a) * r, .026f + i * .0009f + Mathf.Sin(i * 1.3f) * .002f, Mathf.Sin(a) * r)); }
                    s.Tube(coil.ToArray(), t => .0075f * (1f - .35f * Mathf.Abs(t - .5f) * 2f), 6, t => Mathf.Repeat(t * 13f, 1f) < .2f || (t > .3f && t < .36f) ? ring : pink);
                    break;
                }
                case "cricket":
                {
                    Color body = Hex("5A4A28", .5f), light = Hex("8A7A40", .45f), leg = Hex("4A3A20", .4f), eye = Hex("141008", .9f);
                    s.Blob(new Vector3(0, .018f, -.01f), new Vector3(.014f, .013f, .03f), 10, 6, rng, d => d.y > 0 ? body : light, .05f);
                    s.Blob(new Vector3(0, .022f, .026f), new Vector3(.012f, .012f, .012f), 8, 5, rng, d => body, .05f);
                    foreach (float side in new[]{ -1f, 1f })
                    {
                        s.Tube(new[]{ new Vector3(side * .01f, .02f, -.012f), new Vector3(side * .026f, .04f, -.03f), new Vector3(side * .03f, .004f, -.05f) }, t => .003f, 4, t => leg, false);
                        s.Tube(new[]{ new Vector3(side * .008f, .012f, .01f), new Vector3(side * .022f, .01f, .02f), new Vector3(side * .026f, 0f, .024f) }, t => .0018f, 4, t => leg, false);
                        s.Tube(Curve(new Vector3(side * .005f, .03f, .036f), new Vector3(side * .02f, .05f, .07f), new Vector3(side * .04f, .045f, .1f), 6), t => .0009f, 3, t => leg, false);
                        s.Blob(new Vector3(side * .008f, .027f, .032f), Vector3.one * .0035f, 6, 4, rng, d => eye, .02f);
                        s.Leaf(new[]{ new Vector3(side * .004f, .03f, .012f), new Vector3(side * .008f, .031f, -.02f), new Vector3(side * .006f, .026f, -.05f) }, Vector3.up, t => .008f * Arch(t, .5f), .2f, (t, e) => light);
                    }
                    break;
                }
                case "fly":
                {
                    Color steel = Hex("8A9098", .9f), wrap = Hex("B83A2A", .4f), hackle = Hex("C89A58", .2f), wing = Hex("E8E0D0", .3f), bead = Hex("D8B040", .9f);
                    s.Tube(Curve(new Vector3(0, .04f, .03f), new Vector3(0, .042f, -.03f), new Vector3(0, .01f, -.03f), 8), t => .0022f, 4, t => steel, false);
                    s.Tube(Curve(new Vector3(0, .01f, -.03f), new Vector3(0, -.005f, -.01f), new Vector3(0, .012f, .0f), 6), t => .0022f, 4, t => steel, false);
                    // The body is wound along the hook's shank.
                    s.place = Matrix4x4.TRS(new Vector3(0, .041f, .0f), Quaternion.Euler(90, 0, 0), Vector3.one);
                    s.Lathe(new[]{ V(0, -.022f), V(.006f, -.02f), V(.008f, 0f), V(.007f, .02f), V(0, .024f) }, 8, (t, a) => Mathf.Repeat(t * 6f, 1f) < .3f ? bead : wrap);
                    s.place = Matrix4x4.identity;
                    for (int i = 0; i < 12; i++)
                    {
                        float a = i * Mathf.PI * 2f / 12f;
                        s.Tube(new[]{ new Vector3(0, .041f, .022f), new Vector3(Mathf.Cos(a) * .018f, .041f + Mathf.Sin(a) * .018f, .026f) }, t => .0012f, 3, t => hackle, false);
                    }
                    foreach (float side in new[]{ -1f, 1f })
                        s.Leaf(new[]{ new Vector3(side * .002f, .045f, .02f), new Vector3(side * .01f, .058f, -.005f), new Vector3(side * .012f, .06f, -.035f) }, Vector3.right * side, t => .007f * Arch(t, .5f), 0f, (t, e) => wing);
                    s.Blob(new Vector3(0, .041f, .03f), Vector3.one * .005f, 8, 5, rng, d => bead, .02f);
                    break;
                }
                case "corn":
                {
                    Color gold = Hex("F2C23A", .5f), pale = Hex("F8DE7A", .5f), tip = Hex("D89A2A", .4f);
                    for (int i = 0; i < 16; i++)
                    {
                        float a = i * 2.4f, r = .008f + (i % 5) * .007f;
                        Vector3 at = new Vector3(Mathf.Cos(a) * r, .008f + (i / 7) * .009f, Mathf.Sin(a) * r);
                        s.Blob(at, new Vector3(.007f, .006f, .0085f), 6, 4, rng, d => d.y > .4f ? pale : d.z > .5f ? tip : gold, .1f);
                    }
                    break;
                }
                case "dough":
                {
                    Color dough = Hex("E8D4A8", .15f), crust = Hex("D4B478", .12f), flour = Hex("F6EEDC", .1f);
                    s.Blob(new Vector3(0, .026f, 0), new Vector3(.028f, .025f, .028f), 12, 8, rng, d => d.y > .6f ? flour : d.y < -.4f ? crust : dough, .08f);
                    s.Blob(new Vector3(.03f, .014f, .012f), new Vector3(.014f, .013f, .014f), 10, 6, rng, d => dough, .1f);
                    break;
                }
                case "cut":
                {
                    Color flesh = Hex("E89A88", .4f), deep = Hex("C8665A", .35f), skin = Hex("B8C4C8", .85f), scale = Hex("8A98A0", .8f);
                    s.Pillow(new Vector3(0, .018f, 0), new Vector3(.035f, .018f, .024f), 3f, 12, 8, d => d.y > .5f ? (Mathf.Repeat(d.x * 9f, 1f) < .5f ? skin : scale) : d.y < -.5f ? deep : flesh);
                    s.Pillow(new Vector3(.03f, .014f, .025f), new Vector3(.022f, .013f, .017f), 3f, 10, 6, d => d.y > .5f ? skin : flesh);
                    break;
                }
                case "berry":
                {
                    Color red = Hex("B82A3A", .75f), purple = Hex("5A2A6A", .75f), leaf = Hex("5E9A3A", .25f), stem = Hex("6A8A3A", .2f);
                    foreach ((Vector3 at, Color c) in new[]{ (new Vector3(-.014f, .014f, 0f), red), (new Vector3(.014f, .014f, .006f), purple), (new Vector3(0f, .014f, -.02f), red), (new Vector3(.002f, .036f, -.004f), purple) })
                        s.Blob(at, Vector3.one * .014f, 10, 7, rng, d => d.y > .7f ? Shade(c, 1.4f) : c, .05f);
                    s.Leaf(new[]{ new Vector3(.01f, .02f, .02f), new Vector3(.025f, .03f, .035f), new Vector3(.045f, .025f, .045f) }, Vector3.up, t => .014f * Arch(t, .6f), .3f, (t, e) => e < .15f ? stem : leaf);
                    break;
                }
                default: // glow
                {
                    Color core = Hex("F4FFB0", .95f), glow = Hex("C8F070", .9f), fleck = Hex("FFFFFF", 1f);
                    s.Blob(new Vector3(0, .024f, 0), Vector3.one * .024f, 12, 8, rng, d => Hash(Mathf.RoundToInt(d.x * 9f), Mathf.RoundToInt(d.z * 9f + d.y * 30f), 7) < .15f ? fleck : Color.Lerp(glow, core, Mathf.Max(0f, d.y)), .05f);
                    for (int i = 0; i < 5; i++) { float a = i * 1.3f; s.Blob(new Vector3(Mathf.Cos(a) * .034f, .006f, Mathf.Sin(a) * .034f), Vector3.one * .006f, 6, 4, rng, d => glow, .05f); }
                    break;
                }
            }
            return s.Build(id + " bait");
        }

        // ---- The rod: a cork grip with a reel under it, and a long tapered cane. Authored in the held tool's space (the
        // fist at y 0.06, the reel hanging towards +z, which is down while fishing); two pieces, each in its own box.
        static Mesh RodButtMesh()
        {
            var s = new Sculpt();
            Color cork = Hex("C8A06A", .12f), corkDark = Hex("A8804E", .1f), seat = Hex("3A3A40", .7f), brass = Hex("C9A15A", .85f), reel = Hex("5A6A74", .8f), knob = Hex("2A2420", .3f);
            s.Lathe(new[]{ V(0, -.13f), V(.017f, -.128f), V(.021f, -.117f), V(.02f, -.08f), V(.019f, -.02f), V(.017f, .01f), V(.013f, .016f), V(.012f, .09f), V(.016f, .1f), V(.018f, .16f), V(.013f, .21f), V(.011f, .22f), V(0, .222f) }, 10,
                (t, a) => t < .08f ? seat : t > .45f && t < .6f ? seat : Mathf.Repeat(t * 30f, 1f) < .5f ? cork : corkDark);
            // The reel: a round spool across the rod, on a short foot.
            s.Block(new Vector3(0, .05f, .02f), new Vector3(.012f, .03f, .02f), seat);
            s.place = Matrix4x4.TRS(new Vector3(0, .05f, .058f), Quaternion.Euler(0, 0, 90), Vector3.one);
            s.Lathe(new[]{ V(0, -.02f), V(.034f, -.02f), V(.036f, -.016f), V(.036f, -.012f), V(.026f, -.01f), V(.026f, .01f), V(.036f, .012f), V(.036f, .016f), V(.034f, .02f), V(0, .02f) }, 14,
                (t, a) => t > .35f && t < .65f ? Hex("E8E0C8", .3f) : Odd(a, 14) ? reel : Shade(reel, 1.15f));
            s.place = Matrix4x4.identity;
            s.Tube(new[]{ new Vector3(.02f, .05f, .058f), new Vector3(.03f, .05f, .058f), new Vector3(.03f, .076f, .07f) }, t => .003f, 5, t => brass, false);
            s.Blob(new Vector3(.034f, .078f, .071f), new Vector3(.006f, .008f, .006f), 6, 4, new System.Random(3), d => knob, .02f);
            return s.Build("Rod butt");
        }
        public const float RodTop = 2.05f;
        static Mesh RodShaftMesh()
        {
            var s = new Sculpt();
            Color cane = Hex("B88A4A", .45f), whip = Hex("C49A58", .5f), thread = Hex("8A2A22", .5f), ring = Hex("C8CDD0", .9f), tip = Hex("E8E4D8", .5f);
            const float from = .215f, to = RodTop;
            var profile = new List<Vector2> { V(0, from), V(.0105f, from) };
            for (int i = 1; i <= 10; i++) { float t = i / 10f; profile.Add(V(Mathf.Lerp(.0105f, .0028f, Mathf.Pow(t, .8f)), Mathf.Lerp(from, to, t))); }
            profile.Add(V(0, to + .004f));
            s.Lathe(profile.ToArray(), 8, (t, a) => t > .96f ? tip : Color.Lerp(cane, whip, t));
            // Line guides: small rings standing off the side the reel hangs on, bound with red thread.
            foreach (float y in new[]{ .45f, .8f, 1.12f, 1.42f, 1.7f, 1.95f })
            {
                float r = Mathf.Lerp(.0105f, .0028f, Mathf.Pow((y - from) / (to - from), .8f));
                s.Lathe(new[]{ V(r + .0005f, y - .012f), V(r + .0016f, y - .01f), V(r + .0016f, y + .01f), V(r + .0005f, y + .012f) }, 8, (t, a) => thread);
                float g = Mathf.Lerp(.009f, .0045f, (y - from) / (to - from));
                s.place = Matrix4x4.TRS(new Vector3(0, y, r + g + .002f), Quaternion.Euler(90, 0, 0), Vector3.one);
                s.Lathe(new[]{ V(g, -.0012f), V(g + .0015f, 0), V(g, .0012f), V(g - .0015f, 0), V(g, -.0012f) }, 8, (t, a) => ring);
                s.place = Matrix4x4.identity;
                s.Tube(new[]{ new Vector3(0, y - .006f, r), new Vector3(0, y, r + .002f + g * .2f) }, t => .0009f, 3, t => ring, false);
            }
            return s.Build("Rod shaft");
        }
        // ---- The hammer: a hickory handle with a leather grip, and an iron head across it, striking face towards +x (the
        // way the axe's blade leads) and a split claw behind.
        static Mesh HammerHandleMesh()
        {
            var s = new Sculpt();
            Color ash = Hex("C8955E", .18f), grain = Hex("A06C3C", .12f), leather = Hex("6E4631", .1f), stitch = Hex("8C5E3F", .1f);
            s.Lathe(new[]{ V(0, -.13f), V(.02f, -.128f), V(.024f, -.115f), V(.021f, -.1f), V(.019f, .1f), V(.016f, .3f), V(.018f, .44f), V(.017f, .48f), V(0, .482f) }, 10,
                (t, a) => Mix(ash, grain, .5f + .5f * Mathf.Sin(a * 3f + t * 21f)));
            for (int band = 0; band < 5; band++)
            {
                float low = -.1f + band * .036f;
                s.Lathe(new[]{ V(.0205f, low), V(.0235f, low + .004f), V(.0238f, low + .03f), V(.0205f, low + .034f) }, 10, (t, a) => band % 2 == 0 ? leather : stitch);
            }
            return s.Build("Hammer handle");
        }
        static Mesh HammerHeadMesh()
        {
            var s = new Sculpt();
            Color iron = Hex("50555C", .55f), face = Hex("B8BEC4", .9f), dark = Hex("3A3E44", .5f), wedge = Hex("8A6A40", .2f);
            // The eye round the top of the handle.
            s.Pillow(new Vector3(0, .5f, 0), new Vector3(.03f, .034f, .026f), 3f, 12, 8, d => iron);
            // Neck and striking face along +x.
            s.place = Matrix4x4.TRS(new Vector3(.02f, .5f, 0), Quaternion.Euler(0, 0, -90), Vector3.one);
            s.Lathe(new[]{ V(0, 0f), V(.02f, 0f), V(.018f, .03f), V(.021f, .055f), V(.026f, .062f), V(.026f, .085f), V(.023f, .09f), V(0, .091f) }, 12, (t, a) => t > .85f ? face : iron);
            s.place = Matrix4x4.identity;
            // The claw: two tines curving down and back, towards -x.
            foreach (float side in new[]{ -1f, 1f })
                s.Tube(Curve(new Vector3(-.02f, .51f, side * .008f), new Vector3(-.08f, .515f, side * .012f), new Vector3(-.105f, .47f, side * .016f), 7),
                    t => Mathf.Lerp(.013f, .004f, t), 6, t => t > .8f ? dark : iron);
            s.Block(new Vector3(0, .536f, 0), new Vector3(.03f, .006f, .012f), wedge);
            return s.Build("Hammer head");
        }
        // ---- Stone: a couple of broken grey chunks.
        static Mesh StoneMesh()
        {
            var s = new Sculpt(); var rng = new System.Random(77);
            Color grey = Hex("7C7F84", .15f), light = Hex("A2A6AA", .15f), dark = Hex("5A5D62", .1f), fleck = Hex("D0D4D8", .3f);
            Color Paint(Vector3 d) => Hash(Mathf.RoundToInt(d.x * 7f), Mathf.RoundToInt(d.z * 7f + d.y * 20f), 3) < .12f ? fleck : d.y > .5f ? light : d.y < -.3f ? dark : grey;
            s.Pillow(new Vector3(-.03f, .07f, 0), new Vector3(.1f, .07f, .085f), 2.8f, 12, 8, Paint);
            s.Pillow(new Vector3(.09f, .05f, .03f), new Vector3(.065f, .05f, .06f), 2.6f, 10, 6, Paint);
            s.Pillow(new Vector3(.02f, .035f, -.09f), new Vector3(.05f, .035f, .045f), 2.4f, 10, 6, Paint);
            return s.Build("Stone");
        }
        // The float: red over white, on a short quill.
        static Mesh BobberMesh()
        {
            var s = new Sculpt();
            Color red = Hex("D8402A", .6f), white = Hex("F4F0E6", .5f), quill = Hex("E8D8A0", .3f);
            s.Lathe(new[]{ V(0, -.05f), V(.012f, -.045f), V(.026f, -.02f), V(.03f, 0f), V(.026f, .02f), V(.012f, .04f), V(0, .045f) }, 12, (t, a) => t > .45f ? red : white);
            s.Lathe(new[]{ V(0, .04f), V(.004f, .042f), V(.003f, .08f), V(0, .082f) }, 6, (t, a) => quill);
            return s.Build("Fishing float");
        }

        // ---- The catalogue: meshes kept inside the asset, and an icon for every fish and bait.
        [MenuItem("CozyQuest/Rebuild fish catalogue")]
        public static void RebuildFishMenu() { LoadPalette(); BuildFishCatalog(); AssetDatabase.SaveAssets(); }
        static FishCatalog BuildFishCatalog()
        {
            if (!palette.ContainsKey(CraftMat)) CraftMaterials();
            Directory.CreateDirectory(FishFolder); Directory.CreateDirectory(FishIconFolder);
            var catalog = AssetDatabase.LoadAssetAtPath<FishCatalog>(FishCatalogPath);
            if (!catalog) { catalog = ScriptableObject.CreateInstance<FishCatalog>(); AssetDatabase.CreateAsset(catalog, FishCatalogPath); }
            var kept = new Dictionary<string, Mesh>();
            foreach (Object sub in AssetDatabase.LoadAllAssetRepresentationsAtPath(FishCatalogPath)) if (sub is Mesh mesh) kept[mesh.name] = mesh;
            var used = new HashSet<string>();
            Mesh Keep(string name, Mesh mesh)
            {
                mesh.name = name; used.Add(name);
                if (kept.TryGetValue(name, out Mesh saved)) { Refill(saved, mesh); Object.DestroyImmediate(mesh); mesh = saved; EditorUtility.SetDirty(saved); }
                else { AssetDatabase.AddObjectToAsset(mesh, catalog); kept[name] = mesh; }
                mesh.colors32 = mesh.colors32;
                return mesh;
            }
            var fish = new List<FishType>();
            foreach (FishSpec f in FishSpecs())
                fish.Add(new FishType { id = f.id, title = f.title, family = f.family, time = f.time, seasons = f.seasons, weight = f.weight, minCm = f.minCm, maxCm = f.maxCm,
                    difficulty = f.difficulty, mesh = Keep(f.id + " fish", FishMesh(f)) });
            var baits = new List<BaitType>();
            var baitMeshes = new List<Mesh>();
            foreach (var (id, draws) in BaitSpecs) { baits.Add(new BaitType { id = id, draws = draws }); baitMeshes.Add(Keep(id + " bait", BaitMesh(id))); }
            foreach (var pair in kept) if (!used.Contains(pair.Key)) Object.DestroyImmediate(pair.Value, true);
            // Fish side on, head to the right, a little from above; baits as they sit.
            Quaternion side = Quaternion.AngleAxis(8f, Vector3.forward) * Quaternion.AngleAxis(-22f, Vector3.right) * Quaternion.AngleAxis(90f, Vector3.up);
            var shots = new List<(Mesh, string, Quaternion)>();
            foreach (FishType f in fish) shots.Add((f.mesh, FishIconFolder + "/" + f.id + ".png", f.id == "crayfish" ? Quaternion.AngleAxis(-35f, Vector3.right) * Quaternion.AngleAxis(60f, Vector3.up) : side));
            for (int i = 0; i < baits.Count; i++) shots.Add((baitMeshes[i], FishIconFolder + "/bait " + baits[i].id + ".png", Quaternion.AngleAxis(-8f, Vector3.forward) * Quaternion.AngleAxis(-30f, Vector3.right)));
            BakeMeshIcons(shots, 128);
            foreach (FishType f in fish) f.icon = AssetDatabase.LoadAssetAtPath<Sprite>(FishIconFolder + "/" + f.id + ".png");
            foreach (BaitType b in baits) b.icon = AssetDatabase.LoadAssetAtPath<Sprite>(FishIconFolder + "/bait " + b.id + ".png");
            catalog.fish = fish.ToArray(); catalog.baits = baits.ToArray();
            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssets();
            return catalog;
        }
        // One icon for each mesh, framed tightly, in the same studio light as the other icons.
        static void BakeMeshIcons(List<(Mesh mesh, string path, Quaternion pose)> shots, int size)
        {
            Vector3 look = new Vector3(.6f * Mathf.Cos(25f * Mathf.Deg2Rad), -Mathf.Sin(25f * Mathf.Deg2Rad), .8f * Mathf.Cos(25f * Mathf.Deg2Rad));
            Quaternion view = Quaternion.LookRotation(look, Vector3.up);
            var camera = new GameObject("Icon camera") { hideFlags = HideFlags.HideAndDontSave }.AddComponent<Camera>();
            camera.orthographic = true; camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = Color.clear;
            camera.allowHDR = false; camera.allowMSAA = false; camera.nearClipPlane = .01f; camera.farClipPlane = 20f;
            var data = camera.gameObject.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>(); data.renderPostProcessing = false; data.renderShadows = false;
            camera.transform.rotation = view;
            foreach (var (mesh, path, pose) in shots)
            {
                if (!mesh) continue;
                var model = new GameObject("Icon model") { hideFlags = HideFlags.HideAndDontSave }.transform;
                model.SetPositionAndRotation(IconStudio, view * pose);
                MeshObject("Model", mesh, Vector3.zero, Vector3.one, CraftMat, model).GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
                Frame(camera, model);
                SaveIcon(camera, path, size);
                Object.DestroyImmediate(model.gameObject);
            }
            Object.DestroyImmediate(camera.gameObject);
        }
        // A mesh authored in a tool's space, moved into the unit box of its own bounds, the way the other tool pieces are
        // kept, so the swing check measures the piece and not the air round it.
        static GameObject ToolPiece(string name, Mesh authored, Transform tool)
        {
            Bounds b = authored.bounds;
            Vector3 size = Vector3.Max(b.size, Vector3.one * .001f);
            var vertices = authored.vertices; var normals = authored.normals;
            for (int i = 0; i < vertices.Length; i++)
            {
                vertices[i] = new Vector3((vertices[i].x - b.center.x) / size.x, (vertices[i].y - b.center.y) / size.y, (vertices[i].z - b.center.z) / size.z);
                normals[i] = Vector3.Scale(normals[i], size).normalized;
            }
            authored.vertices = vertices; authored.normals = normals; authored.RecalculateBounds();
            return MeshObject(name, SaveMesh(name, authored), b.center, size, CraftMat, tool);
        }

        // ---- The rod and the hammer in the hand, the float and the line, and a splash.
        static void InstallRodAndHammer(VillagePlayer player, PlayerToolbelt belt)
        {
            belt.hammerHandle = ToolPiece("Hammer handle", HammerHandleMesh(), belt.tool);
            belt.hammerHead = ToolPiece("Hammer head", HammerHeadMesh(), belt.tool);
            belt.rodButt = ToolPiece("Rod butt", RodButtMesh(), belt.tool);
            belt.rodShaft = ToolPiece("Rod shaft", RodShaftMesh(), belt.tool);
            foreach (GameObject piece in new[]{ belt.hammerHandle, belt.hammerHead, belt.rodButt, belt.rodShaft }) piece.SetActive(false);
            InstallHandTools(belt);
        }
        static void InstallFishing(VillagePlayer player, VillageHud hud, FishCatalog catalog)
        {
            var rod = player.GetComponent<FishingRod>() ?? player.gameObject.AddComponent<FishingRod>();
            Transform stale = parent.Find("Fishing gear");
            if (stale) Object.DestroyImmediate(stale.gameObject);
            Transform gear = Group("Fishing gear");
            var bobber = MeshObject("Fishing float", SaveMesh("Fishing float", BobberMesh()), Vector3.zero, Vector3.one, CraftMat, gear);
            NoShadow(bobber); bobber.SetActive(false);
            var lineGo = new GameObject("Fishing line", typeof(LineRenderer)); lineGo.transform.SetParent(gear, false);
            var line = lineGo.GetComponent<LineRenderer>();
            line.useWorldSpace = true; line.positionCount = 2; line.widthMultiplier = .008f; line.numCapVertices = 0;
            line.shadowCastingMode = ShadowCastingMode.Off; line.receiveShadows = false; line.enabled = false;
            var lineMaterial = ShaderMaterial("Fishing line", "Universal Render Pipeline/Unlit");
            lineMaterial.SetColor("_BaseColor", new Color(.93f, .92f, .86f, 1f)); EditorUtility.SetDirty(lineMaterial);
            line.sharedMaterial = lineMaterial;
            // Drops thrown up by the float and the fish.
            var splashGo = new GameObject("Fishing splash"); splashGo.transform.SetParent(gear, false);
            var splash = splashGo.AddComponent<ParticleSystem>();
            splash.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = splash.main;
            main.loop = false; main.playOnAwake = false; main.maxParticles = 200; main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = new ParticleSystem.MinMaxCurve(.35f, .6f); main.startSpeed = 0f; main.gravityModifier = 1f;
            main.startSize = new ParticleSystem.MinMaxCurve(.03f, .055f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(.72f, .88f, .96f, .9f), new Color(.92f, .97f, 1f, 1f));
            var emission = splash.emission; emission.rateOverTime = 0f;
            var shape = splash.shape; shape.enabled = false;
            var splashRenderer = splashGo.GetComponent<ParticleSystemRenderer>();
            splashRenderer.renderMode = ParticleSystemRenderMode.Stretch; splashRenderer.velocityScale = .04f; splashRenderer.lengthScale = 1.4f;
            splashRenderer.sharedMaterial = ShaderMaterial("Water drop", "CozyQuest/Water drop");
            splashRenderer.shadowCastingMode = ShadowCastingMode.Off; splashRenderer.receiveShadows = false;
            rod.bobber = bobber.transform; rod.line = line; rod.splash = splash;
            rod.panel = hud ? BuildReelPanel(hud) : null;
            EditorUtility.SetDirty(rod);
        }
        // The reeling bar to the right of the wanderer, and the card that shows a catch.
        static ReelPanel BuildReelPanel(VillageHud hud)
        {
            Replace(hud, "Reel bar"); Replace(hud, "Catch card");
            var panel = hud.GetComponent<ReelPanel>() ?? hud.gameObject.AddComponent<ReelPanel>();
            RectTransform bar = Panel("Reel bar", hud.transform, new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(210, 60), new Vector2(64, 330));
            Skin(bar, "Panel", 2.4f);
            RectTransform track = Panel("Track", bar, new Vector2(0, 0), new Vector2(0, 0), new Vector2(12, 8), new Vector2(26, 314));
            track.anchorMin = new Vector2(0, 0); track.anchorMax = new Vector2(0, 1); track.offsetMin = new Vector2(12, 8); track.offsetMax = new Vector2(38, -8);
            track.GetComponent<Image>().color = new Color(.36f, .55f, .62f, .85f);
            RectTransform zone = Panel("Zone", track, new Vector2(.5f, 0), new Vector2(.5f, 0), new Vector2(0, 8), new Vector2(26, 80));
            zone.GetComponent<Image>().color = new Color(.55f, .82f, .45f, .85f);
            Image fishIcon = Picture("Fish", track, new Vector2(.5f, 0), new Vector2(0, 150), new Vector2(46, 46));
            RectTransform meterTrack = Panel("Meter track", bar, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-10, 8), new Vector2(12, 314));
            meterTrack.anchorMin = new Vector2(1, 0); meterTrack.anchorMax = new Vector2(1, 1); meterTrack.offsetMin = new Vector2(-22, 8); meterTrack.offsetMax = new Vector2(-10, -8);
            meterTrack.GetComponent<Image>().color = new Color(.2f, .16f, .12f, .45f);
            RectTransform meter = Panel("Meter", meterTrack, Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
            meter.anchorMin = Vector2.zero; meter.anchorMax = new Vector2(1, .3f); meter.offsetMin = meter.offsetMax = Vector2.zero; meter.pivot = new Vector2(.5f, 0);
            meter.GetComponent<Image>().color = new Color(.96f, .78f, .3f, 1f);
            bar.gameObject.SetActive(false);
            // The catch card, high in the middle.
            RectTransform card = Panel("Catch card", hud.transform, new Vector2(.5f, 1), new Vector2(.5f, 1), new Vector2(0, -90), new Vector2(360, 96));
            Skin(card, "Panel", 2.4f);
            Image cardIcon = Picture("Icon", card, new Vector2(0, .5f), new Vector2(56, 0), new Vector2(72, 72));
            Text title = Label("Title", card, "", new Vector2(104, -18), new Vector2(240, 24), 17, FontStyle.Bold); title.color = Ink;
            Text info = Label("Info", card, "", new Vector2(104, -48), new Vector2(240, 36), 13, FontStyle.Normal); info.color = InkMuted;
            title.resizeTextForBestFit = true; title.resizeTextMinSize = 11; title.resizeTextMaxSize = 17;
            card.gameObject.SetActive(false);
            panel.bar = bar; panel.zone = zone; panel.fish = fishIcon.rectTransform; panel.meter = meter; panel.fishIcon = fishIcon;
            panel.card = card; panel.cardIcon = cardIcon; panel.cardTitle = title; panel.cardInfo = info;
            EditorUtility.SetDirty(panel);
            return panel;
        }

        // ---- The pond, in the open meadow east of the well: water with depth in its colour, a muddy bank, stones,
        // reeds, lilies, and a little dock out from the village side. Its edge is walled off with invisible colliders.
        static readonly Vector2 PondCentre = new Vector2(12.1f, .3f);
        static Vector2[] PondOutline()
        {
            var points = new Vector2[40];
            for (int i = 0; i < points.Length; i++)
            {
                float a = i * Mathf.PI * 2f / points.Length;
                float wobble = 1f + .1f * Mathf.Sin(2f * a + .7f) + .06f * Mathf.Sin(3f * a + 1.9f) + .03f * Mathf.Sin(5f * a + .3f);
                points[i] = PondCentre + new Vector2(Mathf.Cos(a) * 3.05f, Mathf.Sin(a) * 2.45f) * wobble;
            }
            return points;
        }
        // The dock runs east from the village side of the pond into the water.
        static readonly Vector3 DockFrom = new Vector3(8.3f, 0, .3f);
        const float DockLength = 2.9f, DockWidth = 1.3f, DockTop = .2f;
        static bool OnDock(Vector2 p) => p.x > DockFrom.x - .3f && p.x < DockFrom.x + DockLength + .1f && Mathf.Abs(p.y - DockFrom.z) < DockWidth * .5f + .1f;
        static Vector2 Along(Vector2[] outline, int i, float push)
        {
            Vector2 p = outline[(i + outline.Length) % outline.Length];
            return p + (p - PondCentre).normalized * push;
        }
        static Bounds PondBounds(float margin)
        {
            Vector2[] outline = PondOutline();
            Vector2 min = outline[0], max = outline[0];
            foreach (Vector2 p in outline) { min = Vector2.Min(min, p); max = Vector2.Max(max, p); }
            return new Bounds(new Vector3((min.x + max.x) * .5f, .5f, (min.y + max.y) * .5f), new Vector3(max.x - min.x + margin * 2f, 2f, max.y - min.y + margin * 2f));
        }
        static FishingWater BuildPond(MeadowFarming field)
        {
            Transform stale = parent.Find("Village pond");
            if (stale) Object.DestroyImmediate(stale.gameObject);
            Transform pond = Group("Village pond");
            float ground = field && field.meadow ? field.meadow.bounds.max.y : 0f;
            pond.position = new Vector3(0, ground, 0);
            Vector2[] outline = PondOutline();
            int n = outline.Length;
            var rng = new System.Random(808);
            // Deep enough over the bed for fish to swim in, under a bank that stands a little above it.
            const float waterY = .1f;

            // The bed under the water, dark in the middle and sandy at the edge.
            var bed = new Sculpt();
            Color mud = Hex("6A5A3A", .1f), deepBed = Hex("2E3A30", .05f), sand = Hex("9A8A5E", .08f);
            const int bands = 8;
            var ring = new int[bands + 1, n];
            for (int b = 0; b <= bands; b++)
                for (int i = 0; i < n; i++)
                {
                    float u = b / (float)bands, scale = 1.04f - u;
                    Vector2 p = PondCentre + (outline[i] - PondCentre) * Mathf.Max(0f, scale);
                    ring[b, i] = bed.Point(new Vector3(p.x, .012f, p.y), u < .15f ? sand : Color.Lerp(mud, deepBed, Mathf.SmoothStep(0f, 1f, (u - .15f) / .6f)));
                }
            for (int b = 0; b < bands; b++) for (int i = 0; i < n; i++) bed.Quad(ring[b, i], ring[b + 1, i], ring[b + 1, (i + 1) % n], ring[b, (i + 1) % n]);
            NoShadow(MeshObject("Pond bed", SaveMesh("Pond bed", bed.Build("Pond bed")), Vector3.zero, Vector3.one, CraftMat, pond));

            // The water: colour and opacity deepen towards the middle; the shader adds the sky, the sun and ripples.
            var water = new Sculpt();
            Color shallow = new Color(.44f, .7f, .66f, .38f), deep = new Color(.15f, .38f, .42f, .76f);
            var waterRing = new int[bands + 1, n];
            for (int b = 0; b <= bands; b++)
                for (int i = 0; i < n; i++)
                {
                    float u = b / (float)bands;
                    Vector2 p = PondCentre + (outline[i] - PondCentre) * Mathf.Max(0f, 1.02f - u);
                    waterRing[b, i] = water.Point(new Vector3(p.x, waterY, p.y), Color.Lerp(shallow, deep, Mathf.SmoothStep(0f, 1f, u * 1.6f)));
                }
            for (int b = 0; b < bands; b++) for (int i = 0; i < n; i++) water.Quad(waterRing[b, i], waterRing[b + 1, i], waterRing[b + 1, (i + 1) % n], waterRing[b, (i + 1) % n]);
            var waterMaterial = ShaderMaterial("Pond water", "CozyQuest/Pond water");
            palette["Pond water"] = waterMaterial;
            var surface = MeshObject("Pond water", SaveMesh("Pond water", water.Build("Pond water")), Vector3.zero, Vector3.one, "Pond water", pond);
            NoShadow(surface); surface.GetComponent<Renderer>().receiveShadows = false;

            // The bank: wet mud at the water, damp earth on the lip, grass beyond. Stones and reeds sit on it.
            var bank = new Sculpt();
            Color wet = Hex("4E3E28", .35f), earth = Hex("7A6242", .06f), grass = Hex("6E8A3A", .04f);
            var rows = new[]{ (-.2f, .06f, wet), (0f, .125f, Color.Lerp(wet, earth, .5f)), (.18f, .1f, earth), (.5f, .006f, grass) };
            var bankIds = new int[rows.Length, n];
            for (int r = 0; r < rows.Length; r++)
                for (int i = 0; i < n; i++)
                {
                    Vector2 p = Along(outline, i, rows[r].Item1 + (r > 0 ? (float)rng.NextDouble() * .05f : 0f));
                    bankIds[r, i] = bank.Point(new Vector3(p.x, rows[r].Item2, p.y), rows[r].Item3);
                }
            // Open where the brook runs in: its own banks carry on down to the water there.
            for (int r = 0; r < rows.Length - 1; r++) for (int i = 0; i < n; i++)
                if (!BrookMouth((outline[i] + outline[(i + 1) % n]) * .5f, BrookBank + .25f)) bank.Quad(bankIds[r, i], bankIds[r, (i + 1) % n], bankIds[r + 1, (i + 1) % n], bankIds[r + 1, i]);
            // Round river stones along the edge, a few big ones, none where the dock meets the bank.
            Color stone = Hex("8E8C84", .2f), stoneLight = Hex("B4B0A4", .2f), moss = Hex("6A8A3A", .05f);
            for (int i = 0; i < n; i++)
            {
                if (rng.NextDouble() < .35) continue;
                Vector2 p = Along(outline, i, .06f + (float)rng.NextDouble() * .12f);
                if (OnDock(p) || BrookMouth(p, BrookBank + .25f)) continue;
                float size = Range(rng, .09f, .18f) * (i % 7 == 0 ? 1.8f : 1f);
                bank.Blob(new Vector3(p.x, .08f, p.y), new Vector3(size, size * .6f, size * Range(rng, .8f, 1.2f)), 9, 6, rng, d => d.y > .55f && i % 3 == 0 ? moss : d.y > .3f ? stoneLight : stone, .15f);
            }
            NoShadow(MeshObject("Pond bank", SaveMesh("Pond bank", bank.Build("Pond bank")), Vector3.zero, Vector3.one, CraftMat, pond));

            // Reeds and cattails in clumps, and lilies on the water.
            var plants = new Sculpt();
            Color reed = Hex("6E9A40", .1f), reedDark = Hex("4E7A30", .1f), reedTip = Hex("A8B860", .1f), cattail = Hex("6A4A2A", .1f);
            Color lily = Hex("4E8A3A", .3f), lilyLight = Hex("7AAE50", .3f), petal = Hex("F4D8E4", .3f), petalWhite = Hex("FAF4E8", .3f), heart = Hex("F2C23A", .4f);
            foreach (int at in new[]{ 3, 4, 11, 12, 13, 24, 25, 32, 33 })
            {
                Vector2 c = Along(outline, at, .05f);
                if (OnDock(c) || BrookMouth(c, BrookBank + .25f)) continue;
                for (int k = 0; k < 9; k++)
                {
                    Vector2 p = c + new Vector2(Range(rng, -.3f, .3f), Range(rng, -.3f, .3f));
                    float h = Range(rng, .55f, 1.05f), lean = Range(rng, -.12f, .12f), turn = Range(rng, 0f, 6.28f);
                    Vector3 root = new Vector3(p.x, .02f, p.y), side = new Vector3(Mathf.Cos(turn), 0, Mathf.Sin(turn));
                    plants.Leaf(Curve(root, root + Vector3.up * h * .55f + side * lean * .3f, root + Vector3.up * h + side * lean, 6), side,
                        t => .016f * (1f - t * .8f), .2f, (t, e) => Color.Lerp(k % 2 == 0 ? reed : reedDark, reedTip, t * t));
                }
            }
            // Cattails among them.
            foreach (int at in new[]{ 3, 12, 24, 33 })
            {
                Vector2 c = Along(outline, at, .1f);
                if (OnDock(c) || BrookMouth(c, BrookBank + .25f)) continue;
                for (int k = 0; k < 3; k++)
                {
                    Vector2 p = c + new Vector2(Range(rng, -.2f, .2f), Range(rng, -.2f, .2f));
                    float h = Range(rng, .8f, 1.1f);
                    Vector3 root = new Vector3(p.x, .02f, p.y);
                    plants.Tube(new[]{ root, root + Vector3.up * h * .5f, root + Vector3.up * h }, t => .005f, 4, t => reedDark, false);
                    plants.place = Matrix4x4.Translate(root + Vector3.up * (h - .02f));
                    plants.Lathe(new[]{ V(0, 0f), V(.018f, .01f), V(.021f, .07f), V(.017f, .11f), V(0, .12f) }, 8, (t, a) => cattail);
                    plants.place = Matrix4x4.identity;
                    plants.Tube(new[]{ root + Vector3.up * (h + .1f), root + Vector3.up * (h + .2f) }, t => .003f, 3, t => reedTip, false);
                }
            }
            for (int i = 0; i < 11; i++)
            {
                float a = Range(rng, 0f, 6.28f), r = Range(rng, .35f, .8f);
                Vector2 p = PondCentre + new Vector2(Mathf.Cos(a) * 3.05f * r, Mathf.Sin(a) * 2.45f * r);
                if (OnDock(p) || Mathf.Abs(p.y - DockFrom.z) < 1.2f && p.x < DockFrom.x + DockLength + 1.5f) continue;
                float size = Range(rng, .14f, .24f), notch = Range(rng, 0f, 6.28f);
                int centre = plants.Point(new Vector3(p.x, waterY + .008f, p.y), lilyLight);
                const int edge = 14;
                var rim = new int[edge + 1];
                for (int k = 0; k <= edge; k++)
                {
                    float angle = notch + .35f + k * (Mathf.PI * 2f - .7f) / edge;
                    rim[k] = plants.Point(new Vector3(p.x + Mathf.Cos(angle) * size, waterY + .006f, p.y + Mathf.Sin(angle) * size), k % 2 == 0 ? lily : Shade(lily, .9f));
                }
                for (int k = 0; k < edge; k++) plants.Triangle(centre, rim[k + 1], rim[k]);
                if (i % 3 == 0)
                {
                    Vector3 f = new Vector3(p.x + Mathf.Cos(notch + 3f) * size * .3f, waterY + .02f, p.y + Mathf.Sin(notch + 3f) * size * .3f);
                    for (int k = 0; k < 8; k++)
                    {
                        float angle = k * Mathf.PI / 4f + (k % 2) * .2f;
                        Vector3 dir = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle));
                        plants.Leaf(new[]{ f, f + dir * .03f + Vector3.up * .025f, f + dir * .055f + Vector3.up * .04f }, Vector3.up, t => .016f * Arch(t, .6f), .4f,
                            (t, e) => i % 2 == 0 ? petal : petalWhite);
                    }
                    plants.Blob(f + Vector3.up * .02f, Vector3.one * .012f, 6, 4, rng, d => heart, .05f);
                }
            }
            NoShadow(MeshObject("Pond plants", SaveMesh("Pond plants", plants.Build("Pond plants")), Vector3.zero, Vector3.one, FoliageMat, pond));

            // The dock: a deck of weathered planks on posts, with a rope rail each side.
            var dock = DockSculpt();
            Color rope = Hex("C8B088", .1f);
            foreach (float side in new[]{ -1f, 1f })
            {
                var sag = new List<Vector3>();
                for (int k = 0; k <= 12; k++)
                {
                    float t = k / 12f, x = Mathf.Lerp(.15f, DockLength - .1f, t);
                    sag.Add(new Vector3(DockFrom.x + x, DockTop + .38f - .08f * Mathf.Sin(Mathf.Repeat(t * 2f, 1f) * Mathf.PI), DockFrom.z + side * (DockWidth * .5f + .02f)));
                }
                dock.Tube(sag.ToArray(), t => .012f, 5, t => rope, false);
            }
            MeshObject("Fishing dock", SaveMesh("Fishing dock", dock.Build("Fishing dock")), Vector3.zero, Vector3.one, CraftMat, pond);
            // Colliders: the deck to stand on, and the rails and end to keep off the water.
            var deck = new GameObject("Dock deck"); deck.transform.SetParent(pond, false);
            var deckBox = deck.AddComponent<BoxCollider>();
            deckBox.center = new Vector3(DockFrom.x + DockLength * .5f, DockTop * .5f, DockFrom.z); deckBox.size = new Vector3(DockLength, DockTop, DockWidth);
            void Wall(string name, Vector3 centre, Vector3 size, float yaw)
            {
                var go = new GameObject(name); go.transform.SetParent(pond, false);
                go.transform.localPosition = centre; go.transform.localRotation = Quaternion.Euler(0, yaw, 0);
                go.AddComponent<BoxCollider>().size = size;
            }
            foreach (float side in new[]{ -1f, 1f }) Wall("Dock rail", new Vector3(DockFrom.x + DockLength * .5f + .15f, .7f, DockFrom.z + side * (DockWidth * .5f + .05f)), new Vector3(DockLength + .3f, 1.4f, .1f), 0f);
            Wall("Dock end", new Vector3(DockFrom.x + DockLength + .05f, .7f, DockFrom.z), new Vector3(.1f, 1.4f, DockWidth + .2f), 0f);
            // The pond's edge, all round except where the dock leaves the bank.
            for (int i = 0; i < n; i++)
            {
                Vector2 a = Along(outline, i, .02f), b = Along(outline, i + 1, .02f);
                if (OnDock((a + b) * .5f) || BrookMouth((a + b) * .5f, .3f)) continue;
                Vector2 mid = (a + b) * .5f, d = b - a;
                Wall("Pond edge", new Vector3(mid.x, .7f, mid.y), new Vector3(d.magnitude + .08f, 1.4f, .12f), -Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
            }
            var fishing = pond.gameObject.AddComponent<FishingWater>();
            fishing.outline = outline; fishing.surface = waterY;
            return fishing;
        }
        static Sculpt DockSculpt()
        {
            var s = new Sculpt(); var rng = new System.Random(809);
            Color plank = Hex("A8845A", .12f), plankDark = Hex("8A6A44", .1f), nail = Hex("4A4A4A", .5f), post = Hex("5E4630", .1f);
            int planks = Mathf.RoundToInt(DockLength / .19f);
            for (int i = 0; i < planks; i++)
            {
                float x = DockFrom.x + (i + .5f) * DockLength / planks;
                s.Block(new Vector3(x, DockTop - .03f + Range(rng, -.004f, .004f), DockFrom.z), new Vector3(DockLength / planks - .015f, .05f, DockWidth + Range(rng, -.04f, .04f)),
                    Quaternion.Euler(0, Range(rng, -1.5f, 1.5f), 0), i % 3 == 0 ? plankDark : plank);
                foreach (float side in new[]{ -1f, 1f }) s.Block(new Vector3(x, DockTop - .004f, DockFrom.z + side * (DockWidth * .5f - .08f)), new Vector3(.02f, .006f, .02f), nail);
            }
            foreach (float side in new[]{ -1f, 1f }) s.Block(new Vector3(DockFrom.x + DockLength * .5f, DockTop - .09f, DockFrom.z + side * (DockWidth * .5f - .1f)), new Vector3(DockLength, .07f, .08f), post);
            int n = 0;
            foreach (float along in new[]{ .15f, DockLength * .5f, DockLength - .1f })
                foreach (float side in new[]{ -1f, 1f })
                {
                    s.place = Matrix4x4.Translate(new Vector3(DockFrom.x + along, 0, DockFrom.z + side * (DockWidth * .5f + .02f)));
                    s.Lathe(new[]{ V(0, -.02f), V(.06f, -.02f), V(.065f, .1f), V(.06f, DockTop + .42f), V(.045f, DockTop + .46f), V(0, DockTop + .47f) }, 9,
                        (t, a) => t > .9f ? Shade(post, 1.2f) : post, .06f, n++);
                }
            s.place = Matrix4x4.identity;
            return s;
        }
        // Grass does not grow in the pond: carpets lose their blades inside it and tufts in it go.
        static void ClearPondGrass(MeadowFarming field)
        {
            if (!field) return;
            Vector2[] outline = PondOutline();
            bool Inside(Vector3 p)
            {
                var q = new Vector3(p.x, 0, p.z);
                Vector2 v = new Vector2(q.x, q.z) - PondCentre;
                // Slightly larger than the water, so the bank covers the blades' feet.
                q = new Vector3(PondCentre.x + v.x / 1.14f, 0, PondCentre.y + v.y / 1.14f);
                bool inside = false;
                for (int i = 0, j = outline.Length - 1; i < outline.Length; j = i++)
                {
                    Vector2 a = outline[i], b = outline[j];
                    if ((a.y > q.z) != (b.y > q.z) && q.x < (b.x - a.x) * (q.z - a.y) / (b.y - a.y) + a.x) inside = !inside;
                }
                return inside;
            }
            foreach (MeshFilter filter in field.grassCarpets)
            {
                if (!filter || !filter.sharedMesh) continue;
                Mesh mesh = filter.sharedMesh;
                var vertices = mesh.vertices; var triangles = mesh.triangles; var kept = new List<int>(triangles.Length);
                bool changed = false;
                for (int i = 0; i < triangles.Length; i += 3)
                {
                    bool inside = false;
                    for (int j = 0; j < 3 && !inside; j++) inside = Inside(filter.transform.TransformPoint(vertices[triangles[i + j]]));
                    if (inside) { changed = true; continue; }
                    kept.Add(triangles[i]); kept.Add(triangles[i + 1]); kept.Add(triangles[i + 2]);
                }
                if (!changed) continue;
                mesh.SetTriangles(kept, 0);
                EditorUtility.SetDirty(mesh);
            }
            var tufts = new List<Transform>();
            foreach (Transform tuft in field.tufts)
            {
                if (!tuft) continue;
                if (Inside(tuft.position)) { Object.DestroyImmediate(tuft.gameObject); continue; }
                tufts.Add(tuft);
            }
            field.tufts = tufts.ToArray();
            // Anything else small growing there: flowers and grass patches not in the tuft list.
            foreach (Transform node in parent.GetComponentsInChildren<Transform>(true))
                if (node && (node.name == "Grass patch" || node.name == "Wildflower" || node.name == "Leafy bush") && Inside(node.position)) Object.DestroyImmediate(node.gameObject);
        }
    }
}
