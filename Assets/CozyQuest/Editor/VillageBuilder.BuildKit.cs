using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using static CozyQuest.Editor.Sculpt;
using Object = UnityEngine.Object;

namespace CozyQuest.Editor
{
    // The hammer's kit in the Cozy Crafted look (Documentation/ART_DIRECTION.md): some hundred and sixty designs in nine
    // tabs, each made in the materials it makes sense in. Walls come in plank, log, fieldstone, brick, lime plaster in a
    // timber frame or cut stone; floors in plank, split log, flagstone, brick, cut stone or cobbles; roofs in thatch, clay
    // tile, wood shingle, slate or striped canvas; a few fixtures in iron; the landscape in earth and turf, greenery and
    // water. Every piece is original: raised boards, bricks and stones with soft bevelled edges and a shade of their own,
    // round logs with ringed ends, rows of thatch and tiles, timber frames and arches. The fifteen blocks from before keep
    // their ids (the plank wall is still "plank_wall"), so saves, plans and checks still find them. This file is the
    // materials, the costs and the laying of pieces; VillageBuilder.BuildDesigns.cs draws the first designs,
    // BuildDesignsHouse.cs the house's parts and BuildLandscape.cs the ground, the water and what grows.
    public static partial class VillageBuilder
    {
        // ---- The materials: the tones their pieces are laid in, the mortar or core behind them, the trim round their
        // openings and the wood of the doors that go with them.
        sealed class Stuff
        {
            public readonly string id;
            public readonly Color a, b, c, joint, trim, leaf;
            public Stuff(string id, Color a, Color b, Color c, Color joint, Color trim, Color leaf) { this.id = id; this.a = a; this.b = b; this.c = c; this.joint = joint; this.trim = trim; this.leaf = leaf; }
            public bool Masonry => id == "stone" || id == "brick" || id == "cut_stone";
            public bool Wood => id == "plank" || id == "log";
            /// <summary>Laid by nature, not by hand: turf, plants and water.</summary>
            public bool Natural => id == "earth" || id == "greenery" || id == "water";
        }
        static Dictionary<string, Stuff> stuffs;
        // Made on first use: the colours it is made from are set in the other files' fields.
        static Stuff StuffOf(string id)
        {
            stuffs ??= new Dictionary<string, Stuff>
            {
                ["plank"] = new Stuff("plank", PlankA, PlankB, Hex("C49A66", .1f), Beam, Beam, PlankA),
                ["log"] = new Stuff("log", Bark, BarkLight, LogEnd, Chink, Beam, PlankB),
                ["stone"] = new Stuff("stone", StoneA, StoneB, Hex("B3A48A", .14f), Mortar, Hex("6E4A2C", .1f), Hex("8A5E3A", .1f)),
                ["brick"] = new Stuff("brick", Hex("A85A40", .06f), Hex("B86A48", .06f), Hex("94503A", .06f), Hex("CFC5B0", .03f), Hex("EDE2C4", .14f), Hex("6F8FA6", .14f)),
                ["plaster"] = new Stuff("plaster", Hex("EFDDB4", .04f), Hex("E6D2A6", .04f), Hex("DFD5B9", .04f), Hex("D6C49A", .03f), Hex("5A4130", .1f), Hex("6F9A5A", .16f)),
                ["cut_stone"] = new Stuff("cut_stone", Hex("C2BAA8", .12f), Hex("D0C8B6", .12f), Hex("B3A48A", .12f), Hex("8E877A", .04f), Hex("6E4A2C", .1f), Hex("7A4E30", .1f)),
                ["thatch"] = new Stuff("thatch", Straw, StrawDark, Hex("C9A452", .05f), Beam, Beam, Beam),
                ["clay_tile"] = new Stuff("clay_tile", TileA, TileB, Hex("B95743", .25f), Beam, Beam, Beam),
                ["shingle"] = new Stuff("shingle", Hex("9A7048", .1f), Hex("7E5A3A", .1f), Hex("A88458", .1f), Beam, Beam, Beam),
                ["slate"] = new Stuff("slate", Hex("5F6770", .3f), Hex("6E7784", .3f), Hex("535B66", .3f), Beam, Beam, Beam),
                ["iron"] = new Stuff("iron", Hex("4E545B", .5f), Hex("34383D", .45f), Hex("5E656C", .5f), Hex("34383D", .45f), Beam, Beam),
                // Round cobbles set in trodden earth; the market's striped canvas; and the landscape's turf, greenery and water.
                ["cobble"] = new Stuff("cobble", Hex("A09C92", .16f), Hex("B8B2A4", .16f), Hex("B3A48A", .16f), Hex("8E805F", .02f), Hex("6E4A2C", .1f), Hex("8A5E3A", .1f)),
                ["canvas"] = new Stuff("canvas", Hex("D9BF8A", .04f), Hex("C8563E", .06f), Hex("E8D4A8", .04f), Beam, Beam, Beam),
                ["earth"] = new Stuff("earth", Hex("6FA544", .04f), Hex("95BF4E", .04f), Hex("5C963E", .04f), Hex("7A6244", .02f), Hex("6A5A3A", .02f), Hex("5B4130", .02f)),
                ["greenery"] = new Stuff("greenery", LeafGreen, LeafLight, LeafDeep, Hex("2F5A2A", .06f), Bark, BarkLight),
                ["water"] = new Stuff("water", Hex("3F8A88", .85f), Hex("5FA9A0", .85f), Hex("2E6E72", .85f), Hex("6A5A3A", .02f), Hex("B3A48A", .14f), Hex("F1F6EC", .9f)),
            };
            return stuffs[id];
        }
        static readonly string[] WallStuff = { "plank", "log", "stone", "brick", "plaster", "cut_stone" }, MasonryStuff = { "stone", "brick", "cut_stone" },
            FloorStuff = { "plank", "log", "stone", "brick", "cut_stone", "cobble" }, RoofStuff = { "thatch", "clay_tile", "shingle", "slate" }, WoodStuff = { "plank", "log" };
        static readonly Color PaleStone = Hex("D0C8B6", .12f), Soot = Hex("3A3430", .02f), FlameOrange = Hex("FF9E3D", .5f), FlameCore = Hex("FFE08A", .6f),
            Ember = Hex("C8442A", .3f), LeafGreen = Hex("5E9A3E", .1f), LeafLight = Hex("8FC45A", .1f), LeafDeep = Hex("3F6E32", .1f), SoilTop = Hex("5B4130", .04f),
            CreamPaint = Hex("EDE2C4", .14f), ClayPot = Hex("C07B4F", .1f);

        // ---- One block being made: its sculpt (and its leaf's, for a door or a gate), its material and its own dice.
        sealed class Piece
        {
            public readonly Stuff m;
            public readonly Sculpt s;
            public readonly System.Random rng;
            public readonly int seed;
            Sculpt leaf;
            public Piece(Stuff m, int seed) { this.m = m; this.seed = seed; s = Crafted(seed, true, .015f); rng = new System.Random(seed); }
            public Sculpt Leaf => leaf ??= Crafted(seed + 1, true, .012f);
            public Sculpt LeafIfAny => leaf;
            public float Next(float from, float to) => from + (float)rng.NextDouble() * (to - from);
            Piece(Stuff m, Piece on) { this.m = m; seed = on.seed; s = on.s; rng = on.rng; }
            /// <summary>The same piece, laid in another material for a part of it: a stone plinth under a plaster wall, the
            /// clay tiles of a door's canopy.</summary>
            public Piece In(string stuff) => new Piece(StuffOf(stuff), this);
        }
        /// <summary>One of the material's tones, a little lighter or darker each time, so no two pieces are alike.</summary>
        static Color PieceTone(Piece k)
        {
            double pick = k.rng.NextDouble(); float t = (float)k.rng.NextDouble();
            Color c = pick < .45 ? Color.Lerp(k.m.a, k.m.b, t) : pick < .85 ? Color.Lerp(k.m.b, k.m.c, t) : Color.Lerp(k.m.a, k.m.c, t);
            return Shade(c, .96f + (float)k.rng.NextDouble() * .08f);
        }

        // ---- The designs: what each is, how it stands in its cell, what it comes in and what it costs.
        sealed class Design
        {
            public string id;
            public BuildCategory tab;
            public BlockShape shape = BlockShape.Cube;
            public int height = 1, amount = 1;
            public string[] stuff;
            /// <summary>Faces a way when turned (most do); a floor or a post looks the same all round.</summary>
            public bool faces = true;
            /// <summary>Its door or gate is wood whatever the frame is made of: one wood of the cost goes to it.</summary>
            public bool woodLeaf;
            /// <summary>Seen from the front in its picture: doors, windows, gates.</summary>
            public bool front;
            public Bounds[] boxes;
            /// <summary>For a slope that is not a plain wedge: the corners of the convex shape walked on.</summary>
            public Vector3[] hull;
            public Vector3 glow;
            public (string item, int count)[] extra = Array.Empty<(string, int)>();
            /// <summary>A cost of its own, instead of one worked out from its material.</summary>
            public (string item, int count)[] only;
            public Action<Piece> draw;
        }
        static Bounds Box3(float x, float y, float z, float w, float h, float d) => new Bounds(new Vector3(x, y, z), new Vector3(w, h, d));
        /// <summary>The fifteen blocks from before the designs, by design and material.</summary>
        static readonly Dictionary<string, string> LegacyBlocks = new Dictionary<string, string>
        {
            ["floor/plank"] = "plank_floor", ["floor/stone"] = "stone_floor", ["wall/log"] = "log_wall", ["wall/plank"] = "plank_wall", ["wall/stone"] = "stone_wall",
            ["window/plank"] = "window", ["door/plank"] = "door", ["roof/thatch"] = "thatch_roof", ["roof/clay_tile"] = "tile_roof", ["ridge/thatch"] = "roof_ridge",
            ["stairs/plank"] = "stairs", ["fence/plank"] = "fence", ["post/plank"] = "post", ["lantern/plank"] = "lantern", ["homestead_flag/plank"] = "homestead_flag",
        };
        static string KitId(Design d, string stuff) => LegacyBlocks.TryGetValue(d.id + "/" + stuff, out string old) ? old : d.stuff.Length == 1 ? d.id : stuff + "_" + d.id;

        /// <summary>What a design costs in a material: planks, logs and shingles cost wood; fieldstone and slate stone;
        /// thatch fibre; brick, cut stone and clay tile the goods of those names from the workshop; plaster clay and a
        /// wood for its frame; iron the workshop's iron. A door's leaf is wood whatever its frame.</summary>
        static (string[] items, int[] counts) KitCost(Design d, string stuff)
        {
            var cost = new List<(string item, int count)>();
            void Add(string item, int n)
            {
                if (n <= 0) return;
                int at = cost.FindIndex(c => c.item == item);
                if (at >= 0) cost[at] = (item, cost[at].count + n); else cost.Add((item, n));
            }
            if (d.only != null) foreach (var c in d.only) Add(c.item, c.count);
            else
            {
                int a = d.amount;
                if (d.woodLeaf && stuff != "plank" && stuff != "log") { Add(Items.Wood, 1); a = Mathf.Max(1, a - 1); }
                switch (stuff)
                {
                    case "plank": case "log": case "shingle": Add(Items.Wood, a); break;
                    case "stone": case "slate": Add(Items.Stone, a); break;
                    case "thatch": Add(Items.Fibre, a); break;
                    case "brick": Add(Goods.Item("brick"), a); break;
                    case "cut_stone": Add(Goods.Item("cut_stone"), a); break;
                    case "clay_tile": Add(Goods.Item("tile"), a); break;
                    case "plaster": Add(Goods.Item("clay"), a); Add(Items.Wood, 1); break;
                    case "iron": Add(Goods.Item("iron"), (a + 1) / 2); break;
                    case "cobble": Add(Items.Stone, a); break;
                    case "canvas": Add(Goods.Item("cloth"), (a + 1) / 2); break;
                    case "earth": case "water": Add(Goods.Item("clay"), a); break;
                    case "greenery": Add(Items.Fibre, a); break;
                }
                foreach (var c in d.extra) Add(c.item, c.count);
            }
            return (cost.ConvertAll(c => c.item).ToArray(), cost.ConvertAll(c => c.count).ToArray());
        }

        // ---- Laying pieces. Faces are wound by the way they look, so a piece can be described in any order.
        static void Face4(Sculpt s, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color color, Vector3 outward)
        {
            bool flip = Vector3.Dot(Vector3.Cross(c - a, d - b), outward) < 0f;
            if (s.place.determinant < 0f) flip = !flip;
            if (flip) (b, d) = (d, b);
            // A corner that meets another makes a triangle of it; nothing of no size is drawn (it would have no normal).
            bool first = Vector3.Cross(b - a, c - a).sqrMagnitude > 1e-12f, second = Vector3.Cross(c - a, d - a).sqrMagnitude > 1e-12f;
            if (!first && !second) return;
            int ia = s.Point(a, color), ic = s.Point(c, color);
            if (first) s.Triangle(ia, s.Point(b, color), ic);
            if (second) s.Triangle(ia, ic, s.Point(d, color));
        }
        static void Face3(Sculpt s, Vector3 a, Vector3 b, Vector3 c, Color color, Vector3 outward)
        {
            if (Vector3.Cross(b - a, c - a).sqrMagnitude <= 1e-12f) return;
            bool flip = Vector3.Dot(Vector3.Cross(b - a, c - a), outward) < 0f;
            if (s.place.determinant < 0f) flip = !flip;
            if (flip) (b, c) = (c, b);
            s.Triangle(s.Point(a, color), s.Point(b, color), s.Point(c, color));
        }
        /// <summary>How a side is lit: full above, darker as it turns down (the style's baked light).</summary>
        static float Shine(Vector3 outward) => Mathf.Lerp(.84f, 1.04f, outward.normalized.y * .5f + .5f);

        /// <summary>A board, brick, tile or stone laid on a face: its outline on the face, its front <paramref name="proud"/>
        /// out and <paramref name="bevel"/> smaller all round, the sides sloping between (the soft edge of the style).</summary>
        static void Raised(Sculpt s, Vector3 centre, Vector3 right, Vector3 up, float halfW, float halfH, float proud, float bevel, Color color)
        {
            if (halfW < .012f || halfH < .012f) return;
            Vector3 n = Vector3.Cross(right, up).normalized;
            float fw = Mathf.Max(halfW - bevel, halfW * .35f), fh = Mathf.Max(halfH - bevel, halfH * .35f);
            Vector3 B(float x, float y) => centre + right * (x * halfW) + up * (y * halfH);
            Vector3 F(float x, float y) => centre + n * proud + right * (x * fw) + up * (y * fh);
            Face4(s, F(-1, -1), F(1, -1), F(1, 1), F(-1, 1), color, n);
            Face4(s, B(-1, -1), B(1, -1), F(1, -1), F(-1, -1), Shade(color, Shine(n - up)), n - up);
            Face4(s, F(-1, 1), F(1, 1), B(1, 1), B(-1, 1), Shade(color, Shine(n + up)), n + up);
            Face4(s, B(-1, -1), F(-1, -1), F(-1, 1), B(-1, 1), Shade(color, Shine(n - right)), n - right);
            Face4(s, F(1, -1), B(1, -1), B(1, 1), F(1, 1), Shade(color, Shine(n + right)), n + right);
        }
        /// <summary>A raised piece of any four corners (a voussoir of an arch), its front drawn in towards its middle.</summary>
        static void RaisedQuad(Sculpt s, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 normal, float proud, float bevel, Color color)
        {
            Vector3 mid = (a + b + c + d) * .25f;
            Vector3 In(Vector3 p) { Vector3 to = mid - p; float len = to.magnitude; return p + (len > 1e-5f ? to / len * Mathf.Min(bevel * 1.2f, len * .5f) : Vector3.zero) + normal * proud; }
            Vector3 fa = In(a), fb = In(b), fc = In(c), fd = In(d);
            Face4(s, fa, fb, fc, fd, color, normal);
            foreach (var (p, q, fp, fq) in new[]{ (a, b, fa, fb), (b, c, fb, fc), (c, d, fc, fd), (d, a, fd, fa) })
            {
                Vector3 side = (p + q) * .5f - mid;
                Face4(s, p, q, fq, fp, Shade(color, Shine(normal + side.normalized)), normal * .3f + side);
            }
        }
        /// <summary>Lime plaster: a raised panel whose face is a grid of points each a shade off, for its soft unevenness.</summary>
        static void Mottled(Piece k, Vector3 centre, Vector3 right, Vector3 up, float halfW, float halfH, float proud, float bevel, Color color)
        {
            if (halfW < .012f || halfH < .012f) return;
            Sculpt s = k.s;
            Vector3 n = Vector3.Cross(right, up).normalized;
            float fw = Mathf.Max(halfW - bevel, halfW * .35f), fh = Mathf.Max(halfH - bevel, halfH * .35f);
            Vector3 B(float x, float y) => centre + right * (x * halfW) + up * (y * halfH);
            Vector3 F(float x, float y) => centre + n * proud + right * (x * fw) + up * (y * fh);
            Face4(s, B(-1, -1), B(1, -1), F(1, -1), F(-1, -1), Shade(color, Shine(n - up)), n - up);
            Face4(s, F(-1, 1), F(1, 1), B(1, 1), B(-1, 1), Shade(color, Shine(n + up)), n + up);
            Face4(s, B(-1, -1), F(-1, -1), F(-1, 1), B(-1, 1), Shade(color, Shine(n - right)), n - right);
            Face4(s, F(1, -1), B(1, -1), B(1, 1), F(1, 1), Shade(color, Shine(n + right)), n + right);
            int nx = Mathf.Max(1, Mathf.RoundToInt(halfW * 2f / .22f)), ny = Mathf.Max(1, Mathf.RoundToInt(halfH * 2f / .22f));
            var ids = new int[nx + 1, ny + 1];
            for (int i = 0; i <= nx; i++)
                for (int j = 0; j <= ny; j++)
                    ids[i, j] = s.Point(F(i * 2f / nx - 1f, j * 2f / ny - 1f), Shade(color, k.Next(.965f, 1.03f)));
            bool flip = s.place.determinant < 0f;
            for (int i = 0; i < nx; i++)
                for (int j = 0; j < ny; j++)
                {
                    if (flip) s.Quad(ids[i, j], ids[i, j + 1], ids[i + 1, j + 1], ids[i + 1, j]);
                    else s.Quad(ids[i, j], ids[i + 1, j], ids[i + 1, j + 1], ids[i, j + 1]);
                }
        }
        /// <summary>A flat convex shape, both sides, a hair thick: glass in a window.</summary>
        static void Pane(Sculpt s, IList<Vector2> outline, float z, float half, Color color)
        {
            Vector2 mid = Vector2.zero;
            foreach (Vector2 p in outline) mid += p;
            mid /= outline.Count;
            for (int i = 0; i < outline.Count; i++)
            {
                Vector2 p = outline[i], q = outline[(i + 1) % outline.Count];
                Face3(s, new Vector3(mid.x, mid.y, z + half), new Vector3(p.x, p.y, z + half), new Vector3(q.x, q.y, z + half), color, Vector3.forward);
                Face3(s, new Vector3(mid.x, mid.y, z - half), new Vector3(p.x, p.y, z - half), new Vector3(q.x, q.y, z - half), color, Vector3.back);
            }
        }
        /// <summary>A convex outline in x and y, stood from z0 to z1: a picket, an arrow board, a gable.</summary>
        static void Prism(Sculpt s, IList<Vector2> outline, float z0, float z1, Color color)
        {
            Vector2 mid = Vector2.zero;
            foreach (Vector2 p in outline) mid += p;
            mid /= outline.Count;
            for (int i = 0; i < outline.Count; i++)
            {
                Vector2 p = outline[i], q = outline[(i + 1) % outline.Count];
                Face3(s, new Vector3(mid.x, mid.y, z1), new Vector3(p.x, p.y, z1), new Vector3(q.x, q.y, z1), color, Vector3.forward);
                Face3(s, new Vector3(mid.x, mid.y, z0), new Vector3(p.x, p.y, z0), new Vector3(q.x, q.y, z0), Shade(color, .9f), Vector3.back);
                Vector2 edge = q - p, out2 = new Vector2(edge.y, -edge.x);
                if (Vector2.Dot(out2, (p + q) * .5f - mid) < 0f) out2 = -out2;
                var outward = new Vector3(out2.x, out2.y, 0f);
                Face4(s, new Vector3(p.x, p.y, z0), new Vector3(q.x, q.y, z0), new Vector3(q.x, q.y, z1), new Vector3(p.x, p.y, z1), Shade(color, Shine(outward)), outward);
            }
        }
        /// <summary>A band round an arc, in pieces (voussoirs with a gap between them, or one timber with none).</summary>
        static void ArcBand(Piece k, Vector2 c, float r0, float r1, float a0, float a1, int pieces, float z, float proud, Color color, float gap, bool tones = false)
        {
            Vector3 P(float r, float a) => new Vector3(c.x + Mathf.Cos(a) * r, c.y + Mathf.Sin(a) * r, z);
            for (int i = 0; i < pieces; i++)
            {
                float t0 = Mathf.Lerp(a0, a1, i / (float)pieces) + gap * .5f, t1 = Mathf.Lerp(a0, a1, (i + 1f) / pieces) - gap * .5f;
                RaisedQuad(k.s, P(r0, t0), P(r1, t0), P(r1, t1), P(r0, t1), Vector3.forward, proud, proud * .8f, tones ? PieceTone(k) : color);
            }
        }
        /// <summary>A round log along x (or wherever <paramref name="turn"/> points it), bark round it and rings at its ends.</summary>
        static void KitLog(Piece k, Vector3 centre, float length, float radius, int seed, Quaternion? turn = null, Sculpt on = null)
        {
            Sculpt s = on ?? k.s; Matrix4x4 was = s.place;
            s.place = was * Matrix4x4.TRS(centre, turn ?? Quaternion.Euler(0, 0, 90), Vector3.one);
            float h = length * .5f, r = radius, cut = Mathf.Min(.01f, h * .2f);
            Color bark = k.m.id == "log" ? k.m.a : Bark, barkLight = k.m.id == "log" ? k.m.b : BarkLight;
            s.Lathe(new[]{ V(0, -h), V(r * .46f, -h), V(r * .85f, -h), V(r, -h + cut), V(r, h - cut), V(r * .85f, h), V(r * .46f, h), V(0, h) }, 10,
                (t, a) => t < .1f || t > .9f ? (Mathf.RoundToInt(t * 7f) % 2 == 0 ? LogEnd : LogRing) : Color.Lerp(bark, barkLight, .5f + .5f * Mathf.Sin(a * 5f + seed)), .04f, seed + k.seed);
            s.place = was;
        }
        /// <summary>A timber from one point to another on a face, <paramref name="width"/> wide and standing proud of it.</summary>
        static void Strut(Piece k, Vector2 from, Vector2 to, float width, float z, float depth, Color color)
        {
            Vector2 d = to - from;
            k.s.Block(new Vector3((from.x + to.x) * .5f, (from.y + to.y) * .5f, z), new Vector3(d.magnitude, width, depth), Quaternion.Euler(0, 0, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg), color);
        }
        /// <summary>A round rod along a line (iron bars, a vine, a withy).</summary>
        static void Rod(Sculpt s, Vector3 from, Vector3 to, float radius, Color color, int sides = 6)
        {
            s.Tube(new[]{ from, Vector3.Lerp(from, to, .5f), to }, t => radius, sides, t => color);
        }

        // ---- Walls: a core, and the material laid over it in courses.
        /// <summary>How far a wall's core reaches from its middle, front and back.</summary>
        static float CoreHalf(Piece k) => k.m.id == "log" ? .37f : .44f;
        /// <summary>Where the facing of a core of that half-depth is laid.</summary>
        static float FacePlane(Piece k, float half) => k.m.id == "log" ? half + .08f : half + .01f;
        /// <summary>The colour a hole's hidden corners and underside are filled with.</summary>
        static Color FillColor(Piece k) => k.m.id == "plank" ? k.m.b : k.m.id == "plaster" ? k.m.a : k.m.joint;

        /// <summary>The material laid over a face that looks along +z, standing at <paramref name="z"/>: boards, logs,
        /// fieldstones, bricks, plaster or dressed stone, in courses that line up whichever part of a wall they are laid
        /// on, cut to x0..x1 and y0..y1, and under top(x) when there is one.</summary>
        static void Facing(Piece k, float x0, float x1, float y0, float y1, float z, Func<float, float> top = null)
        {
            if (x1 - x0 < .02f || y1 - y0 < .02f) return;
            Sculpt s = k.s; Stuff m = k.m;
            float Top(float x) => top == null ? y1 : Mathf.Min(y1, top(x));
            Vector3 right = Vector3.right, up = Vector3.up;
            switch (m.id)
            {
                case "plank":
                    // Upright boards a fifth of a cell wide.
                    for (int i = -10; i < 10; i++)
                    {
                        float a = Mathf.Max(x0, i * .2f + .1f - .2f), b = Mathf.Min(x1, i * .2f + .1f);
                        if (b - a < .03f) continue;
                        float t = Mathf.Min(Top(a), Top(b));
                        if (t - y0 < .03f) continue;
                        Color c = (i & 1) == 0 ? Shade(m.a, k.Next(.96f, 1.03f)) : Color.Lerp(m.a, m.b, k.Next(.45f, .8f));
                        Raised(s, new Vector3((a + b) * .5f, (y0 + t) * .5f, z), right, up, (b - a) * .5f - .006f, (t - y0) * .5f - .004f, .028f, .024f, c);
                    }
                    break;
                case "log":
                    // Round logs a quarter of a cell apart, their middles on the courses.
                    for (int r = 0; r < 12; r++)
                    {
                        float yc = .125f + r * .25f;
                        if (yc < y0 - 1e-3f || yc > y1 + 1e-3f) continue;
                        float b = x1;
                        if (top != null) while (b > x0 && top(b) < yc + .1f) b -= .01f;
                        if (b - x0 < .05f) continue;
                        KitLog(k, new Vector3((x0 + b) * .5f, yc, z - .08f), b - x0, .13f, r);
                    }
                    break;
                case "stone":
                    // Fieldstones of all lengths in courses a quarter of a cell high, a mossy one here and there low down.
                    for (int r = 0; r < 12; r++)
                    {
                        float ya = Mathf.Max(r * .25f, y0), yb = Mathf.Min(r * .25f + .25f, y1);
                        if (yb - ya < .05f) continue;
                        var row = new System.Random(k.seed * 31 + r * 977);
                        for (float x = -.5f - (float)row.NextDouble() * .18f; x < .5f;)
                        {
                            float w = .2f + (float)row.NextDouble() * .16f, lift = (float)row.NextDouble() * .02f - .01f;
                            bool mossy = row.NextDouble() < (r == 0 ? .3 : .06);
                            float a = Mathf.Max(x, x0), b = Mathf.Min(x + w, x1); x += w;
                            if (b - a < .05f) continue;
                            float t = Mathf.Min(yb, Mathf.Min(Top(a), Top(b)));
                            if (t - ya < .05f) continue;
                            Color c = mossy ? Color.Lerp(PieceTone(k), Hex("6E8E3E", .04f), .55f) : PieceTone(k);
                            s.Pillow(new Vector3((a + b) * .5f, (ya + t) * .5f + lift, z + .005f), new Vector3((b - a) * .5f - .014f, (t - ya) * .5f - .018f, .05f), 4f, 8, 4,
                                d => d.y > .4f ? Shade(c, 1.07f) : d.y < -.5f ? Shade(c, .86f) : c);
                        }
                    }
                    break;
                case "brick":
                    // Bricks three to a cell in courses a tenth high, each course set half a brick along.
                    for (int r = 0; r < 30; r++)
                    {
                        float ya = Mathf.Max(r * .1f, y0), yb = Mathf.Min(r * .1f + .1f, y1);
                        if (yb - ya < .03f) continue;
                        for (float x = -.5f - (r & 1) * .15f; x < .5f; x += .3f)
                        {
                            float a = Mathf.Max(x, x0), b = Mathf.Min(x + .3f, x1);
                            if (b - a < .04f) continue;
                            float t = Mathf.Min(yb, Mathf.Min(Top(a), Top(b)));
                            if (t - ya < .03f) continue;
                            Raised(s, new Vector3((a + b) * .5f, (ya + t) * .5f, z), right, up, (b - a) * .5f - .008f, (t - ya) * .5f - .008f, .022f, .018f, PieceTone(k));
                        }
                    }
                    break;
                case "plaster":
                {
                    float t = Mathf.Min(Top(x0), Top(x1));
                    Mottled(k, new Vector3((x0 + x1) * .5f, (y0 + t) * .5f, z), right, up, (x1 - x0) * .5f - .004f, (t - y0) * .5f - .004f, .014f, .012f, PieceTone(k));
                    break;
                }
                case "cut_stone":
                    // Dressed blocks half a cell long in courses a quarter high, joints broken.
                    for (int r = 0; r < 12; r++)
                    {
                        float ya = Mathf.Max(r * .25f, y0), yb = Mathf.Min(r * .25f + .25f, y1);
                        if (yb - ya < .04f) continue;
                        for (float x = -.5f - (r & 1) * .25f; x < .5f; x += .5f)
                        {
                            float a = Mathf.Max(x, x0), b = Mathf.Min(x + .5f, x1);
                            if (b - a < .04f) continue;
                            float t = Mathf.Min(yb, Mathf.Min(Top(a), Top(b)));
                            if (t - ya < .04f) continue;
                            Raised(s, new Vector3((a + b) * .5f, (ya + t) * .5f, z), right, up, (b - a) * .5f - .007f, (t - ya) * .5f - .007f, .03f, .026f, PieceTone(k));
                        }
                    }
                    break;
                case "cobble":
                    // Round cobbles an eighth of a cell high, packed in earth.
                    for (int r = 0; r < 24; r++)
                    {
                        float ya = Mathf.Max(r * .125f, y0), yb = Mathf.Min(r * .125f + .125f, y1);
                        if (yb - ya < .04f) continue;
                        var row = new System.Random(k.seed * 17 + r * 613);
                        for (float x = -.5f - (float)row.NextDouble() * .1f; x < .5f;)
                        {
                            float w = .1f + (float)row.NextDouble() * .06f;
                            float a = Mathf.Max(x, x0), b = Mathf.Min(x + w, x1); x += w;
                            if (b - a < .04f) continue;
                            float t = Mathf.Min(yb, Mathf.Min(Top(a), Top(b)));
                            if (t - ya < .04f) continue;
                            Color c = PieceTone(k);
                            s.Pillow(new Vector3((a + b) * .5f, (ya + t) * .5f, z + .004f), new Vector3((b - a) * .5f - .01f, (t - ya) * .5f - .012f, .035f), 2.6f, 8, 4,
                                d => d.y > .4f ? Shade(c, 1.06f) : c);
                        }
                    }
                    break;
                default:
                    Raised(s, new Vector3((x0 + x1) * .5f, (y0 + y1) * .5f, z), right, up, (x1 - x0) * .5f, (y1 - y0) * .5f, .02f, .015f, PieceTone(k));
                    break;
            }
        }
        /// <summary>The timbers round a panel of plaster where it meets the cell's edges: posts, sill and plate.</summary>
        static void PlasterFrame(Piece k, float x0, float x1, float y0, float y1, float z, float height)
        {
            Sculpt s = k.s; Color t = k.m.trim;
            if (x0 <= -.499f) Raised(s, new Vector3(x0 + .045f, (y0 + y1) * .5f, z), Vector3.right, Vector3.up, .045f, (y1 - y0) * .5f, .04f, .02f, t);
            if (x1 >= .499f) Raised(s, new Vector3(x1 - .045f, (y0 + y1) * .5f, z), Vector3.right, Vector3.up, .045f, (y1 - y0) * .5f, .04f, .02f, t);
            if (y0 <= .001f) Raised(s, new Vector3((x0 + x1) * .5f, .05f, z), Vector3.right, Vector3.up, (x1 - x0) * .5f, .05f, .042f, .02f, t);
            if (y1 >= height - .001f) Raised(s, new Vector3((x0 + x1) * .5f, height - .045f, z), Vector3.right, Vector3.up, (x1 - x0) * .5f, .045f, .042f, .02f, t);
        }
        /// <summary>Draws the front of something, then turns round and draws its back over the same stretch of it
        /// (<paramref name="side"/> is told which, so it can mirror what it lays).</summary>
        static void Both(Piece k, Action<bool> side)
        {
            Matrix4x4 was = k.s.place;
            side(false);
            k.s.place = was * Matrix4x4.Rotate(Quaternion.Euler(0, 180f, 0));
            side(true);
            k.s.place = was;
        }
        /// <summary>The same on all four sides of a box <paramref name="hx"/> by <paramref name="hz"/> (half sizes): side
        /// is told how wide the side is and how far out it stands.</summary>
        static void FourSides(Piece k, float hx, float hz, Action<float, float> side, bool ends = true)
        {
            Matrix4x4 was = k.s.place;
            for (int i = 0; i < 4; i++)
            {
                if (!ends && (i & 1) == 1) continue;
                k.s.place = was * Matrix4x4.Rotate(Quaternion.Euler(0, 90f * i, 0));
                bool across = (i & 1) == 0;
                side(across ? hx : hz, across ? hz : hx);
            }
            k.s.place = was;
        }
        /// <summary>A stretch of wall: its core, and the material faced over it front and back (and plaster's timbers).</summary>
        static void WallPart(Piece k, float x0, float x1, float y0, float y1, float height, float half = -1f)
        {
            if (x1 - x0 < .01f || y1 - y0 < .01f) return;
            if (half < 0f) half = CoreHalf(k);
            k.s.Block(new Vector3((x0 + x1) * .5f, (y0 + y1) * .5f, 0), new Vector3(x1 - x0, y1 - y0, half * 2f), k.m.joint);
            float face = FacePlane(k, half);
            Both(k, back =>
            {
                float a = back ? -x1 : x0, b = back ? -x0 : x1;
                Facing(k, a, b, y0, y1, face);
                if (k.m.id == "plaster") PlasterFrame(k, a, b, y0, y1, face, height);
            });
        }
        /// <summary>A wall's free ends faced too (hidden inside the next wall when one stands beside it).</summary>
        static void WallEnds(Piece k, float y0, float y1, float half = -1f)
        {
            if (k.m.id == "log") return;
            if (half < 0f) half = CoreHalf(k);
            Matrix4x4 was = k.s.place;
            foreach (float turn in new[]{ 90f, -90f })
            {
                k.s.place = was * Matrix4x4.Rotate(Quaternion.Euler(0, turn, 0));
                Facing(k, -half, half, y0, y1, .5f);
            }
            k.s.place = was;
        }

        // ---- Holes in walls: windows, doors and arches, all centred across the cell.
        struct Hole
        {
            /// <summary>Half the width; the bottom and top; where a round head springs (below zero for a square head).</summary>
            public float x, y0, y1, spring;
            public bool round;
            public static Hole Square(float x, float y0, float y1) => new Hole { x = x, y0 = y0, y1 = y1, spring = -1f };
            public static Hole Arched(float x, float y0, float spring) => new Hole { x = x, y0 = y0, y1 = spring + x, spring = spring };
            public static Hole Circle(float r, float y) => new Hole { x = r, y0 = y - r, y1 = y + r, spring = -1f, round = true };
            public bool Curved => round || spring >= 0f;
            public Vector2 Centre => round ? new Vector2(0, (y0 + y1) * .5f) : new Vector2(0, spring);
            /// <summary>The opening's outline, for its glass.</summary>
            public List<Vector2> Outline(int steps = 12)
            {
                var points = new List<Vector2>();
                if (round) { for (int i = 0; i < steps * 2; i++) { float a = i * Mathf.PI / steps; points.Add(Centre + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * x); } return points; }
                points.Add(new Vector2(-x, y0)); points.Add(new Vector2(x, y0));
                if (spring >= 0f) for (int i = 0; i <= steps; i++) { float a = i * Mathf.PI / steps; points.Add(Centre + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * x); }
                else { points.Add(new Vector2(x, y1)); points.Add(new Vector2(-x, y1)); }
                return points;
            }
        }
        /// <summary>A wall round a hole: the stretches below, above and either side of it; the corners of a round head filled.
        /// <paramref name="through"/> false makes a niche: the hole goes only a little into the wall, which is whole behind.</summary>
        static void HoleWall(Piece k, Hole h, float height, bool through = true)
        {
            float half = CoreHalf(k);
            if (through)
            {
                WallPart(k, -.5f, .5f, 0f, h.y0, height);
                WallPart(k, -.5f, .5f, h.y1, height, height);
                WallPart(k, -.5f, -h.x, h.y0, h.y1, height);
                WallPart(k, h.x, .5f, h.y0, h.y1, height);
                if (h.Curved) HoleCorners(k, h, -half, half, true);
                return;
            }
            // A niche: the back half whole, the front half round the hole.
            const float back = -.04f;
            float face = FacePlane(k, half);
            Sculpt s = k.s;
            s.Block(new Vector3(0, height * .5f, (back - half) * .5f), new Vector3(1f, height, half + back), k.m.joint);
            void Front(float x0, float x1, float y0, float y1)
            {
                if (x1 - x0 < .01f || y1 - y0 < .01f) return;
                s.Block(new Vector3((x0 + x1) * .5f, (y0 + y1) * .5f, (back + half) * .5f), new Vector3(x1 - x0, y1 - y0, half - back), k.m.joint);
                Facing(k, x0, x1, y0, y1, face);
                if (k.m.id == "plaster") PlasterFrame(k, x0, x1, y0, y1, face, height);
            }
            Front(-.5f, .5f, 0f, h.y0); Front(-.5f, .5f, h.y1, height); Front(-.5f, -h.x, h.y0, h.y1); Front(h.x, .5f, h.y0, h.y1);
            Matrix4x4 was = s.place;
            s.place = was * Matrix4x4.Rotate(Quaternion.Euler(0, 180f, 0));
            Facing(k, -.5f, .5f, 0f, height, face);
            if (k.m.id == "plaster") PlasterFrame(k, -.5f, .5f, 0f, height, face, height);
            s.place = was;
            if (h.Curved) HoleCorners(k, h, back, half, false);
        }
        /// <summary>Between a square hole and its round head (or a round window): the corners filled on the faces, and the
        /// curved underside from front to back.</summary>
        static void HoleCorners(Piece k, Hole h, float zBack, float zFront, bool backFace)
        {
            Sculpt s = k.s; Color color = FillColor(k);
            Vector2 c = h.Centre; float r = h.x; const int n = 8;
            Vector2 P(float a) => c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;
            void Corner(Vector2 corner, float a0, float a1)
            {
                for (int i = 0; i < n; i++)
                {
                    Vector2 p = P(Mathf.Lerp(a0, a1, i / (float)n)), q = P(Mathf.Lerp(a0, a1, (i + 1f) / n));
                    Face3(s, new Vector3(corner.x, corner.y, zFront), new Vector3(p.x, p.y, zFront), new Vector3(q.x, q.y, zFront), color, Vector3.forward);
                    if (backFace) Face3(s, new Vector3(corner.x, corner.y, zBack), new Vector3(p.x, p.y, zBack), new Vector3(q.x, q.y, zBack), color, Vector3.back);
                    Vector3 inward = new Vector3(c.x - (p.x + q.x) * .5f, c.y - (p.y + q.y) * .5f, 0f);
                    Face4(s, new Vector3(p.x, p.y, zFront), new Vector3(q.x, q.y, zFront), new Vector3(q.x, q.y, zBack), new Vector3(p.x, p.y, zBack), Shade(color, .9f), inward);
                }
            }
            float top = c.y + r;
            Corner(new Vector2(h.x, top), 0f, Mathf.PI * .5f);
            Corner(new Vector2(-h.x, top), Mathf.PI * .5f, Mathf.PI);
            if (h.round)
            {
                Corner(new Vector2(-h.x, c.y - r), Mathf.PI, Mathf.PI * 1.5f);
                Corner(new Vector2(h.x, c.y - r), Mathf.PI * 1.5f, Mathf.PI * 2f);
            }
        }
        /// <summary>What goes round a hole on a face at z: timber for wood and plaster, a dressed surround for stone and cut
        /// stone, a soldier course and a brick arch for brick.</summary>
        static void Casing(Piece k, Hole h, float z, bool sill)
        {
            Sculpt s = k.s; Stuff m = k.m;
            Vector3 right = Vector3.right, up = Vector3.up;
            bool masonry = m.Masonry;
            float w = masonry ? .085f : .06f, proud = masonry ? .045f : .038f;
            Color t = m.id == "brick" ? m.c : masonry ? (m.id == "cut_stone" ? m.b : PaleStone) : m.trim;
            float head = h.spring >= 0f ? h.spring : h.y1;
            if (h.round)
            {
                ArcBand(k, h.Centre, h.x, h.x + w, 0f, Mathf.PI * 2f, masonry ? 12 : 14, z, proud, t, masonry ? .03f : 0f, masonry);
                if (m.id == "cut_stone") Raised(s, new Vector3(0, h.y1 + w * .5f, z + .005f), right, up, .06f, w * .62f, proud + .012f, .02f, m.b);
                return;
            }
            if (m.id != "brick")
            {
                float bottom = h.y0 > .01f ? h.y0 - (sill ? 0f : w) : h.y0;
                Raised(s, new Vector3(-h.x - w * .5f, (bottom + head) * .5f, z), right, up, w * .5f, (head - bottom) * .5f, proud, proud * .6f, t);
                Raised(s, new Vector3(h.x + w * .5f, (bottom + head) * .5f, z), right, up, w * .5f, (head - bottom) * .5f, proud, proud * .6f, t);
                if (h.y0 > .01f && !sill) Raised(s, new Vector3(0, h.y0 - w * .5f, z), right, up, h.x, w * .5f, proud, proud * .6f, t);
            }
            if (h.spring >= 0f)
            {
                if (m.id == "brick") ArcBand(k, h.Centre, h.x, h.x + .1f, 0f, Mathf.PI, Mathf.Max(7, Mathf.RoundToInt(h.x * 34f)), z, .026f, t, .035f, true);
                else ArcBand(k, h.Centre, h.x, h.x + w, 0f, Mathf.PI, masonry ? 7 : 9, z, proud, t, masonry ? .04f : 0f, masonry);
                if (m.id == "cut_stone") Raised(s, new Vector3(0, h.y1 + w * .5f, z + .005f), right, up, .06f, w * .62f, proud + .012f, .02f, m.b);
                return;
            }
            if (m.id == "brick")
            {
                // A soldier course: bricks stood on end over the opening.
                int count = Mathf.Max(2, Mathf.RoundToInt((h.x * 2f + .1f) / .1f));
                float from = -h.x - .05f, each = (h.x * 2f + .1f) / count;
                for (int i = 0; i < count; i++) Raised(s, new Vector3(from + (i + .5f) * each, h.y1 + .07f, z), right, up, each * .5f - .007f, .07f - .007f, .026f, .02f, PieceTone(k));
                return;
            }
            Raised(s, new Vector3(0, h.y1 + w * .5f, z), right, up, h.x + w, w * .5f, proud, proud * .6f, t);
        }
        /// <summary>The window itself, in the middle of the wall: a frame round the glass, the glass, and its bars.</summary>
        static void Glazing(Piece k, Hole h, int across, int down)
        {
            Sculpt s = k.s;
            Color frame = k.m.id == "brick" ? CreamPaint : k.m.id == "plaster" ? k.m.trim : Beam;
            Pane(s, h.Outline(), 0f, .008f, Glass);
            const float bar = .032f, deep = .07f;
            float head = h.spring >= 0f ? h.spring : h.round ? h.Centre.y : h.y1;
            if (h.round)
            {
                var ring = new List<Vector3>();
                for (int i = 0; i <= 16; i++) { float a = i * Mathf.PI / 8f; ring.Add(new Vector3(Mathf.Cos(a) * (h.x - .012f), h.Centre.y + Mathf.Sin(a) * (h.x - .012f), 0f)); }
                s.Tube(ring.ToArray(), t => .026f, 6, t => frame, false);
            }
            else
            {
                s.Block(new Vector3(-h.x + bar * .5f, (h.y0 + head) * .5f, 0), new Vector3(bar, head - h.y0, deep), frame);
                s.Block(new Vector3(h.x - bar * .5f, (h.y0 + head) * .5f, 0), new Vector3(bar, head - h.y0, deep), frame);
                s.Block(new Vector3(0, h.y0 + bar * .5f, 0), new Vector3(h.x * 2f, bar, deep), frame);
                if (h.spring >= 0f)
                {
                    var arc = new List<Vector3>();
                    for (int i = 0; i <= 8; i++) { float a = i * Mathf.PI / 8f; arc.Add(new Vector3(Mathf.Cos(a) * (h.x - .014f), h.spring + Mathf.Sin(a) * (h.x - .014f), 0f)); }
                    s.Tube(arc.ToArray(), t => .022f, 6, t => frame, false);
                }
                else s.Block(new Vector3(0, h.y1 - bar * .5f, 0), new Vector3(h.x * 2f, bar, deep), frame);
                // An arched light has a bar across where its head springs.
                if (h.spring >= 0f) s.Block(new Vector3(0, h.spring, 0), new Vector3(h.x * 2f, bar * .8f, deep * .8f), frame);
            }
            float top = h.y1, bottom = h.y0;
            for (int i = 1; i < across; i++)
            {
                float x = -h.x + i * h.x * 2f / across;
                float span = h.round ? Mathf.Sqrt(Mathf.Max(0f, h.x * h.x - x * x)) : 0f;
                float y0 = h.round ? h.Centre.y - span : bottom, y1 = h.round ? h.Centre.y + span : h.spring >= 0f ? h.spring + Mathf.Sqrt(Mathf.Max(0f, h.x * h.x - x * x)) : top;
                s.Block(new Vector3(x, (y0 + y1) * .5f, 0), new Vector3(bar * .7f, y1 - y0, deep * .8f), frame);
            }
            for (int j = 1; j < down; j++)
            {
                float y = h.round ? h.y0 + j * (h.y1 - h.y0) / down : bottom + j * (head - bottom) / down;
                float span = h.round ? Mathf.Sqrt(Mathf.Max(0f, h.x * h.x - (y - h.Centre.y) * (y - h.Centre.y))) : h.x;
                s.Block(new Vector3(0, y, 0), new Vector3(span * 2f, bar * .7f, deep * .8f), frame);
            }
        }
        /// <summary>A sill under a window, on the front.</summary>
        static void Sill(Piece k, Hole h, float depth = .1f)
        {
            float half = CoreHalf(k) + (k.m.id == "log" ? .12f : .02f);
            Color c = k.m.Masonry ? (k.m.id == "cut_stone" ? k.m.b : PaleStone) : Beam;
            k.s.Block(new Vector3(0, h.y0 - .025f, half + depth * .5f - .02f), new Vector3(h.x * 2f + .18f, .05f, depth), c);
        }

        // ---- Floors: the top of a floor, a platform or a step, laid on a plane facing up at y.
        static void FloorTop(Piece k, float x0, float x1, float z0, float z1, float y)
        {
            Sculpt s = k.s; Stuff m = k.m;
            Vector3 right = Vector3.right, along = Vector3.back;
            switch (m.id)
            {
                case "plank":
                    for (float z = z0; z < z1 - .02f; z += .2f)
                    {
                        float b = Mathf.Min(z + .2f, z1);
                        Raised(s, new Vector3((x0 + x1) * .5f, y, (z + b) * .5f), right, along, (x1 - x0) * .5f - .004f, (b - z) * .5f - .006f, .03f, .022f,
                            Mathf.RoundToInt(z * 5f) % 2 == 0 ? Shade(m.a, k.Next(.96f, 1.03f)) : Color.Lerp(m.a, m.b, k.Next(.45f, .8f)));
                    }
                    break;
                case "log":
                    // Split logs, their hewn faces up.
                    for (float z = z0; z < z1 - .02f; z += .25f)
                    {
                        float b = Mathf.Min(z + .25f, z1);
                        Color hewn = Color.Lerp(LogEnd, LogRing, k.Next(0f, .6f));
                        s.Pillow(new Vector3((x0 + x1) * .5f, y - .02f, (z + b) * .5f), new Vector3((x1 - x0) * .5f - .005f, .05f, (b - z) * .5f - .008f), 5f, 10, 5,
                            d => d.y > .45f ? hewn : Color.Lerp(m.a, m.b, .5f));
                    }
                    break;
                case "stone":
                    // Flagstones of all sizes in two rows.
                    for (int r = 0; r < 2; r++)
                    {
                        float za = Mathf.Lerp(z0, z1, r * .5f), zb = Mathf.Lerp(z0, z1, (r + 1) * .5f);
                        for (float x = x0; x < x1 - .05f;)
                        {
                            float w = Mathf.Min(k.Next(.28f, .52f), x1 - x);
                            if (x1 - (x + w) < .15f) w = x1 - x;
                            Color c = PieceTone(k);
                            s.Pillow(new Vector3(x + w * .5f, y - .012f, (za + zb) * .5f + k.Next(-.01f, .01f)), new Vector3(w * .5f - .018f, .03f, (zb - za) * .5f - .018f), 5f, 10, 5,
                                d => d.y > .5f ? c : Shade(c, .85f));
                            x += w;
                        }
                    }
                    break;
                case "brick":
                    // Basket weave: three bricks to a square, every other square turned.
                    for (int qx = 0; qx < 2; qx++)
                        for (int qz = 0; qz < 2; qz++)
                        {
                            float ax = Mathf.Lerp(x0, x1, qx * .5f), bx = Mathf.Lerp(x0, x1, (qx + 1) * .5f), az = Mathf.Lerp(z0, z1, qz * .5f), bz = Mathf.Lerp(z0, z1, (qz + 1) * .5f);
                            bool turned = ((qx + qz) & 1) == 1;
                            for (int i = 0; i < 3; i++)
                            {
                                Vector3 c = turned ? new Vector3(ax + (bx - ax) * (i + .5f) / 3f, y, (az + bz) * .5f) : new Vector3((ax + bx) * .5f, y, az + (bz - az) * (i + .5f) / 3f);
                                float hw = turned ? (bx - ax) / 6f - .008f : (bx - ax) * .5f - .008f, hh = turned ? (bz - az) * .5f - .008f : (bz - az) / 6f - .008f;
                                Raised(s, c, right, along, hw, hh, .022f, .018f, PieceTone(k));
                            }
                        }
                    break;
                case "cobble":
                    // Round cobbles in rows, each row set half a cobble along, earth between.
                    for (int r = 0; r < 6; r++)
                    {
                        float za = Mathf.Lerp(z0, z1, r / 6f), zb = Mathf.Lerp(z0, z1, (r + 1) / 6f);
                        for (float x = x0 - (r & 1) * .08f; x < x1 - .03f;)
                        {
                            float w = k.Next(.13f, .19f), a = Mathf.Max(x, x0), b = Mathf.Min(x + w, x1); x += w;
                            if (b - a < .05f) continue;
                            Color c = PieceTone(k);
                            s.Pillow(new Vector3((a + b) * .5f, y - .01f, (za + zb) * .5f + k.Next(-.008f, .008f)), new Vector3((b - a) * .5f - .012f, .03f, (zb - za) * .5f - .012f), 2.4f, 8, 4,
                                d => d.y > .5f ? c : Shade(c, .84f));
                        }
                    }
                    break;
                default: // cut stone: square slabs
                    for (int qx = 0; qx < 2; qx++)
                        for (int qz = 0; qz < 2; qz++)
                        {
                            float ax = Mathf.Lerp(x0, x1, qx * .5f), bx = Mathf.Lerp(x0, x1, (qx + 1) * .5f), az = Mathf.Lerp(z0, z1, qz * .5f), bz = Mathf.Lerp(z0, z1, (qz + 1) * .5f);
                            Raised(s, new Vector3((ax + bx) * .5f, y, (az + bz) * .5f), right, along, (bx - ax) * .5f - .008f, (bz - az) * .5f - .008f, .028f, .022f,
                                ((qx + qz) & 1) == 0 ? PieceTone(k) : Shade(PieceTone(k), .95f));
                        }
                    break;
            }
        }

        // ---- Roofs: rows of the material laid up a face from its eave to its top.
        /// <summary>Rows of thatch, clay tiles, shingles or slates up a face with corners low0, low1 (its eave) and high0,
        /// high1 (its top; a hip or a valley has a point for one edge). The first row hangs a little past the eave.</summary>
        static void RoofRows(Piece k, Vector3 low0, Vector3 low1, Vector3 high0, Vector3 high1, int rows)
        {
            Sculpt s = k.s; Stuff m = k.m; System.Random rng = k.rng;
            Vector3 upSlope = (high0 + high1) * .5f - (low0 + low1) * .5f, across = (low1 - low0) + (high1 - high0);
            Vector3 normal = Vector3.Cross(upSlope, across).normalized;
            if (normal.y < 0f) normal = -normal;
            Vector3 P(float t, float u) => Vector3.Lerp(Vector3.Lerp(low0, low1, u), Vector3.Lerp(high0, high1, u), t);
            const int count = 9;
            for (int r = 0; r < rows; r++)
            {
                float t0 = r / (float)rows - (r == 0 ? .08f : .03f), t1 = (r + 1f) / rows;
                var lower = new Vector3[count]; var upper = new Vector3[count]; var tone = new Color[count];
                for (int i = 0; i < count; i++)
                {
                    float u = i / (count - 1f);
                    float lip; Color c;
                    switch (m.id)
                    {
                        // Clay tiles run in channels down the roof, each course a shade off the one below.
                        case "clay_tile": lip = i % 2 == 0 ? .03f : .06f; c = Shade((i / 2) % 2 == 0 ? m.a : m.b, (r & 1) == 0 ? 1f : .93f); break;
                        // Shingles two wide, every course set half a shingle along, each its own weathering.
                        case "shingle": lip = ((i + r) & 1) == 0 ? .03f : .042f; c = (((i + (r & 1)) / 2 * 5 + r * 7) % 3) switch { 0 => m.a, 1 => m.b, _ => m.c }; break;
                        case "slate": lip = .022f + ((i + r) & 1) * .008f; c = (((i + (r & 1)) / 2 * 5 + r) % 3) switch { 0 => m.a, 1 => m.b, _ => m.c }; break;
                        // Canvas in stripes down the slope, stretched almost flat.
                        case "canvas": lip = .008f; c = Shade((i / 2) % 2 == 0 ? m.a : m.b, (r & 1) == 0 ? 1f : .97f); break;
                        default: lip = .045f + (float)rng.NextDouble() * .025f; c = Color.Lerp(m.a, m.b, (float)rng.NextDouble() * .7f); break;
                    }
                    lower[i] = P(t0, u) + normal * lip - (m.id == "thatch" ? upSlope.normalized * (float)rng.NextDouble() * .03f : Vector3.zero);
                    upper[i] = P(t1, u) + normal * .015f;
                    tone[i] = c;
                }
                for (int i = 0; i < count - 1; i++)
                {
                    Color c = tone[i];
                    // A slate or shingle row is flat pieces side by side; tiles and thatch run on across.
                    Face4(s, lower[i], upper[i], upper[i + 1], lower[i + 1], c, normal);
                }
                // The row's front edge, so its thickness shows at the eave.
                for (int i = 0; i < count - 1; i++)
                {
                    Vector3 a = P(t0, i / (count - 1f)) - normal * .01f, b = P(t0, (i + 1f) / (count - 1f)) - normal * .01f;
                    Face4(s, a, lower[i], lower[i + 1], b, Shade(tone[i], .7f), -upSlope);
                }
            }
        }
        /// <summary>The ridge along the top of two slopes: a bound bundle of thatch, half-round clay tiles, a pair of ridge
        /// boards, or a roll of slate.</summary>
        static void RidgeCap(Piece k, float y, float length)
        {
            Sculpt s = k.s; Stuff m = k.m; float h = length * .5f + .02f;
            Matrix4x4 was = s.place;
            if (m.id == "shingle")
            {
                foreach (float side in new[]{ -1f, 1f })
                    s.Block(new Vector3(0, y + .01f, side * .045f), new Vector3(length + .04f, .025f, .12f), Quaternion.Euler(side * 40f, 0, 0), Shade(m.b, .9f));
                return;
            }
            s.place = was * Matrix4x4.TRS(new Vector3(0, y, 0), Quaternion.Euler(0, 0, 90), Vector3.one);
            if (m.id == "canvas")
                s.Lathe(new[]{ V(0, -h), V(.035f, -h), V(.04f, -h + .01f), V(.04f, h - .01f), V(.035f, h), V(0, h) }, 8, (t, a) => m.b);
            else if (m.id == "thatch")
                s.Lathe(new[]{ V(0, -h), V(.07f, -h), V(.08f, -h + .02f), V(.08f, h - .02f), V(.07f, h), V(0, h) }, 8, (t, a) => Mathf.Repeat(t * 9f, 1f) < .15f ? Beam : m.b);
            else
            {
                // Half-round tiles (or a slate roll), each a little lapped over the next.
                int pieces = Mathf.Max(2, Mathf.RoundToInt(length / .25f));
                var profile = new List<Vector2> { V(0, -h) };
                for (int i = 0; i < pieces; i++)
                {
                    float a = -h + i * (h * 2f / pieces), b = a + h * 2f / pieces;
                    profile.Add(V(.075f, a)); profile.Add(V(.085f, a + .02f)); profile.Add(V(.07f, b - .005f));
                }
                profile.Add(V(.07f, h)); profile.Add(V(0, h));
                s.Lathe(profile.ToArray(), 8, (t, a) => Mathf.Repeat(t * pieces, 1f) < .5f ? m.a : m.b);
            }
            s.place = was;
        }

        /// <summary>The convex shape of the corners: every face of their hull, for a collider.</summary>
        static Mesh Hull(string name, Vector3[] points)
        {
            var triangles = new List<int>();
            for (int i = 0; i < points.Length; i++)
                for (int j = i + 1; j < points.Length; j++)
                    for (int l = j + 1; l < points.Length; l++)
                    {
                        Vector3 n = Vector3.Cross(points[j] - points[i], points[l] - points[i]);
                        if (n.sqrMagnitude < 1e-10f) continue;
                        bool above = false, below = false;
                        for (int q = 0; q < points.Length; q++)
                        {
                            float d = Vector3.Dot(points[q] - points[i], n);
                            if (d > 1e-5f) above = true; else if (d < -1e-5f) below = true;
                        }
                        if (above && below) continue;
                        if (above) triangles.AddRange(new[]{ i, l, j }); else triangles.AddRange(new[]{ i, j, l });
                    }
            var mesh = new Mesh { name = name, vertices = points, triangles = triangles.ToArray() };
            mesh.RecalculateNormals(); mesh.RecalculateBounds();
            return mesh;
        }
        /// <summary>Rebuilds the hammer's catalogue (every design in every material, with its picture) and its palette in
        /// the scene, and nothing else (Library/CozyQuestBlocks.request).</summary>
        [MenuItem("CozyQuest/Rebuild build kit and palette")]
        public static void RebuildBuildKit()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            Scene scene = SceneManager.GetActiveScene();
            if (scene.path != "Assets/Scenes/SampleScene.unity") scene = EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity");
            parent = GameObject.Find("Willowmere Village")?.transform;
            if (!parent) { Debug.LogError("CozyQuest: no village to give a build kit; build it first."); return; }
            LoadPalette();
            BlockCatalog blocks = BuildBlockCatalog();
            var world = parent.GetComponentInChildren<BuildWorld>(true);
            if (world)
            {
                world.catalog = blocks;
                world.smoke = ShaderMaterial("Smoke puff", "CozyQuest/Smoke puff"); world.windowLight = ShaderMaterial("Window glow", "CozyQuest/Window glow");
                var wildKit = AssetDatabase.LoadAssetAtPath<ChunkKit>(WorldFolder + "/Chunk kit.asset");
                if (wildKit) { world.edgeGrass = wildKit.grass; world.edgeTufts = wildKit.tufts; world.edgeFlowers = wildKit.flowers; }
                EditorUtility.SetDirty(world);
            }
            var player = Object.FindAnyObjectByType<VillagePlayer>();
            var hud = Object.FindAnyObjectByType<VillageHud>();
            var build = player ? player.GetComponent<BuildTool>() : null;
            if (hud && build) BuildPalette(hud, player, build);
            EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene); AssetDatabase.SaveAssets();
            int designs = 0;
            foreach (BuildCategory tab in Enum.GetValues(typeof(BuildCategory))) designs += blocks.Designs(tab).Count;
            File.WriteAllText("Library/CozyQuestBlocks.result", "PASS: " + designs + " designs, " + blocks.blocks.Length + " blocks, " + blocks.blueprints.Length + " plans.\n");
            Debug.Log("CozyQuest: build kit rebuilt (" + designs + " designs, " + blocks.blocks.Length + " blocks).");
        }

        /// <summary>Every design in every material, sheets for each tab of ten designs at most (designs across, materials
        /// back), photographed to Library/CozyQuestBlocks-{tab}-{sheet}.png without touching the scene or the catalogue
        /// (Library/CozyQuestBlockPreview.request; its text, when there is any, names the only tab to photograph).</summary>
        [MenuItem("CozyQuest/Preview build kit")]
        static void BlockLineup() => BlockLineup("");
        static void BlockLineup(string only)
        {
            LoadPalette();
            if (!palette.ContainsKey(CraftMat)) CraftMaterials();
            var made = new List<Mesh>();
            var camera = new GameObject("Lineup camera") { hideFlags = HideFlags.HideAndDontSave }.AddComponent<Camera>();
            camera.orthographic = true; camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = new Color(.86f, .88f, .8f);
            camera.nearClipPlane = .1f; camera.farClipPlane = 200f;
            var data = camera.gameObject.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>(); data.renderPostProcessing = false;
            const int width = 2400, height = 1500, perSheet = 10;
            camera.aspect = width / (float)height;
            foreach (BuildCategory tab in Enum.GetValues(typeof(BuildCategory)))
            for (int sheet = 0; ; sheet++)
            {
                if (only.Length > 0 && !string.Equals(only, tab.ToString(), StringComparison.OrdinalIgnoreCase)) break;
                if (sheet == 0) foreach (string stale in Directory.GetFiles("Library", "CozyQuestBlocks-" + tab + "*.png")) File.Delete(stale);
                List<Design> designs = KitDesigns().FindAll(d => d.tab == tab);
                if (sheet * perSheet >= designs.Count) break;
                var root = new GameObject("Block lineup") { hideFlags = HideFlags.HideAndDontSave }.transform;
                root.position = IconStudio + Vector3.right * 80f;
                int column = 0;
                foreach (Design d in designs.GetRange(sheet * perSheet, Mathf.Min(perSheet, designs.Count - sheet * perSheet)))
                {
                    for (int row = 0; row < d.stuff.Length; row++)
                    {
                        string id = KitId(d, d.stuff[row]);
                        var k = new Piece(StuffOf(d.stuff[row]), Seed(id));
                        d.draw(k);
                        Mesh mesh = k.s.Build(id); made.Add(mesh);
                        var at = new Vector3(column * 1.7f, 0f, -row * 2.9f);
                        MeshObject(id, mesh, at, Vector3.one, CraftMat, root);
                        if (k.LeafIfAny != null)
                        {
                            Mesh leaf = k.LeafIfAny.Build(id + " leaf"); made.Add(leaf);
                            MeshObject(id + " leaf", leaf, at + new Vector3(-.4f, 0, 0), Vector3.one, CraftMat, root);
                        }
                    }
                    column++;
                }
                var bounds = new Bounds(root.position, Vector3.zero);
                foreach (Renderer r in root.GetComponentsInChildren<Renderer>()) { r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; bounds.Encapsulate(r.bounds); }
                Quaternion view = Quaternion.LookRotation(new Vector3(.35f, -.75f, -1f), Vector3.up);
                camera.transform.rotation = view;
                float w = 0f, h = 0f;
                foreach (float x in new[]{ -1f, 1f }) foreach (float y in new[]{ -1f, 1f }) foreach (float z in new[]{ -1f, 1f })
                {
                    Vector3 corner = Quaternion.Inverse(view) * (Vector3.Scale(bounds.extents, new Vector3(x, y, z)));
                    w = Mathf.Max(w, Mathf.Abs(corner.x)); h = Mathf.Max(h, Mathf.Abs(corner.y));
                }
                camera.orthographicSize = Mathf.Max(h, w / camera.aspect) * 1.04f;
                camera.transform.position = bounds.center - view * Vector3.forward * 80f;
                var target = new RenderTexture(width, height, 24);
                camera.targetTexture = target; camera.Render(); camera.targetTexture = null;
                RenderTexture.active = target;
                var shot = new Texture2D(width, height, TextureFormat.RGB24, false); shot.ReadPixels(new Rect(0, 0, width, height), 0, 0); shot.Apply();
                RenderTexture.active = null; target.Release(); Object.DestroyImmediate(target);
                File.WriteAllBytes("Library/CozyQuestBlocks-" + tab + "-" + (sheet + 1) + ".png", shot.EncodeToPNG());
                Object.DestroyImmediate(shot);
                Object.DestroyImmediate(root.gameObject);
            }
            Object.DestroyImmediate(camera.gameObject);
            foreach (Mesh m in made) Object.DestroyImmediate(m);
            File.WriteAllText("Library/CozyQuestBlockPreview.result", "PASS: build kit sheets rendered.\n");
            Debug.Log("CozyQuest: build kit rendered to Library/CozyQuestBlocks-*.png");
        }
    }
}
