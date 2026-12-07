using System;
using UnityEngine;
using static CozyQuest.Editor.Sculpt;

namespace CozyQuest.Editor
{
    // The designs, part one: storage, the workshop, the kitchen, the garden and the home. Each case is one piece of
    // Furnishings.All, by id; front to -z, on the ground at y 0, inside its footprint.
    public static partial class VillageBuilder
    {
        static Mesh FurnitureModel(FurnitureDefinition definition)
        {
            fx = new Sculpt { crease = FurnitureCrease }; fRoot = Matrix4x4.identity;
            int seed = 17; foreach (char c in definition.id) seed = unchecked(seed * 31 + c);
            fr = new System.Random(seed);
            if (!StorageAndWork(definition.id) && !KitchenGardenHome(definition.id) && !OutdoorsAndLights(definition.id) && !DecorUtilityProjects(definition.id))
            {
                Debug.LogWarning("CozyQuest: no design for " + definition.id + "; drawn as a plain chest.");
                FChest(.6f, .44f, .42f, FP.Oak, FP.OakDark, FP.Iron);
            }
            Mesh mesh = fx.Build("Furniture " + definition.id);
            fx = null;
            return mesh;
        }
        /// <summary>Draws something in a frame moved and turned from the piece's own.</summary>
        static void FUnder(Vector3 offset, float yaw, Action draw, float scale = 1f)
        {
            Matrix4x4 saved = fRoot;
            fRoot = fRoot * Matrix4x4.TRS(offset, Quaternion.Euler(0f, yaw, 0f), Vector3.one * scale);
            draw();
            fRoot = saved;
        }
        static Matrix4x4 FPlace(Vector3 at, Quaternion turn, float scale = 1f) => fRoot * Matrix4x4.TRS(at, turn, Vector3.one * scale);

        // ---- Storage, and the workshop.
        static bool StorageAndWork(string id)
        {
            switch (id)
            {
                case "delivery_crate":
                {
                    const float w = .78f, h = .5f, d = .58f;
                    FBox(new Vector3(0f, .03f, 0f), new Vector3(w - .02f, .05f, d - .02f), Shade(FP.Pine, .8f));
                    foreach (float x in new[]{ -1f, 1f }) foreach (float z in new[]{ -1f, 1f }) FPlank(new Vector3(x * (w * .5f - .03f), h * .5f, z * (d * .5f - .03f)), new Vector3(.05f, h, .05f), FP.OakDark);
                    for (int i = 0; i < 3; i++)
                    {
                        float y = .1f + i * .15f;
                        foreach (float z in new[]{ -1f, 1f }) FPlank(new Vector3(0f, y, z * d * .5f), new Vector3(w, .1f, .025f), FP.Pine);
                        foreach (float x in new[]{ -1f, 1f }) FPlank(new Vector3(x * w * .5f, y, 0f), new Vector3(.025f, .1f, d), FP.Pine);
                    }
                    FTop(new Vector3(0f, h + .015f, 0f), w + .02f, d + .02f, .03f, FP.Pine, 4);
                    FBox(new Vector3(0f, .3f, -d * .5f - .015f), new Vector3(.26f, .07f, .006f), FP.Red, 0f, 6f);
                    foreach (float x in new[]{ -1f, 1f }) FCurve(new[]{ new Vector3(x * w * .5f, .4f, -.1f), new Vector3(x * (w * .5f + .06f), .34f, 0f), new Vector3(x * w * .5f, .4f, .1f) }, .014f, FP.Twine);
                    FBox(new Vector3(-.13f, h + .14f, .02f), new Vector3(.3f, .22f, .26f), FP.Linen, 0f, 5f);
                    FBox(new Vector3(-.13f, h + .14f, .02f), new Vector3(.305f, .225f, .02f), FP.Twine, 0f, 6f);
                    FBox(new Vector3(-.13f, h + .14f, .02f), new Vector3(.02f, .225f, .265f), FP.Twine, 0f, 6f);
                    FBox(new Vector3(.18f, h + .09f, -.06f), new Vector3(.22f, .12f, .18f), FP.Paper, 12f, 5f);
                    FBox(new Vector3(.3f, h - .1f, -d * .5f - .02f), new Vector3(.08f, .1f, .006f), FP.Cream, 0f, 6f, 0f, 12f);
                    return true;
                }
                case "small_chest": FChest(.62f, .44f, .42f, FP.Oak, FP.OakDark, FP.Iron); return true;
                case "large_chest": FChest(.84f, .62f, .56f, FP.Cherry, FP.Cherry, FP.Iron, true, 3, true); return true;
                case "reinforced_chest":
                    FChest(.78f, .56f, .52f, FP.Walnut, FP.Walnut, FP.IronDark, false, 3, false, true);
                    foreach (float x in new[]{ -1f, 1f }) foreach (float y in new[]{ .06f, .42f })
                    {
                        FBox(new Vector3(x * .37f, y, -.27f), new Vector3(.08f, .1f, .02f), FP.IronDark, 0f, 6f);
                        FBox(new Vector3(x * .39f, y, -.22f), new Vector3(.02f, .1f, .1f), FP.IronDark, 0f, 6f);
                    }
                    FLathe(new Vector3(0f, .36f, -.3f), new[]{ V(.05f, -.012f), V(.06f, 0f), V(.05f, .012f) }, FP.Brass, 12, null, Quaternion.Euler(90f, 0f, 0f));
                    FBox(new Vector3(0f, .29f, -.31f), new Vector3(.12f, .1f, .04f), FP.Brass, 0f, 4f);
                    return true;
                case "materials_chest":
                {
                    const float w = .82f, h = .46f, d = .56f;
                    foreach (float z in new[]{ -1f, 1f }) FPlank(new Vector3(0f, h * .5f, z * (d * .5f - .02f)), new Vector3(w, h, .04f), FP.Pine);
                    foreach (float x in new[]{ -1f, 1f }) FPlank(new Vector3(x * (w * .5f - .02f), h * .5f, 0f), new Vector3(.035f, h, d - .04f), FP.Pine);
                    foreach (float x in new[]{ -w / 6f, w / 6f }) FPlank(new Vector3(x, h * .5f - .03f, 0f), new Vector3(.03f, h - .06f, d - .06f), FP.Pine);
                    FBox(new Vector3(0f, .04f, 0f), new Vector3(w - .04f, .05f, d - .04f), FP.OakDark);
                    for (int i = 0; i < 3; i++) Log(fx, FPlace(new Vector3(-.27f, .2f + (i % 2) * .09f, -.09f + i * .09f), Quaternion.Euler(0f, 0f, 90f)), .24f, .045f, i);
                    for (int i = 0; i < 6; i++) FBlob(new Vector3(Range(fr, -.08f, .08f), .3f + Range(fr, 0f, .06f), Range(fr, -.16f, .16f)), new Vector3(.07f, .05f, .065f), Mix(FP.Stone, FP.StoneDark, (float)fr.NextDouble()), 8, 5, .12f);
                    for (int i = 0; i < 3; i++) FBundle(new Vector3(.27f + (i - 1) * .06f, .52f, -.1f + i * .1f), .3f, FP.Straw);
                    FPlank(new Vector3(0f, h + .18f, d * .5f + .04f), new Vector3(w, .03f, .42f), FP.Pine, 0f, -78f);
                    foreach (int i in new[]{ -1, 0, 1 }) FBox(new Vector3(i * .27f, .2f, -d * .5f - .005f), new Vector3(.12f, .05f, .006f), new[]{ FP.Oak, FP.Stone, FP.Straw }[i + 1], 0f, 6f);
                    return true;
                }
                case "seed_chest":
                {
                    FBox(new Vector3(0f, .27f, 0f), new Vector3(.72f, .5f, .44f), FP.Green, 0f, 5.5f);
                    FBox(new Vector3(0f, .54f, 0f), new Vector3(.78f, .05f, .5f), FP.Oak);
                    for (int row = 0; row < 2; row++) for (int col = 0; col < 3; col++)
                    {
                        var at = new Vector3(-.22f + col * .22f, .15f + row * .2f, -.23f);
                        FBox(at, new Vector3(.2f, .17f, .02f), FP.CreamPaint, 0f, 6f);
                        FBox(at + new Vector3(0f, .04f, -.013f), new Vector3(.1f, .04f, .004f), FP.Paper, 0f, 6f);
                        FBlob(at + new Vector3(0f, -.03f, -.018f), Vector3.one * .014f, FP.Brass, 6, 4);
                    }
                    Color[] packets = { FP.Mustard, FP.Rose, FP.Sky };
                    for (int i = 0; i < 3; i++) FBox(new Vector3(-.2f + i * .1f, .6f, -.08f + i * .02f), new Vector3(.09f, .005f, .13f), packets[i], i * 14f, 6f, 0f, 0f);
                    FPotPlant(new Vector3(.22f, .565f, .04f), .07f, .1f, FP.Terracotta, FP.LeafLight);
                    return true;
                }
                case "pantry_cabinet":
                    FCupboard(.8f, 1.5f, .45f, FP.CreamPaint, FP.Oak, 2, 2, true);
                    FJars(new Vector3(-.36f, 1.5f, -.02f), .5f, .18f);
                    FBasket(new Vector3(.24f, 1.5f, 0f), .12f, .1f, FP.Straw);
                    FProduce(new Vector3(.24f, 1.6f, 0f), .16f, .16f, FP.Pine, FP.StoneWarm, 3);
                    return true;
                case "fishing_tackle_box":
                {
                    FBox(new Vector3(0f, .13f, 0f), new Vector3(.58f, .26f, .34f), FP.Blue, 0f, 5f);
                    FPlank(new Vector3(0f, .42f, .21f), new Vector3(.58f, .3f, .03f), FP.Blue, 0f, -20f);
                    foreach (float side in new[]{ -1f, 1f })
                    {
                        FBox(new Vector3(side * .14f, .3f, -.02f + side * .04f), new Vector3(.26f, .05f, .14f), Shade(FP.Blue, 1.15f), 0f, 6f);
                        Color[] lures = { FP.Scarlet, FP.Blossom, FP.White, FP.Moss };
                        for (int i = 0; i < 4; i++) FBlob(new Vector3(side * .14f - .09f + i * .06f, .34f, -.02f + side * .04f), new Vector3(.018f, .012f, .03f), lures[i], 6, 4);
                    }
                    FLathe(new Vector3(.23f, .3f, -.13f), new[]{ V(0, 0), V(.03f, .02f), V(.03f, .05f), V(.01f, .09f), V(0, .1f) }, FP.Scarlet, 10, (t, a) => t > .5f ? FP.White : FP.Scarlet);
                    FBox(new Vector3(0f, .27f, 0f), new Vector3(.2f, .03f, .04f), FP.IronDark, 0f, 6f);
                    FRod(new Vector3(.34f, .02f, .1f), new Vector3(-.26f, 1.15f, .16f), .012f, FP.Pine);
                    FCyl(new Vector3(.3f, .08f, .1f), .14f, .02f, FP.Cork, 8);
                    return true;
                }
                case "wardrobe":
                    FCupboard(.84f, 1.72f, .5f, FP.Cherry, FP.Walnut, 2, 1, false, true, null, .16f);
                    FBox(new Vector3(0f, 1.76f, 0f), new Vector3(.9f, .06f, .55f), FP.Walnut, 0f, 4f);
                    FBlob(new Vector3(0f, 1.83f, -.2f), new Vector3(.08f, .06f, .03f), FP.Walnut, 8, 5);
                    FCyl(new Vector3(.16f, 1.79f, .02f), .18f, .14f, FP.Rose, 12); FCyl(new Vector3(.16f, 1.96f, .02f), .03f, .15f, FP.Plum, 12);
                    return true;
                case "lockbox":
                    FTable(.5f, .42f, .4f, FP.Oak, FP.OakDark, 1, 3);
                    FChest(.36f, .26f, .28f, FP.IronDark, FP.Iron, FP.Brass, false, 2, false, true, .42f);
                    FLathe(new Vector3(0f, .54f, -.155f), new[]{ V(0, -.01f), V(.045f, -.01f), V(.05f, 0f), V(.045f, .01f), V(0, .01f) }, FP.Brass, 14, null, Quaternion.Euler(90f, 0f, 0f));
                    return true;

                case "simple_workbench":
                    FTable(1.6f, .82f, .66f, FP.Pine, FP.Oak, 0, 5);
                    FTop(new Vector3(0f, .2f, 0f), 1.4f, .5f, .03f, FP.Pine, 3);
                    for (int i = 0; i < 3; i++) FPlank(new Vector3(0f, .24f + i * .035f, -.05f + i * .04f), new Vector3(1.2f, .03f, .12f), FP.Birch);
                    FBox(new Vector3(-.64f, .87f, -.36f), new Vector3(.16f, .1f, .12f), FP.Iron, 0f, 5f);
                    FRod(new Vector3(-.64f, .87f, -.43f), new Vector3(-.64f, .87f, -.52f), .012f, FP.Steel); FRod(new Vector3(-.7f, .87f, -.52f), new Vector3(-.58f, .87f, -.52f), .012f, FP.Oak);
                    FRod(new Vector3(.2f, .87f, -.1f), new Vector3(.46f, .87f, -.1f), .018f, FP.Oak); FBox(new Vector3(.47f, .88f, -.1f), new Vector3(.04f, .05f, .14f), FP.IronDark);
                    FBox(new Vector3(-.15f, .855f, .12f), new Vector3(.36f, .006f, .12f), FP.Steel, 18f, 6f); FBox(new Vector3(.05f, .87f, .18f), new Vector3(.1f, .04f, .06f), FP.Oak, 18f);
                    for (int i = 0; i < 5; i++) FCurve(new[]{ new Vector3(.5f + i * .04f, .855f, .1f), new Vector3(.52f + i * .04f, .88f, .12f), new Vector3(.5f + i * .04f, .87f, .14f) }, .006f, FP.Birch, 4);
                    return true;
                case "carpenter_bench":
                    FTable(1.64f, .84f, .66f, FP.Oak, FP.Walnut, 2, 4);
                    FPlank(new Vector3(0f, 1.3f, .28f), new Vector3(1.5f, .76f, .04f), FP.Pine);
                    foreach (float x in new[]{ -1f, 1f }) FPlank(new Vector3(x * .74f, 1.08f, .28f), new Vector3(.06f, .5f, .06f), FP.Walnut);
                    for (int i = 0; i < 5; i++) { float x = -.5f + i * .12f; FRod(new Vector3(x, 1.5f, .24f), new Vector3(x, 1.28f, .24f), .01f, FP.Steel); FCyl(new Vector3(x, 1.5f, .24f), .1f, .016f, FP.Oak, 8); }
                    FCurve(new[]{ new Vector3(.2f, 1.1f, .25f), new Vector3(.35f, 1.55f, .25f), new Vector3(.62f, 1.1f, .25f) }, .014f, FP.Oak); FRod(new Vector3(.2f, 1.1f, .25f), new Vector3(.62f, 1.1f, .25f), .004f, FP.Steel);
                    FBox(new Vector3(-.2f, 1.55f, .25f), new Vector3(.3f, .02f, .02f), FP.Steel); FBox(new Vector3(-.34f, 1.46f, .25f), new Vector3(.02f, .2f, .02f), FP.Steel);
                    FBox(new Vector3(.3f, .9f, -.15f), new Vector3(.08f, .1f, .5f), FP.IronDark, 0f, 5f);
                    for (int i = 0; i < 2; i++) FPlank(new Vector3(-.35f, .89f + i * .04f, -.05f), new Vector3(.8f, .035f, .18f), FP.Birch, 6f);
                    return true;
                case "sawbench":
                    foreach (float x in new[]{ -.28f, .28f })
                    {
                        FPlank(new Vector3(x, .5f, 0f), new Vector3(.08f, .07f, .66f), FP.Oak);
                        foreach (float z in new[]{ -.24f, .24f }) foreach (float side in new[]{ -1f, 1f })
                            FPlank(new Vector3(x + side * .07f, .25f, z), new Vector3(.05f, .52f, .05f), FP.OakDark, 0f, 0f, side * 14f);
                    }
                    Log(fx, FPlace(new Vector3(0f, .62f, 0f), Quaternion.Euler(0f, 0f, 90f)), .86f, .1f, 5);
                    FCurve(new[]{ new Vector3(-.2f, .73f, -.22f), new Vector3(0f, .95f, -.22f), new Vector3(.2f, .73f, -.22f) }, .014f, FP.Oak);
                    FRod(new Vector3(-.2f, .73f, -.22f), new Vector3(.2f, .73f, -.22f), .006f, FP.Steel);
                    FBlob(new Vector3(0f, .02f, 0f), new Vector3(.3f, .03f, .22f), FP.Birch, 10, 4);
                    return true;
                case "stonecutter":
                    FStones(new Vector3(0f, .3f, 0f), new Vector3(.8f, .6f, .56f), FP.Stone, FP.StoneDark, .22f);
                    FBox(new Vector3(0f, .64f, 0f), new Vector3(.84f, .08f, .62f), FP.StoneWarm, 0f, 3.5f);
                    FBox(new Vector3(.05f, .78f, 0f), new Vector3(.36f, .2f, .26f), FP.Stone, 8f, 3.2f);
                    FBox(new Vector3(.05f, .88f, -.1f), new Vector3(.34f, .015f, .03f), FP.StoneDark, 8f, 6f);
                    FRod(new Vector3(-.2f, .7f, -.2f), new Vector3(-.1f, .72f, -.05f), .012f, FP.Steel);
                    FLying(new Vector3(-.28f, .74f, .12f), .16f, .05f, FP.Oak); FRod(new Vector3(-.28f, .74f, .12f), new Vector3(-.3f, .74f, -.12f), .014f, FP.OakDark);
                    for (int i = 0; i < 6; i++) FBlob(new Vector3(Range(fr, -.3f, .3f), .02f, -.38f + Range(fr, -.03f, .03f)), Vector3.one * Range(fr, .015f, .03f), FP.StoneWarm, 6, 4);
                    return true;
                case "repair_bench":
                    FTable(1.5f, .82f, .62f, FP.Oak, FP.IronDark, 1, 4);
                    FBox(new Vector3(-.55f, .88f, -.26f), new Vector3(.16f, .1f, .12f), FP.Iron, 0f, 5f);
                    FBox(new Vector3(-.15f, .9f, .05f), new Vector3(.2f, .12f, .12f), FP.IronDark, 0f, 5f);
                    FLathe(new Vector3(-.05f, .93f, .05f), new[]{ V(.04f, 0), V(0, .14f) }, FP.IronDark, 8, null, Quaternion.Euler(0f, 0f, -90f));
                    for (int g = 0; g < 2; g++)
                    {
                        var c = new Vector3(.25f + g * .18f, .87f, -.05f + g * .08f); float r = g == 0 ? .08f : .055f;
                        FCyl(c, .03f, r, FP.Iron, 16);
                        for (int k = 0; k < 10; k++) { float a = k * Mathf.PI * .2f; FBox(c + new Vector3(Mathf.Cos(a) * r, .015f, Mathf.Sin(a) * r), new Vector3(.025f, .03f, .025f), FP.Iron, -a * Mathf.Rad2Deg, 6f); }
                    }
                    FLamp(new Vector3(.6f, .82f, .15f), .26f, FP.Brass, false);
                    FChest(.3f, .16f, .18f, FP.Red, FP.Red, FP.Iron, false, 1, false, false, .82f);
                    return true;
                case "loom":
                    foreach (float x in new[]{ -1f, 1f }) { FPlank(new Vector3(x * .37f, .72f, 0f), new Vector3(.06f, 1.44f, .06f), FP.Oak); FPlank(new Vector3(x * .37f, .03f, 0f), new Vector3(.1f, .06f, .5f), FP.OakDark); }
                    FLying(new Vector3(0f, 1.36f, 0f), .84f, .04f, FP.OakDark); FLying(new Vector3(0f, .3f, 0f), .84f, .04f, FP.OakDark); FLying(new Vector3(0f, .9f, -.04f), .78f, .02f, FP.Oak);
                    for (float x = -.3f; x <= .301f; x += .03f) FRod(new Vector3(x, .32f, 0f), new Vector3(x, 1.34f, 0f), .004f, FP.Linen, 4);
                    FCloth(new Vector3(0f, .55f, -.01f), new Vector3(.64f, .42f, .025f), FP.Navy, FP.Cream, 6f);
                    FBox(new Vector3(.1f, .78f, -.05f), new Vector3(.24f, .04f, .04f), FP.Oak, 0f, 3f);
                    return true;
                case "spinning_wheel":
                    FPlank(new Vector3(0f, .32f, 0f), new Vector3(.74f, .06f, .2f), FP.Oak, 0f, 0f, -8f);
                    FRod(new Vector3(-.3f, .3f, -.08f), new Vector3(-.34f, 0f, -.14f), .018f, FP.OakDark); FRod(new Vector3(-.3f, .3f, .08f), new Vector3(-.34f, 0f, .14f), .018f, FP.OakDark);
                    FRod(new Vector3(.3f, .36f, 0f), new Vector3(.34f, 0f, 0f), .018f, FP.OakDark);
                    FUnder(new Vector3(-.12f, .72f, 0f), 90f, () => FWheel(Vector3.zero, .3f, .04f, FP.Oak, FP.OakDark));
                    foreach (float z in new[]{ -.05f, .05f }) FRod(new Vector3(-.12f, .32f, z), new Vector3(-.12f, .72f, z), .015f, FP.OakDark);
                    FRod(new Vector3(.24f, .36f, 0f), new Vector3(.26f, .66f, 0f), .014f, FP.OakDark);
                    FLying(new Vector3(.26f, .68f, 0f), .14f, .025f, FP.Linen); FBlob(new Vector3(.34f, .68f, 0f), new Vector3(.05f, .04f, .04f), FP.Linen, 8, 5);
                    FRod(new Vector3(.36f, .34f, .02f), new Vector3(.4f, 1.1f, .02f), .01f, FP.Oak); FBlob(new Vector3(.4f, 1.04f, .02f), new Vector3(.07f, .13f, .07f), FP.Straw, 8, 5, .15f);
                    FPlank(new Vector3(-.12f, .04f, -.1f), new Vector3(.3f, .03f, .12f), FP.OakDark, 0f, 10f);
                    return true;
                case "dye_table":
                {
                    FTable(1.5f, .75f, .6f, FP.Drift, FP.OakDark, 0, 4);
                    Color[] dyes = { FP.Navy, FP.Cloth, FP.Mustard };
                    for (int i = 0; i < 3; i++) FCask(new Vector3(-.45f + i * .45f, .75f, -.04f), .3f, .15f, FP.Oak, FP.Iron, dyes[i]);
                    foreach (float x in new[]{ -1f, 1f }) FRod(new Vector3(x * .72f, .75f, .24f), new Vector3(x * .72f, 1.62f, .24f), .02f, FP.OakDark);
                    FRod(new Vector3(-.74f, 1.58f, .24f), new Vector3(.74f, 1.58f, .24f), .008f, FP.Twine);
                    for (int i = 0; i < 3; i++) FCloth(new Vector3(-.4f + i * .4f, 1.34f, .24f), new Vector3(.26f, .46f, .02f), dyes[i]);
                    return true;
                }
                case "kiln":
                    FStones(new Vector3(0f, .12f, 0f), new Vector3(.82f, .24f, .82f), FP.Stone, FP.StoneDark, .24f);
                    FLathe(new Vector3(0f, .24f, 0f), new[]{ V(0, 0), V(.4f, 0), V(.42f, .24f), V(.36f, .5f), V(.2f, .68f), V(.08f, .74f), V(0, .75f) }, FP.Brick, 16,
                        (t, a) => Mathf.FloorToInt(t * 12f) % 2 == 0 ? FP.Brick : Shade(FP.Brick, .82f));
                    FCyl(new Vector3(0f, .9f, .05f), .3f, .08f, Shade(FP.Brick, .9f), 10);
                    FBox(new Vector3(0f, .38f, -.37f), new Vector3(.26f, .24f, .08f), FP.Ink, 0f, 3f);
                    FBox(new Vector3(0f, .34f, -.4f), new Vector3(.2f, .14f, .06f), FP.Ember, 0f, 3f);
                    FPot(new Vector3(-.3f, .24f, -.36f), .12f, .05f, FP.Clay); FPot(new Vector3(.32f, .24f, -.34f), .1f, .045f, FP.Clay);
                    return true;
                case "small_forge":
                    FStones(new Vector3(0f, .35f, 0f), new Vector3(.8f, .7f, .6f), FP.StoneDark, FP.Stone, .2f);
                    FBox(new Vector3(0f, .72f, 0f), new Vector3(.5f, .04f, .4f), FP.IronDark, 0f, 5f);
                    for (int i = 0; i < 6; i++) FBlob(new Vector3(Range(fr, -.18f, .18f), .75f, Range(fr, -.12f, .12f)), Vector3.one * .03f, FP.Ember, 6, 4);
                    FFlame(new Vector3(0f, .73f, 0f), .18f);
                    FLathe(new Vector3(0f, 1.02f, 0f), new[]{ V(0, 0), V(.42f, 0), V(.1f, .32f), V(.1f, .34f), V(0, .34f) }, FP.Iron, 4, null, Quaternion.Euler(0f, 45f, 0f));
                    FCyl(new Vector3(0f, 1.34f, 0f), .5f, .07f, FP.IronDark, 10);
                    foreach (float x in new[]{ -1f, 1f }) FRod(new Vector3(x * .36f, .72f, .26f), new Vector3(x * .36f, 1.04f, .26f), .02f, FP.IronDark);
                    FBox(new Vector3(.52f, .5f, 0f), new Vector3(.16f, .14f, .34f), FP.Leather, 0f, 3f, 0f, 12f); FRod(new Vector3(.6f, .58f, -.2f), new Vector3(.6f, .7f, -.34f), .012f, FP.Oak);
                    FRod(new Vector3(-.2f, .75f, -.26f), new Vector3(-.2f, .76f, -.42f), .01f, FP.IronDark);
                    return true;
            }
            switch (id)
            {
                // ---- Storage, the second set.
                case "stone_strongbox":
                    FBox(new Vector3(0f, .22f, 0f), new Vector3(.7f, .44f, .5f), FP.Stone, 0f, 3.6f);
                    FBox(new Vector3(0f, .48f, 0f), new Vector3(.76f, .1f, .56f), FP.StoneWarm, 0f, 3.6f);
                    FLathe(new Vector3(0f, .24f, -.26f), new[]{ V(0, -.01f), V(.09f, -.01f), V(.1f, 0f), V(.09f, .01f), V(0, .01f) }, FP.StoneDark, 16, null, Quaternion.Euler(90f, 0f, 0f));
                    foreach (float x in new[]{ -1f, 1f }) FLathe(new Vector3(x * .36f, .3f, 0f), new[]{ V(.06f, -.01f), V(.07f, 0f), V(.06f, .01f) }, FP.IronDark, 10, null, Quaternion.Euler(0f, 0f, 90f));
                    FBlob(new Vector3(-.2f, .54f, .1f), new Vector3(.12f, .025f, .09f), FP.Mossy, 8, 4);
                    return true;
                case "travel_trunk":
                    FChest(.8f, .5f, .46f, FP.Leather, Shade(FP.Leather, .9f), FP.Brass, true, 2);
                    foreach (float x in new[]{ -.2f, .2f }) FBox(new Vector3(x, .2f, -.24f), new Vector3(.06f, .36f, .01f), FP.Walnut, 0f, 6f);
                    FBox(new Vector3(-.26f, .22f, -.238f), new Vector3(.12f, .08f, .004f), FP.Sky, 0f, 6f, 0f, -10f);
                    FBox(new Vector3(.27f, .14f, -.238f), new Vector3(.1f, .1f, .004f), FP.Mustard, 0f, 6f, 0f, 8f);
                    FCurve(new[]{ new Vector3(-.08f, .62f, 0f), new Vector3(0f, .66f, 0f), new Vector3(.08f, .62f, 0f) }, .014f, FP.Walnut);
                    return true;
                case "apothecary_cabinet":
                    FBox(new Vector3(0f, .67f, 0f), new Vector3(.84f, 1.3f, .4f), FP.Walnut, 0f, 6f);
                    FBox(new Vector3(0f, 1.34f, 0f), new Vector3(.9f, .05f, .45f), FP.Cherry, 0f, 5f);
                    for (int row = 0; row < 6; row++) for (int col = 0; col < 5; col++)
                    {
                        var at = new Vector3(-.32f + col * .16f, .12f + row * .2f, -.205f);
                        FBox(at, new Vector3(.145f, .18f, .015f), Shade(FP.Walnut, 1.18f), 0f, 6f);
                        FBox(at + new Vector3(0f, .04f, -.01f), new Vector3(.07f, .03f, .004f), FP.Paper, 0f, 6f);
                        FBlob(at + new Vector3(0f, -.03f, -.012f), Vector3.one * .01f, FP.Brass, 5, 3);
                    }
                    FJars(new Vector3(-.4f, 1.36f, 0f), .5f, .16f);
                    FLathe(new Vector3(.3f, 1.36f, 0f), new[]{ V(0, 0), V(.05f, 0), V(.07f, .06f), V(.06f, .07f), V(0, .03f) }, FP.StoneWarm, 12);
                    FRod(new Vector3(.3f, 1.39f, 0f), new Vector3(.34f, 1.5f, .02f), .012f, FP.StoneWarm);
                    return true;
                case "curio_case":
                {
                    FLegs(.7f, .44f, .5f, .025f, FP.Cherry, true, .04f);
                    FBox(new Vector3(0f, .52f, 0f), new Vector3(.72f, .05f, .46f), FP.Cherry, 0f, 5f);
                    FBox(new Vector3(0f, 1.24f, 0f), new Vector3(.74f, .05f, .48f), FP.Cherry, 0f, 5f);
                    foreach (float x in new[]{ -1f, 1f }) foreach (float z in new[]{ -1f, 1f }) FPlank(new Vector3(x * .34f, .88f, z * .21f), new Vector3(.03f, .7f, .03f), FP.Cherry);
                    FBox(new Vector3(0f, .88f, 0f), new Vector3(.66f, .5f, .02f), FP.Glass, 0f, 6f);
                    FBox(new Vector3(0f, .76f, 0f), new Vector3(.66f, .02f, .4f), FP.Glass, 0f, 6f);
                    FLathe(new Vector3(-.2f, .79f, -.08f), new[]{ V(0, 0), V(.04f, 0), V(.02f, .12f), V(0, .16f) }, FP.Lilac, 6);
                    FBlob(new Vector3(0f, .81f, -.1f), new Vector3(.05f, .03f, .04f), FP.Pink, 8, 5, .2f);
                    FLathe(new Vector3(.2f, .8f, -.08f), new[]{ V(0, 0), V(.06f, 0), V(.06f, .02f), V(0, .02f) }, FP.StoneWarm, 14, null, Quaternion.Euler(80f, 0f, 0f));
                    FBlob(new Vector3(-.05f, 1.02f, .1f), new Vector3(.04f, .08f, .01f), FP.White, 6, 4);
                    return true;
                }
                case "wall_locker":
                    FCupboard(.6f, 1.8f, .45f, FP.Teal, FP.IronDark, 1, 0, false, false, FP.Steel);
                    for (int i = 0; i < 4; i++) FBox(new Vector3(0f, 1.5f + i * .05f, -.25f), new Vector3(.34f, .012f, .01f), Shade(FP.Teal, .7f), 0f, 6f);
                    FBox(new Vector3(0f, 1.3f, -.25f), new Vector3(.16f, .06f, .006f), FP.Brass, 0f, 6f);
                    return true;
                case "linen_press":
                {
                    FCupboard(.84f, 1.55f, .46f, FP.CreamPaint, FP.Oak, 2, 2, false, false, null, .3f);
                    Color[] linens = { FP.Sky, FP.Cream, FP.Rose, FP.Sage };
                    for (int i = 0; i < 4; i++) FCloth(new Vector3(-.12f + (i % 2) * .04f, 1.6f + i * .05f, 0f), new Vector3(.4f, .05f, .3f), linens[i]);
                    return true;
                }
                case "spice_rack":
                {
                    float[] tops = FShelves(.7f, 1f, .2f, FP.Pine, 4);
                    FBox(new Vector3(0f, .02f, 0f), new Vector3(.76f, .04f, .3f), FP.OakDark);
                    Color[] spices = { FP.Scarlet, FP.Mustard, FP.Moss, FP.Orange, FP.Leather, FP.Sage };
                    foreach (float y in tops) for (float x = -.28f; x <= .28f; x += .08f)
                    {
                        FCyl(new Vector3(x, y, -.02f), .1f, .028f, FP.Glass, 8);
                        FCyl(new Vector3(x, y, -.02f), .07f, .025f, spices[fr.Next(spices.Length)], 8);
                        FCyl(new Vector3(x, y + .1f, -.02f), .02f, .03f, FP.Cork, 8);
                    }
                    FBundle(new Vector3(-.2f, .98f, -.1f), .18f, FP.Leaf); FBundle(new Vector3(.2f, .98f, -.1f), .16f, FP.Lilac);
                    return true;
                }
                case "scroll_cabinet":
                    FBox(new Vector3(0f, .65f, .02f), new Vector3(.84f, 1.3f, .38f), FP.Oak, 0f, 6f);
                    for (int row = 0; row < 5; row++) for (int col = 0; col < 4; col++)
                    {
                        var at = new Vector3(-.3f + col * .2f, .16f + row * .24f, -.17f);
                        FBox(at, new Vector3(.17f, .2f, .02f), Shade(FP.Oak, .55f), 0f, 6f);
                        int scrolls = 1 + fr.Next(3);
                        for (int k = 0; k < scrolls; k++) FLying(at + new Vector3(0f, -.05f + k * .045f, -.03f), .08f, .022f, k % 2 == 0 ? FP.Paper : FP.Cream, 2, 8);
                    }
                    FBox(new Vector3(0f, 1.32f, .02f), new Vector3(.9f, .05f, .42f), FP.Walnut, 0f, 5f);
                    return true;
                case "treasure_chest":
                    FChest(.72f, .54f, .46f, FP.Cherry, FP.Cherry, FP.Gold, true, 3, true, true);
                    for (int i = 0; i < 9; i++) FCyl(new Vector3(Range(fr, -.3f, .3f), .005f + (i % 3) * .012f, -.3f + Range(fr, -.05f, .05f)), .01f, .025f, FP.Gold, 10);
                    FLathe(new Vector3(.24f, .02f, -.34f), new[]{ V(0, 0), V(.03f, .02f), V(0, .05f) }, FP.Scarlet, 6);
                    return true;
                case "parcel_shelf":
                {
                    float[] tops = FShelves(.84f, 1.4f, .4f, FP.Pine, 3);
                    foreach (float y in tops)
                        for (float x = -.34f; x < .3f; x += .22f)
                        {
                            float w = Range(fr, .14f, .2f), h = Range(fr, .1f, .2f);
                            FBox(new Vector3(x + w * .5f, y + h * .5f, 0f), new Vector3(w, h, .26f), fr.NextDouble() < .5 ? FP.Linen : FP.Paper, Range(fr, -6f, 6f), 5f);
                            FBox(new Vector3(x + w * .5f, y + h * .5f, 0f), new Vector3(.012f, h + .005f, .265f), FP.Twine, 0f, 6f);
                        }
                    return true;
                }

                // ---- The workshop, the second set.
                case "joiner_s_table":
                    FTable(1.6f, .84f, .66f, FP.Birch, FP.Oak, 2, 5);
                    FPlank(new Vector3(-.3f, .9f, -.05f), new Vector3(.5f, .06f, .14f), FP.Oak); FPlank(new Vector3(-.3f, .9f, -.05f), new Vector3(.14f, .07f, .45f), FP.Pine);
                    foreach (float x in new[]{ .2f, .44f }) { FBox(new Vector3(x, .92f, 0f), new Vector3(.05f, .12f, .3f), FP.IronDark, 0f, 5f); FRod(new Vector3(x, .99f, 0f), new Vector3(x, .99f, -.24f), .01f, FP.Steel); }
                    FBox(new Vector3(.5f, .9f, .2f), new Vector3(.24f, .07f, .07f), FP.Oak, 20f); FBox(new Vector3(.5f, .95f, .2f), new Vector3(.06f, .06f, .05f), FP.Walnut, 20f);
                    FBox(new Vector3(-.74f, .6f, -.34f), new Vector3(.12f, .4f, .06f), FP.Walnut, 0f, 5f);
                    return true;
                case "wood_lathe":
                    FLegs(.84f, .34f, .7f, .04f, FP.OakDark, false, .06f);
                    foreach (float z in new[]{ -.06f, .06f }) FPlank(new Vector3(0f, .72f, z), new Vector3(.84f, .06f, .05f), FP.Oak);
                    FBox(new Vector3(-.34f, .84f, 0f), new Vector3(.14f, .2f, .16f), FP.Oak, 0f, 5f);
                    FBox(new Vector3(.3f, .82f, 0f), new Vector3(.1f, .16f, .14f), FP.Oak, 0f, 5f);
                    FLathe(new Vector3(-.27f, .88f, 0f), new[]{ V(0, 0), V(.04f, 0), V(.08f, .1f), V(.05f, .2f), V(.07f, .32f), V(.04f, .44f), V(.02f, .52f), V(0, .52f) }, FP.Birch, 12, null, Quaternion.Euler(0f, 0f, -90f));
                    FUnder(new Vector3(-.3f, .3f, .1f), 90f, () => FWheel(Vector3.zero, .24f, .04f, FP.Oak, FP.OakDark));
                    FPlank(new Vector3(0f, .06f, -.12f), new Vector3(.5f, .03f, .1f), FP.OakDark, 0f, 8f);
                    FBlob(new Vector3(.05f, .02f, -.05f), new Vector3(.3f, .02f, .16f), FP.Birch, 10, 4);
                    return true;
                case "plank_dryer":
                    foreach (float x in new[]{ -1f, 0f, 1f }) FPlank(new Vector3(x * .36f, .05f, 0f), new Vector3(.08f, .1f, .8f), FP.OakDark);
                    for (int layer = 0; layer < 6; layer++)
                    {
                        float y = .14f + layer * .08f;
                        for (int i = 0; i < 4; i++) FPlank(new Vector3(0f, y, -.3f + i * .2f), new Vector3(.86f, .04f, .17f), FP.Birch);
                        foreach (float x in new[]{ -1f, 0f, 1f }) FPlank(new Vector3(x * .36f, y + .035f, 0f), new Vector3(.03f, .03f, .8f), FP.OakDark);
                    }
                    FBox(new Vector3(0f, .66f, 0f), new Vector3(.9f, .02f, .86f), FP.Slate, 0f, 6f, 5f);
                    return true;
                case "carving_station":
                    FCyl(new Vector3(0f, 0f, 0f), .55f, .3f, FP.Bark, 14, .96f);
                    FCyl(new Vector3(0f, .55f, 0f), .015f, .28f, FP.Pine, 14);
                    FBlob(new Vector3(0f, .66f, 0f), new Vector3(.09f, .1f, .08f), FP.Birch, 10, 6);
                    FBlob(new Vector3(0f, .79f, -.02f), new Vector3(.06f, .06f, .06f), FP.Birch, 8, 6);
                    foreach (float x in new[]{ -1f, 1f }) FBlob(new Vector3(x * .04f, .85f, -.02f), Vector3.one * .02f, FP.Birch, 6, 4);
                    FCyl(new Vector3(.18f, .565f, .1f), .1f, .04f, FP.Terracotta, 10);
                    for (int i = 0; i < 3; i++) FRod(new Vector3(.18f + (i - 1) * .015f, .6f, .1f), new Vector3(.18f + (i - 1) * .03f, .76f, .1f), .008f, i == 1 ? FP.Steel : FP.Oak);
                    for (int i = 0; i < 8; i++) FCurve(new[]{ new Vector3(Range(fr, -.35f, .35f), .01f, -.36f + Range(fr, 0f, .1f)), new Vector3(Range(fr, -.35f, .35f), .02f, -.34f) }, .006f, FP.Birch, 4);
                    return true;
                case "leather_bench":
                    FTable(1.5f, .8f, .6f, FP.OakDark, FP.Oak, 0, 4);
                    FCloth(new Vector3(-.15f, .815f, 0f), new Vector3(.9f, .012f, .48f), FP.Hide);
                    FRod(new Vector3(.4f, .82f, -.1f), new Vector3(.56f, .82f, -.14f), .01f, FP.Steel); FCyl(new Vector3(.54f, .81f, -.14f), .04f, .015f, FP.Oak, 8);
                    FCyl(new Vector3(.5f, .8f, .12f), .06f, .04f, FP.Twine, 10);
                    FBox(new Vector3(.3f, .88f, .16f), new Vector3(.18f, .14f, .08f), FP.Leather, 0f, 3f);
                    return true;
                case "tanner_s_rack":
                    foreach (float x in new[]{ -1f, 1f }) { FPlank(new Vector3(x * .38f, .7f, 0f), new Vector3(.06f, 1.4f, .06f), FP.OakDark); FPlank(new Vector3(x * .38f, .03f, 0f), new Vector3(.1f, .06f, .44f), FP.OakDark); }
                    foreach (float y in new[]{ .26f, 1.32f }) FPlank(new Vector3(0f, y, 0f), new Vector3(.82f, .05f, .05f), FP.OakDark);
                    FCloth(new Vector3(0f, .8f, 0f), new Vector3(.6f, .9f, .015f), FP.Hide);
                    for (int i = 0; i < 6; i++) { float y = .4f + i * .17f; FRod(new Vector3(-.3f, y, 0f), new Vector3(-.36f, y + .03f, 0f), .005f, FP.Twine, 4); FRod(new Vector3(.3f, y, 0f), new Vector3(.36f, y + .03f, 0f), .005f, FP.Twine, 4); }
                    return true;
                case "mason_s_table":
                    FTable(1.5f, .8f, .6f, FP.StoneWarm, FP.OakDark, 2, 3);
                    FBox(new Vector3(-.35f, .9f, 0f), new Vector3(.3f, .18f, .22f), FP.Stone, 0f, 3.2f); FBox(new Vector3(-.3f, 1.05f, 0f), new Vector3(.22f, .12f, .18f), FP.StoneWarm, 10f, 3.2f);
                    FLathe(new Vector3(.2f, .8f, 0f), new[]{ V(0, 0), V(.13f, 0), V(.15f, .1f), V(0, .1f) }, FP.IronDark, 14); FCyl(new Vector3(.2f, .88f, 0f), .015f, .13f, FP.Mortar, 14);
                    FBox(new Vector3(.5f, .82f, -.15f), new Vector3(.14f, .01f, .08f), FP.Steel, 30f, 6f); FRod(new Vector3(.45f, .83f, -.12f), new Vector3(.4f, .86f, -.08f), .012f, FP.Oak);
                    FBox(new Vector3(.45f, .83f, .18f), new Vector3(.4f, .05f, .05f), FP.Yellow, 0f, 6f); FCyl(new Vector3(.45f, .855f, .155f), .01f, .012f, FP.Moss, 8);
                    return true;
                case "glassblower_table":
                    FTable(.84f, .8f, .6f, FP.StoneWarm, FP.IronDark, 0, 3);
                    FLathe(new Vector3(-.18f, .8f, .08f), new[]{ V(0, 0), V(.2f, 0), V(.2f, .15f), V(.12f, .3f), V(0, .34f) }, FP.Brick, 12);
                    FBox(new Vector3(-.18f, .9f, -.1f), new Vector3(.1f, .08f, .04f), FP.Ember, 0f, 3f);
                    FRod(new Vector3(.4f, .84f, -.2f), new Vector3(-.1f, .95f, -.1f), .01f, FP.Steel);
                    Color[] glass = { FP.Glass, FP.Sky, FP.Moss, FP.Honey };
                    for (int i = 0; i < 4; i++) FPot(new Vector3(.12f + i * .07f, .8f, .12f - (i % 2) * .1f), .14f + (i % 2) * .04f, .035f, glass[i], null, .4f);
                    return true;
                case "metal_anvil":
                    FCyl(Vector3.zero, .42f, .24f, FP.Bark, 14, .95f);
                    FBox(new Vector3(0f, .5f, 0f), new Vector3(.2f, .16f, .14f), FP.IronDark, 0f, 5f);
                    FBox(new Vector3(0f, .6f, 0f), new Vector3(.36f, .06f, .16f), FP.Iron, 0f, 5f);
                    FLathe(new Vector3(.18f, .6f, 0f), new[]{ V(.06f, 0), V(0, .2f) }, FP.Iron, 10, null, Quaternion.Euler(0f, 0f, -90f));
                    FBox(new Vector3(-.2f, .6f, 0f), new Vector3(.06f, .05f, .14f), FP.Iron, 0f, 5f);
                    FBox(new Vector3(-.05f, .66f, -.03f), new Vector3(.1f, .05f, .05f), FP.IronDark, 20f, 5f); FRod(new Vector3(-.05f, .66f, -.03f), new Vector3(-.28f, .64f, -.12f), .012f, FP.Oak);
                    FRod(new Vector3(.12f, .44f, -.24f), new Vector3(.2f, .02f, -.34f), .01f, FP.IronDark); FRod(new Vector3(.16f, .44f, -.24f), new Vector3(.24f, .02f, -.32f), .01f, FP.IronDark);
                    return true;
                case "tool_sharpening_wheel":
                    foreach (float x in new[]{ -1f, 1f }) FPlank(new Vector3(x * .14f, .35f, 0f), new Vector3(.06f, .7f, .06f), FP.OakDark);
                    FPlank(new Vector3(0f, .05f, 0f), new Vector3(.4f, .06f, .5f), FP.OakDark);
                    FUnder(new Vector3(0f, .66f, 0f), 0f, () => FLathe(Vector3.zero, new[]{ V(0, -.05f), V(.26f, -.05f), V(.27f, 0f), V(.26f, .05f), V(0, .05f) }, FP.StoneWarm, 20, null, Quaternion.Euler(0f, 0f, 90f)));
                    FLying(new Vector3(0f, .66f, 0f), .38f, .02f, FP.Iron);
                    FRod(new Vector3(.2f, .66f, 0f), new Vector3(.24f, .66f, -.14f), .014f, FP.Iron); FRod(new Vector3(.24f, .66f, -.14f), new Vector3(.3f, .66f, -.14f), .02f, FP.Oak);
                    FLathe(new Vector3(0f, .3f, 0f), new[]{ V(0, 0), V(.22f, 0), V(.24f, .12f), V(0, .12f) }, FP.Oak, 12, null, null);
                    FCyl(new Vector3(0f, .41f, 0f), .01f, .22f, FP.Water, 12);
                    return true;
            }
            return false;
        }
    }
}
