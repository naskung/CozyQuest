using UnityEngine;
using static CozyQuest.Editor.Sculpt;

namespace CozyQuest.Editor
{
    // The designs, part three: fences, paths and garden structures, and lights.
    public static partial class VillageBuilder
    {
        static bool OutdoorsAndLights(string id)
        {
            switch (id)
            {
                case "wooden_fence": FFence(1.7f, .9f, FP.Oak); return true;
                case "stone_fence":
                    FStones(new Vector3(0f, .32f, 0f), new Vector3(1.7f, .64f, .34f), FP.Stone, FP.StoneDark, .24f);
                    for (float x = -.76f; x < .8f; x += .26f) FBox(new Vector3(x, .68f, 0f), new Vector3(.24f, .08f, .36f), FP.StoneWarm, Range(fr, -6f, 6f), 3f);
                    for (int i = 0; i < 4; i++) FBlob(new Vector3(Range(fr, -.7f, .7f), .72f, Range(fr, -.1f, .1f)), new Vector3(.08f, .02f, .06f), FP.Mossy, 8, 4);
                    for (int i = 0; i < 3; i++) FBlooms(new Vector3(-.6f + i * .6f, .08f, -.22f), .06f, FP.Blossom, 4);
                    return true;
                case "wooden_gate":
                    foreach (float x in new[]{ -1f, 1f }) { FPlank(new Vector3(x * .8f, .55f, 0f), new Vector3(.1f, 1.1f, .1f), FP.OakDark); FLathe(new Vector3(x * .8f, 1.1f, 0f), new[]{ V(0, 0), V(.07f, 0), V(.07f, .03f), V(0, .1f) }, FP.OakDark, 4, null, Quaternion.Euler(0f, 45f, 0f)); }
                    // The leaf hangs from its hinges on the left post and swings out to the front when open.
                    FUnder(new Vector3(-.72f, 0f, 0f), fOpen ? 85f : 0f, () =>
                    {
                        for (float x = -.66f; x <= .67f; x += .12f) FPlank(new Vector3(x + .72f, .5f, -.02f), new Vector3(.1f, .8f, .03f), FP.Oak);
                        foreach (float y in new[]{ .22f, .8f }) FPlank(new Vector3(.72f, y, .01f), new Vector3(1.44f, .08f, .03f), FP.Oak);
                        FPlank(new Vector3(.72f, .51f, .01f), new Vector3(.08f, .74f, .03f), FP.Oak, 0f, 0f, 62f);
                        foreach (float y in new[]{ .22f, .8f }) FBox(new Vector3(.02f, y, -.03f), new Vector3(.14f, .04f, .01f), FP.Iron, 0f, 6f);
                        FBox(new Vector3(1.42f, .55f, -.04f), new Vector3(.1f, .03f, .02f), FP.Iron, 0f, 6f);
                    });
                    return true;
                case "garden_arch":
                    foreach (float x in new[]{ -.72f, .72f })
                    {
                        foreach (float z in new[]{ -.2f, .2f }) FPlank(new Vector3(x, .9f, z), new Vector3(.05f, 1.8f, .05f), FP.CreamPaint);
                        for (int i = 0; i < 6; i++) FPlank(new Vector3(x, .25f + i * .28f, 0f), new Vector3(.03f, .03f, .42f), FP.CreamPaint);
                    }
                    foreach (float z in new[]{ -.2f, .2f })
                    {
                        var arch = new Vector3[11];
                        for (int i = 0; i < arch.Length; i++) { float a = Mathf.PI * i / 10f; arch[i] = new Vector3(-Mathf.Cos(a) * .72f, 1.8f + Mathf.Sin(a) * .4f, z); }
                        FCurve(arch, .025f, FP.CreamPaint, 6, false);
                    }
                    for (int i = 1; i < 10; i++) { float a = Mathf.PI * i / 10f; FRod(new Vector3(-Mathf.Cos(a) * .72f, 1.8f + Mathf.Sin(a) * .4f, -.2f), new Vector3(-Mathf.Cos(a) * .72f, 1.8f + Mathf.Sin(a) * .4f, .2f), .015f, FP.CreamPaint); }
                    for (int i = 0; i < 9; i++) { float a = Mathf.PI * (i + .5f) / 9f; var at = new Vector3(-Mathf.Cos(a) * .74f, 1.82f + Mathf.Sin(a) * .42f, Range(fr, -.15f, .15f)); FLeaves(at, .14f, FP.LeafDark, FP.Leaf, 3); FBlooms(at + Vector3.up * .06f, .1f, FP.Pink, 3); }
                    foreach (float x in new[]{ -.72f, .72f }) for (int i = 0; i < 3; i++) FLeaves(new Vector3(x, .5f + i * .45f, -.22f), .1f, FP.LeafDark, FP.Leaf, 2);
                    return true;
                case "pergola":
                    foreach (float x in new[]{ -1f, 1f }) foreach (float z in new[]{ -1f, 1f }) { FPlank(new Vector3(x * .78f, .95f, z * .78f), new Vector3(.1f, 1.9f, .1f), FP.Oak); FBox(new Vector3(x * .78f, .04f, z * .78f), new Vector3(.18f, .08f, .18f), FP.Stone, 0f, 3f); }
                    foreach (float z in new[]{ -1f, 1f }) FPlank(new Vector3(0f, 1.92f, z * .78f), new Vector3(1.78f, .12f, .08f), FP.OakDark);
                    for (float x = -.75f; x <= .76f; x += .25f) FPlank(new Vector3(x, 2.02f, 0f), new Vector3(.06f, .08f, 1.78f), FP.Oak);
                    {
                        var vine = new Vector3[8];
                        for (int i = 0; i < 8; i++) vine[i] = new Vector3(-.78f + Mathf.Sin(i * 1.4f) * .06f, i * .27f, -.78f + Mathf.Cos(i * 1.4f) * .06f);
                        FCurve(vine, .018f, FP.Bark, 5, false);
                    }
                    for (int i = 0; i < 10; i++) FLeaves(new Vector3(Range(fr, -.8f, .6f), 2.08f, Range(fr, -.8f, .8f)), .16f, FP.LeafDark, FP.Leaf, 3);
                    for (int i = 0; i < 4; i++) FBlooms(new Vector3(Range(fr, -.6f, .6f), 1.9f, Range(fr, -.6f, .6f)), .06f, FP.Plum, 6);
                    return true;
                case "porch_deck":
                    foreach (float x in new[]{ -.7f, 0f, .7f }) FPlank(new Vector3(x, .07f, .1f), new Vector3(.08f, .1f, 1.5f), FP.OakDark);
                    FTop(new Vector3(0f, .14f, .1f), 1.74f, 1.5f, .04f, FP.Pine, 9);
                    FPlank(new Vector3(0f, .06f, -.74f), new Vector3(.8f, .04f, .22f), FP.Pine);
                    FUnder(new Vector3(0f, .16f, .78f), 0f, () => FFence(1.72f, .6f, FP.Oak));
                    FPotPlant(new Vector3(.7f, .16f, -.5f), .09f, .14f, FP.Terracotta, FP.Leaf, FP.Scarlet);
                    return true;
                case "wooden_path":
                    for (int i = 0; i < 8; i++) FPlank(new Vector3(-.76f + i * .22f, .025f, Range(fr, -.03f, .03f)), new Vector3(.19f, .04f, .78f), FP.Pine, Range(fr, -4f, 4f));
                    return true;
                case "stone_path":
                    for (int i = 0; i < 5; i++) FBlob(new Vector3(-.7f + i * .35f, .025f, Range(fr, -.15f, .15f)), new Vector3(Range(fr, .15f, .2f), .035f, Range(fr, .14f, .2f)), Mix(FP.StoneWarm, FP.Stone, (float)fr.NextDouble()), 12, 4, .08f);
                    for (int i = 0; i < 6; i++) FBlob(new Vector3(Range(fr, -.8f, .8f), .02f, Range(fr, -.38f, .38f)), new Vector3(.05f, .03f, .05f), FP.Leaf, 6, 4);
                    return true;
                case "footbridge_kit":
                {
                    for (int i = 0; i < 9; i++)
                    {
                        float t = i / 8f, x = Mathf.Lerp(-.8f, .8f, t), y = .08f + Mathf.Sin(t * Mathf.PI) * .26f, slope = Mathf.Cos(t * Mathf.PI) * 30f;
                        FPlank(new Vector3(x, y, 0f), new Vector3(.17f, .04f, .7f), FP.Oak, 0f, 0f, slope);
                    }
                    foreach (float z in new[]{ -.36f, .36f })
                    {
                        var rail = new Vector3[9];
                        for (int i = 0; i < 9; i++) { float t = i / 8f; rail[i] = new Vector3(Mathf.Lerp(-.8f, .8f, t), .62f + Mathf.Sin(t * Mathf.PI) * .26f, z); }
                        FCurve(rail, .025f, FP.OakDark, 6);
                        foreach (int i in new[]{ 0, 4, 8 }) { float t = i / 8f; FRod(new Vector3(Mathf.Lerp(-.8f, .8f, t), .08f + Mathf.Sin(t * Mathf.PI) * .26f, z), rail[i], .025f, FP.OakDark); }
                    }
                    return true;
                }
                case "signpost":
                {
                    FCyl(Vector3.zero, 1.7f, .055f, FP.OakDark, 8);
                    FLathe(new Vector3(0f, 1.7f, 0f), new[]{ V(0, 0), V(.08f, 0), V(0, .12f) }, FP.Red, 6);
                    Color[] boards = { FP.Pine, FP.Birch, FP.CreamPaint };
                    float[] yaws = { -20f, 140f, 60f };
                    for (int i = 0; i < 3; i++)
                        FUnder(new Vector3(0f, 1.1f + i * .18f, 0f), yaws[i], () =>
                        {
                            FBox(new Vector3(.24f, 0f, 0f), new Vector3(.44f, .12f, .03f), boards[i], 0f, 6f);
                            FBox(new Vector3(.47f, 0f, 0f), new Vector3(.085f, .085f, .03f), boards[i], 0f, 6f, 0f, 45f);
                            FBox(new Vector3(.22f, 0f, -.018f), new Vector3(.26f, .02f, .004f), FP.Ink, 0f, 6f);
                        });
                    return true;
                }

                case "stone_steps":
                    // Three steps rising to the back, each slab running from its own front edge to the back.
                    for (int i = 0; i < 3; i++) FBox(new Vector3(0f, .07f + i * .14f, i * .14f), new Vector3(.82f, .14f, .84f - i * .28f), Mix(FP.StoneWarm, FP.Stone, i * .3f + Range(fr, 0f, .1f)), 0f, 3.4f);
                    FBlob(new Vector3(.3f, .43f, .3f), new Vector3(.1f, .02f, .08f), FP.Mossy, 8, 4);
                    FBlooms(new Vector3(-.36f, .06f, -.4f), .05f, FP.Blossom, 3);
                    return true;
                case "hedge_border":
                    FBox(new Vector3(0f, .36f, 0f), new Vector3(1.68f, .66f, .5f), FP.LeafDark, 0f, 2.6f);
                    for (int i = 0; i < 16; i++) FBlob(new Vector3(Range(fr, -.8f, .8f), Range(fr, .1f, .7f), -.24f + Range(fr, -.02f, .02f)), Vector3.one * Range(fr, .07f, .12f), Mix(FP.LeafDark, FP.Leaf, (float)fr.NextDouble()), 8, 5, .15f);
                    for (int i = 0; i < 10; i++) FBlob(new Vector3(Range(fr, -.8f, .8f), .7f, Range(fr, -.2f, .2f)), Vector3.one * Range(fr, .07f, .12f), FP.Leaf, 8, 5, .15f);
                    for (int i = 0; i < 6; i++) FBlob(new Vector3(Range(fr, -.75f, .75f), Range(fr, .3f, .65f), -.27f), Vector3.one * .025f, FP.White, 6, 4);
                    return true;
                case "raised_planter":
                    FStones(new Vector3(0f, .25f, -.39f), new Vector3(.84f, .5f, .12f), FP.StoneWarm, FP.Stone, .2f);
                    FStones(new Vector3(0f, .25f, .39f), new Vector3(.84f, .5f, .12f), FP.StoneWarm, FP.Stone, .2f);
                    FUnder(new Vector3(-.36f, 0f, 0f), 90f, () => FStones(new Vector3(0f, .25f, 0f), new Vector3(.66f, .5f, .12f), FP.StoneWarm, FP.Stone, .2f));
                    FUnder(new Vector3(.36f, 0f, 0f), 90f, () => FStones(new Vector3(0f, .25f, 0f), new Vector3(.66f, .5f, .12f), FP.StoneWarm, FP.Stone, .2f));
                    FBox(new Vector3(0f, .47f, 0f), new Vector3(.64f, .04f, .66f), FP.Soil, 0f, 5f);
                    FPlants(() => { for (int r = 0; r < 3; r++) for (int c = 0; c < 3; c++) FBlob(new Vector3(-.2f + c * .2f, .55f, -.2f + r * .2f), new Vector3(.08f, .06f, .08f), r == 1 ? FP.LeafLight : FP.Leaf, 10, 6, .15f); });
                    return true;
                case "garden_pavilion":
                    FShelter(1.72f, 1.72f, 1.9f, .7f, FP.CreamPaint, FP.Red, true);
                    FBox(new Vector3(0f, .05f, 0f), new Vector3(1.6f, .1f, 1.6f), FP.StoneWarm, 0f, 4f);
                    foreach (float z in new[]{ .8f }) { FPlank(new Vector3(0f, .7f, z), new Vector3(1.5f, .05f, .05f), FP.CreamPaint); for (float x = -.6f; x <= .61f; x += .15f) FPlank(new Vector3(x, .4f, z), new Vector3(.03f, .6f, .03f), FP.CreamPaint); }
                    FUnder(new Vector3(0f, .1f, .5f), 0f, () => FBench(1.2f, .42f, .34f, FP.Oak, true));
                    FLamp(new Vector3(0f, 1.62f, 0f), .24f, FP.Brass);
                    return true;
                case "water_channel":
                    foreach (float z in new[]{ -.3f, .3f }) FStones(new Vector3(0f, .1f, z), new Vector3(1.7f, .2f, .16f), FP.Stone, FP.StoneWarm, .22f);
                    FBox(new Vector3(0f, .05f, 0f), new Vector3(1.66f, .04f, .44f), FP.StoneDark, 0f, 5f);
                    FBox(new Vector3(0f, .12f, 0f), new Vector3(1.66f, .02f, .44f), FP.Water, 0f, 5f);
                    for (int i = 0; i < 4; i++) FBlob(new Vector3(Range(fr, -.7f, .7f), .1f, Range(fr, -.15f, .15f)), new Vector3(.05f, .03f, .04f), FP.StoneWarm, 6, 4);
                    FLathe(new Vector3(.4f, .13f, .05f), new[]{ V(0, 0), V(.07f, 0), V(.07f, .005f), V(0, .005f) }, FP.Leaf, 10); FBlob(new Vector3(.4f, .15f, .05f), Vector3.one * .025f, FP.Pink, 6, 4);
                    return true;
                case "wooden_swing":
                    foreach (float x in new[]{ -1f, 1f }) { FRod(new Vector3(x * .78f, 0f, -.36f), new Vector3(x * .7f, 1.8f, 0f), .035f, FP.OakDark); FRod(new Vector3(x * .78f, 0f, .36f), new Vector3(x * .7f, 1.8f, 0f), .035f, FP.OakDark); }
                    FLying(new Vector3(0f, 1.8f, 0f), 1.56f, .05f, FP.Oak);
                    foreach (float x in new[]{ -.3f, .3f }) foreach (float z in new[]{ -.08f, .08f }) FRod(new Vector3(x, 1.78f, 0f), new Vector3(x, .5f, z), .01f, FP.Twine);
                    FPlank(new Vector3(0f, .48f, 0f), new Vector3(.7f, .05f, .26f), FP.Pine);
                    FCloth(new Vector3(0f, .52f, 0f), new Vector3(.6f, .04f, .22f), FP.Rose, FP.Cream, 4f);
                    return true;
                case "picnic_table":
                    FTop(new Vector3(0f, .72f, 0f), 1.5f, .42f, .04f, FP.Pine, 3);
                    foreach (float z in new[]{ -1f, 1f }) FTop(new Vector3(0f, .42f, z * .34f), 1.5f, .16f, .04f, FP.Pine, 1);
                    foreach (float x in new[]{ -.55f, .55f })
                    {
                        FPlank(new Vector3(x, .37f, 0f), new Vector3(.06f, .74f, .06f), FP.OakDark, 0f, 25f);
                        FPlank(new Vector3(x, .37f, 0f), new Vector3(.06f, .74f, .06f), FP.OakDark, 0f, -25f);
                        FPlank(new Vector3(x, .38f, 0f), new Vector3(.06f, .05f, .82f), FP.OakDark);
                    }
                    FCloth(new Vector3(.2f, .745f, 0f), new Vector3(.5f, .01f, .36f), FP.Cloth, FP.Cream, 6f);
                    FBasket(new Vector3(-.4f, .74f, 0f), .12f, .12f, FP.Straw);
                    return true;
                case "stone_seat":
                    foreach (float x in new[]{ -1f, 1f }) FBox(new Vector3(x * .28f, .2f, 0f), new Vector3(.2f, .4f, .34f), FP.Stone, 0f, 3.2f);
                    FBox(new Vector3(0f, .44f, 0f), new Vector3(.84f, .1f, .4f), FP.StoneWarm, 0f, 3.4f);
                    FBlob(new Vector3(-.25f, .5f, .1f), new Vector3(.12f, .02f, .08f), FP.Mossy, 8, 4);
                    FBlooms(new Vector3(.3f, .06f, -.22f), .06f, FP.Lilac, 4);
                    return true;
                case "clothes_pole":
                    FBox(new Vector3(0f, .05f, 0f), new Vector3(.3f, .1f, .3f), FP.Stone, 0f, 3f);
                    FCyl(new Vector3(0f, .1f, 0f), 1.7f, .04f, FP.OakDark, 8);
                    FRod(new Vector3(-.38f, 1.6f, 0f), new Vector3(.38f, 1.6f, 0f), .025f, FP.Oak);
                    FCloth(new Vector3(0f, 1.3f, 0f), new Vector3(.72f, .6f, .03f), FP.Mustard, FP.Navy, 5f);
                    FCloth(new Vector3(.2f, 1.62f, 0f), new Vector3(.3f, .08f, .08f), FP.Cloth);
                    FBasket(new Vector3(.25f, 0f, -.25f), .12f, .16f, FP.Straw);
                    return true;
                case "trail_marker":
                    for (int i = 0; i < 6; i++) FBlob(new Vector3(Range(fr, -.03f, .03f), .08f + i * .13f, Range(fr, -.03f, .03f)), new Vector3(.24f - i * .03f, .08f, .2f - i * .025f), Mix(FP.Stone, FP.StoneWarm, (float)fr.NextDouble()), 10, 5, .1f);
                    FRod(new Vector3(0f, .8f, 0f), new Vector3(0f, 1.3f, 0f), .015f, FP.OakDark);
                    FCloth(new Vector3(.1f, 1.2f, 0f), new Vector3(.2f, .06f, .01f), FP.Scarlet, null, 0f, 0f, -15f);
                    return true;

                // ---- Lights and fuel.
                case "woodpile":
                    FLogPile(new Vector3(0f, 0f, .05f), 5, 4, .78f, .08f);
                    FCyl(new Vector3(0f, 0f, -.36f), .22f, .12f, FP.Bark, 10); FCyl(new Vector3(0f, .22f, -.36f), .01f, .12f, FP.Birch, 10);
                    FRod(new Vector3(0f, .24f, -.36f), new Vector3(.1f, .5f, -.3f), .012f, FP.Oak); FBox(new Vector3(-.01f, .25f, -.36f), new Vector3(.02f, .08f, .1f), FP.Steel, 20f, 5f);
                    return true;
                case "firewood_rack":
                    foreach (float x in new[]{ -.38f, .38f })
                    {
                        var hoop = new Vector3[11];
                        for (int i = 0; i < hoop.Length; i++) { float a = Mathf.PI * i / 10f; hoop[i] = new Vector3(x, .5f - Mathf.Sin(a) * .0f + Mathf.Sin(a) * .5f, -Mathf.Cos(a) * .3f); }
                        FCurve(hoop, .018f, FP.IronDark, 6, false);
                    }
                    foreach (float z in new[]{ -.3f, .3f }) FRod(new Vector3(-.4f, .02f, z), new Vector3(.4f, .02f, z), .02f, FP.IronDark);
                    FLogPile(new Vector3(0f, 0f, 0f), 4, 3, .72f, .075f);
                    FRod(new Vector3(.36f, .02f, -.38f), new Vector3(.4f, .5f, -.34f), .012f, FP.Oak); FBox(new Vector3(.36f, .05f, -.38f), new Vector3(.02f, .09f, .1f), FP.Steel);
                    return true;
                case "indoor_fireplace":
                    foreach (float x in new[]{ -1f, 1f }) FStones(new Vector3(x * .58f, .52f, 0f), new Vector3(.4f, 1.04f, .42f), FP.StoneWarm, FP.Stone, .2f);
                    FStones(new Vector3(0f, .94f, 0f), new Vector3(1.56f, .24f, .42f), FP.StoneWarm, FP.Stone, .2f);
                    FBox(new Vector3(0f, .42f, .14f), new Vector3(.76f, .84f, .16f), FP.Ink, 0f, 5f);
                    FBox(new Vector3(0f, .05f, -.1f), new Vector3(1.2f, .1f, .36f), FP.Stone, 0f, 4f);
                    for (int i = 0; i < 2; i++) Log(fx, FPlace(new Vector3(0f, .15f + i * .05f, 0f), Quaternion.Euler(0f, 90f + i * 25f, 90f)), .44f, .045f, i);
                    FFlame(new Vector3(0f, .14f, 0f), .38f);
                    FPlank(new Vector3(0f, 1.1f, -.03f), new Vector3(1.68f, .07f, .48f), FP.Walnut);
                    FCandle(new Vector3(-.55f, 1.14f, -.05f), .14f); FCandle(new Vector3(.55f, 1.14f, -.05f), .12f);
                    FBox(new Vector3(0f, 1.24f, 0f), new Vector3(.14f, .2f, .08f), FP.Walnut, 0f, 4f); FLathe(new Vector3(0f, 1.26f, -.045f), new[]{ V(0, 0), V(.05f, 0), V(.05f, .01f), V(0, .01f) }, FP.Cream, 12, null, Quaternion.Euler(90f, 0f, 0f));
                    return true;
                case "stone_brazier":
                    FLathe(Vector3.zero, new[]{ V(0, 0), V(.24f, 0), V(.24f, .08f), V(.12f, .14f), V(.1f, .5f), V(.14f, .56f), V(0, .56f) }, FP.Stone, 12);
                    FLathe(new Vector3(0f, .56f, 0f), new[]{ V(0, 0), V(.14f, 0), V(.3f, .14f), V(.32f, .18f), V(.28f, .16f), V(0, .08f) }, FP.IronDark, 14);
                    for (int i = 0; i < 6; i++) FBlob(new Vector3(Range(fr, -.14f, .14f), .68f, Range(fr, -.14f, .14f)), Vector3.one * .035f, FP.Ember, 6, 4);
                    FFlame(new Vector3(0f, .66f, 0f), .34f);
                    return true;
                case "lantern_post": FLampPost(1.9f, FP.IronDark, FP.Iron); return true;
                case "hanging_lantern":
                    FBox(new Vector3(0f, .03f, 0f), new Vector3(.2f, .06f, .2f), FP.StoneDark, 0f, 3f);
                    FCyl(new Vector3(0f, .06f, 0f), 1.45f, .02f, FP.IronDark, 8);
                    FCurve(new[]{ new Vector3(0f, 1.5f, 0f), new Vector3(0f, 1.7f, -.1f), new Vector3(0f, 1.62f, -.26f), new Vector3(0f, 1.52f, -.26f) }, .018f, FP.IronDark);
                    FLamp(new Vector3(0f, 1.18f, -.26f), .3f, FP.Brass);
                    return true;
                case "candle_chandelier":
                    FLathe(Vector3.zero, new[]{ V(0, 0), V(.2f, 0), V(.2f, .04f), V(.06f, .1f), V(0, .1f) }, FP.IronDark, 12);
                    FCyl(new Vector3(0f, .1f, 0f), 1.3f, .02f, FP.IronDark, 8);
                    for (int i = 0; i < 5; i++)
                    {
                        float a = i * Mathf.PI * .4f; var tip = new Vector3(Mathf.Cos(a) * .26f, 1.36f, Mathf.Sin(a) * .26f);
                        FCurve(new[]{ new Vector3(0f, 1.26f, 0f), new Vector3(Mathf.Cos(a) * .16f, 1.2f, Mathf.Sin(a) * .16f), tip }, .012f, FP.IronDark);
                        FLathe(tip, new[]{ V(0, 0), V(.035f, 0), V(.03f, .02f), V(0, .02f) }, FP.Brass, 10); FCandle(tip + Vector3.up * .02f, .1f, .014f);
                    }
                    FCandle(new Vector3(0f, 1.4f, 0f), .12f, .016f);
                    return true;
                case "paper_lamp":
                {
                    FLathe(Vector3.zero, new[]{ V(0, 0), V(.16f, 0), V(.16f, .03f), V(.04f, .06f), V(0, .06f) }, FP.Walnut, 12);
                    FCyl(new Vector3(0f, .06f, 0f), 1.0f, .018f, FP.Walnut, 8);
                    Color paper = Mix(FP.Paper, FP.Glow, .45f);
                    FLathe(new Vector3(0f, 1.0f, 0f), new[]{ V(0, 0), V(.12f, .02f), V(.2f, .15f), V(.22f, .3f), V(.2f, .45f), V(.12f, .58f), V(0, .6f) }, paper, 16, (t, a) => Mathf.FloorToInt(t * 12f) % 3 == 0 ? Shade(paper, .82f) : paper);
                    FCyl(new Vector3(0f, 1.6f, 0f), .03f, .06f, FP.Walnut, 10);
                    return true;
                }
                case "outdoor_torch":
                    for (int i = 0; i < 4; i++) FCyl(new Vector3(0f, i * .34f, 0f), .34f, .03f, i % 2 == 0 ? FP.Hay : FP.Straw, 8, .92f);
                    FLathe(new Vector3(0f, 1.36f, 0f), new[]{ V(.03f, 0), V(.09f, .12f), V(.1f, .16f), V(0, .1f) }, FP.IronDark, 8);
                    FFlame(new Vector3(0f, 1.44f, 0f), .26f);
                    return true;
                case "wind_chime":
                    FBox(new Vector3(0f, .04f, 0f), new Vector3(.24f, .08f, .24f), FP.Stone, 0f, 3f);
                    FCyl(new Vector3(0f, .08f, 0f), 1.5f, .025f, FP.OakDark, 8);
                    FRod(new Vector3(0f, 1.55f, 0f), new Vector3(0f, 1.55f, -.3f), .018f, FP.OakDark);
                    FCyl(new Vector3(0f, 1.3f, -.3f), .02f, .1f, FP.Oak, 12);
                    for (int i = 0; i < 6; i++) { float a = i * Mathf.PI / 3f; var at = new Vector3(Mathf.Cos(a) * .07f, 1.3f, -.3f + Mathf.Sin(a) * .07f); float len = .14f + (i % 3) * .06f;
                        FRod(at, at + Vector3.down * .04f, .003f, FP.Twine, 4); FCyl(at + Vector3.down * (.04f + len), len, .012f, FP.Steel, 8); }
                    FRod(new Vector3(0f, 1.3f, -.3f), new Vector3(0f, 1.0f, -.3f), .003f, FP.Twine, 4); FBox(new Vector3(0f, .96f, -.3f), new Vector3(.06f, .08f, .005f), FP.Sky, 0f, 5f);
                    return true;

                case "oil_lamp":
                    FTable(.44f, .62f, .4f, FP.Oak, FP.OakDark, 1, 2);
                    FLathe(new Vector3(0f, .62f, 0f), new[]{ V(0, 0), V(.07f, 0), V(.08f, .03f), V(.06f, .06f), V(.03f, .08f), V(.04f, .1f), V(0, .1f) }, FP.Brass, 14);
                    FLathe(new Vector3(0f, .72f, 0f), new[]{ V(.03f, 0), V(.05f, .05f), V(.03f, .14f), V(.035f, .17f), V(0, .17f) }, FP.Glass, 12);
                    FBlob(new Vector3(0f, .78f, 0f), new Vector3(.015f, .03f, .015f), FP.Flame, 6, 4);
                    FBox(new Vector3(.12f, .63f, -.08f), new Vector3(.06f, .02f, .04f), FP.Red, 20f, 5f);
                    return true;
                case "wall_sconce":
                    FStones(new Vector3(0f, .7f, .1f), new Vector3(.52f, 1.4f, .14f), FP.StoneWarm, FP.Stone, .18f);
                    FBox(new Vector3(0f, 1.1f, .01f), new Vector3(.12f, .18f, .03f), FP.Brass, 0f, 4f);
                    FCurve(new[]{ new Vector3(0f, 1.04f, 0f), new Vector3(0f, 1.0f, -.12f), new Vector3(0f, 1.06f, -.18f) }, .012f, FP.Brass);
                    FLathe(new Vector3(0f, 1.06f, -.18f), new[]{ V(0, 0), V(.045f, 0), V(.05f, .025f), V(0, .025f) }, FP.Brass, 12); FCandle(new Vector3(0f, 1.085f, -.18f), .12f, .018f);
                    return true;
                case "garden_glow_jar":
                    FCyl(Vector3.zero, 1.0f, .018f, FP.IronDark, 6);
                    FCurve(new[]{ new Vector3(0f, 1.0f, 0f), new Vector3(0f, 1.1f, -.08f), new Vector3(0f, 1.04f, -.16f) }, .012f, FP.IronDark);
                    FRod(new Vector3(0f, 1.04f, -.16f), new Vector3(0f, .96f, -.16f), .004f, FP.Iron);
                    FLathe(new Vector3(0f, .72f, -.16f), new[]{ V(0, 0), V(.07f, 0), V(.08f, .1f), V(.07f, .2f), V(.05f, .22f), V(.05f, .24f), V(0, .24f) }, FP.Glass, 12);
                    for (int i = 0; i < 5; i++) FBlob(new Vector3(Range(fr, -.04f, .04f), .78f + Range(fr, 0f, .12f), -.16f + Range(fr, -.04f, .04f)), Vector3.one * .014f, FP.Glow, 5, 3);
                    FCyl(new Vector3(0f, .96f, -.16f), .02f, .055f, FP.Iron, 10);
                    return true;
                case "hearth_screen":
                    for (int i = -1; i <= 1; i++)
                        FUnder(new Vector3(i * .28f, 0f, i == 0 ? 0f : .08f), i * -25f, () =>
                        {
                            foreach (float x in new[]{ -.13f, .13f }) FRod(new Vector3(x, 0f, 0f), new Vector3(x, .78f, 0f), .012f, FP.IronDark);
                            foreach (float y in new[]{ .05f, .75f }) FRod(new Vector3(-.13f, y, 0f), new Vector3(.13f, y, 0f), .012f, FP.IronDark);
                            FBox(new Vector3(0f, .4f, 0f), new Vector3(.24f, .66f, .006f), Shade(FP.IronDark, 1.3f), 0f, 6f);
                            FBlob(new Vector3(0f, .52f, -.01f), new Vector3(.05f, .08f, .01f), FP.Brass, 6, 4);
                        });
                    return true;
                case "fire_poker_stand":
                    FLathe(Vector3.zero, new[]{ V(0, 0), V(.14f, 0), V(.14f, .03f), V(.04f, .05f), V(0, .05f) }, FP.IronDark, 12);
                    FCyl(new Vector3(0f, .05f, 0f), .8f, .015f, FP.IronDark, 8);
                    FLathe(new Vector3(0f, .66f, 0f), new[]{ V(.1f, -.008f), V(.11f, 0f), V(.1f, .008f) }, FP.Brass, 14);
                    for (int i = 0; i < 4; i++)
                    {
                        float a = i * Mathf.PI * .5f + .4f; Vector3 top = new Vector3(Mathf.Cos(a) * .1f, .74f, Mathf.Sin(a) * .1f), low = new Vector3(Mathf.Cos(a) * .08f, .08f, Mathf.Sin(a) * .08f);
                        FRod(low, top, .01f, FP.IronDark); FBlob(top + Vector3.up * .03f, Vector3.one * .02f, FP.Brass, 6, 4);
                        if (i == 1) FBox(low + Vector3.up * .06f, new Vector3(.08f, .1f, .01f), FP.IronDark); if (i == 2) FBox(low + Vector3.up * .06f, new Vector3(.06f, .12f, .04f), FP.Straw);
                    }
                    return true;
                case "rain_canopy":
                    foreach (float x in new[]{ -1f, 1f }) foreach (float z in new[]{ -1f, 1f }) FRod(new Vector3(x * .8f, 0f, z * .36f), new Vector3(x * .8f, 1.8f + z * .15f, z * .36f), .02f, FP.Oak);
                    FCloth(new Vector3(0f, 1.84f, 0f), new Vector3(1.72f, .03f, .86f), FP.Navy, FP.Sky, 4f, 0f, -12f);
                    foreach (float x in new[]{ -1f, 1f }) FRod(new Vector3(x * .8f, 1.9f, -.36f), new Vector3(x * .86f, 0f, -.42f), .004f, FP.Twine, 4);
                    return true;
                case "sun_awning":
                    foreach (float x in new[]{ -1f, 1f }) { FRod(new Vector3(x * .8f, 0f, -.36f), new Vector3(x * .8f, 1.6f, -.36f), .025f, FP.CreamPaint); FRod(new Vector3(x * .8f, 0f, .38f), new Vector3(x * .8f, 1.95f, .38f), .025f, FP.CreamPaint); }
                    FCloth(new Vector3(0f, 1.78f, 0f), new Vector3(1.7f, .03f, .82f), FP.Cloth, FP.Cream, 6f, 0f, -24f);
                    for (float x = -.78f; x <= .79f; x += .13f) FBlob(new Vector3(x, 1.58f, -.39f), new Vector3(.06f, .05f, .012f), Mathf.RoundToInt(x * 7.7f) % 2 == 0 ? FP.Cloth : FP.Cream, 6, 3);
                    return true;
                case "weather_vane":
                    FBox(new Vector3(0f, .05f, 0f), new Vector3(.24f, .1f, .24f), FP.Stone, 0f, 3f);
                    FCyl(new Vector3(0f, .1f, 0f), 1.9f, .02f, FP.IronDark, 8);
                    FRod(new Vector3(-.2f, 1.6f, 0f), new Vector3(.2f, 1.6f, 0f), .01f, FP.IronDark); FRod(new Vector3(0f, 1.6f, -.2f), new Vector3(0f, 1.6f, .2f), .01f, FP.IronDark);
                    foreach (Vector3 end in new[]{ new Vector3(0f, 1.6f, .22f), new Vector3(.22f, 1.6f, 0f), new Vector3(0f, 1.6f, -.22f), new Vector3(-.22f, 1.6f, 0f) }) FBox(end, new Vector3(.05f, .06f, .01f), FP.Gold, Mathf.Atan2(end.x, end.z) * Mathf.Rad2Deg, 6f);
                    FRod(new Vector3(-.3f, 1.9f, 0f), new Vector3(.3f, 1.9f, 0f), .012f, FP.IronDark); FBox(new Vector3(.3f, 1.9f, 0f), new Vector3(.08f, .08f, .01f), FP.IronDark, 0f, 6f, 0f, 45f);
                    FBlob(new Vector3(-.05f, 2.02f, 0f), new Vector3(.12f, .08f, .012f), FP.IronDark, 8, 4); FBlob(new Vector3(.07f, 2.1f, 0f), new Vector3(.04f, .05f, .012f), FP.IronDark, 6, 4);
                    FBlob(new Vector3(-.16f, 2.08f, 0f), new Vector3(.06f, .1f, .012f), FP.IronDark, 6, 4); FBlob(new Vector3(.08f, 2.16f, 0f), new Vector3(.02f, .02f, .014f), FP.Scarlet, 5, 3);
                    return true;
                case "wind_spinner":
                {
                    FCyl(Vector3.zero, 1.4f, .02f, FP.CreamPaint, 8);
                    Color[] petals = { FP.Scarlet, FP.Blossom, FP.Sky, FP.Moss };
                    for (int i = 0; i < 4; i++) FUnder(new Vector3(0f, 1.4f, -.04f), 0f, () => FBox(Quaternion.Euler(0f, 0f, i * 90f) * new Vector3(.1f, 0f, 0f), new Vector3(.18f, .1f, .006f), petals[i], 0f, 6f, 20f, i * 90f));
                    FBlob(new Vector3(0f, 1.4f, -.05f), Vector3.one * .02f, FP.Gold, 6, 4);
                    FCyl(new Vector3(.25f, 0f, .15f), .9f, .015f, FP.CreamPaint, 8);
                    for (int i = 0; i < 4; i++) FUnder(new Vector3(.25f, .9f, .12f), 0f, () => FBox(Quaternion.Euler(0f, 0f, i * 90f + 45f) * new Vector3(.06f, 0f, 0f), new Vector3(.11f, .06f, .005f), petals[(i + 2) % 4], 0f, 6f, 20f, i * 90f + 45f));
                    return true;
                }
                case "moon_lantern":
                {
                    FBox(new Vector3(0f, .04f, 0f), new Vector3(.22f, .08f, .22f), FP.StoneWarm, 0f, 3f);
                    FCyl(new Vector3(0f, .08f, 0f), 1.4f, .03f, FP.Walnut, 8);
                    FCurve(new[]{ new Vector3(0f, 1.48f, 0f), new Vector3(0f, 1.62f, -.12f), new Vector3(0f, 1.56f, -.28f) }, .015f, FP.Walnut);
                    Color moon = Mix(FP.Sky, FP.Snow, .5f);
                    FLathe(new Vector3(0f, 1.06f, -.28f), new[]{ V(0, 0), V(.12f, .03f), V(.2f, .15f), V(.21f, .25f), V(.18f, .36f), V(.08f, .44f), V(0, .46f) }, moon, 16, (t, a) => Mathf.FloorToInt(t * 10f) % 3 == 0 ? Shade(moon, .85f) : moon);
                    FRod(new Vector3(0f, 1.06f, -.28f), new Vector3(0f, .92f, -.28f), .005f, FP.Scarlet, 4); FBlob(new Vector3(0f, .9f, -.28f), new Vector3(.02f, .04f, .02f), FP.Scarlet, 6, 4);
                    return true;
                }
            }
            return false;
        }
    }
}
