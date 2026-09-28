using System;
using System.Collections.Generic;
using UnityEngine;
using static CozyQuest.Editor.Sculpt;

namespace CozyQuest.Editor
{
    // The hammer's first fifty-four designs (the materials, costs and the laying of pieces are in VillageBuilder.BuildKit.cs;
    // the house's parts are in BuildDesignsHouse.cs and the landscape in BuildLandscape.cs, and follow these in each tab).
    // Each sits in its one-metre cell with its origin at the middle of the cell's floor, facing +z; a door's or a gate's
    // leaf is drawn in its hinge's space, from the hinge at x 0 across to x 0.8.
    public static partial class VillageBuilder
    {
        static readonly string[] CanvasRoofStuff = { "thatch", "clay_tile", "shingle", "slate", "canvas" };
        static List<Design> kitDesigns;
        static List<Design> KitDesigns()
        {
            if (kitDesigns != null) return kitDesigns;
            kitDesigns = FirstDesigns();
            kitDesigns.AddRange(HouseDesigns());
            kitDesigns.AddRange(LandscapeDesigns());
            return kitDesigns;
        }
        static List<Design> FirstDesigns() => new List<Design>
        {
            // ---- Floors
            new Design { id = "floor", tab = BuildCategory.Floors, shape = BlockShape.Slab, stuff = FloorStuff, faces = false, draw = DrawFloor },
            new Design { id = "platform", tab = BuildCategory.Floors, shape = BlockShape.Boxes, boxes = new[]{ Box3(0, .25f, 0, 1f, .5f, 1f) }, stuff = FloorStuff, faces = false, draw = DrawPlatform },
            new Design { id = "foundation", tab = BuildCategory.Floors, stuff = MasonryStuff, amount = 2, faces = false, draw = DrawFoundation },
            new Design { id = "path", tab = BuildCategory.Floors, shape = BlockShape.Boxes, boxes = new[]{ Box3(0, .03f, 0, 1f, .06f, 1f) }, stuff = new[]{ "plank", "stone", "brick", "cut_stone", "cobble" }, draw = DrawPath },
            new Design { id = "deck", tab = BuildCategory.Floors, shape = BlockShape.Boxes, boxes = new[]{ Box3(0, .225f, 0, 1f, .45f, 1f) }, stuff = WoodStuff, faces = false, draw = DrawDeck },
            // ---- Walls
            new Design { id = "wall", tab = BuildCategory.Walls, stuff = WallStuff, amount = 2, draw = DrawWall },
            new Design { id = "half_wall", tab = BuildCategory.Walls, shape = BlockShape.Boxes, boxes = new[]{ Box3(0, .3f, 0, 1f, .6f, .82f) }, stuff = WallStuff, draw = DrawHalfWall },
            new Design { id = "partition", tab = BuildCategory.Walls, shape = BlockShape.Boxes, boxes = new[]{ Box3(0, .5f, 0, 1f, 1f, .32f) }, stuff = new[]{ "plank", "brick", "plaster" }, draw = DrawPartition },
            new Design { id = "pillar", tab = BuildCategory.Walls, shape = BlockShape.Boxes, boxes = new[]{ Box3(0, .5f, 0, .54f, 1f, .54f) }, stuff = new[]{ "log", "stone", "brick", "cut_stone" }, faces = false, draw = DrawPillar },
            new Design { id = "braced_wall", tab = BuildCategory.Walls, stuff = new[]{ "plank", "plaster", "brick" }, amount = 2, draw = DrawBracedWall },
            new Design { id = "niche_wall", tab = BuildCategory.Walls, stuff = new[]{ "stone", "brick", "plaster", "cut_stone" }, amount = 2, draw = DrawNicheWall },
            new Design { id = "ivy_wall", tab = BuildCategory.Walls, stuff = new[]{ "stone", "brick", "plaster", "cut_stone" }, amount = 2, extra = new[]{ (Items.Fibre, 1) }, draw = DrawIvyWall },
            new Design { id = "fireplace", tab = BuildCategory.Walls, stuff = MasonryStuff, amount = 3, glow = new Vector3(0, .3f, .15f), draw = DrawFireplace },
            new Design { id = "chimney", tab = BuildCategory.Walls, shape = BlockShape.Boxes, boxes = new[]{ Box3(0, .5f, 0, .74f, 1f, .74f) }, stuff = MasonryStuff, amount = 2, faces = false, draw = DrawChimney },
            // ---- Windows and doors
            new Design { id = "window", tab = BuildCategory.Openings, stuff = WallStuff, amount = 2, front = true, draw = k => DrawWindow(k, Hole.Square(.26f, .3f, .8f), 2, 2, box: true) },
            new Design { id = "round_window", tab = BuildCategory.Openings, stuff = WallStuff, amount = 2, front = true, draw = k => DrawWindow(k, Hole.Circle(.22f, .56f), 2, 2) },
            new Design { id = "arched_window", tab = BuildCategory.Openings, stuff = WallStuff, amount = 2, front = true, draw = k => DrawWindow(k, Hole.Arched(.22f, .26f, .62f), 2, 1) },
            new Design { id = "shuttered_window", tab = BuildCategory.Openings, stuff = WallStuff, amount = 2, front = true, draw = k => DrawWindow(k, Hole.Square(.22f, .3f, .8f), 2, 2, shutters: true) },
            new Design { id = "tall_window", tab = BuildCategory.Openings, stuff = WallStuff, amount = 2, front = true, draw = k => DrawWindow(k, Hole.Square(.15f, .12f, .9f), 1, 3) },
            new Design { id = "wide_window", tab = BuildCategory.Openings, stuff = WallStuff, amount = 2, front = true, draw = k => DrawWindow(k, Hole.Square(.37f, .36f, .76f), 3, 1, pots: true) },
            new Design { id = "door", tab = BuildCategory.Openings, shape = BlockShape.Door, height = 2, stuff = WallStuff, amount = 3, woodLeaf = true, front = true, draw = k => DrawDoor(k, false, false, true) },
            new Design { id = "arched_door", tab = BuildCategory.Openings, shape = BlockShape.Door, height = 2, stuff = WallStuff, amount = 3, woodLeaf = true, front = true, draw = k => DrawDoor(k, true, false, true) },
            new Design { id = "stable_door", tab = BuildCategory.Openings, shape = BlockShape.Door, height = 2, stuff = WallStuff, amount = 3, woodLeaf = true, front = true, draw = k => DrawDoor(k, false, true, true) },
            new Design { id = "doorway", tab = BuildCategory.Openings, shape = BlockShape.Door, height = 2, stuff = WallStuff, amount = 2, front = true, draw = k => DrawDoor(k, false, false, false) },
            new Design { id = "archway", tab = BuildCategory.Openings, shape = BlockShape.Door, height = 2, stuff = new[]{ "stone", "brick", "plaster", "cut_stone" }, amount = 2, front = true, draw = k => DrawDoor(k, true, false, false) },
            // ---- Roofs
            new Design { id = "roof", tab = BuildCategory.Roofs, shape = BlockShape.Wedge, stuff = CanvasRoofStuff, amount = 3, draw = DrawRoof },
            new Design { id = "ridge", tab = BuildCategory.Roofs, shape = BlockShape.Ridge, stuff = CanvasRoofStuff, amount = 2, draw = DrawRidge },
            new Design { id = "roof_corner", tab = BuildCategory.Roofs, shape = BlockShape.Wedge, stuff = RoofStuff, amount = 3, draw = DrawRoofCorner,
                hull = new[]{ new Vector3(-.5f, 0, .5f), new Vector3(.5f, 0, .5f), new Vector3(.5f, 0, -.5f), new Vector3(-.5f, 0, -.5f), new Vector3(-.5f, 1f, -.5f) } },
            new Design { id = "roof_valley", tab = BuildCategory.Roofs, shape = BlockShape.Wedge, stuff = RoofStuff, amount = 3, draw = DrawRoofValley,
                hull = new[]{ new Vector3(-.5f, 0, .5f), new Vector3(.5f, 0, .5f), new Vector3(.5f, 0, -.5f), new Vector3(-.5f, 0, -.5f), new Vector3(-.5f, 1f, -.5f), new Vector3(.5f, 1f, -.5f), new Vector3(-.5f, 1f, .5f) } },
            new Design { id = "low_roof", tab = BuildCategory.Roofs, shape = BlockShape.Wedge, stuff = CanvasRoofStuff, amount = 2, draw = DrawLowRoof,
                hull = new[]{ new Vector3(-.5f, 0, .5f), new Vector3(.5f, 0, .5f), new Vector3(.5f, 0, -.5f), new Vector3(-.5f, 0, -.5f), new Vector3(-.5f, .5f, -.5f), new Vector3(.5f, .5f, -.5f) } },
            new Design { id = "awning", tab = BuildCategory.Roofs, shape = BlockShape.Boxes, boxes = new[]{ Box3(0, .87f, 0, 1f, .24f, 1f) }, stuff = CanvasRoofStuff, amount = 2, draw = DrawAwning },
            new Design { id = "dormer", tab = BuildCategory.Roofs, shape = BlockShape.Wedge, stuff = RoofStuff, amount = 4, draw = DrawDormer },
            new Design { id = "turret_roof", tab = BuildCategory.Roofs, shape = BlockShape.Wedge, stuff = RoofStuff, amount = 3, faces = false, draw = DrawTurretRoof,
                hull = new[]{ new Vector3(-.5f, 0, .5f), new Vector3(.5f, 0, .5f), new Vector3(.5f, 0, -.5f), new Vector3(-.5f, 0, -.5f), new Vector3(0, 1.15f, 0) } },
            // ---- Frame
            new Design { id = "post", tab = BuildCategory.Frame, shape = BlockShape.Post, stuff = new[]{ "plank", "log", "cut_stone" }, faces = false, draw = DrawPost },
            new Design { id = "beam", tab = BuildCategory.Frame, shape = BlockShape.Boxes, boxes = new[]{ Box3(0, .89f, 0, 1f, .22f, .28f) }, stuff = new[]{ "plank", "log", "cut_stone" }, draw = DrawBeam },
            new Design { id = "column", tab = BuildCategory.Frame, shape = BlockShape.Boxes, boxes = new[]{ Box3(0, .5f, 0, .48f, 1f, .48f) }, stuff = new[]{ "log", "stone", "brick", "cut_stone" }, amount = 2, faces = false, draw = DrawColumn },
            new Design { id = "brace", tab = BuildCategory.Frame, shape = BlockShape.Boxes, boxes = new[]{ Box3(0, .8f, 0, 1f, .4f, .14f) }, stuff = WoodStuff, draw = DrawBrace },
            new Design { id = "buttress", tab = BuildCategory.Frame, shape = BlockShape.Boxes, stuff = MasonryStuff, amount = 2, draw = DrawButtress,
                boxes = new[]{ Box3(0, .18f, -.04f, .48f, .36f, .92f), Box3(0, .53f, -.18f, .48f, .34f, .64f), Box3(0, .85f, -.32f, .48f, .3f, .36f) } },
            // ---- Stairs
            new Design { id = "stairs", tab = BuildCategory.Stairs, shape = BlockShape.Stairs, stuff = FloorStuff, amount = 2, draw = k => DrawSteps(k, 4) },
            new Design { id = "ramp", tab = BuildCategory.Stairs, shape = BlockShape.Wedge, stuff = FloorStuff, amount = 2, draw = DrawRamp },
            new Design { id = "low_steps", tab = BuildCategory.Stairs, shape = BlockShape.Stairs, stuff = FloorStuff, draw = k => DrawSteps(k, 2),
                hull = new[]{ new Vector3(-.5f, 0, .5f), new Vector3(.5f, 0, .5f), new Vector3(.5f, 0, -.5f), new Vector3(-.5f, 0, -.5f), new Vector3(-.5f, .5f, -.5f), new Vector3(.5f, .5f, -.5f) } },
            // ---- Fences
            new Design { id = "fence", tab = BuildCategory.Fences, shape = BlockShape.Fence, stuff = WoodStuff, draw = DrawFence },
            new Design { id = "picket_fence", tab = BuildCategory.Fences, shape = BlockShape.Fence, stuff = new[]{ "plank" }, draw = DrawPicketFence },
            new Design { id = "low_wall", tab = BuildCategory.Fences, shape = BlockShape.Boxes, boxes = new[]{ Box3(0, .3f, 0, 1f, .6f, .4f) }, stuff = MasonryStuff, draw = DrawLowWall },
            new Design { id = "railing", tab = BuildCategory.Fences, shape = BlockShape.Fence, stuff = new[]{ "plank", "log", "iron" }, draw = DrawRailing },
            new Design { id = "gate", tab = BuildCategory.Fences, shape = BlockShape.Gate, stuff = new[]{ "plank", "log", "iron" }, amount = 2, front = true, draw = DrawGate },
            new Design { id = "wattle_fence", tab = BuildCategory.Fences, shape = BlockShape.Fence, stuff = new[]{ "log" }, draw = DrawWattle },
            // ---- Lights and more
            new Design { id = "lantern", tab = BuildCategory.Fixtures, shape = BlockShape.Lantern, stuff = new[]{ "plank", "iron", "stone" }, extra = new[]{ (Items.Fibre, 1) }, faces = false, glow = new Vector3(0, 1.05f, 0), draw = DrawLantern },
            new Design { id = "wall_lamp", tab = BuildCategory.Fixtures, shape = BlockShape.Boxes, boxes = new[]{ Box3(0, .7f, -.32f, .3f, .42f, .36f) }, stuff = new[]{ "iron" }, extra = new[]{ (Items.Fibre, 1) }, glow = new Vector3(0, .64f, -.2f), draw = DrawWallLamp },
            new Design { id = "hanging_lantern", tab = BuildCategory.Fixtures, shape = BlockShape.Boxes, boxes = new[]{ Box3(0, .7f, 0, .3f, .6f, .3f) }, stuff = new[]{ "iron" }, extra = new[]{ (Items.Fibre, 1) }, faces = false, glow = new Vector3(0, .52f, 0), draw = DrawHangingLantern },
            new Design { id = "homestead_flag", tab = BuildCategory.Fixtures, shape = BlockShape.Post, stuff = new[]{ "plank" }, only = new[]{ (Items.Wood, 6), (Items.Stone, 2), (Items.Fibre, 2) }, draw = DrawFlag },
            new Design { id = "planter", tab = BuildCategory.Fixtures, shape = BlockShape.Boxes, boxes = new[]{ Box3(0, .22f, 0, .86f, .44f, .86f) }, stuff = new[]{ "plank", "stone", "brick" }, extra = new[]{ (Items.Fibre, 1) }, faces = false, draw = DrawPlanter },
            new Design { id = "trellis", tab = BuildCategory.Fixtures, shape = BlockShape.Fence, stuff = new[]{ "plank" }, extra = new[]{ (Items.Fibre, 1) }, draw = DrawTrellis },
            new Design { id = "signpost", tab = BuildCategory.Fixtures, shape = BlockShape.Post, stuff = new[]{ "plank" }, draw = DrawSignpost },
        };

        // ---- Floors
        static void DrawFloor(Piece k)
        {
            float top = BuildWorld.SlabTop - .03f;
            k.s.Block(new Vector3(0, top * .5f, 0), new Vector3(.99f, top, .99f), k.m.Wood ? Beam : k.m.joint);
            FloorTop(k, -.5f, .5f, -.5f, .5f, top);
        }
        static void DrawPlatform(Piece k)
        {
            const float top = .47f;
            k.s.Block(new Vector3(0, top * .5f, 0), new Vector3(.98f, top, .98f), k.m.Wood ? Beam : k.m.joint);
            FourSides(k, .5f, .5f, (w, d) => Facing(k, -w, w, 0f, top, k.m.id == "log" ? d : d - .02f));
            FloorTop(k, -.5f, .5f, -.5f, .5f, top);
        }
        static void DrawFoundation(Piece k)
        {
            k.s.Block(new Vector3(0, .47f, 0), new Vector3(.98f, .94f, .98f), k.m.joint);
            FourSides(k, .5f, .5f, (w, d) => Facing(k, -w, w, 0f, .94f, d - .02f));
            // A plinth course round the foot of dressed stone and brick; the top paved.
            if (k.m.id != "stone") FourSides(k, .5f, .5f, (w, d) => Raised(k.s, new Vector3(0, .07f, d + .005f), Vector3.right, Vector3.up, w + .02f, .07f, .035f, .025f, Shade(k.m.id == "brick" ? PaleStone : k.m.b, .92f)));
            FloorTop(k, -.5f, .5f, -.5f, .5f, .94f);
        }
        static void DrawPath(Piece k)
        {
            Sculpt s = k.s;
            switch (k.m.id)
            {
                case "plank":
                    // A boardwalk: two runners and boards across them.
                    foreach (float x in new[]{ -.3f, .3f }) s.Block(new Vector3(x, .02f, 0), new Vector3(.1f, .04f, 1f), Beam);
                    for (int i = 0; i < 5; i++)
                        Raised(s, new Vector3(0, .04f, -.4f + i * .2f), Vector3.right, Vector3.back, .47f, .09f, .025f, .02f, i % 2 == 0 ? Shade(k.m.a, k.Next(.95f, 1.04f)) : Color.Lerp(k.m.a, k.m.b, .6f));
                    break;
                case "stone":
                    // Stepping stones with grass between.
                    foreach (Vector3 at in new[]{ new Vector3(-.22f, 0, -.28f), new Vector3(.24f, 0, -.16f), new Vector3(-.1f, 0, .2f), new Vector3(.3f, 0, .3f) })
                    {
                        Color c = PieceTone(k); float r = k.Next(.15f, .2f);
                        s.Pillow(at + new Vector3(k.Next(-.03f, .03f), .02f, k.Next(-.03f, .03f)), new Vector3(r, .035f, r * k.Next(.72f, 1f)), 3f, 10, 5, d => d.y > .5f ? c : Shade(c, .85f));
                    }
                    break;
                case "brick":
                    for (int r = 0; r < 6; r++)
                        for (float x = -.5f - (r & 1) * .166f; x < .5f; x += .333f)
                        {
                            float a = Mathf.Max(x, -.5f), b = Mathf.Min(x + .333f, .5f);
                            if (b - a < .05f) continue;
                            Raised(s, new Vector3((a + b) * .5f, 0, -.5f + (r + .5f) / 6f), Vector3.right, Vector3.back, (b - a) * .5f - .008f, 1f / 12f - .008f, .045f, .02f, PieceTone(k));
                        }
                    break;
                case "cobble":
                    FloorTop(k, -.5f, .5f, -.5f, .5f, .03f);
                    break;
                default:
                    // Square pavers, grass in the joints.
                    for (int qx = 0; qx < 2; qx++)
                        for (int qz = 0; qz < 2; qz++)
                            Raised(s, new Vector3(-.25f + qx * .5f, 0, -.25f + qz * .5f), Vector3.right, Vector3.back, .21f, .21f, .05f, .025f, PieceTone(k));
                    break;
            }
        }
        static void DrawDeck(Piece k)
        {
            Sculpt s = k.s;
            int i = 0;
            foreach (float x in new[]{ -.42f, .42f })
                foreach (float z in new[]{ -.42f, .42f })
                {
                    if (k.m.id == "log") KitLog(k, new Vector3(x, .19f, z), .38f, .06f, i++, Quaternion.identity);
                    else s.Block(new Vector3(x, .19f, z), new Vector3(.1f, .38f, .1f), Beam);
                }
            foreach (float z in new[]{ -.3f, 0f, .3f }) s.Block(new Vector3(0, .34f, z), new Vector3(.96f, .08f, .06f), Beam);
            FourSides(k, .5f, .5f, (w, d) => s.Block(new Vector3(0, .37f, d - .025f), new Vector3(w * 2f, .1f, .04f), Shade(Beam, 1.12f)));
            FloorTop(k, -.5f, .5f, -.5f, .5f, .42f);
        }

        // ---- Walls
        static void DrawWall(Piece k)
        {
            WallPart(k, -.5f, .5f, 0f, 1f, 1f);
            WallEnds(k, 0f, 1f);
            float face = FacePlane(k, CoreHalf(k));
            if (k.m.id == "plank")
                Both(k, back => { foreach (float y in new[]{ .05f, .95f }) k.s.Block(new Vector3(0, y, face + .02f), new Vector3(1f, .1f, .04f), Beam); });
            if (k.m.id == "cut_stone")
                Both(k, back => Raised(k.s, new Vector3(0, .07f, face + .005f), Vector3.right, Vector3.up, .5f, .07f, .05f, .03f, Shade(k.m.b, .9f)));
        }
        static void DrawHalfWall(Piece k)
        {
            const float top = .52f;
            float half = k.m.id == "log" ? .37f : .38f;
            WallPart(k, -.5f, .5f, 0f, top, top, half);
            WallEnds(k, 0f, top, half);
            Sculpt s = k.s;
            switch (k.m.id)
            {
                case "plank": s.Block(new Vector3(0, .55f, 0), new Vector3(1.02f, .06f, half * 2f + .14f), Beam); break;
                case "log": KitLog(k, new Vector3(0, .58f, 0), 1f, .09f, 9); break;
                case "plaster": s.Block(new Vector3(0, .55f, 0), new Vector3(1.02f, .06f, half * 2f + .12f), k.m.trim); break;
                case "brick": for (int i = 0; i < 8; i++) s.Block(new Vector3(-.4375f + i * .125f, .57f, 0), new Vector3(.115f, .1f, half * 2f + .06f), PieceTone(k)); break;
                case "stone":
                    for (int i = 0; i < 3; i++) { Color c = PieceTone(k); s.Pillow(new Vector3(-.33f + i * .33f, .56f, 0), new Vector3(.165f, .06f, half + .05f), 3.5f, 8, 4, d => d.y > .3f ? Shade(c, 1.06f) : c); }
                    break;
                default: s.Block(new Vector3(0, .56f, 0), new Vector3(1.04f, .08f, half * 2f + .12f), k.m.b); break;
            }
        }
        static void DrawPartition(Piece k)
        {
            WallPart(k, -.5f, .5f, 0f, 1f, 1f, .13f);
            WallEnds(k, 0f, 1f, .13f);
        }
        static void DrawPillar(Piece k)
        {
            Sculpt s = k.s;
            if (k.m.id == "log")
            {
                KitLog(k, new Vector3(0, .5f, 0), 1f, .21f, 3, Quaternion.identity);
                foreach (float y in new[]{ .14f, .86f })
                    s.Lathe(new[]{ V(.205f, y - .03f), V(.222f, y - .02f), V(.222f, y + .02f), V(.205f, y + .03f) }, 10, (t, a) => Iron);
                return;
            }
            s.Block(new Vector3(0, .5f, 0), new Vector3(.44f, 1f, .44f), k.m.joint);
            FourSides(k, .22f, .22f, (w, d) => Facing(k, -w, w, .08f, .92f, d + .01f));
            Color cap = k.m.id == "brick" ? PaleStone : k.m.b;
            s.Block(new Vector3(0, .045f, 0), new Vector3(.54f, .09f, .54f), cap);
            s.Block(new Vector3(0, .955f, 0), new Vector3(.54f, .09f, .54f), cap);
        }
        static void DrawBracedWall(Piece k)
        {
            WallPart(k, -.5f, .5f, 0f, 1f, 1f);
            WallEnds(k, 0f, 1f);
            float z = FacePlane(k, CoreHalf(k)) + .025f;
            Color t = k.m.id == "plank" ? Beam : k.m.id == "brick" ? Hex("5A4130", .1f) : k.m.trim;
            Both(k, back =>
            {
                if (k.m.id == "plank")
                {
                    // A barn door's ledges and brace.
                    foreach (float y in new[]{ .2f, .8f }) k.s.Block(new Vector3(0, y, z), new Vector3(.96f, .1f, .04f), t);
                    Strut(k, new Vector2(-.4f, .25f), new Vector2(.4f, .75f), .09f, z, .035f, t);
                    return;
                }
                // A timber frame (plaster draws its own posts, sill and plate): a rail across the middle and a brace in each half.
                if (k.m.id == "brick")
                {
                    foreach (float x in new[]{ -.455f, .455f }) k.s.Block(new Vector3(x, .5f, z), new Vector3(.09f, 1f, .045f), t);
                    foreach (float y in new[]{ .045f, .955f }) k.s.Block(new Vector3(0, y, z), new Vector3(1f, .09f, .045f), t);
                }
                k.s.Block(new Vector3(0, .5f, z), new Vector3(1f, .08f, .045f), t);
                Strut(k, new Vector2(-.42f, .09f), new Vector2(-.03f, .46f), .075f, z, .04f, t);
                Strut(k, new Vector2(.42f, .54f), new Vector2(.03f, .91f), .075f, z, .04f, t);
            });
        }
        static void DrawNicheWall(Piece k)
        {
            var h = Hole.Arched(.17f, .32f, .56f);
            HoleWall(k, h, 1f, false);
            WallEnds(k, 0f, 1f);
            Casing(k, h, CasePlane(k), true);
            // The back of the niche darkened by candle smoke, a ledge, and a candle burning.
            Pane(k.s, h.Outline(), -.035f, .002f, Shade(k.m.joint, .6f));
            k.s.Block(new Vector3(0, h.y0 - .02f, .22f), new Vector3(h.x * 2f + .08f, .04f, .5f), k.m.Masonry ? PaleStone : k.m.trim);
            Candle(k.s, new Vector3(0, h.y0, .1f));
        }
        static void DrawIvyWall(Piece k)
        {
            WallPart(k, -.5f, .5f, 0f, 1f, 1f);
            WallEnds(k, 0f, 1f);
            float z = FacePlane(k, CoreHalf(k)) + .045f;
            // Ivy climbing the front: three stems and leaves along them, a leaf or two over the top.
            for (int v = 0; v < 3; v++)
            {
                float x = -.32f + v * .32f + k.Next(-.06f, .06f), reach = k.Next(.72f, 1.02f);
                var stem = new List<Vector3>();
                for (int i = 0; i <= 6; i++) stem.Add(new Vector3(x + Mathf.Sin(i * 1.3f + v * 2f) * .07f, i / 6f * reach, z));
                k.s.Tube(stem.ToArray(), t => .012f, 6, t => Hex("5A4A2E", .05f));
                for (int i = 0; i < 10; i++)
                {
                    float t = (i + k.Next(0f, .8f)) / 10f;
                    int at = Mathf.Min(5, Mathf.FloorToInt(t * 6f));
                    Vector3 p = Vector3.Lerp(stem[at], stem[at + 1], t * 6f - at) + new Vector3(k.Next(-.07f, .07f), k.Next(-.03f, .03f), k.Next(0f, .02f));
                    Color c = Color.Lerp(LeafDeep, LeafLight, k.Next(0f, 1f));
                    k.s.Blob(p, new Vector3(k.Next(.045f, .065f), k.Next(.04f, .055f), .022f), 6, 4, k.rng, d => d.y > .3f ? Shade(c, 1.08f) : c, .15f);
                }
            }
        }
        static void DrawFireplace(Piece k)
        {
            var h = k.m.id == "cut_stone" ? Hole.Square(.3f, 0f, .6f) : Hole.Arched(.3f, 0f, .36f);
            HoleWall(k, h, 1f, false);
            WallEnds(k, 0f, 1f);
            float face = CasePlane(k);
            Casing(k, h, face, false);
            // The firebox blackened, a hearthstone before it, logs and a fire, and a mantel shelf over it.
            Pane(k.s, h.Outline(), -.035f, .002f, Soot);
            k.s.Block(new Vector3(0, .03f, .22f), new Vector3(.86f, .06f, .6f), Shade(PaleStone, .9f));
            Fire(k, new Vector3(0, .06f, .1f));
            k.s.Block(new Vector3(0, .8f, face + .06f), new Vector3(1.02f, .07f, .17f), k.m.id == "cut_stone" ? k.m.b : Hex("6E4A2C", .1f));
            Candle(k.s, new Vector3(.34f, .835f, face + .06f));
            Candle(k.s, new Vector3(-.3f, .835f, face + .07f));
        }
        static void DrawChimney(Piece k)
        {
            Sculpt s = k.s;
            s.Block(new Vector3(0, .5f, 0), new Vector3(.62f, 1f, .62f), k.m.joint);
            FourSides(k, .31f, .31f, (w, d) => Facing(k, -w, w, 0f, .89f, d + .01f));
            Color cap = k.m.id == "brick" ? PaleStone : k.m.b;
            s.Block(new Vector3(0, .94f, 0), new Vector3(.74f, .1f, .74f), cap);
            s.Block(new Vector3(0, .992f, 0), new Vector3(.34f, .01f, .34f), Soot);
            // Two clay pots.
            Matrix4x4 was = s.place;
            foreach (float x in new[]{ -.12f, .12f })
            {
                s.place = was * Matrix4x4.Translate(new Vector3(x, .99f, 0));
                s.Lathe(new[]{ V(0, 0), V(.08f, 0), V(.07f, .1f), V(.085f, .13f), V(.06f, .13f), V(.052f, .03f), V(0, .03f) }, 8, (t, a) => t > .6f ? Shade(ClayPot, .45f) : ClayPot);
            }
            s.place = was;
        }

        // ---- Windows and doors
        /// <summary>Where the trim round an opening is laid: on the face, or on the logs' faces.</summary>
        static float CasePlane(Piece k) => FacePlane(k, CoreHalf(k)) + (k.m.id == "log" ? .05f : 0f);
        static void DrawWindow(Piece k, Hole h, int across, int down, bool box = false, bool shutters = false, bool pots = false)
        {
            HoleWall(k, h, 1f);
            WallEnds(k, 0f, 1f);
            float face = CasePlane(k);
            Both(k, back => Casing(k, h, face, !back));
            Glazing(k, h, across, down);
            Sill(k, h);
            if (box) FlowerBox(k, h);
            if (shutters) Shutters(k, h, face);
            if (pots) SillPots(k, h);
        }
        static void FlowerBox(Piece k, Hole h)
        {
            float z = CasePlane(k) + .1f;
            k.s.Block(new Vector3(0, h.y0 - .1f, z), new Vector3(h.x * 2f + .06f, .1f, .12f), k.m.id == "brick" ? CreamPaint : PlankA);
            Color[] blooms = { Hex("E0523A", .3f), Hex("F2C23A", .3f), Hex("E88AB0", .3f), Hex("FFFFFF", .3f) };
            for (int i = 0; i < 7; i++)
            {
                Vector3 at = new Vector3(-h.x + .04f + i * (h.x * 2f - .08f) / 6f, h.y0 - .02f + k.Next(0f, .03f), z + k.Next(-.03f, .03f));
                k.s.Blob(at + Vector3.down * .02f, new Vector3(.04f, .03f, .04f), 6, 4, k.rng, d => Hex("5E9A3A", .2f), .2f);
                k.s.Blob(at + Vector3.up * .02f, Vector3.one * .022f, 6, 4, k.rng, d => blooms[i % blooms.Length], .1f);
            }
        }
        static void Shutters(Piece k, Hole h, float z, Color? paint = null)
        {
            Color c = paint ?? (k.m.id == "plaster" ? k.m.leaf : Hex("6F8FA6", .14f));
            float x0 = h.x + .065f, x1 = Mathf.Min(.5f, x0 + .2f);
            foreach (float side in new[]{ -1f, 1f })
            {
                for (int i = 0; i < 2; i++)
                {
                    float a = x0 + i * (x1 - x0) * .5f, b = a + (x1 - x0) * .5f;
                    Raised(k.s, new Vector3(side * (a + b) * .5f, (h.y0 + h.y1) * .5f, z + .01f), Vector3.right, Vector3.up, (b - a) * .5f - .005f, (h.y1 - h.y0) * .5f, .024f, .014f, Shade(c, i == 0 ? 1f : .93f));
                }
                foreach (float y in new[]{ h.y0 + .1f, h.y1 - .1f }) k.s.Block(new Vector3(side * (x0 + x1) * .5f, y, z + .045f), new Vector3(x1 - x0 - .02f, .05f, .02f), Shade(c, .82f));
                k.s.Block(new Vector3(side * (x0 + .03f), h.y0 + .1f, z + .06f), new Vector3(.05f, .025f, .012f), Iron);
                k.s.Block(new Vector3(side * (x0 + .03f), h.y1 - .1f, z + .06f), new Vector3(.05f, .025f, .012f), Iron);
            }
        }
        static void SillPots(Piece k, Hole h)
        {
            float z = CoreHalf(k) + (k.m.id == "log" ? .12f : .02f) + .03f;
            Color[] blooms = { Hex("E88AB0", .3f), Hex("F2C23A", .3f), Hex("B9A3D6", .3f) };
            Matrix4x4 was = k.s.place;
            for (int i = 0; i < 3; i++)
            {
                Vector3 at = new Vector3(-h.x + .12f + i * (h.x - .12f), h.y0, z);
                k.s.place = was * Matrix4x4.Translate(at);
                k.s.Lathe(new[]{ V(0, 0), V(.04f, 0), V(.05f, .07f), V(.042f, .07f), V(0, .065f) }, 8, (t, a) => ClayPot);
                k.s.place = was;
                k.s.Blob(at + new Vector3(0, .1f, 0), new Vector3(.05f, .045f, .045f), 6, 4, k.rng, d => LeafGreen, .2f);
                k.s.Blob(at + new Vector3(k.Next(-.02f, .02f), .14f, 0), Vector3.one * .024f, 6, 4, k.rng, d => blooms[i], .1f);
            }
        }
        static void DrawDoor(Piece k, bool arched, bool split, bool leaf)
        {
            Hole h = arched ? Hole.Arched(.4f, 0f, 1.46f) : Hole.Square(.4f, 0f, 1.86f);
            HoleWall(k, h, 2f);
            WallEnds(k, 0f, 2f);
            float face = CasePlane(k);
            Both(k, back => Casing(k, h, face, false));
            k.s.Block(new Vector3(0, .015f, 0), new Vector3(h.x * 2f, .03f, CoreHalf(k) * 2f + .04f), k.m.Masonry ? PaleStone : Beam);
            if (leaf) DoorLeaf(k, arched, split);
        }
        /// <summary>A door of four boards on ledges, braced, with strap hinges and a ring to pull it: square, round-headed
        /// to its arch, or split across the middle like a stable's.</summary>
        static void DoorLeaf(Piece k, bool arched, bool split, Color? paint = null)
        {
            Sculpt s = k.Leaf;
            Color wood = paint ?? k.m.leaf;
            Color a = wood, b = Color.Lerp(wood, Shade(wood, .82f), .6f), ledge = Shade(wood, .78f);
            float Top(float x) => arched ? 1.46f + Mathf.Sqrt(Mathf.Max(0f, .16f - (x - .4f) * (x - .4f))) - .02f : 1.9f;
            for (int i = 0; i < 4; i++)
            {
                float x0 = i * .2f + .003f, x1 = (i + 1) * .2f - .003f;
                Color c = i % 2 == 0 ? a : b;
                if (split)
                {
                    Prism(s, new[]{ V(x0, .01f), V(x1, .01f), V(x1, .93f), V(x0, .93f) }, -.035f, .035f, c);
                    Prism(s, new[]{ V(x0, .97f), V(x1, .97f), V(x1, 1.9f), V(x0, 1.9f) }, -.035f, .035f, c);
                }
                else Prism(s, new[]{ V(x0, .01f), V(x1, .01f), V(x1, Top(x1)), V(x0, Top(x0)) }, -.035f, .035f, c);
            }
            float[] ledges = split ? new[]{ .22f, .76f, 1.14f, 1.72f } : arched ? new[]{ .35f, 1.3f } : new[]{ .35f, 1.55f };
            foreach (float side in new[]{ -1f, 1f })
            {
                foreach (float y in ledges) s.Block(new Vector3(.4f, y, side * .05f), new Vector3(.76f, .11f, .03f), ledge);
                if (split)
                {
                    s.Block(new Vector3(.4f, .49f, side * .05f), new Vector3(.07f, .6f, .03f), Quaternion.Euler(0, 0, -42f), ledge);
                    s.Block(new Vector3(.4f, 1.43f, side * .05f), new Vector3(.07f, .66f, .03f), Quaternion.Euler(0, 0, -40f), ledge);
                }
                else s.Block(new Vector3(.4f, arched ? .83f : .95f, side * .05f), new Vector3(.07f, arched ? 1.05f : 1.3f, .03f), Quaternion.Euler(0, 0, -30f), ledge);
                // Strap hinges on the ledges, and a ring to pull.
                foreach (float y in ledges) s.Block(new Vector3(.16f, y, side * .07f), new Vector3(.3f, .045f, .014f), Iron);
                Matrix4x4 was = s.place;
                s.place = was * Matrix4x4.TRS(new Vector3(.68f, split ? 1.05f : .95f, side * .075f), Quaternion.Euler(90, 0, 0), Vector3.one);
                s.Lathe(new[]{ V(.035f, -.006f), V(.042f, 0f), V(.035f, .006f), V(.028f, 0f), V(.035f, -.006f) }, 10, (t, ang) => Iron);
                s.place = was;
            }
        }

        // ---- Roofs
        /// <summary>A slope's gable ends, its back and its underside, in the timber under the roof.</summary>
        static void RoofShell(Piece k, float rise)
        {
            Sculpt s = k.s;
            foreach (float x in new[]{ -.5f, .5f }) Face3(s, new Vector3(x, 0, .5f), new Vector3(x, rise, -.5f), new Vector3(x, 0, -.5f), Beam, new Vector3(x, 0, 0));
            Face4(s, new Vector3(-.5f, 0, -.5f), new Vector3(-.5f, rise, -.5f), new Vector3(.5f, rise, -.5f), new Vector3(.5f, 0, -.5f), Shade(Beam, .9f), Vector3.back);
            Face4(s, new Vector3(-.5f, .002f, .5f), new Vector3(-.5f, .002f, -.5f), new Vector3(.5f, .002f, -.5f), new Vector3(.5f, .002f, .5f), Shade(Beam, .8f), Vector3.down);
            // A fascia board along the eave.
            s.Block(new Vector3(0, .03f, .47f), new Vector3(1f, .05f, .04f), Shade(Beam, 1.1f));
        }
        static void DrawRoof(Piece k)
        {
            RoofRows(k, new Vector3(-.5f, 0, .5f), new Vector3(.5f, 0, .5f), new Vector3(-.5f, 1f, -.5f), new Vector3(.5f, 1f, -.5f), 5);
            RoofShell(k, 1f);
        }
        static void DrawRidge(Piece k)
        {
            Sculpt s = k.s;
            RoofRows(k, new Vector3(-.5f, 0, .5f), new Vector3(.5f, 0, .5f), new Vector3(-.5f, .5f, 0), new Vector3(.5f, .5f, 0), 3);
            RoofRows(k, new Vector3(.5f, 0, -.5f), new Vector3(-.5f, 0, -.5f), new Vector3(.5f, .5f, 0), new Vector3(-.5f, .5f, 0), 3);
            foreach (float x in new[]{ -.5f, .5f }) Face3(s, new Vector3(x, 0, .5f), new Vector3(x, .5f, 0), new Vector3(x, 0, -.5f), Beam, new Vector3(x, 0, 0));
            Face4(s, new Vector3(-.5f, .002f, .5f), new Vector3(-.5f, .002f, -.5f), new Vector3(.5f, .002f, -.5f), new Vector3(.5f, .002f, .5f), Shade(Beam, .8f), Vector3.down);
            RidgeLine(k, new Vector3(-.5f, .5f, 0), new Vector3(.5f, .5f, 0));
        }
        /// <summary>The corner where two slopes meet in a hip: one down to the front, one down to the right.</summary>
        static void DrawRoofCorner(Piece k)
        {
            Sculpt s = k.s; Vector3 top = new Vector3(-.5f, 1f, -.5f);
            RoofRows(k, new Vector3(-.5f, 0, .5f), new Vector3(.5f, 0, .5f), top, top, 5);
            RoofRows(k, new Vector3(.5f, 0, -.5f), new Vector3(.5f, 0, .5f), top, top, 5);
            Face3(s, new Vector3(-.5f, 0, .5f), new Vector3(-.5f, 0, -.5f), top, Beam, Vector3.left);
            Face3(s, new Vector3(-.5f, 0, -.5f), new Vector3(.5f, 0, -.5f), top, Beam, Vector3.back);
            Face4(s, new Vector3(-.5f, .002f, .5f), new Vector3(-.5f, .002f, -.5f), new Vector3(.5f, .002f, -.5f), new Vector3(.5f, .002f, .5f), Shade(Beam, .8f), Vector3.down);
            RidgeLine(k, new Vector3(.5f, 0f, .5f), top);
        }
        /// <summary>The corner where two slopes meet in a valley: the roof on the left runs on down to the front, the roof
        /// in front runs on down to the right.</summary>
        static void DrawRoofValley(Piece k)
        {
            Sculpt s = k.s; Vector3 low = new Vector3(.5f, 0, .5f);
            RoofRows(k, low, low, new Vector3(-.5f, 1f, -.5f), new Vector3(.5f, 1f, -.5f), 5);
            RoofRows(k, low, low, new Vector3(-.5f, 1f, .5f), new Vector3(-.5f, 1f, -.5f), 5);
            Face3(s, low, new Vector3(.5f, 0, -.5f), new Vector3(.5f, 1f, -.5f), Beam, Vector3.right);
            Face3(s, low, new Vector3(-.5f, 0, .5f), new Vector3(-.5f, 1f, .5f), Beam, Vector3.forward);
            Face4(s, new Vector3(-.5f, 0, -.5f), new Vector3(-.5f, 1f, -.5f), new Vector3(.5f, 1f, -.5f), new Vector3(.5f, 0, -.5f), Shade(Beam, .9f), Vector3.back);
            Face4(s, new Vector3(-.5f, 0, -.5f), new Vector3(-.5f, 1f, -.5f), new Vector3(-.5f, 1f, .5f), new Vector3(-.5f, 0, .5f), Shade(Beam, .9f), Vector3.left);
            Face4(s, new Vector3(-.5f, .002f, .5f), new Vector3(-.5f, .002f, -.5f), new Vector3(.5f, .002f, -.5f), new Vector3(.5f, .002f, .5f), Shade(Beam, .8f), Vector3.down);
        }
        static void DrawLowRoof(Piece k)
        {
            RoofRows(k, new Vector3(-.5f, 0, .5f), new Vector3(.5f, 0, .5f), new Vector3(-.5f, .5f, -.5f), new Vector3(.5f, .5f, -.5f), 3);
            RoofShell(k, .5f);
        }
        /// <summary>A little roof on brackets over a door or a stall, against the wall behind it.</summary>
        static void DrawAwning(Piece k)
        {
            Sculpt s = k.s;
            const float low = .76f, high = .98f;
            RoofRows(k, new Vector3(-.5f, low, .5f), new Vector3(.5f, low, .5f), new Vector3(-.5f, high, -.5f), new Vector3(.5f, high, -.5f), 3);
            Face4(s, new Vector3(-.5f, low - .02f, .5f), new Vector3(-.5f, high - .02f, -.5f), new Vector3(.5f, high - .02f, -.5f), new Vector3(.5f, low - .02f, .5f), Shade(Beam, .8f), Vector3.down);
            foreach (float x in new[]{ -.5f, .5f })
                Face4(s, new Vector3(x, low - .02f, .5f), new Vector3(x, low + .015f, .5f), new Vector3(x, high + .015f, -.5f), new Vector3(x, high - .02f, -.5f), Beam, new Vector3(x, 0, 0));
            s.Block(new Vector3(0, high - .04f, -.46f), new Vector3(1f, .08f, .07f), Beam);
            if (k.m.id == "canvas") Valance(k, new Vector3(-.5f, low, .52f), new Vector3(.5f, low, .52f), Vector3.forward);
            float dz = .75f, dy = .3f;
            foreach (float x in new[]{ -.4f, .4f })
            {
                s.Block(new Vector3(x, .55f + dy * .5f, -.46f + dz * .5f), new Vector3(.06f, .06f, Mathf.Sqrt(dz * dz + dy * dy)), Quaternion.Euler(-Mathf.Atan2(dy, dz) * Mathf.Rad2Deg, 0, 0), Beam);
                s.Block(new Vector3(x, .7f, -.47f), new Vector3(.07f, .36f, .05f), Beam);
            }
        }
        /// <summary>A slope with a little gabled window standing out of it.</summary>
        static void DrawDormer(Piece k)
        {
            DrawRoof(k);
            Sculpt s = k.s;
            const float front = .22f, eave = .72f, ridge = .92f, half = .3f;
            // The front wall with its window, and the cheeks back to the slope.
            s.Block(new Vector3(0, (.28f + eave) * .5f, front), new Vector3(half * 2f, eave - .28f, .04f), PlankB);
            Prism(s, new[]{ V(-half, eave), V(half, eave), V(0, ridge - .03f) }, front - .02f, front + .02f, PlankB);
            Pane(s, new[]{ V(-.13f, .38f), V(.13f, .38f), V(.13f, .64f), V(-.13f, .64f) }, front + .025f, .004f, Glass);
            foreach (var (a, b) in new[]{ (V(-.15f, .36f), V(.15f, .36f)), (V(-.15f, .66f), V(.15f, .66f)) }) s.Block(new Vector3(0, a.y, front + .03f), new Vector3(.34f, .035f, .03f), Beam);
            foreach (float x in new[]{ -.15f, 0f, .15f }) s.Block(new Vector3(x, .51f, front + .03f), new Vector3(.03f, .3f, .03f), Beam);
            foreach (float x in new[]{ -half, half })
            {
                Face3(s, new Vector3(x, .28f, front), new Vector3(x, eave, front), new Vector3(x, eave, -.22f), PlankB, new Vector3(x, 0, 0));
            }
            // Its own little roof, from the ridge down to each eave, back into the slope.
            RoofRows(k, new Vector3(-half - .05f, eave - .02f, front + .08f), new Vector3(-half - .05f, eave - .02f, -.2f), new Vector3(0, ridge, front + .08f), new Vector3(0, ridge, -.42f), 3);
            RoofRows(k, new Vector3(half + .05f, eave - .02f, -.2f), new Vector3(half + .05f, eave - .02f, front + .08f), new Vector3(0, ridge, -.42f), new Vector3(0, ridge, front + .08f), 3);
            RidgeLine(k, new Vector3(0, ridge, front + .08f), new Vector3(0, ridge, -.42f));
        }
        /// <summary>A round, pointed roof for a tower, its rows stepping up to a finial.</summary>
        static void DrawTurretRoof(Piece k)
        {
            Sculpt s = k.s; Stuff m = k.m;
            const int rows = 5; const float radius = .72f, apex = 1.15f;
            var profile = new List<Vector2> { V(0, 0), V(radius * .96f, 0) };
            var tones = new List<Color> { Beam, Beam };
            for (int r = 0; r < rows; r++)
            {
                float t0 = r / (float)rows, t1 = (r + 1f) / rows;
                profile.Add(V(radius * (1f - t0) + .045f, apex * t0 - .03f)); tones.Add(Shade(r % 2 == 0 ? m.a : m.b, .8f));
                profile.Add(V(radius * (1f - t1) + .012f, apex * t1)); tones.Add(r % 2 == 0 ? m.a : m.b);
            }
            profile.Add(V(0, apex));
            tones.Add(m.b);
            s.Lathe(profile.ToArray(), 10, (t, a) => tones[Mathf.Clamp(Mathf.RoundToInt(t * (profile.Count - 1)), 0, tones.Count - 1)], m.id == "thatch" ? .03f : 0f, k.seed);
            Matrix4x4 was = s.place;
            s.place = was * Matrix4x4.Translate(new Vector3(0, apex - .03f, 0));
            s.Lathe(new[]{ V(0, 0), V(.045f, .02f), V(.03f, .08f), V(.05f, .12f), V(0, .2f) }, 8, (t, a) => m.id == "slate" || m.id == "clay_tile" ? Iron : Beam);
            s.place = was;
        }
        /// <summary>A capping along a ridge or a hip: a bound bundle of thatch, lapped half-round tiles, or a roll.</summary>
        static void RidgeLine(Piece k, Vector3 from, Vector3 to)
        {
            Sculpt s = k.s; Stuff m = k.m;
            float h = (to - from).magnitude * .5f + .02f;
            Matrix4x4 was = s.place;
            s.place = was * Matrix4x4.TRS((from + to) * .5f, Quaternion.FromToRotation(Vector3.up, to - from), Vector3.one);
            if (m.id == "canvas")
                s.Lathe(new[]{ V(0, -h), V(.035f, -h), V(.04f, -h + .01f), V(.04f, h - .01f), V(.035f, h), V(0, h) }, 8, (t, a) => m.b);
            else if (m.id == "thatch")
                s.Lathe(new[]{ V(0, -h), V(.07f, -h), V(.08f, -h + .02f), V(.08f, h - .02f), V(.07f, h), V(0, h) }, 8, (t, a) => Mathf.Repeat(t * 9f, 1f) < .15f ? Beam : m.b);
            else
            {
                int pieces = Mathf.Max(2, Mathf.RoundToInt(h * 2f / .25f));
                var profile = new List<Vector2> { V(0, -h) };
                for (int i = 0; i < pieces; i++)
                {
                    float a = -h + i * (h * 2f / pieces), b = a + h * 2f / pieces;
                    profile.Add(V(.065f, a + .002f)); profile.Add(V(.078f, a + .02f)); profile.Add(V(.065f, b - .004f));
                }
                profile.Add(V(0, h));
                s.Lathe(profile.ToArray(), 8, (t, a) => m.id == "shingle" ? Shade(m.b, .9f) : Mathf.Repeat(t * pieces, 1f) < .5f ? m.a : m.b);
            }
            s.place = was;
        }

        // ---- Frame
        static void DrawPost(Piece k)
        {
            Sculpt s = k.s;
            switch (k.m.id)
            {
                case "log": KitLog(k, new Vector3(0, .5f, 0), 1f, .12f, 5, Quaternion.identity); break;
                case "cut_stone":
                    s.Block(new Vector3(0, .06f, 0), new Vector3(.32f, .12f, .32f), k.m.b);
                    s.Block(new Vector3(0, .5f, 0), new Vector3(.22f, .78f, .22f), k.m.a);
                    s.Block(new Vector3(0, .93f, 0), new Vector3(.3f, .1f, .3f), k.m.b);
                    break;
                default:
                    s.Block(new Vector3(0, .47f, 0), new Vector3(.22f, .94f, .22f), Beam);
                    s.Pillow(new Vector3(0, .96f, 0), new Vector3(.14f, .04f, .14f), 3f, 8, 4, d => Shade(Beam, 1.15f));
                    break;
            }
        }
        static void DrawBeam(Piece k)
        {
            Sculpt s = k.s;
            switch (k.m.id)
            {
                case "log": KitLog(k, new Vector3(0, .89f, 0), 1f, .11f, 3); break;
                case "cut_stone":
                    foreach (float x in new[]{ -.25f, .25f }) s.Block(new Vector3(x, .89f, 0), new Vector3(.495f, .2f, .28f), PieceTone(k));
                    break;
                default:
                    s.Block(new Vector3(0, .89f, 0), new Vector3(1f, .19f, .22f), Beam);
                    foreach (float x in new[]{ -.3f, .3f }) s.Block(new Vector3(x, .89f, .115f), new Vector3(.035f, .035f, .01f), Iron);
                    break;
            }
        }
        static void DrawColumn(Piece k)
        {
            Sculpt s = k.s; Stuff m = k.m;
            switch (m.id)
            {
                case "log":
                    s.Lathe(new[]{ V(0, 0), V(.22f, 0), V(.22f, .06f), V(.18f, .09f), V(.15f, .14f), V(.14f, .5f), V(.15f, .86f), V(.18f, .91f), V(.22f, .94f), V(.22f, 1f), V(0, 1f) }, 10,
                        (t, a) => t < .2f || t > .8f ? Shade(PlankB, .9f) : PlankA);
                    break;
                case "stone":
                    s.Pillow(new Vector3(0, .05f, 0), new Vector3(.24f, .05f, .24f), 4f, 10, 5, d => PieceTone(k));
                    for (int i = 0; i < 3; i++)
                    {
                        Color c = PieceTone(k);
                        Matrix4x4 was = s.place;
                        s.place = was * Matrix4x4.Translate(new Vector3(0, .1f + i * .27f, 0));
                        s.Lathe(new[]{ V(0, 0), V(.17f, 0), V(.19f, .02f), V(.19f, .24f), V(.17f, .26f), V(0, .26f) }, 10, (t, a) => c, .07f, k.seed + i);
                        s.place = was;
                    }
                    s.Pillow(new Vector3(0, .95f, 0), new Vector3(.24f, .05f, .24f), 4f, 10, 5, d => PieceTone(k));
                    break;
                case "brick":
                    s.Block(new Vector3(0, .5f, 0), new Vector3(.38f, 1f, .38f), m.joint);
                    FourSides(k, .19f, .19f, (w, d) => Facing(k, -w, w, .08f, .9f, d + .01f));
                    s.Block(new Vector3(0, .04f, 0), new Vector3(.46f, .08f, .46f), PaleStone);
                    s.Block(new Vector3(0, .95f, 0), new Vector3(.46f, .1f, .46f), PaleStone);
                    break;
                default:
                    // A column of dressed stone: base, a shaft a little swelled and fluted, a capital and its slab.
                    s.Lathe(new[]{ V(0, 0), V(.23f, 0), V(.23f, .06f), V(.2f, .08f), V(.2f, .1f), V(.16f, .12f), V(.155f, .5f), V(.145f, .84f), V(.19f, .9f), V(.21f, .93f), V(0, .93f) }, 10,
                        (t, a) => t > .5f && t < .6f ? (Odd(a, 10) ? Shade(m.b, .93f) : m.b) : m.b);
                    s.Block(new Vector3(0, .965f, 0), new Vector3(.46f, .07f, .46f), m.a);
                    break;
            }
        }
        static void DrawBrace(Piece k)
        {
            Sculpt s = k.s;
            if (k.m.id == "log")
            {
                foreach (float side in new[]{ -1f, 1f }) Rod(s, new Vector3(side * .5f, .56f, 0), new Vector3(side * .06f, .96f, 0), .045f, k.m.a, 8);
                KitLog(k, new Vector3(0, .96f, 0), .3f, .05f, 2);
                return;
            }
            foreach (float side in new[]{ -1f, 1f }) Strut(k, new Vector2(side * .5f, .56f), new Vector2(side * .07f, .96f), .09f, 0f, .1f, Beam);
            s.Block(new Vector3(0, .965f, 0), new Vector3(.4f, .07f, .12f), Beam);
            foreach (float side in new[]{ -1f, 1f }) s.Block(new Vector3(side * .28f, .77f, .055f), new Vector3(.03f, .03f, .01f), Iron);
        }
        static void DrawButtress(Piece k)
        {
            Sculpt s = k.s;
            var steps = new[]{ (y0: 0f, y1: .36f, z0: -.5f, z1: .42f), (y0: .36f, y1: .7f, z0: -.5f, z1: .14f), (y0: .7f, y1: 1f, z0: -.5f, z1: -.14f) };
            Color cap = k.m.id == "brick" ? PaleStone : k.m.b;
            foreach (var st in steps)
            {
                float zc = (st.z0 + st.z1) * .5f, hz = (st.z1 - st.z0) * .5f;
                s.Block(new Vector3(0, (st.y0 + st.y1) * .5f, zc), new Vector3(.46f, st.y1 - st.y0, hz * 2f), k.m.joint);
                Matrix4x4 was = s.place;
                s.place = was * Matrix4x4.Translate(new Vector3(0, 0, zc));
                FourSides(k, .23f, hz, (w, d) => Facing(k, -w, w, st.y0, st.y1 - .02f, d + .01f));
                s.place = was;
                // A sloped coping stone on each step's front.
                s.Block(new Vector3(0, st.y1 + .005f, st.z1 - .1f), new Vector3(.52f, .05f, .24f), Quaternion.Euler(18f, 0, 0), cap);
            }
        }

        // ---- Stairs
        static void DrawSteps(Piece k, int steps)
        {
            Sculpt s = k.s; Stuff m = k.m;
            float depth = 1f / steps;
            for (int i = 0; i < steps; i++)
            {
                float h = (i + 1) * .25f, z = .5f - (i + .5f) * depth;
                switch (m.id)
                {
                    case "plank":
                        s.Block(new Vector3(0, h * .5f, z), new Vector3(.9f, h, depth), PlankB);
                        s.Block(new Vector3(0, h - .02f, z + .01f), new Vector3(.92f, .04f, depth + .02f), i % 2 == 0 ? PlankA : Color.Lerp(PlankA, PlankB, .5f));
                        break;
                    case "log":
                        s.Pillow(new Vector3(0, h - .05f, z), new Vector3(.47f, .05f, depth * .5f - .01f), 2.8f, 10, 5, d => d.y > .55f ? Color.Lerp(LogEnd, LogRing, .3f) : Color.Lerp(m.a, m.b, .5f));
                        s.Block(new Vector3(0, (h - .1f) * .5f, z), new Vector3(.86f, h - .1f, depth - .02f), Chink);
                        break;
                    default:
                        s.Block(new Vector3(0, h * .5f, z), new Vector3(.96f, h, depth), m.joint);
                        Facing(k, -.48f, .48f, h - .25f, h - .03f, z + depth * .5f);
                        // The tread sits a little above the step, so it never shares its top.
                        Raised(s, new Vector3(0, h - .008f, z + .012f), Vector3.right, Vector3.back, .49f, depth * .5f + .004f, .03f, .02f, m.id == "brick" ? PaleStone : PieceTone(k));
                        // The column's sides faced too.
                        Matrix4x4 was = s.place;
                        foreach (float turn in new[]{ 90f, -90f })
                        {
                            s.place = was * Matrix4x4.Rotate(Quaternion.Euler(0, turn, 0));
                            float a = turn > 0f ? -(z + depth * .5f) : z - depth * .5f, b = turn > 0f ? -(z - depth * .5f) : z + depth * .5f;
                            Facing(k, a, b, 0f, h - .03f, .49f);
                        }
                        s.place = was;
                        break;
                }
            }
            if (m.Wood)
            {
                // Stringers up both sides.
                float rise = steps * .25f;
                foreach (float x in new[]{ -.475f, .475f })
                {
                    if (m.id == "log") { Rod(s, new Vector3(x, .06f, .5f), new Vector3(x, rise - .02f, -.5f), .05f, m.a, 8); continue; }
                    s.Facet(new Vector3(x, 0, .5f), new Vector3(x, rise, -.5f), new Vector3(x, 0, -.5f), Beam);
                    s.Facet(new Vector3(x, 0, .5f), new Vector3(x, 0, -.5f), new Vector3(x, rise, -.5f), Beam);
                }
            }
        }
        static void DrawRamp(Piece k)
        {
            Sculpt s = k.s;
            Color under = k.m.Wood ? Beam : k.m.joint;
            foreach (float x in new[]{ -.5f, .5f }) Face3(s, new Vector3(x, 0, .5f), new Vector3(x, .98f, -.5f), new Vector3(x, 0, -.5f), under, new Vector3(x, 0, 0));
            Face4(s, new Vector3(-.5f, 0, -.5f), new Vector3(-.5f, .98f, -.5f), new Vector3(.5f, .98f, -.5f), new Vector3(.5f, 0, -.5f), Shade(under, .9f), Vector3.back);
            Face4(s, new Vector3(-.5f, 0, .5f), new Vector3(.5f, 0, .5f), new Vector3(.5f, .98f, -.5f), new Vector3(-.5f, .98f, -.5f), under, new Vector3(0, 1f, 1f));
            // The surface laid along the slope: the floor's own boards or paving, tipped up.
            Matrix4x4 was = s.place;
            s.place = was * Matrix4x4.TRS(new Vector3(0, .49f, 0), Quaternion.Euler(45f, 0, 0), Vector3.one);
            FloorTop(k, -.5f, .5f, -.69f, .69f, 0f);
            s.place = was;
        }

        // ---- Fences
        static void DrawFence(Piece k)
        {
            Sculpt s = k.s;
            if (k.m.id == "log")
            {
                // Split rails between round posts.
                foreach (float x in new[]{ -.44f, .44f }) KitLog(k, new Vector3(x, .45f, 0), .9f, .06f, x > 0 ? 1 : 2, Quaternion.identity);
                KitLog(k, new Vector3(0, .34f, .01f), 1f, .045f, 3, Quaternion.Euler(0, 4f, 90f));
                KitLog(k, new Vector3(0, .7f, -.01f), 1f, .045f, 4, Quaternion.Euler(0, -3f, 90f));
                return;
            }
            foreach (float x in new[]{ -.44f, .44f })
            {
                s.Block(new Vector3(x, .42f, 0), new Vector3(.1f, .84f, .1f), Beam);
                s.Pillow(new Vector3(x, .86f, 0), new Vector3(.06f, .04f, .06f), 3f, 8, 4, d => Beam);
            }
            foreach (float y in new[]{ .3f, .68f }) s.Block(new Vector3(0, y, 0), new Vector3(1f, .07f, .05f), PlankA);
            for (int i = 0; i < 3; i++) s.Block(new Vector3(-.2f + i * .2f, .45f, .035f), new Vector3(.1f, .78f, .03f), i % 2 == 0 ? PlankB : PlankA);
        }
        static void DrawPicketFence(Piece k)
        {
            Sculpt s = k.s;
            foreach (float x in new[]{ -.45f, .45f })
            {
                s.Block(new Vector3(x, .42f, 0), new Vector3(.08f, .84f, .08f), Beam);
                s.Pillow(new Vector3(x, .86f, 0), new Vector3(.05f, .035f, .05f), 3f, 8, 4, d => Beam);
            }
            foreach (float y in new[]{ .22f, .6f }) s.Block(new Vector3(0, y, -.015f), new Vector3(.92f, .06f, .035f), PlankB);
            for (int i = 0; i < 5; i++)
            {
                float x = -.32f + i * .16f;
                Color c = Shade(CreamPaint, k.Next(.95f, 1.03f));
                Prism(s, new[]{ V(x - .05f, .05f), V(x + .05f, .05f), V(x + .05f, .7f), V(x, .79f), V(x - .05f, .7f) }, .003f, .033f, c);
            }
        }
        static void DrawLowWall(Piece k)
        {
            Sculpt s = k.s;
            const float top = .5f, half = .17f;
            s.Block(new Vector3(0, top * .5f, 0), new Vector3(1f, top, half * 2f), k.m.id == "stone" ? Shade(StoneA, .55f) : k.m.joint);
            Both(k, back => Facing(k, -.5f, .5f, 0f, top, half + .01f));
            WallEnds(k, 0f, top, half);
            switch (k.m.id)
            {
                case "stone":
                    // A dry-stone wall, finished with stones on edge.
                    for (int i = 0; i < 7; i++)
                    {
                        Color c = PieceTone(k);
                        s.Pillow(new Vector3(-.43f + i * .143f, top + .06f, 0), new Vector3(.06f, .08f, half + .02f), 3.2f, 8, 4, d => d.y > .3f ? Shade(c, 1.06f) : c);
                    }
                    break;
                case "brick":
                    for (int i = 0; i < 8; i++) s.Block(new Vector3(-.4375f + i * .125f, top + .05f, 0), new Vector3(.115f, .1f, half * 2f + .04f), PieceTone(k));
                    break;
                default:
                    s.Block(new Vector3(0, top + .045f, 0), new Vector3(1.03f, .09f, half * 2f + .1f), k.m.b);
                    break;
            }
        }
        static void DrawRailing(Piece k)
        {
            Sculpt s = k.s;
            switch (k.m.id)
            {
                case "log":
                    KitLog(k, new Vector3(0, .86f, 0), 1f, .05f, 1);
                    KitLog(k, new Vector3(0, .12f, 0), 1f, .04f, 2);
                    Rod(s, new Vector3(-.45f, .16f, 0), new Vector3(.45f, .82f, 0), .03f, k.m.b, 6);
                    Rod(s, new Vector3(.45f, .16f, 0), new Vector3(-.45f, .82f, 0), .03f, k.m.a, 6);
                    break;
                case "iron":
                    s.Block(new Vector3(0, .88f, 0), new Vector3(1f, .035f, .05f), k.m.a);
                    s.Block(new Vector3(0, .1f, 0), new Vector3(1f, .03f, .04f), k.m.a);
                    for (int i = 0; i < 9; i++)
                    {
                        float x = -.44f + i * .11f;
                        Rod(s, new Vector3(x, .1f, 0), new Vector3(x, .88f, 0), .011f, k.m.b, 6);
                        if (i % 2 == 0) s.Blob(new Vector3(x, .48f, 0), Vector3.one * .024f, 6, 4, k.rng, d => k.m.a, 0f);
                    }
                    break;
                default:
                    s.Block(new Vector3(0, .88f, 0), new Vector3(1f, .07f, .09f), Beam);
                    s.Block(new Vector3(0, .1f, 0), new Vector3(1f, .05f, .07f), Beam);
                    for (int i = 0; i < 5; i++) s.Block(new Vector3(-.4f + i * .2f, .49f, 0), new Vector3(.05f, .74f, .05f), i % 2 == 0 ? PlankA : Color.Lerp(PlankA, PlankB, .5f));
                    break;
            }
        }
        static void DrawGate(Piece k)
        {
            Sculpt s = k.s, leaf = k.Leaf;
            Stuff m = k.m;
            foreach (float x in new[]{ -.46f, .46f })
            {
                if (m.id == "log") KitLog(k, new Vector3(x, .5f, 0), 1f, .06f, x > 0 ? 1 : 2, Quaternion.identity);
                else if (m.id == "iron")
                {
                    s.Block(new Vector3(x, .47f, 0), new Vector3(.05f, .94f, .05f), m.a);
                    s.Blob(new Vector3(x, .97f, 0), Vector3.one * .035f, 6, 4, k.rng, d => m.a, 0f);
                }
                else
                {
                    s.Block(new Vector3(x, .48f, 0), new Vector3(.09f, .96f, .1f), Beam);
                    s.Pillow(new Vector3(x, .98f, 0), new Vector3(.06f, .03f, .06f), 3f, 8, 4, d => Beam);
                }
            }
            // The leaf, from its hinge at x 0 across to x 0.8.
            switch (m.id)
            {
                case "log":
                    foreach (float x in new[]{ .04f, .76f }) KitLog(k, new Vector3(x, .47f, 0), .8f, .035f, 3, Quaternion.identity, leaf);
                    foreach (float y in new[]{ .15f, .8f }) KitLog(k, new Vector3(.4f, y, 0), .8f, .035f, 4, null, leaf);
                    Rod(leaf, new Vector3(.06f, .17f, 0), new Vector3(.74f, .78f, 0), .025f, m.b, 6);
                    break;
                case "iron":
                    foreach (float x in new[]{ .03f, .77f }) leaf.Block(new Vector3(x, .47f, 0), new Vector3(.035f, .8f, .035f), m.a);
                    leaf.Block(new Vector3(.4f, .1f, 0), new Vector3(.8f, .03f, .03f), m.a);
                    for (int i = 1; i < 7; i++)
                    {
                        float x = i * .8f / 7f, top = .8f + Mathf.Sin(x / .8f * Mathf.PI) * .07f;
                        Rod(leaf, new Vector3(x, .1f, 0), new Vector3(x, top, 0), .01f, m.b, 6);
                    }
                    var arc = new List<Vector3>();
                    for (int i = 0; i <= 8; i++) { float x = .03f + i * .74f / 8f; arc.Add(new Vector3(x, .82f + Mathf.Sin((x - .03f) / .74f * Mathf.PI) * .07f, 0)); }
                    leaf.Tube(arc.ToArray(), t => .016f, 6, t => m.a);
                    break;
                default:
                    for (int i = 0; i < 4; i++) leaf.Block(new Vector3(.1f + i * .2f, .47f, 0), new Vector3(.19f, .78f, .05f), i % 2 == 0 ? PlankA : Color.Lerp(PlankA, PlankB, .5f));
                    foreach (float side in new[]{ -1f, 1f })
                    {
                        foreach (float y in new[]{ .22f, .72f }) leaf.Block(new Vector3(.4f, y, side * .035f), new Vector3(.76f, .09f, .025f), Beam);
                        leaf.Block(new Vector3(.4f, .47f, side * .035f), new Vector3(.06f, .6f, .025f), Quaternion.Euler(0, 0, -40f), Beam);
                        foreach (float y in new[]{ .22f, .72f }) leaf.Block(new Vector3(.13f, y, side * .05f), new Vector3(.24f, .04f, .01f), Iron);
                    }
                    break;
            }
        }
        static void DrawWattle(Piece k)
        {
            Sculpt s = k.s;
            for (int i = 0; i < 5; i++) Rod(s, new Vector3(-.44f + i * .22f, 0f, 0), new Vector3(-.44f + i * .22f + k.Next(-.015f, .015f), .84f, 0), .024f, Bark, 6);
            // Withies woven in and out of the stakes.
            for (int j = 0; j < 7; j++)
            {
                var weave = new List<Vector3>();
                for (int i = 0; i <= 12; i++)
                {
                    float x = -.5f + i / 12f;
                    weave.Add(new Vector3(x, .12f + j * .1f + Mathf.Sin(i * .9f + j) * .006f, Mathf.Sin((x + .5f) / .22f * Mathf.PI + j * Mathf.PI) * .028f));
                }
                Color c = Color.Lerp(BarkLight, Hex("B89A62", .05f), k.Next(0f, 1f));
                s.Tube(weave.ToArray(), t => .018f, 6, t => c);
            }
        }

        // ---- Lights and more
        static void DrawLantern(Piece k)
        {
            Sculpt s = k.s; Stuff m = k.m;
            Matrix4x4 was = s.place;
            switch (m.id)
            {
                case "stone":
                    s.Block(new Vector3(0, .05f, 0), new Vector3(.36f, .1f, .36f), PieceTone(k));
                    s.Block(new Vector3(0, .46f, 0), new Vector3(.18f, .72f, .18f), PieceTone(k));
                    s.Block(new Vector3(0, .85f, 0), new Vector3(.32f, .06f, .32f), PieceTone(k));
                    s.Block(new Vector3(0, 1.0f, 0), new Vector3(.16f, .22f, .16f), Lamp);
                    foreach (float x in new[]{ -.12f, .12f }) foreach (float z in new[]{ -.12f, .12f }) s.Block(new Vector3(x, 1f, z), new Vector3(.05f, .24f, .05f), PieceTone(k));
                    s.place = was * Matrix4x4.Translate(new Vector3(0, 1.11f, 0));
                    s.Lathe(new[]{ V(0, 0), V(.24f, 0), V(.23f, .03f), V(.06f, .13f), V(.03f, .16f), V(.04f, .19f), V(0, .21f) }, 4, (t, a) => t < .3f ? k.m.b : k.m.a);
                    s.place = was;
                    return;
                case "iron":
                    s.place = was * Matrix4x4.Translate(Vector3.zero);
                    s.Lathe(new[]{ V(0, 0), V(.13f, 0), V(.12f, .03f), V(.05f, .08f), V(.03f, .12f), V(0, .12f) }, 8, (t, a) => m.b);
                    s.place = was;
                    Rod(s, new Vector3(0, .1f, 0), new Vector3(0, .9f, 0), .024f, m.a, 8);
                    s.Block(new Vector3(0, .9f, 0), new Vector3(.22f, .035f, .22f), m.a);
                    break;
                default:
                    s.Block(new Vector3(0, .02f, 0), new Vector3(.3f, .04f, .3f), Beam);
                    s.Block(new Vector3(0, .45f, 0), new Vector3(.12f, .86f, .12f), Beam);
                    s.Block(new Vector3(0, .9f, 0), new Vector3(.24f, .04f, .24f), Iron);
                    break;
            }
            s.Block(new Vector3(0, 1.04f, 0), new Vector3(.2f, .24f, .2f), Lamp);
            foreach (float x in new[]{ -.1f, .1f }) foreach (float z in new[]{ -.1f, .1f }) s.Block(new Vector3(x, 1.04f, z), new Vector3(.03f, .26f, .03f), Iron);
            s.place = was * Matrix4x4.Translate(new Vector3(0, 1.16f, 0));
            s.Lathe(new[]{ V(.16f, 0f), V(.16f, .02f), V(.05f, .1f), V(.02f, .12f), V(0, .12f) }, 4, (t, a) => Iron);
            s.place = was;
        }
        static void LampCage(Sculpt s, Vector3 at, float size, Color metal)
        {
            // A little lamp: a glowing box in an iron cage, a cap and a finial.
            s.Block(at, new Vector3(size * .8f, size * 1.1f, size * .8f), Lamp);
            foreach (float x in new[]{ -1f, 1f }) foreach (float z in new[]{ -1f, 1f }) s.Block(at + new Vector3(x, 0, z) * size * .45f, new Vector3(.022f, size * 1.2f, .022f), metal);
            s.Block(at + Vector3.down * size * .62f, new Vector3(size * 1.05f, .025f, size * 1.05f), metal);
            Matrix4x4 was = s.place;
            s.place = was * Matrix4x4.Translate(at + Vector3.up * size * .6f);
            s.Lathe(new[]{ V(size * .75f, 0f), V(size * .75f, .015f), V(.03f, size * .45f), V(.012f, size * .6f), V(0, size * .6f) }, 4, (t, a) => metal);
            s.place = was;
        }
        static void DrawWallLamp(Piece k)
        {
            Sculpt s = k.s; Stuff m = k.m;
            s.Block(new Vector3(0, .74f, -.475f), new Vector3(.12f, .24f, .03f), m.b);
            Rod(s, new Vector3(0, .8f, -.47f), new Vector3(0, .8f, -.2f), .016f, m.a, 6);
            var curl = new List<Vector3>();
            for (int i = 0; i <= 8; i++) { float a = i / 8f * Mathf.PI * 1.4f; curl.Add(new Vector3(0, .74f - Mathf.Sin(a) * .05f, -.44f + (1f - Mathf.Cos(a)) * .06f)); }
            s.Tube(curl.ToArray(), t => .01f, 6, t => m.a);
            Rod(s, new Vector3(0, .8f, -.2f), new Vector3(0, .74f, -.2f), .008f, m.a, 6);
            LampCage(s, new Vector3(0, .64f, -.2f), .14f, m.a);
        }
        static void DrawHangingLantern(Piece k)
        {
            Sculpt s = k.s; Stuff m = k.m;
            s.Block(new Vector3(0, .985f, 0), new Vector3(.14f, .03f, .14f), m.b);
            // A chain of little links down from the plate.
            Matrix4x4 was = s.place;
            for (int i = 0; i < 5; i++)
            {
                s.place = was * Matrix4x4.TRS(new Vector3(0, .95f - i * .055f, 0), Quaternion.Euler(0, i * 90f, 90f), Vector3.one);
                s.Lathe(new[]{ V(.022f, -.005f), V(.028f, 0f), V(.022f, .005f), V(.016f, 0f), V(.022f, -.005f) }, 8, (t, a) => m.a);
            }
            s.place = was;
            LampCage(s, new Vector3(0, .52f, 0), .18f, m.a);
            s.Blob(new Vector3(0, .39f, 0), Vector3.one * .025f, 6, 4, k.rng, d => m.a, 0f);
        }
        static void DrawFlag(Piece k)
        {
            Sculpt s = k.s;
            s.Pillow(new Vector3(0, .07f, 0), new Vector3(.3f, .11f, .3f), 4f, 10, 5, d => StoneA);
            s.Block(new Vector3(0, .68f, 0), new Vector3(.12f, 1.25f, .12f), Beam);
            s.Pillow(new Vector3(0, 1.32f, 0), new Vector3(.12f, .05f, .12f), 3f, 8, 4, d => Shade(Beam, 1.2f));
            // A sewn pennant gives a claimed spot a readable silhouette from the elevated camera.
            s.Facet(new Vector3(.05f, 1.17f, 0), new Vector3(.05f, .72f, 0), new Vector3(.53f, 1.04f, 0), TileA);
            s.Facet(new Vector3(-.05f, 1.17f, 0), new Vector3(-.53f, 1.04f, 0), new Vector3(-.05f, .72f, 0), TileB);
            s.Block(new Vector3(.25f, 1.04f, .005f), new Vector3(.035f, .035f, .08f), Straw);
        }
        static void DrawPlanter(Piece k)
        {
            Sculpt s = k.s; Stuff m = k.m;
            const float top = .38f, half = .41f;
            s.Block(new Vector3(0, top * .5f, 0), new Vector3(half * 2f - .04f, top, half * 2f - .04f), m.Wood ? PlankB : m.joint);
            FourSides(k, half, half, (w, d) => Facing(k, -w, w, 0f, top, d - .02f));
            if (m.id == "plank")
            {
                foreach (float x in new[]{ -half, half }) foreach (float z in new[]{ -half, half }) s.Block(new Vector3(x, top * .5f + .02f, z), new Vector3(.07f, top + .04f, .07f), Beam);
                FourSides(k, half, half, (w, d) => s.Block(new Vector3(0, top + .01f, d - .01f), new Vector3(w * 2f + .06f, .04f, .08f), Beam));
            }
            else FourSides(k, half, half, (w, d) => s.Block(new Vector3(0, top + .02f, d - .02f), new Vector3(w * 2f + .06f, .06f, .1f), m.id == "brick" ? PaleStone : PieceTone(k)));
            // Soil, and flowers in it.
            s.Pillow(new Vector3(0, top - .01f, 0), new Vector3(half - .06f, .04f, half - .06f), 3f, 10, 5, d => SoilTop);
            Color[] blooms = { Hex("E2553A", .2f), Hex("FFD95C", .2f), Hex("F58FAE", .2f), Hex("93B4F2", .2f), Hex("B9A3D6", .2f), Hex("FFFBEE", .2f) };
            for (int i = 0; i < 6; i++)
            {
                Vector3 at = new Vector3(k.Next(-.24f, .24f), top + .06f, k.Next(-.24f, .24f));
                s.Blob(at, new Vector3(.1f, .07f, .1f), 6, 4, k.rng, d => Color.Lerp(LeafDeep, LeafGreen, d.y * .5f + .5f), .2f);
            }
            for (int i = 0; i < 12; i++)
            {
                Vector3 at = new Vector3(k.Next(-.28f, .28f), top + k.Next(.1f, .17f), k.Next(-.28f, .28f));
                Color c = blooms[i % blooms.Length];
                s.Blob(at, Vector3.one * k.Next(.028f, .04f), 6, 4, k.rng, d => d.y > .2f ? c : Shade(c, .85f), .1f);
            }
        }
        static void DrawTrellis(Piece k)
        {
            Sculpt s = k.s;
            foreach (float x in new[]{ -.46f, .46f }) s.Block(new Vector3(x, .47f, 0), new Vector3(.07f, .94f, .07f), Beam);
            s.Block(new Vector3(0, .93f, 0), new Vector3(1f, .06f, .07f), Beam);
            s.Block(new Vector3(0, .06f, 0), new Vector3(1f, .05f, .06f), Beam);
            // Lattice slats both ways, cut to the frame.
            const float x0 = -.42f, x1 = .42f, y0 = .09f, y1 = .9f;
            foreach (float dir in new[]{ 1f, -1f })
                for (float c = -1.3f; c <= 1.3f; c += .2f)
                {
                    // The line y = dir * x + c, from where it enters the frame to where it leaves.
                    float lo = float.MinValue, hi = float.MaxValue;
                    lo = Mathf.Max(lo, x0); hi = Mathf.Min(hi, x1);
                    float ya = (y0 - c) / dir, yb = (y1 - c) / dir;
                    lo = Mathf.Max(lo, Mathf.Min(ya, yb)); hi = Mathf.Min(hi, Mathf.Max(ya, yb));
                    if (hi - lo < .05f) continue;
                    Strut(k, new Vector2(lo, dir * lo + c), new Vector2(hi, dir * hi + c), .026f, dir > 0f ? .012f : -.012f, .018f, Alternate(PlankA, PlankB, c));
                }
            // A climbing rose along it.
            var vine = new List<Vector3>();
            for (int i = 0; i <= 8; i++) vine.Add(new Vector3(-.38f + i * .09f + Mathf.Sin(i * 1.4f) * .05f, .06f + i * .1f, .04f));
            s.Tube(vine.ToArray(), t => .012f, 6, t => Hex("5A4A2E", .05f));
            for (int i = 0; i < 14; i++)
            {
                Vector3 at = vine[Mathf.Min(8, i * 8 / 14 + 1)] + new Vector3(k.Next(-.08f, .08f), k.Next(-.05f, .05f), k.Next(.0f, .03f));
                Color c = Color.Lerp(LeafDeep, LeafLight, k.Next(0f, 1f));
                s.Blob(at, new Vector3(.05f, .045f, .025f), 6, 4, k.rng, d => c, .15f);
                if (i % 3 == 0) s.Blob(at + new Vector3(0, .02f, .02f), Vector3.one * .026f, 6, 4, k.rng, d => Hex("F58FAE", .2f), .1f);
            }
        }
        static Color Alternate(Color a, Color b, float c) => Mathf.RoundToInt(c * 5f) % 2 == 0 ? a : Color.Lerp(a, b, .5f);
        static void DrawSignpost(Piece k)
        {
            Sculpt s = k.s;
            s.Block(new Vector3(0, .5f, 0), new Vector3(.1f, 1f, .1f), Beam);
            s.Pillow(new Vector3(0, 1.01f, 0), new Vector3(.07f, .03f, .07f), 3f, 8, 4, d => Beam);
            Prism(s, new[]{ V(-.3f, .72f), V(.2f, .72f), V(.3f, .78f), V(.2f, .84f), V(-.3f, .84f) }, .05f, .09f, PlankA);
            Prism(s, new[]{ V(-.2f, .54f), V(.3f, .54f), V(.3f, .66f), V(-.2f, .66f), V(-.3f, .6f) }, .05f, .09f, Color.Lerp(PlankA, PlankB, .6f));
            foreach (float y in new[]{ .78f, .6f }) s.Block(new Vector3(0, y, .095f), new Vector3(.03f, .03f, .01f), Iron);
        }

        /// <summary>A candle in a little brass dish, alight.</summary>
        static void Candle(Sculpt s, Vector3 at)
        {
            Matrix4x4 was = s.place;
            s.place = was * Matrix4x4.Translate(at);
            s.Lathe(new[]{ V(0, 0), V(.06f, 0), V(.065f, .015f), V(.05f, .02f), V(0, .02f) }, 10, (t, a) => Hex("C9A15A", .45f));
            s.Lathe(new[]{ V(0, .02f), V(.022f, .02f), V(.022f, .11f), V(.018f, .12f), V(0, .12f) }, 8, (t, a) => Hex("F2E8CF", .3f));
            s.Lathe(new[]{ V(0, .12f), V(.013f, .14f), V(.009f, .17f), V(0, .19f) }, 6, (t, a) => t < .5f ? FlameOrange : FlameCore);
            s.place = was;
        }
        /// <summary>Two logs crossed on embers, and flames licking up from them.</summary>
        static void Fire(Piece k, Vector3 at)
        {
            Sculpt s = k.s;
            KitLog(k, at + new Vector3(0, .05f, 0), .42f, .05f, 1, Quaternion.Euler(0, 20f, 90f));
            KitLog(k, at + new Vector3(0, .07f, .04f), .42f, .05f, 2, Quaternion.Euler(0, -25f, 90f));
            s.Blob(at + new Vector3(0, .02f, 0), new Vector3(.16f, .03f, .1f), 8, 4, k.rng, d => Ember, .2f);
            Matrix4x4 was = s.place;
            foreach (var (x, height) in new[]{ (-.07f, .22f), (.06f, .27f), (0f, .33f) })
            {
                s.place = was * Matrix4x4.Translate(at + new Vector3(x, .06f, .02f));
                s.Lathe(new[]{ V(0, 0), V(.07f, .02f), V(.06f, height * .4f), V(.03f, height * .75f), V(0, height) }, 6, (t, a) => t < .45f ? FlameOrange : FlameCore, .15f, k.seed + (int)(x * 100f));
            }
            s.place = was;
        }
    }
}
