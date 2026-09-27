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
    // Building with the hammer: fourteen blocks on a one-metre grid (floors, walls, a window, a door, roofs, steps,
    // fences, posts and a lantern), four ready-made plans made from them, the catalogue that keeps their models and
    // icons, the see-through ghost, the rocks the hammer breaks for stone, the palette on the HUD, and the CRAFT tab of
    // the bag.
    public static partial class VillageBuilder
    {
        const string BuildFolder = Root + "/Building";
        public const string BlockCatalogPath = BuildFolder + "/Block catalogue.asset";
        const string BlockIconFolder = IconFolder + "/Blocks";

        static readonly (string id, BlockShape shape, int height, string[] items, int[] counts)[] BlockSpecs =
        {
            ("plank_floor", BlockShape.Slab, 1, new[]{ Items.Wood }, new[]{ 1 }),
            ("stone_floor", BlockShape.Slab, 1, new[]{ Items.Stone }, new[]{ 1 }),
            ("log_wall", BlockShape.Cube, 1, new[]{ Items.Wood }, new[]{ 2 }),
            ("plank_wall", BlockShape.Cube, 1, new[]{ Items.Wood }, new[]{ 2 }),
            ("stone_wall", BlockShape.Cube, 1, new[]{ Items.Stone }, new[]{ 2 }),
            ("window", BlockShape.Cube, 1, new[]{ Items.Wood }, new[]{ 2 }),
            ("door", BlockShape.Door, 2, new[]{ Items.Wood }, new[]{ 3 }),
            ("thatch_roof", BlockShape.Wedge, 1, new[]{ Items.Fibre }, new[]{ 3 }),
            ("tile_roof", BlockShape.Wedge, 1, new[]{ Items.Stone, Items.Wood }, new[]{ 1, 1 }),
            ("roof_ridge", BlockShape.Ridge, 1, new[]{ Items.Fibre }, new[]{ 2 }),
            ("stairs", BlockShape.Stairs, 1, new[]{ Items.Wood }, new[]{ 2 }),
            ("fence", BlockShape.Fence, 1, new[]{ Items.Wood }, new[]{ 1 }),
            ("post", BlockShape.Post, 1, new[]{ Items.Wood }, new[]{ 1 }),
            ("lantern", BlockShape.Lantern, 1, new[]{ Items.Wood, Items.Fibre }, new[]{ 1, 1 }),
            ("homestead_flag", BlockShape.Post, 1, new[]{ Items.Wood, Items.Stone, Items.Fibre }, new[]{ 6, 2, 2 }),
        };

        // ---- The blocks. Each sits in its one-metre cell with its origin at the middle of the cell's floor, facing +z.
        static readonly Color PlankA = Hex("B88A58", .12f), PlankB = Hex("A27648", .1f), Beam = Hex("6A4A30", .12f), Bark = Hex("7A5434", .06f), BarkLight = Hex("94683E", .06f);
        static readonly Color LogEnd = Hex("D8B07A", .12f), LogRing = Hex("B88C58", .12f), Chink = Hex("CDBB92", .04f), StoneA = Hex("A09C92", .14f), StoneB = Hex("B8B2A4", .14f);
        static readonly Color Mortar = Hex("7E786C", .04f), Straw = Hex("D8B464", .05f), StrawDark = Hex("B48C44", .05f), TileA = Hex("C0583A", .25f), TileB = Hex("A4462E", .25f);
        static readonly Color Glass = Hex("A8D0DC", .9f), Iron = Hex("45464A", .6f), Lamp = Hex("FFE7A0", .7f);
        static Mesh BlockMesh(string id, out Mesh extra)
        {
            extra = null;
            // Cozy Crafted: every board and core bevelled a little, graded, nudged (VillageBuilder.CozyCrafted.cs).
            var s = Crafted(Seed(id), true, .015f); var rng = new System.Random(Seed(id));
            switch (id)
            {
                case "plank_floor":
                    s.Block(new Vector3(0, .05f, 0), new Vector3(.99f, .1f, .99f), Beam);
                    for (int i = 0; i < 5; i++)
                    {
                        float z = -.4f + i * .2f;
                        s.Block(new Vector3(0, BuildWorld.SlabTop - .03f, z), new Vector3(1f, .06f, .188f), i % 2 == 0 ? PlankA : PlankB);
                        foreach (float x in new[]{ -.44f, .44f }) s.Block(new Vector3(x, BuildWorld.SlabTop, z), new Vector3(.02f, .004f, .02f), Iron);
                    }
                    break;
                case "stone_floor":
                    s.Block(new Vector3(0, .05f, 0), new Vector3(.99f, .1f, .99f), Mortar);
                    for (int i = 0; i < 4; i++)
                    {
                        Vector3 at = new Vector3(i % 2 == 0 ? -.25f : .25f, .12f, i < 2 ? -.25f : .25f) + new Vector3(Range(rng, -.01f, .01f), 0, Range(rng, -.01f, .01f));
                        Color c = Color.Lerp(StoneA, StoneB, (float)rng.NextDouble());
                        s.Pillow(at, new Vector3(.23f, .03f, .23f), 5f, 12, 6, d => d.y > .5f ? c : Shade(c, .85f));
                    }
                    break;
                case "log_wall":
                    s.Block(new Vector3(0, .5f, 0), new Vector3(1f, 1f, .74f), Chink);
                    for (int row = 0; row < 4; row++)
                        foreach (float side in new[]{ -1f, 1f })
                        {
                            s.place = Matrix4x4.TRS(new Vector3(0, .125f + row * .25f, side * .37f), Quaternion.Euler(0, 0, 90), Vector3.one);
                            int seed = row * 2 + (side > 0 ? 1 : 0);
                            s.Lathe(new[]{ V(0, -.5f), V(.06f, -.5f), V(.11f, -.5f), V(.13f, -.49f), V(.13f, .49f), V(.11f, .5f), V(.06f, .5f), V(0, .5f) }, 10,
                                (t, a) => t < .1f || t > .9f ? (Mathf.RoundToInt(t * 7f) % 2 == 0 ? LogEnd : LogRing) : Color.Lerp(Bark, BarkLight, .5f + .5f * Mathf.Sin(a * 5f + seed)), .04f, seed);
                        }
                    s.place = Matrix4x4.identity;
                    break;
                case "plank_wall":
                    s.Block(new Vector3(0, .5f, 0), new Vector3(1f, 1f, .9f), PlankB);
                    foreach (float side in new[]{ -1f, 1f })
                    {
                        for (int i = 0; i < 5; i++)
                            s.Block(new Vector3(-.4f + i * .2f, .5f, side * .47f), new Vector3(.19f, .98f, .06f), i % 2 == 0 ? PlankA : Color.Lerp(PlankA, PlankB, .6f));
                        foreach (float y in new[]{ .05f, .95f }) s.Block(new Vector3(0, y, side * .485f), new Vector3(1f, .1f, .04f), Beam);
                    }
                    break;
                case "stone_wall":
                    s.Block(new Vector3(0, .5f, 0), new Vector3(.96f, 1f, .96f), Mortar);
                    for (int face = 0; face < 4; face++)
                    {
                        Quaternion turn = Quaternion.Euler(0, face * 90f, 0);
                        for (int row = 0; row < 4; row++)
                        {
                            float offset = row % 2 == 0 ? 0f : .25f;
                            for (int k = -1; k <= 2; k++)
                            {
                                float from = Mathf.Max(-.5f, -.5f + offset + (k) * .5f), to = Mathf.Min(.5f, -.5f + offset + (k + 1) * .5f);
                                if (to - from < .05f) continue;
                                Color c = Color.Lerp(StoneA, StoneB, (float)rng.NextDouble());
                                Vector3 at = turn * new Vector3((from + to) * .5f, 0, .46f) + Vector3.up * (.125f + row * .25f);
                                Vector3 half = Abs(turn * new Vector3((to - from) * .5f - .015f, .11f, .045f));
                                s.Pillow(at, half, 4f, 8, 4, d => d.y > .4f ? Shade(c, 1.08f) : c);
                            }
                        }
                    }
                    break;
                case "window":
                    s.Block(new Vector3(0, .15f, 0), new Vector3(1f, .3f, .9f), PlankB);
                    s.Block(new Vector3(0, .9f, 0), new Vector3(1f, .2f, .9f), PlankB);
                    foreach (float x in new[]{ -.375f, .375f }) s.Block(new Vector3(x, .55f, 0), new Vector3(.25f, .5f, .9f), PlankB);
                    foreach (float side in new[]{ -1f, 1f })
                    {
                        for (int i = 0; i < 5; i++)
                        {
                            float x = -.4f + i * .2f;
                            if (Mathf.Abs(x) < .3f) { s.Block(new Vector3(x, .15f, side * .47f), new Vector3(.19f, .3f, .06f), PlankA); s.Block(new Vector3(x, .9f, side * .47f), new Vector3(.19f, .2f, .06f), PlankA); }
                            else s.Block(new Vector3(x, .5f, side * .47f), new Vector3(.19f, .98f, .06f), i % 2 == 0 ? PlankA : Color.Lerp(PlankA, PlankB, .6f));
                        }
                        // The trim round the opening.
                        s.Block(new Vector3(0, .8f, side * .49f), new Vector3(.62f, .06f, .04f), Beam);
                        s.Block(new Vector3(0, .3f, side * .49f), new Vector3(.62f, .06f, .04f), Beam);
                        foreach (float x in new[]{ -.28f, .28f }) s.Block(new Vector3(x, .55f, side * .49f), new Vector3(.06f, .56f, .04f), Beam);
                    }
                    s.Block(new Vector3(0, .55f, 0), new Vector3(.5f, .5f, .03f), Glass);
                    s.Block(new Vector3(0, .55f, 0), new Vector3(.04f, .5f, .06f), Beam);
                    s.Block(new Vector3(0, .55f, 0), new Vector3(.5f, .04f, .06f), Beam);
                    // A sill with a box of flowers on the front.
                    s.Block(new Vector3(0, .27f, .52f), new Vector3(.66f, .04f, .1f), Beam);
                    s.Block(new Vector3(0, .2f, .56f), new Vector3(.56f, .1f, .12f), PlankA);
                    Color[] blooms = { Hex("E0523A", .3f), Hex("F2C23A", .3f), Hex("E88AB0", .3f), Hex("FFFFFF", .3f) };
                    for (int i = 0; i < 7; i++)
                    {
                        Vector3 at = new Vector3(-.22f + i * .073f, .28f + Range(rng, 0f, .03f), .56f + Range(rng, -.03f, .03f));
                        s.Blob(at + Vector3.down * .02f, new Vector3(.04f, .03f, .04f), 6, 4, rng, d => Hex("5E9A3A", .2f), .2f);
                        s.Blob(at + Vector3.up * .02f, Vector3.one * .022f, 6, 4, rng, d => blooms[i % blooms.Length], .1f);
                    }
                    break;
                case "door":
                    foreach (float x in new[]{ -.45f, .45f }) s.Block(new Vector3(x, 1f, 0), new Vector3(.1f, 2f, 1f), PlankB);
                    s.Block(new Vector3(0, 1.93f, 0), new Vector3(1f, .14f, 1f), Beam);
                    s.Block(new Vector3(0, .015f, 0), new Vector3(.8f, .03f, 1f), Beam);
                    foreach (float side in new[]{ -1f, 1f })
                        foreach (float x in new[]{ -.42f, .42f }) s.Block(new Vector3(x, .95f, side * .49f), new Vector3(.08f, 1.9f, .04f), Beam);
                    // The leaf, in its hinge's space: from the hinge at x 0 across to x 0.8.
                    var leaf = Crafted(Seed(id) + 1, true, .012f);
                    for (int i = 0; i < 4; i++) leaf.Block(new Vector3(.1f + i * .2f, .95f, 0), new Vector3(.195f, 1.9f, .07f), i % 2 == 0 ? PlankA : Color.Lerp(PlankA, PlankB, .5f));
                    foreach (float side in new[]{ -1f, 1f })
                    {
                        foreach (float y in new[]{ .35f, 1.55f }) leaf.Block(new Vector3(.4f, y, side * .05f), new Vector3(.76f, .12f, .03f), Beam);
                        leaf.Block(new Vector3(.4f, .95f, side * .05f), new Vector3(.08f, 1.3f, .03f), Quaternion.Euler(0, 0, -30f), Beam);
                        foreach (float y in new[]{ .35f, 1.55f }) leaf.Block(new Vector3(.14f, y, side * .07f), new Vector3(.26f, .05f, .015f), Iron);
                        leaf.place = Matrix4x4.TRS(new Vector3(.68f, .95f, side * .075f), Quaternion.Euler(90, 0, 0), Vector3.one);
                        leaf.Lathe(new[]{ V(.035f, -.006f), V(.042f, 0f), V(.035f, .006f), V(.028f, 0f), V(.035f, -.006f) }, 10, (t, a) => Iron);
                        leaf.place = Matrix4x4.identity;
                    }
                    extra = leaf.Build("door leaf");
                    break;
                case "thatch_roof": case "tile_roof":
                    Slope(s, id == "tile_roof", false);
                    break;
                case "roof_ridge":
                    Slope(s, false, true);
                    break;
                case "stairs":
                    for (int i = 0; i < 4; i++)
                    {
                        float h = (i + 1) * .25f, z = .5f - (i + .5f) * .25f;
                        s.Block(new Vector3(0, h * .5f, z), new Vector3(.9f, h, .25f), PlankB);
                        s.Block(new Vector3(0, h - .02f, z + .01f), new Vector3(.92f, .04f, .27f), i % 2 == 0 ? PlankA : Color.Lerp(PlankA, PlankB, .5f));
                    }
                    foreach (float x in new[]{ -.475f, .475f })
                        s.Facet(new Vector3(x, 0, .5f), new Vector3(x, 1f, -.5f), new Vector3(x, 0, -.5f), Beam);
                    foreach (float x in new[]{ -.475f, .475f })
                        s.Facet(new Vector3(x, 0, .5f), new Vector3(x, 0, -.5f), new Vector3(x, 1f, -.5f), Beam);
                    break;
                case "fence":
                    foreach (float x in new[]{ -.44f, .44f })
                    {
                        s.Block(new Vector3(x, .42f, 0), new Vector3(.1f, .84f, .1f), Beam);
                        s.Pillow(new Vector3(x, .86f, 0), new Vector3(.06f, .04f, .06f), 3f, 8, 4, d => Beam);
                    }
                    foreach (float y in new[]{ .3f, .68f }) s.Block(new Vector3(0, y, 0), new Vector3(1f, .07f, .05f), PlankA);
                    for (int i = 0; i < 3; i++) s.Block(new Vector3(-.2f + i * .2f, .45f, .035f), new Vector3(.1f, .78f, .03f), i % 2 == 0 ? PlankB : PlankA);
                    break;
                case "post":
                    s.Block(new Vector3(0, .47f, 0), new Vector3(.22f, .94f, .22f), Beam);
                    s.Pillow(new Vector3(0, .96f, 0), new Vector3(.14f, .04f, .14f), 3f, 8, 4, d => Shade(Beam, 1.15f));
                    break;
                case "homestead_flag":
                    s.Pillow(new Vector3(0, .07f, 0), new Vector3(.3f, .11f, .3f), 4f, 10, 5, d => StoneA);
                    s.Block(new Vector3(0, .68f, 0), new Vector3(.12f, 1.25f, .12f), Beam);
                    s.Pillow(new Vector3(0, 1.32f, 0), new Vector3(.12f, .05f, .12f), 3f, 8, 4, d => Shade(Beam, 1.2f));
                    // A sewn pennant gives a claimed spot a readable silhouette from the elevated camera.
                    s.Facet(new Vector3(.05f, 1.17f, 0), new Vector3(.05f, .72f, 0), new Vector3(.53f, 1.04f, 0), TileA);
                    s.Facet(new Vector3(-.05f, 1.17f, 0), new Vector3(-.53f, 1.04f, 0), new Vector3(-.05f, .72f, 0), TileB);
                    s.Block(new Vector3(.25f, 1.04f, .005f), new Vector3(.035f, .035f, .08f), Straw);
                    break;
                default: // lantern
                    s.Block(new Vector3(0, .02f, 0), new Vector3(.3f, .04f, .3f), Beam);
                    s.Block(new Vector3(0, .45f, 0), new Vector3(.12f, .86f, .12f), Beam);
                    s.Block(new Vector3(0, .9f, 0), new Vector3(.24f, .04f, .24f), Iron);
                    s.Block(new Vector3(0, 1.04f, 0), new Vector3(.2f, .24f, .2f), Lamp);
                    foreach (float x in new[]{ -.1f, .1f }) foreach (float z in new[]{ -.1f, .1f }) s.Block(new Vector3(x, 1.04f, z), new Vector3(.03f, .26f, .03f), Iron);
                    s.place = Matrix4x4.Translate(new Vector3(0, 1.16f, 0));
                    s.Lathe(new[]{ V(.16f, 0f), V(.16f, .02f), V(.05f, .1f), V(.02f, .12f), V(0, .12f) }, 4, (t, a) => Iron);
                    s.place = Matrix4x4.identity;
                    break;
            }
            return s.Build(id);
        }
        static Vector3 Abs(Vector3 v) => new Vector3(Mathf.Abs(v.x), Mathf.Abs(v.y), Mathf.Abs(v.z));
        // A roof slope, low at +z and a whole cell high at -z, or a ridge peaked across the middle at half height.
        // Thatch is laid in shaggy rows; tiles in scalloped rows. The rows start a little past the edge, for an eave.
        static void Slope(Sculpt s, bool tiles, bool ridge)
        {
            var rng = new System.Random(tiles ? 41 : ridge ? 43 : 42);
            Color a = tiles ? TileA : Straw, b = tiles ? TileB : StrawDark, under = Beam;
            // The two faces (a ridge has one each side), the gable ends and the underside.
            void Face(Vector3 low, Vector3 high, int rows)
            {
                Vector3 up = (high - low).normalized, normal = Vector3.Cross(up, Vector3.right).normalized;
                // Wound so the rows face outwards, whichever way the slope runs.
                bool flip = normal.y < 0f;
                if (flip) normal = -normal;
                void Face4(int a, int b, int c, int d) { if (flip) s.Quad(a, d, c, b); else s.Quad(a, b, c, d); }
                for (int r = 0; r < rows; r++)
                {
                    float s0 = r / (float)rows - (r == 0 ? .08f : .03f), s1 = (r + 1f) / rows;
                    const int across = 9;
                    var lower = new int[across]; var upper = new int[across];
                    for (int k = 0; k < across; k++)
                    {
                        float x = -.5f + k / (float)(across - 1);
                        float lip = tiles ? (k % 2 == 0 ? .03f : .06f) : .045f + (float)rng.NextDouble() * .025f;
                        Color c = tiles ? ((k / 2 + r) % 2 == 0 ? a : b) : Color.Lerp(a, b, (float)rng.NextDouble() * .7f);
                        Vector3 bottom = Vector3.Lerp(low, high, s0) + normal * lip + Vector3.right * x;
                        Vector3 top = Vector3.Lerp(low, high, s1) + normal * .015f + Vector3.right * x;
                        lower[k] = s.Point(bottom + (tiles ? Vector3.zero : -up * (float)rng.NextDouble() * .03f), Shade(c, .82f));
                        upper[k] = s.Point(top, c);
                    }
                    for (int k = 0; k < across - 1; k++) Face4(lower[k], upper[k], upper[k + 1], lower[k + 1]);
                    // The row's front edge, so its thickness shows at the eave.
                    var edge = new int[across];
                    for (int k = 0; k < across; k++) edge[k] = s.Point(Vector3.Lerp(low, high, s0) + Vector3.right * (-.5f + k / (float)(across - 1)) - normal * .01f, Shade(b, .7f));
                    for (int k = 0; k < across - 1; k++) Face4(edge[k], lower[k], lower[k + 1], edge[k + 1]);
                }
            }
            if (ridge)
            {
                Face(new Vector3(0, 0, .5f), new Vector3(0, .5f, 0), 3);
                Face(new Vector3(0, 0, -.5f), new Vector3(0, .5f, 0), 3);
                foreach (float x in new[]{ -.5f, .5f })
                {
                    s.Facet(new Vector3(x, 0, .5f), new Vector3(x, .5f, 0), new Vector3(x, 0, -.5f), under);
                    s.Facet(new Vector3(x, 0, .5f), new Vector3(x, 0, -.5f), new Vector3(x, .5f, 0), under);
                }
                // A bound bundle along the top.
                s.place = Matrix4x4.TRS(new Vector3(0, .5f, 0), Quaternion.Euler(0, 0, 90), Vector3.one);
                s.Lathe(new[]{ V(0, -.52f), V(.07f, -.52f), V(.08f, -.5f), V(.08f, .5f), V(.07f, .52f), V(0, .52f) }, 8, (t, ang) => Mathf.Repeat(t * 9f, 1f) < .15f ? Beam : StrawDark);
                s.place = Matrix4x4.identity;
                return;
            }
            Face(new Vector3(0, 0, .5f), new Vector3(0, 1f, -.5f), 5);
            // Gable ends, the back and the underside, in the timber under the roof.
            foreach (float x in new[]{ -.5f, .5f })
            {
                s.Facet(new Vector3(x, 0, .5f), new Vector3(x, 1f, -.5f), new Vector3(x, 0, -.5f), under);
                s.Facet(new Vector3(x, 0, .5f), new Vector3(x, 0, -.5f), new Vector3(x, 1f, -.5f), under);
            }
            s.Quad(s.Point(new Vector3(-.5f, 0, -.5f), under), s.Point(new Vector3(-.5f, 1f, -.5f), under), s.Point(new Vector3(.5f, 1f, -.5f), under), s.Point(new Vector3(.5f, 0, -.5f), under));
            s.Quad(s.Point(new Vector3(-.5f, .002f, .5f), under), s.Point(new Vector3(-.5f, .002f, -.5f), under), s.Point(new Vector3(.5f, .002f, -.5f), under), s.Point(new Vector3(.5f, .002f, .5f), under));
        }
        // Convex shapes to walk on: a slope (for roofs and steps) and a ridge.
        static Mesh WedgeCollider(bool ridge)
        {
            var mesh = new Mesh { name = ridge ? "Ridge collider" : "Wedge collider" };
            mesh.vertices = ridge
                ? new[]{ new Vector3(-.5f, 0, .5f), new Vector3(.5f, 0, .5f), new Vector3(-.5f, 0, -.5f), new Vector3(.5f, 0, -.5f), new Vector3(-.5f, .5f, 0), new Vector3(.5f, .5f, 0) }
                : new[]{ new Vector3(-.5f, 0, .5f), new Vector3(.5f, 0, .5f), new Vector3(-.5f, 0, -.5f), new Vector3(.5f, 0, -.5f), new Vector3(-.5f, 1f, -.5f), new Vector3(.5f, 1f, -.5f) };
            mesh.triangles = ridge
                ? new[]{ 0, 2, 1, 1, 2, 3, 0, 1, 5, 0, 5, 4, 2, 4, 5, 2, 5, 3, 0, 4, 2, 1, 3, 5 }
                : new[]{ 0, 2, 1, 1, 2, 3, 0, 1, 5, 0, 5, 4, 2, 4, 5, 2, 5, 3, 0, 4, 2, 1, 3, 5 };
            mesh.RecalculateNormals(); mesh.RecalculateBounds();
            return mesh;
        }

        // ---- Plans: a wall round the edge (the door in the middle of the south wall, windows on the upper row), a
        // floor inside, and a pitched roof over it with the gable ends filled. Cells are centred on the aimed cell.
        static Blueprint House(string id, int w, int d, int wallHeight, string wall, string roof, string floor, bool lantern)
        {
            var cells = new List<BlueprintCell>();
            void Add(int x, int y, int z, string block, int turn = 0) => cells.Add(new BlueprintCell { at = new Vector3Int(x - w / 2, y, z - d / 2), block = block, turn = turn });
            int doorX = w / 2;
            for (int y = 0; y < wallHeight; y++)
                for (int x = 0; x < w; x++)
                    for (int z = 0; z < d; z++)
                    {
                        bool west = x == 0, east = x == w - 1, south = z == 0, north = z == d - 1;
                        if (!west && !east && !south && !north) { if (y == 0 && floor != null) Add(x, 0, z, floor); continue; }
                        if (south && x == doorX) { if (y == 0) Add(x, 0, z, "door", 2); continue; }
                        bool corner = (west || east) && (south || north);
                        bool window = y == 1 && !corner && ((south || north) && (x == 1 || x == w - 2) || (west || east) && z == d / 2);
                        int turn = window ? (south ? 2 : north ? 0 : west ? 3 : 1) : (west || east) && !corner ? 1 : 0;
                        Add(x, y, z, window ? "window" : wall, turn);
                    }
            for (int k = 0; k < d / 2; k++)
            {
                int y = wallHeight + k;
                for (int x = 0; x < w; x++) { Add(x, y, k, roof, 2); Add(x, y, d - 1 - k, roof, 0); }
                for (int z = k + 1; z < d - 1 - k; z++) { Add(0, y, z, wall, 1); Add(w - 1, y, z, wall, 1); }
            }
            // The ridge runs along x, like the rows of the roof under it.
            if (d % 2 == 1) for (int x = 0; x < w; x++) Add(x, wallHeight + d / 2, d / 2, "roof_ridge", 0);
            if (lantern) Add(doorX + 1, 0, -1, "lantern");
            return new Blueprint { id = id, size = new Vector3Int(w, wallHeight + (d + 1) / 2, d), cells = cells.ToArray() };
        }
        static Blueprint Pen(string id, int w, int d)
        {
            var cells = new List<BlueprintCell>();
            void Add(int x, int z, string block, int turn = 0) => cells.Add(new BlueprintCell { at = new Vector3Int(x - w / 2, 0, z - d / 2), block = block, turn = turn });
            for (int x = 0; x < w; x++)
                for (int z = 0; z < d; z++)
                {
                    bool westEast = x == 0 || x == w - 1, southNorth = z == 0 || z == d - 1;
                    if (!westEast && !southNorth) continue;
                    if (westEast && southNorth) { Add(x, z, "post"); continue; }
                    if (z == 0 && x == w / 2) continue;
                    Add(x, z, "fence", westEast ? 1 : 0);
                }
            return new Blueprint { id = id, size = new Vector3Int(w, 1, d), cells = cells.ToArray() };
        }
        static Blueprint[] Blueprints() => new[]
        {
            House("garden_hut", 4, 4, 2, "plank_wall", "thatch_roof", "plank_floor", false),
            House("log_cabin", 5, 5, 2, "log_wall", "thatch_roof", "plank_floor", false),
            House("stone_house", 6, 4, 2, "stone_wall", "tile_roof", "stone_floor", true),
            Pen("fenced_pen", 5, 5),
        };

        [MenuItem("CozyQuest/Rebuild block catalogue")]
        public static void RebuildBlocksMenu() { LoadPalette(); BuildBlockCatalog(); AssetDatabase.SaveAssets(); }
        static BlockCatalog BuildBlockCatalog()
        {
            if (!palette.ContainsKey(CraftMat)) CraftMaterials();
            Directory.CreateDirectory(BuildFolder); Directory.CreateDirectory(BlockIconFolder);
            var catalog = AssetDatabase.LoadAssetAtPath<BlockCatalog>(BlockCatalogPath);
            if (!catalog) { catalog = ScriptableObject.CreateInstance<BlockCatalog>(); AssetDatabase.CreateAsset(catalog, BlockCatalogPath); }
            var kept = new Dictionary<string, Mesh>();
            foreach (Object sub in AssetDatabase.LoadAllAssetRepresentationsAtPath(BlockCatalogPath)) if (sub is Mesh mesh) kept[mesh.name] = mesh;
            var used = new HashSet<string>();
            Mesh Keep(string name, Mesh mesh)
            {
                mesh.name = name; used.Add(name);
                if (kept.TryGetValue(name, out Mesh saved)) { Refill(saved, mesh); Object.DestroyImmediate(mesh); mesh = saved; EditorUtility.SetDirty(saved); }
                else { AssetDatabase.AddObjectToAsset(mesh, catalog); kept[name] = mesh; }
                return mesh;
            }
            Mesh wedge = Keep("Wedge collider", WedgeCollider(false)), ridge = Keep("Ridge collider", WedgeCollider(true));
            var blocks = new List<BlockType>();
            var shots = new List<(Mesh, string, Quaternion)>();
            var temporary = new List<Mesh>();
            Quaternion look = Quaternion.AngleAxis(-12f, Vector3.right) * Quaternion.AngleAxis(215f, Vector3.up);
            foreach (var spec in BlockSpecs)
            {
                Mesh mesh = Keep(spec.id + " block", BlockMesh(spec.id, out Mesh leaf));
                var block = new BlockType { id = spec.id, shape = spec.shape, height = spec.height, costItems = spec.items, costCounts = spec.counts, mesh = mesh };
                if (leaf) block.collider = Keep(spec.id + " leaf", leaf);
                else if (spec.shape == BlockShape.Wedge || spec.shape == BlockShape.Stairs) block.collider = wedge;
                else if (spec.shape == BlockShape.Ridge) block.collider = ridge;
                blocks.Add(block);
                // The door's picture shows its leaf shut in the frame.
                Mesh picture = mesh;
                if (leaf)
                {
                    picture = new Mesh();
                    picture.CombineMeshes(new[]{ new CombineInstance { mesh = mesh, transform = Matrix4x4.identity }, new CombineInstance { mesh = block.collider, transform = Matrix4x4.Translate(new Vector3(-.4f, 0, 0)) } }, true, true);
                    temporary.Add(picture);
                }
                // The door and the window are seen more from the front, so the deep frame does not hide them.
                shots.Add((picture, BlockIconFolder + "/" + spec.id + ".png", spec.id == "door" || spec.id == "window" ? Quaternion.AngleAxis(-10f, Vector3.right) * Quaternion.AngleAxis(196f, Vector3.up) : look));
            }
            foreach (var pair in kept) if (!used.Contains(pair.Key)) Object.DestroyImmediate(pair.Value, true);
            catalog.blocks = blocks.ToArray();
            catalog.blueprints = Blueprints();
            // Each plan's picture: the whole building, as the ghost shows it.
            foreach (Blueprint plan in catalog.blueprints)
            {
                var parts = new List<CombineInstance>();
                foreach (BlueprintCell cell in plan.cells)
                {
                    BlockType block = catalog.Find(cell.block);
                    if (block == null || !block.mesh) continue;
                    Matrix4x4 at = Matrix4x4.TRS(cell.at, Quaternion.Euler(0, 90f * cell.turn, 0), Vector3.one);
                    parts.Add(new CombineInstance { mesh = block.mesh, transform = at });
                    if (block.shape == BlockShape.Door && block.collider) parts.Add(new CombineInstance { mesh = block.collider, transform = at * Matrix4x4.Translate(new Vector3(-.4f, 0, 0)) });
                }
                var whole = new Mesh { indexFormat = IndexFormat.UInt32 };
                whole.CombineMeshes(parts.ToArray(), true, true);
                temporary.Add(whole);
                shots.Add((whole, BlockIconFolder + "/plan " + plan.id + ".png", Quaternion.AngleAxis(-10f, Vector3.right) * Quaternion.AngleAxis(200f, Vector3.up)));
            }
            BakeMeshIcons(shots, 128);
            foreach (Mesh mesh in temporary) Object.DestroyImmediate(mesh);
            foreach (BlockType block in catalog.blocks) block.icon = AssetDatabase.LoadAssetAtPath<Sprite>(BlockIconFolder + "/" + block.id + ".png");
            foreach (Blueprint plan in catalog.blueprints) plan.icon = AssetDatabase.LoadAssetAtPath<Sprite>(BlockIconFolder + "/plan " + plan.id + ".png");
            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssets();
            return catalog;
        }

        // ---- Everything the hammer, the rod and the craft tab need, put into the scene.
        static void InstallCraft(VillagePlayer player, VillageHud hud)
        {
            if (!parent || !player) return;
            InstallEconomyParts(player);
            FishCatalog fish = BuildFishCatalog();
            BlockCatalog blocks = BuildBlockCatalog();
            ItemIcons icons = AssetDatabase.LoadAssetAtPath<ItemIcons>(ItemIconsPath);
            if (icons) { icons.fish = fish; EditorUtility.SetDirty(icons); }
            var belt = player.GetComponent<PlayerToolbelt>();
            MeadowFarming field = belt ? belt.field : null;
            RenovateWell();
            FishingWater pond = BuildPond(field);
            if (field)
            {
                var keep = new List<Bounds>(field.protectedGround);
                Vector2 landing = new Vector2(DockFrom.x - .6f, DockFrom.z);
                keep.RemoveAll(b => Vector2.Distance(new Vector2(b.center.x, b.center.z), PondCentre) < .5f || Vector2.Distance(new Vector2(b.center.x, b.center.z), landing) < .2f);
                keep.Add(PondBounds(.6f));
                // The dock's landing, so nothing is tilled in the way onto it.
                keep.Add(new Bounds(new Vector3(DockFrom.x - .6f, .5f, DockFrom.z), new Vector3(1.4f, 2f, DockWidth + .6f)));
                field.protectedGround = keep.ToArray();
                ClearPondGrass(field);
                EditorUtility.SetDirty(field);
            }
            InstallFishing(player, hud, fish);
            // The world the hammer builds in, keeping clear of the village's props, the well, the stall and the pond.
            Transform stale = parent.Find("Built things");
            if (stale) Object.DestroyImmediate(stale.gameObject);
            var world = Group("Built things").gameObject.AddComponent<BuildWorld>();
            world.catalog = blocks; world.material = palette[CraftMat]; world.field = field;
            world.ground = field && field.meadow ? field.meadow.bounds.max.y : 0f;
            ClearForBuilding(world);
            var build = player.GetComponent<BuildTool>() ?? player.gameObject.AddComponent<BuildTool>();
            build.ghostGood = GhostMaterial("Build ghost fits", new Color(.55f, 1f, .6f, .42f));
            build.ghostBad = GhostMaterial("Build ghost blocked", new Color(1f, .45f, .4f, .42f));
            BuildRocks(field);
            if (hud)
            {
                BuildPalette(hud, player, build);
                BuildCraftTab(hud, player);
            }
            EditorUtility.SetDirty(build);
            // Every wanderer starts with a hammer and a rod; worms come from the stall and from turned soil.
            if (belt)
            {
                var starter = new List<ToolStack>(belt.items);
                bool Has(ToolKind kind) => starter.Exists(t => t != null && t.kind == kind) || Array.Exists(belt.backpackItems, t => t != null && t.kind == kind);
                // Only into free quick slots: Unity would save a gap in the backpack as a hoe.
                foreach (ToolKind kind in new[]{ ToolKind.Hammer, ToolKind.FishingRod, ToolKind.Pickaxe })
                    if (!Has(kind) && starter.Count < PlayerToolbelt.QuickSlotCount) starter.Add(new ToolStack { kind = kind });
                belt.items = starter.ToArray();
                EditorUtility.SetDirty(belt);
            }
            _ = pond;
            // The new labels take the language's font and follow the language.
            if (hud) { InstallFonts(hud); LocalizeBaked(hud); }
        }
        /// <summary>Where the hammer may not build (the lanes, the cottage, the mine, the garden, the props, the pond, the
        /// homestead's own ground) and which bushes give way, measured from the village as it stands now.</summary>
        static void ClearForBuilding(BuildWorld world)
        {
            // Not on the lanes, the cottage, the mine or the garden, the props or the pond; bushes give way instead.
            var clear = new List<Bounds> { PondBounds(.8f) };
            foreach (Vector4 area in keepOut) clear.Add(new Bounds(new Vector3(area.x, .5f, area.y), new Vector3(area.z * 2f, 3f, area.w * 2f)));
            clear.AddRange(PathBounds(.18f));
            foreach (string name in new[]{ "Timber cottage", "Old forest mine", "Kitchen garden" })
            {
                Transform group = parent.Find(name);
                if (!group) continue;
                foreach (MeshRenderer renderer in group.GetComponentsInChildren<MeshRenderer>())
                {
                    Bounds bounds = renderer.bounds;
                    bounds.center = new Vector3(bounds.center.x, .5f, bounds.center.z);
                    bounds.size = new Vector3(bounds.size.x + .25f, 2f, bounds.size.z + .25f);
                    clear.Add(bounds);
                }
            }
            clear.AddRange(HomesteadKeep());
            world.keepClear = clear.ToArray();
            var bushes = new List<Transform>();
            foreach (Transform node in parent.GetComponentsInChildren<Transform>(true)) if (node.name == "Leafy bush") bushes.Add(node);
            world.undergrowth = bushes.ToArray();
            EditorUtility.SetDirty(world);
        }

        // The coin purse and the market's order board are made with the village (Build); a scene built before them gets
        // them here, in place, without resetting anything else.
        static void InstallEconomyParts(VillagePlayer player)
        {
            if (!player.GetComponent<PlayerWallet>()) { player.gameObject.AddComponent<PlayerWallet>(); EditorUtility.SetDirty(player.gameObject); }
            Transform stall = parent.Find("Village details/Village market stall");
            if (!stall || stall.GetComponentInChildren<MarketOrders>(true)) return;
            var orders = NoShadow(Box("Market order board", new Vector3(-1.18f, 1.58f, -.48f), new Vector3(.76f, .52f, .055f), "Dark", stall, false));
            orders.AddComponent<MarketOrders>();
            NoShadow(Box("Market sign trim", new Vector3(-1.18f, 1.88f, -.48f), new Vector3(.9f, .08f, .08f), "Wood", stall, false));
        }
        static Material GhostMaterial(string name, Color tint)
        {
            var material = ShaderMaterial(name, "CozyQuest/Ghost");
            material.SetColor("_BaseColor", tint); material.renderQueue = 3000;
            EditorUtility.SetDirty(material);
            return material;
        }

        // ---- The well, rebuilt as one crafted piece: a round wall of fitted stones, two posts and a shingled roof, a
        // windlass with its crank, the rope and a bucket, and water inside. It keeps its node, so the meadow and the
        // checks still find it.
        static void RenovateWell()
        {
            Transform well = parent.Find("Village details/Village well");
            if (!well) return;
            var stale = new List<GameObject>();
            foreach (Transform child in well) stale.Add(child.gameObject);
            foreach (GameObject go in stale) Object.DestroyImmediate(go);
            // The old masonry ring was laid over it in the storybook pass; lay that pass again without it.
            Mat("Oak grain");
            CraftVillageProps();
            var s = Crafted(3732); var rng = new System.Random(51);
            Color stoneA = Hex("A8A294", .14f), stoneB = Hex("C2BAA8", .14f), mortar = Hex("7A7264", .04f), moss = Hex("6E8E3E", .04f), cap = Hex("D0C8B6", .16f);
            Color post = Hex("6A4A30", .12f), shingle = Hex("9A5A3A", .14f), shingleDark = Hex("7E4630", .12f), rope = Hex("CDB58A", .08f), wood = Hex("A87A4A", .12f), iron = Hex("4A4A4E", .6f);
            // The round wall: a mortar drum with fitted stones on it, and a capstone rim.
            s.Lathe(new[]{ V(0, 0f), V(.84f, 0f), V(.86f, .05f), V(.8f, .1f), V(.8f, .72f), V(.62f, .72f), V(.62f, .1f), V(0, .1f) }, 20, (t, a) => mortar);
            for (int row = 0; row < 4; row++)
                for (int i = 0; i < 14; i++)
                {
                    float angle = (i + (row % 2) * .5f) * Mathf.PI * 2f / 14f;
                    Vector3 at = new Vector3(Mathf.Cos(angle) * .8f, .12f + row * .15f, Mathf.Sin(angle) * .8f);
                    Color c = row == 0 && i % 4 == 0 ? moss : Color.Lerp(stoneA, stoneB, (float)rng.NextDouble());
                    s.At(Matrix4x4.TRS(at, Quaternion.Euler(0, -angle * Mathf.Rad2Deg, 0), Vector3.one));
                    s.Pillow(Vector3.zero, new Vector3(.07f, .07f, .17f), 3.6f, 8, 4, d => d.y > .5f ? Shade(c, 1.08f) : c);
                }
            s.At(Matrix4x4.identity);
            s.Lathe(new[]{ V(.58f, .7f), V(.86f, .7f), V(.88f, .74f), V(.86f, .79f), V(.6f, .79f), V(.58f, .75f) }, 20, (t, a) => Odd(a, 20) ? cap : Shade(cap, .92f));
            // The water, dark and still, a little below the rim.
            s.Lathe(new[]{ V(.62f, .52f), V(0, .52f) }, 20, (t, a) => Hex("2E5A62", .9f));
            // Posts, a cross beam and the windlass.
            foreach (float x in new[]{ -.72f, .72f })
            {
                s.Block(new Vector3(x, 1.25f, 0), new Vector3(.14f, 2.1f, .14f), post);
                s.Block(new Vector3(x, .78f, 0), new Vector3(.2f, .12f, .2f), Shade(post, .9f));
            }
            s.place = Matrix4x4.TRS(new Vector3(0, 1.72f, 0), Quaternion.Euler(0, 0, 90), Vector3.one);
            s.Lathe(new[]{ V(0, -.8f), V(.035f, -.8f), V(.035f, -.4f), V(.075f, -.38f), V(.075f, .38f), V(.035f, .4f), V(.035f, .8f), V(0, .8f) }, 10, (t, a) => t > .25f && t < .75f ? Shade(rope, .9f) : wood);
            s.place = Matrix4x4.identity;
            s.Tube(new[]{ new Vector3(.8f, 1.72f, 0), new Vector3(.86f, 1.72f, 0), new Vector3(.86f, 1.52f, .06f), new Vector3(.92f, 1.52f, .06f) }, t => .016f, 5, t => iron, false);
            s.Block(new Vector3(.97f, 1.52f, .06f), new Vector3(.1f, .04f, .04f), wood);
            // The rope down to the bucket, which hangs over the water.
            s.Tube(new[]{ new Vector3(0, 1.65f, .07f), new Vector3(0, 1.3f, .07f), new Vector3(0, 1.02f, .07f) }, t => .012f, 5, t => rope, false);
            s.place = Matrix4x4.Translate(new Vector3(0, .82f, .07f));
            s.Lathe(new[]{ V(0, 0f), V(.12f, 0f), V(.14f, .18f), V(.13f, .19f), V(.12f, .02f), V(0, .02f) }, 12, (t, a) => t > .3f && t < .45f || t > .1f && t < .15f ? iron : wood);
            s.place = Matrix4x4.identity;
            s.Tube(Curve(new Vector3(-.14f, 1f, .07f), new Vector3(0, 1.1f, .07f), new Vector3(.14f, 1f, .07f), 7), t => .006f, 4, t => iron, false);
            // The roof: shingles in rows on two slopes, a ridge board on top.
            foreach (float side in new[]{ -1f, 1f })
                for (int row = 0; row < 5; row++)
                {
                    float z0 = side * (.95f - row * .19f), y0 = 2.1f + row * .13f;
                    for (int k = 0; k < 9; k++)
                    {
                        float x = -.9f + k * .225f + (row % 2) * .11f;
                        if (x > .95f) continue;
                        s.Block(new Vector3(x, y0, z0), new Vector3(.22f, .035f, .26f), Quaternion.Euler(side * 34f, 0, 0), (k + row) % 3 == 0 ? shingleDark : shingle);
                    }
                }
            s.Block(new Vector3(0, 2.72f, 0), new Vector3(1.96f, .08f, .12f), post);
            foreach (float x in new[]{ -.72f, .72f }) s.Block(new Vector3(x, 2.3f, 0), new Vector3(.12f, .5f, .12f), post);
            var mesh = MeshObject("Well", SaveMesh("Village well crafted", s.Build("Village well")), Vector3.zero, Vector3.one, CraftMat, well);
            // Something solid to walk round.
            var body = new GameObject("Well wall"); body.transform.SetParent(well, false);
            var round = body.AddComponent<CapsuleCollider>(); round.center = new Vector3(0, 1f, 0); round.radius = .86f; round.height = 2.4f;
            _ = mesh;
        }

        // ---- Rocks: grey outcrops about the meadow edge that the hammer breaks for stone.
        static void BuildRocks(MeadowFarming field)
        {
            Transform stale = parent.Find("Meadow rocks");
            if (stale) Object.DestroyImmediate(stale.gameObject);
            Transform rocks = Group("Meadow rocks");
            // Grey chips for every blow.
            var chipsGo = new GameObject("Rock chips"); chipsGo.transform.SetParent(rocks, false);
            var chips = chipsGo.AddComponent<ParticleSystem>();
            chips.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = chips.main;
            main.loop = false; main.playOnAwake = false; main.maxParticles = 160; main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = new ParticleSystem.MinMaxCurve(.5f, .9f); main.startSpeed = 0f; main.gravityModifier = 1.4f;
            main.startRotation3D = true; main.startRotationX = main.startRotationY = main.startRotationZ = new ParticleSystem.MinMaxCurve(0f, 6.28f);
            var emission = chips.emission; emission.rateOverTime = 0f;
            var shape = chips.shape; shape.enabled = false;
            var chipRenderer = chipsGo.GetComponent<ParticleSystemRenderer>();
            chipRenderer.renderMode = ParticleSystemRenderMode.Mesh; chipRenderer.alignment = ParticleSystemRenderSpace.World;
            chipRenderer.mesh = SaveMesh("Rock chip", StoneChipMesh()); chipRenderer.sharedMaterial = palette[CraftMat]; chipRenderer.shadowCastingMode = ShadowCastingMode.Off;
            // Open meadow, away from the lanes, the props, trees and bushes, the wanderer's start and each other.
            var rng = new System.Random(612);
            var spots = new List<Vector2>();
            for (float x = -17f; x <= 17f; x += 1.5f) for (float z = -17f; z <= 17f; z += 1.5f) spots.Add(new Vector2(x + Range(rng, -.4f, .4f), z + Range(rng, -.4f, .4f)));
            for (int i = spots.Count - 1; i > 0; i--) { int j = rng.Next(i + 1); (spots[i], spots[j]) = (spots[j], spots[i]); }
            Physics.SyncTransforms();
            var placed = new List<Vector2>();
            int made = 0;
            foreach (Vector2 spot in spots)
            {
                if (made >= 7) break;
                if (placed.Exists(p => Vector2.Distance(p, spot) < 7f) || Vector2.Distance(spot, new Vector2(0f, -6f)) < 4f || !MeadowClear(spot.x, spot.y, 1.2f, 1.8f)) continue;
                Vector3 at = new Vector3(spot.x, field && field.meadow ? field.meadow.bounds.max.y : 0f, spot.y);
                var probe = new Bounds(at + Vector3.up * .6f, new Vector3(2.6f, 1f, 2.6f));
                bool blocked = PondBounds(1f).Intersects(probe);
                if (field) foreach (Bounds area in field.protectedGround) if (area.Intersects(probe)) blocked = true;
                foreach (Collider hit in Physics.OverlapBox(probe.center, probe.extents, Quaternion.identity, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                    if (!field || hit != field.meadow) blocked = true;
                if (blocked) continue;
                placed.Add(spot);
                var s = Crafted(4397);
                Color grey = Hex("75736E", .14f), light = Hex("8E8B84", .14f), dark = Hex("55534E", .08f), moss = Hex("5E7E3A", .04f);
                int lumps = 2 + rng.Next(2);
                for (int i = 0; i < lumps; i++)
                {
                    float r = Range(rng, .32f, .5f) * (i == 0 ? 1.2f : .8f), a = Range(rng, 0f, 6.28f);
                    Vector3 c = i == 0 ? Vector3.zero : new Vector3(Mathf.Cos(a) * .45f, 0, Mathf.Sin(a) * .45f);
                    s.Pillow(c + Vector3.up * r * .55f, new Vector3(r, r * .7f, r * Range(rng, .8f, 1.1f)), 2.4f, 12, 8,
                        d => d.y > .85f && (int)(d.x * 10f) % 4 == 0 ? moss : d.y > .5f ? light : d.y < -.1f ? dark : grey);
                }
                var rock = new GameObject("Meadow rock"); rock.transform.SetParent(rocks, false);
                rock.transform.SetPositionAndRotation(at, Quaternion.Euler(0, Range(rng, 0f, 360f), 0));
                var model = MeshObject("Rock", SaveMesh("Meadow rock " + (made + 1), s.Build("Meadow rock")), Vector3.zero, Vector3.one, CraftMat, rock.transform);
                var solid = rock.AddComponent<SphereCollider>(); solid.center = new Vector3(0, .35f, 0); solid.radius = .72f;
                var breakable = rock.AddComponent<BreakableRock>(); breakable.chips = chips;
                SetWorldId(breakable, "rock", at);
                _ = model;
                made++;
            }
        }
        static Mesh StoneChipMesh()
        {
            var s = new Sculpt(); var rng = new System.Random(9);
            s.Blob(Vector3.zero, new Vector3(.5f, .35f, .45f), 6, 4, rng, d => Color.white, .25f);
            return s.Build("Rock chip");
        }

        // ---- The hammer's palette, down the left side of the screen while it is in hand.
        static void BuildPalette(VillageHud hud, VillagePlayer player, BuildTool build)
        {
            Replace(hud, "Build palette");
            var palette = hud.GetComponent<BuildPanel>() ?? hud.gameObject.AddComponent<BuildPanel>();
            // Cozy Crafted: bigger cards for the block pictures, and text that reads at a glance.
            const float card = 46f, gap = 5f, left = 12f;
            const int columns = 4;
            int blockCount = BlockSpecs.Length, planCount = Blueprints().Length;
            int blockRows = (blockCount + columns - 1) / columns, planRows = (planCount + columns - 1) / columns;
            float width = left * 2f + columns * card + (columns - 1) * gap;
            float height = 34f + blockRows * (card + gap) + 24f + planRows * (card + gap) + 104f;
            // Under the date card, clear of the minimap in the bottom-left corner.
            RectTransform panel = Panel("Build palette", hud.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(8, -160), new Vector2(width, height));
            Skin(panel, "Panel", 2.2f).raycastTarget = true;
            Label("Blocks", panel, Lang.English("ui.blocks"), new Vector2(left, -12), new Vector2(width - left * 2f, 18), 14, FontStyle.Bold).color = Ink;
            RectTransform Card(string name, int index, float top)
            {
                RectTransform c = Panel(name, panel, new Vector2(0, 1), new Vector2(0, 1), new Vector2(left + index % columns * (card + gap), top - index / columns * (card + gap)), new Vector2(card, card));
                Skin(c, "Card", 2.6f).raycastTarget = true;
                Picture("Icon", c, new Vector2(.5f, .5f), Vector2.zero, new Vector2(card - 8, card - 8));
                return c;
            }
            var blocks = new RectTransform[blockCount];
            for (int i = 0; i < blockCount; i++) blocks[i] = Card("Block " + BlockSpecs[i].id, i, -34);
            float plansTop = -34 - blockRows * (card + gap) - 4;
            Label("Plans", panel, Lang.English("ui.plans"), new Vector2(left, plansTop), new Vector2(width - left * 2f, 18), 14, FontStyle.Bold).color = Ink;
            var plans = new RectTransform[planCount];
            for (int i = 0; i < planCount; i++) plans[i] = Card("Plan " + (i + 1), i, plansTop - 22);
            float infoTop = plansTop - 22 - planRows * (card + gap) - 2;
            Text name = Label("Chosen", panel, "", new Vector2(left, infoTop), new Vector2(width - left * 2f, 20), 15, FontStyle.Bold);
            name.color = Ink; name.resizeTextForBestFit = true; name.resizeTextMinSize = 10; name.resizeTextMaxSize = 15;
            Text cost = Label("Cost", panel, "", new Vector2(left, infoTop - 22), new Vector2(width - left * 2f, 40), 12, FontStyle.Normal);
            cost.color = InkMuted; cost.supportRichText = true;
            Text keys = Label("Keys", panel, "", new Vector2(left, infoTop - 62), new Vector2(width - left * 2f, 42), 11, FontStyle.Normal);
            keys.color = InkMuted; keys.horizontalOverflow = HorizontalWrapMode.Wrap;
            panel.gameObject.SetActive(false);
            palette.panel = panel; palette.blockCards = blocks; palette.planCards = plans; palette.chosenName = name; palette.chosenCost = cost; palette.keys = keys;
            palette.cardSprite = Ui("Card"); palette.cardChosen = Ui("Card worn"); palette.player = player;
            var ignore = new List<RectTransform> { panel };
            foreach (string blocking in new[]{ "Hotbar", "Rows button", "Pattern button", "Settings button", "Info button" })
            {
                Transform found = hud.transform.Find(blocking);
                if (found) ignore.Add((RectTransform)found);
            }
            build.ignoreAreas = ignore.ToArray();
            EditorUtility.SetDirty(palette);
        }

        // ---- The CRAFT tab of the bag: tabs down its left edge, and a page with a card for every recipe and the
        // chosen recipe's picture, what it needs, and a Craft button.
        static void BuildCraftTab(VillageHud hud, VillagePlayer player)
        {
            var window = hud.GetComponent<InventoryWindow>();
            if (!window || !window.panel) return;
            RectTransform panel = window.panel;
            foreach (string stale in new[]{ "Bag tab", "Craft tab", "Craft page" }) { Transform old = panel.Find(stale); if (old) Object.DestroyImmediate(old.gameObject); }
            // The bag's own contents move onto a page of their own, which hides while crafting.
            Transform page = panel.Find("Bag page");
            if (!page)
            {
                page = new GameObject("Bag page", typeof(RectTransform)).transform; page.SetParent(panel, false);
                Stretch((RectTransform)page, 0f);
                var move = new List<Transform>();
                foreach (Transform child in panel)
                    if (child != page && (child.name.StartsWith("Backpack") || child.name.StartsWith("Quick slot") || child.name == "Equipment" || child.name == "Detail")) move.Add(child);
                foreach (Transform child in move) child.SetParent(page, true);
            }
            RectTransform Tab(string name, string key, string icon, float y)
            {
                RectTransform tab = Panel(name, panel, new Vector2(0, 1), new Vector2(1, 1), new Vector2(2, y), new Vector2(76, 70));
                Skin(tab, "Card", 2.4f).raycastTarget = true;
                Picture("Icon", tab, new Vector2(.5f, 1), new Vector2(0, -26), new Vector2(38, 38)).sprite = AssetDatabase.LoadAssetAtPath<Sprite>(IconFolder + "/" + icon + ".png");
                Text title = Label("Title", tab, Lang.English(key), new Vector2(3, -48), new Vector2(70, 18), 11, FontStyle.Bold);
                title.alignment = TextAnchor.UpperCenter; title.color = Ink;
                title.resizeTextForBestFit = true; title.resizeTextMinSize = 8; title.resizeTextMaxSize = 11;
                return tab;
            }
            RectTransform bagTab = Tab("Bag tab", "ui.tab_bag", "Item", -40), craftTab = Tab("Craft tab", "ui.tab_craft", "Hammer", -116);
            // The craft page: two rows of category tabs along the top; under them the recipe cards of the chosen
            // category on the left, a page at a time, and the chosen recipe on the right.
            var craftPage = new GameObject("Craft page", typeof(RectTransform)).GetComponent<RectTransform>();
            craftPage.SetParent(panel, false); Stretch(craftPage, 0f);
            var craft = hud.GetComponent<CraftPanel>() ?? hud.gameObject.AddComponent<CraftPanel>();
            const float left = 36f, card = 58f, cardHeight = 74f, gap = 5f, tabHeight = 26f, tabGap = 6f;
            const int columns = 5, rows = 3, tabColumns = 6;
            var categories = (CraftCategory[])System.Enum.GetValues(typeof(CraftCategory));
            float tabWidth = (panel.sizeDelta.x - left * 2f - tabGap * (tabColumns - 1)) / tabColumns;
            var tabs = new RectTransform[categories.Length];
            FurnitureCatalog furniture = AssetDatabase.LoadAssetAtPath<FurnitureCatalog>(FurnitureCatalogPath);
            string[] tabIcons = { "Hammer", "FishingRod", "FertiliserGrowth", "small_chest", "simple_workbench", "campfire", "sturdy_bed", "wooden_fence", "lantern_post", "flower_pot", "tool_rack", "glass_greenhouse" };
            for (int i = 0; i < categories.Length; i++)
            {
                RectTransform tab = Panel("Category " + categories[i], craftPage, new Vector2(0, 1), new Vector2(0, 1),
                    new Vector2(left + i % tabColumns * (tabWidth + tabGap), -54 - i / tabColumns * (tabHeight + 5f)), new Vector2(tabWidth, tabHeight));
                Skin(tab, "Card", 2.6f).raycastTarget = true;
                Image icon = Picture("Icon", tab, new Vector2(0, .5f), new Vector2(14, 0), new Vector2(20, 20));
                icon.sprite = i < 3 ? AssetDatabase.LoadAssetAtPath<Sprite>(IconFolder + "/" + tabIcons[i] + ".png") : furniture ? furniture.Icon(tabIcons[i]) : null;
                icon.preserveAspect = true;
                Text title = Label("Title", tab, Lang.English("craft.cat." + categories[i].ToString().ToLowerInvariant()), new Vector2(26, -5), new Vector2(tabWidth - 29, tabHeight - 8), 10, FontStyle.Bold);
                title.color = Ink; title.alignment = TextAnchor.MiddleLeft;
                title.resizeTextForBestFit = true; title.resizeTextMinSize = 7; title.resizeTextMaxSize = 10;
                tabs[i] = tab;
            }
            const float top = -120f;
            // Written by the craft page itself (the category and its count), so it starts empty: a baked English word
            // here would be taken over by the language labels and put back on every change of language.
            Text heading = Label("Category title", craftPage, "", new Vector2(left, top), new Vector2(300, 16), 12, FontStyle.Bold);
            heading.color = Ink;
            var cards = new RectTransform[columns * rows];
            for (int i = 0; i < cards.Length; i++)
            {
                RectTransform c = Panel("Recipe " + (i + 1), craftPage, new Vector2(0, 1), new Vector2(0, 1),
                    new Vector2(left + i % columns * (card + gap), top - 20 - i / columns * (cardHeight + gap)), new Vector2(card, cardHeight));
                Skin(c, "Card", 2.6f).raycastTarget = true;
                Picture("Icon", c, new Vector2(.5f, 1), new Vector2(0, -26), new Vector2(40, 40)).preserveAspect = true;
                Text title = Label("Title", c, "", new Vector2(3, -49), new Vector2(card - 6, 24), 10, FontStyle.Bold);
                title.alignment = TextAnchor.UpperCenter; title.color = Ink; title.horizontalOverflow = HorizontalWrapMode.Wrap;
                title.resizeTextForBestFit = true; title.resizeTextMinSize = 7; title.resizeTextMaxSize = 9;
                Text count = Label("Count", c, "", Vector2.zero, new Vector2(34, 14), 10, FontStyle.Bold);
                count.rectTransform.anchorMin = count.rectTransform.anchorMax = count.rectTransform.pivot = Vector2.one;
                count.rectTransform.anchoredPosition = new Vector2(-5, -4); count.alignment = TextAnchor.UpperRight; count.color = InkMuted;
                cards[i] = c;
            }
            float detailLeft = left + columns * (card + gap) + 14f, detailWidth = panel.sizeDelta.x - detailLeft - left;
            RectTransform box = Panel("Chosen recipe", craftPage, new Vector2(0, 1), new Vector2(0, 1), new Vector2(detailLeft, top), new Vector2(detailWidth, 284));
            Skin(box, "Card", 2.2f);
            Image result = Picture("Result", box, new Vector2(.5f, 1), new Vector2(0, -40), new Vector2(62, 62));
            result.preserveAspect = true;
            Text name = Label("Title", box, "", new Vector2(12, -74), new Vector2(detailWidth - 24, 22), 15, FontStyle.Bold);
            name.alignment = TextAnchor.UpperCenter; name.color = Ink; name.resizeTextForBestFit = true; name.resizeTextMinSize = 10; name.resizeTextMaxSize = 15;
            Text about = Label("About", box, "", new Vector2(12, -98), new Vector2(detailWidth - 24, 40), 11, FontStyle.Normal);
            about.color = InkMuted; about.horizontalOverflow = HorizontalWrapMode.Wrap; about.alignment = TextAnchor.UpperCenter;
            about.resizeTextForBestFit = true; about.resizeTextMinSize = 8; about.resizeTextMaxSize = 11;
            Label("Needs heading", box, Lang.English("ui.needs"), new Vector2(12, -142), new Vector2(detailWidth - 24, 16), 11, FontStyle.Bold).color = Ink;
            Text needs = Label("Needs", box, "", new Vector2(12, -158), new Vector2(detailWidth - 24, 48), 12, FontStyle.Normal);
            needs.color = Ink; needs.supportRichText = true; needs.horizontalOverflow = HorizontalWrapMode.Wrap;
            needs.resizeTextForBestFit = true; needs.resizeTextMinSize = 8; needs.resizeTextMaxSize = 12;
            RectTransform button = Panel("Craft button", box, new Vector2(.5f, 0), new Vector2(.5f, 0), new Vector2(0, 10), new Vector2(detailWidth - 40, 36));
            Skin(button, "Ribbon", 1.6f).raycastTarget = true;
            Text label = Centred(button, Lang.English("ui.craft"), 15, true, Cream); label.rectTransform.offsetMin = new Vector2(0, 3);
            Text note = Label("Note", box, "", new Vector2(12, -208), new Vector2(detailWidth - 24, 28), 11, FontStyle.Bold);
            note.color = Ink; note.horizontalOverflow = HorizontalWrapMode.Wrap; note.alignment = TextAnchor.UpperCenter;
            note.resizeTextForBestFit = true; note.resizeTextMinSize = 8; note.resizeTextMaxSize = 11;
            RectTransform previous = Panel("Previous craft page", craftPage, new Vector2(0, 0), new Vector2(0, 0), new Vector2(left + 16, 18), new Vector2(30, 28));
            Skin(previous, "Card", 1.5f).raycastTarget = true;
            Centred(previous, "<", 18, true, Ink);
            RectTransform next = Panel("Next craft page", craftPage, new Vector2(0, 0), new Vector2(0, 0), new Vector2(left + 54, 18), new Vector2(30, 28));
            Skin(next, "Card", 1.5f).raycastTarget = true;
            Centred(next, ">", 18, true, Ink);
            Text pageNumber = Label("Craft page number", craftPage, "", Vector2.zero, new Vector2(64, 28), 11, FontStyle.Bold);
            pageNumber.rectTransform.anchorMin = pageNumber.rectTransform.anchorMax = pageNumber.rectTransform.pivot = Vector2.zero;
            pageNumber.rectTransform.anchoredPosition = new Vector2(left + 92, 18);
            pageNumber.color = InkMuted; pageNumber.alignment = TextAnchor.MiddleLeft;
            craftPage.gameObject.SetActive(false);
            craft.page = craftPage; craft.cards = cards; craft.resultIcon = result; craft.title = name; craft.description = about; craft.needs = needs; craft.note = note;
            craft.craftButton = button; craft.previousPage = previous; craft.nextPage = next; craft.pageLabel = pageNumber;
            craft.tabs = tabs; craft.categoryTitle = heading; craft.tabSprite = Ui("Card"); craft.tabActive = Ui("Card worn");
            craft.icons = AssetDatabase.LoadAssetAtPath<ItemIcons>(ItemIconsPath); craft.cardSprite = Ui("Card"); craft.cardChosen = Ui("Card worn"); craft.player = player;
            window.bagTab = bagTab; window.craftTab = craftTab; window.bagPage = (RectTransform)page; window.craft = craft;
            window.tabSprite = Ui("Card"); window.tabActive = Ui("Card worn");
            EditorUtility.SetDirty(craft); EditorUtility.SetDirty(window);
        }
    }
}
