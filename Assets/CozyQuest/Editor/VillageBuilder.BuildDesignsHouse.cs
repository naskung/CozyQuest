using System;
using System.Collections.Generic;
using UnityEngine;
using static CozyQuest.Editor.Sculpt;

namespace CozyQuest.Editor
{
    // The house in its parts (2026-09-28): everything the village's own buildings are made of, so a player can build their
    // like — the cottage's stone plinth under plaster, its shuttered windows with flower boxes, the door under a tiled
    // canopy, gables with bargeboards and a chimney through the roof; the workshop's board-and-batten walls and open
    // timber bay; the market's striped canvas; the footbridge, the well and the rest — and more besides, in the same
    // tabs as the first fifty-four. The roofs, the frame, the stairs, the fences and the lights are drawn in
    // VillageBuilder.BuildDesignsRoofs.cs; the landscape in VillageBuilder.BuildLandscape.cs.
    public static partial class VillageBuilder
    {
        static readonly Color ShutterPaint = Hex("6F8FA6", .14f), Brass = Hex("C9A15A", .45f), Weathered = Hex("9C9384", .06f);

        static List<Design> HouseDesigns()
        {
            Vector3[] Wedge(float rise) => new[]{ new Vector3(-.5f, 0, .5f), new Vector3(.5f, 0, .5f), new Vector3(.5f, 0, -.5f), new Vector3(-.5f, 0, -.5f), new Vector3(-.5f, rise, -.5f), new Vector3(.5f, rise, -.5f) };
            var gableHull = new[]{ new Vector3(-.5f, 0, -.45f), new Vector3(.5f, 0, -.45f), new Vector3(-.5f, 1f, -.45f), new Vector3(-.5f, 0, .45f), new Vector3(.5f, 0, .45f), new Vector3(-.5f, 1f, .45f) };
            var peakHull = new[]{ new Vector3(-.5f, 0, -.45f), new Vector3(.5f, 0, -.45f), new Vector3(0, .5f, -.45f), new Vector3(-.5f, 0, .45f), new Vector3(.5f, 0, .45f), new Vector3(0, .5f, .45f) };
            return new List<Design>
            {
                // ---- Floors
                new Design { id = "ceiling", tab = BuildCategory.Floors, shape = BlockShape.Boxes, boxes = new[]{ Box3(0, .93f, 0, 1f, .14f, 1f) }, stuff = WoodStuff, draw = DrawCeiling },
                new Design { id = "rug_floor", tab = BuildCategory.Floors, shape = BlockShape.Slab, stuff = new[]{ "plank", "stone", "cut_stone" }, extra = new[]{ (Items.Fibre, 2) }, draw = DrawRugFloor },
                new Design { id = "tiled_floor", tab = BuildCategory.Floors, shape = BlockShape.Slab, stuff = new[]{ "clay_tile", "cut_stone", "slate" }, faces = false, draw = DrawTiledFloor },
                new Design { id = "trapdoor", tab = BuildCategory.Floors, shape = BlockShape.Slab, stuff = WoodStuff, amount = 2, draw = DrawTrapdoor },
                new Design { id = "hearth", tab = BuildCategory.Floors, shape = BlockShape.Slab, stuff = MasonryStuff, amount = 2, faces = false, draw = DrawHearth },
                new Design { id = "low_platform", tab = BuildCategory.Floors, shape = BlockShape.Boxes, boxes = new[]{ Box3(0, .125f, 0, 1f, .25f, 1f) }, stuff = FloorStuff, faces = false, draw = DrawLowPlatform },
                // ---- Walls
                new Design { id = "plinth_wall", tab = BuildCategory.Walls, stuff = new[]{ "plaster", "plank", "log", "brick" }, amount = 2, extra = new[]{ (Items.Stone, 1) }, draw = DrawPlinthWall },
                new Design { id = "framed_wall", tab = BuildCategory.Walls, stuff = new[]{ "plaster", "brick" }, amount = 2, draw = DrawFramedWall },
                new Design { id = "quoin_wall", tab = BuildCategory.Walls, stuff = new[]{ "stone", "brick", "plaster" }, amount = 2, extra = new[]{ (Goods.Item("cut_stone"), 1) }, draw = DrawQuoinWall },
                new Design { id = "gable", tab = BuildCategory.Walls, shape = BlockShape.Wedge, hull = gableHull, stuff = WallStuff, draw = k => DrawGable(k, false) },
                new Design { id = "gable_peak", tab = BuildCategory.Walls, shape = BlockShape.Wedge, hull = peakHull, stuff = WallStuff, draw = k => DrawGable(k, true) },
                new Design { id = "batten_wall", tab = BuildCategory.Walls, stuff = new[]{ "plank" }, amount = 2, draw = DrawBattenWall },
                new Design { id = "log_corner", tab = BuildCategory.Walls, stuff = new[]{ "log" }, amount = 2, draw = DrawLogCorner },
                new Design { id = "tower_wall", tab = BuildCategory.Walls, shape = BlockShape.Boxes, boxes = new[]{ Box3(0, .5f, 0, .9f, 1f, .9f) }, stuff = new[]{ "stone", "brick", "plaster", "cut_stone" }, amount = 2, faces = false, draw = DrawTowerWall },
                new Design { id = "chimney_stack", tab = BuildCategory.Walls, shape = BlockShape.Boxes, boxes = new[]{ Box3(0, .5f, 0, .64f, 1f, .64f) }, stuff = MasonryStuff, amount = 2, faces = false, draw = DrawChimneyStack },
                new Design { id = "wainscot_wall", tab = BuildCategory.Walls, stuff = new[]{ "plaster" }, amount = 2, draw = DrawWainscotWall },
                new Design { id = "shelf_wall", tab = BuildCategory.Walls, stuff = new[]{ "plank", "plaster", "stone" }, amount = 2, extra = new[]{ (Items.Wood, 1) }, draw = DrawShelfWall },
                new Design { id = "battlement", tab = BuildCategory.Walls, shape = BlockShape.Boxes, stuff = new[]{ "stone", "brick", "cut_stone" }, amount = 2, draw = DrawBattlement,
                    boxes = new[]{ Box3(0, .3f, 0, 1f, .6f, .88f), Box3(-.29f, .78f, 0, .4f, .36f, .88f), Box3(.29f, .78f, 0, .4f, .36f, .88f) } },
                new Design { id = "ruined_wall", tab = BuildCategory.Walls, shape = BlockShape.Boxes, stuff = new[]{ "stone", "brick", "cut_stone" }, draw = DrawRuinedWall,
                    boxes = new[]{ Box3(-.25f, .42f, 0, .5f, .84f, .88f), Box3(.25f, .24f, 0, .5f, .48f, .88f) } },
                // ---- Windows and doors
                new Design { id = "cottage_window", tab = BuildCategory.Openings, stuff = WallStuff, amount = 2, extra = new[]{ (Items.Fibre, 1) }, front = true, draw = DrawCottageWindow },
                new Design { id = "lattice_window", tab = BuildCategory.Openings, stuff = new[]{ "plaster", "brick", "stone", "cut_stone" }, amount = 2, front = true, draw = DrawLatticeWindow },
                new Design { id = "chapel_window", tab = BuildCategory.Openings, stuff = new[]{ "stone", "brick", "cut_stone", "plaster" }, amount = 2, front = true, draw = DrawChapelWindow },
                new Design { id = "cross_window", tab = BuildCategory.Openings, stuff = new[]{ "cut_stone", "stone", "brick" }, amount = 2, front = true, draw = DrawCrossWindow },
                new Design { id = "high_window", tab = BuildCategory.Openings, stuff = new[]{ "plank", "log", "stone", "brick" }, amount = 2, front = true, draw = k => DrawWindow(k, Hole.Square(.2f, .6f, .88f), 2, 1) },
                new Design { id = "shop_window", tab = BuildCategory.Openings, stuff = new[]{ "plank", "plaster", "brick" }, amount = 2, front = true, draw = DrawShopWindow },
                new Design { id = "serving_hatch", tab = BuildCategory.Openings, stuff = new[]{ "plank", "log", "plaster", "stone" }, amount = 2, front = true, draw = DrawServingHatch },
                new Design { id = "canopy_door", tab = BuildCategory.Openings, shape = BlockShape.Door, height = 2, stuff = new[]{ "plaster", "brick", "stone", "plank" }, amount = 3, woodLeaf = true, front = true,
                    extra = new[]{ (Goods.Item("tile"), 1) }, draw = DrawCanopyDoor },
                new Design { id = "cottage_door", tab = BuildCategory.Openings, shape = BlockShape.Door, height = 2, stuff = new[]{ "plaster", "brick", "stone", "plank" }, amount = 3, woodLeaf = true, front = true, draw = DrawCottageDoor },
                new Design { id = "glazed_door", tab = BuildCategory.Openings, shape = BlockShape.Door, height = 2, stuff = new[]{ "plank", "brick", "plaster" }, amount = 3, woodLeaf = true, front = true,
                    draw = k => { DrawDoor(k, false, false, false); PanelLeaf(k, k.m.leaf, 1.9f, true); } },
                new Design { id = "barn_door", tab = BuildCategory.Openings, shape = BlockShape.Door, height = 2, stuff = new[]{ "plank", "log", "stone" }, amount = 3, woodLeaf = true, front = true,
                    draw = k => { DrawDoor(k, false, false, false); BarnLeaf(k); } },
                new Design { id = "transom_door", tab = BuildCategory.Openings, shape = BlockShape.Door, height = 2, stuff = new[]{ "brick", "plaster", "cut_stone" }, amount = 3, woodLeaf = true, front = true, draw = DrawTransomDoor },
                new Design { id = "cellar_door", tab = BuildCategory.Openings, shape = BlockShape.Wedge, hull = Wedge(.45f), stuff = new[]{ "plank" }, amount = 2, draw = DrawCellarDoor },
                // ---- Roofs
                new Design { id = "roof_end_left", tab = BuildCategory.Roofs, shape = BlockShape.Wedge, stuff = RoofStuff, amount = 3, draw = k => DrawRoofEnd(k, -1f) },
                new Design { id = "roof_end_right", tab = BuildCategory.Roofs, shape = BlockShape.Wedge, stuff = RoofStuff, amount = 3, draw = k => DrawRoofEnd(k, 1f) },
                new Design { id = "mossy_roof", tab = BuildCategory.Roofs, shape = BlockShape.Wedge, stuff = RoofStuff, amount = 3, extra = new[]{ (Items.Fibre, 1) }, draw = DrawMossyRoof },
                new Design { id = "curved_roof", tab = BuildCategory.Roofs, shape = BlockShape.Wedge, stuff = RoofStuff, amount = 3, draw = DrawCurvedRoof },
                new Design { id = "steep_roof", tab = BuildCategory.Roofs, shape = BlockShape.Wedge, height = 2, hull = Wedge(2f), stuff = RoofStuff, amount = 4, draw = DrawSteepRoof },
                new Design { id = "steep_ridge", tab = BuildCategory.Roofs, shape = BlockShape.Ridge, stuff = RoofStuff, amount = 3, draw = DrawSteepRidge,
                    hull = new[]{ new Vector3(-.5f, 0, .5f), new Vector3(.5f, 0, .5f), new Vector3(.5f, 0, -.5f), new Vector3(-.5f, 0, -.5f), new Vector3(-.5f, 1f, 0), new Vector3(.5f, 1f, 0) } },
                new Design { id = "pyramid_roof", tab = BuildCategory.Roofs, shape = BlockShape.Wedge, stuff = RoofStuff, amount = 3, faces = false, draw = DrawPyramidRoof,
                    hull = new[]{ new Vector3(-.5f, 0, .5f), new Vector3(.5f, 0, .5f), new Vector3(.5f, 0, -.5f), new Vector3(-.5f, 0, -.5f), new Vector3(0, .85f, 0) } },
                new Design { id = "hip_end", tab = BuildCategory.Roofs, shape = BlockShape.Ridge, stuff = RoofStuff, amount = 3, draw = DrawHipEnd,
                    hull = new[]{ new Vector3(-.5f, 0, .5f), new Vector3(.5f, 0, .5f), new Vector3(.5f, 0, -.5f), new Vector3(-.5f, 0, -.5f), new Vector3(-.5f, .5f, 0), new Vector3(0, .5f, 0) } },
                new Design { id = "door_canopy", tab = BuildCategory.Roofs, shape = BlockShape.Boxes, boxes = new[]{ Box3(0, .86f, -.05f, 1f, .28f, .9f) }, stuff = RoofStuff, amount = 2, draw = DrawDoorCanopy },
                new Design { id = "porch_roof", tab = BuildCategory.Roofs, shape = BlockShape.Boxes, stuff = CanvasRoofStuff, amount = 3, extra = new[]{ (Items.Wood, 1) }, draw = DrawPorchRoof,
                    boxes = new[]{ Box3(-.44f, .35f, .44f, .1f, .7f, .1f), Box3(.44f, .35f, .44f, .1f, .7f, .1f), Box3(0, .9f, 0, 1f, .2f, 1f) } },
                new Design { id = "skylight", tab = BuildCategory.Roofs, shape = BlockShape.Wedge, stuff = new[]{ "clay_tile", "shingle", "slate" }, amount = 3, draw = DrawSkylight },
                new Design { id = "flat_roof", tab = BuildCategory.Roofs, shape = BlockShape.Slab, stuff = new[]{ "clay_tile", "shingle", "slate" }, amount = 2, draw = DrawFlatRoof },
                new Design { id = "gable_roof", tab = BuildCategory.Roofs, shape = BlockShape.Wedge, stuff = RoofStuff, amount = 3, draw = DrawGableRoof,
                    hull = new[]{ new Vector3(-.5f, 0, .5f), new Vector3(.5f, 0, .5f), new Vector3(.5f, 0, -.5f), new Vector3(-.5f, 0, -.5f), new Vector3(0, .8f, .5f), new Vector3(0, .8f, -.5f) } },
                new Design { id = "chimney_roof", tab = BuildCategory.Roofs, shape = BlockShape.Boxes, stuff = RoofStuff, amount = 3, extra = new[]{ (Items.Stone, 2) }, draw = DrawChimneyRoof,
                    boxes = new[]{ Box3(0, .25f, 0, 1f, .5f, 1f), Box3(.15f, .72f, -.12f, .38f, 1.44f, .38f) } },
                new Design { id = "stall_canopy", tab = BuildCategory.Roofs, shape = BlockShape.Boxes, stuff = new[]{ "canvas" }, amount = 3, extra = new[]{ (Items.Wood, 2) }, draw = DrawStallCanopy,
                    boxes = new[]{ Box3(-.44f, .47f, -.44f, .08f, .94f, .08f), Box3(.44f, .47f, -.44f, .08f, .94f, .08f), Box3(-.44f, .47f, .44f, .08f, .94f, .08f), Box3(.44f, .47f, .44f, .08f, .94f, .08f), Box3(0, 1.05f, 0, 1f, .22f, 1f) } },
                // ---- Frame
                new Design { id = "truss", tab = BuildCategory.Frame, shape = BlockShape.Boxes, boxes = new[]{ Box3(0, .07f, 0, 1f, .14f, .16f), Box3(0, .5f, 0, .14f, .9f, .16f) }, stuff = WoodStuff, amount = 2, draw = DrawTruss },
                new Design { id = "frame_bay", tab = BuildCategory.Frame, shape = BlockShape.Boxes, height = 2, stuff = WoodStuff, amount = 3, draw = DrawFrameBay,
                    boxes = new[]{ Box3(-.44f, 1f, 0, .14f, 2f, .16f), Box3(.44f, 1f, 0, .14f, 2f, .16f), Box3(0, 1.92f, 0, 1f, .16f, .18f) } },
                new Design { id = "wall_frame", tab = BuildCategory.Frame, shape = BlockShape.Boxes, stuff = new[]{ "plank" }, draw = DrawWallFrame,
                    boxes = new[]{ Box3(-.46f, .5f, 0, .08f, 1f, .12f), Box3(.46f, .5f, 0, .08f, 1f, .12f), Box3(0, .04f, 0, 1f, .08f, .12f), Box3(0, .96f, 0, 1f, .08f, .12f) } },
                new Design { id = "sill_beam", tab = BuildCategory.Frame, shape = BlockShape.Boxes, boxes = new[]{ Box3(0, .07f, 0, 1f, .14f, .26f) }, stuff = new[]{ "plank", "log", "cut_stone" }, draw = DrawSillBeam },
                new Design { id = "bracket_post", tab = BuildCategory.Frame, shape = BlockShape.Post, stuff = WoodStuff, draw = DrawBracketPost },
                new Design { id = "pier", tab = BuildCategory.Frame, shape = BlockShape.Boxes, boxes = new[]{ Box3(0, .5f, 0, .8f, 1f, .8f) }, stuff = new[]{ "stone", "cut_stone", "brick" }, amount = 2, faces = false, draw = DrawPier },
                new Design { id = "pile", tab = BuildCategory.Frame, shape = BlockShape.Post, stuff = new[]{ "log" }, faces = false, draw = DrawPile },
                new Design { id = "rafters", tab = BuildCategory.Frame, shape = BlockShape.Boxes, boxes = new[]{ Box3(0, .5f, 0, 1f, .12f, .12f) }, stuff = WoodStuff, draw = DrawRafters },
                new Design { id = "timber_arch", tab = BuildCategory.Frame, shape = BlockShape.Boxes, stuff = new[]{ "plank", "cut_stone", "brick" }, amount = 2, draw = DrawTimberArch,
                    boxes = new[]{ Box3(-.43f, .45f, 0, .14f, .9f, .2f), Box3(.43f, .45f, 0, .14f, .9f, .2f), Box3(0, .93f, 0, 1f, .14f, .2f) } },
                // ---- Stairs
                new Design { id = "railed_stairs", tab = BuildCategory.Stairs, shape = BlockShape.Stairs, stuff = FloorStuff, amount = 3, draw = DrawRailedStairs },
                new Design { id = "walled_stairs", tab = BuildCategory.Stairs, shape = BlockShape.Stairs, stuff = MasonryStuff, amount = 3, draw = DrawWalledStairs },
                new Design { id = "round_steps", tab = BuildCategory.Stairs, shape = BlockShape.Boxes, stuff = MasonryStuff, amount = 2, draw = DrawRoundSteps,
                    boxes = new[]{ Box3(0, .0625f, 0, 1f, .125f, 1f), Box3(0, .1875f, -.22f, .72f, .125f, .56f) } },
                new Design { id = "porch_step", tab = BuildCategory.Stairs, shape = BlockShape.Boxes, boxes = new[]{ Box3(0, .09f, -.2f, 1f, .18f, .6f) }, stuff = new[]{ "stone", "cut_stone", "brick", "plank" }, draw = DrawPorchStep },
                new Design { id = "rough_steps", tab = BuildCategory.Stairs, shape = BlockShape.Stairs, stuff = new[]{ "stone" }, amount = 2, draw = DrawRoughSteps },
                new Design { id = "log_steps", tab = BuildCategory.Stairs, shape = BlockShape.Stairs, stuff = new[]{ "log" }, amount = 2, draw = DrawLogSteps },
                // ---- Fences
                new Design { id = "fence_corner", tab = BuildCategory.Fences, shape = BlockShape.Boxes, stuff = WoodStuff, draw = DrawFenceCorner,
                    boxes = new[]{ Box3(-.25f, .45f, 0, .5f, .9f, .16f), Box3(0, .45f, -.25f, .16f, .9f, .5f) } },
                new Design { id = "board_fence", tab = BuildCategory.Fences, shape = BlockShape.Fence, stuff = new[]{ "plank" }, amount = 2, draw = DrawBoardFence },
                new Design { id = "rope_fence", tab = BuildCategory.Fences, shape = BlockShape.Fence, stuff = new[]{ "log" }, only = new[]{ (Items.Wood, 1), (Items.Fibre, 1) }, draw = DrawRopeFence },
                new Design { id = "garden_edging", tab = BuildCategory.Fences, shape = BlockShape.Boxes, boxes = new[]{ Box3(0, .08f, 0, 1f, .16f, .14f) }, stuff = new[]{ "plank", "brick", "stone" }, draw = DrawGardenEdging },
                new Design { id = "balustrade", tab = BuildCategory.Fences, shape = BlockShape.Fence, stuff = new[]{ "cut_stone", "plank" }, amount = 2, draw = DrawBalustrade },
                new Design { id = "gate_pier", tab = BuildCategory.Fences, shape = BlockShape.Boxes, boxes = new[]{ Box3(0, .55f, 0, .44f, 1.1f, .44f) }, stuff = MasonryStuff, amount = 2, faces = false, draw = DrawGatePier },
                new Design { id = "picket_gate", tab = BuildCategory.Fences, shape = BlockShape.Gate, stuff = new[]{ "plank" }, amount = 2, front = true, draw = DrawPicketGate },
                new Design { id = "stile", tab = BuildCategory.Fences, shape = BlockShape.Boxes, stuff = WoodStuff, amount = 2, draw = DrawStile,
                    boxes = new[]{ Box3(0, .45f, 0, 1f, .9f, .16f), Box3(0, .15f, 0, .5f, .3f, .64f) } },
                new Design { id = "zigzag_fence", tab = BuildCategory.Fences, shape = BlockShape.Fence, stuff = new[]{ "log" }, amount = 2, draw = DrawZigzagFence },
                new Design { id = "palisade", tab = BuildCategory.Fences, shape = BlockShape.Boxes, boxes = new[]{ Box3(0, .7f, 0, 1f, 1.4f, .3f) }, stuff = new[]{ "log" }, amount = 2, draw = DrawPalisade },
                new Design { id = "field_wall", tab = BuildCategory.Fences, shape = BlockShape.Boxes, boxes = new[]{ Box3(0, .4f, 0, 1f, .8f, .5f) }, stuff = new[]{ "stone" }, amount = 2, draw = DrawFieldWall },
                // ---- Lights and more
                new Design { id = "lamp_post", tab = BuildCategory.Fixtures, shape = BlockShape.Boxes, height = 2, boxes = new[]{ Box3(0, 1f, 0, .24f, 2f, .24f) }, stuff = new[]{ "plank", "iron" }, amount = 2,
                    extra = new[]{ (Items.Fibre, 1) }, glow = new Vector3(0, 1.52f, .36f), draw = DrawLampPost },
                new Design { id = "hanging_sign", tab = BuildCategory.Fixtures, shape = BlockShape.Boxes, boxes = new[]{ Box3(0, .72f, -.25f, .12f, .5f, .5f) }, stuff = new[]{ "iron", "plank" }, draw = DrawHangingSign },
                new Design { id = "bunting", tab = BuildCategory.Fixtures, shape = BlockShape.Boxes, boxes = new[]{ Box3(0, .86f, 0, 1f, .2f, .06f) }, stuff = new[]{ "canvas" }, draw = DrawBunting },
                new Design { id = "flower_box", tab = BuildCategory.Fixtures, shape = BlockShape.Boxes, boxes = new[]{ Box3(0, .2f, -.38f, .9f, .26f, .24f) }, stuff = new[]{ "plank", "stone", "brick" }, extra = new[]{ (Items.Fibre, 1) }, draw = DrawFlowerBox },
                new Design { id = "hay_bale", tab = BuildCategory.Fixtures, shape = BlockShape.Boxes, boxes = new[]{ Box3(0, .25f, 0, .92f, .5f, .56f) }, stuff = new[]{ "thatch" }, amount = 2, draw = DrawHayBale },
                new Design { id = "chopping_block", tab = BuildCategory.Fixtures, shape = BlockShape.Boxes, boxes = new[]{ Box3(0, .2f, 0, .46f, .4f, .46f) }, stuff = new[]{ "log" }, draw = DrawChoppingBlock },
                new Design { id = "well", tab = BuildCategory.Fixtures, shape = BlockShape.Boxes, height = 2, stuff = new[]{ "stone", "brick" }, amount = 3, extra = new[]{ (Items.Wood, 2) }, draw = DrawWell,
                    boxes = new[]{ Box3(0, .36f, 0, .92f, .72f, .92f), Box3(-.4f, 1.1f, 0, .1f, 1.2f, .1f), Box3(.4f, 1.1f, 0, .1f, 1.2f, .1f) } },
            };
        }

        // ---- Floors
        static void DrawCeiling(Piece k)
        {
            Sculpt s = k.s;
            // Boards on joists, seen from the room below; their top is the next floor up.
            s.Block(new Vector3(0, .945f, 0), new Vector3(.99f, .05f, .99f), k.m.Wood ? Shade(PlankB, .92f) : k.m.joint);
            FloorTop(k, -.5f, .5f, -.5f, .5f, .97f);
            foreach (float x in new[]{ -.25f, .25f })
            {
                if (k.m.id == "log") KitLog(k, new Vector3(x, .86f, 0), 1f, .065f, x > 0 ? 1 : 2, Quaternion.Euler(90f, 0, 0));
                else s.Block(new Vector3(x, .87f, 0), new Vector3(.11f, .12f, 1f), Beam);
            }
        }
        static void DrawRugFloor(Piece k)
        {
            DrawFloor(k);
            Sculpt s = k.s; float y = BuildWorld.SlabTop - .002f;
            Color border = Hex("E8D4A8", .03f), field = Hex("B5543C", .04f), accent = ShutterPaint;
            // A woven rug: a pale border, a red field, a blue diamond in the middle, a band near each end and the fringes.
            Raised(s, new Vector3(0, y, 0), Vector3.right, Vector3.back, .4f, .3f, .014f, .01f, border);
            Raised(s, new Vector3(0, y + .01f, 0), Vector3.right, Vector3.back, .34f, .24f, .008f, .006f, field);
            Face4(s, new Vector3(-.16f, y + .02f, 0), new Vector3(0, y + .02f, .1f), new Vector3(.16f, y + .02f, 0), new Vector3(0, y + .02f, -.1f), accent, Vector3.up);
            foreach (float x in new[]{ -.26f, .26f }) Raised(s, new Vector3(x, y + .016f, 0), Vector3.right, Vector3.back, .025f, .2f, .005f, .003f, border);
            foreach (float x in new[]{ -.43f, .43f })
                for (int i = 0; i < 8; i++) s.Block(new Vector3(x, y + .006f, -.21f + i * .06f), new Vector3(.05f, .012f, .02f), border);
        }
        static void DrawTiledFloor(Piece k)
        {
            Sculpt s = k.s; Stuff m = k.m;
            float top = BuildWorld.SlabTop - .025f;
            s.Block(new Vector3(0, top * .5f, 0), new Vector3(.99f, top, .99f), m.id == "slate" ? Hex("4A4F57", .1f) : Hex("CFC5B0", .03f));
            // Sixteen small tiles: terracotta or slate in their tones, or pale stone chequered with slate.
            for (int i = 0; i < 4; i++)
                for (int j = 0; j < 4; j++)
                {
                    Color c = m.id == "cut_stone" ? (((i + j) & 1) == 0 ? PieceTone(k) : Hex("5F6770", .3f)) : PieceTone(k);
                    Raised(s, new Vector3(-.375f + i * .25f, top, -.375f + j * .25f), Vector3.right, Vector3.back, .118f, .118f, .024f, .014f, c);
                }
        }
        static void DrawTrapdoor(Piece k)
        {
            DrawFloor(k);
            Sculpt s = k.s; float y = BuildWorld.SlabTop;
            // A hatch of three boards in a frame, on strap hinges, with a ring to lift it by.
            FourSides(k, .3f, .3f, (w, d) => s.Block(new Vector3(0, y + .01f, d), new Vector3(w * 2f + .07f, .025f, .06f), Shade(Beam, 1.05f)));
            for (int i = 0; i < 3; i++) Raised(s, new Vector3(-.2f + i * .2f, y + .004f, 0), Vector3.right, Vector3.back, .095f, .27f, .018f, .012f, i % 2 == 0 ? Shade(PlankA, .95f) : PlankB);
            foreach (float z in new[]{ -.17f, .17f }) s.Block(new Vector3(-.12f, y + .026f, z), new Vector3(.3f, .014f, .04f), Iron);
            Matrix4x4 was = s.place;
            s.place = was * Matrix4x4.Translate(new Vector3(.2f, y + .028f, 0));
            s.Lathe(new[]{ V(.035f, -.006f), V(.042f, 0f), V(.035f, .006f), V(.028f, 0f), V(.035f, -.006f) }, 10, (t, a) => Iron);
            s.place = was;
        }
        static void DrawHearth(Piece k)
        {
            // A hearthstone: the floor's own paving with a kerb of pale stone round it, ash, and a log or two at the back.
            DrawFloor(k);
            Sculpt s = k.s; float y = BuildWorld.SlabTop;
            Color kerb = k.m.id == "cut_stone" ? k.m.b : PaleStone;
            FourSides(k, .5f, .5f, (w, d) => s.Block(new Vector3(0, y + .02f, d - .05f), new Vector3(w * 2f - .02f, .06f, .09f), kerb));
            s.Blob(new Vector3(.05f, y + .005f, -.12f), new Vector3(.2f, .014f, .12f), 8, 4, k.rng, d => Hex("8A837A", .02f), .2f);
            KitLog(k, new Vector3(-.12f, y + .045f, -.3f), .42f, .04f, 1, Quaternion.Euler(0, 12f, 90f));
            KitLog(k, new Vector3(.1f, y + .045f, -.36f), .38f, .04f, 2, Quaternion.Euler(0, -8f, 90f));
        }
        static void DrawLowPlatform(Piece k)
        {
            const float top = .22f;
            k.s.Block(new Vector3(0, top * .5f, 0), new Vector3(.98f, top, .98f), k.m.Wood ? Beam : k.m.joint);
            FourSides(k, .5f, .5f, (w, d) => Facing(k, -w, w, 0f, top, k.m.id == "log" ? d : d - .02f));
            FloorTop(k, -.5f, .5f, -.5f, .5f, top);
        }

        // ---- Walls
        /// <summary>The cottage's wall: a course of fieldstone for a plinth, a little proud, and the wall laid on it (on a
        /// sill beam when it is timber or plaster, over a drip course of pale stone when it is brick).</summary>
        static void DrawPlinthWall(Piece k)
        {
            const float plinth = .25f;
            Piece stone = k.In("stone");
            float half = CoreHalf(k) + .04f;
            k.s.Block(new Vector3(0, plinth * .5f, 0), new Vector3(1f, plinth, half * 2f), stone.m.joint);
            Both(stone, back => Facing(stone, -.5f, .5f, 0f, plinth, half + .01f));
            WallEnds(stone, 0f, plinth, half);
            WallPart(k, -.5f, .5f, plinth, 1f, 1f);
            WallEnds(k, plinth, 1f);
            float face = FacePlane(k, CoreHalf(k));
            if (k.m.id != "log")
                Both(k, back => k.s.Block(new Vector3(0, plinth + .04f, face + .02f), new Vector3(1f, .08f, .05f), k.m.id == "brick" ? PaleStone : k.m.id == "plaster" ? k.m.trim : Beam));
        }
        static void DrawFramedWall(Piece k)
        {
            WallPart(k, -.5f, .5f, 0f, 1f, 1f);
            WallEnds(k, 0f, 1f);
            float z = FacePlane(k, CoreHalf(k)) + .025f;
            Color t = k.m.id == "brick" ? Hex("5A4130", .1f) : k.m.trim;
            // Close studding: upright timbers a fifth of a cell apart and a rail across the middle.
            Both(k, back =>
            {
                if (k.m.id == "brick")
                {
                    foreach (float x in new[]{ -.455f, .455f }) k.s.Block(new Vector3(x, .5f, z), new Vector3(.09f, 1f, .045f), t);
                    foreach (float y in new[]{ .045f, .955f }) k.s.Block(new Vector3(0, y, z), new Vector3(1f, .09f, .045f), t);
                }
                foreach (float x in new[]{ -.2f, 0f, .2f }) k.s.Block(new Vector3(x, .5f, z), new Vector3(.07f, .84f, .04f), t);
                k.s.Block(new Vector3(0, .52f, z + .004f), new Vector3(.92f, .07f, .045f), Shade(t, 1.05f));
            });
        }
        static void DrawQuoinWall(Piece k)
        {
            WallPart(k, -.5f, .5f, 0f, 1f, 1f);
            WallEnds(k, 0f, 1f);
            Sculpt s = k.s;
            float half = CoreHalf(k), face = FacePlane(k, half) + .012f;
            // Dressed corner stones at both ends, long and short by turns, on both faces and round the ends.
            Color Q(int r) => Shade(Hex("D0C8B6", .12f), r % 2 == 0 ? 1f : .94f);
            Both(k, back =>
            {
                for (int r = 0; r < 4; r++)
                    foreach (float side in new[]{ -1f, 1f })
                    {
                        float w = (r + (side > 0 ? 1 : 0)) % 2 == 0 ? .3f : .18f;
                        Raised(s, new Vector3(side * (.5f - w * .5f), r * .25f + .125f, face), Vector3.right, Vector3.up, w * .5f - .006f, .119f, .03f, .022f, Q(r));
                    }
            });
            Matrix4x4 was = s.place;
            foreach (float turn in new[]{ 90f, -90f })
            {
                s.place = was * Matrix4x4.Rotate(Quaternion.Euler(0, turn, 0));
                for (int r = 0; r < 4; r++) Raised(s, new Vector3(0, r * .25f + .125f, .5f + .012f), Vector3.right, Vector3.up, half + .01f, .119f, .03f, .022f, Q(r + 1));
            }
            s.place = was;
        }

        /// <summary>A face of a gable under its slope: boards and plaster cut to the slope's line, courses of logs, stone
        /// or brick stepping up under it (the coping hides the steps).</summary>
        static void GableFace(Piece k, float z, Func<float, float> top)
        {
            Sculpt s = k.s; Stuff m = k.m;
            switch (m.id)
            {
                case "plank":
                    for (int i = 0; i < 5; i++)
                    {
                        float a = -.5f + i * .2f + .003f, b = -.5f + (i + 1) * .2f - .003f;
                        if (top(a) < .03f && top(b) < .03f) continue;
                        Color c = i % 2 == 0 ? Shade(m.a, k.Next(.96f, 1.03f)) : Color.Lerp(m.a, m.b, k.Next(.45f, .8f));
                        Prism(s, new[]{ V(a, 0f), V(b, 0f), V(b, Mathf.Max(top(b) - .004f, .006f)), V(a, Mathf.Max(top(a) - .004f, .006f)) }, z, z + .026f, c);
                    }
                    break;
                case "plaster":
                    for (int i = 0; i < 8; i++)
                    {
                        float a = -.5f + i * .125f, b = a + .125f;
                        if (top(a) < .02f && top(b) < .02f) continue;
                        Prism(s, new[]{ V(a, 0f), V(b, 0f), V(b, Mathf.Max(top(b), .006f)), V(a, Mathf.Max(top(a), .006f)) }, z, z + .014f, Shade(PieceTone(k), k.Next(.98f, 1.02f)));
                    }
                    break;
                default: Facing(k, -.5f, .5f, 0f, 1f, z, top); break;
            }
        }
        /// <summary>A gable: the triangle of wall under a slope (high at the left) or, for the peak, under a ridge. With its
        /// tall side turned to the ridge it fills a house's end up to the roof; a bargeboard or a stone coping runs along
        /// its slope.</summary>
        static void DrawGable(Piece k, bool peak)
        {
            Sculpt s = k.s; Stuff m = k.m;
            float half = CoreHalf(k);
            Func<float, float> top = peak ? (x => .5f - Mathf.Abs(x)) : (Func<float, float>)(x => .5f - x);
            Prism(s, peak ? new[]{ V(-.5f, 0), V(.5f, 0), V(0, .5f) } : new[]{ V(-.5f, 0), V(.5f, 0), V(-.5f, 1f) }, -half, half, m.joint);
            float face = FacePlane(k, half);
            Both(k, back => GableFace(k, face, back ? (x => top(-x)) : top));
            if (!peak && m.id != "log")
            {
                Matrix4x4 was = s.place;
                s.place = was * Matrix4x4.Rotate(Quaternion.Euler(0, -90f, 0));
                Facing(k, -half, half, 0f, 1f, .5f);
                s.place = was;
            }
            // Its sloping top, the wall's whole depth: a stone coping on masonry; on the others a capping in the wall's own
            // tone with a bargeboard along each face, so it reads as a gable's edge and not as a roof.
            Color cap = m.Masonry ? (m.id == "cut_stone" ? m.b : PaleStone) : m.id == "plaster" ? m.a : m.id == "plank" ? PlankB : Color.Lerp(m.a, m.b, .5f);
            Color edge = m.id == "plaster" ? m.trim : Beam;
            float depth = half * 2f + (m.id == "log" ? .26f : .12f);
            void Coping(Vector2 from, Vector2 to)
            {
                Vector2 d = (to - from).normalized, n = new Vector2(-d.y, d.x);
                if (n.y < 0f) n = -n;
                Vector2 a = from + n * .035f, b = to + n * .035f;
                var turn = Quaternion.Euler(0, 0, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
                var mid = new Vector3((a.x + b.x) * .5f, (a.y + b.y) * .5f, 0);
                s.Block(mid, new Vector3((b - a).magnitude + .02f, m.Masonry ? .1f : .06f, depth), turn, cap);
                if (m.Masonry) return;
                foreach (float side in new[]{ -1f, 1f })
                    s.Block(mid + new Vector3(n.x, n.y, 0) * .012f + Vector3.forward * side * (depth * .5f - .03f), new Vector3((b - a).magnitude + .04f, .1f, .06f), turn, edge);
            }
            if (peak) { Coping(V(-.52f, -.02f), V(0, .5f)); Coping(V(0, .5f), V(.52f, -.02f)); }
            else Coping(V(-.5f, 1f), V(.52f, -.02f));
        }
        /// <summary>The workshop's wall: wide weathered boards with a batten over every joint.</summary>
        static void DrawBattenWall(Piece k)
        {
            Sculpt s = k.s; const float half = .4f, face = half + .01f;
            s.Block(new Vector3(0, .5f, 0), new Vector3(1f, 1f, half * 2f), Beam);
            Color board = Hex("A88458", .08f), board2 = Hex("9C7A52", .08f), batten = Hex("7E5A3A", .1f);
            Both(k, back =>
            {
                for (int i = 0; i < 4; i++)
                    Raised(s, new Vector3(-.375f + i * .25f, .5f, face), Vector3.right, Vector3.up, .122f, .495f, .016f, .012f, Shade(i % 2 == 0 ? board : board2, k.Next(.96f, 1.04f)));
                for (int i = 0; i < 5; i++)
                    Raised(s, new Vector3(Mathf.Clamp(-.5f + i * .25f, -.475f, .475f), .5f, face + .016f), Vector3.right, Vector3.up, .025f, .495f, .02f, .01f, batten);
                foreach (float y in new[]{ .05f, .95f }) s.Block(new Vector3(0, y, face + .04f), new Vector3(1f, .08f, .03f), batten);
            });
            Matrix4x4 was = s.place;
            foreach (float turn in new[]{ 90f, -90f })
            {
                s.place = was * Matrix4x4.Rotate(Quaternion.Euler(0, turn, 0));
                Raised(s, new Vector3(0, .5f, .5f), Vector3.right, Vector3.up, half, .495f, .016f, .012f, board2);
            }
            s.place = was;
        }
        /// <summary>Where two log walls meet (the one to the left and the one in front): the logs of both faces of each run on
        /// through the corner, crossing the other's, notched, and their ends stand out past it.</summary>
        static void DrawLogCorner(Piece k)
        {
            k.s.Block(new Vector3(0, .5f, 0), new Vector3(.74f, 1f, .74f), Chink);
            for (int r = 0; r < 4; r++)
            {
                float y = .125f + r * .25f;
                foreach (float side in new[]{ -.37f, .37f })
                {
                    KitLog(k, new Vector3(.08f, y, side), 1.16f, .13f, r + (side > 0 ? 0 : 7));
                    KitLog(k, new Vector3(side, y + .012f, .08f), 1.16f, .13f, r + (side > 0 ? 3 : 11), Quaternion.Euler(90f, 0, 0));
                }
            }
        }
        /// <summary>A round tower's wall, a cell across: courses of stone, brick or dressed stone round it, or lime plaster
        /// between timber bands. The turret roof sits on it.</summary>
        static void DrawTowerWall(Piece k)
        {
            Sculpt s = k.s; Stuff m = k.m;
            const float r = .44f;
            s.Lathe(new[]{ V(0, 0), V(r, 0), V(r, 1f), V(0, 1f) }, 10, (t, a) => m.joint);
            Matrix4x4 was = s.place;
            if (m.id == "plaster")
            {
                int seed = k.seed % 13;
                s.Lathe(new[]{ V(0, .003f), V(r + .02f, .003f), V(r + .02f, .997f), V(0, .997f) }, 10, (t, a) => Shade(m.a, .97f + .06f * Mathf.PerlinNoise(a * 2f + seed, t * 4f)));
                foreach (float y in new[]{ .05f, .95f })
                {
                    s.place = was * Matrix4x4.Translate(new Vector3(0, y - .04f, 0));
                    s.Lathe(new[]{ V(0, 0), V(r + .045f, 0), V(r + .045f, .08f), V(0, .08f) }, 10, (t, a) => m.trim);
                }
                s.place = was;
                return;
            }
            float course = m.id == "brick" ? .1f : .25f;
            int count = m.id == "brick" ? 10 : m.id == "cut_stone" ? 7 : 8;
            for (int row = 0; row * course < .999f; row++)
            {
                float y = row * course + course * .5f, offset = (row & 1) * .5f + (m.id == "stone" ? k.Next(0f, .4f) : 0f);
                for (int i = 0; i < count; i++)
                {
                    float angle = (i + offset) / count * Mathf.PI * 2f, width = 2f * Mathf.PI * r / count;
                    var outward = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle));
                    s.place = was * Matrix4x4.TRS(outward * (r - .01f) + Vector3.up * y, Quaternion.LookRotation(outward), Vector3.one);
                    Color c = PieceTone(k);
                    if (m.id == "stone")
                        s.Pillow(Vector3.zero, new Vector3(width * .5f - .012f, course * .5f - .016f, .05f), 4f, 8, 4, d => d.y > .4f ? Shade(c, 1.07f) : d.y < -.5f ? Shade(c, .86f) : c);
                    else Raised(s, Vector3.zero, Vector3.right, Vector3.up, width * .5f - .008f, course * .5f - .008f, m.id == "brick" ? .022f : .03f, m.id == "brick" ? .018f : .026f, c);
                }
            }
            s.place = was;
        }
        /// <summary>A chimney's shaft with no cap, to stack under a chimney.</summary>
        static void DrawChimneyStack(Piece k)
        {
            k.s.Block(new Vector3(0, .5f, 0), new Vector3(.62f, 1f, .62f), k.m.joint);
            FourSides(k, .31f, .31f, (w, d) => Facing(k, -w, w, 0f, 1f, d + .01f));
        }
        /// <summary>A room's wall: plaster above, oak panelling to the dado rail below, both sides.</summary>
        static void DrawWainscotWall(Piece k)
        {
            Sculpt s = k.s;
            const float dado = .42f;
            WallPart(k, -.5f, .5f, dado, 1f, 1f);
            WallEnds(k, 0f, 1f);
            float half = CoreHalf(k), face = FacePlane(k, half);
            s.Block(new Vector3(0, dado * .5f, 0), new Vector3(1f, dado, half * 2f), Beam);
            Color frame = Hex("7E5A3A", .12f), panel = Hex("A0703F", .12f);
            Both(k, back =>
            {
                Raised(s, new Vector3(0, dado * .5f, face), Vector3.right, Vector3.up, .5f, dado * .5f, .018f, .01f, frame);
                foreach (float x in new[]{ -.24f, .24f }) Raised(s, new Vector3(x, dado * .5f + .01f, face + .018f), Vector3.right, Vector3.up, .19f, dado * .5f - .07f, .014f, .012f, Shade(panel, k.Next(.96f, 1.04f)));
                s.Block(new Vector3(0, dado + .01f, face + .025f), new Vector3(1f, .045f, .05f), frame);
                s.Block(new Vector3(0, .04f, face + .02f), new Vector3(1f, .08f, .04f), Shade(frame, .85f));
            });
        }
        /// <summary>The workshop's shelves: two boards on iron brackets on the front of a wall, with jars and crocks on them.</summary>
        static void DrawShelfWall(Piece k)
        {
            WallPart(k, -.5f, .5f, 0f, 1f, 1f);
            WallEnds(k, 0f, 1f);
            Sculpt s = k.s; float z = CasePlane(k) + .01f;
            foreach (float y in new[]{ .42f, .74f })
            {
                s.Block(new Vector3(0, y, z + .08f), new Vector3(.92f, .035f, .16f), PlankA);
                foreach (float x in new[]{ -.36f, .36f })
                {
                    s.Block(new Vector3(x, y - .07f, z + .01f), new Vector3(.025f, .12f, .02f), Iron);
                    s.Block(new Vector3(x, y - .06f, z + .06f), new Vector3(.022f, .022f, .13f), Quaternion.Euler(-35f, 0, 0), Iron);
                }
            }
            Color[] jars = { Hex("D9A441", .5f), Hex("7FA88A", .6f), ClayPot, Hex("E8E0D0", .2f), Hex("8FA6C4", .6f) };
            Matrix4x4 was = s.place;
            int n = 0;
            foreach (float y in new[]{ .44f, .76f })
                for (float x = -.36f; x < .38f; x += k.Next(.13f, .19f))
                {
                    Color c = jars[n++ % jars.Length]; float h = k.Next(.08f, .14f), r = k.Next(.035f, .05f);
                    s.place = was * Matrix4x4.Translate(new Vector3(x, y, z + .08f + k.Next(-.02f, .02f)));
                    s.Lathe(new[]{ V(0, 0), V(r, 0), V(r * 1.05f, h * .7f), V(r * .6f, h * .9f), V(r * .65f, h), V(0, h) }, 8, (t, a) => t > .8f ? Shade(c, .7f) : c);
                }
            s.place = was;
        }
        static void DrawBattlement(Piece k)
        {
            Sculpt s = k.s; Stuff m = k.m;
            const float low = .6f;
            WallPart(k, -.5f, .5f, 0f, low, 1f);
            WallEnds(k, 0f, low);
            float half = CoreHalf(k);
            Color cap = m.id == "brick" ? PaleStone : m.b;
            // Two merlons with the gap between them, each capped.
            Matrix4x4 was = s.place;
            foreach (float x in new[]{ -.29f, .29f })
            {
                s.place = was * Matrix4x4.Translate(new Vector3(x, 0, 0));
                s.Block(new Vector3(0, (low + .95f) * .5f, 0), new Vector3(.4f, .95f - low, half * 2f), m.joint);
                FourSides(k, .2f, half, (w, d) => Facing(k, -w, w, low, .95f, d + .01f));
                s.Block(new Vector3(0, .975f, 0), new Vector3(.46f, .05f, half * 2f + .08f), cap);
            }
            s.place = was;
            s.Block(new Vector3(0, low + .025f, 0), new Vector3(.22f, .05f, half * 2f + .08f), cap);
        }
        static void DrawRuinedWall(Piece k)
        {
            Sculpt s = k.s; Stuff m = k.m;
            float half = CoreHalf(k);
            // A broken top, high at one end and crumbling away to the other.
            Vector2[] edge = { V(-.5f, .9f), V(-.3f, .84f), V(-.12f, .66f), V(.05f, .56f), V(.22f, .5f), V(.36f, .4f), V(.5f, .34f) };
            float Top(float x)
            {
                for (int i = 0; i < edge.Length - 1; i++)
                    if (x <= edge[i + 1].x) return Mathf.Lerp(edge[i].y, edge[i + 1].y, Mathf.InverseLerp(edge[i].x, edge[i + 1].x, x));
                return edge[edge.Length - 1].y;
            }
            var outline = new List<Vector2> { V(-.5f, 0), V(.5f, 0) };
            for (int i = edge.Length - 1; i >= 0; i--) outline.Add(edge[i]);
            Prism(s, outline, -half, half, m.joint);
            float face = FacePlane(k, half);
            Both(k, back => Facing(k, -.5f, .5f, 0f, 1f, face, back ? (Func<float, float>)(x => Top(-x) - .02f) : x => Top(x) - .02f));
            Matrix4x4 was = s.place;
            s.place = was * Matrix4x4.Rotate(Quaternion.Euler(0, -90f, 0));
            Facing(k, -half, half, 0f, .88f, .5f);
            s.place = was;
            // Stones fallen at its foot, and grass on the broken top.
            for (int i = 0; i < 4; i++)
            {
                Color c = PieceTone(k);
                s.Pillow(new Vector3(k.Next(-.05f, .42f), .05f, (i % 2 == 0 ? 1f : -1f) * (half + .02f)), new Vector3(k.Next(.06f, .1f), .05f, .05f), 3f, 8, 4, d => d.y > .3f ? Shade(c, 1.05f) : c);
            }
            // Loose stones along the broken top, so its core is not a smooth slope.
            for (int i = 0; i < 9; i++)
                foreach (float z in new[]{ -.24f, .2f })
                {
                    float x = -.46f + i * .115f + k.Next(-.02f, .02f);
                    Color c = PieceTone(k);
                    s.Pillow(new Vector3(x, Top(x) - .01f, z + k.Next(-.04f, .04f)), new Vector3(k.Next(.05f, .07f), k.Next(.035f, .05f), k.Next(.12f, .17f)), 3f, 8, 4, d => d.y > .3f ? Shade(c, 1.05f) : c);
                }
            for (int i = 0; i < 7; i++)
            {
                float x = -.45f + i * .15f + k.Next(-.03f, .03f);
                Color g = Color.Lerp(LeafDeep, LeafLight, k.Next(0f, 1f));
                s.Blob(new Vector3(x, Top(x) + .03f, k.Next(-.12f, .12f)), new Vector3(k.Next(.05f, .08f), .035f, k.Next(.08f, .14f)), 6, 4, k.rng, d => d.y > .2f ? Shade(g, 1.08f) : g, .2f);
            }
        }

        // ---- Windows and doors
        /// <summary>The cottage's window: blue shutters, and a box of flowers on the sill.</summary>
        static void DrawCottageWindow(Piece k)
        {
            var h = Hole.Square(.24f, .3f, .8f);
            DrawWindow(k, h, 2, 2, box: true);
            Shutters(k, h, CasePlane(k), ShutterPaint);
        }
        /// <summary>Leaded lights: thin cames crossing the glass on the diagonal.</summary>
        static void DrawLatticeWindow(Piece k)
        {
            var h = Hole.Square(.22f, .3f, .84f);
            DrawWindow(k, h, 2, 1);
            Color lead = Hex("4A4F57", .4f);
            foreach (float z in new[]{ -.014f, .014f })
                foreach (float dir in new[]{ 1f, -1f })
                    for (float c = h.y0 - h.x + .09f; c < h.y1 + h.x; c += .09f)
                    {
                        // The line y = dir * x + c, from where it enters the glass to where it leaves.
                        float lo = -h.x, hi = h.x, ya = (h.y0 - c) / dir, yb = (h.y1 - c) / dir;
                        lo = Mathf.Max(lo, Mathf.Min(ya, yb)); hi = Mathf.Min(hi, Mathf.Max(ya, yb));
                        if (hi - lo < .03f) continue;
                        Strut(k, V(lo, dir * lo + c), V(hi, dir * hi + c), .012f, z, .006f, lead);
                    }
        }
        /// <summary>A tall round-headed window of two lights under a little round one.</summary>
        static void DrawChapelWindow(Piece k)
        {
            var h = Hole.Arched(.2f, .16f, .6f);
            DrawWindow(k, h, 1, 1);
            Color frame = k.m.id == "brick" ? CreamPaint : k.m.id == "plaster" ? k.m.trim : Beam;
            k.s.Block(new Vector3(0, (h.y0 + h.spring) * .5f, 0), new Vector3(.03f, h.spring - h.y0, .06f), frame);
            var ring = new List<Vector3>();
            for (int i = 0; i <= 12; i++) { float a = i * Mathf.PI / 6f; ring.Add(new Vector3(Mathf.Cos(a) * .075f, h.spring + .095f + Mathf.Sin(a) * .075f, 0)); }
            k.s.Tube(ring.ToArray(), t => .015f, 6, t => frame, false);
        }
        /// <summary>A stone-mullioned window: a cross of dressed stone the depth of the wall.</summary>
        static void DrawCrossWindow(Piece k)
        {
            var h = Hole.Square(.3f, .24f, .86f);
            DrawWindow(k, h, 1, 1);
            Color stone = k.m.id == "cut_stone" ? k.m.b : PaleStone;
            float depth = CoreHalf(k) * 2f + .02f;
            k.s.Block(new Vector3(0, (h.y0 + h.y1) * .5f, 0), new Vector3(.07f, h.y1 - h.y0, depth), stone);
            k.s.Block(new Vector3(0, .62f, 0), new Vector3(h.x * 2f, .07f, depth), stone);
        }
        /// <summary>A shop's front window: many panes, painted pilasters and fascia, and a deep ledge for the wares.</summary>
        static void DrawShopWindow(Piece k)
        {
            var h = Hole.Square(.4f, .26f, .84f);
            HoleWall(k, h, 1f);
            WallEnds(k, 0f, 1f);
            float face = CasePlane(k);
            Both(k, back => Casing(k, h, face, !back));
            Glazing(k, h, 4, 2);
            Color paint = k.m.id == "brick" ? ShutterPaint : k.m.id == "plaster" ? Hex("5E7F6A", .14f) : Hex("8E4A3C", .12f);
            foreach (float x in new[]{ -.465f, .465f }) Raised(k.s, new Vector3(x, .5f, face + .03f), Vector3.right, Vector3.up, .035f, .5f, .03f, .02f, paint);
            Raised(k.s, new Vector3(0, .93f, face + .03f), Vector3.right, Vector3.up, .5f, .06f, .035f, .02f, paint);
            Raised(k.s, new Vector3(0, .93f, face + .065f), Vector3.right, Vector3.up, .3f, .03f, .01f, .008f, CreamPaint);
            k.s.Block(new Vector3(0, h.y0 - .03f, CoreHalf(k) + .06f), new Vector3(h.x * 2f + .12f, .05f, .16f), paint);
        }
        /// <summary>A hatch to sell through: a counter through the wall, and a shutter hinged at the head, propped open.</summary>
        static void DrawServingHatch(Piece k)
        {
            var h = Hole.Square(.36f, .36f, .84f);
            HoleWall(k, h, 1f);
            WallEnds(k, 0f, 1f);
            float face = CasePlane(k);
            Both(k, back => Casing(k, h, face, false));
            Sculpt s = k.s;
            s.Block(new Vector3(0, h.y0 - .02f, .06f), new Vector3(h.x * 2f + .16f, .05f, CoreHalf(k) * 2f + .3f), PlankA);
            foreach (float x in new[]{ -.3f, .3f }) s.Block(new Vector3(x, h.y0 - .12f, face + .07f), new Vector3(.04f, .04f, .2f), Quaternion.Euler(-40f, 0, 0), Beam);
            // The shutter: three boards on two ledges, tilted up and out, and a stick propping it at each side.
            const float length = .44f, lift = 25f;
            var hinge = new Vector3(0, h.y1 + .02f, face + .03f);
            var along = new Vector3(0, Mathf.Sin(lift * Mathf.Deg2Rad), Mathf.Cos(lift * Mathf.Deg2Rad));
            for (int i = 0; i < 3; i++)
                s.Block(hinge + along * (length * .5f) + Vector3.right * (-.26f + i * .26f), new Vector3(.255f, .03f, length), Quaternion.Euler(-lift, 0, 0), i % 2 == 0 ? PlankA : PlankB);
            foreach (float t in new[]{ .2f, .8f }) s.Block(hinge + along * (length * t) + new Vector3(0, -.025f, 0), new Vector3(.78f, .03f, .06f), Quaternion.Euler(-lift, 0, 0), Beam);
            foreach (float x in new[]{ -.34f, .34f }) Rod(s, new Vector3(x, h.y0 + .01f, .5f), hinge + along * (length - .04f) + new Vector3(x, -.03f, 0), .014f, Beam);
        }
        static void DrawCanopyDoor(Piece k)
        {
            DrawDoor(k, false, false, true);
            // A small hood of clay tiles over the door on two curved brackets.
            Sculpt s = k.s; float face = CasePlane(k) + .02f;
            Piece tile = k.In("clay_tile");
            RoofRows(tile, new Vector3(-.5f, 1.82f, face + .42f), new Vector3(.5f, 1.82f, face + .42f), new Vector3(-.5f, 1.99f, face), new Vector3(.5f, 1.99f, face), 2);
            Face4(s, new Vector3(-.5f, 1.8f, face + .42f), new Vector3(-.5f, 1.97f, face), new Vector3(.5f, 1.97f, face), new Vector3(.5f, 1.8f, face + .42f), Shade(Beam, .8f), Vector3.down);
            foreach (float x in new[]{ -.5f, .5f }) Face3(s, new Vector3(x, 1.8f, face + .42f), new Vector3(x, 1.98f, face), new Vector3(x, 1.8f, face), Beam, new Vector3(x, 0, 0));
            s.Block(new Vector3(0, 1.79f, face + .4f), new Vector3(1f, .04f, .04f), Shade(Beam, 1.1f));
            foreach (float x in new[]{ -.44f, .44f })
            {
                var curve = new List<Vector3>();
                for (int i = 0; i <= 6; i++) { float t = i / 6f; curve.Add(new Vector3(x, 1.48f + t * .3f + Mathf.Sin(t * Mathf.PI) * .03f, face + .01f + (1f - Mathf.Cos(t * Mathf.PI * .5f)) * .37f)); }
                s.Tube(curve.ToArray(), t => .028f, 6, t => Beam);
            }
        }
        /// <summary>The cottage's front door: boards painted blue, a small light high in it and a brass knocker.</summary>
        static void DrawCottageDoor(Piece k)
        {
            DrawDoor(k, false, false, false);
            DoorLeaf(k, false, false, ShutterPaint);
            Sculpt s = k.Leaf;
            foreach (float side in new[]{ -1f, 1f })
            {
                float z = side * .037f;
                s.Block(new Vector3(.4f, 1.74f, z), new Vector3(.3f, .19f, .008f), Glass);
                foreach (float y in new[]{ 1.635f, 1.845f }) s.Block(new Vector3(.4f, y, z + side * .006f), new Vector3(.34f, .03f, .014f), CreamPaint);
                foreach (float x in new[]{ .235f, .4f, .565f }) s.Block(new Vector3(x, 1.74f, z + side * .006f), new Vector3(x == .4f ? .02f : .03f, .22f, .014f), CreamPaint);
            }
            Matrix4x4 was = s.place;
            s.place = was * Matrix4x4.TRS(new Vector3(.4f, 1.3f, .06f), Quaternion.Euler(90, 0, 0), Vector3.one);
            s.Lathe(new[]{ V(.04f, -.007f), V(.048f, 0f), V(.04f, .007f), V(.032f, 0f), V(.04f, -.007f) }, 10, (t, a) => Brass);
            s.place = was;
            s.Blob(new Vector3(.4f, 1.35f, .055f), new Vector3(.025f, .02f, .015f), 6, 4, k.rng, d => Brass, 0f);
        }
        /// <summary>A framed door: stiles and rails, a fielded panel below, glass (or a second panel) above; brass knob.</summary>
        static void PanelLeaf(Piece k, Color paint, float top, bool glazed)
        {
            Sculpt s = k.Leaf;
            Color frame = paint, panel = Shade(paint, .9f);
            const float t = .07f;
            s.Block(new Vector3(.05f, top * .5f, 0), new Vector3(.1f, top, t), frame);
            s.Block(new Vector3(.75f, top * .5f, 0), new Vector3(.1f, top, t), frame);
            s.Block(new Vector3(.4f, .08f, 0), new Vector3(.6f, .16f, t), frame);
            s.Block(new Vector3(.4f, .93f, 0), new Vector3(.6f, .1f, t), frame);
            s.Block(new Vector3(.4f, top - .05f, 0), new Vector3(.6f, .1f, t), frame);
            s.Block(new Vector3(.4f, .52f, 0), new Vector3(.6f, .72f, .03f), panel);
            foreach (float side in new[]{ -1f, 1f })
                Raised(s, new Vector3(.4f, .52f, side * .015f), side > 0 ? Vector3.right : Vector3.left, Vector3.up, .22f, .28f, .014f, .03f, Shade(paint, 1.04f));
            float y0 = .98f, y1 = top - .1f;
            if (glazed)
            {
                s.Block(new Vector3(.4f, (y0 + y1) * .5f, 0), new Vector3(.6f, y1 - y0, .012f), Glass);
                s.Block(new Vector3(.4f, (y0 + y1) * .5f, 0), new Vector3(.03f, y1 - y0, .04f), frame);
                foreach (float f in new[]{ 1f / 3f, 2f / 3f }) s.Block(new Vector3(.4f, Mathf.Lerp(y0, y1, f), 0), new Vector3(.6f, .03f, .04f), frame);
            }
            else if (y1 - y0 > .1f)
            {
                s.Block(new Vector3(.4f, (y0 + y1) * .5f, 0), new Vector3(.6f, y1 - y0, .03f), panel);
                foreach (float side in new[]{ -1f, 1f })
                    Raised(s, new Vector3(.4f, (y0 + y1) * .5f, side * .015f), side > 0 ? Vector3.right : Vector3.left, Vector3.up, .22f, (y1 - y0) * .5f - .06f, .014f, .03f, Shade(paint, 1.04f));
            }
            foreach (float side in new[]{ -1f, 1f })
            {
                s.Blob(new Vector3(.7f, .95f, side * .055f), Vector3.one * .025f, 6, 4, k.rng, d => Brass, 0f);
                foreach (float y in new[]{ .25f, top - .25f }) s.Block(new Vector3(.03f, y, side * .036f), new Vector3(.05f, .1f, .01f), Iron);
            }
        }
        /// <summary>A barn door: red boards, a cream frame and a cross in each half, strap hinges and a handle.</summary>
        static void BarnLeaf(Piece k)
        {
            Sculpt s = k.Leaf;
            Color red = Hex("9E4A3A", .08f), red2 = Hex("8E4234", .08f), brace = CreamPaint;
            for (int i = 0; i < 4; i++) Prism(s, new[]{ V(i * .2f + .003f, .01f), V((i + 1) * .2f - .003f, .01f), V((i + 1) * .2f - .003f, 1.9f), V(i * .2f + .003f, 1.9f) }, -.035f, .035f, i % 2 == 0 ? red : red2);
            foreach (float side in new[]{ -1f, 1f })
            {
                float z = side * .05f;
                foreach (float y in new[]{ .06f, .95f, 1.84f }) s.Block(new Vector3(.4f, y, z), new Vector3(.8f, .1f, .03f), brace);
                foreach (float x in new[]{ .05f, .75f }) s.Block(new Vector3(x, .95f, z), new Vector3(.1f, 1.9f, .03f), brace);
                foreach (var (y0, y1) in new[]{ (.11f, .9f), (1f, 1.79f) })
                    foreach (float slope in new[]{ 1f, -1f })
                    {
                        float angle = Mathf.Atan2((y1 - y0) * slope, .6f) * Mathf.Rad2Deg, length = new Vector2(.6f, y1 - y0).magnitude;
                        s.Block(new Vector3(.4f, (y0 + y1) * .5f, z), new Vector3(length, .07f, .026f), Quaternion.Euler(0, 0, angle), brace);
                    }
                foreach (float y in new[]{ .3f, 1.6f }) s.Block(new Vector3(.18f, y, z + side * .02f), new Vector3(.34f, .045f, .012f), Iron);
                s.Block(new Vector3(.66f, 1f, z + side * .03f), new Vector3(.03f, .2f, .02f), Iron);
            }
        }
        /// <summary>A panelled door under a fanlight: glass with radiating bars over a transom.</summary>
        static void DrawTransomDoor(Piece k)
        {
            DrawDoor(k, false, false, false);
            PanelLeaf(k, k.m.leaf, 1.5f, false);
            Sculpt s = k.s;
            Color frame = k.m.id == "brick" ? CreamPaint : k.m.id == "plaster" ? k.m.trim : Beam;
            // The fanlight sits at the front of the opening, where it is seen from above.
            float z = CoreHalf(k) - .08f;
            s.Block(new Vector3(0, 1.53f, 0), new Vector3(.8f, .06f, CoreHalf(k) * 2f), frame);
            Pane(s, new[]{ V(-.4f, 1.56f), V(.4f, 1.56f), V(.4f, 1.86f), V(-.4f, 1.86f) }, z, .006f, Glass);
            foreach (float x in new[]{ -.34f, -.17f, 0f, .17f, .34f }) Strut(k, V(0, 1.57f), V(x, 1.85f), .018f, z + .01f, .03f, frame);
            Matrix4x4 was = s.place;
            s.place = was * Matrix4x4.TRS(new Vector3(0, 1.56f, z + .01f), Quaternion.Euler(90, 0, 0), Vector3.one);
            s.Lathe(new[]{ V(0, -.02f), V(.07f, -.02f), V(.07f, .02f), V(0, .02f) }, 10, (t, a) => frame);
            s.place = was;
        }
        /// <summary>A cellar's doors lying on a slope against the wall behind: two leaves in a frame, with straps and handles.</summary>
        static void DrawCellarDoor(Piece k)
        {
            Sculpt s = k.s;
            const float high = .45f;
            Color stone = Hex("A09C92", .14f);
            foreach (float x in new[]{ -.5f, .5f }) Face3(s, new Vector3(x, 0, .5f), new Vector3(x, high, -.5f), new Vector3(x, 0, -.5f), stone, new Vector3(x, 0, 0));
            Face4(s, new Vector3(-.5f, 0, -.5f), new Vector3(-.5f, high, -.5f), new Vector3(.5f, high, -.5f), new Vector3(.5f, 0, -.5f), Shade(stone, .9f), Vector3.back);
            float angle = Mathf.Atan2(high, 1f) * Mathf.Rad2Deg, length = new Vector2(1f, high).magnitude;
            Matrix4x4 was = s.place;
            s.place = was * Matrix4x4.TRS(new Vector3(0, high * .5f, 0), Quaternion.Euler(angle, 0, 0), Vector3.one);
            // Here y is out of the slope and z runs down it.
            s.Block(new Vector3(0, -.03f, 0), new Vector3(1f, .06f, length), Shade(stone, .95f));
            foreach (float x in new[]{ -.47f, .47f }) s.Block(new Vector3(x, .02f, 0), new Vector3(.06f, .06f, length), Beam);
            s.Block(new Vector3(0, .02f, -length * .5f + .03f), new Vector3(1f, .06f, .06f), Beam);
            for (int i = 0; i < 6; i++)
                Raised(s, new Vector3(-.375f + i * .15f + (i >= 3 ? .01f : -.01f), 0, .03f), Vector3.right, Vector3.back, .072f, length * .5f - .06f, .03f, .015f, i % 2 == 0 ? PlankA : PlankB);
            foreach (float z in new[]{ -.25f, .3f })
                foreach (float x in new[]{ -.2f, .2f }) s.Block(new Vector3(x, .036f, z), new Vector3(.34f, .012f, .05f), Iron);
            foreach (float x in new[]{ -.06f, .06f })
            {
                s.place = was * Matrix4x4.TRS(new Vector3(0, high * .5f, 0), Quaternion.Euler(angle, 0, 0), Vector3.one) * Matrix4x4.Translate(new Vector3(x, .045f, .1f));
                s.Lathe(new[]{ V(.03f, -.005f), V(.036f, 0f), V(.03f, .005f), V(.024f, 0f), V(.03f, -.005f) }, 8, (t, a) => Iron);
            }
            s.place = was;
        }
    }
}
