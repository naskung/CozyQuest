using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using static CozyQuest.Editor.Sculpt;
using Object = UnityEngine.Object;

namespace CozyQuest.Editor
{
    // The brook: a rocky spring under the northern trees, a channel sunk into the meadow with grassy lips, damp banks,
    // river stones and reeds, flowing water that foams round the stones, and a timber footbridge where the east path
    // crosses it. It ends in the pond (BuildPond leaves its bank open there).
    public static partial class VillageBuilder
    {
        const float BrookWater = .09f;
        /// <summary>Whether a point stands in the brook's water (not up on the footbridge over it). For the play check.</summary>
        internal static bool InBrookWater(Vector3 at) => at.y < .15f && FromLine(new Vector2(at.x, at.z), BrookLine, out float along) < BrookHalf(along) && IntoPond(new Vector2(at.x, at.z)) == 0f;
        static float BrookLength => (BrookLine.Count - 1) * .3f;
        // Where the brook's floor lies under its middle, and how much of the pond it has reached (0 outside, 1 well in).
        static float IntoPond(Vector2 p)
        {
            Vector2[] outline = PondOutline();
            bool inside = false;
            for (int i = 0, j = outline.Length - 1; i < outline.Length; j = i++)
            {
                Vector2 a = outline[i], b = outline[j];
                if ((a.y > p.y) != (b.y > p.y) && p.x < (b.x - a.x) * (p.y - a.y) / (b.y - a.y) + a.x) inside = !inside;
            }
            float edge = float.MaxValue;
            for (int i = 0; i < outline.Length; i++) edge = Mathf.Min(edge, Vector2.Distance(p, outline[i]));
            return inside ? Mathf.Clamp01(edge / .6f) : 0f;
        }
        /// <summary>Whether the pond's bank is left open here for the brook to run in.</summary>
        static bool BrookMouth(Vector2 p, float reach) => FromLine(p, BrookLine, out float along) < BrookHalf(along) + reach && along > .8f;

        static void BuildBrook(Transform root)
        {
            Transform brook = Node("Brook", Vector3.zero, root);
            palette["Brook water"] = ShaderMaterial("Brook water", "CozyQuest/Brook water");
            List<Vector2> line = BrookLine;
            int n = line.Count;
            var rng = new System.Random(2207);
            var bank = Crafted(288); var plants = Crafted(301);
            // The channel: eleven strips across, from the meadow at the rim, over a grassy lip and damp bank, down under
            // the water to a sandy, darker bed.
            float[] offset = { 1.45f, 1f, .32f, .04f, -.45f, 0f };
            var ids = new int[n, 11];
            var stones = new List<Vector4>();
            for (int i = 0; i < n; i++)
            {
                float along = i / (float)(n - 1), w = BrookHalf(along);
                Vector2 c = line[i], side = Across(line, i);
                float pond = IntoPond(c);
                for (int k = 0; k < 11; k++)
                {
                    int m = k < 6 ? k : 10 - k;
                    float sign = k < 5 ? -1f : 1f;
                    float from = m == 0 ? w + BrookBank + .45f : m == 1 ? w + BrookBank : m == 2 ? w + .32f : m == 3 ? w + .04f : m == 4 ? w * .55f : 0f;
                    float wobble = m <= 1 ? (Mathf.PerlinNoise(c.x * .9f + k, c.y * .9f) - .5f) * .3f : m == 2 ? (Mathf.PerlinNoise(c.x * 1.7f, c.y * 1.7f + k) - .5f) * .12f : 0f;
                    Vector2 p = c + side * sign * (from + wobble);
                    Color grass = MeadowTone(p.x, p.y);
                    float y; Color col;
                    switch (m)
                    {
                        case 0: y = .004f; col = grass; break;
                        case 1: y = .03f; col = Mix(grass, ArtPalette.GrassMoss, .35f); break;
                        case 2: y = .1f; col = Mix(ArtPalette.EarthDamp, ArtPalette.GrassMoss, Mathf.PerlinNoise(p.x * 2f, p.y * 2f) * .6f); break;
                        case 3: y = .05f; col = ArtPalette.EarthWet; break;
                        case 4: y = -.2f; col = Mix(ArtPalette.EarthDamp, Hex("9A8A5E"), .35f); break;
                        default: y = -.27f; col = Hex("3A4234"); break;
                    }
                    // Into the pond the banks sink under its water and the bed rises to the pond's own.
                    if (pond > 0f) y = Mathf.Lerp(y, m >= 3 ? .015f : .06f, pond);
                    ids[i, k] = bank.Point(new Vector3(p.x, y, p.y), col.Gloss(m == 3 ? .35f : .04f));
                }
                // River stones along the waterline, and now and then one in the stream for the water to break round.
                if (pond < .5f && rng.NextDouble() < .55)
                {
                    float sign = rng.NextDouble() < .5 ? -1f : 1f;
                    Vector2 p = c + side * sign * (w + Range(rng, -.05f, .2f));
                    float size = Range(rng, .08f, .17f) * (rng.NextDouble() < .15 ? 1.8f : 1f);
                    if (!OnBridge(p.x, p.y, .1f)) stones.Add(new Vector4(p.x, .07f, p.y, size));
                }
                if (pond == 0f && i > 8 && i % 7 == 3)
                {
                    Vector2 p = c + side * Range(rng, -w * .5f, w * .5f);
                    if (!OnBridge(p.x, p.y, .3f)) stones.Add(new Vector4(p.x, .02f, p.y, Range(rng, .13f, .2f)));
                }
            }
            for (int i = 0; i < n - 1; i++) for (int k = 0; k < 10; k++) bank.Quad(ids[i, k], ids[i + 1, k], ids[i + 1, k + 1], ids[i, k + 1]);
            foreach (Vector4 st in stones)
            {
                float size = st.w;
                Color grey = Mix(ArtPalette.StoneCool, ArtPalette.StoneWarm, (float)rng.NextDouble()).Gloss(.25f), pale = ArtPalette.StonePale.Gloss(.2f), moss = ArtPalette.StoneMoss.Gloss(.04f);
                bool mossy = rng.NextDouble() < .35;
                bank.Blob(new Vector3(st.x, st.y, st.z), new Vector3(size, size * .62f, size * Range(rng, .8f, 1.25f)), 9, 6, rng, d => mossy && d.y > .55f ? moss : d.y > .25f ? pale : grey, .15f);
            }
            BuildSpring(bank, plants, rng, brook);

            // Reeds and cattails in clumps on the banks, ferns and flowers by the spring.
            for (int i = 6; i < n - 4; i += 5)
            {
                if (rng.NextDouble() < .3) continue;
                float along = i / (float)(n - 1), w = BrookHalf(along);
                float sign = rng.NextDouble() < .5 ? -1f : 1f;
                Vector2 c = line[i] + Across(line, i) * sign * (w + Range(rng, .1f, .3f));
                if (OnBridge(c.x, c.y, .6f) || IntoPond(c) > 0f) continue;
                Reeds(plants, new Vector3(c.x, .04f, c.y), rng, i % 3 == 0);
            }
            MeshObject("Brook banks", SaveMesh("Brook banks", bank.Build("Brook banks")), Vector3.zero, Vector3.one, CraftMat, brook);
            NoShadow(MeshObject("Brook plants", SaveMesh("Brook plants", plants.Build("Brook plants")), Vector3.zero, Vector3.one, FoliageMat, brook));
            SpringFall(brook);

            // The water: flat, a little under the lips, clear at the edges and deep teal in the middle; the shader makes it
            // run downstream (uv.y is metres from the spring) and foam where the vertex says (uv2.x) and along its edges.
            var vertices = new List<Vector3>(); var colors = new List<Color>(); var flow = new List<Vector2>(); var foam = new List<Vector2>(); var tris = new List<int>();
            const int across = 7;
            for (int i = 0; i < n; i++)
            {
                float along = i / (float)(n - 1), w = BrookHalf(along) + .3f;
                Vector2 c = line[i], side = Across(line, i);
                float fade = 1f - IntoPond(c);
                for (int k = 0; k < across; k++)
                {
                    float u = k / (across - 1f) * 2f - 1f;
                    Vector2 p = c + side * u * w;
                    float depth = 1f - u * u;
                    Color col = Color.Lerp(ArtPalette.WaterShallow, ArtPalette.WaterDeep, Mathf.SmoothStep(0f, 1f, depth * 1.2f));
                    col.a *= fade;
                    float froth = 0f;
                    foreach (Vector4 st in stones)
                    {
                        if (st.y > .05f) continue;
                        float d = Vector2.Distance(p, new Vector2(st.x, st.z)) - st.w;
                        froth = Mathf.Max(froth, 1f - Mathf.Clamp01(d / .45f));
                    }
                    froth = Mathf.Max(froth, 1f - Mathf.Clamp01(Vector2.Distance(p, SpringAt + new Vector2(0f, .75f)) / 1.1f));
                    vertices.Add(new Vector3(p.x, BrookWater, p.y)); colors.Add(col.linear); flow.Add(new Vector2(u, along * BrookLength)); foam.Add(new Vector2(froth * fade, w));
                }
            }
            for (int i = 0; i < n - 1; i++) for (int k = 0; k < across - 1; k++)
            {
                int a = i * across + k;
                tris.Add(a); tris.Add(a + across); tris.Add(a + across + 1); tris.Add(a); tris.Add(a + across + 1); tris.Add(a + 1);
            }
            var water = new Mesh { name = "Brook water" };
            water.SetVertices(vertices); water.SetColors(colors); water.SetUVs(0, flow); water.SetUVs(1, foam); water.SetTriangles(tris, 0);
            water.RecalculateNormals(); water.RecalculateBounds();
            var surface = MeshObject("Brook water", SaveMesh("Brook water", water), Vector3.zero, Vector3.one, "Brook water", brook);
            NoShadow(surface); surface.GetComponent<Renderer>().receiveShadows = false;

            // Invisible walls along both lips keep the wanderer out of the water, except under the bridge, whose rails
            // take over, and inside the pond, whose own edge does.
            Transform walls = Node("Brook edge", Vector3.zero, brook);
            Vector2 bridgeMid = (BridgeFrom + BridgeTo) * .5f;
            foreach (float sign in new[]{ -1f, 1f })
                for (int i = 0; i < n - 2; i += 2)
                {
                    float wa = BrookHalf(i / (float)(n - 1)) + .22f, wb = BrookHalf((i + 2) / (float)(n - 1)) + .22f;
                    Vector2 a = line[i] + Across(line, i) * sign * wa, b = line[i + 2] + Across(line, i + 2) * sign * wb;
                    // Near the bridge the wall is laid in short pieces, and only those between its rails are left out, so it
                    // meets the rails with no gap and never reaches under the deck.
                    int pieces = Vector2.Distance((a + b) * .5f, bridgeMid) < 3.5f ? 4 : 1;
                    for (int k = 0; k < pieces; k++)
                    {
                        Vector2 pa = Vector2.Lerp(a, b, k / (float)pieces), pb = Vector2.Lerp(a, b, (k + 1) / (float)pieces), mid = (pa + pb) * .5f, d = pb - pa;
                        if (UnderDeck(mid, .15f) || IntoPond(mid) > .6f) continue;
                        var wall = Node("Brook edge", new Vector3(mid.x, .7f, mid.y), walls);
                        wall.localRotation = Quaternion.Euler(0f, -Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg, 0f);
                        wall.gameObject.AddComponent<BoxCollider>().size = new Vector3(d.magnitude + (pieces > 1 ? .04f : .12f), 1.4f, .14f);
                    }
                }
            // The head of the spring pool, behind which the rocks rise.
            var head = Node("Brook edge", new Vector3(line[0].x, .7f, line[0].y + .1f), walls);
            head.gameObject.AddComponent<BoxCollider>().size = new Vector3(BrookHalf(0f) * 2f + .8f, 1.4f, .3f);
        }
        // A spring welling from a rocky outcrop: boulders with moss and ferns, a thin fall of water into the pool.
        static void BuildSpring(Sculpt rock, Sculpt plants, System.Random rng, Transform brook)
        {
            Vector3 foot = new Vector3(SpringAt.x + .05f, 0f, SpringAt.y + 1.55f);
            void Solid(Vector3 at, Vector3 size, float yaw)
            {
                var node = Node("Spring rocks", foot + at, brook); node.localRotation = Quaternion.Euler(0f, yaw, 0f);
                node.gameObject.AddComponent<BoxCollider>().size = size;
            }
            Solid(new Vector3(0f, .6f, .35f), new Vector3(2.4f, 1.2f, 1.3f), 8f);
            Solid(new Vector3(-1.35f, .4f, -.1f), new Vector3(1.1f, .8f, 1f), -20f);
            Solid(new Vector3(1.4f, .35f, -.2f), new Vector3(1f, .7f, .9f), 35f);
            Boulder(rock, foot + new Vector3(0f, .55f, .35f), new Vector3(2.6f, 1.3f, 1.4f), Quaternion.Euler(0f, 8f, 0f), rng, .35f);
            Boulder(rock, foot + new Vector3(-1.35f, .35f, -.1f), new Vector3(1.2f, .9f, 1.1f), Quaternion.Euler(0f, -20f, 5f), rng, .4f);
            Boulder(rock, foot + new Vector3(1.4f, .3f, -.2f), new Vector3(1.1f, .8f, 1f), Quaternion.Euler(0f, 35f, -4f), rng, .4f);
            Boulder(rock, foot + new Vector3(.2f, 1.2f, .7f), new Vector3(1.4f, .8f, 1f), Quaternion.Euler(0f, -12f, 0f), rng, .3f);
            foreach (Vector3 at in new[]{ new Vector3(-1.9f, .1f, -.9f), new Vector3(1.95f, .12f, -.95f), new Vector3(-.8f, .1f, .95f), new Vector3(1.1f, .1f, 1f) })
                Boulder(rock, foot + at, Vector3.one * Range(rng, .35f, .55f), Quaternion.Euler(0f, Range(rng, 0f, 360f), 0f), rng);
            // Ferns: arching fronds round a crown.
            foreach (Vector3 at in new[]{ new Vector3(-1.1f, .75f, .3f), new Vector3(1.2f, .7f, .25f), new Vector3(-2.1f, 0f, -.4f), new Vector3(2.2f, 0f, -.3f), new Vector3(.6f, 1.55f, .8f) })
                Fern(plants, foot + at, rng);
            foreach (Vector3 at in new[]{ new Vector3(-2.4f, 0f, -1.4f), new Vector3(2.5f, 0f, -1.2f), new Vector3(-1.5f, 0f, -1.9f) })
            {
                plants.At(Matrix4x4.TRS(foot + at, Quaternion.Euler(0f, Range(rng, 0f, 360f), 0f), Vector3.one));
                AppendMesh(plants, FlowerMesh(rng.Next(5)));
                plants.At(Matrix4x4.identity);
            }
        }
        // The spring's fall: over the lip of the northern cliff, down across the rocks into the pool, all foam.
        static void SpringFall(Transform brook)
        {
            Rise north = Rises[0];
            Vector3 lip = north.At(SpringAt.x + .05f, -.16f, north.Tall(SpringAt.x) + .03f);
            var points = new[]{ lip, new Vector3(SpringAt.x + .03f, 1.5f, Mathf.Lerp(lip.z, SpringAt.y + .6f, .55f)), new Vector3(SpringAt.x, BrookWater + .01f, SpringAt.y + .6f) };
            Vector3[] spine = Curve(points[0], points[1], points[2], 7);
            var vertices = new List<Vector3>(); var colors = new List<Color>(); var flow = new List<Vector2>(); var foam = new List<Vector2>(); var tris = new List<int>();
            float down = 0f;
            for (int i = 0; i < spine.Length; i++)
            {
                if (i > 0) down += Vector3.Distance(spine[i], spine[i - 1]);
                float width = Mathf.Lerp(.24f, .42f, i / (spine.Length - 1f));
                foreach (float u in new[]{ -1f, 0f, 1f })
                {
                    vertices.Add(spine[i] + Vector3.right * u * width); colors.Add(new Color(.6f, .8f, .8f, .55f).linear);
                    flow.Add(new Vector2(u, down * 3f)); foam.Add(new Vector2(.85f, width));
                }
            }
            for (int i = 0; i < spine.Length - 1; i++) for (int k = 0; k < 2; k++)
            {
                int a = i * 3 + k;
                tris.Add(a); tris.Add(a + 3); tris.Add(a + 4); tris.Add(a); tris.Add(a + 4); tris.Add(a + 1);
                tris.Add(a); tris.Add(a + 4); tris.Add(a + 3); tris.Add(a); tris.Add(a + 1); tris.Add(a + 4);
            }
            var mesh = new Mesh { name = "Spring fall" };
            mesh.SetVertices(vertices); mesh.SetColors(colors); mesh.SetUVs(0, flow); mesh.SetUVs(1, foam); mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals(); mesh.RecalculateBounds();
            NoShadow(MeshObject("Spring fall", SaveMesh("Spring fall", mesh), Vector3.zero, Vector3.one, "Brook water", brook)).GetComponent<Renderer>().receiveShadows = false;
        }
        static void Fern(Sculpt s, Vector3 at, System.Random rng)
        {
            Color dark = Hex("2F5A2C"), light = Hex("6E9A48");
            int fronds = 9 + rng.Next(3);
            for (int k = 0; k < fronds; k++)
            {
                float turn = k * Mathf.PI * 2f / fronds + Range(rng, -.2f, .2f), length = Range(rng, .32f, .5f);
                var dir = new Vector3(Mathf.Cos(turn), 0f, Mathf.Sin(turn));
                Vector3 tip = at + dir * length + Vector3.up * Range(rng, .05f, .15f);
                s.Leaf(Curve(at, at + dir * length * .45f + Vector3.up * length * .55f, tip, 7), Vector3.up + dir * .3f, t => .09f * Arch(t, .55f) * (.6f + .4f * Mathf.Abs(Mathf.Sin(t * 30f))), .15f,
                    (t, e) => Mix(dark, light, t * .8f + e * .15f), .02f);
            }
        }
        static void Reeds(Sculpt s, Vector3 at, System.Random rng, bool cattails)
        {
            Color reed = Hex("6E9A40"), reedDark = Hex("4E7A30"), reedTip = Hex("A8B860"), head = Hex("6A4A2A");
            for (int k = 0; k < 8; k++)
            {
                var root = at + new Vector3(Range(rng, -.25f, .25f), 0f, Range(rng, -.25f, .25f));
                float h = Range(rng, .5f, .95f), lean = Range(rng, -.12f, .12f), turn = Range(rng, 0f, 6.28f);
                var side = new Vector3(Mathf.Cos(turn), 0f, Mathf.Sin(turn));
                s.Leaf(Curve(root, root + Vector3.up * h * .55f + side * lean * .3f, root + Vector3.up * h + side * lean, 6), side, t => .016f * (1f - t * .8f), .2f,
                    (t, e) => Mix(k % 2 == 0 ? reed : reedDark, reedTip, t * t));
            }
            if (!cattails) return;
            for (int k = 0; k < 3; k++)
            {
                var root = at + new Vector3(Range(rng, -.18f, .18f), 0f, Range(rng, -.18f, .18f));
                float h = Range(rng, .8f, 1.05f);
                s.Tube(new[]{ root, root + Vector3.up * h * .5f, root + Vector3.up * h }, t => .005f, 4, t => reedDark, false);
                s.At(Matrix4x4.Translate(root + Vector3.up * (h - .02f)));
                s.Lathe(new[]{ V(0, 0f), V(.018f, .01f), V(.021f, .07f), V(.017f, .11f), V(0, .12f) }, 8, (t, a) => head);
                s.At(Matrix4x4.identity);
            }
        }

        // ---- The footbridge: stone footings on each bank, two arched stringers, a deck of planks following the arch,
        // posts and a rail each side. It is walked on over its own deck collider; the rails keep the wanderer on it.
        static bool UnderDeck(Vector2 p, float margin)
        {
            Vector2 along = BridgeTo - BridgeFrom, d = p - BridgeFrom;
            float t = Vector2.Dot(d, along.normalized), side = Mathf.Abs(Vector2.Dot(d, new Vector2(along.y, -along.x).normalized));
            return t > 0f && t < along.magnitude && side < BridgeWidth * .5f + margin;
        }
        static float BridgeHeight(float u) => BridgeRise * Mathf.Sin(Mathf.PI * Mathf.Clamp01(u)) + .03f;
        static void BuildFootbridge(Transform root)
        {
            Vector2 along2 = BridgeTo - BridgeFrom;
            float length = along2.magnitude, yaw = -Mathf.Atan2(along2.y, along2.x) * Mathf.Rad2Deg;
            Vector2 mid = (BridgeFrom + BridgeTo) * .5f;
            Transform bridge = Node("Footbridge", new Vector3(mid.x, 0f, mid.y), root);
            bridge.localRotation = Quaternion.Euler(0f, yaw, 0f);
            // In the bridge's own space: x along it, z across, y up.
            var s = Crafted(2003); var rng = new System.Random(3301);
            Kit(s, Matrix4x4.identity, 3301, () =>
            {
                foreach (float end in new[]{ -1f, 1f })
                {
                    // Low enough to sit under the arch where it rises off the bank.
                    FStones(new Vector3(end * (length * .5f - .95f), -.02f, 0f), new Vector3(.8f, .36f, BridgeWidth + .5f), FP.Stone, FP.StoneWarm, .2f);
                    FBox(new Vector3(end * (length * .5f - .95f), -.03f, 0f), new Vector3(.76f, .32f, BridgeWidth + .42f), FP.StoneDark, 0f, 4f);
                }
            });
            Color plank = Mix(ArtPalette.Oak, ArtPalette.Weathered, .3f).Gloss(.1f), plankDark = Mix(ArtPalette.OakDark, ArtPalette.Weathered, .2f).Gloss(.08f);
            Color beam = ArtPalette.OakDark.Gloss(.1f), rail = Mix(ArtPalette.Oak, ArtPalette.Pine, .35f).Gloss(.14f), nail = ArtPalette.IronDark.Gloss(.5f);
            float Y(float x) => BridgeHeight(x / length + .5f);
            // Stringers under both edges, following the arch.
            foreach (float z in new[]{ -1f, 1f })
            {
                var spine = new Vector3[13];
                for (int k = 0; k < spine.Length; k++) { float x = -length * .5f + .2f + (length - .4f) * k / (spine.Length - 1f); spine[k] = new Vector3(x, Y(x) - .1f, z * (BridgeWidth * .5f - .12f)); }
                s.Tube(spine, t => .075f, 6, t => beam);
            }
            // Deck planks across it, each a shade apart, nailed at both ends.
            int planks = Mathf.RoundToInt(length / .2f);
            for (int k = 0; k < planks; k++)
            {
                float x = -length * .5f + (k + .5f) * length / planks, slope = Mathf.Atan((Y(x + .05f) - Y(x - .05f)) / .1f) * Mathf.Rad2Deg;
                Color c = Shade(k % 3 == 0 ? plankDark : plank, Range(rng, .92f, 1.06f));
                s.Block(new Vector3(x, Y(x) - .02f, Range(rng, -.02f, .02f)), new Vector3(length / planks - .025f, .05f, BridgeWidth + Range(rng, -.05f, .05f)), Quaternion.Euler(0f, Range(rng, -1.5f, 1.5f), slope), c);
                foreach (float z in new[]{ -1f, 1f }) s.Block(new Vector3(x, Y(x) + .006f, z * (BridgeWidth * .5f - .12f)), new Vector3(.02f, .01f, .02f), nail);
            }
            // Posts and rails.
            foreach (float z in new[]{ -1f, 1f })
            {
                float side = z * (BridgeWidth * .5f + .02f);
                for (int k = 0; k <= 4; k++)
                {
                    float x = -length * .5f + .35f + (length - .7f) * k / 4f;
                    s.At(Matrix4x4.Translate(new Vector3(x, Y(x) - .15f, side)));
                    s.Lathe(new[]{ V(0f, 0f), V(.06f, 0f), V(.055f, .95f), V(.035f, 1.02f), V(0f, 1.04f) }, 7, (t, a) => t > .8f ? Shade(beam, 1.15f) : beam, .06f, k);
                    s.At(Matrix4x4.identity);
                }
                foreach (float height in new[]{ .82f, .45f })
                {
                    var spine = new Vector3[11];
                    for (int k = 0; k < spine.Length; k++) { float x = -length * .5f + .35f + (length - .7f) * k / (spine.Length - 1f); spine[k] = new Vector3(x, Y(x) + height, side); }
                    s.Tube(spine, t => height > .6f ? .045f : .032f, 6, t => rail);
                }
            }
            MeshObject("Footbridge", SaveMesh("Footbridge", s.Build("Footbridge")), Vector3.zero, Vector3.one, CraftMat, bridge);
            // The deck to walk on: a slab following the arch.
            var deck = Crafted(2346);
            const int steps = 16;
            var top = new int[steps + 1, 2]; var under = new int[steps + 1, 2];
            for (int k = 0; k <= steps; k++)
            {
                float x = -length * .5f - .1f + (length + .2f) * k / steps;
                for (int e = 0; e < 2; e++)
                {
                    float z = (e * 2 - 1) * BridgeWidth * .5f;
                    top[k, e] = deck.Point(new Vector3(x, Y(x), z), Color.white);
                    under[k, e] = deck.Point(new Vector3(x, Y(x) - .14f, z), Color.white);
                }
            }
            for (int k = 0; k < steps; k++)
            {
                deck.Quad(top[k, 0], top[k, 1], top[k + 1, 1], top[k + 1, 0]);
                deck.Quad(under[k, 0], under[k + 1, 0], under[k + 1, 1], under[k, 1]);
                deck.Quad(top[k, 0], top[k + 1, 0], under[k + 1, 0], under[k, 0]);
                deck.Quad(top[k, 1], under[k, 1], under[k + 1, 1], top[k + 1, 1]);
            }
            var deckNode = Node("Footbridge deck", Vector3.zero, bridge);
            deckNode.gameObject.AddComponent<MeshCollider>().sharedMesh = SaveMesh("Footbridge deck", deck.Build("Footbridge deck"));
            // Rails: tall walls following the arch in pieces, down to the ground so nothing slips under the deck.
            foreach (float z in new[]{ -1f, 1f })
                for (int k = 0; k < 4; k++)
                {
                    float x0 = -length * .5f + length * k / 4f, x1 = x0 + length / 4f, y0 = Y(x0), y1 = Y(x1);
                    var wall = Node("Footbridge rail", new Vector3((x0 + x1) * .5f, (Mathf.Max(y0, y1) + 1.1f) * .5f - .1f, z * (BridgeWidth * .5f + .06f)), bridge);
                    wall.gameObject.AddComponent<BoxCollider>().size = new Vector3(length / 4f + .05f, Mathf.Max(y0, y1) + 1.3f, .12f);
                }
        }
    }
}
