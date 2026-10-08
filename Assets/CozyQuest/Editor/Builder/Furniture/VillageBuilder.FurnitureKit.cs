using UnityEngine;
using static CozyQuest.Editor.Sculpt;

namespace CozyQuest.Editor
{
    // The furniture kit: whole chests, cupboards, shelves, tables, chairs, beds, huts, fences, lamp posts, planters and
    // carts, each with enough to choose (size, wood, paint, style, what is on it) that every design comes out its own.
    public static partial class VillageBuilder
    {
        /// <summary>A barrel-vaulted lid of staves over a w-wide box, springing at y from a d-deep body.</summary>
        static void FVault(float y, float w, float d, float rise, Color col, int staves = 6)
        {
            float r = d * .5f;
            for (int k = 0; k < staves; k++)
            {
                float a = Mathf.Lerp(-78f, 78f, (k + .5f) / staves), rad = a * Mathf.Deg2Rad;
                var at = new Vector3(0f, y + rise * Mathf.Cos(rad), r * Mathf.Sin(rad));
                FPlank(at, new Vector3(w, .035f, Mathf.PI * r / staves * 1.08f), col, 0f, a);
            }
            foreach (float x in new[]{ -1f, 1f }) FBox(new Vector3(x * (w * .5f - .012f), y, 0f), new Vector3(.028f, rise * 2f, d * .98f), Shade(col, .9f), 0f, 2.4f);
        }
        /// <summary>A chest: body, a flat or vaulted lid, iron straps, a lock, side handles, and feet or studs if asked.</summary>
        static void FChest(float w, float h, float d, Color body, Color lid, Color metal, bool dome = false, int straps = 2, bool feet = false, bool studs = false, float y0 = 0f)
        {
            float foot = feet ? .07f : 0f;
            if (feet) foreach (float x in new[]{ -1f, 1f }) foreach (float z in new[]{ -1f, 1f })
                FBlob(new Vector3(x * (w * .5f - .07f), y0 + .035f, z * (d * .5f - .07f)), new Vector3(.055f, .04f, .055f), Shade(body, .7f), 8, 5);
            float bodyH = h * (dome ? .64f : .8f), lidY = y0 + foot + bodyH;
            FBox(new Vector3(0f, y0 + foot + bodyH * .5f, 0f), new Vector3(w, bodyH, d), body, 0f, 5.5f);
            for (int i = 1; i < 3; i++) FBox(new Vector3(0f, y0 + foot + bodyH * i / 3f, -d * .5f), new Vector3(w * .95f, .012f, .012f), Shade(body, .72f), 0f, 6f);
            if (dome) FVault(lidY, w + .02f, d + .02f, h - bodyH, lid);
            else FBox(new Vector3(0f, lidY + (h - bodyH) * .5f, 0f), new Vector3(w + .04f, h - bodyH, d + .04f), lid, 0f, 5f);
            for (int i = 0; i < straps; i++)
            {
                float x = straps == 1 ? 0f : Mathf.Lerp(-w * .36f, w * .36f, i / (float)(straps - 1));
                FBox(new Vector3(x, y0 + foot + bodyH * .5f, -d * .5f - .006f), new Vector3(.045f, bodyH, .014f), metal, 0f, 6f);
                if (dome)
                {
                    var arc = new Vector3[9];
                    for (int k = 0; k < arc.Length; k++) { float a = Mathf.Lerp(-90f, 90f, k / 8f) * Mathf.Deg2Rad; arc[k] = new Vector3(x, lidY + (h - bodyH + .02f) * Mathf.Cos(a), (d * .5f + .02f) * Mathf.Sin(a)); }
                    FCurve(arc, .014f, metal, 5, false);
                }
                else FBox(new Vector3(x, y0 + h + foot + .004f, 0f), new Vector3(.045f, .014f, d + .05f), metal, 0f, 6f);
                if (studs) for (int k = 0; k < 4; k++) FBlob(new Vector3(x, y0 + foot + bodyH * (.18f + k * .22f), -d * .5f - .014f), Vector3.one * .012f, FP.Brass, 6, 3);
            }
            FBox(new Vector3(0f, lidY - .04f, -d * .5f - .016f), new Vector3(.09f, .11f, .02f), FP.Brass, 0f, 5f);
            FBox(new Vector3(0f, lidY - .055f, -d * .5f - .028f), new Vector3(.014f, .03f, .006f), FP.Ink, 0f, 6f);
            foreach (float x in new[]{ -1f, 1f })
                FCurve(new[]{ new Vector3(x * w * .5f, lidY - .07f, -.07f), new Vector3(x * (w * .5f + .05f), lidY - .1f, 0f), new Vector3(x * w * .5f, lidY - .07f, .07f) }, .011f, metal, 5);
        }
        /// <summary>A cupboard: a carcass, a top, doors (panelled or glazed) over drawers, knobs, feet or legs.</summary>
        static void FCupboard(float w, float h, float d, Color body, Color trim, int doors, int drawers, bool glass = false, bool legs = false, Color? knob = null, float drawerShare = .3f)
        {
            float foot = legs ? .12f : .04f;
            if (legs) FLegs(w, d, foot + .02f, .03f, trim, true, .07f);
            else FBox(new Vector3(0f, foot * .5f, 0f), new Vector3(w * .96f, foot, d * .96f), Shade(trim, .8f), 0f, 5f);
            float bodyH = h - foot - .05f;
            FBox(new Vector3(0f, foot + bodyH * .5f, 0f), new Vector3(w, bodyH, d), body, 0f, 6f);
            FBox(new Vector3(0f, h - .025f, 0f), new Vector3(w + .06f, .05f, d + .05f), trim, 0f, 5f);
            Color handle = knob ?? FP.Brass;
            float front = -d * .5f - .01f, drawerH = drawers > 0 ? bodyH * drawerShare : 0f;
            for (int i = 0; i < drawers; i++)
            {
                float each = drawerH / drawers, y = foot + each * (i + .5f);
                FBox(new Vector3(0f, y, front), new Vector3(w * .9f, each * .84f, .02f), Shade(body, 1.05f), 0f, 6f);
                FBlob(new Vector3(0f, y, front - .02f), Vector3.one * .018f, handle, 6, 4);
            }
            float doorH = bodyH - drawerH, doorY = foot + drawerH + doorH * .5f;
            for (int i = 0; i < doors; i++)
            {
                float each = w * .92f / doors, x = -w * .46f + each * (i + .5f);
                FBox(new Vector3(x, doorY, front), new Vector3(each * .94f, doorH * .92f, .022f), Shade(body, 1.04f), 0f, 6f);
                FBox(new Vector3(x, doorY, front - .012f), new Vector3(each * .7f, doorH * .74f, .012f), glass ? FP.Glass : Shade(body, .9f), 0f, 6f);
                if (glass) FBox(new Vector3(x, doorY, front - .02f), new Vector3(.016f, doorH * .74f, .006f), trim, 0f, 6f);
                FBlob(new Vector3(x + (i % 2 == 0 ? each * .36f : -each * .36f), doorY, front - .025f), Vector3.one * .016f, handle, 6, 4);
            }
        }
        /// <summary>Open shelves between two sides, `count` boards up to h; returns each shelf's top.</summary>
        static float[] FShelves(float w, float h, float d, Color wood, int count, bool back = true, float bottom = .06f)
        {
            foreach (float x in new[]{ -1f, 1f }) FPlank(new Vector3(x * (w * .5f - .02f), h * .5f, 0f), new Vector3(.04f, h, d), wood);
            if (back) FBox(new Vector3(0f, h * .5f, d * .5f - .012f), new Vector3(w - .06f, h - .02f, .02f), Shade(wood, .82f), 0f, 6f);
            FPlank(new Vector3(0f, h - .02f, 0f), new Vector3(w + .04f, .04f, d + .03f), wood);
            var tops = new float[count];
            for (int i = 0; i < count; i++)
            {
                float y = Mathf.Lerp(bottom, h - .26f, count == 1 ? 0f : i / (float)(count - 1));
                FPlank(new Vector3(0f, y, 0f), new Vector3(w - .06f, .03f, d - .02f), wood);
                tops[i] = y + .015f;
            }
            return tops;
        }
        /// <summary>A table. Style 0 square legs, 1 turned legs, 2 trestle ends, 3 a round top on one turned pedestal.</summary>
        static void FTable(float w, float h, float d, Color top, Color legs, int style = 0, int boards = 4)
        {
            if (style == 3)
            {
                FLathe(new Vector3(0f, h - .04f, 0f), new[]{ V(0, 0), V(w * .5f, 0), V(w * .5f + .01f, .02f), V(w * .5f, .04f), V(0, .04f) }, top, 24);
                FLeg(new Vector3(0f, .05f, 0f), h - .09f, .05f, legs);
                foreach (float a in new[]{ 0f, 120f, 240f }) FPlank(Quaternion.Euler(0f, a, 0f) * new Vector3(0f, .03f, .16f), new Vector3(.06f, .05f, .34f), legs, a);
                return;
            }
            FTop(new Vector3(0f, h - .025f, 0f), w, d, .05f, top, boards);
            FBox(new Vector3(0f, h - .09f, 0f), new Vector3(w - .12f, .08f, d - .12f), Shade(legs, .95f), 0f, 6f);
            if (style == 2)
            {
                foreach (float x in new[]{ -1f, 1f })
                {
                    FPlank(new Vector3(x * (w * .5f - .14f), (h - .1f) * .5f, 0f), new Vector3(.07f, h - .1f, .09f), legs);
                    FPlank(new Vector3(x * (w * .5f - .14f), .04f, 0f), new Vector3(.1f, .08f, d * .9f), legs);
                }
                FPlank(new Vector3(0f, h * .3f, 0f), new Vector3(w - .3f, .06f, .06f), legs);
            }
            else FLegs(w, d, h - .05f, .035f, legs, style == 1, .08f);
        }
        /// <summary>A chair: seat, legs, and a back of slats (0), a ladder (1), spindles (2) or a padded board (3); a cushion.</summary>
        static void FChair(Color wood, int back, Color? cushion = null, float seat = .45f, float w = .44f, float d = .42f, float backH = .5f)
        {
            FLegs(w, d, seat - .03f, .025f, wood, back == 2, .04f);
            FPlank(new Vector3(0f, seat - .015f, 0f), new Vector3(w, .04f, d), wood);
            if (cushion.HasValue) FCloth(new Vector3(0f, seat + .025f, -.01f), new Vector3(w * .9f, .05f, d * .88f), cushion.Value);
            foreach (float x in new[]{ -1f, 1f }) FPlank(new Vector3(x * (w * .5f - .03f), seat + backH * .5f, d * .5f - .03f), new Vector3(.04f, backH, .04f), wood);
            float top = seat + backH;
            switch (back)
            {
                case 0: for (int i = 0; i < 3; i++) FPlank(new Vector3((i - 1) * w * .24f, seat + backH * .5f, d * .5f - .03f), new Vector3(.06f, backH * .9f, .02f), wood); break;
                case 1: for (int i = 0; i < 3; i++) FPlank(new Vector3(0f, seat + backH * (.35f + i * .27f), d * .5f - .03f), new Vector3(w - .06f, .05f, .025f), wood); break;
                case 2: for (int i = 0; i < 5; i++) FCyl(new Vector3((i - 2) * w * .16f, seat, d * .5f - .03f), backH, .011f, wood, 6); break;
                default: FCloth(new Vector3(0f, seat + backH * .55f, d * .5f - .02f), new Vector3(w * .92f, backH * .75f, .06f), cushion ?? FP.Cloth); break;
            }
            FPlank(new Vector3(0f, top, d * .5f - .03f), new Vector3(w + .02f, .05f, .05f), wood);
        }
        /// <summary>A bench, with a back if asked.</summary>
        static void FBench(float w, float h, float d, Color wood, bool back = false, Color? cushion = null)
        {
            FTop(new Vector3(0f, h - .02f, 0f), w, d, .04f, wood, 3);
            foreach (float x in new[]{ -1f, 1f })
            {
                FPlank(new Vector3(x * (w * .5f - .1f), (h - .04f) * .5f, 0f), new Vector3(.06f, h - .04f, d * .85f), wood);
                if (back) FPlank(new Vector3(x * (w * .5f - .1f), h + .22f, d * .5f - .03f), new Vector3(.05f, .44f, .05f), wood);
            }
            FPlank(new Vector3(0f, h * .3f, 0f), new Vector3(w - .24f, .05f, .05f), wood);
            if (back) for (int i = 0; i < 2; i++) FPlank(new Vector3(0f, h + .16f + i * .2f, d * .5f - .03f), new Vector3(w - .08f, .08f, .03f), wood);
            if (cushion.HasValue) FCloth(new Vector3(0f, h + .03f, 0f), new Vector3(w - .1f, .06f, d * .85f), cushion.Value);
        }
        /// <summary>A bed along z (its head at +z): frame, mattress, quilt, pillow, a head and foot board, and posts if asked.</summary>
        static void FBed(float w, float l, Color frame, Color quilt, Color pillow, float head = .75f, float foot = .45f, float posts = 0f, Color? stripe = null)
        {
            FLegs(w, l, .22f, .04f, frame, false, .05f);
            foreach (float x in new[]{ -1f, 1f }) FPlank(new Vector3(x * (w * .5f - .03f), .28f, 0f), new Vector3(.05f, .14f, l - .08f), frame);
            FBox(new Vector3(0f, .36f, 0f), new Vector3(w - .06f, .16f, l - .1f), FP.Linen, 0f, 3.2f);
            FCloth(new Vector3(0f, .46f, -l * .1f), new Vector3(w - .02f, .07f, l * .72f), quilt, stripe, 4f);
            FCloth(new Vector3(0f, .46f, l * .5f - .24f), new Vector3(w * .7f, .12f, .26f), pillow);
            FPlank(new Vector3(0f, head * .5f, l * .5f - .03f), new Vector3(w + .04f, head, .06f), frame);
            FPlank(new Vector3(0f, foot * .5f, -l * .5f + .03f), new Vector3(w + .04f, foot, .06f), frame);
            if (posts > 0f) foreach (float x in new[]{ -1f, 1f }) foreach (float z in new[]{ -1f, 1f })
                FLeg(new Vector3(x * (w * .5f + .01f), 0f, z * (l * .5f - .03f)), posts, .03f, frame);
        }
        /// <summary>A little hut: plank or log walls, a door on the front, a pitched roof, an optional window.</summary>
        static void FHut(float w, float d, float walls, float rise, Color wall, Color roof, Color door, bool window = true, bool logs = false)
        {
            FBox(new Vector3(0f, .04f, 0f), new Vector3(w + .04f, .08f, d + .04f), FP.StoneDark, 0f, 4f);
            if (logs) for (float y = .12f; y < walls; y += .12f) { FLying(new Vector3(0f, y, -d * .5f), w, .06f, Shade(wall, Range(fr, .9f, 1.05f))); FLying(new Vector3(0f, y, d * .5f), w, .06f, Shade(wall, Range(fr, .9f, 1.05f)));
                    FLying(new Vector3(-w * .5f, y, 0f), d, .06f, wall, 2); FLying(new Vector3(w * .5f, y, 0f), d, .06f, wall, 2); }
            else
            {
                FBox(new Vector3(0f, walls * .5f + .08f, 0f), new Vector3(w, walls, d), wall, 0f, 6f);
                for (float x = -w * .5f + .1f; x < w * .5f; x += .2f) FBox(new Vector3(x, walls * .5f + .08f, -d * .5f - .004f), new Vector3(.012f, walls, .008f), Shade(wall, .8f), 0f, 6f);
            }
            FGable(new Vector3(0f, walls + .08f, 0f), w + .16f, d + .16f, rise, roof);
            FGableEnds(w, d, walls + .08f, rise, wall);
            FBox(new Vector3(0f, .08f + walls * .38f, -d * .5f - .012f), new Vector3(w * .32f, walls * .72f, .03f), door, 0f, 6f);
            FBlob(new Vector3(w * .1f, .08f + walls * .38f, -d * .5f - .03f), Vector3.one * .015f, FP.Brass, 6, 4);
            if (window) { FBox(new Vector3(w * .32f, .08f + walls * .6f, -d * .5f - .01f), new Vector3(.18f, .16f, .02f), FP.Glow, 0f, 6f);
                FBox(new Vector3(w * .32f, .08f + walls * .6f, -d * .5f - .018f), new Vector3(.2f, .018f, .01f), door, 0f, 6f); }
        }
        /// <summary>The two triangles closing a pitched roof's ends (the ridge runs along x).</summary>
        static void FGableEnds(float w, float d, float y, float rise, Color col)
        {
            FAt(Vector3.zero, Quaternion.identity);
            foreach (float x in new[]{ -w * .5f, w * .5f })
            {
                Vector3 a = new Vector3(x, y, -d * .5f), b = new Vector3(x, y, d * .5f), c = new Vector3(x, y + rise, 0f);
                fx.Facet(a, c, b, col); fx.Facet(b, c, a, col);
            }
        }
        /// <summary>Four posts and a roof over them: a shelter, a pavilion, a canopy.</summary>
        static void FShelter(float w, float d, float h, float rise, Color post, Color roof, bool turned = false)
        {
            foreach (float x in new[]{ -1f, 1f }) foreach (float z in new[]{ -1f, 1f })
            {
                if (turned) FLeg(new Vector3(x * (w * .5f - .06f), 0f, z * (d * .5f - .06f)), h, .05f, post);
                else FPlank(new Vector3(x * (w * .5f - .06f), h * .5f, z * (d * .5f - .06f)), new Vector3(.09f, h, .09f), post);
                FBox(new Vector3(x * (w * .5f - .06f), .03f, z * (d * .5f - .06f)), new Vector3(.16f, .06f, .16f), FP.Stone, 0f, 3f);
            }
            foreach (float z in new[]{ -1f, 1f }) FPlank(new Vector3(0f, h, z * (d * .5f - .06f)), new Vector3(w, .08f, .08f), post);
            FGable(new Vector3(0f, h + .04f, 0f), w + .18f, d + .2f, rise, roof);
        }
        /// <summary>A section of picket or rail fence along x.</summary>
        static void FFence(float w, float h, Color wood, bool pickets = true)
        {
            foreach (float x in new[]{ -1f, 1f }) FPlank(new Vector3(x * (w * .5f - .05f), h * .55f, 0f), new Vector3(.08f, h * 1.1f, .08f), Shade(wood, .88f));
            foreach (float y in new[]{ .3f, .75f }) FPlank(new Vector3(0f, h * y, .03f), new Vector3(w - .06f, .06f, .03f), wood);
            if (pickets) for (float x = -w * .5f + .14f; x < w * .5f - .1f; x += .12f)
            {
                FPlank(new Vector3(x, h * .5f, -.01f), new Vector3(.07f, h * .92f, .025f), FP.CreamPaint);
                FLathe(new Vector3(x, h * .96f, -.01f), new[]{ V(0, 0), V(.036f, 0), V(0, .06f) }, FP.CreamPaint, 4, null, Quaternion.Euler(0f, 45f, 0f));
            }
        }
        /// <summary>A lamp post with a lantern hanging from an arm.</summary>
        static void FLampPost(float h, Color post, Color frame, bool arm = true)
        {
            FBox(new Vector3(0f, .05f, 0f), new Vector3(.22f, .1f, .22f), FP.Stone, 0f, 3f);
            FCyl(new Vector3(0f, .1f, 0f), h - .1f, .045f, post, 8, .8f);
            if (arm)
            {
                FCurve(new[]{ new Vector3(0f, h - .12f, 0f), new Vector3(0f, h, -.14f), new Vector3(0f, h - .02f, -.3f) }, .022f, frame);
                FLamp(new Vector3(0f, h - .42f, -.3f), .3f, frame);
            }
            else FLamp(new Vector3(0f, h, 0f), .3f, frame, false);
        }
        /// <summary>A planter box with flowers or greens.</summary>
        static void FPlanter(float w, float h, float d, Color box, Color leaf, Color? petal, bool legs = false)
        {
            float y0 = legs ? .3f : 0f;
            if (legs) FLegs(w, d, y0 + .02f, .03f, Shade(box, .85f), false, .05f);
            for (int i = 0; i < 3; i++) FPlank(new Vector3(0f, y0 + h * (i + .5f) / 3f, 0f), new Vector3(w, h / 3f * .96f, d), box);
            FBox(new Vector3(0f, y0 + h - .01f, 0f), new Vector3(w - .06f, .03f, d - .06f), FP.Soil, 0f, 5f);
            int clumps = Mathf.Max(2, Mathf.RoundToInt(w / .22f));
            for (int i = 0; i < clumps; i++)
            {
                var at = new Vector3(-w * .5f + w * (i + .5f) / clumps, y0 + h + .08f, Range(fr, -d * .15f, d * .15f));
                FLeaves(at, Mathf.Min(.14f, d * .35f), FP.LeafDark, leaf, 3);
                if (petal.HasValue) FBlooms(at + Vector3.up * .08f, .1f, petal.Value, 4);
            }
        }
        /// <summary>A two-wheeled cart along x with a bed and shafts.</summary>
        static void FCart(float w, float d, Color wood, Color wheel)
        {
            // Wheels face out to the sides, turning on an axle along z.
            foreach (float z in new[]{ -1f, 1f }) FUnder(new Vector3(w * .12f, .3f, z * (d * .5f - .02f)), 90f, () => FWheel(Vector3.zero, .28f, .05f, wood, wheel));
            FLying(new Vector3(w * .12f, .3f, 0f), d, .03f, FP.Iron, 2, 6);
            FTop(new Vector3(0f, .44f, 0f), w * .85f, d - .16f, .04f, wood, 3);
            foreach (float z in new[]{ -1f, 1f }) FPlank(new Vector3(0f, .56f, z * (d * .5f - .1f)), new Vector3(w * .85f, .2f, .035f), wood);
            FPlank(new Vector3(w * .42f, .56f, 0f), new Vector3(.035f, .2f, d - .2f), wood);
            FPlank(new Vector3(-w * .42f, .56f, 0f), new Vector3(.035f, .2f, d - .2f), wood);
            foreach (float z in new[]{ -1f, 1f }) FRod(new Vector3(-w * .42f, .44f, z * .16f), new Vector3(-w * .5f - .05f, .16f, z * .16f), .02f, wood);
        }
        /// <summary>An upright notice board or sign panel on two legs, with a little roof if asked.</summary>
        static void FBoard(float w, float h, float legs, Color wood, Color face, bool roof = false)
        {
            foreach (float x in new[]{ -1f, 1f }) FPlank(new Vector3(x * (w * .5f + .03f), (legs + h) * .5f, 0f), new Vector3(.07f, legs + h, .07f), wood);
            FBox(new Vector3(0f, legs + h * .5f, 0f), new Vector3(w, h, .04f), face, 0f, 6f);
            FBox(new Vector3(0f, legs + h + .02f, 0f), new Vector3(w + .1f, .04f, .07f), wood, 0f, 6f);
            FBox(new Vector3(0f, legs - .02f, 0f), new Vector3(w + .1f, .04f, .07f), wood, 0f, 6f);
            if (roof) FGable(new Vector3(0f, legs + h + .05f, 0f), w + .24f, .34f, .16f, FP.Red);
        }
        /// <summary>Notes and papers pinned over a board face at z.</summary>
        static void FNotes(Vector3 centre, float w, float h, int count)
        {
            Color[] papers = { FP.Paper, FP.Cream, FP.Sky, FP.Rose, FP.Sage };
            for (int i = 0; i < count; i++)
            {
                var at = centre + new Vector3(Range(fr, -w * .38f, w * .38f), Range(fr, -h * .3f, h * .3f), -.03f);
                FBox(at, new Vector3(Range(fr, .1f, .16f), Range(fr, .12f, .18f), .006f), papers[fr.Next(papers.Length)], 0f, 6f, 0f, Range(fr, -8f, 8f));
                FBlob(at + new Vector3(0f, .06f, -.008f), Vector3.one * .01f, FP.Scarlet, 5, 3);
            }
        }
        /// <summary>A pile of split logs lying side by side along x, stacked towards the middle.</summary>
        static void FLogPile(Vector3 centre, int across, int rows, float length, float radius)
        {
            for (int row = 0; row < rows; row++)
                for (int i = 0; i < across - row; i++)
                {
                    float z = (i - (across - row - 1) * .5f) * radius * 2.05f;
                    Log(fx, fRoot * Matrix4x4.TRS(centre + new Vector3(0f, radius + row * radius * 1.75f, z), Quaternion.Euler(0f, Range(fr, -5f, 5f), 90f), Vector3.one), length, radius, fr.Next(1000));
                }
        }
        /// <summary>A little open-topped crate or basket of produce.</summary>
        static void FProduce(Vector3 centre, float w, float d, Color a, Color b, int count)
        {
            for (int i = 0; i < count; i++)
                FBlob(centre + new Vector3(Range(fr, -w * .4f, w * .4f), Range(fr, 0f, .05f), Range(fr, -d * .4f, d * .4f)), Vector3.one * Range(fr, .04f, .06f), Mix(a, b, (float)fr.NextDouble()), 8, 5);
        }
        static void FBasket(Vector3 bottom, float r, float h, Color weave)
            => FLathe(bottom, new[]{ V(0, .01f), V(r * .72f, .01f), V(r * .9f, h * .3f), V(r, h * .8f), V(r * 1.04f, h), V(r * .96f, h * 1.02f), V(r * .92f, h * .7f), V(r * .8f, h * .25f), V(0, h * .22f) }, weave, 14,
                (t, a) => (Mathf.FloorToInt(t * 12f) + Mathf.FloorToInt(a * 2.2f)) % 2 == 0 ? weave : Shade(weave, .82f));
    }
}
