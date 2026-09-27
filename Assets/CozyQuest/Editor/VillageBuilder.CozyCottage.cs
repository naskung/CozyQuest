using System.Collections.Generic;
using UnityEngine;
using static CozyQuest.Editor.Sculpt;
using Object = UnityEngine.Object;

namespace CozyQuest.Editor
{
    // ---- The cottage in the Cozy Crafted look (VillageBuilder.CozyCrafted.cs): a timber-framed house of cream plaster
    // on a plinth of irregular stones, windows with chunky frames, painted shutters and flower boxes, a round-backed roof
    // of terracotta tiles in four tones with a ridge of rounded caps, gables with a king post and a round attic window,
    // a chimney of stacked stones with a pot, and a little tiled canopy over the door. Every part is drawn over the old
    // boxes, which keep their colliders (the walls, the step, the floor, the chimney) and so the room, the doorway and
    // everything the checks and the cutaway rely on. What the cutaway fades (the roof, the front and right walls, the
    // chimney) is one mesh on the shell; what stays (the plinth, the back and left walls, the floor, the door frame, the
    // beams inside) is another.
    public static partial class VillageBuilder
    {
        // Where the cottage stands (world space, as BuildHouse laid it out).
        const float CottageLeft = -11f, CottageRight = -5f, CottageFront = 2.6f, CottageBack = 7.4f, CottageFloor = .56f, CottageEaves = 3.5f;
        // The roof's round back: from x -11.45 to -4.55 and z 2.05 to 7.95, rising 2.2 m over its middle.
        const float RoofFromX = -11.45f, RoofWidth = 6.9f, RoofBase = 3.45f, RoofRise = 2.2f, RoofFront = 2.05f, RoofBack = 7.95f;
        static float RoofY(float u) => RoofBase + Mathf.Sin(Mathf.Clamp01(u) * Mathf.PI) * RoofRise;
        static float RoofX(float u) => RoofFromX + u * RoofWidth;
        static Color Plaster => ArtPalette.Plaster.Gloss(.04f);
        static Color CottageFrame => ArtPalette.Timber.Gloss(.08f);
        static Color CottageFrameLight => ArtPalette.OakDark.Gloss(.08f);

        /// <summary>A timber from <paramref name="a"/> to <paramref name="b"/>, square in section.</summary>
        static void Timber(Sculpt s, Vector3 a, Vector3 b, float thick, Color colour)
        {
            Vector3 d = b - a;
            if (d.sqrMagnitude < 1e-6f) return;
            Vector3 up = Mathf.Abs(d.normalized.y) > .95f ? Vector3.forward : Vector3.up;
            s.Block((a + b) * .5f, new Vector3(thick, thick, d.magnitude), Quaternion.LookRotation(d.normalized, up), colour);
        }
        /// <summary>One irregular stone: a soft, squarish lump, a little turned.</summary>
        static void Stone(Sculpt s, Vector3 centre, Vector3 half, Color colour, System.Random rng, float turn = 8f)
        {
            Matrix4x4 was = s.place;
            s.place = was * Matrix4x4.TRS(centre, Quaternion.Euler(Range(rng, -turn, turn) * .4f, Range(rng, -turn, turn), Range(rng, -turn, turn) * .4f), Vector3.one);
            s.Pillow(Vector3.zero, half, Range(rng, 2.7f, 3.6f), 8, 5, d => colour);
            s.place = was;
        }
        /// <summary>A course of irregular stones along a line, from <paramref name="low"/> up <paramref name="high"/>,
        /// <paramref name="deep"/> through; stones skip where <paramref name="skip"/> says.</summary>
        static void StoneCourse(Sculpt s, Vector3 a, Vector3 b, float low, float high, float deep, System.Random rng, System.Func<Vector3, bool> skip = null)
        {
            Vector3 along = b - a; float length = along.magnitude; along /= length;
            Vector3 across = Vector3.Cross(Vector3.up, along);
            Color[] stones = { ArtPalette.StonePale.Gloss(.06f), ArtPalette.StoneWarm.Gloss(.06f), ArtPalette.StoneCool.Gloss(.06f) };
            int rows = Mathf.Max(1, Mathf.RoundToInt(high / .24f));
            float course = high / rows;
            for (int row = 0; row < rows; row++)
            {
                float t = row % 2 == 0 ? 0f : Range(rng, .12f, .26f);
                while (t < length)
                {
                    float w = Mathf.Min(Range(rng, .38f, .62f), length - t);
                    Vector3 at = a + along * (t + w * .5f) + across * Range(rng, -.025f, .025f) + Vector3.up * (low + course * (row + .5f));
                    if (w > .12f && (skip == null || !skip(at)))
                    {
                        Vector3 half = new Vector3(w * .47f, course * .47f * Range(rng, .9f, 1.08f), deep * .5f * Range(rng, .9f, 1.1f));
                        Matrix4x4 was = s.place;
                        s.place = was * Matrix4x4.TRS(at, Quaternion.LookRotation(across, Vector3.up), Vector3.one);
                        Stone(s, Vector3.zero, new Vector3(half.z, half.y, half.x), stones[rng.Next(stones.Length)], rng, 5f);
                        s.place = was;
                    }
                    t += w;
                }
            }
        }
        /// <summary>A window facing <paramref name="outward"/>: a chunky frame, a projecting sill, amber panes behind a
        /// cross of glazing bars; with shutters on either side if asked.</summary>
        static void CottageWindow(Sculpt s, Vector3 centre, Vector3 outward, bool shutters, System.Random rng)
        {
            Matrix4x4 was = s.place;
            s.place = was * Matrix4x4.TRS(centre, Quaternion.LookRotation(-outward, Vector3.up), Vector3.one);
            // In the window's own frame: x across, y up, -z out of the wall.
            s.Block(new Vector3(0f, 0f, .02f), new Vector3(.98f, 1.02f, .05f), Quaternion.identity, ArtPalette.Window.Gloss(.55f));
            foreach (float x in new[]{ -.55f, .55f }) s.Block(new Vector3(x, 0f, -.04f), new Vector3(.16f, 1.28f, .16f), Quaternion.identity, CottageFrame);
            s.Block(new Vector3(0f, .6f, -.04f), new Vector3(1.26f, .15f, .16f), Quaternion.identity, CottageFrame);
            s.Block(new Vector3(0f, -.62f, -.1f), new Vector3(1.42f, .1f, .3f), Quaternion.identity, CottageFrameLight);
            s.Block(new Vector3(0f, 0f, -.01f), new Vector3(.07f, 1.02f, .06f), Quaternion.identity, ArtPalette.Oak.Gloss(.08f));
            s.Block(new Vector3(0f, .05f, -.01f), new Vector3(.98f, .07f, .06f), Quaternion.identity, ArtPalette.Oak.Gloss(.08f));
            if (shutters)
                foreach (float side in new[]{ -1f, 1f })
                {
                    // Three boards on a Z of battens, in a soft painted blue.
                    Color paint = ArtPalette.ShutterBlue.Gloss(.1f);
                    for (int i = 0; i < 3; i++) s.Block(new Vector3(side * (.8f + (i - 1) * .13f), 0f, -.08f), new Vector3(.125f, 1.12f, .05f), Quaternion.identity, paint);
                    foreach (float y in new[]{ -.4f, .4f }) s.Block(new Vector3(side * .8f, y, -.12f), new Vector3(.4f, .08f, .04f), Quaternion.identity, Shade(paint, .85f));
                    s.Block(new Vector3(side * .8f, 0f, -.12f), new Vector3(.07f, .86f, .04f), Quaternion.Euler(0f, 0f, side * 34f), Shade(paint, .85f));
                }
            s.place = was;
        }
        /// <summary>A flower box under a window: a planked box of earth with a few round blooms among leaves.</summary>
        static void FlowerBox(Sculpt s, Vector3 centre, Vector3 outward, System.Random rng)
        {
            Matrix4x4 was = s.place;
            s.place = was * Matrix4x4.TRS(centre, Quaternion.LookRotation(-outward, Vector3.up), Vector3.one);
            s.Block(new Vector3(0f, 0f, -.1f), new Vector3(1.3f, .24f, .32f), Quaternion.identity, ArtPalette.Oak.Gloss(.08f));
            s.Block(new Vector3(0f, .11f, -.1f), new Vector3(1.18f, .04f, .24f), Quaternion.identity, ArtPalette.Soil.Gloss(.03f));
            Color[] blooms = { ArtPalette.Campion, ArtPalette.Lavender, ArtPalette.Buttercup, ArtPalette.Daisy };
            for (int i = 0; i < 7; i++)
            {
                var at = new Vector3(-.52f + i * .175f, .2f + Range(rng, 0f, .08f), -.1f + Range(rng, -.06f, .06f));
                s.Blob(at + new Vector3(0f, -.05f, 0f), new Vector3(.1f, .07f, .09f), 7, 4, rng, d => ArtPalette.StemLeaf.Gloss(.06f), .1f);
                if (i % 2 == 0) s.Blob(at + Vector3.up * .06f, Vector3.one * .062f, 7, 4, rng, d => blooms[(i / 2) % blooms.Length].Gloss(.08f), .08f);
            }
            s.place = was;
        }

        /// <summary>Draws the cottage in the Cozy Crafted look over the old boxes (see the file's head).</summary>
        static void CraftCottage()
        {
            Transform cottage = parent.Find("Timber cottage"), shell = cottage ? cottage.Find("Cottage shell") : null;
            if (!shell) return;
            var rng = new System.Random(8031);
            Sculpt stays = Crafted(4101), fades = Crafted(4102);

            // ---- What stays: the plinth, the step, the floor, the back and left walls, the door frame, the beams inside.
            StoneCourse(stays, new Vector3(-11.18f, 0f, 2.42f), new Vector3(-4.82f, 0f, 2.42f), 0f, .5f, .26f, rng, at => Mathf.Abs(at.x + 8f) < 1.02f);
            StoneCourse(stays, new Vector3(-4.82f, 0f, 7.58f), new Vector3(-11.18f, 0f, 7.58f), 0f, .5f, .26f, rng);
            StoneCourse(stays, new Vector3(-11.18f, 0f, 7.5f), new Vector3(-11.18f, 0f, 2.5f), 0f, .5f, .26f, rng);
            StoneCourse(stays, new Vector3(-4.82f, 0f, 2.5f), new Vector3(-4.82f, 0f, 7.5f), 0f, .5f, .26f, rng);
            Stone(stays, new Vector3(-8f, .13f, 2f), new Vector3(1.02f, .13f, .5f), ArtPalette.StonePale.Gloss(.06f), rng, 2f);
            for (int i = 0; i < 8; i++)
            {
                float z = 2.88f + i * .535f;
                stays.Block(new Vector3(-8f, .535f, z), new Vector3(5.5f, .05f, .52f), Quaternion.identity, Shade(ArtPalette.Oak, Range(rng, .88f, 1.04f)).Gloss(.08f));
            }
            stays.Block(new Vector3(-8f, 2f, 7.275f), new Vector3(6f, 3f, .25f), Quaternion.identity, Plaster);
            stays.Block(new Vector3(-10.875f, 2f, 5f), new Vector3(.25f, 3f, 4.3f), Quaternion.identity, Plaster);
            // The frame inside the back and left walls, which shows once the shell fades.
            foreach (float x in new[]{ -10.72f, -8f, -5.28f }) Timber(stays, new Vector3(x, .56f, 7.1f), new Vector3(x, 3.45f, 7.1f), .16f, CottageFrame);
            foreach (float y in new[]{ .66f, 3.36f }) Timber(stays, new Vector3(-10.8f, y, 7.1f), new Vector3(-5.2f, y, 7.1f), .14f, CottageFrame);
            foreach (float z in new[]{ 3f, 5f, 7f }) Timber(stays, new Vector3(-10.72f, .56f, z), new Vector3(-10.72f, 3.45f, z), .16f, CottageFrame);
            foreach (float z in new[]{ 4.1f, 6f }) Timber(stays, new Vector3(-10.8f, 3.38f, z), new Vector3(-5.2f, 3.38f, z), .2f, CottageFrameLight);
            // The chimney breast inside: stacked stone up the back wall behind the hearth.
            StoneCourse(stays, new Vector3(-10.1f, 0f, 6.92f), new Vector3(-8.9f, 0f, 6.92f), 1.3f, 2.2f, .36f, rng);
            // The door frame.
            foreach (float x in new[]{ -8.6f, -7.4f }) Timber(stays, new Vector3(x, .56f, 2.72f), new Vector3(x, 2.7f, 2.72f), .2f, CottageFrame);
            Timber(stays, new Vector3(-8.82f, 2.72f, 2.7f), new Vector3(-7.18f, 2.72f, 2.7f), .22f, CottageFrame);

            // ---- What fades: the front and right walls with their framing, the windows, the roof, the gables, the chimney.
            fades.Block(new Vector3(-9.825f, 2f, 2.725f), new Vector3(2.35f, 3f, .25f), Quaternion.identity, Plaster);
            fades.Block(new Vector3(-6.175f, 2f, 2.725f), new Vector3(2.35f, 3f, .25f), Quaternion.identity, Plaster);
            fades.Block(new Vector3(-8f, 3.14f, 2.725f), new Vector3(1.3f, .72f, .25f), Quaternion.identity, Plaster);
            fades.Block(new Vector3(-5.125f, 2f, 5f), new Vector3(.25f, 3f, 4.3f), Quaternion.identity, Plaster);
            // The front's frame: corner and door posts, sill and top plate, a rail under the windows, studs beside them.
            const float face = 2.55f;
            foreach (float x in new[]{ -10.94f, -8.7f, -7.3f, -5.06f }) Timber(fades, new Vector3(x, .5f, face), new Vector3(x, 3.48f, face), .18f, CottageFrame);
            Timber(fades, new Vector3(-11f, .6f, face), new Vector3(-8.7f, .6f, face), .16f, CottageFrame);
            Timber(fades, new Vector3(-7.3f, .6f, face), new Vector3(-5f, .6f, face), .16f, CottageFrame);
            Timber(fades, new Vector3(-11.02f, 3.42f, face), new Vector3(-4.98f, 3.42f, face), .18f, CottageFrame);
            foreach (float x in new[]{ -10f, -6f })
            {
                Timber(fades, new Vector3(x - 1.1f, 1.3f, face), new Vector3(x + 1.1f, 1.3f, face), .14f, CottageFrame);
                foreach (float side in new[]{ -1f, 1f }) Timber(fades, new Vector3(x + side * .74f, 1.3f, face), new Vector3(x + side * .74f, 3.42f, face), .13f, CottageFrame);
            }
            // Braces from the corners, the way a timber frame is stiffened.
            Timber(fades, new Vector3(-10.9f, .62f, face), new Vector3(-10.35f, 1.28f, face), .12f, CottageFrame);
            Timber(fades, new Vector3(-5.1f, .62f, face), new Vector3(-5.65f, 1.28f, face), .12f, CottageFrame);
            // The right wall's frame (it faces the camera too).
            const float rightFace = -4.95f;
            foreach (float z in new[]{ 2.7f, 5.05f, 7.3f }) Timber(fades, new Vector3(rightFace, .5f, z), new Vector3(rightFace, 3.48f, z), .18f, CottageFrame);
            Timber(fades, new Vector3(rightFace, .6f, 2.62f), new Vector3(rightFace, .6f, 7.38f), .16f, CottageFrame);
            Timber(fades, new Vector3(rightFace, 3.42f, 2.6f), new Vector3(rightFace, 3.42f, 7.4f), .18f, CottageFrame);
            Timber(fades, new Vector3(rightFace, 1.3f, 2.7f), new Vector3(rightFace, 1.3f, 7.3f), .14f, CottageFrame);
            Timber(fades, new Vector3(rightFace, .62f, 7.25f), new Vector3(rightFace, 1.28f, 6.7f), .12f, CottageFrame);
            // Windows: two on the front with shutters and flower boxes, two on the right.
            foreach (float x in new[]{ -10f, -6f })
            {
                CottageWindow(fades, new Vector3(x, 2f, 2.56f), Vector3.back, true, rng);
                FlowerBox(fades, new Vector3(x, 1.2f, 2.52f), Vector3.back, rng);
            }
            foreach (float z in new[]{ 4.2f, 5.9f }) CottageWindow(fades, new Vector3(-4.98f, 2f, z), Vector3.right, false, rng);
            FlowerBox(fades, new Vector3(-4.94f, 1.2f, 5.9f), Vector3.right, rng);

            // The roof: a solid round back, tiles over it in four tones, rounded ridge caps, bargeboards on the gable edges.
            const int arcs = 18;
            Color under = ArtPalette.RoofTrim.Gloss(.08f);
            var top = new int[arcs + 1, 2]; var low = new int[arcs + 1, 2];
            for (int i = 0; i <= arcs; i++)
            {
                float u = i / (float)arcs;
                for (int e = 0; e < 2; e++)
                {
                    float z = e == 0 ? RoofFront : RoofBack;
                    top[i, e] = fades.Point(new Vector3(RoofX(u), RoofY(u) + .02f, z), under);
                    low[i, e] = fades.Point(new Vector3(RoofX(u), RoofY(u) - .14f, z), under);
                }
            }
            for (int i = 0; i < arcs; i++)
            {
                fades.Quad(top[i, 0], top[i, 1], top[i + 1, 1], top[i + 1, 0]);
                fades.Quad(low[i, 0], low[i + 1, 0], low[i + 1, 1], low[i, 1]);
                fades.Quad(top[i, 0], top[i + 1, 0], low[i + 1, 0], low[i, 0]);
                fades.Quad(top[i, 1], low[i, 1], low[i + 1, 1], top[i + 1, 1]);
            }
            // Four clays close in tone (the aged one only now and then), so the roof reads as one warm terracotta, varied.
            Color[] clay = { ArtPalette.RoofRed, ArtPalette.ClaySun, ArtPalette.ClayRose, ArtPalette.Clay, ArtPalette.RoofRed, ArtPalette.ClaySun, ArtPalette.ClayAged };
            const int rows = 17, columns = 13;
            for (int row = 0; row < rows; row++)
            {
                float u = (row + .5f) / rows;
                float slope = Mathf.Atan(Mathf.Cos(u * Mathf.PI) * Mathf.PI * RoofRise / RoofWidth) * Mathf.Rad2Deg;
                for (int col = 0; col < columns; col++)
                {
                    float z = RoofFront + .2f + col * .465f + (row % 2) * .12f;
                    if (z > RoofBack - .15f) continue;
                    // A mossy tile here and there on the lower courses.
                    Color tone = row < 3 || row > rows - 4 ? (rng.NextDouble() < .12 ? Color.Lerp(clay[rng.Next(clay.Length)], ArtPalette.StoneMoss, .45f) : clay[rng.Next(clay.Length)]) : clay[rng.Next(clay.Length)];
                    fades.Block(new Vector3(RoofX(u), RoofY(u) + .07f, z), new Vector3(.58f, .09f, .47f),
                        Quaternion.Euler(Range(rng, -2f, 2f), Range(rng, -2.5f, 2.5f), slope + Range(rng, -2f, 2f)), tone.Gloss(.12f));
                }
            }
            for (float z = RoofFront + .1f; z < RoofBack; z += .42f)
            {
                fades.At(new Vector3(-8f, RoofY(.5f) + .1f, z + .2f), Quaternion.Euler(90f, 0f, 0f));
                fades.Lathe(new[]{ V(0f, -.21f), V(.14f, -.21f), V(.15f, -.16f), V(.15f, .16f), V(.14f, .21f), V(0f, .21f) }, 8, (t, a) => ArtPalette.RoofRed.Gloss(.12f));
                fades.At(Matrix4x4.identity);
            }
            foreach (float z in new[]{ RoofFront - .02f, RoofBack + .02f })
                for (int i = 0; i < arcs; i++)
                {
                    float u0 = i / (float)arcs, u1 = (i + 1) / (float)arcs;
                    Timber(fades, new Vector3(RoofX(u0), RoofY(u0) - .02f, z), new Vector3(RoofX(u1), RoofY(u1) - .02f, z), .13f, CottageFrameLight);
                }
            // The gables over the front and back walls: plaster under the round of the roof, a tie beam, a king post and
            // two struts, and the round attic window at the front.
            foreach (float z in new[]{ CottageFront + .02f, CottageBack - .02f })
            {
                int centre = fades.Point(new Vector3(-8f, CottageEaves - .05f, z), Plaster);
                var arc = new int[arcs + 1];
                for (int i = 0; i <= arcs; i++)
                {
                    float u = Mathf.Lerp(.08f, .92f, i / (float)arcs);
                    arc[i] = fades.Point(new Vector3(RoofX(u), Mathf.Max(RoofY(u) - .12f, CottageEaves - .05f), z), Plaster);
                }
                for (int i = 0; i < arcs; i++)
                {
                    fades.Triangle(centre, arc[i + 1], arc[i]);
                    fades.Triangle(centre, arc[i], arc[i + 1]);
                }
                float f = z < 5f ? -.09f : .09f;
                Timber(fades, new Vector3(-10.9f, 3.52f, z + f), new Vector3(-5.1f, 3.52f, z + f), .16f, CottageFrame);
                Timber(fades, new Vector3(-8f, 3.52f, z + f), new Vector3(-8f, RoofY(.5f) - .2f, z + f), .15f, CottageFrame);
                foreach (float s in new[]{ -1f, 1f }) Timber(fades, new Vector3(-8f + s * .12f, 3.62f, z + f), new Vector3(-8f + s * 1.35f, RoofY(.5f - s * .2f) - .25f, z + f), .12f, CottageFrame);
            }
            fades.At(new Vector3(-8.72f, 4.42f, CottageFront - .06f), Quaternion.Euler(90f, 0f, 0f));
            fades.Lathe(new[]{ V(0f, -.06f), V(.3f, -.06f), V(.36f, -.02f), V(.36f, .04f), V(.3f, .07f), V(0f, .07f) }, 10, (t, a) => t > .2f && t < .8f ? CottageFrame : ArtPalette.Window.Gloss(.55f));
            fades.At(Matrix4x4.identity);
            fades.At(new Vector3(-7.28f, 4.42f, CottageFront - .06f), Quaternion.Euler(90f, 0f, 0f));
            fades.Lathe(new[]{ V(0f, -.06f), V(.3f, -.06f), V(.36f, -.02f), V(.36f, .04f), V(.3f, .07f), V(0f, .07f) }, 10, (t, a) => t > .2f && t < .8f ? CottageFrame : ArtPalette.Window.Gloss(.55f));
            fades.At(Matrix4x4.identity);

            // The chimney: stacked stones rising through the roof at the back, a cap stone and a terracotta pot.
            for (int course = 0; course < 11; course++)
            {
                float y = 3.1f + course * .29f, shrink = course * .008f;
                foreach (float dx in new[]{ -.22f, .22f }) foreach (float dz in new[]{ -.23f, .23f })
                {
                    if ((course + (dx > 0 ? 1 : 0) + (dz > 0 ? 1 : 0)) % 2 == 0) continue;
                    Stone(fades, new Vector3(-9.5f + dx * (1f - shrink), y, 6.3f + dz * (1f - shrink)), new Vector3(.24f, .15f, .25f), (rng.NextDouble() < .5 ? ArtPalette.StoneWarm : ArtPalette.StonePale).Gloss(.06f), rng, 4f);
                }
                fades.Block(new Vector3(-9.5f, y, 6.3f), new Vector3(.74f - shrink, .27f, .78f - shrink), Quaternion.identity, ArtPalette.StoneCool.Gloss(.06f));
            }
            Stone(fades, new Vector3(-9.5f, 6.34f, 6.3f), new Vector3(.52f, .09f, .54f), ArtPalette.StonePale.Gloss(.06f), rng, 2f);
            fades.At(new Vector3(-9.42f, 6.4f, 6.26f), Quaternion.identity);
            fades.Lathe(new[]{ V(.16f, 0f), V(.15f, .22f), V(.19f, .26f), V(.19f, .31f), V(.13f, .32f), V(.12f, .1f) }, 8, (t, a) => ArtPalette.Clay.Gloss(.1f));
            fades.At(Matrix4x4.identity);

            // A little tiled canopy over the door on two curved brackets.
            foreach (float x in new[]{ -8.85f, -7.15f }) Timber(fades, new Vector3(x, 2.86f, 2.52f), new Vector3(x, 3.2f, 1.98f), .11f, CottageFrameLight);
            foreach (float s in new[]{ -1f, 1f })
                for (int i = 0; i < 3; i++)
                    fades.Block(new Vector3(-8f + s * (.24f + i * .26f), 3.32f - i * .09f, 2.2f), new Vector3(.3f, .07f, .78f), Quaternion.Euler(0f, 0f, -s * 20f), clay[rng.Next(clay.Length)].Gloss(.12f));
            fades.At(new Vector3(-8f, 3.4f, 2.2f), Quaternion.Euler(90f, 0f, 0f));
            fades.Lathe(new[]{ V(0f, -.4f), V(.08f, -.4f), V(.08f, .4f), V(0f, .4f) }, 8, (t, a) => ArtPalette.RoofRed.Gloss(.12f));
            fades.At(Matrix4x4.identity);

            // Out with the old boxes' drawing (their colliders stay), in with the two crafted meshes.
            foreach (Transform child in shell)
                if (child.name is "Right plaster wall" or "Front wall left" or "Front wall right" or "Door header" or "Soft terracotta roof" or "Roof ridge"
                    or "Chimney" or "Chimney cap" or "Corner beam" or "Crossbeam" or "Window frame" or "Amber window" or "Window mullion" or "Flower box"
                    or "Round attic window" or "Attic window rim" or "Rounded roof tile") Undraw(child.gameObject);
            var flowers = new List<GameObject>();
            foreach (Transform child in shell) if (child.name == "Wildflower") flowers.Add(child.gameObject);
            foreach (GameObject go in flowers) Object.DestroyImmediate(go);
            foreach (Transform child in cottage)
                if (child.name is "Stone footing" or "Wooden floor" or "Back plaster wall" or "Left plaster wall" or "Front step" or "Door jamb" or "Door lintel"
                    or "Chimney breast" or "Ceiling beam") Undraw(child.gameObject);
            Transform craft = FreshArt(shell, ArtGroup);
            MeshObject("Cottage walls and roof", SaveMesh("Cottage crafted shell", fades.Build("Cottage crafted shell")), Vector3.zero, Vector3.one, CraftMat, craft);
            Transform masonry = FreshArt(cottage, "Cottage masonry");
            MeshObject("Cottage plinth and frame", SaveMesh("Cottage crafted base", stays.Build("Cottage crafted base")), Vector3.zero, Vector3.one, CraftMat, masonry);
            cottage.GetComponent<BuildingCutaway>().shell = shell.GetComponentsInChildren<Renderer>();
        }
    }
}
