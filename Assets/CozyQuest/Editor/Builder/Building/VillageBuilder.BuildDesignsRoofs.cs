using System.Collections.Generic;
using UnityEngine;
using static CozyQuest.Editor.Sculpt;

namespace CozyQuest.Editor
{
    // The house's parts, continued (2026-09-28): roofs, the frame, stairs, fences and the lights and odds and ends. The
    // list of them is in VillageBuilder.BuildDesignsHouse.cs.
    public static partial class VillageBuilder
    {
        /// <summary>A scalloped hem of striped canvas hanging from an edge: tongues in the canvas's two colours by turns.</summary>
        static void Valance(Piece k, Vector3 from, Vector3 to, Vector3 outward)
        {
            Sculpt s = k.s; Stuff m = StuffOf("canvas");
            int tongues = Mathf.Max(3, Mathf.RoundToInt((to - from).magnitude / .125f));
            Vector3 drop = Vector3.down * .05f, behind = -outward.normalized * .004f;
            for (int i = 0; i < tongues; i++)
            {
                Vector3 a = Vector3.Lerp(from, to, i / (float)tongues), b = Vector3.Lerp(from, to, (i + 1f) / tongues);
                Vector3 tip = (a + b) * .5f + Vector3.down * .1f;
                Color c = i % 2 == 0 ? m.a : m.b;
                Face4(s, a, b, b + drop, a + drop, c, outward);
                Face3(s, a + drop, b + drop, tip, c, outward);
                Face4(s, a + behind, b + behind, b + drop + behind, a + drop + behind, Shade(c, .88f), -outward);
                Face3(s, a + drop + behind, b + drop + behind, tip + behind, Shade(c, .88f), -outward);
            }
        }
        /// <summary>The underside of a slope, in the timber under the roof.</summary>
        static void Underside(Piece k, Vector3 a, Vector3 b, Vector3 c, Vector3 d) => Face4(k.s, a, b, c, d, Shade(Beam, .8f), Vector3.down);

        // ---- Roofs
        /// <summary>A slope at the open end of a roof: a bargeboard down its side under the tiles' edge, a pendant at the eave.</summary>
        static void DrawRoofEnd(Piece k, float side)
        {
            DrawRoof(k);
            Sculpt s = k.s; float x = side * .52f;
            Color board = Shade(Beam, 1.08f);
            s.Block(new Vector3(x, .465f, -.035f), new Vector3(.05f, .15f, 1.5f), Quaternion.Euler(45f, 0, 0), board);
            s.Blob(new Vector3(x, -.05f, .5f), new Vector3(.03f, .06f, .03f), 6, 4, k.rng, d => board, 0f);
        }
        static void DrawMossyRoof(Piece k)
        {
            DrawRoof(k);
            Sculpt s = k.s; Matrix4x4 was = s.place;
            // Moss where the rain sits, low down: soft cushions lying on the slope.
            Vector3 normal = new Vector3(0, 1f, 1f).normalized;
            for (int i = 0; i < 7; i++)
            {
                float t = k.Next(.02f, .45f), x = k.Next(-.4f, .4f);
                s.place = was * Matrix4x4.TRS(new Vector3(x, t, .5f - t) + normal * .07f, Quaternion.Euler(45f, 0, 0), Vector3.one);
                Color c = Color.Lerp(Hex("4A7434", .04f), Hex("7E9A3E", .04f), k.Next(0f, 1f));
                s.Blob(Vector3.zero, new Vector3(k.Next(.07f, .13f), .025f, k.Next(.05f, .1f)), 8, 4, k.rng, d => d.y > .3f ? Shade(c, 1.1f) : c, .25f);
            }
            s.place = was;
        }
        /// <summary>A bellcast slope: steep near the top, flaring out gently at the eave.</summary>
        static void DrawCurvedRoof(Piece k)
        {
            Sculpt s = k.s;
            Vector2[] line = { V(.5f, 0f), V(.2f, .17f), V(-.12f, .46f), V(-.5f, 1f) };   // (z, y), eave to top
            for (int i = 0; i < line.Length - 1; i++)
                RoofRows(k, new Vector3(-.5f, line[i].y, line[i].x), new Vector3(.5f, line[i].y, line[i].x), new Vector3(-.5f, line[i + 1].y, line[i + 1].x), new Vector3(.5f, line[i + 1].y, line[i + 1].x), 2);
            foreach (float x in new[]{ -.5f, .5f })
                for (int i = 0; i < line.Length - 1; i++)
                    Face3(s, new Vector3(x, 0, -.5f), new Vector3(x, line[i].y, line[i].x), new Vector3(x, line[i + 1].y, line[i + 1].x), Beam, new Vector3(x, 0, 0));
            Face4(s, new Vector3(-.5f, 0, -.5f), new Vector3(-.5f, 1f, -.5f), new Vector3(.5f, 1f, -.5f), new Vector3(.5f, 0, -.5f), Shade(Beam, .9f), Vector3.back);
            Underside(k, new Vector3(-.5f, .002f, .5f), new Vector3(-.5f, .002f, -.5f), new Vector3(.5f, .002f, -.5f), new Vector3(.5f, .002f, .5f));
            s.Block(new Vector3(0, .03f, .47f), new Vector3(1f, .05f, .04f), Shade(Beam, 1.1f));
        }
        static void DrawSteepRoof(Piece k)
        {
            RoofRows(k, new Vector3(-.5f, 0, .5f), new Vector3(.5f, 0, .5f), new Vector3(-.5f, 2f, -.5f), new Vector3(.5f, 2f, -.5f), 9);
            RoofShell(k, 2f);
        }
        static void DrawSteepRidge(Piece k)
        {
            Sculpt s = k.s;
            RoofRows(k, new Vector3(-.5f, 0, .5f), new Vector3(.5f, 0, .5f), new Vector3(-.5f, 1f, 0), new Vector3(.5f, 1f, 0), 5);
            RoofRows(k, new Vector3(.5f, 0, -.5f), new Vector3(-.5f, 0, -.5f), new Vector3(.5f, 1f, 0), new Vector3(-.5f, 1f, 0), 5);
            foreach (float x in new[]{ -.5f, .5f }) Face3(s, new Vector3(x, 0, .5f), new Vector3(x, 1f, 0), new Vector3(x, 0, -.5f), Beam, new Vector3(x, 0, 0));
            Underside(k, new Vector3(-.5f, .002f, .5f), new Vector3(-.5f, .002f, -.5f), new Vector3(.5f, .002f, -.5f), new Vector3(.5f, .002f, .5f));
            RidgeLine(k, new Vector3(-.5f, 1f, 0), new Vector3(.5f, 1f, 0));
        }
        /// <summary>Four slopes up to a point, hips between them and a finial on top: a roof for a tower or a well house.</summary>
        static void DrawPyramidRoof(Piece k)
        {
            Sculpt s = k.s; var apex = new Vector3(0, .85f, 0);
            Vector3[] c = { new Vector3(-.5f, 0, .5f), new Vector3(.5f, 0, .5f), new Vector3(.5f, 0, -.5f), new Vector3(-.5f, 0, -.5f) };
            for (int i = 0; i < 4; i++) RoofRows(k, c[i], c[(i + 1) % 4], apex, apex, 4);
            Underside(k, new Vector3(-.5f, .002f, .5f), new Vector3(-.5f, .002f, -.5f), new Vector3(.5f, .002f, -.5f), new Vector3(.5f, .002f, .5f));
            for (int i = 0; i < 4; i++) RidgeLine(k, c[i], apex);
            Finial(k, apex - new Vector3(0, .03f, 0));
        }
        static void Finial(Piece k, Vector3 at)
        {
            Sculpt s = k.s; Matrix4x4 was = s.place;
            s.place = was * Matrix4x4.Translate(at);
            s.Lathe(new[]{ V(0, 0), V(.045f, .02f), V(.03f, .08f), V(.05f, .12f), V(0, .2f) }, 8, (t, a) => k.m.id == "slate" || k.m.id == "clay_tile" ? Iron : Beam);
            s.place = was;
        }
        /// <summary>Where a ridge coming in from the left ends in a hip: a third slope falls from its end to the eave on the right.</summary>
        static void DrawHipEnd(Piece k)
        {
            Sculpt s = k.s; Vector3 end = new Vector3(0, .5f, 0), far = new Vector3(-.5f, .5f, 0);
            RoofRows(k, new Vector3(-.5f, 0, .5f), new Vector3(.5f, 0, .5f), far, end, 3);
            RoofRows(k, new Vector3(.5f, 0, -.5f), new Vector3(-.5f, 0, -.5f), end, far, 3);
            RoofRows(k, new Vector3(.5f, 0, .5f), new Vector3(.5f, 0, -.5f), end, end, 3);
            Face3(s, new Vector3(-.5f, 0, .5f), new Vector3(-.5f, .5f, 0), new Vector3(-.5f, 0, -.5f), Beam, Vector3.left);
            Underside(k, new Vector3(-.5f, .002f, .5f), new Vector3(-.5f, .002f, -.5f), new Vector3(.5f, .002f, -.5f), new Vector3(.5f, .002f, .5f));
            RidgeLine(k, far, end);
            RidgeLine(k, end, new Vector3(.5f, 0, .5f));
            RidgeLine(k, end, new Vector3(.5f, 0, -.5f));
        }
        /// <summary>A small gabled hood standing out from the wall behind it on two brackets, over a door.</summary>
        static void DrawDoorCanopy(Piece k)
        {
            Sculpt s = k.s;
            const float eave = .74f, ridge = 1f, front = .42f, back = -.5f;
            RoofRows(k, new Vector3(-.52f, eave, front), new Vector3(-.52f, eave, back), new Vector3(0, ridge, front), new Vector3(0, ridge, back), 3);
            RoofRows(k, new Vector3(.52f, eave, back), new Vector3(.52f, eave, front), new Vector3(0, ridge, back), new Vector3(0, ridge, front), 3);
            RidgeLine(k, new Vector3(0, ridge, front + .02f), new Vector3(0, ridge, back));
            Prism(s, new[]{ V(-.5f, eave), V(.5f, eave), V(0, ridge - .02f) }, front - .03f, front, Shade(Beam, 1.05f));
            foreach (float side in new[]{ -1f, 1f })
            {
                Strut(k, V(side * .54f, eave - .03f), V(0, ridge + .01f), .07f, front + .015f, .035f, Shade(Beam, 1.15f));
                Face4(s, new Vector3(side * .5f, eave - .01f, front), new Vector3(side * .5f, eave - .01f, back), new Vector3(0, ridge - .01f, back), new Vector3(0, ridge - .01f, front), Shade(Beam, .8f), new Vector3(side, -1f, 0));
                s.Block(new Vector3(side * .42f, .6f, -.47f), new Vector3(.07f, .34f, .05f), Beam);
                Vector3 a = new Vector3(side * .42f, .46f, -.45f), b = new Vector3(side * .42f, eave - .03f, front - .06f);
                s.Block((a + b) * .5f, new Vector3(.06f, .06f, (b - a).magnitude), Quaternion.LookRotation(b - a), Beam);
            }
            s.Blob(new Vector3(0, eave + .02f, front + .03f), new Vector3(.025f, .06f, .025f), 6, 4, k.rng, d => Shade(Beam, 1.15f), 0f);
        }
        /// <summary>A lean-to on two posts in front of a wall: a porch to stand under.</summary>
        static void DrawPorchRoof(Piece k)
        {
            Sculpt s = k.s;
            const float low = .8f, high = 1f;
            RoofRows(k, new Vector3(-.5f, low, .5f), new Vector3(.5f, low, .5f), new Vector3(-.5f, high, -.5f), new Vector3(.5f, high, -.5f), 3);
            Underside(k, new Vector3(-.5f, low - .02f, .5f), new Vector3(-.5f, high - .02f, -.5f), new Vector3(.5f, high - .02f, -.5f), new Vector3(.5f, low - .02f, .5f));
            foreach (float x in new[]{ -.5f, .5f })
                Face4(s, new Vector3(x, low - .02f, .5f), new Vector3(x, low + .015f, .5f), new Vector3(x, high + .015f, -.5f), new Vector3(x, high - .02f, -.5f), Beam, new Vector3(x, 0, 0));
            s.Block(new Vector3(0, low - .07f, .44f), new Vector3(1f, .1f, .1f), Beam);
            s.Block(new Vector3(0, high - .07f, -.46f), new Vector3(1f, .1f, .07f), Beam);
            foreach (float x in new[]{ -.44f, .44f })
            {
                s.Block(new Vector3(x, .02f, .44f), new Vector3(.16f, .04f, .16f), PaleStone);
                s.Block(new Vector3(x, (low - .12f) * .5f + .02f, .44f), new Vector3(.09f, low - .12f, .09f), Beam);
                float inward = -Mathf.Sign(x);
                Strut(k, V(x, low - .32f), V(x + inward * .22f, low - .11f), .06f, .44f, .06f, Beam);
            }
            if (k.m.id == "canvas") Valance(k, new Vector3(-.5f, low, .52f), new Vector3(.5f, low, .52f), Vector3.forward);
        }
        /// <summary>A slope with a glazed frame lying in it.</summary>
        static void DrawSkylight(Piece k)
        {
            DrawRoof(k);
            Sculpt s = k.s; Matrix4x4 was = s.place;
            // Here y is out of the slope and z runs down it.
            s.place = was * Matrix4x4.TRS(new Vector3(0, .5f, 0) + new Vector3(0, 1f, 1f).normalized * .06f, Quaternion.Euler(45f, 0, 0), Vector3.one);
            Color frame = Shade(Beam, 1.1f);
            s.Block(new Vector3(0, .005f, 0), new Vector3(.46f, .05f, .5f), frame);
            Face4(s, new Vector3(-.18f, .034f, -.2f), new Vector3(.18f, .034f, -.2f), new Vector3(.18f, .034f, .2f), new Vector3(-.18f, .034f, .2f), Glass, Vector3.up);
            foreach (float x in new[]{ -.205f, .205f }) s.Block(new Vector3(x, .04f, 0), new Vector3(.05f, .03f, .5f), frame);
            foreach (float z in new[]{ -.225f, .225f }) s.Block(new Vector3(0, .04f, z), new Vector3(.46f, .03f, .05f), frame);
            s.Block(new Vector3(0, .04f, 0), new Vector3(.025f, .025f, .42f), frame);
            s.Block(new Vector3(0, .052f, .245f), new Vector3(.5f, .012f, .06f), Hex("7A8088", .5f));
            s.place = was;
        }
        /// <summary>A roof to walk on: the covering laid with the least fall, a kerb round it and a spout at the front.</summary>
        static void DrawFlatRoof(Piece k)
        {
            Sculpt s = k.s;
            const float top = .1f;
            s.Block(new Vector3(0, top * .5f, 0), new Vector3(.99f, top, .99f), Beam);
            RoofRows(k, new Vector3(-.47f, top, .47f), new Vector3(.47f, top, .47f), new Vector3(-.47f, top + .025f, -.47f), new Vector3(.47f, top + .025f, -.47f), 4);
            FourSides(k, .5f, .5f, (w, d) => s.Block(new Vector3(0, top + .03f, d - .025f), new Vector3(w * 2f, .08f, .05f), Shade(Beam, 1.1f)));
            Rod(s, new Vector3(0, top + .02f, .44f), new Vector3(0, top - .01f, .6f), .025f, Brass);
        }
        /// <summary>A whole little roof on one cell: two slopes to a ridge running front to back, gables with bargeboards
        /// at both ends and finials: for a well, a tower or a shed.</summary>
        static void DrawGableRoof(Piece k)
        {
            Sculpt s = k.s;
            const float rise = .8f, over = .56f;
            RoofRows(k, new Vector3(-over, 0, .56f), new Vector3(-over, 0, -.56f), new Vector3(0, rise, .56f), new Vector3(0, rise, -.56f), 4);
            RoofRows(k, new Vector3(over, 0, -.56f), new Vector3(over, 0, .56f), new Vector3(0, rise, -.56f), new Vector3(0, rise, .56f), 4);
            RidgeLine(k, new Vector3(0, rise, .58f), new Vector3(0, rise, -.58f));
            foreach (float z in new[]{ -.5f, .5f })
            {
                Prism(s, new[]{ V(-.5f, 0), V(.5f, 0), V(0, rise - .03f) }, z - .02f, z + .02f, Shade(Beam, 1.05f));
                foreach (float side in new[]{ -1f, 1f }) Strut(k, V(side * .57f, -.04f), V(0, rise + .01f), .07f, z + Mathf.Sign(z) * .045f, .03f, Shade(Beam, 1.15f));
                Finial(k, new Vector3(0, rise, z + Mathf.Sign(z) * .06f));
            }
            foreach (float side in new[]{ -1f, 1f })
                Face4(s, new Vector3(side * .5f, .002f, .5f), new Vector3(side * .5f, .002f, -.5f), new Vector3(0, rise - .02f, -.5f), new Vector3(0, rise - .02f, .5f), Shade(Beam, .8f), new Vector3(side, -1f, 0));
        }
        /// <summary>A slope with a fieldstone chimney coming up through it, a cap slab, a clay pot and lead round its foot.</summary>
        static void DrawChimneyRoof(Piece k)
        {
            DrawRoof(k);
            Sculpt s = k.s;
            Piece stone = k.In("stone");
            const float x = .15f, z = -.12f, hw = .19f, top = 1.45f;
            float foot = .5f - (z + hw) - .05f;
            s.Block(new Vector3(x, (foot + top) * .5f, z), new Vector3(hw * 2f, top - foot, hw * 2f), stone.m.joint);
            Matrix4x4 was = s.place;
            s.place = was * Matrix4x4.Translate(new Vector3(x, 0, z));
            FourSides(stone, hw, hw, (w, d) => Facing(stone, -w, w, foot, top - .08f, d + .01f));
            s.place = was;
            s.Block(new Vector3(x, top - .03f, z), new Vector3(hw * 2f + .1f, .08f, hw * 2f + .1f), PaleStone);
            s.place = was * Matrix4x4.Translate(new Vector3(x, top + .01f, z));
            s.Lathe(new[]{ V(0, 0), V(.08f, 0), V(.07f, .12f), V(.085f, .15f), V(.06f, .15f), V(.052f, .03f), V(0, .03f) }, 8, (t, a) => t > .6f ? Shade(ClayPot, .45f) : ClayPot);
            s.place = was;
            Color lead = Hex("7A8088", .5f);
            float frontY = .5f - (z + hw);
            s.Block(new Vector3(x, frontY + .03f, z + hw + .05f), new Vector3(hw * 2f + .08f, .025f, .12f), Quaternion.Euler(45f, 0, 0), lead);
        }
        /// <summary>The market's stall: four posts and a striped canvas roof over a ridge pole, scalloped all round.</summary>
        static void DrawStallCanopy(Piece k)
        {
            Sculpt s = k.s; Stuff m = k.m;
            const float eave = .95f, ridge = 1.18f;
            foreach (float x in new[]{ -.44f, .44f })
                foreach (float z in new[]{ -.44f, .44f }) s.Block(new Vector3(x, eave * .5f, z), new Vector3(.07f, eave, .07f), Beam);
            foreach (float z in new[]{ -.44f, .44f }) s.Block(new Vector3(0, eave - .03f, z), new Vector3(.96f, .05f, .05f), Beam);
            RoofRows(k, new Vector3(-.52f, eave, .52f), new Vector3(.52f, eave, .52f), new Vector3(-.52f, ridge, 0), new Vector3(.52f, ridge, 0), 2);
            RoofRows(k, new Vector3(.52f, eave, -.52f), new Vector3(-.52f, eave, -.52f), new Vector3(.52f, ridge, 0), new Vector3(-.52f, ridge, 0), 2);
            foreach (float x in new[]{ -.52f, .52f })
            {
                Face3(s, new Vector3(x, eave, .52f), new Vector3(x, ridge, 0), new Vector3(x, eave, -.52f), m.c, new Vector3(x, 0, 0));
                Face3(s, new Vector3(x * .99f, eave, .52f), new Vector3(x * .99f, ridge, 0), new Vector3(x * .99f, eave, -.52f), Shade(m.c, .85f), new Vector3(-x, 0, 0));
            }
            Rod(s, new Vector3(-.56f, ridge + .015f, 0), new Vector3(.56f, ridge + .015f, 0), .02f, Beam);
            Valance(k, new Vector3(-.52f, eave, .53f), new Vector3(.52f, eave, .53f), Vector3.forward);
            Valance(k, new Vector3(.52f, eave, -.53f), new Vector3(-.52f, eave, -.53f), Vector3.back);
        }

        // ---- Frame
        /// <summary>A roof truss: a tie beam, a king post, two rafters to the apex and a strut from the post to each.</summary>
        static void DrawTruss(Piece k)
        {
            Sculpt s = k.s;
            if (k.m.id == "log")
            {
                KitLog(k, new Vector3(0, .07f, 0), 1f, .07f, 1);
                KitLog(k, new Vector3(0, .5f, 0), .84f, .06f, 2, Quaternion.identity);
                foreach (float side in new[]{ -1f, 1f })
                {
                    Rod(s, new Vector3(side * .5f, .1f, 0), new Vector3(0, .96f, 0), .055f, k.m.a, 8);
                    Rod(s, new Vector3(0, .2f, 0), new Vector3(side * .26f, .56f, 0), .04f, k.m.b, 8);
                }
                return;
            }
            s.Block(new Vector3(0, .07f, 0), new Vector3(1f, .13f, .14f), Beam);
            s.Block(new Vector3(0, .5f, 0), new Vector3(.12f, .8f, .13f), Shade(Beam, 1.06f));
            foreach (float side in new[]{ -1f, 1f })
            {
                Strut(k, V(side * .5f, .12f), V(0, .95f), .11f, 0, .13f, Beam);
                Strut(k, V(0, .2f), V(side * .26f, .56f), .08f, 0, .1f, Shade(Beam, 1.1f));
                s.Block(new Vector3(side * .3f, .07f, .075f), new Vector3(.03f, .03f, .01f), Iron);
            }
        }
        /// <summary>An open bay of a timber frame, two cells high: two posts on stone pads, a beam across their heads, knee braces.</summary>
        static void DrawFrameBay(Piece k)
        {
            Sculpt s = k.s; bool log = k.m.id == "log";
            foreach (float x in new[]{ -.44f, .44f })
            {
                s.Block(new Vector3(x, .04f, 0), new Vector3(.2f, .08f, .2f), PaleStone);
                if (log) KitLog(k, new Vector3(x, 1f, 0), 1.84f, .075f, x > 0 ? 1 : 2, Quaternion.identity);
                else s.Block(new Vector3(x, 1f, 0), new Vector3(.13f, 1.84f, .13f), Beam);
            }
            if (log) KitLog(k, new Vector3(0, 1.92f, 0), 1.04f, .08f, 3);
            else s.Block(new Vector3(0, 1.92f, 0), new Vector3(1.02f, .16f, .16f), Beam);
            foreach (float side in new[]{ -1f, 1f })
            {
                if (log) Rod(s, new Vector3(side * .42f, 1.5f, 0), new Vector3(side * .1f, 1.86f, 0), .04f, k.m.a, 8);
                else Strut(k, V(side * .42f, 1.5f), V(side * .12f, 1.86f), .09f, 0, .1f, Beam);
            }
        }
        /// <summary>A wall before its boards go on: studs, a sill, a head plate, a row of noggins and a brace.</summary>
        static void DrawWallFrame(Piece k)
        {
            Sculpt s = k.s; Color t = PlankA, d = Shade(PlankA, .88f);
            s.Block(new Vector3(0, .04f, 0), new Vector3(1f, .08f, .12f), d);
            s.Block(new Vector3(0, .96f, 0), new Vector3(1f, .08f, .12f), d);
            foreach (float x in new[]{ -.46f, -.15f, .15f, .46f }) s.Block(new Vector3(x, .5f, 0), new Vector3(.08f, .84f, .1f), t);
            for (int i = 0; i < 3; i++) s.Block(new Vector3(-.305f + i * .305f, .5f + (i % 2) * .06f, 0), new Vector3(.22f, .07f, .09f), d);
            Strut(k, V(-.42f, .1f), V(.42f, .9f), .07f, .03f, .04f, Shade(t, 1.05f));
        }
        static void DrawSillBeam(Piece k)
        {
            Sculpt s = k.s;
            switch (k.m.id)
            {
                case "log":
                    s.Block(new Vector3(0, .02f, 0), new Vector3(.9f, .04f, .16f), Chink);
                    KitLog(k, new Vector3(0, .09f, 0), 1f, .09f, 2);
                    break;
                case "cut_stone":
                    foreach (float x in new[]{ -.25f, .25f }) s.Block(new Vector3(x, .065f, 0), new Vector3(.49f, .13f, .26f), PieceTone(k));
                    break;
                default:
                    s.Block(new Vector3(0, .07f, 0), new Vector3(1f, .14f, .22f), Beam);
                    foreach (float x in new[]{ -.3f, .3f }) s.Block(new Vector3(x, .07f, .112f), new Vector3(.03f, .03f, .01f), Iron);
                    break;
            }
        }
        /// <summary>A porch post: on a stone pad, with a head block and a curved bracket each side to carry a beam.</summary>
        static void DrawBracketPost(Piece k)
        {
            Sculpt s = k.s; bool log = k.m.id == "log";
            s.Block(new Vector3(0, .03f, 0), new Vector3(.24f, .06f, .24f), PaleStone);
            if (log) KitLog(k, new Vector3(0, .5f, 0), .88f, .1f, 3, Quaternion.identity);
            else s.Block(new Vector3(0, .48f, 0), new Vector3(.16f, .86f, .16f), Beam);
            s.Block(new Vector3(0, .955f, 0), new Vector3(.9f, .09f, .17f), Shade(Beam, 1.05f));
            foreach (float side in new[]{ -1f, 1f })
            {
                var curve = new List<Vector3>();
                for (int i = 0; i <= 6; i++) { float t = i / 6f; curve.Add(new Vector3(side * (.08f + Mathf.Sin(t * Mathf.PI * .5f) * .3f), .62f + (1f - Mathf.Cos(t * Mathf.PI * .5f)) * .29f, 0)); }
                s.Tube(curve.ToArray(), t => .04f - t * .01f, 6, t => log ? k.m.a : Beam);
            }
        }
        /// <summary>A broad footing for a bridge or a jetty: a base course, the pier and a flat cap.</summary>
        static void DrawPier(Piece k)
        {
            Sculpt s = k.s;
            s.Block(new Vector3(0, .45f, 0), new Vector3(.76f, .9f, .76f), k.m.joint);
            FourSides(k, .38f, .38f, (w, d) => Facing(k, -w, w, .14f, .9f, d + .01f));
            Color cap = k.m.id == "brick" ? PaleStone : k.m.b;
            s.Block(new Vector3(0, .07f, 0), new Vector3(.86f, .14f, .86f), Shade(cap, .92f));
            s.Block(new Vector3(0, .95f, 0), new Vector3(.84f, .1f, .84f), cap);
        }
        /// <summary>A driven pile: a stout log with a rounded weathered top, an iron band and a coil of rope round it.</summary>
        static void DrawPile(Piece k)
        {
            Sculpt s = k.s;
            KitLog(k, new Vector3(0, .47f, 0), .94f, .12f, 4, Quaternion.identity);
            Matrix4x4 was = s.place;
            s.place = was * Matrix4x4.Translate(new Vector3(0, .935f, 0));
            s.Lathe(new[]{ V(.12f, 0), V(.105f, .04f), V(.05f, .065f), V(0, .07f) }, 10, (t, a) => Color.Lerp(LogEnd, Weathered, .4f));
            s.place = was * Matrix4x4.Translate(new Vector3(0, .8f, 0));
            s.Lathe(new[]{ V(.124f, -.022f), V(.132f, -.016f), V(.132f, .016f), V(.124f, .022f) }, 10, (t, a) => Iron);
            Color rope = Hex("C9A86A", .05f);
            for (int i = 0; i < 3; i++)
            {
                s.place = was * Matrix4x4.TRS(new Vector3(0, .52f + i * .034f, 0), Quaternion.Euler(0, 0, 3f * (i - 1)), Vector3.one);
                s.Lathe(new[]{ V(.122f, -.016f), V(.14f, -.01f), V(.146f, 0f), V(.14f, .01f), V(.122f, .016f) }, 10, (t, a) => Shade(rope, i % 2 == 0 ? 1f : .92f));
            }
            s.place = was;
            s.Blob(new Vector3(.08f, .1f, .06f), new Vector3(.07f, .08f, .05f), 6, 4, k.rng, d => Hex("6A8A3A", .04f), .25f);
        }
        /// <summary>Rafters up the slope with nothing laid on them yet: three rafters, two purlins and a ridge board.</summary>
        static void DrawRafters(Piece k)
        {
            Sculpt s = k.s; bool log = k.m.id == "log";
            foreach (float x in new[]{ -.42f, 0f, .42f })
            {
                if (log) Rod(s, new Vector3(x, .02f, .52f), new Vector3(x, 1f, -.5f), .045f, k.m.a, 8);
                else s.Block(new Vector3(x, .5f, 0), new Vector3(.07f, .11f, 1.46f), Quaternion.Euler(45f, 0, 0), Beam);
            }
            foreach (float t in new[]{ .33f, .67f }) s.Block(new Vector3(0, t + .06f, .5f - t + .06f), new Vector3(1f, .07f, .08f), Quaternion.Euler(45f, 0, 0), Shade(PlankA, .9f));
            s.Block(new Vector3(0, .98f, -.47f), new Vector3(1f, .1f, .05f), Beam);
        }
        /// <summary>A free-standing arch: a timber arch on two posts, or voussoirs on two piers with a keystone.</summary>
        static void DrawTimberArch(Piece k)
        {
            Sculpt s = k.s; Stuff m = k.m;
            Vector2 c = V(0, .52f);
            const float r0 = .36f, r1 = .48f, half = .09f;
            Vector2 P(float r, float a) => c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;
            int pieces = m.Wood ? 8 : 9;
            for (int i = 0; i < pieces; i++)
            {
                float a0 = i * Mathf.PI / pieces, a1 = (i + 1) * Mathf.PI / pieces;
                bool key = !m.Wood && i == pieces / 2;
                float out1 = key ? r1 + .05f : r1, gap = m.Wood ? 0f : .012f;
                Color tone = m.Wood ? (i % 2 == 0 ? Beam : Shade(Beam, 1.08f)) : key ? Shade(PaleStone, 1.04f) : PieceTone(k);
                Prism(s, new[]{ P(r0, a0 + gap), P(out1, a0 + gap), P(out1, a1 - gap), P(r0, a1 - gap) }, -half, half, tone);
            }
            foreach (float x in new[]{ -.42f, .42f })
            {
                if (m.Wood) { s.Block(new Vector3(x, .26f, 0), new Vector3(.12f, .52f, .16f), Beam); continue; }
                for (int j = 0; j < 3; j++) s.Block(new Vector3(x, .09f + j * .173f, 0), new Vector3(.14f, .165f, .2f), PieceTone(k));
                s.Block(new Vector3(x, .525f, 0), new Vector3(.18f, .05f, .22f), m.id == "brick" ? PaleStone : m.b);
            }
        }

        // ---- Stairs
        /// <summary>Stairs with a handrail up the right side, a newel at each end and a baluster on every step.</summary>
        static void DrawRailedStairs(Piece k)
        {
            DrawSteps(k, 4);
            Sculpt s = k.s;
            bool wood = k.m.Wood;
            Color rail = wood ? Beam : Iron;
            const float x = .43f;
            float Rail(float z) => 1.45f - z;
            s.Block(new Vector3(x, .65f, .45f), new Vector3(wood ? .09f : .045f, .8f, wood ? .09f : .045f), rail);
            s.Block(new Vector3(x, 1.5f, -.46f), new Vector3(wood ? .09f : .045f, 1f, wood ? .09f : .045f), rail);
            foreach (float y in new[]{ 1.06f, 2.01f }) s.Pillow(new Vector3(x, y, y < 1.5f ? .45f : -.46f), new Vector3(.06f, .035f, .06f), 3f, 8, 4, d => rail);
            s.Block(new Vector3(x, (Rail(.45f) + Rail(-.46f)) * .5f, 0), new Vector3(.06f, .06f, 1.36f), Quaternion.Euler(45f, 0, 0), rail);
            for (int i = 0; i < 4; i++)
            {
                float z = .5f - (i + .5f) * .25f;
                Rod(s, new Vector3(x, (i + 1) * .25f, z), new Vector3(x, Rail(z), z), wood ? .018f : .011f, wood ? Shade(PlankA, .95f) : Iron);
            }
        }
        /// <summary>Stairs with a solid side wall up the right, its top sloping with them under a coping.</summary>
        static void DrawWalledStairs(Piece k)
        {
            DrawSteps(k, 4);
            Sculpt s = k.s; Matrix4x4 was = s.place;
            // Turned so x runs from the front of the stairs to the back and z is out to the right.
            s.place = was * Matrix4x4.TRS(new Vector3(.4f, 0, 0), Quaternion.Euler(0, 90f, 0), Vector3.one);
            float Top(float u) => .8f + u;
            Prism(s, new[]{ V(-.5f, 0), V(.5f, 0), V(.5f, 1.3f), V(-.5f, .3f) }, -.1f, .1f, k.m.joint);
            Facing(k, -.5f, .5f, 0f, 1.3f, .11f, u => Top(u) - .03f);
            Matrix4x4 side = s.place;
            s.place = side * Matrix4x4.Rotate(Quaternion.Euler(0, 180f, 0));
            Facing(k, -.5f, .5f, 0f, 1.3f, .11f, u => Top(-u) - .03f);
            s.place = side;
            Strut(k, V(-.53f, .3f), V(.52f, 1.35f), .09f, 0f, .26f, k.m.id == "brick" ? PaleStone : k.m.b);
            s.place = was;
        }
        /// <summary>Two half-round steps before a door, a wide one and a narrower one on it, their backs to the wall.</summary>
        static void DrawRoundSteps(Piece k)
        {
            Sculpt s = k.s; Matrix4x4 was = s.place;
            foreach (var (rx, rz, y0, y1) in new[]{ (.5f, .95f, 0f, .125f), (.36f, .56f, .125f, .25f) })
            {
                var arc = new List<Vector2>();
                for (int i = 0; i <= 10; i++) { float a = i * Mathf.PI / 10f; arc.Add(V(Mathf.Cos(a) * rx, .5f - Mathf.Sin(a) * rz)); }
                // Laid flat: x across, the outline's y back to front, and its depth up.
                s.place = was * Matrix4x4.TRS(new Vector3(0, y0, 0), Quaternion.Euler(-90f, 0, 0), Vector3.one);
                Prism(s, arc, 0f, y1 - y0 - .005f, k.m.id == "brick" ? PieceTone(k) : Shade(PieceTone(k), 1.03f));
                s.place = was;
                if (k.m.id == "brick")
                {
                    var rim = new List<Vector3>();
                    for (int i = 0; i <= 10; i++) { float a = i * Mathf.PI / 10f; rim.Add(new Vector3(Mathf.Cos(a) * (rx - .03f), y1 - .005f, -.5f + Mathf.Sin(a) * (rz - .03f))); }
                    s.Tube(rim.ToArray(), t => .025f, 6, t => PaleStone);
                }
            }
        }
        /// <summary>One broad step before a door, against the wall behind.</summary>
        static void DrawPorchStep(Piece k)
        {
            Sculpt s = k.s; Stuff m = k.m;
            const float h = .18f, z0 = -.5f, z1 = .1f;
            if (m.id == "plank")
            {
                s.Block(new Vector3(0, (h - .03f) * .5f, (z0 + z1) * .5f), new Vector3(.94f, h - .03f, z1 - z0 - .04f), Beam);
                FloorTop(k, -.48f, .48f, z0, z1, h - .03f);
                return;
            }
            Color c = m.id == "brick" ? PaleStone : PieceTone(k);
            if (m.id == "brick")
            {
                s.Block(new Vector3(0, (h - .04f) * .5f, (z0 + z1) * .5f), new Vector3(.96f, h - .04f, z1 - z0 - .02f), m.joint);
                Facing(k, -.48f, .48f, 0f, h - .04f, z1);
            }
            s.Pillow(new Vector3(0, m.id == "brick" ? h - .025f : h * .5f, (z0 + z1) * .5f), new Vector3(.49f, m.id == "brick" ? .025f : h * .5f, (z1 - z0) * .5f), 6f, 10, 5, d => d.y > .6f ? c : Shade(c, .88f));
        }
        /// <summary>Rough stone steps up a bank: earth under four uneven slabs, grass at their ends.</summary>
        static void DrawRoughSteps(Piece k)
        {
            Sculpt s = k.s;
            Color earth = Hex("6A5A3A", .02f);
            for (int i = 0; i < 4; i++)
            {
                float h = (i + 1) * .25f, z = .5f - (i + .5f) * .25f;
                s.Block(new Vector3(0, (h - .08f) * .5f, z), new Vector3(.94f, h - .08f, .25f), earth);
                Color c = PieceTone(k);
                s.Pillow(new Vector3(k.Next(-.03f, .03f), h - .06f, z + .01f), new Vector3(k.Next(.38f, .46f), .065f, .15f), 4f, 10, 5, d => d.y > .5f ? c : Shade(c, .85f));
                foreach (float x in new[]{ -.47f, .47f }) Tuft(k, new Vector3(x, h - .02f, z + k.Next(-.08f, .08f)), k.Next(.08f, .13f));
            }
        }
        /// <summary>Garden steps: trodden earth held back by a log across each step, pegged at its ends.</summary>
        static void DrawLogSteps(Piece k)
        {
            Sculpt s = k.s;
            Color earth = Hex("8E805F", .02f), dark = Hex("6A5A3A", .02f);
            for (int i = 0; i < 4; i++)
            {
                float h = (i + 1) * .25f, z = .5f - (i + .5f) * .25f;
                s.Block(new Vector3(0, (h - .04f) * .5f, z), new Vector3(.92f, h - .04f, .25f), dark);
                s.Pillow(new Vector3(0, h - .04f, z - .02f), new Vector3(.45f, .03f, .1f), 4f, 8, 4, d => d.y > .3f ? earth : dark);
                KitLog(k, new Vector3(0, h - .07f, z + .09f), .96f, .07f, i);
                foreach (float x in new[]{ -.4f, .4f }) Rod(s, new Vector3(x, h - .16f, z + .17f), new Vector3(x, h + .01f, z + .17f), .018f, Bark);
                foreach (float x in new[]{ -.48f, .48f }) Tuft(k, new Vector3(x, h - .03f, z), k.Next(.07f, .12f));
            }
        }

        // ---- Fences
        /// <summary>A fence that turns: a post in the middle and rails out to the left and to the back.</summary>
        static void DrawFenceCorner(Piece k)
        {
            Sculpt s = k.s; bool log = k.m.id == "log";
            if (log) KitLog(k, new Vector3(0, .45f, 0), .9f, .065f, 1, Quaternion.identity);
            else { s.Block(new Vector3(0, .42f, 0), new Vector3(.11f, .84f, .11f), Beam); s.Pillow(new Vector3(0, .86f, 0), new Vector3(.065f, .04f, .065f), 3f, 8, 4, d => Beam); }
            Matrix4x4 was = s.place;
            foreach (float turn in new[]{ 0f, -90f })
            {
                s.place = was * Matrix4x4.Rotate(Quaternion.Euler(0, turn, 0));
                if (log)
                {
                    KitLog(k, new Vector3(-.26f, .34f, .01f), .52f, .045f, 3, Quaternion.Euler(0, 4f, 90f));
                    KitLog(k, new Vector3(-.26f, .7f, -.01f), .52f, .045f, 4, Quaternion.Euler(0, -3f, 90f));
                    continue;
                }
                foreach (float y in new[]{ .3f, .68f }) s.Block(new Vector3(-.26f, y, 0), new Vector3(.5f, .07f, .05f), PlankA);
                s.Block(new Vector3(-.3f, .45f, .035f), new Vector3(.1f, .78f, .03f), PlankB);
            }
            s.place = was;
        }
        /// <summary>A close-boarded fence: weathered boards side by side on two rails, a capping along the top.</summary>
        static void DrawBoardFence(Piece k)
        {
            Sculpt s = k.s;
            Color w1 = Weathered, w2 = Hex("A88458", .08f);
            foreach (float x in new[]{ -.46f, .46f })
            {
                s.Block(new Vector3(x, .5f, -.03f), new Vector3(.09f, 1f, .09f), Beam);
                s.Pillow(new Vector3(x, 1f, -.03f), new Vector3(.055f, .03f, .055f), 3f, 8, 4, d => Beam);
            }
            foreach (float y in new[]{ .2f, .8f }) s.Block(new Vector3(0, y, -.07f), new Vector3(.92f, .08f, .05f), Beam);
            s.Block(new Vector3(0, .5f, -.045f), new Vector3(.92f, .86f, .02f), Shade(w1, .85f));
            for (int i = 0; i < 7; i++) Raised(s, new Vector3(-.39f + i * .13f, .5f, -.035f), Vector3.right, Vector3.up, .062f, .44f, .02f, .012f, Color.Lerp(w1, w2, k.Next(0f, 1f)));
            s.Block(new Vector3(0, .96f, -.03f), new Vector3(1f, .05f, .12f), Beam);
            s.Block(new Vector3(0, .05f, -.03f), new Vector3(.92f, .1f, .06f), Shade(Beam, .9f));
        }
        static void DrawRopeFence(Piece k)
        {
            Sculpt s = k.s;
            foreach (float x in new[]{ -.45f, .45f })
            {
                KitLog(k, new Vector3(x, .36f, 0), .72f, .05f, x > 0 ? 1 : 2, Quaternion.identity);
                s.Pillow(new Vector3(x, .72f, 0), new Vector3(.045f, .025f, .045f), 3f, 8, 4, d => LogEnd);
            }
            Color rope = Hex("C9A86A", .05f);
            foreach (float y in new[]{ .62f, .34f })
            {
                var sag = new List<Vector3>();
                for (int i = 0; i <= 10; i++) { float t = i / 10f; sag.Add(new Vector3(Mathf.Lerp(-.5f, .5f, t), y - Mathf.Sin(t * Mathf.PI) * .07f, 0)); }
                s.Tube(sag.ToArray(), t => .016f, 6, t => rope);
            }
        }
        static void DrawGardenEdging(Piece k)
        {
            Sculpt s = k.s;
            switch (k.m.id)
            {
                case "brick":
                    // Bricks set on end at a slant: a saw-tooth edge.
                    for (int i = 0; i < 9; i++) s.Block(new Vector3(-.445f + i * .111f, .07f, 0), new Vector3(.1f, .2f, .09f), Quaternion.Euler(0, 0, 35f), PieceTone(k));
                    break;
                case "stone":
                    for (int i = 0; i < 6; i++) { Color c = PieceTone(k); s.Pillow(new Vector3(-.42f + i * .168f, .05f, k.Next(-.02f, .02f)), new Vector3(.08f, .06f, .06f), 3f, 8, 4, d => d.y > .3f ? Shade(c, 1.06f) : c); }
                    break;
                default:
                    s.Block(new Vector3(0, .07f, 0), new Vector3(1f, .12f, .035f), PlankA);
                    foreach (float x in new[]{ -.4f, 0f, .4f }) s.Block(new Vector3(x, .06f, -.03f), new Vector3(.04f, .14f, .04f), Beam);
                    break;
            }
        }
        /// <summary>A rail on turned balusters: dressed stone, or wood painted cream.</summary>
        static void DrawBalustrade(Piece k)
        {
            Sculpt s = k.s; bool stone = k.m.id == "cut_stone";
            Color c = stone ? k.m.b : CreamPaint, rail = stone ? k.m.a : Beam;
            s.Block(new Vector3(0, .06f, 0), new Vector3(1f, .12f, .22f), stone ? k.m.a : Beam);
            s.Block(new Vector3(0, .86f, 0), new Vector3(1.02f, .09f, .24f), rail);
            Matrix4x4 was = s.place;
            for (int i = 0; i < 4; i++)
            {
                s.place = was * Matrix4x4.Translate(new Vector3(-.375f + i * .25f, .12f, 0));
                s.Lathe(new[]{ V(0, 0), V(.07f, 0), V(.07f, .06f), V(.05f, .1f), V(.085f, .26f), V(.07f, .4f), V(.04f, .5f), V(.045f, .6f), V(.07f, .66f), V(.07f, .69f), V(0, .69f) }, 8, (t, a) => c);
            }
            s.place = was;
        }
        /// <summary>A masonry pier for a gateway, capped, with a ball on top.</summary>
        static void DrawGatePier(Piece k)
        {
            Sculpt s = k.s;
            s.Block(new Vector3(0, .5f, 0), new Vector3(.4f, 1f, .4f), k.m.joint);
            FourSides(k, .2f, .2f, (w, d) => Facing(k, -w, w, .1f, .95f, d + .01f));
            Color cap = k.m.id == "brick" ? PaleStone : k.m.b;
            s.Block(new Vector3(0, .05f, 0), new Vector3(.48f, .1f, .48f), Shade(cap, .92f));
            s.Block(new Vector3(0, .99f, 0), new Vector3(.5f, .08f, .5f), cap);
            Matrix4x4 was = s.place;
            s.place = was * Matrix4x4.Translate(new Vector3(0, 1.03f, 0));
            s.Lathe(new[]{ V(0, 0), V(.07f, 0), V(.05f, .04f), V(.1f, .12f), V(.11f, .17f), V(.09f, .24f), V(0, .27f) }, 10, (t, a) => cap);
            s.place = was;
        }
        static void DrawPicketGate(Piece k)
        {
            Sculpt s = k.s, leaf = k.Leaf;
            foreach (float x in new[]{ -.46f, .46f })
            {
                s.Block(new Vector3(x, .45f, 0), new Vector3(.09f, .9f, .09f), Beam);
                s.Pillow(new Vector3(x, .92f, 0), new Vector3(.055f, .035f, .055f), 3f, 8, 4, d => Beam);
            }
            // The leaf, from its hinge at x 0 across to x 0.8: cream pickets on two rails and a brace.
            foreach (float y in new[]{ .2f, .58f }) leaf.Block(new Vector3(.4f, y, -.015f), new Vector3(.78f, .06f, .035f), PlankB);
            leaf.Block(new Vector3(.4f, .39f, -.015f), new Vector3(.05f, .5f, .03f), Quaternion.Euler(0, 0, -50f), PlankB);
            for (int i = 0; i < 5; i++)
            {
                float x = .08f + i * .16f;
                Color c = Shade(CreamPaint, k.Next(.95f, 1.03f));
                Prism(leaf, new[]{ V(x - .05f, .05f), V(x + .05f, .05f), V(x + .05f, .68f), V(x, .77f), V(x - .05f, .68f) }, .003f, .033f, c);
            }
            foreach (float y in new[]{ .2f, .58f }) leaf.Block(new Vector3(.08f, y, .045f), new Vector3(.18f, .035f, .012f), Iron);
            leaf.Block(new Vector3(.74f, .5f, .045f), new Vector3(.05f, .1f, .015f), Iron);
        }
        /// <summary>A fence with a step each side, to climb over it.</summary>
        static void DrawStile(Piece k)
        {
            Sculpt s = k.s; bool log = k.m.id == "log";
            DrawFence(k);
            foreach (float z in new[]{ -.24f, .24f })
            {
                foreach (float x in new[]{ -.18f, .18f }) s.Block(new Vector3(x, .14f, z), new Vector3(.06f, .28f, .06f), Beam);
                if (log) KitLog(k, new Vector3(0, .3f, z), .5f, .05f, 7);
                else s.Block(new Vector3(0, .3f, z), new Vector3(.5f, .045f, .16f), PlankA);
            }
        }
        /// <summary>Split rails laid zigzag, each resting on the one below, with crossed stakes holding the ends.</summary>
        static void DrawZigzagFence(Piece k)
        {
            Sculpt s = k.s;
            for (int r = 0; r < 4; r++) KitLog(k, new Vector3(0, .12f + r * .19f, 0), 1.16f, .05f, r, Quaternion.Euler(0, (r % 2 == 0 ? 1f : -1f) * 12f, 90f));
            foreach (float x in new[]{ -.5f, .5f })
            {
                Rod(s, new Vector3(x - .06f, 0, -.1f), new Vector3(x + .04f, .9f, .08f), .03f, BarkLight);
                Rod(s, new Vector3(x - .06f, 0, .1f), new Vector3(x + .04f, .9f, -.08f), .03f, Bark);
            }
        }
        /// <summary>Sharpened logs side by side, bound by two rails behind.</summary>
        static void DrawPalisade(Piece k)
        {
            Sculpt s = k.s; Matrix4x4 was = s.place;
            for (int i = 0; i < 5; i++)
            {
                float x = -.4f + i * .2f, h = 1.2f + k.Next(-.06f, .06f);
                const float r = .095f;
                KitLog(k, new Vector3(x, h * .5f, 0), h, r, i, Quaternion.identity);
                s.place = was * Matrix4x4.Translate(new Vector3(x, h - .005f, 0));
                s.Lathe(new[]{ V(r, 0), V(r * .62f, .1f), V(0, .2f) }, 8, (t, a) => t < .2f ? LogEnd : Color.Lerp(LogEnd, LogRing, .5f));
                s.place = was;
            }
            foreach (float y in new[]{ .35f, .95f }) KitLog(k, new Vector3(0, y, -.13f), 1f, .045f, 9);
        }
        /// <summary>A dry-stone field wall: rough stones, narrowing a little up to stones set on edge along the top, moss
        /// here and there and grass at its foot.</summary>
        static void DrawFieldWall(Piece k)
        {
            Sculpt s = k.s;
            k.s.Block(new Vector3(0, .19f, 0), new Vector3(1f, .38f, .42f), Shade(StoneA, .55f));
            k.s.Block(new Vector3(0, .52f, 0), new Vector3(1f, .28f, .32f), Shade(StoneA, .55f));
            Both(k, back => { Facing(k, -.5f, .5f, 0f, .38f, .22f); Facing(k, -.5f, .5f, .38f, .66f, .17f); });
            for (int i = 0; i < 7; i++)
            {
                Color c = PieceTone(k);
                s.Pillow(new Vector3(-.43f + i * .143f, .72f, 0), new Vector3(.06f, .09f, .18f), 3.2f, 8, 4, d => d.y > .3f ? Shade(c, 1.06f) : c);
            }
            for (int i = 0; i < 4; i++)
                s.Blob(new Vector3(k.Next(-.4f, .4f), k.Next(.3f, .7f), (i % 2 == 0 ? 1f : -1f) * .22f), new Vector3(.07f, .04f, .03f), 6, 4, k.rng, d => Hex("6A8A3A", .04f), .3f);
            foreach (float z in new[]{ -.26f, .26f })
                for (int i = 0; i < 3; i++) Tuft(k, new Vector3(-.35f + i * .35f + k.Next(-.08f, .08f), 0, z), k.Next(.1f, .16f));
        }

        // ---- Lights and more
        /// <summary>A tall lamp post (turned iron, or timber on a stone foot) with an arm and a lantern hanging from it.</summary>
        static void DrawLampPost(Piece k)
        {
            Sculpt s = k.s; bool iron = k.m.id == "iron";
            Color metal = iron ? k.m.a : Iron;
            Matrix4x4 was = s.place;
            if (iron)
            {
                s.Lathe(new[]{ V(0, 0), V(.13f, 0), V(.12f, .04f), V(.06f, .12f), V(.04f, .2f), V(0, .2f) }, 8, (t, a) => k.m.b);
                Rod(s, new Vector3(0, .15f, 0), new Vector3(0, 1.9f, 0), .03f, metal, 8);
                s.place = was * Matrix4x4.Translate(new Vector3(0, 1.88f, 0));
                s.Lathe(new[]{ V(0, 0), V(.045f, 0), V(.03f, .06f), V(0, .1f) }, 8, (t, a) => metal);
                s.place = was;
            }
            else
            {
                s.Pillow(new Vector3(0, .07f, 0), new Vector3(.18f, .08f, .18f), 4f, 10, 5, d => StoneA);
                s.Block(new Vector3(0, .98f, 0), new Vector3(.12f, 1.8f, .12f), Beam);
                s.Pillow(new Vector3(0, 1.9f, 0), new Vector3(.08f, .04f, .08f), 3f, 8, 4, d => Beam);
            }
            s.Block(new Vector3(0, 1.78f, .2f), new Vector3(.045f, .045f, .44f), metal);
            var curl = new List<Vector3>();
            for (int i = 0; i <= 8; i++) { float a = i / 8f * Mathf.PI * 1.3f; curl.Add(new Vector3(0, 1.72f - Mathf.Sin(a) * .08f, .08f + (1f - Mathf.Cos(a)) * .1f)); }
            s.Tube(curl.ToArray(), t => .012f, 6, t => metal);
            Rod(s, new Vector3(0, 1.76f, .36f), new Vector3(0, 1.64f, .36f), .01f, metal);
            LampCage(s, new Vector3(0, 1.52f, .36f), .18f, metal);
        }
        /// <summary>A shop's sign: an arm out from the wall behind and a painted board hanging from it on two rings.</summary>
        static void DrawHangingSign(Piece k)
        {
            Sculpt s = k.s; bool iron = k.m.id == "iron";
            s.Block(new Vector3(0, .92f, -.475f), new Vector3(.12f, .22f, .03f), Iron);
            if (iron)
            {
                Rod(s, new Vector3(0, .95f, -.47f), new Vector3(0, .95f, .02f), .014f, Iron);
                var curl = new List<Vector3>();
                for (int i = 0; i <= 8; i++) { float a = i / 8f * Mathf.PI * 1.5f; curl.Add(new Vector3(0, .9f - Mathf.Sin(a) * .06f, -.44f + (1f - Mathf.Cos(a)) * .07f)); }
                s.Tube(curl.ToArray(), t => .01f, 6, t => Iron);
            }
            else
            {
                s.Block(new Vector3(0, .95f, -.2f), new Vector3(.06f, .07f, .56f), Beam);
                s.Block(new Vector3(0, .84f, -.38f), new Vector3(.05f, .05f, .26f), Quaternion.Euler(40f, 0, 0), Beam);
            }
            foreach (float z in new[]{ -.34f, -.06f }) Rod(s, new Vector3(0, .93f, z), new Vector3(0, .84f, z), .008f, Iron);
            // The board, painted green with a cream border, a gold coin on each face.
            s.Block(new Vector3(0, .66f, -.2f), new Vector3(.05f, .36f, .42f), Hex("5E7F6A", .14f));
            Matrix4x4 was = s.place;
            foreach (float side in new[]{ -1f, 1f })
            {
                Raised(s, new Vector3(side * .026f, .66f, -.2f), Vector3.back * side, Vector3.up, .19f, .16f, .006f, .004f, CreamPaint);
                Raised(s, new Vector3(side * .032f, .66f, -.2f), Vector3.back * side, Vector3.up, .165f, .135f, .004f, .003f, Hex("5E7F6A", .14f));
                s.place = was * Matrix4x4.TRS(new Vector3(side * .035f, .66f, -.2f), Quaternion.Euler(0, 0, -side * 90f), Vector3.one);
                s.Lathe(new[]{ V(0, 0), V(.09f, 0), V(.09f, .012f), V(.07f, .016f), V(0, .016f) }, 10, (t, a) => Hex("E2B53F", .5f));
                s.place = was;
            }
        }
        /// <summary>Bunting: a cord across the cell with little pennants in the village's colours.</summary>
        static void DrawBunting(Piece k)
        {
            Sculpt s = k.s;
            Color[] flags = { Hex("C8563E", .06f), Hex("D9BF8A", .04f), ShutterPaint, Hex("FFD95C", .06f), Hex("7FA86A", .06f) };
            float Y(float t) => .94f - Mathf.Sin(t * Mathf.PI) * .08f;
            var cord = new List<Vector3>();
            for (int i = 0; i <= 10; i++) { float t = i / 10f; cord.Add(new Vector3(-.5f + t, Y(t), 0)); }
            s.Tube(cord.ToArray(), t => .008f, 6, t => Hex("E8D4A8", .03f));
            for (int i = 0; i < 7; i++)
            {
                float t = (i + .5f) / 7f, x = -.5f + t, y = Y(t) - .005f, lean = k.Next(-.02f, .02f);
                const float w = .055f, drop = .16f;
                Color c = flags[i % flags.Length];
                Face3(s, new Vector3(x - w, y, .003f), new Vector3(x + w, y, .003f), new Vector3(x + lean, y - drop, .003f), c, Vector3.forward);
                Face3(s, new Vector3(x - w, y, -.003f), new Vector3(x + w, y, -.003f), new Vector3(x + lean, y - drop, -.003f), Shade(c, .92f), Vector3.back);
            }
        }
        /// <summary>A window box for the wall behind: a trough on two brackets, full of flowers and trailing leaves.</summary>
        static void DrawFlowerBox(Piece k)
        {
            Sculpt s = k.s; Stuff m = k.m;
            const float z = -.37f, y = .22f;
            Color box = m.id == "plank" ? PlankA : m.id == "brick" ? Hex("A85A40", .06f) : StoneB;
            s.Block(new Vector3(0, y, z), new Vector3(.86f, .16f, .2f), box);
            if (m.id == "brick")
                for (int r = 0; r < 2; r++)
                    for (int i = 0; i < 4 - r; i++) Raised(s, new Vector3(-.3f + i * .2f + r * .1f, y - .04f + r * .08f, z + .1f), Vector3.right, Vector3.up, .092f, .036f, .014f, .01f, PieceTone(k));
            else if (m.id == "plank") foreach (float yy in new[]{ y - .05f, y + .05f }) s.Block(new Vector3(0, yy, z + .1f), new Vector3(.86f, .03f, .015f), Beam);
            s.Block(new Vector3(0, y + .085f, z), new Vector3(.9f, .03f, .23f), m.id == "brick" ? CreamPaint : m.id == "plank" ? Beam : PaleStone);
            foreach (float x in new[]{ -.3f, .3f }) s.Block(new Vector3(x, y - .12f, -.44f), new Vector3(.03f, .12f, .1f), Quaternion.Euler(35f, 0, 0), Iron);
            s.Pillow(new Vector3(0, y + .08f, z), new Vector3(.4f, .025f, .08f), 3f, 8, 4, d => SoilTop);
            Color[] blooms = { Hex("E0523A", .3f), Hex("F2C23A", .3f), Hex("E88AB0", .3f), Hex("FFFFFF", .3f), Hex("B9A3D6", .3f) };
            for (int i = 0; i < 9; i++)
            {
                var at = new Vector3(-.36f + i * .09f, y + .12f + k.Next(0f, .04f), z + k.Next(-.05f, .05f));
                s.Blob(at + Vector3.down * .02f, new Vector3(.05f, .035f, .05f), 6, 4, k.rng, d => Hex("5E9A3A", .2f), .2f);
                s.Blob(at + Vector3.up * .025f, Vector3.one * .026f, 6, 4, k.rng, d => blooms[i % blooms.Length], .1f);
            }
            for (int i = 0; i < 3; i++)
            {
                float x = -.3f + i * .3f + k.Next(-.05f, .05f);
                var trail = new[]{ new Vector3(x, y + .08f, z + .09f), new Vector3(x + .02f, y, z + .14f), new Vector3(x - .01f, y - .1f, z + .13f) };
                s.Tube(trail, t => .012f, 6, t => Hex("4F7F36", .1f));
                s.Blob(trail[2], new Vector3(.035f, .03f, .02f), 6, 4, k.rng, d => LeafGreen, .2f);
            }
        }
        /// <summary>A square bale of straw, its ends ragged, with two bands of twine.</summary>
        static void DrawHayBale(Piece k)
        {
            Sculpt s = k.s; Stuff m = k.m;
            s.Pillow(new Vector3(0, .24f, 0), new Vector3(.44f, .24f, .27f), 6f, 10, 6, d => Color.Lerp(m.a, m.b, Mathf.Abs(d.x) > .8f ? .65f : .15f + .25f * Mathf.Abs(d.z)));
            for (int i = 0; i < 10; i++)
            {
                float side = i % 2 == 0 ? -1f : 1f;
                var at = new Vector3(side * .44f, k.Next(.06f, .44f), k.Next(-.22f, .22f));
                s.Block(at, new Vector3(.08f, .012f, .012f), Quaternion.Euler(0, k.Next(-30f, 30f), k.Next(-25f, 25f)), m.c);
            }
            Color twine = Hex("B48C44", .05f);
            foreach (float x in new[]{ -.2f, .2f })
            {
                s.Block(new Vector3(x, .485f, 0), new Vector3(.025f, .012f, .52f), twine);
                s.Block(new Vector3(x, .24f, .272f), new Vector3(.025f, .46f, .012f), twine);
                s.Block(new Vector3(x, .24f, -.272f), new Vector3(.025f, .46f, .012f), twine);
            }
        }
        /// <summary>A round of a log on end with its rings on top, an axe bitten into it, split logs and chips beside it.</summary>
        static void DrawChoppingBlock(Piece k)
        {
            Sculpt s = k.s;
            KitLog(k, new Vector3(0, .18f, 0), .36f, .2f, 3, Quaternion.identity);
            Rod(s, new Vector3(.03f, .37f, .02f), new Vector3(.26f, .62f, .16f), .018f, Hex("A0703F", .12f));
            s.Block(new Vector3(.03f, .37f, .01f), new Vector3(.035f, .09f, .13f), Quaternion.Euler(0, -35f, -20f), Iron);
            KitLog(k, new Vector3(-.3f, .06f, .22f), .3f, .055f, 5, Quaternion.Euler(0, 30f, 90f));
            KitLog(k, new Vector3(-.26f, .06f, -.2f), .28f, .05f, 6, Quaternion.Euler(0, -50f, 90f));
            for (int i = 0; i < 6; i++) s.Block(new Vector3(k.Next(-.4f, .4f), .008f, k.Next(-.4f, .4f)), new Vector3(.05f, .014f, .025f), Quaternion.Euler(0, k.Next(0f, 180f), 0), LogEnd);
        }
        /// <summary>A well: a round wall of stones (or bricks) with dark water down in it, two posts carrying a little shingled
        /// roof, a winding drum with its rope and a bucket. A built well can be drunk from.</summary>
        static void DrawWell(Piece k)
        {
            Sculpt s = k.s; Stuff m = k.m;
            const float r = .42f, rim = .68f;
            s.Lathe(new[]{ V(0, 0), V(r, 0), V(r, rim), V(r - .1f, rim) }, 10, (t, a) => m.joint);
            s.Lathe(new[]{ V(r - .1f, rim), V(r - .1f, .12f), V(0, .12f) }, 10, (t, a) => Hex("2E3A3A", .1f));
            s.Lathe(new[]{ V(r - .1f, .3f), V(0, .3f) }, 10, (t, a) => Hex("2F6E72", .85f));
            Matrix4x4 was = s.place;
            float course = m.id == "brick" ? .1f : .23f;
            int count = m.id == "brick" ? 10 : 8;
            for (int row = 0; row * course < rim - .05f; row++)
            {
                float y = row * course + course * .5f, h = Mathf.Min(course, rim - row * course);
                for (int i = 0; i < count; i++)
                {
                    float angle = (i + (row & 1) * .5f) / count * Mathf.PI * 2f, width = 2f * Mathf.PI * r / count;
                    var outward = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle));
                    s.place = was * Matrix4x4.TRS(outward * (r - .01f) + Vector3.up * (row * course + h * .5f), Quaternion.LookRotation(outward), Vector3.one);
                    Color c = PieceTone(k);
                    if (m.id == "stone") s.Pillow(Vector3.zero, new Vector3(width * .5f - .012f, h * .5f - .016f, .05f), 4f, 8, 4, d => d.y > .4f ? Shade(c, 1.07f) : d.y < -.5f ? Shade(c, .86f) : c);
                    else Raised(s, Vector3.zero, Vector3.right, Vector3.up, width * .5f - .008f, h * .5f - .008f, .022f, .018f, c);
                }
            }
            s.place = was * Matrix4x4.Translate(new Vector3(0, rim, 0));
            s.Lathe(new[]{ V(r - .12f, 0), V(r + .04f, 0), V(r + .04f, .05f), V(r - .12f, .05f) }, 10, (t, a) => PaleStone);
            s.place = was;
            // The frame, the drum and its crank, the rope and the bucket.
            foreach (float x in new[]{ -.4f, .4f }) s.Block(new Vector3(x, 1.12f, 0), new Vector3(.08f, 1.16f, .08f), Beam);
            KitLog(k.In("plank"), new Vector3(0, 1.3f, 0), .72f, .065f, 2);
            Rod(s, new Vector3(.4f, 1.3f, 0), new Vector3(.5f, 1.3f, 0), .015f, Iron);
            Rod(s, new Vector3(.5f, 1.3f, 0), new Vector3(.5f, 1.2f, .06f), .015f, Iron);
            Rod(s, new Vector3(0, 1.24f, 0), new Vector3(0, .86f, 0), .01f, Hex("C9A86A", .05f));
            s.place = was * Matrix4x4.Translate(new Vector3(0, .72f, 0));
            s.Lathe(new[]{ V(0, 0), V(.07f, 0), V(.085f, .13f), V(.075f, .13f), V(0, .12f) }, 8, (t, a) => t > .3f && t < .45f ? Iron : PlankA);
            s.place = was;
            Rod(s, new Vector3(-.07f, .86f, 0), new Vector3(.07f, .86f, 0), .008f, Iron);
            Piece roof = k.In("shingle");
            RoofRows(roof, new Vector3(-.54f, 1.64f, .44f), new Vector3(-.54f, 1.64f, -.44f), new Vector3(0, 1.96f, .44f), new Vector3(0, 1.96f, -.44f), 2);
            RoofRows(roof, new Vector3(.54f, 1.64f, -.44f), new Vector3(.54f, 1.64f, .44f), new Vector3(0, 1.96f, -.44f), new Vector3(0, 1.96f, .44f), 2);
            RidgeLine(roof, new Vector3(0, 1.96f, .47f), new Vector3(0, 1.96f, -.47f));
            foreach (float z in new[]{ -.42f, .42f }) Prism(s, new[]{ V(-.5f, 1.64f), V(.5f, 1.64f), V(0, 1.94f) }, z - .015f, z + .015f, Beam);
        }
    }
}
