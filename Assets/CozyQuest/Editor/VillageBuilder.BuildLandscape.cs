using System;
using System.Collections.Generic;
using UnityEngine;
using static CozyQuest.Editor.Sculpt;

namespace CozyQuest.Editor
{
    // The hammer's landscape tab (2026-09-28): the ground and what grows and flows on it, a cell at a time, so a player can
    // shape a garden or a hill the way the village's own are made — turf on earth, slopes and corners of it, lanes of
    // trodden earth with flagstones or cobbles, gravel, rock in strata, mossy boulders, clipped hedges, flowers in beds and
    // wild, reeds and ferns, a stump and a fallen log, three kinds of young tree, water with lilies or brook stones and a
    // bank, the pond's jetty, a footbridge, a stone bridge and the mouth of a mine. Built water can be drunk from.
    public static partial class VillageBuilder
    {
        static readonly Color KitTurfA = Hex("6FA544", .04f), KitTurfB = Hex("8DBA4E", .04f), KitTurfSun = Hex("B4CC66", .04f), KitTurfDeep = Hex("4E883A", .04f),
            KitSoilA = Hex("7A6244", .02f), KitSoilB = Hex("8E7452", .02f), KitSoilDark = Hex("5E4A34", .02f),
            KitWaterDeep = Hex("2E6E72", .85f), KitWaterMid = Hex("3F8A88", .85f), KitWaterLight = Hex("6FB3A8", .85f), KitFoam = Hex("E4F1EC", .9f),
            KitStem = Hex("4F7F36", .1f), KitHeart = Hex("F2C43C", .2f);
        static readonly Color[] KitBlooms = { Hex("FFFBEE", .2f), Hex("FFD95C", .2f), Hex("93B4F2", .2f), Hex("F58FAE", .2f), Hex("B9A3D6", .2f), Hex("E2553A", .2f) };

        static List<Design> LandscapeDesigns()
        {
            var flat = new[]{ Box3(0, .03f, 0, 1f, .06f, 1f) };
            var trees = new[]{ (Items.Wood, 2) };
            return new List<Design>
            {
                new Design { id = "grass_block", tab = BuildCategory.Landscape, stuff = new[]{ "earth" }, faces = false, draw = DrawGrassBlock },
                new Design { id = "grass_slope", tab = BuildCategory.Landscape, shape = BlockShape.Wedge, stuff = new[]{ "earth" }, draw = DrawGrassSlope },
                new Design { id = "grass_corner", tab = BuildCategory.Landscape, shape = BlockShape.Wedge, stuff = new[]{ "earth" }, draw = DrawGrassCorner,
                    hull = new[]{ new Vector3(-.5f, 0, .5f), new Vector3(.5f, 0, .5f), new Vector3(.5f, 0, -.5f), new Vector3(-.5f, 0, -.5f), new Vector3(-.5f, 1f, -.5f) } },
                new Design { id = "lane", tab = BuildCategory.Landscape, shape = BlockShape.Boxes, boxes = flat, stuff = new[]{ "earth", "stone", "cobble" }, faces = false, draw = DrawLane },
                new Design { id = "gravel_path", tab = BuildCategory.Landscape, shape = BlockShape.Boxes, boxes = flat, stuff = new[]{ "stone" }, faces = false, draw = DrawGravelPath },
                new Design { id = "rock_block", tab = BuildCategory.Landscape, stuff = new[]{ "stone" }, amount = 2, faces = false, draw = DrawRockBlock },
                new Design { id = "rock_slope", tab = BuildCategory.Landscape, shape = BlockShape.Wedge, stuff = new[]{ "stone" }, amount = 2, draw = DrawRockSlope },
                new Design { id = "boulder", tab = BuildCategory.Landscape, shape = BlockShape.Boxes, boxes = new[]{ Box3(0, .33f, 0, .9f, .66f, .8f) }, stuff = new[]{ "stone" }, amount = 2, faces = false, draw = DrawBoulder },
                new Design { id = "rock_pile", tab = BuildCategory.Landscape, shape = BlockShape.Boxes, boxes = new[]{ Box3(0, .2f, 0, .9f, .4f, .9f) }, stuff = new[]{ "stone" }, faces = false, draw = DrawRockPile },
                new Design { id = "hedge", tab = BuildCategory.Landscape, stuff = new[]{ "greenery" }, amount = 2, faces = false, draw = k => DrawHedge(k, .95f, .46f) },
                new Design { id = "low_hedge", tab = BuildCategory.Landscape, shape = BlockShape.Boxes, boxes = new[]{ Box3(0, .28f, 0, 1f, .56f, .6f) }, stuff = new[]{ "greenery" }, draw = k => DrawHedge(k, .56f, .28f) },
                new Design { id = "topiary", tab = BuildCategory.Landscape, shape = BlockShape.Boxes, boxes = new[]{ Box3(0, .5f, 0, .5f, 1f, .5f) }, stuff = new[]{ "greenery" }, amount = 2, faces = false, draw = DrawTopiary },
                new Design { id = "bush", tab = BuildCategory.Landscape, shape = BlockShape.Boxes, boxes = new[]{ Box3(0, .35f, 0, .8f, .7f, .8f) }, stuff = new[]{ "greenery" }, faces = false, draw = DrawBush },
                new Design { id = "flower_bed", tab = BuildCategory.Landscape, shape = BlockShape.Boxes, boxes = new[]{ Box3(0, .1f, 0, 1f, .2f, 1f) }, stuff = new[]{ "greenery" }, amount = 2, faces = false, draw = DrawFlowerBed },
                new Design { id = "wildflowers", tab = BuildCategory.Landscape, shape = BlockShape.Boxes, boxes = new[]{ Box3(0, .12f, 0, 1f, .24f, 1f) }, stuff = new[]{ "greenery" }, faces = false, draw = DrawWildflowers },
                new Design { id = "reeds", tab = BuildCategory.Landscape, shape = BlockShape.Boxes, boxes = new[]{ Box3(0, .45f, 0, .8f, .9f, .8f) }, stuff = new[]{ "greenery" }, faces = false, draw = DrawReeds },
                new Design { id = "ferns", tab = BuildCategory.Landscape, shape = BlockShape.Boxes, boxes = new[]{ Box3(0, .22f, 0, .9f, .44f, .9f) }, stuff = new[]{ "greenery" }, faces = false, draw = DrawFerns },
                new Design { id = "mushrooms", tab = BuildCategory.Landscape, shape = BlockShape.Boxes, boxes = new[]{ Box3(0, .08f, 0, .8f, .16f, .8f) }, stuff = new[]{ "greenery" }, faces = false, draw = DrawMushrooms },
                new Design { id = "stump", tab = BuildCategory.Landscape, shape = BlockShape.Boxes, boxes = new[]{ Box3(0, .21f, 0, .6f, .42f, .6f) }, stuff = new[]{ "log" }, faces = false, draw = DrawStump },
                new Design { id = "fallen_log", tab = BuildCategory.Landscape, shape = BlockShape.Boxes, boxes = new[]{ Box3(0, .18f, 0, 1f, .36f, .42f) }, stuff = new[]{ "log" }, amount = 2, draw = DrawFallenLog },
                new Design { id = "young_tree", tab = BuildCategory.Landscape, shape = BlockShape.Boxes, height = 2, stuff = new[]{ "greenery" }, amount = 2, extra = trees, faces = false, draw = DrawYoungTree,
                    boxes = new[]{ Box3(0, .55f, 0, .2f, 1.1f, .2f), Box3(0, 1.45f, 0, .9f, .8f, .9f) } },
                new Design { id = "fir_tree", tab = BuildCategory.Landscape, shape = BlockShape.Boxes, height = 2, boxes = new[]{ Box3(0, 1f, 0, .7f, 2f, .7f) }, stuff = new[]{ "greenery" }, amount = 2, extra = trees, faces = false, draw = DrawFirTree },
                new Design { id = "birch_tree", tab = BuildCategory.Landscape, shape = BlockShape.Boxes, height = 2, stuff = new[]{ "greenery" }, amount = 2, extra = trees, faces = false, draw = DrawBirchTree,
                    boxes = new[]{ Box3(0, .6f, 0, .18f, 1.2f, .18f), Box3(0, 1.5f, 0, .8f, .8f, .8f) } },
                new Design { id = "pond_water", tab = BuildCategory.Landscape, shape = BlockShape.Boxes, boxes = flat, stuff = new[]{ "water" }, faces = false, draw = k => WaterSurface(k, -.5f, .5f, -.5f, .5f, .05f) },
                new Design { id = "lily_pond", tab = BuildCategory.Landscape, shape = BlockShape.Boxes, boxes = flat, stuff = new[]{ "water" }, extra = new[]{ (Items.Fibre, 1) }, faces = false, draw = DrawLilyPond },
                new Design { id = "brook_stones", tab = BuildCategory.Landscape, shape = BlockShape.Boxes, boxes = flat, stuff = new[]{ "water" }, extra = new[]{ (Items.Stone, 1) }, faces = false, draw = DrawBrookStones },
                new Design { id = "pond_bank", tab = BuildCategory.Landscape, shape = BlockShape.Boxes, stuff = new[]{ "water" }, extra = new[]{ (Items.Stone, 1) }, draw = DrawPondBank,
                    boxes = new[]{ Box3(0, .03f, 0, 1f, .06f, 1f), Box3(0, .13f, -.33f, 1f, .26f, .34f) } },
                new Design { id = "jetty", tab = BuildCategory.Landscape, shape = BlockShape.Boxes, boxes = new[]{ Box3(0, .2f, 0, 1f, .4f, 1f) }, stuff = new[]{ "plank" }, amount = 2, draw = DrawJetty },
                new Design { id = "bridge_deck", tab = BuildCategory.Landscape, shape = BlockShape.Boxes, stuff = WoodStuff, amount = 2, draw = DrawBridgeDeck,
                    boxes = new[]{ Box3(0, .1f, 0, 1f, .2f, 1f), Box3(-.47f, .55f, 0, .06f, .9f, 1f), Box3(.47f, .55f, 0, .06f, .9f, 1f) } },
                new Design { id = "stone_bridge", tab = BuildCategory.Landscape, shape = BlockShape.Boxes, stuff = MasonryStuff, amount = 3, draw = DrawStoneBridge,
                    boxes = new[]{ Box3(0, .78f, 0, 1f, .14f, .88f), Box3(-.42f, .41f, 0, .16f, .82f, .88f), Box3(.42f, .41f, 0, .16f, .82f, .88f), Box3(0, .98f, .4f, 1f, .3f, .08f), Box3(0, .98f, -.4f, 1f, .3f, .08f) } },
                new Design { id = "mine_entrance", tab = BuildCategory.Landscape, shape = BlockShape.Boxes, height = 2, stuff = new[]{ "log" }, amount = 3, extra = new[]{ (Items.Stone, 3) }, glow = new Vector3(.4f, 1.22f, .5f), draw = DrawMineEntrance,
                    boxes = new[]{ Box3(-.44f, 1f, 0, .16f, 2f, 1f), Box3(.44f, 1f, 0, .16f, 2f, 1f), Box3(0, 1.86f, 0, 1f, .28f, 1f), Box3(0, 1f, -.4f, 1f, 2f, .2f) } },
            };
        }

        // ---- Ground: turf, earth and water.
        /// <summary>A tuft of grass: five blades leaning out from a point.</summary>
        static void Tuft(Piece k, Vector3 at, float height)
        {
            for (int i = 0; i < 5; i++)
            {
                float a = i * 1.26f + k.Next(0f, .6f), lean = k.Next(.25f, .55f);
                var dir = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                Vector3 tip = at + Vector3.up * height * k.Next(.8f, 1.1f) + dir * height * lean;
                var spine = new[]{ at, at + Vector3.up * height * .55f + dir * height * lean * .3f, tip };
                Color c = Color.Lerp(KitTurfDeep, KitTurfSun, k.Next(.2f, .9f));
                k.s.Leaf(spine, dir, t => (1f - t) * .018f + .003f, .15f, (t, e) => Color.Lerp(Shade(c, .8f), c, t));
            }
        }
        /// <summary>A wild flower: a stem, a head and its heart.</summary>
        static void Wildflower(Piece k, Vector3 at, Color bloom, float height)
        {
            Vector3 head = at + new Vector3(k.Next(-.02f, .02f), height, k.Next(-.02f, .02f));
            Rod(k.s, at, head, .006f, KitStem);
            k.s.Blob(head, new Vector3(.03f, .016f, .03f), 6, 3, k.rng, d => d.y > .3f ? bloom : Shade(bloom, .85f), .1f);
            k.s.Blob(head + Vector3.up * .012f, Vector3.one * .011f, 6, 3, k.rng, d => KitHeart, 0f);
        }
        /// <summary>Soil faced in bands of its tones, with pebbles pressed into it, on a face looking along +z at z (cut to top(x)).</summary>
        static void EarthFace(Piece k, float x0, float x1, float y0, float y1, float z, Func<float, float> top = null)
        {
            Sculpt s = k.s;
            float Top(float x) => top == null ? y1 : Mathf.Min(y1, top(x));
            Color[] bands = { KitSoilDark, KitSoilA, KitSoilB };
            const int strips = 6;
            for (int b = 0; b < 3; b++)
            {
                float lo = Mathf.Lerp(y0, y1, b / 3f), hi = Mathf.Lerp(y0, y1, (b + 1) / 3f);
                for (int i = 0; i < strips; i++)
                {
                    float a = Mathf.Lerp(x0, x1, i / (float)strips), c = Mathf.Lerp(x0, x1, (i + 1f) / strips);
                    float ta = Mathf.Min(hi, Top(a)), tc = Mathf.Min(hi, Top(c));
                    if (ta <= lo + .005f && tc <= lo + .005f) continue;
                    Face4(s, new Vector3(a, lo, z), new Vector3(c, lo, z), new Vector3(c, Mathf.Max(tc, lo), z), new Vector3(a, Mathf.Max(ta, lo), z), Shade(bands[b], k.Next(.96f, 1.04f)), Vector3.forward);
                }
            }
            for (int i = 0; i < 3; i++)
            {
                float x = k.Next(x0 + .08f, x1 - .08f), y = k.Next(y0 + .06f, y1 - .06f);
                if (y > Top(x) - .06f) continue;
                Color c = Color.Lerp(StoneA, StoneB, k.Next(0f, 1f));
                s.Pillow(new Vector3(x, y, z), new Vector3(k.Next(.03f, .05f), k.Next(.025f, .04f), .02f), 3f, 6, 4, d => d.y > .3f ? Shade(c, 1.05f) : c);
            }
        }
        /// <summary>The turf on a block's top, lipping a little over its edges, with lighter and darker patches.</summary>
        static void TurfTop(Piece k, float y, float half)
        {
            Sculpt s = k.s;
            Color c0 = Color.Lerp(KitTurfA, KitTurfB, k.Next(0f, 1f));
            s.Pillow(new Vector3(0, y + .02f, 0), new Vector3(half + .012f, .055f, half + .012f), 6f, 10, 5, d => d.y > .5f ? c0 : d.y > -.3f ? KitTurfDeep : KitSoilA);
            for (int i = 0; i < 8; i++)
            {
                float a = i * Mathf.PI / 4f + k.Next(-.15f, .15f);
                var at = new Vector3(Mathf.Clamp(Mathf.Cos(a) * .75f, -.66f, .66f) * half, y + .02f, Mathf.Clamp(Mathf.Sin(a) * .75f, -.66f, .66f) * half);
                s.Blob(at, new Vector3(.14f, .05f, .14f), 6, 4, k.rng, d => d.y > .2f ? c0 : KitTurfDeep, .2f);
            }
            for (int i = 0; i < 4; i++)
            {
                Color patch = Color.Lerp(c0, i % 2 == 0 ? KitTurfSun : KitTurfDeep, .45f);
                s.Blob(new Vector3(k.Next(-.28f, .28f), y + .07f, k.Next(-.28f, .28f)), new Vector3(k.Next(.08f, .14f), .012f, k.Next(.08f, .14f)), 6, 3, k.rng, d => patch, .15f);
            }
        }
        /// <summary>Turf laid over a slope with corners low0, low1 (its foot) and high0, high1 (its top; a point for a corner):
        /// a grid of little faces each a shade of its own, a little uneven, and tufts on it.</summary>
        static void TurfSurface(Piece k, Vector3 low0, Vector3 low1, Vector3 high0, Vector3 high1, int tufts = 3)
        {
            Sculpt s = k.s; const int n = 5;
            Vector3 up = Vector3.Cross(high0 - low0, low1 - low0);
            if (up.sqrMagnitude < 1e-8f) up = Vector3.Cross(high1 - low1, low1 - low0);
            up.Normalize(); if (up.y < 0f) up = -up;
            Vector3 P(float u, float t) => Vector3.Lerp(Vector3.Lerp(low0, low1, u), Vector3.Lerp(high0, high1, u), t);
            var lift = new float[n + 1, n + 1];
            for (int i = 0; i <= n; i++) for (int j = 0; j <= n; j++) lift[i, j] = i == 0 || i == n || j == 0 || j == n ? .012f : k.Next(.012f, .04f);
            for (int i = 0; i < n; i++)
                for (int j = 0; j < n; j++)
                {
                    float u0 = i / (float)n, u1 = (i + 1f) / n, t0 = j / (float)n, t1 = (j + 1f) / n;
                    Color c = Color.Lerp(Color.Lerp(KitTurfA, KitTurfB, k.Next(0f, 1f)), KitTurfSun, k.Next(0f, .25f));
                    Face4(s, P(u0, t0) + up * lift[i, j], P(u1, t0) + up * lift[i + 1, j], P(u1, t1) + up * lift[i + 1, j + 1], P(u0, t1) + up * lift[i, j + 1], c, up);
                }
            for (int i = 0; i < tufts; i++) Tuft(k, P(k.Next(.15f, .85f), k.Next(.1f, .7f)) + up * .02f, k.Next(.08f, .13f));
        }
        /// <summary>A flat patch of ground at y: a grid of faces each a shade of its own, on a thin body.</summary>
        static void GroundGrid(Piece k, float y, Func<Color> tone)
        {
            Sculpt s = k.s; const int n = 4;
            s.Block(new Vector3(0, y * .5f, 0), new Vector3(1f, y, 1f), Shade(tone(), .85f));
            for (int i = 0; i < n; i++)
                for (int j = 0; j < n; j++)
                {
                    float x0 = -.5f + i / (float)n, x1 = x0 + 1f / n, z0 = -.5f + j / (float)n, z1 = z0 + 1f / n;
                    Face4(s, new Vector3(x0, y + .002f, z0), new Vector3(x1, y + .002f, z0), new Vector3(x1, y + .002f, z1), new Vector3(x0, y + .002f, z1), tone(), Vector3.up);
                }
        }
        /// <summary>Still water's face at y over x0..x1, z0..z1: a grid a shade lighter here and darker there in soft
        /// streaks, and a glint or two of the sky, over a deep body.</summary>
        static void WaterSurface(Piece k, float x0, float x1, float z0, float z1, float y)
        {
            Sculpt s = k.s; const int n = 4;
            s.Block(new Vector3((x0 + x1) * .5f, (y - .008f) * .5f, (z0 + z1) * .5f), new Vector3(x1 - x0, y - .008f, z1 - z0), KitWaterDeep);
            float phase = k.Next(0f, 6.28f);
            for (int i = 0; i < n; i++)
                for (int j = 0; j < n; j++)
                {
                    float a0 = Mathf.Lerp(x0, x1, i / (float)n), a1 = Mathf.Lerp(x0, x1, (i + 1f) / n), b0 = Mathf.Lerp(z0, z1, j / (float)n), b1 = Mathf.Lerp(z0, z1, (j + 1f) / n);
                    float streak = .5f + .5f * Mathf.Sin((a0 + a1) * 3.5f + (b0 + b1) * 1.5f + phase);
                    Color c = Color.Lerp(KitWaterMid, KitWaterLight, streak * .6f + k.Next(0f, .15f));
                    Face4(s, new Vector3(a0, y, b0), new Vector3(a1, y, b0), new Vector3(a1, y, b1), new Vector3(a0, y, b1), c, Vector3.up);
                }
            for (int i = 0; i < 3; i++)
            {
                var at = new Vector3(k.Next(x0 + .1f, x1 - .1f), y + .003f, k.Next(z0 + .1f, z1 - .1f));
                float w = k.Next(.03f, .06f);
                Face4(s, at + new Vector3(-w, 0, 0), at + new Vector3(0, 0, w * .35f), at + new Vector3(w, 0, 0), at + new Vector3(0, 0, -w * .35f), KitFoam, Vector3.up);
            }
        }

        static void DrawGrassBlock(Piece k)
        {
            k.s.Block(new Vector3(0, .45f, 0), new Vector3(.98f, .9f, .98f), KitSoilA);
            FourSides(k, .49f, .49f, (w, d) => EarthFace(k, -w, w, 0f, .9f, d + .006f));
            TurfTop(k, .9f, .5f);
            for (int i = 0; i < 3; i++) Tuft(k, new Vector3(k.Next(-.35f, .35f), .96f, k.Next(-.35f, .35f)), k.Next(.08f, .14f));
            for (int i = 0; i < 2; i++) Wildflower(k, new Vector3(k.Next(-.3f, .3f), .96f, k.Next(-.3f, .3f)), KitBlooms[k.rng.Next(KitBlooms.Length)], k.Next(.06f, .1f));
        }
        static void DrawGrassSlope(Piece k)
        {
            Sculpt s = k.s; Matrix4x4 was = s.place;
            foreach (float side in new[]{ -1f, 1f })
            {
                s.place = was * Matrix4x4.TRS(new Vector3(side * .5f, 0, 0), Quaternion.Euler(0, side * 90f, 0), Vector3.one);
                EarthFace(k, -.5f, .5f, 0f, 1f, .002f, x => side > 0 ? .5f + x : .5f - x);
            }
            s.place = was * Matrix4x4.TRS(new Vector3(0, 0, -.5f), Quaternion.Euler(0, 180f, 0), Vector3.one);
            EarthFace(k, -.5f, .5f, 0f, 1f, .002f);
            s.place = was;
            TurfSurface(k, new Vector3(-.5f, 0, .5f), new Vector3(.5f, 0, .5f), new Vector3(-.5f, 1f, -.5f), new Vector3(.5f, 1f, -.5f), 4);
        }
        static void DrawGrassCorner(Piece k)
        {
            Sculpt s = k.s; Matrix4x4 was = s.place;
            var apex = new Vector3(-.5f, 1f, -.5f);
            s.place = was * Matrix4x4.TRS(new Vector3(-.5f, 0, 0), Quaternion.Euler(0, -90f, 0), Vector3.one);
            EarthFace(k, -.5f, .5f, 0f, 1f, .002f, x => .5f - x);
            s.place = was * Matrix4x4.TRS(new Vector3(0, 0, -.5f), Quaternion.Euler(0, 180f, 0), Vector3.one);
            EarthFace(k, -.5f, .5f, 0f, 1f, .002f, x => .5f + x);
            s.place = was;
            TurfSurface(k, new Vector3(-.5f, 0, .5f), new Vector3(.5f, 0, .5f), apex, apex, 2);
            TurfSurface(k, new Vector3(.5f, 0, .5f), new Vector3(.5f, 0, -.5f), apex, apex, 2);
        }
        /// <summary>A lane of trodden earth: bare with pebbles and ruts, with flagstones packed in it like the village's paths,
        /// or cobbled.</summary>
        static void DrawLane(Piece k)
        {
            Sculpt s = k.s;
            GroundGrid(k, .02f, () => Color.Lerp(Hex("8E805F", .02f), Hex("A38E66", .02f), k.Next(0f, 1f)));
            switch (k.m.id)
            {
                case "stone":
                    foreach (float x in new[]{ -.25f, .25f })
                        foreach (float z in new[]{ -.25f, .25f })
                        {
                            Color c = Color.Lerp(Hex("B3A48A", .14f), Hex("C2BAA8", .14f), k.Next(0f, 1f));
                            s.Pillow(new Vector3(x + k.Next(-.03f, .03f), .03f, z + k.Next(-.03f, .03f)), new Vector3(k.Next(.15f, .21f), .025f, k.Next(.14f, .2f)), 5f, 10, 5, d => d.y > .5f ? c : Shade(c, .85f));
                        }
                    break;
                case "cobble": FloorTop(k, -.5f, .5f, -.5f, .5f, .045f); break;
                default:
                    foreach (float x in new[]{ -.25f, .25f }) Face4(s, new Vector3(x - .05f, .024f, -.5f), new Vector3(x + .05f, .024f, -.5f), new Vector3(x + .05f, .024f, .5f), new Vector3(x - .05f, .024f, .5f), Hex("6A5A3A", .02f), Vector3.up);
                    for (int i = 0; i < 9; i++)
                    {
                        Color c = Color.Lerp(StoneA, StoneB, k.Next(0f, 1f));
                        s.Pillow(new Vector3(k.Next(-.45f, .45f), .026f, k.Next(-.45f, .45f)), new Vector3(k.Next(.02f, .04f), .014f, k.Next(.02f, .035f)), 3f, 6, 3, d => c);
                    }
                    break;
            }
        }
        static void DrawGravelPath(Piece k)
        {
            Sculpt s = k.s;
            GroundGrid(k, .025f, () => Color.Lerp(Hex("B8AE98", .06f), Hex("A69C88", .06f), k.Next(0f, 1f)));
            for (int i = 0; i < 30; i++)
            {
                Color c = Color.Lerp(Hex("9A968C", .1f), Hex("D0C8B6", .1f), k.Next(0f, 1f));
                s.Blob(new Vector3(k.Next(-.47f, .47f), .03f, k.Next(-.47f, .47f)), new Vector3(k.Next(.015f, .03f), .012f, k.Next(.015f, .028f)), 6, 3, k.rng, d => c, .1f);
            }
        }
        /// <summary>A block of cliff: slabs of rock in strata, each its own shade and a little in or out, moss on the top.</summary>
        static void DrawRockBlock(Piece k)
        {
            Sculpt s = k.s;
            s.Block(new Vector3(0, .5f, 0), new Vector3(.94f, 1f, .94f), Shade(StoneA, .72f));
            for (float y = 0f; y < .99f;)
            {
                float h = Mathf.Min(k.Next(.18f, .3f), 1f - y);
                if (1f - (y + h) < .1f) h = 1f - y;
                Color c = PieceTone(k); float bulge = k.Next(-.015f, .03f);
                s.Pillow(new Vector3(k.Next(-.03f, .03f), y + h * .5f, k.Next(-.03f, .03f)), new Vector3(.5f + bulge + k.Next(-.02f, .02f), h * .5f - .004f, .5f + bulge + k.Next(-.02f, .02f)), 4.5f, 10, 5,
                    d => d.y > .6f ? Shade(c, 1.08f) : d.y < -.6f ? Shade(c, .82f) : c);
                y += h;
            }
            for (int i = 0; i < 5; i++)
                s.Blob(new Vector3(k.Next(-.4f, .4f), 1f, k.Next(-.4f, .4f)), new Vector3(k.Next(.1f, .18f), .035f, k.Next(.1f, .16f)), 6, 4, k.rng, d => d.y > .2f ? Hex("7E9A3E", .04f) : Hex("4A7434", .04f), .2f);
        }
        /// <summary>A rocky slope: an earth wedge with ranks of rounded rocks stepping up it.</summary>
        static void DrawRockSlope(Piece k)
        {
            Sculpt s = k.s;
            Color earth = KitSoilDark;
            foreach (float x in new[]{ -.5f, .5f }) Face3(s, new Vector3(x, 0, .5f), new Vector3(x, .96f, -.5f), new Vector3(x, 0, -.5f), earth, new Vector3(x, 0, 0));
            Face4(s, new Vector3(-.5f, 0, -.5f), new Vector3(-.5f, .96f, -.5f), new Vector3(.5f, .96f, -.5f), new Vector3(.5f, 0, -.5f), Shade(earth, .9f), Vector3.back);
            Face4(s, new Vector3(-.5f, 0, .5f), new Vector3(.5f, 0, .5f), new Vector3(.5f, .96f, -.5f), new Vector3(-.5f, .96f, -.5f), earth, new Vector3(0, 1f, 1f));
            for (int r = 0; r < 3; r++)
            {
                float top = (r + 1) / 3f, z = .34f - r * .33f;
                for (int i = 0; i < 3; i++)
                {
                    Color c = PieceTone(k); float w = k.Next(.14f, .2f), h = top * .5f * k.Next(.85f, 1.05f) + .02f;
                    s.Blob(new Vector3(-.32f + i * .32f + k.Next(-.04f, .04f), h, z + k.Next(-.03f, .03f)), new Vector3(w, h, k.Next(.16f, .2f)), 8, 5, k.rng,
                        d => d.y > .55f ? Color.Lerp(c, Hex("6A8A3A", .04f), r == 2 ? .5f : .25f) : d.y < -.4f ? Shade(c, .82f) : c, .12f);
                }
            }
            for (int i = 0; i < 3; i++) Tuft(k, new Vector3(k.Next(-.4f, .4f), k.Next(.2f, .7f), k.Next(-.3f, .3f)), .1f);
        }
        static void DrawBoulder(Piece k)
        {
            Sculpt s = k.s;
            Color c = Hex("A09C92", .14f), moss = Hex("6A8A3A", .04f);
            s.Blob(new Vector3(0, .3f, 0), new Vector3(.42f, .35f, .36f), 10, 6, k.rng, d => d.y > .55f ? Color.Lerp(c, moss, .7f) : d.y > .2f ? Shade(c, 1.05f) : Shade(c, .88f), .12f);
            s.Blob(new Vector3(.3f, .12f, .22f), new Vector3(.16f, .13f, .14f), 8, 5, k.rng, d => d.y > .5f ? Color.Lerp(c, moss, .4f) : Shade(c, .95f), .12f);
            for (int i = 0; i < 3; i++) Tuft(k, new Vector3(k.Next(-.4f, .4f), 0, (i % 2 == 0 ? -1f : 1f) * .36f), k.Next(.1f, .16f));
        }
        static void DrawRockPile(Piece k)
        {
            Sculpt s = k.s;
            var stones = new[]{ (new Vector3(-.2f, .12f, .1f), .2f), (new Vector3(.18f, .11f, -.08f), .19f), (new Vector3(.05f, .12f, .25f), .15f), (new Vector3(-.02f, .28f, .02f), .15f), (new Vector3(-.28f, .08f, -.22f), .12f) };
            foreach (var (at, r) in stones)
            {
                Color c = PieceTone(k);
                s.Blob(at, new Vector3(r, r * .75f, r * .9f), 8, 5, k.rng, d => d.y > .5f ? Shade(c, 1.08f) : d.y < -.3f ? Shade(c, .85f) : c, .15f);
            }
        }
        /// <summary>A clipped hedge: a core, cushions of leaves over it, dark underneath and sunlit on top.</summary>
        static void DrawHedge(Piece k, float height, float depth)
        {
            Sculpt s = k.s;
            s.Pillow(new Vector3(0, height * .5f, 0), new Vector3(.5f, height * .5f, depth), 5f, 10, 5, d => d.y > .3f ? LeafGreen : LeafDeep);
            int n = height > .7f ? 18 : 10;
            for (int i = 0; i < n; i++)
            {
                var at = new Vector3(k.Next(-.42f, .42f), k.Next(.15f, height - .05f), (k.Next(0f, 1f) > .5f ? 1f : -1f) * depth * k.Next(.6f, .95f));
                if (i % 3 == 0) { at.y = height - .04f; at.z = k.Next(-depth, depth) * .7f; }
                Color body = Color.Lerp(LeafGreen, LeafLight, k.Next(0f, .5f));
                s.Blob(at, Vector3.one * k.Next(.12f, .18f), 8, 5, k.rng, d => d.y > .35f ? Color.Lerp(body, LeafLight, .5f) : d.y < -.3f ? LeafDeep : body, .15f);
            }
        }
        static void DrawTopiary(Piece k)
        {
            Sculpt s = k.s;
            s.Lathe(new[]{ V(0, 0), V(.15f, 0), V(.19f, .26f), V(.215f, .27f), V(.215f, .31f), V(.18f, .31f), V(0, .29f) }, 10, (t, a) => t > .5f && t < .75f ? Shade(ClayPot, .9f) : ClayPot);
            Rod(s, new Vector3(0, .28f, 0), new Vector3(0, .56f, 0), .025f, Bark);
            Color body = Color.Lerp(LeafGreen, LeafDeep, .3f);
            s.Blob(new Vector3(0, .74f, 0), new Vector3(.22f, .21f, .22f), 10, 6, k.rng, d => d.y > .4f ? Color.Lerp(body, LeafLight, .45f) : d.y < -.4f ? LeafDeep : body, .06f);
            for (int i = 0; i < 6; i++)
            {
                float a = i * Mathf.PI / 3f;
                s.Blob(new Vector3(Mathf.Cos(a) * .15f, .74f + k.Next(-.1f, .1f), Mathf.Sin(a) * .15f), Vector3.one * .09f, 6, 4, k.rng, d => d.y > .3f ? Color.Lerp(body, LeafLight, .4f) : body, .12f);
            }
        }
        static void DrawBush(Piece k)
        {
            Sculpt s = k.s;
            Color bloom = k.seed % 2 == 0 ? Hex("F58FAE", .2f) : Hex("FFFBEE", .2f);
            for (int i = 0; i < 7; i++)
            {
                float a = i * Mathf.PI * 2f / 7f;
                var at = i == 0 ? new Vector3(0, .42f, 0) : new Vector3(Mathf.Cos(a) * .22f, k.Next(.2f, .36f), Mathf.Sin(a) * .22f);
                Color body = Color.Lerp(LeafGreen, LeafDeep, k.Next(0f, .4f));
                s.Blob(at, Vector3.one * (i == 0 ? .24f : k.Next(.15f, .2f)), 8, 5, k.rng, d => d.y > .35f ? Color.Lerp(body, LeafLight, .45f) : d.y < -.3f ? LeafDeep : body, .15f);
            }
            for (int i = 0; i < 12; i++)
            {
                float a = k.Next(0f, 6.28f), r = k.Next(.15f, .34f);
                s.Blob(new Vector3(Mathf.Cos(a) * r, k.Next(.3f, .62f), Mathf.Sin(a) * r), Vector3.one * .03f, 6, 3, k.rng, d => bloom, .1f);
            }
        }
        /// <summary>A bed of tulips: a mound of soil edged with small stones, tulips in rows by colour.</summary>
        static void DrawFlowerBed(Piece k)
        {
            Sculpt s = k.s;
            s.Pillow(new Vector3(0, .04f, 0), new Vector3(.45f, .06f, .45f), 5f, 10, 5, d => d.y > .4f ? SoilTop : Hex("54361F", .02f));
            for (int i = 0; i < 16; i++)
            {
                float t = i / 16f * 4f; int side = (int)t; float f = t - side;
                Vector2 p = side switch { 0 => V(-.46f + f * .92f, -.46f), 1 => V(.46f, -.46f + f * .92f), 2 => V(.46f - f * .92f, .46f), _ => V(-.46f, .46f - f * .92f) };
                Color c = PieceTone(k.In("stone"));
                s.Pillow(new Vector3(p.x, .04f, p.y), new Vector3(.045f, .04f, .04f), 3f, 6, 4, d => d.y > .3f ? Shade(c, 1.05f) : c);
            }
            Color[] rows = { Hex("E2553A", .3f), Hex("FFD95C", .3f), Hex("F58FAE", .3f), Hex("FFFBEE", .3f) };
            Matrix4x4 was = s.place;
            for (int r = 0; r < 4; r++)
                for (int i = 0; i < 4; i++)
                {
                    var at = new Vector3(-.3f + i * .2f + k.Next(-.03f, .03f), .09f, -.3f + r * .2f + k.Next(-.03f, .03f));
                    float h = k.Next(.2f, .27f);
                    Rod(s, at, at + new Vector3(0, h, 0), .008f, KitStem);
                    float lean = k.Next(0f, 6.28f);
                    var dir = new Vector3(Mathf.Cos(lean), 0, Mathf.Sin(lean));
                    s.Leaf(new[]{ at, at + Vector3.up * .08f + dir * .03f, at + Vector3.up * .14f + dir * .06f }, dir, t => Mathf.Sin(t * Mathf.PI) * .025f + .002f, .3f, (t, e) => Color.Lerp(LeafDeep, LeafGreen, t));
                    s.place = was * Matrix4x4.Translate(at + new Vector3(0, h - .01f, 0));
                    Color c = rows[r];
                    s.Lathe(new[]{ V(0, 0), V(.028f, .006f), V(.038f, .04f), V(.03f, .075f), V(.012f, .06f), V(0, .062f) }, 6, (t, a) => t > .6f ? Shade(c, 1.08f) : c);
                    s.place = was;
                }
        }
        static void DrawWildflowers(Piece k)
        {
            Sculpt s = k.s;
            s.Pillow(new Vector3(0, .005f, 0), new Vector3(.47f, .02f, .47f), 4f, 10, 4, d => Color.Lerp(KitTurfA, KitTurfB, .5f + d.x * .3f));
            for (int i = 0; i < 6; i++) Tuft(k, new Vector3(k.Next(-.4f, .4f), .015f, k.Next(-.4f, .4f)), k.Next(.12f, .2f));
            for (int i = 0; i < 12; i++) Wildflower(k, new Vector3(k.Next(-.4f, .4f), .015f, k.Next(-.4f, .4f)), KitBlooms[i % KitBlooms.Length], k.Next(.1f, .2f));
        }
        static void DrawReeds(Piece k)
        {
            Sculpt s = k.s;
            s.Pillow(new Vector3(0, .01f, 0), new Vector3(.3f, .03f, .3f), 3f, 8, 4, d => Hex("6A5A3A", .02f));
            for (int i = 0; i < 10; i++)
            {
                float a = k.Next(0f, 6.28f), r = k.Next(0f, .2f), h = k.Next(.55f, .88f);
                var dir = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                var at = dir * r + Vector3.up * .02f;
                Color c = Color.Lerp(Hex("5E8A3E", .1f), Hex("9CB45A", .1f), k.Next(0f, 1f));
                s.Leaf(new[]{ at, at + Vector3.up * h * .5f + dir * .03f, at + Vector3.up * h + dir * k.Next(.06f, .16f) }, dir, t => (1f - t) * .022f + .003f, .2f, (t, e) => Color.Lerp(Shade(c, .75f), c, t));
            }
            Matrix4x4 was = s.place;
            for (int i = 0; i < 4; i++)
            {
                float a = i * 1.7f + k.Next(0f, .5f);
                var at = new Vector3(Mathf.Cos(a) * .12f, .02f, Mathf.Sin(a) * .12f);
                float h = k.Next(.7f, .9f);
                Rod(s, at, at + Vector3.up * (h + .08f), .008f, Hex("6E8A3E", .1f));
                s.place = was * Matrix4x4.Translate(at + Vector3.up * (h - .16f));
                s.Lathe(new[]{ V(0, 0), V(.022f, .01f), V(.026f, .04f), V(.026f, .12f), V(.02f, .15f), V(0, .16f) }, 6, (t, ang) => Hex("5A3A26", .1f));
                s.place = was;
            }
        }
        static void DrawFerns(Piece k)
        {
            Sculpt s = k.s;
            for (int i = 0; i < 11; i++)
            {
                bool inner = i >= 8;
                float a = inner ? i * 2.1f + k.Next(0f, .4f) : i * Mathf.PI * 2f / 8f + k.Next(-.2f, .2f);
                float reach = inner ? k.Next(.18f, .28f) : k.Next(.38f, .5f), rise = inner ? k.Next(.34f, .44f) : k.Next(.3f, .42f);
                var dir = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                var spine = new[]{ new Vector3(0, .02f, 0), dir * reach * .45f + Vector3.up * rise, dir * reach + Vector3.up * rise * .6f };
                Color c = Color.Lerp(LeafDeep, LeafLight, k.Next(.3f, .7f));
                s.Leaf(spine, Vector3.up, t => Mathf.Sin(t * Mathf.PI) * (inner ? .06f : .09f) + .004f, .12f, (t, e) => Color.Lerp(Shade(c, .75f), e > .6f ? Shade(c, .92f) : c, t), .1f);
            }
        }
        static void DrawMushrooms(Piece k)
        {
            Sculpt s = k.s;
            s.Pillow(new Vector3(0, .005f, 0), new Vector3(.32f, .02f, .28f), 3f, 8, 4, d => Hex("6A8A3A", .04f));
            Matrix4x4 was = s.place;
            for (int i = 0; i < 6; i++)
            {
                float a = i * 1.05f + k.Next(0f, .4f), r = i == 0 ? 0f : k.Next(.08f, .24f), h = k.Next(.06f, .13f), cap = k.Next(.04f, .07f);
                bool red = i % 3 != 2;
                Color top = red ? Hex("C8442A", .3f) : Hex("8A5E3A", .1f);
                s.place = was * Matrix4x4.Translate(new Vector3(Mathf.Cos(a) * r, .015f, Mathf.Sin(a) * r));
                s.Lathe(new[]{ V(0, 0), V(.018f, 0), V(.014f, h), V(0, h) }, 6, (t, ang) => Hex("EDE2C4", .1f));
                s.Lathe(new[]{ V(0, h - .006f), V(cap, h - .01f), V(cap * .92f, h + .018f), V(cap * .5f, h + .04f), V(0, h + .045f) }, 8, (t, ang) => t < .25f ? Hex("EDE2C4", .1f) : top);
                if (red) for (int j = 0; j < 3; j++) { float b = j * 2.1f; s.Blob(new Vector3(Mathf.Cos(b) * cap * .5f, h + .036f, Mathf.Sin(b) * cap * .5f), Vector3.one * .008f, 6, 3, k.rng, d => Hex("FFFBEE"), 0f); }
                s.place = was;
            }
        }
        /// <summary>A tree's stump: flared roots, bark in ridges, the cut top with its rings, moss on one side.</summary>
        static void DrawStump(Piece k)
        {
            Sculpt s = k.s;
            s.Lathe(new[]{ V(0, 0), V(.3f, 0), V(.27f, .04f), V(.22f, .12f), V(.2f, .3f), V(.19f, .4f), V(.16f, .42f), V(0, .42f) }, 10,
                (t, a) => t > .8f ? Color.Lerp(LogRing, LogEnd, (t - .8f) * 5f) : Color.Lerp(Bark, BarkLight, .5f + .5f * Mathf.Sin(a * 5f + 1f)), .06f, k.seed);
            Matrix4x4 was = s.place;
            s.place = was * Matrix4x4.Translate(new Vector3(0, .421f, 0));
            s.Lathe(new[]{ V(.12f, 0), V(.105f, 0) }, 10, (t, a) => LogRing);
            s.Lathe(new[]{ V(.06f, .001f), V(.05f, .001f) }, 10, (t, a) => LogRing);
            s.place = was;
            for (int i = 0; i < 4; i++)
            {
                float a = i * Mathf.PI * .5f + k.Next(-.3f, .3f);
                var dir = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                s.Tube(new[]{ dir * .15f + Vector3.up * .08f, dir * .27f + Vector3.up * .03f, dir * .34f }, t => .05f - t * .035f, 6, t => Color.Lerp(Bark, BarkLight, .3f));
            }
            s.Blob(new Vector3(.12f, .2f, .1f), new Vector3(.1f, .12f, .06f), 6, 4, k.rng, d => Hex("6A8A3A", .04f), .25f);
        }
        static void DrawFallenLog(Piece k)
        {
            Sculpt s = k.s;
            KitLog(k, new Vector3(0, .17f, 0), 1f, .17f, 3, Quaternion.Euler(0, 6f, 90f));
            s.Tube(new[]{ new Vector3(.18f, .3f, .05f), new Vector3(.24f, .42f, .12f), new Vector3(.28f, .48f, .16f) }, t => .04f - t * .02f, 6, t => BarkLight);
            for (int i = 0; i < 4; i++)
                s.Blob(new Vector3(k.Next(-.38f, .38f), .33f, k.Next(-.05f, .05f)), new Vector3(k.Next(.08f, .14f), .035f, .09f), 6, 4, k.rng, d => d.y > .2f ? Hex("7E9A3E", .04f) : Hex("4A7434", .04f), .2f);
            foreach (float x in new[]{ -.2f, -.1f })
                s.Blob(new Vector3(x, .2f, .17f), new Vector3(.06f, .015f, .045f), 6, 3, k.rng, d => Hex("C9A86A", .1f), .1f);
            Tuft(k, new Vector3(.35f, 0, .2f), .14f);
            Tuft(k, new Vector3(-.4f, 0, -.2f), .12f);
        }
        static void TreeTrunk(Piece k, float height, float radius)
        {
            k.s.Lathe(new[]{ V(0, 0), V(radius * 2f, 0), V(radius * 1.4f, .06f), V(radius * 1.1f, .2f), V(radius, height * .7f), V(radius * .8f, height), V(0, height + .02f) }, 8,
                (t, a) => Color.Lerp(Bark, BarkLight, .5f + .5f * Mathf.Sin(a * 5f + t * 3f)), .04f, k.seed);
        }
        /// <summary>A young broadleaf, two cells tall: a flared, ridged trunk and three tiers of leaf cushions narrowing up.</summary>
        static void DrawYoungTree(Piece k)
        {
            Sculpt s = k.s;
            TreeTrunk(k, 1.1f, .07f);
            s.Tube(new[]{ new Vector3(0, .85f, 0), new Vector3(.16f, 1.05f, .04f), new Vector3(.24f, 1.2f, .08f) }, t => .035f - t * .015f, 6, t => BarkLight);
            s.Tube(new[]{ new Vector3(0, .95f, 0), new Vector3(-.14f, 1.12f, -.06f), new Vector3(-.2f, 1.28f, -.1f) }, t => .03f - t * .012f, 6, t => BarkLight);
            Color shade = Hex("2F6A36", .05f), body = Hex("5E9A3E", .05f), tip = Hex("9CC45A", .05f);
            Color Paint(Vector3 d) => d.y > .35f ? tip : d.y < -.25f ? shade : body;
            foreach (var (y, r, n) in new[]{ (1.12f, .4f, 7), (1.42f, .32f, 6), (1.68f, .2f, 4) })
            {
                s.Blob(new Vector3(0, y, 0), new Vector3(r * .8f, .16f, r * .8f), 8, 5, k.rng, Paint, .12f);
                for (int i = 0; i < n; i++)
                {
                    float a = i * Mathf.PI * 2f / n + k.Next(-.3f, .3f);
                    s.Blob(new Vector3(Mathf.Cos(a) * r * .78f, y + k.Next(-.04f, .04f), Mathf.Sin(a) * r * .78f), new Vector3(.17f, .12f, .17f) * k.Next(.85f, 1.15f), 8, 5, k.rng, Paint, .12f);
                }
            }
        }
        /// <summary>A young fir, two cells tall: five drooping tiers of needles, darker below and lighter at their tips.</summary>
        static void DrawFirTree(Piece k)
        {
            Sculpt s = k.s;
            TreeTrunk(k, 1.8f, .05f);
            Matrix4x4 was = s.place;
            Color deep = Hex("26513A", .05f), light = Hex("4F8454", .05f);
            for (int i = 0; i < 5; i++)
            {
                float y = .32f + i * .3f, r = .46f - i * .075f, h = .46f;
                s.place = was * Matrix4x4.Translate(new Vector3(0, y, 0));
                s.Lathe(new[]{ V(0, .04f), V(r, -.04f), V(r * .93f, 0f), V(r * .45f, h * .55f), V(0, h) }, 8, (t, a) => t < .3f ? Shade(deep, .8f) : Color.Lerp(deep, light, (t - .3f) * 1.4f), .12f, k.seed + i);
            }
            s.place = was;
        }
        /// <summary>A young silver birch, two cells tall: a white stem with dark marks and loose clumps of light leaves.</summary>
        static void DrawBirchTree(Piece k)
        {
            Sculpt s = k.s; Matrix4x4 was = s.place;
            Color bark = Hex("E8E0D0", .1f), mark = Hex("4A4640", .05f);
            s.place = was * Matrix4x4.Rotate(Quaternion.Euler(0, 0, 3f));
            s.Lathe(new[]{ V(0, 0), V(.09f, 0), V(.065f, .06f), V(.055f, .3f), V(.045f, 1.3f), V(.03f, 1.6f), V(0, 1.62f) }, 8,
                (t, a) => Mathf.Repeat(t * 11f + Mathf.Sin(a * 3f) * .25f, 1f) < .22f && Mathf.Sin(a * 2f + t * 17f) > -.4f ? mark : bark, .03f, k.seed);
            s.place = was;
            Color leaf = Hex("8CB84E", .05f), leafLight = Hex("D2DC76", .05f), leafShade = Hex("5E8A3E", .05f);
            foreach (var (at, n) in new[]{ (new Vector3(.14f, 1.16f, .06f), 7), (new Vector3(-.14f, 1.4f, -.06f), 7), (new Vector3(.08f, 1.62f, .1f), 6), (new Vector3(0, 1.82f, 0), 4) })
                for (int i = 0; i < n; i++)
                {
                    var p = at + new Vector3(k.Next(-.17f, .17f), k.Next(-.09f, .09f), k.Next(-.17f, .17f));
                    s.Blob(p, new Vector3(.14f, .1f, .14f) * k.Next(.85f, 1.2f), 8, 4, k.rng, d => d.y > .3f ? leafLight : d.y < -.2f ? leafShade : leaf, .15f);
                }
            foreach (var (from, to) in new[]{ (new Vector3(0, 1f, 0), new Vector3(.16f, 1.2f, .05f)), (new Vector3(0, 1.2f, 0), new Vector3(-.15f, 1.42f, -.06f)) })
                Rod(s, from, to, .018f, bark);
        }
        static void DrawLilyPond(Piece k)
        {
            Sculpt s = k.s;
            WaterSurface(k, -.5f, .5f, -.5f, .5f, .05f);
            Matrix4x4 was = s.place;
            foreach (var (x, z, r) in new[]{ (-.2f, .15f, .1f), (.18f, -.12f, .085f), (.25f, .25f, .07f), (-.1f, -.28f, .06f) })
            {
                s.place = was * Matrix4x4.Translate(new Vector3(x, .053f, z));
                s.Lathe(new[]{ V(r, -.004f), V(r, 0), V(0, .008f) }, 10, (t, a) => a > .2f && a < .6f ? Hex("5E9A3E", .2f) : Hex("4E883A", .2f));
            }
            s.place = was * Matrix4x4.Translate(new Vector3(-.2f, .065f, .15f));
            for (int i = 0; i < 6; i++)
            {
                float a = i * Mathf.PI / 3f;
                s.Blob(new Vector3(Mathf.Cos(a) * .025f, .01f, Mathf.Sin(a) * .025f), new Vector3(.025f, .012f, .012f), 6, 3, k.rng, d => Hex("F7D6E2", .3f), .05f);
            }
            s.Blob(new Vector3(0, .02f, 0), Vector3.one * .014f, 6, 3, k.rng, d => KitHeart, 0f);
            s.place = was;
        }
        static void DrawBrookStones(Piece k)
        {
            Sculpt s = k.s;
            WaterSurface(k, -.5f, .5f, -.5f, .5f, .05f);
            Matrix4x4 was = s.place;
            foreach (var (x, z, r) in new[]{ (-.2f, .12f, .14f), (.2f, -.15f, .11f), (.28f, .28f, .08f) })
            {
                Color c = Color.Lerp(StoneA, StoneB, k.Next(0f, 1f));
                s.Blob(new Vector3(x, .06f, z), new Vector3(r, r * .55f, r * .85f), 8, 5, k.rng, d => d.y > .3f ? Shade(c, 1.06f) : Shade(c, .7f), .12f);
                s.place = was * Matrix4x4.TRS(new Vector3(x, .054f, z), Quaternion.identity, new Vector3(1f, 1f, .85f));
                s.Lathe(new[]{ V(r + .035f, 0), V(r - .005f, 0) }, 10, (t, a) => KitFoam);
                s.place = was;
            }
        }
        /// <summary>Water in front, and behind it a bank: turf on top, damp earth sloping down to the water, stones at the waterline and reeds.</summary>
        static void DrawPondBank(Piece k)
        {
            Sculpt s = k.s;
            WaterSurface(k, -.5f, .5f, -.12f, .5f, .05f);
            Matrix4x4 was = s.place;
            // Turned so the outline's x runs back (from z .5 to -.5 as it goes from -.5 to .5) and its depth runs along x.
            s.place = was * Matrix4x4.TRS(Vector3.zero, Quaternion.Euler(0, 90f, 0), Vector3.one);
            Prism(s, new[]{ V(.05f, 0), V(.5f, 0), V(.5f, .26f), V(.3f, .26f), V(.05f, .03f) }, -.5f, .5f, KitSoilA);
            s.place = was;
            TurfSurface(k, new Vector3(-.5f, .26f, -.3f), new Vector3(.5f, .26f, -.3f), new Vector3(-.5f, .26f, -.5f), new Vector3(.5f, .26f, -.5f), 2);
            Vector3 up = new Vector3(0, .25f, .23f).normalized;
            for (int i = 0; i < 4; i++)
                for (int j = 0; j < 2; j++)
                {
                    float x0 = -.5f + i * .25f, x1 = x0 + .25f, t0 = j * .5f, t1 = t0 + .5f;
                    Vector3 A(float x, float t) => new Vector3(x, Mathf.Lerp(.03f, .26f, t), Mathf.Lerp(-.05f, -.3f, t)) + up * .004f;
                    Face4(s, A(x0, t0), A(x1, t0), A(x1, t1), A(x0, t1), Color.Lerp(Hex("6A5A3A", .02f), Hex("7A6244", .02f), k.Next(0f, 1f)), up);
                }
            for (int i = 0; i < 4; i++)
            {
                Color c = Color.Lerp(StoneA, StoneB, k.Next(0f, 1f));
                s.Pillow(new Vector3(-.38f + i * .25f + k.Next(-.04f, .04f), .05f, -.07f + k.Next(-.03f, .03f)), new Vector3(k.Next(.06f, .09f), .045f, .06f), 3f, 8, 4, d => d.y > .3f ? c : Shade(c, .75f));
            }
            for (int i = 0; i < 5; i++)
            {
                var at = new Vector3(k.Next(-.45f, .45f), .1f, -.2f + k.Next(-.04f, .04f));
                var dir = new Vector3(k.Next(-.3f, .3f), 0, 1f).normalized;
                s.Leaf(new[]{ at, at + Vector3.up * .25f + dir * .02f, at + Vector3.up * .45f + dir * .08f }, dir, t => (1f - t) * .02f + .003f, .2f, (t, e) => Color.Lerp(Hex("4E7A36", .1f), Hex("9CB45A", .1f), t));
            }
        }
        /// <summary>A jetty's deck: planks across two bearers on four piles, a bollard and a coil of rope.</summary>
        static void DrawJetty(Piece k)
        {
            Sculpt s = k.s;
            int n = 0;
            foreach (float x in new[]{ -.4f, .4f })
                foreach (float z in new[]{ -.38f, .38f }) KitLog(k.In("log"), new Vector3(x, .15f, z), .3f, .065f, n++, Quaternion.identity);
            foreach (float x in new[]{ -.4f, .4f }) s.Block(new Vector3(x, .3f, 0), new Vector3(.1f, .08f, 1f), Beam);
            s.Block(new Vector3(0, .345f, 0), new Vector3(.98f, .02f, .98f), Beam);
            FloorTop(k, -.5f, .5f, -.5f, .5f, .37f);
            Matrix4x4 was = s.place;
            s.place = was * Matrix4x4.Translate(new Vector3(.4f, .4f, .4f));
            s.Lathe(new[]{ V(0, 0), V(.055f, 0), V(.045f, .1f), V(.06f, .13f), V(.06f, .16f), V(0, .17f) }, 8, (t, a) => Weathered);
            Color rope = Hex("C9A86A", .05f);
            for (int i = 0; i < 3; i++)
            {
                s.place = was * Matrix4x4.Translate(new Vector3(-.25f, .405f + i * .018f, .22f));
                s.Lathe(new[]{ V(.1f - i * .012f, -.009f), V(.11f - i * .012f, 0f), V(.1f - i * .012f, .009f), V(.09f - i * .012f, 0f), V(.1f - i * .012f, -.009f) }, 10, (t, a) => Shade(rope, i % 2 == 0 ? 1f : .92f));
            }
            s.place = was;
        }
        /// <summary>A footbridge's span, walked along front to back: a stringer each side, boards across, a post and two rails each side.</summary>
        static void DrawBridgeDeck(Piece k)
        {
            Sculpt s = k.s; bool log = k.m.id == "log";
            foreach (float x in new[]{ -.4f, .4f })
            {
                if (log) KitLog(k, new Vector3(x, .08f, 0), 1f, .08f, x > 0 ? 1 : 2, Quaternion.Euler(90f, 0, 0));
                else s.Block(new Vector3(x, .08f, 0), new Vector3(.1f, .16f, 1f), Beam);
            }
            FloorTop(k, -.5f, .5f, -.5f, .5f, .17f);
            foreach (float x in new[]{ -.47f, .47f })
            {
                if (log)
                {
                    KitLog(k, new Vector3(x, .55f, 0), .76f, .04f, 3, Quaternion.identity);
                    foreach (float y in new[]{ .58f, .9f }) KitLog(k, new Vector3(x, y, 0), 1f, y > .7f ? .035f : .028f, 4, Quaternion.Euler(90f, 0, 0));
                }
                else
                {
                    s.Block(new Vector3(x, .55f, 0), new Vector3(.07f, .76f, .07f), Beam);
                    s.Block(new Vector3(x, .58f, 0), new Vector3(.045f, .045f, 1f), Shade(Beam, 1.08f));
                    s.Block(new Vector3(x, .9f, 0), new Vector3(.06f, .06f, 1f), Shade(Beam, 1.1f));
                }
            }
        }
        /// <summary>A span of a stone bridge running left to right: an arch through it from front to back for the water,
        /// the road on top and a parapet along each side.</summary>
        static void DrawStoneBridge(Piece k)
        {
            Sculpt s = k.s; Stuff m = k.m;
            const float deck = .82f;
            var h = Hole.Arched(.34f, 0f, .36f);
            HoleWall(k, h, deck);
            float half = CoreHalf(k), face = FacePlane(k, half);
            Both(k, back => Casing(k, h, face, false));
            FloorTop(k, -.5f, .5f, -.36f, .36f, deck - .02f);
            Color cap = m.id == "brick" ? PaleStone : m.b;
            Both(k, back =>
            {
                s.Block(new Vector3(0, deck + .14f, .4f), new Vector3(1f, .28f, .08f), m.joint);
                Facing(k, -.5f, .5f, deck, deck + .27f, .445f);
                Matrix4x4 was = s.place;
                s.place = was * Matrix4x4.Rotate(Quaternion.Euler(0, 180f, 0));
                Facing(k, -.5f, .5f, deck, deck + .27f, -.355f);
                s.place = was;
                s.Block(new Vector3(0, deck + .3f, .4f), new Vector3(1.02f, .06f, .13f), cap);
            });
        }
        /// <summary>The mouth of a mine: a timber frame set into a mound of mossy rock, dark inside, a gravel sill and a lantern.</summary>
        static void DrawMineEntrance(Piece k)
        {
            Sculpt s = k.s;
            Color dark = Hex("1E1A18", .02f);
            Face4(s, new Vector3(-.36f, 0, -.3f), new Vector3(.36f, 0, -.3f), new Vector3(.36f, 1.68f, -.3f), new Vector3(-.36f, 1.68f, -.3f), dark, Vector3.forward);
            foreach (float x in new[]{ -.36f, .36f }) Face4(s, new Vector3(x, 0, -.3f), new Vector3(x, 0, .42f), new Vector3(x, 1.68f, .42f), new Vector3(x, 1.68f, -.3f), Shade(dark, 1.3f), new Vector3(-x, 0, 0));
            Face4(s, new Vector3(-.36f, 1.68f, -.3f), new Vector3(.36f, 1.68f, -.3f), new Vector3(.36f, 1.68f, .42f), new Vector3(-.36f, 1.68f, .42f), dark, Vector3.down);
            Face4(s, new Vector3(-.36f, .005f, -.3f), new Vector3(.36f, .005f, -.3f), new Vector3(.36f, .005f, .45f), new Vector3(-.36f, .005f, .45f), Hex("5E5044", .02f), Vector3.up);
            // The rock round it, and over it.
            Color moss = Hex("6A8A3A", .04f);
            // Rounded rocks of all sizes piled up either side and over the top.
            Piece stone = k.In("stone");
            foreach (float side in new[]{ -1f, 1f })
                for (float y = .16f; y < 1.7f;)
                {
                    float r = k.Next(.16f, .26f);
                    foreach (float z in new[]{ -.25f, .22f })
                    {
                        Color c = PieceTone(stone);
                        s.Blob(new Vector3(side * k.Next(.41f, .46f), y + k.Next(-.04f, .04f), z + k.Next(-.05f, .05f)), new Vector3(.11f, r, k.Next(.2f, .27f)), 8, 5, k.rng,
                            d => d.y > .55f ? Color.Lerp(c, moss, .55f) : d.y < -.4f ? Shade(c, .82f) : c, .14f);
                    }
                    y += r * 1.55f;
                }
            for (int i = 0; i < 6; i++)
            {
                Color c = PieceTone(stone);
                var at = new Vector3(-.36f + (i % 3) * .36f + k.Next(-.05f, .05f), 1.82f + k.Next(0f, .08f), i < 3 ? .2f : -.22f);
                s.Blob(at, new Vector3(k.Next(.2f, .26f), k.Next(.13f, .18f), k.Next(.2f, .26f)), 8, 5, k.rng, d => d.y > .45f ? Color.Lerp(c, moss, .7f) : d.y < -.4f ? Shade(c, .82f) : c, .14f);
            }
            for (int i = 0; i < 4; i++) Tuft(k, new Vector3(k.Next(-.4f, .4f), 1.98f, k.Next(-.3f, .3f)), k.Next(.1f, .16f));
            // The frame: two posts and a lintel of round timber.
            foreach (float x in new[]{ -.34f, .34f }) KitLog(k, new Vector3(x, .84f, .38f), 1.68f, .07f, x > 0 ? 1 : 2, Quaternion.identity);
            KitLog(k, new Vector3(0, 1.72f, .38f), .9f, .08f, 3);
            for (int i = 0; i < 8; i++)
            {
                Color c = Color.Lerp(StoneA, StoneB, k.Next(0f, 1f));
                s.Pillow(new Vector3(k.Next(-.3f, .3f), .015f, k.Next(.3f, .46f)), new Vector3(k.Next(.03f, .05f), .015f, k.Next(.025f, .04f)), 3f, 6, 3, d => c);
            }
            // A lantern hung on a hook by the right post.
            Rod(s, new Vector3(.34f, 1.36f, .42f), new Vector3(.4f, 1.36f, .5f), .01f, Iron);
            LampCage(s, new Vector3(.4f, 1.22f, .5f), .15f, Iron);
        }
    }
}
