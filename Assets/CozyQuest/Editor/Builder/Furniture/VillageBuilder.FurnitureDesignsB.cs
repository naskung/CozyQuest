using UnityEngine;
using static CozyQuest.Editor.Sculpt;

namespace CozyQuest.Editor
{
    // The designs, part two: the kitchen, the garden and the home.
    public static partial class VillageBuilder
    {
        static bool KitchenGardenHome(string id)
        {
            switch (id)
            {
                // ---- Cooking.
                case "campfire":
                    for (int i = 0; i < 10; i++) { float a = i * Mathf.PI * .2f; FBlob(new Vector3(Mathf.Cos(a) * .33f, .075f, Mathf.Sin(a) * .33f), new Vector3(.09f, .07f, .08f), Mix(FP.Stone, FP.StoneDark, (float)fr.NextDouble()), 8, 5, .06f); }
                    foreach (float a in new[]{ 0f, 120f, 240f }) Log(fx, FPlace(Quaternion.Euler(0f, a, 0f) * new Vector3(0f, .17f, .1f), Quaternion.Euler(0f, a, 0f) * Quaternion.Euler(55f, 0f, 0f)), .42f, .045f, (int)a);
                    FFlame(new Vector3(0f, .04f, 0f), .42f);
                    foreach (float x in new[]{ -1f, 1f }) { FRod(new Vector3(x * .38f, 0f, .12f), new Vector3(x * .38f, .62f, .12f), .015f, FP.OakDark); FRod(new Vector3(x * .38f, .55f, .12f), new Vector3(x * .43f, .66f, .12f), .01f, FP.OakDark); }
                    FRod(new Vector3(-.42f, .62f, .12f), new Vector3(.42f, .62f, .12f), .012f, FP.Oak);
                    return true;
                case "cooking_hearth":
                    FStones(new Vector3(0f, .45f, .2f), new Vector3(1.56f, .9f, .38f), FP.Stone, FP.StoneWarm, .22f);
                    FBox(new Vector3(0f, .32f, 0f), new Vector3(.7f, .5f, .04f), FP.IronDark, 0f, 5f);
                    FStones(new Vector3(0f, .06f, -.12f), new Vector3(1.2f, .12f, .3f), FP.StoneWarm, FP.Stone, .24f);
                    for (int i = 0; i < 2; i++) Log(fx, FPlace(new Vector3(0f, .16f + i * .05f, -.12f), Quaternion.Euler(0f, 90f + i * 30f, 90f)), .4f, .045f, i);
                    FFlame(new Vector3(0f, .15f, -.12f), .3f);
                    FPlank(new Vector3(0f, .94f, 0f), new Vector3(1.64f, .08f, .44f), FP.Oak);
                    FPot(new Vector3(-.5f, .98f, 0f), .16f, .07f, FP.Clay); FPot(new Vector3(-.3f, .98f, .02f), .12f, .05f, FP.CreamPaint, FP.Navy); FCandle(new Vector3(.55f, .98f, 0f), .12f);
                    FRod(new Vector3(.62f, .2f, -.08f), new Vector3(.62f, .78f, -.08f), .015f, FP.IronDark); FRod(new Vector3(.62f, .76f, -.08f), new Vector3(0f, .76f, -.14f), .012f, FP.IronDark);
                    FRod(new Vector3(0f, .76f, -.14f), new Vector3(0f, .56f, -.14f), .006f, FP.IronDark);
                    FPot(new Vector3(0f, .4f, -.14f), .16f, .12f, FP.Copper, null, .9f);
                    return true;
                case "clay_oven":
                    FStones(new Vector3(0f, .3f, 0f), new Vector3(.84f, .6f, .8f), FP.StoneWarm, FP.Stone, .22f);
                    FLathe(new Vector3(0f, .6f, 0f), new[]{ V(0, 0), V(.4f, 0), V(.41f, .12f), V(.35f, .34f), V(.2f, .5f), V(0, .56f) }, FP.Clay, 16);
                    FBox(new Vector3(0f, .72f, -.34f), new Vector3(.24f, .2f, .12f), FP.Ink, 0f, 2.6f);
                    FBox(new Vector3(0f, .69f, -.37f), new Vector3(.17f, .1f, .1f), FP.Ember, 0f, 3f);
                    FCyl(new Vector3(0f, 1.1f, .12f), .14f, .05f, Shade(FP.Clay, .9f), 10);
                    FRod(new Vector3(.36f, .02f, -.36f), new Vector3(.4f, .9f, -.3f), .014f, FP.Oak); FBox(new Vector3(.36f, .06f, -.37f), new Vector3(.2f, .012f, .16f), FP.Pine, 0f, 5f, 80f);
                    return true;
                case "iron_range":
                    FLegs(.8f, .56f, .12f, .03f, FP.IronDark, true, .05f);
                    FBox(new Vector3(0f, .46f, 0f), new Vector3(.8f, .66f, .56f), FP.IronDark, 0f, 5f);
                    FBox(new Vector3(0f, .81f, 0f), new Vector3(.84f, .04f, .6f), FP.Iron, 0f, 5f);
                    FBox(new Vector3(-.14f, .42f, -.29f), new Vector3(.34f, .3f, .02f), FP.Iron, 0f, 6f); FBox(new Vector3(-.14f, .44f, -.3f), new Vector3(.14f, .08f, .01f), FP.Ember, 0f, 6f);
                    FBox(new Vector3(.24f, .42f, -.29f), new Vector3(.2f, .3f, .02f), FP.Iron, 0f, 6f);
                    FRod(new Vector3(-.36f, .7f, -.32f), new Vector3(.36f, .7f, -.32f), .01f, FP.Brass); FCloth(new Vector3(.1f, .6f, -.33f), new Vector3(.16f, .22f, .01f), FP.Cream, FP.Cloth, 3f);
                    foreach (float x in new[]{ -.2f, .2f }) FLathe(new Vector3(x, .83f, -.05f), new[]{ V(.08f, 0), V(.1f, .01f), V(.08f, .02f) }, FP.IronDark, 14);
                    FPot(new Vector3(-.2f, .84f, -.05f), .16f, .09f, FP.Copper, null, .5f); FCurve(new[]{ new Vector3(-.12f, .9f, -.05f), new Vector3(-.06f, .96f, -.05f), new Vector3(-.04f, 1.0f, -.05f) }, .012f, FP.Copper);
                    FCyl(new Vector3(.25f, .83f, .2f), .9f, .06f, FP.IronDark, 10);
                    return true;
                case "cooking_pot":
                    for (int i = 0; i < 7; i++) { float a = i * Mathf.PI * 2f / 7f; FBlob(new Vector3(Mathf.Cos(a) * .25f, .04f, Mathf.Sin(a) * .25f), new Vector3(.07f, .05f, .06f), FP.StoneDark, 8, 5); }
                    FFlame(new Vector3(0f, .03f, 0f), .26f);
                    foreach (float a in new[]{ 0f, 120f, 240f }) FRod(Quaternion.Euler(0f, a, 0f) * new Vector3(0f, 0f, .4f), new Vector3(0f, 1.1f, 0f), .016f, FP.OakDark);
                    FRod(new Vector3(0f, 1.08f, 0f), new Vector3(0f, .62f, 0f), .006f, FP.IronDark);
                    FPot(new Vector3(0f, .28f, 0f), .3f, .19f, FP.IronDark, null, .95f);
                    FCyl(new Vector3(0f, .54f, 0f), .01f, .17f, FP.Orange, 14);
                    FCurve(new[]{ new Vector3(-.18f, .56f, 0f), new Vector3(0f, .66f, 0f), new Vector3(.18f, .56f, 0f) }, .008f, FP.Iron);
                    return true;
                case "grill_rack":
                    FStones(new Vector3(0f, .3f, 0f), new Vector3(.74f, .6f, .5f), FP.Stone, FP.StoneDark, .22f);
                    FBox(new Vector3(0f, .62f, 0f), new Vector3(.6f, .04f, .4f), FP.IronDark, 0f, 5f);
                    for (int i = 0; i < 7; i++) FBlob(new Vector3(Range(fr, -.24f, .24f), .64f, Range(fr, -.14f, .14f)), Vector3.one * .03f, FP.Ember, 6, 4);
                    for (float z = -.18f; z <= .181f; z += .045f) FRod(new Vector3(-.32f, .7f, z), new Vector3(.32f, .7f, z), .007f, FP.Iron);
                    foreach (float x in new[]{ -.12f, .12f }) { FBlob(new Vector3(x, .74f, 0f), new Vector3(.05f, .03f, .15f), FP.Steel, 10, 5); FBlob(new Vector3(x, .74f, .15f), new Vector3(.04f, .02f, .04f), FP.Steel, 6, 4); }
                    FLathe(new Vector3(.24f, .72f, 0f), new[]{ V(0, 0), V(.03f, .02f), V(.035f, .12f), V(.02f, .16f), V(0, .16f) }, FP.Blossom, 10, null, Quaternion.Euler(90f, 0f, 0f));
                    return true;
                case "prep_table":
                    FTable(1.5f, .8f, .62f, FP.Birch, FP.Oak, 1, 4);
                    FBox(new Vector3(-.3f, .815f, 0f), new Vector3(.42f, .03f, .28f), FP.Pine, 6f, 5f);
                    FBox(new Vector3(-.28f, .835f, -.02f), new Vector3(.2f, .006f, .04f), FP.Steel, 30f, 6f); FBox(new Vector3(-.4f, .84f, .06f), new Vector3(.08f, .025f, .03f), FP.Walnut, 30f);
                    for (int i = 0; i < 4; i++) FLathe(new Vector3(-.15f + i * .03f, .83f, .1f), new[]{ V(.018f, 0), V(0, .14f) }, FP.Orange, 8, null, Quaternion.Euler(0f, i * 20f, 88f));
                    FBlob(new Vector3(.25f, .88f, .02f), new Vector3(.1f, .08f, .1f), FP.LeafLight, 10, 6, .1f);
                    FLathe(new Vector3(.52f, .82f, -.05f), new[]{ V(0, 0), V(.06f, 0), V(.12f, .06f), V(.13f, .08f), V(.11f, .065f), V(0, .02f) }, FP.CreamPaint, 14);
                    FProduce(new Vector3(.52f, .88f, -.05f), .16f, .16f, FP.Scarlet, FP.Orange, 4);
                    FLying(new Vector3(0f, .84f, -.2f), .36f, .025f, FP.Pine);
                    return true;
                case "drying_rack":
                    foreach (float x in new[]{ -.38f, .38f }) { FRod(new Vector3(x, 0f, -.28f), new Vector3(x, 1.3f, 0f), .02f, FP.OakDark); FRod(new Vector3(x, 0f, .28f), new Vector3(x, 1.3f, 0f), .02f, FP.OakDark); }
                    FRod(new Vector3(-.42f, 1.28f, 0f), new Vector3(.42f, 1.28f, 0f), .018f, FP.Oak);
                    foreach (float z in new[]{ -.12f, .12f }) FRod(new Vector3(-.4f, .74f, z), new Vector3(.4f, .74f, z), .012f, FP.Oak);
                    for (int i = 0; i < 4; i++) { float x = -.27f + i * .18f; FRod(new Vector3(x, 1.27f, 0f), new Vector3(x, 1.18f, 0f), .004f, FP.Twine); FBlob(new Vector3(x, 1.02f, 0f), new Vector3(.04f, .16f, .015f), FP.Steel, 8, 5); }
                    for (int i = 0; i < 4; i++) FBundle(new Vector3(-.27f + i * .18f, .73f, -.12f), .2f, i % 2 == 0 ? FP.Leaf : FP.Lilac);
                    for (int i = 0; i < 5; i++) FLathe(new Vector3(-.3f + i * .15f, .66f, .12f), new[]{ V(0, 0), V(.04f, 0), V(.04f, .012f), V(0, .012f) }, FP.Blossom, 10, null, Quaternion.Euler(90f, 0f, 0f));
                    return true;
                case "smokehouse":
                    FHut(.78f, .76f, 1.1f, .38f, FP.OakDark, FP.Slate, FP.Walnut, false);
                    FBox(new Vector3(0f, 1.62f, 0f), new Vector3(.12f, .12f, .12f), FP.OakDark, 0f, 5f);
                    FBlob(new Vector3(.05f, 1.84f, .02f), new Vector3(.1f, .09f, .1f), FP.Snow, 8, 5, .15f); FBlob(new Vector3(.12f, 2.0f, .06f), new Vector3(.08f, .07f, .08f), FP.Snow, 8, 5, .15f);
                    return true;
                case "preserving_station":
                    FTable(.84f, .78f, .56f, FP.Pine, FP.Oak, 0, 3);
                    FJars(new Vector3(-.4f, .78f, -.12f), .5f, .18f);
                    FPot(new Vector3(.22f, .78f, .06f), .2f, .12f, FP.Copper, null, .95f); FCyl(new Vector3(.22f, .96f, .06f), .01f, .11f, FP.Scarlet, 12);
                    FBasket(new Vector3(-.2f, .78f, .14f), .1f, .08f, FP.Straw); FProduce(new Vector3(-.2f, .86f, .14f), .14f, .14f, FP.Plum, FP.Scarlet, 6);
                    FLathe(new Vector3(.35f, .78f, -.18f), new[]{ V(.01f, 0), V(.01f, .05f), V(.06f, .1f), V(0, .1f) }, FP.Steel, 10);
                    return true;

                case "bread_oven":
                    FBricks(new Vector3(0f, .3f, 0f), new Vector3(.84f, .6f, .76f), FP.Brick);
                    FLathe(new Vector3(0f, .6f, 0f), new[]{ V(0, 0), V(.4f, 0), V(.39f, .2f), V(.3f, .4f), V(.14f, .52f), V(0, .55f) }, FP.Brick, 16, (t, a) => Mathf.FloorToInt(t * 10f) % 2 == 0 ? FP.Brick : Shade(FP.Brick, .82f));
                    FBox(new Vector3(0f, .73f, -.33f), new Vector3(.26f, .22f, .12f), FP.Ink, 0f, 2.6f); FBox(new Vector3(0f, .7f, -.36f), new Vector3(.18f, .12f, .1f), FP.Ember, 0f, 3f);
                    FCyl(new Vector3(.12f, 1.05f, .1f), .3f, .07f, FP.Brick, 8);
                    FPlank(new Vector3(0f, .6f, -.42f), new Vector3(.6f, .03f, .1f), FP.Oak);
                    for (int i = 0; i < 3; i++) FBlob(new Vector3(-.18f + i * .18f, .64f, -.42f), new Vector3(.07f, .04f, .045f), FP.Pine, 10, 6);
                    return true;
                case "soup_kettle":
                    foreach (float a in new[]{ 0f, 120f, 240f }) FRod(Quaternion.Euler(0f, a, 0f) * new Vector3(0f, 0f, .3f), Quaternion.Euler(0f, a, 0f) * new Vector3(0f, .5f, .26f), .018f, FP.IronDark);
                    FLathe(new Vector3(0f, .46f, 0f), new[]{ V(.28f, 0), V(.3f, .02f), V(.28f, .04f) }, FP.IronDark, 16);
                    FFlame(new Vector3(0f, .02f, 0f), .24f);
                    FPot(new Vector3(0f, .3f, 0f), .42f, .3f, FP.IronDark, null, .92f);
                    FCyl(new Vector3(0f, .68f, 0f), .01f, .26f, FP.Mustard, 16);
                    FRod(new Vector3(.1f, .7f, .05f), new Vector3(.34f, 1.0f, .08f), .012f, FP.Oak); FLathe(new Vector3(.1f, .66f, .05f), new[]{ V(0, 0), V(.05f, .02f), V(.05f, .04f), V(0, .04f) }, FP.Oak, 10);
                    return true;
                case "tea_station":
                    FTable(.72f, .72f, .5f, FP.Cherry, FP.Walnut, 1, 3);
                    FPot(new Vector3(-.12f, .72f, 0f), .16f, .09f, FP.CreamPaint, FP.Sky, .55f);
                    FCurve(new[]{ new Vector3(-.03f, .78f, 0f), new Vector3(.03f, .82f, 0f), new Vector3(.06f, .86f, 0f) }, .01f, FP.CreamPaint); FCurve(new[]{ new Vector3(-.2f, .84f, 0f), new Vector3(-.25f, .8f, 0f), new Vector3(-.2f, .76f, 0f) }, .008f, FP.CreamPaint);
                    for (int i = 0; i < 3; i++)
                    {
                        var at = new Vector3(.08f + i * .09f, .72f, -.12f + (i % 2) * .1f);
                        FCyl(at, .008f, .045f, FP.White, 12);
                        FLathe(at + Vector3.up * .008f, new[]{ V(0, 0), V(.022f, 0), V(.032f, .045f), V(0, .04f) }, FP.White, 10, (t, a) => t > .6f ? FP.Sky : FP.White);
                    }
                    FCyl(new Vector3(.24f, .72f, .14f), .12f, .045f, FP.Red, 10); FCyl(new Vector3(.24f, .84f, .14f), .02f, .048f, FP.Gold, 10);
                    return true;
                case "fermentation_barrel":
                    foreach (float x in new[]{ -.25f, .25f }) { FPlank(new Vector3(x, .1f, 0f), new Vector3(.08f, .2f, .6f), FP.OakDark); }
                    {
                        // On its side: the cask's own axis turned to run along x.
                        Matrix4x4 upright = fRoot; fRoot = fRoot * Matrix4x4.TRS(new Vector3(-.36f, .36f, 0f), Quaternion.Euler(0f, 0f, -90f), Vector3.one);
                        FCask(Vector3.zero, .74f, .28f, FP.Oak, FP.Iron, FP.OakDark); fRoot = upright;
                    }
                    FRod(new Vector3(.4f, .3f, 0f), new Vector3(.48f, .3f, 0f), .018f, FP.Brass); FBox(new Vector3(.47f, .34f, 0f), new Vector3(.03f, .06f, .02f), FP.Brass);
                    FLathe(new Vector3(.36f, 0f, -.3f), new[]{ V(0, 0), V(.045f, 0), V(.05f, .12f), V(0, .12f) }, FP.Pine, 10);
                    return true;
                case "cheese_press":
                    foreach (float x in new[]{ -1f, 1f }) FPlank(new Vector3(x * .26f, .5f, 0f), new Vector3(.07f, 1f, .07f), FP.Oak);
                    FPlank(new Vector3(0f, .05f, 0f), new Vector3(.66f, .1f, .44f), FP.OakDark); FPlank(new Vector3(0f, .98f, 0f), new Vector3(.62f, .08f, .1f), FP.OakDark);
                    FCyl(new Vector3(0f, .1f, 0f), .2f, .14f, FP.Pine, 14); FCyl(new Vector3(0f, .3f, 0f), .04f, .15f, FP.OakDark, 14);
                    FRod(new Vector3(0f, .34f, 0f), new Vector3(0f, 1.1f, 0f), .025f, FP.Brass); FRod(new Vector3(-.14f, 1.1f, 0f), new Vector3(.14f, 1.1f, 0f), .015f, FP.Oak);
                    for (int i = 0; i < 2; i++) FCyl(new Vector3(.34f, i * .1f, -.24f), .09f, .1f, FP.Mustard, 14);
                    return true;
                case "flour_mill":
                    FTable(.7f, .46f, .6f, FP.Oak, FP.OakDark, 0, 3);
                    FCyl(new Vector3(0f, .46f, 0f), .1f, .28f, FP.Stone, 18); FCyl(new Vector3(0f, .56f, 0f), .09f, .27f, FP.StoneWarm, 18);
                    FCyl(new Vector3(0f, .65f, 0f), .02f, .05f, FP.StoneDark, 10); FRod(new Vector3(.2f, .65f, 0f), new Vector3(.2f, .9f, 0f), .018f, FP.Oak);
                    foreach (float x in new[]{ -.3f, .32f }) { FBlob(new Vector3(x, .22f, -.34f), new Vector3(.12f, .2f, .1f), FP.Linen, 10, 6, .1f); FBlob(new Vector3(x, .42f, -.34f), new Vector3(.04f, .04f, .04f), FP.Twine, 6, 4); }
                    FBlob(new Vector3(0f, .47f, -.26f), new Vector3(.08f, .01f, .04f), FP.White, 8, 4);
                    return true;
                case "butter_churn":
                    FLathe(Vector3.zero, new[]{ V(0, 0), V(.2f, 0), V(.19f, .3f), V(.15f, .7f), V(.12f, .74f), V(0, .74f) }, FP.Pine, 16, (t, a) => Shade(FP.Pine, Mathf.FloorToInt(a / 6.2832f * 16f) % 2 == 0 ? .92f : 1.04f));
                    foreach (float y in new[]{ .08f, .5f }) FLathe(new Vector3(0f, y, 0f), new[]{ V(.2f - y * .06f, 0), V(.21f - y * .06f, .02f), V(.2f - y * .06f, .04f) }, FP.Iron, 16);
                    FRod(new Vector3(0f, .74f, 0f), new Vector3(0f, 1.2f, 0f), .018f, FP.Oak); FRod(new Vector3(-.06f, 1.2f, 0f), new Vector3(.06f, 1.2f, 0f), .018f, FP.Oak);
                    FCyl(new Vector3(.3f, 0f, -.2f), .06f, .1f, FP.CreamPaint, 12); FBlob(new Vector3(.3f, .08f, -.2f), new Vector3(.06f, .03f, .05f), FP.Blossom, 8, 4);
                    return true;
                case "pickling_crock":
                    FPot(Vector3.zero, .56f, .28f, FP.CreamPaint, FP.Navy, .85f);
                    FCyl(new Vector3(0f, .56f, 0f), .03f, .24f, FP.Oak, 16); FBlob(new Vector3(0f, .62f, 0f), new Vector3(.08f, .05f, .07f), FP.Stone, 8, 5);
                    for (int i = 0; i < 3; i++) { var at = new Vector3(-.32f + i * .06f, 0f, -.28f + (i % 2) * .08f); FCyl(at, .16f, .045f, FP.Glass, 10); FCyl(at, .12f, .04f, FP.Moss, 10); FCyl(at + Vector3.up * .16f, .02f, .048f, FP.Brass, 10); }
                    return true;
                case "jam_pot":
                    FLegs(.4f, .4f, .3f, .015f, FP.IronDark, false, .03f);
                    FLathe(new Vector3(0f, .3f, 0f), new[]{ V(.2f, 0), V(.22f, .02f), V(.2f, .04f) }, FP.IronDark, 16);
                    FPot(new Vector3(0f, .3f, 0f), .18f, .2f, FP.Copper, null, 1f); FCyl(new Vector3(0f, .46f, 0f), .01f, .18f, FP.Scarlet, 16);
                    FRod(new Vector3(.2f, .44f, 0f), new Vector3(.38f, .46f, 0f), .015f, FP.Copper);
                    Color[] jams = { FP.Scarlet, FP.Plum, FP.Orange };
                    for (int i = 0; i < 3; i++) { var at = new Vector3(-.3f + i * .1f, 0f, -.3f); FCyl(at, .12f, .04f, jams[i], 10); FCloth(at + Vector3.up * .13f, new Vector3(.1f, .03f, .1f), FP.Cream, FP.Cloth, 2f); }
                    FBasket(new Vector3(.28f, 0f, -.28f), .1f, .08f, FP.Straw); FProduce(new Vector3(.28f, .08f, -.28f), .12f, .12f, FP.Scarlet, FP.Plum, 5);
                    return true;
                case "cold_pantry":
                    FStones(new Vector3(0f, .6f, .02f), new Vector3(.84f, 1.2f, .5f), FP.Stone, FP.StoneWarm, .22f);
                    foreach (float x in new[]{ -.2f, .2f }) { FBox(new Vector3(x, .6f, -.24f), new Vector3(.36f, .9f, .03f), FP.Oak, 0f, 6f);
                        for (int i = 0; i < 4; i++) FBox(new Vector3(x, .9f + i * .04f, -.26f), new Vector3(.24f, .012f, .01f), FP.OakDark, 0f, 6f); FBlob(new Vector3(x * .3f, .6f, -.27f), Vector3.one * .015f, FP.Iron, 6, 4); }
                    FCyl(new Vector3(-.15f, 1.2f, 0f), .1f, .14f, FP.Mustard, 16); FPot(new Vector3(.2f, 1.2f, 0f), .22f, .08f, FP.CreamPaint, FP.Sky, .6f);
                    return true;

                // ---- The garden.
                case "rain_barrel":
                    FBox(new Vector3(0f, .07f, 0f), new Vector3(.7f, .14f, .7f), FP.Stone, 0f, 3.4f);
                    FCask(new Vector3(0f, .14f, 0f), .76f, .3f, FP.Oak, FP.Iron, FP.Water);
                    FRod(new Vector3(0f, .3f, -.29f), new Vector3(0f, .3f, -.38f), .016f, FP.Brass); FBox(new Vector3(0f, .34f, -.36f), new Vector3(.04f, .05f, .02f), FP.Brass);
                    FPlank(new Vector3(.08f, 1.1f, .2f), new Vector3(.12f, .04f, .5f), FP.OakDark, 0f, -25f);
                    FBox(new Vector3(.2f, .02f, -.3f), new Vector3(.2f, .02f, .12f), FP.Water, 0f, 3f);
                    return true;
                case "compost_bin":
                    foreach (float x in new[]{ -1f, 1f }) foreach (float z in new[]{ -1f, 1f }) FPlank(new Vector3(x * .38f, .32f, z * .38f), new Vector3(.06f, .64f, .06f), FP.OakDark);
                    for (int i = 0; i < 4; i++)
                    {
                        float y = .1f + i * .15f;
                        foreach (float z in new[]{ -1f, 1f }) FPlank(new Vector3(0f, y, z * .38f), new Vector3(.8f, .09f, .025f), FP.Pine);
                        foreach (float x in new[]{ -1f, 1f }) FPlank(new Vector3(x * .38f, y, 0f), new Vector3(.025f, .09f, .8f), FP.Pine);
                    }
                    FBlob(new Vector3(0f, .52f, 0f), new Vector3(.34f, .16f, .34f), FP.Soil, 12, 6, .15f);
                    for (int i = 0; i < 6; i++) FBlob(new Vector3(Range(fr, -.2f, .2f), .64f, Range(fr, -.2f, .2f)), new Vector3(.05f, .02f, .04f), i % 3 == 0 ? FP.Orange : FP.LeafLight, 6, 4);
                    FRod(new Vector3(.3f, .02f, -.44f), new Vector3(.36f, 1.1f, -.2f), .014f, FP.Oak);
                    for (int k = -1; k <= 1; k++) FRod(new Vector3(.3f + k * .03f, .02f, -.44f), new Vector3(.3f + k * .03f, .2f, -.4f), .006f, FP.Steel);
                    return true;
                case "fertiliser_mixer":
                    FLegs(.5f, .5f, .2f, .03f, FP.OakDark, false, .05f);
                    FCask(new Vector3(0f, .2f, 0f), .6f, .26f, FP.Pine, FP.Iron, FP.Soil);
                    FRod(new Vector3(0f, .7f, 0f), new Vector3(0f, .95f, 0f), .02f, FP.Iron); FRod(new Vector3(0f, .95f, 0f), new Vector3(.2f, .95f, 0f), .015f, FP.Iron); FRod(new Vector3(.2f, .95f, 0f), new Vector3(.2f, 1.05f, 0f), .02f, FP.Oak);
                    foreach (float x in new[]{ -.3f, .32f }) { FBlob(new Vector3(x, .2f, -.34f), new Vector3(.12f, .2f, .09f), FP.Linen, 10, 6, .1f); FBox(new Vector3(x, .22f, -.43f), new Vector3(.08f, .06f, .004f), FP.LeafLight, 0f, 6f); }
                    return true;
                case "planting_bench":
                    FTable(1.5f, .78f, .56f, FP.Drift, FP.Oak, 0, 4);
                    FTop(new Vector3(0f, .22f, 0f), 1.3f, .44f, .03f, FP.Drift, 3);
                    for (int i = 0; i < 4; i++) FPotPlant(new Vector3(-.5f + i * .3f, .78f, (i % 2) * .1f - .05f), .07f, .1f, FP.Terracotta, FP.LeafLight, i == 2 ? FP.Pink : (Color?)null);
                    for (int i = 0; i < 3; i++) FLathe(new Vector3(.4f, .24f + i * .04f, 0f), new[]{ V(0, .12f), V(.1f, .12f), V(.075f, 0), V(0, 0) }, FP.Terracotta, 12);
                    FBlob(new Vector3(-.45f, .36f, 0f), new Vector3(.16f, .13f, .12f), FP.Linen, 10, 6, .1f);
                    FBox(new Vector3(.62f, .8f, -.15f), new Vector3(.05f, .012f, .1f), FP.Steel, 25f, 6f); FRod(new Vector3(.62f, .81f, -.1f), new Vector3(.66f, .82f, -.02f), .01f, FP.Oak);
                    return true;
                case "seed_maker":
                    FBox(new Vector3(0f, .3f, 0f), new Vector3(.56f, .56f, .44f), FP.Oak, 0f, 5.5f);
                    FBox(new Vector3(0f, .18f, -.225f), new Vector3(.3f, .12f, .02f), FP.OakDark, 0f, 6f); FBlob(new Vector3(0f, .18f, -.24f), Vector3.one * .015f, FP.Brass, 6, 4);
                    FLathe(new Vector3(0f, .58f, 0f), new[]{ V(.05f, 0), V(.2f, .2f), V(.22f, .22f), V(.2f, .24f), V(.04f, .03f) }, FP.Pine, 12);
                    FUnder(new Vector3(.31f, .38f, 0f), 0f, () => FWheel(Vector3.zero, .14f, .03f, FP.Oak, FP.Iron));
                    FRod(new Vector3(.34f, .38f, -.12f), new Vector3(.34f, .38f, -.18f), .015f, FP.Oak);
                    FBlob(new Vector3(-.36f, .18f, -.2f), new Vector3(.1f, .18f, .09f), FP.Linen, 10, 6, .1f);
                    for (int i = 0; i < 8; i++) FBlob(new Vector3(Range(fr, -.3f, .3f), .01f, -.34f + Range(fr, -.04f, .04f)), Vector3.one * .012f, FP.Straw, 5, 3);
                    return true;
                case "scarecrow":
                    Scarecrow(fx, fRoot * Matrix4x4.Scale(Vector3.one * .85f));
                    FBlob(new Vector3(.26f, .13f, -.24f), new Vector3(.15f, .12f, .14f), FP.Orange, 12, 6, .05f); FCyl(new Vector3(.26f, .23f, -.24f), .06f, .015f, FP.LeafDark, 6);
                    return true;
                case "beehive":
                    FLegs(.52f, .46f, .3f, .03f, FP.OakDark, false, .05f);
                    Color[] supers = { FP.CreamPaint, FP.Yellow, FP.CreamPaint };
                    for (int i = 0; i < 3; i++) FBox(new Vector3(0f, .41f + i * .21f, 0f), new Vector3(.5f, .2f, .44f), supers[i], 0f, 5.5f);
                    FBox(new Vector3(0f, .33f, -.23f), new Vector3(.2f, .03f, .02f), FP.Ink, 0f, 6f);
                    FGable(new Vector3(0f, .95f, 0f), .6f, .54f, .14f, FP.Oak);
                    for (int i = 0; i < 5; i++) FBlob(new Vector3(Range(fr, -.3f, .3f), Range(fr, .4f, 1f), -.32f + Range(fr, -.05f, .05f)), new Vector3(.012f, .01f, .016f), FP.Honey, 5, 3);
                    FCyl(new Vector3(.34f, 0f, -.3f), .12f, .05f, FP.Honey, 10); FCyl(new Vector3(.34f, .12f, -.3f), .02f, .052f, FP.Oak, 10);
                    return true;
                case "mushroom_log":
                {
                    Log(fx, FPlace(new Vector3(0f, .15f, 0f), Quaternion.Euler(0f, 90f, 90f)), .84f, .15f, 3);
                    Color[] caps = { FP.Scarlet, FP.Pine, FP.Leather, FP.Scarlet, FP.StoneWarm, FP.Pine, FP.Cherry };
                    for (int i = 0; i < 7; i++)
                    {
                        var at = new Vector3(0f, .2f + Range(fr, 0f, .08f), -.34f + i * .11f) + new Vector3(Range(fr, -.12f, .12f), 0f, 0f);
                        float r = Range(fr, .04f, .075f);
                        FCyl(at, r * 1.1f, r * .35f, FP.Cream, 8);
                        FLathe(at + Vector3.up * r, new[]{ V(0, 0), V(r * 1.1f, 0), V(r * 1.05f, r * .35f), V(r * .6f, r * .8f), V(0, r * .9f) }, caps[i], 12);
                        if (caps[i].r > .7f) FBlob(at + new Vector3(r * .3f, r * 1.7f, -r * .3f), Vector3.one * r * .15f, FP.White, 5, 3);
                    }
                    FBlob(new Vector3(0f, .31f, .15f), new Vector3(.1f, .03f, .18f), FP.Mossy, 8, 4, .1f);
                    return true;
                }
                case "herb_dryer":
                {
                    FFrame(.8f, 1.2f, .4f, FP.Oak, 2);
                    Color[] herbs = { FP.Lilac, FP.Leaf, FP.LeafLight, FP.Blossom, FP.Sage, FP.Lilac };
                    for (int i = 0; i < 6; i++) FBundle(new Vector3(-.3f + i * .12f, 1.12f, 0f), Range(fr, .18f, .28f), herbs[i]);
                    for (int i = 0; i < 5; i++) FBundle(new Vector3(-.26f + i * .13f, .7f, 0f), Range(fr, .14f, .2f), herbs[(i + 2) % herbs.Length]);
                    return true;
                }
                case "flower_press":
                    FTable(.6f, .6f, .5f, FP.Oak, FP.OakDark, 1, 3);
                    FPlank(new Vector3(0f, .63f, 0f), new Vector3(.4f, .05f, .32f), FP.Walnut);
                    for (int i = 0; i < 4; i++) FBox(new Vector3(0f, .67f + i * .018f, 0f), new Vector3(.34f, .012f, .26f), FP.Paper, 0f, 6f);
                    FPlank(new Vector3(0f, .76f, 0f), new Vector3(.4f, .05f, .32f), FP.Walnut);
                    foreach (float x in new[]{ -1f, 1f }) foreach (float z in new[]{ -1f, 1f }) { FRod(new Vector3(x * .17f, .6f, z * .13f), new Vector3(x * .17f, .84f, z * .13f), .01f, FP.Brass); FBox(new Vector3(x * .17f, .82f, z * .13f), new Vector3(.06f, .02f, .02f), FP.Brass); }
                    foreach (float x in new[]{ -.12f, .02f, .1f }) FBlob(new Vector3(x, .7f, -.14f), new Vector3(.025f, .006f, .025f), x < 0f ? FP.Pink : FP.Blossom, 6, 3);
                    FCyl(new Vector3(-.2f, .6f, -.18f), .12f, .035f, FP.Glass, 10); FBlooms(new Vector3(-.2f, .76f, -.18f), .05f, FP.Lilac, 4);
                    return true;

                case "potting_table":
                    FTable(1.5f, .85f, .56f, FP.Drift, FP.OakDark, 0, 4);
                    FPlank(new Vector3(0f, 1.2f, .26f), new Vector3(1.5f, .66f, .04f), FP.Drift);
                    for (int i = 0; i < 4; i++) { float x = -.5f + i * .3f; FRod(new Vector3(x, 1.4f, .22f), new Vector3(x, 1.4f, .18f), .01f, FP.IronDark); }
                    FRod(new Vector3(-.5f, 1.38f, .18f), new Vector3(-.5f, 1.1f, .18f), .012f, FP.Oak); FBox(new Vector3(-.5f, 1.08f, .18f), new Vector3(.06f, .08f, .01f), FP.Steel);
                    FRod(new Vector3(-.2f, 1.38f, .18f), new Vector3(-.2f, 1.18f, .18f), .01f, FP.Oak); FBox(new Vector3(-.2f, 1.16f, .18f), new Vector3(.12f, .02f, .01f), FP.Steel);
                    for (int i = 0; i < 3; i++) FLathe(new Vector3(.4f, .85f + i * .05f, -.05f), new[]{ V(0, .12f), V(.1f, .12f), V(.075f, 0), V(0, 0) }, FP.Terracotta, 12);
                    FPotPlant(new Vector3(0f, .85f, -.1f), .09f, .12f, FP.Terracotta, FP.Leaf, FP.Scarlet);
                    FBox(new Vector3(-.4f, .88f, -.05f), new Vector3(.34f, .05f, .22f), FP.Terracotta, 0f, 5f); FBlooms(new Vector3(-.4f, .92f, -.05f), .12f, FP.LeafLight, 10);
                    return true;
                case "irrigation_barrel":
                    FLegs(.56f, .56f, .42f, .035f, FP.OakDark, false, .06f);
                    FCask(new Vector3(0f, .42f, 0f), .7f, .27f, FP.Oak, FP.Iron, FP.Water);
                    FCurve(new[]{ new Vector3(.2f, .5f, -.18f), new Vector3(.34f, .44f, -.26f), new Vector3(.36f, .12f, -.3f), new Vector3(.4f, .03f, -.4f) }, .018f, FP.Copper);
                    FLathe(new Vector3(.3f, .47f, -.24f), new[]{ V(0, -.01f), V(.05f, -.01f), V(.05f, .01f), V(0, .01f) }, FP.Scarlet, 10, null, Quaternion.Euler(90f, -35f, 0f));
                    var coil = new Vector3[25];
                    for (int i = 0; i < coil.Length; i++) { float a = i * .5f; coil[i] = new Vector3(-.3f + Mathf.Cos(a) * .1f, .02f + i * .004f, -.3f + Mathf.Sin(a) * .1f); }
                    FCurve(coil, .014f, FP.Moss, 6, false);
                    return true;
                case "garden_trellis":
                    FPlanter(.8f, .2f, .3f, FP.Oak, FP.Leaf, null);
                    foreach (float x in new[]{ -1f, 1f }) FPlank(new Vector3(x * .38f, .9f, .05f), new Vector3(.05f, 1.6f, .05f), FP.OakDark);
                    // A square lattice between the uprights.
                    for (int i = -3; i <= 3; i++) FPlank(new Vector3(i * .1f, .98f, .05f), new Vector3(.022f, 1.46f, .02f), FP.Pine);
                    for (int i = 0; i < 9; i++) FPlank(new Vector3(0f, .34f + i * .16f, .065f), new Vector3(.72f, .022f, .02f), FP.Pine);
                    FPlants(() =>
                    {
                        for (int v = 0; v < 3; v++)
                        {
                            var vine = new Vector3[8]; float x0 = -.24f + v * .24f;
                            for (int i = 0; i < 8; i++) vine[i] = new Vector3(x0 + Mathf.Sin(i * 1.3f + v) * .08f, .22f + i * .2f, .02f);
                            FCurve(vine, .01f, FP.LeafDark, 5, false);
                            for (int i = 1; i < 8; i++) { FBlob(vine[i] + new Vector3(.04f, 0f, -.01f), new Vector3(.05f, .035f, .02f), FP.Leaf, 6, 4); if (i % 2 == 0) FBlob(vine[i] + new Vector3(-.03f, -.06f, -.02f), new Vector3(.012f, .05f, .012f), FP.LeafLight, 5, 3); }
                        }
                    });
                    return true;
                case "orchard_ladder":
                    foreach (float x in new[]{ -1f, 1f }) FRod(new Vector3(x * .2f, 0f, -.3f), new Vector3(x * .06f, 1.9f, .05f), .025f, FP.Pine);
                    for (int i = 0; i < 6; i++) { float t = (i + .7f) / 7f; float x = Mathf.Lerp(.2f, .06f, t); FRod(new Vector3(-x, t * 1.9f, Mathf.Lerp(-.3f, .05f, t)), new Vector3(x, t * 1.9f, Mathf.Lerp(-.3f, .05f, t)), .016f, FP.Oak); }
                    FRod(new Vector3(0f, 1.88f, .06f), new Vector3(0f, 0f, .4f), .025f, FP.Pine);
                    FBasket(new Vector3(.24f, .7f, -.18f), .12f, .14f, FP.Straw); FProduce(new Vector3(.24f, .83f, -.18f), .16f, .16f, FP.Scarlet, FP.Orange, 6);
                    FCurve(new[]{ new Vector3(.12f, .84f, -.18f), new Vector3(.24f, .95f, -.18f), new Vector3(.36f, .84f, -.18f) }, .01f, FP.Straw);
                    return true;
                case "seedling_tray":
                    FTable(.84f, .7f, .5f, FP.Pine, FP.Oak, 0, 3);
                    for (int t = 0; t < 3; t++)
                    {
                        var at = new Vector3(-.26f + t * .26f, .74f, 0f);
                        FBox(at, new Vector3(.22f, .06f, .4f), FP.Terracotta, 0f, 5f);
                        FPlants(() => { for (int r = 0; r < 5; r++) for (int c = 0; c < 2; c++) { var p = at + new Vector3(-.05f + c * .1f, .04f, -.16f + r * .08f); FRod(p, p + Vector3.up * .05f, .005f, FP.LeafDark, 4); FBlob(p + Vector3.up * .06f, new Vector3(.02f, .012f, .02f), FP.LeafLight, 5, 3); } });
                        FBox(at + new Vector3(0f, .06f, -.21f), new Vector3(.03f, .08f, .004f), FP.Paper, 0f, 6f);
                    }
                    return true;
                case "worm_farm":
                    for (int i = 0; i < 3; i++) FBox(new Vector3(0f, .12f + i * .22f, 0f), new Vector3(.6f - i * .02f, .2f, .5f - i * .02f), Shade(FP.Pine, 1f - i * .06f), 0f, 5.5f);
                    FTop(new Vector3(0f, .72f, 0f), .62f, .52f, .03f, FP.OakDark, 3);
                    FRod(new Vector3(.2f, .08f, -.25f), new Vector3(.2f, .08f, -.32f), .014f, FP.Brass);
                    FBlob(new Vector3(-.1f, .75f, .06f), new Vector3(.14f, .02f, .1f), FP.Soil, 8, 4);
                    FCurve(new[]{ new Vector3(-.16f, .77f, .06f), new Vector3(-.12f, .79f, .02f), new Vector3(-.07f, .77f, .04f), new Vector3(-.04f, .78f, .0f) }, .008f, FP.Rose, 5);
                    return true;
                case "pollinator_house":
                    FCyl(Vector3.zero, .9f, .04f, FP.OakDark, 8);
                    FBox(new Vector3(0f, 1.1f, 0f), new Vector3(.46f, .44f, .22f), FP.Oak, 0f, 6f);
                    FGable(new Vector3(0f, 1.32f, 0f), .54f, .3f, .14f, FP.Red);
                    for (int r = 0; r < 3; r++) for (int c = 0; c < 4; c++) FLying(new Vector3(-.15f + c * .1f, 0.96f + r * .09f, -.08f), .12f, .035f, r == 1 ? FP.Bark : FP.Straw, 2, 8);
                    FBlob(new Vector3(.12f, 1.24f, -.1f), new Vector3(.04f, .05f, .04f), FP.Leather, 8, 5, .2f);
                    FPlanter(.6f, .14f, .3f, FP.Oak, FP.Leaf, FP.Lilac);
                    return true;
                case "garden_shed":
                    FHut(1.46f, 1.3f, 1.3f, .52f, FP.Green, FP.Slate, FP.CreamPaint, true);
                    FRod(new Vector3(.8f, 0f, -.4f), new Vector3(.84f, 1.3f, -.3f), .014f, FP.Oak); FBox(new Vector3(.8f, .04f, -.42f), new Vector3(.24f, .04f, .03f), FP.Iron);
                    FPotPlant(new Vector3(-.6f, 0f, -.74f), .1f, .14f, FP.Terracotta, FP.Leaf, FP.Blossom);
                    return true;
                case "tool_wash_stand":
                    FTable(.6f, .75f, .45f, FP.Drift, FP.OakDark, 0, 3);
                    FLathe(new Vector3(0f, .75f, 0f), new[]{ V(0, 0), V(.14f, 0), V(.2f, .1f), V(.21f, .12f), V(0, .1f) }, FP.Iron, 16); FCyl(new Vector3(0f, .83f, 0f), .01f, .17f, FP.Water, 14);
                    FBox(new Vector3(.2f, .8f, -.14f), new Vector3(.12f, .04f, .05f), FP.Oak); FBox(new Vector3(.2f, .77f, -.14f), new Vector3(.11f, .02f, .04f), FP.Straw);
                    FLathe(new Vector3(-.3f, 0f, -.3f), new[]{ V(0, 0), V(.1f, 0), V(.12f, .22f), V(0, .22f) }, FP.Steel, 12);
                    foreach (float x in new[]{ .12f, .26f }) { FBox(new Vector3(x, .12f, -.3f), new Vector3(.1f, .24f, .12f), FP.Leather, 0f, 3f); FBox(new Vector3(x, .04f, -.36f), new Vector3(.1f, .08f, .14f), FP.Leather, 0f, 3f); }
                    return true;
                case "harvest_basket":
                    FBasket(Vector3.zero, .36f, .34f, FP.Straw);
                    FCurve(new[]{ new Vector3(-.34f, .32f, 0f), new Vector3(-.2f, .72f, 0f), new Vector3(.2f, .72f, 0f), new Vector3(.34f, .32f, 0f) }, .025f, FP.Hay);
                    FBlob(new Vector3(-.1f, .38f, .05f), new Vector3(.16f, .13f, .15f), FP.Orange, 12, 6, .05f); FCyl(new Vector3(-.1f, .5f, .05f), .06f, .015f, FP.LeafDark, 6);
                    FProduce(new Vector3(.14f, .34f, -.05f), .2f, .2f, FP.Scarlet, FP.Orange, 6);
                    FLathe(new Vector3(.12f, .3f, .14f), new[]{ V(0, 0), V(.04f, .02f), V(.045f, .18f), V(0, .22f) }, FP.Blossom, 10, null, Quaternion.Euler(0f, 0f, -60f));
                    for (int i = 0; i < 3; i++) FLathe(new Vector3(-.2f + i * .05f, .32f, -.12f), new[]{ V(.02f, 0), V(0, .16f) }, FP.Orange, 8, null, Quaternion.Euler(-60f, i * 15f, 0f));
                    return true;
            }
            switch (id)
            {
                // ---- The home.
                case "bedroll":
                    FCloth(new Vector3(0f, .04f, -.1f), new Vector3(.72f, .06f, 1.5f), FP.Moss, FP.Cream, 3f);
                    FLying(new Vector3(0f, .1f, .66f), .7f, .09f, FP.Rose, 0, 12);
                    FCloth(new Vector3(0f, .1f, .5f), new Vector3(.4f, .08f, .2f), FP.Cream);
                    FCloth(new Vector3(.1f, .09f, -.6f), new Vector3(.5f, .06f, .3f), FP.Mustard, FP.Cloth, 4f);
                    return true;
                case "sturdy_bed": FBed(.86f, 1.7f, FP.Oak, FP.Navy, FP.Cream, .8f, .45f, 0f, FP.Sky); return true;
                case "bedside_table":
                    FTable(.44f, .58f, .4f, FP.Oak, FP.OakDark, 1, 2);
                    FBox(new Vector3(0f, .48f, -.2f), new Vector3(.34f, .1f, .02f), Shade(FP.Oak, 1.1f), 0f, 6f); FBlob(new Vector3(0f, .48f, -.22f), Vector3.one * .014f, FP.Brass, 6, 4);
                    FLathe(new Vector3(-.08f, .58f, -.04f), new[]{ V(0, 0), V(.06f, 0), V(.06f, .01f), V(.02f, .02f), V(.02f, .04f), V(0, .04f) }, FP.Brass, 12); FCandle(new Vector3(-.08f, .62f, -.04f), .1f, .018f);
                    FBox(new Vector3(.1f, .6f, .04f), new Vector3(.14f, .04f, .2f), FP.Navy, 14f, 5f);
                    return true;
                case "dining_table":
                    FTable(1.6f, .76f, .8f, FP.Oak, FP.OakDark, 1, 5);
                    FCloth(new Vector3(0f, .765f, 0f), new Vector3(1.3f, .012f, .26f), FP.Cream, FP.Cloth, 8f);
                    FLathe(new Vector3(0f, .77f, 0f), new[]{ V(0, 0), V(.08f, 0), V(.15f, .07f), V(.16f, .09f), V(.14f, .075f), V(0, .025f) }, FP.CreamPaint, 16);
                    FProduce(new Vector3(0f, .84f, 0f), .2f, .2f, FP.Scarlet, FP.Orange, 5);
                    foreach (float x in new[]{ -.5f, .5f }) { FLathe(new Vector3(x, .77f, 0f), new[]{ V(0, 0), V(.05f, 0), V(.02f, .02f), V(.018f, .12f), V(.03f, .14f), V(0, .14f) }, FP.Brass, 10); FCandle(new Vector3(x, .91f, 0f), .12f, .016f); }
                    return true;
                case "dining_chair": FChair(FP.Oak, 1, FP.Cloth); return true;
                case "long_bench":
                    FBench(1.6f, .46f, .36f, FP.Oak);
                    foreach (float x in new[]{ -1f, 1f }) FBlob(new Vector3(x * .79f, .44f, 0f), new Vector3(.02f, .03f, .15f), FP.OakDark, 6, 4);
                    return true;
                case "sofa":
                    FLegs(1.6f, .72f, .08f, .03f, FP.Walnut, true, .08f);
                    FBox(new Vector3(0f, .2f, 0f), new Vector3(1.6f, .24f, .72f), FP.Walnut, 0f, 4.5f);
                    foreach (float x in new[]{ -.37f, .37f })
                    {
                        FCloth(new Vector3(x, .4f, -.06f), new Vector3(.74f, .16f, .58f), FP.Moss);
                        FCloth(new Vector3(x, .68f, .24f), new Vector3(.74f, .42f, .18f), FP.Moss, null, 0f, 0f, -8f);
                    }
                    foreach (float x in new[]{ -1f, 1f }) FCloth(new Vector3(x * .77f, .5f, 0f), new Vector3(.14f, .38f, .72f), Shade(FP.Moss, .9f));
                    FCloth(new Vector3(-.5f, .6f, .1f), new Vector3(.26f, .24f, .1f), FP.Mustard, null, 0f, 20f, -15f);
                    FCloth(new Vector3(.52f, .6f, .1f), new Vector3(.24f, .24f, .1f), FP.Rose, FP.Cream, 3f, -15f, -12f);
                    return true;
                case "bookshelf":
                {
                    float[] tops = FShelves(.84f, 1.6f, .34f, FP.Oak, 4);
                    foreach (float y in tops) FBooks(new Vector3(-.38f, y, -.02f), .76f, Mathf.Min(.28f, 1.6f / 4f - .1f));
                    FPotPlant(new Vector3(.25f, 1.6f, 0f), .07f, .1f, FP.Terracotta, FP.Leaf);
                    return true;
                }
                case "display_shelf":
                {
                    float[] tops = FShelves(.84f, 1.3f, .3f, FP.Cherry, 3);
                    FPlates(new Vector3(-.36f, tops[2], .08f), .72f, .08f, FP.Navy, FP.White);
                    FPot(new Vector3(-.25f, tops[1], -.02f), .2f, .07f, FP.Teal, FP.Cream, .6f); FPot(new Vector3(0f, tops[1], -.02f), .14f, .05f, FP.Terracotta);
                    FLathe(new Vector3(.24f, tops[1], 0f), new[]{ V(0, 0), V(.08f, 0), V(.08f, .02f), V(0, .02f) }, FP.Walnut, 16, null, Quaternion.Euler(80f, 0f, 0f));
                    FLathe(new Vector3(.24f, tops[1] + .015f, -.012f), new[]{ V(0, 0), V(.065f, 0), V(.065f, .01f), V(0, .01f) }, FP.Cream, 16, null, Quaternion.Euler(80f, 0f, 0f));
                    FBooks(new Vector3(-.36f, tops[0], -.02f), .4f, .22f); FBlob(new Vector3(.2f, tops[0] + .06f, 0f), new Vector3(.09f, .06f, .07f), FP.Pink, 8, 5, .2f);
                    return true;
                }
                case "wall_cabinet":
                    FCupboard(.6f, 1.25f, .3f, FP.Pine, FP.Oak, 1, 0, true, true);
                    FPot(new Vector3(0f, 1.25f, 0f), .14f, .08f, FP.CreamPaint, FP.Rose, .55f);
                    FCurve(new[]{ new Vector3(.08f, 1.32f, 0f), new Vector3(.14f, 1.36f, 0f), new Vector3(.16f, 1.4f, 0f) }, .01f, FP.CreamPaint);
                    return true;

                case "canopy_bed":
                    FBed(.86f, 1.7f, FP.Cherry, FP.Plum, FP.Cream, .9f, .5f, 1.75f, FP.Rose);
                    foreach (float x in new[]{ -1f, 1f }) FPlank(new Vector3(x * .44f, 1.75f, 0f), new Vector3(.04f, .05f, 1.7f), FP.Cherry);
                    foreach (float z in new[]{ -1f, 1f }) FPlank(new Vector3(0f, 1.75f, z * .82f), new Vector3(.9f, .05f, .04f), FP.Cherry);
                    FCloth(new Vector3(0f, 1.8f, 0f), new Vector3(.9f, .04f, 1.7f), FP.Cream);
                    foreach (float x in new[]{ -1f, 1f }) foreach (float z in new[]{ -1f, 1f }) FCloth(new Vector3(x * .42f, 1.3f, z * .8f), new Vector3(.08f, .9f, .12f), FP.Cream);
                    return true;
                case "dresser":
                    FCupboard(.84f, .9f, .46f, FP.Walnut, FP.Cherry, 0, 4, false, false, FP.Brass, 1f);
                    foreach (float x in new[]{ -1f, 1f }) FPlank(new Vector3(x * .3f, 1.2f, .18f), new Vector3(.04f, .6f, .04f), FP.Cherry);
                    FLathe(new Vector3(0f, 1.25f, .18f), new[]{ V(0, -.015f), V(.26f, -.015f), V(.27f, 0f), V(.26f, .015f), V(0, .015f) }, FP.Cherry, 20, null, Quaternion.Euler(90f, 0f, 0f));
                    FLathe(new Vector3(0f, 1.25f, .165f), new[]{ V(0, -.005f), V(.23f, -.005f), V(.23f, .005f), V(0, .005f) }, FP.Glass, 20, null, Quaternion.Euler(90f, 0f, 0f));
                    FPot(new Vector3(-.3f, .9f, -.05f), .16f, .05f, FP.Sky, null, .5f); FBlooms(new Vector3(-.3f, 1.08f, -.05f), .05f, FP.Pink, 4);
                    return true;
                case "writing_desk":
                    FTable(.84f, .76f, .52f, FP.Walnut, FP.Walnut, 1, 3);
                    FBox(new Vector3(0f, .92f, .2f), new Vector3(.8f, .32f, .12f), FP.Walnut, 0f, 6f);
                    for (int i = 0; i < 4; i++) FBox(new Vector3(-.3f + i * .2f, .92f, .135f), new Vector3(.17f, .26f, .02f), Shade(FP.Walnut, .6f), 0f, 6f);
                    for (int i = 0; i < 3; i++) FBox(new Vector3(-.1f + i * .04f, .77f + i * .004f, -.05f), new Vector3(.22f, .004f, .3f), FP.Paper, i * 6f - 6f, 6f);
                    FLathe(new Vector3(.24f, .76f, -.08f), new[]{ V(0, 0), V(.04f, 0), V(.045f, .04f), V(.02f, .05f), V(0, .05f) }, FP.Ink, 12);
                    FBox(new Vector3(.26f, .86f, -.08f), new Vector3(.012f, .16f, .03f), FP.White, 0f, 3f, 0f, -20f);
                    FCandle(new Vector3(-.3f, .76f, .05f), .14f);
                    return true;
                case "reading_chair":
                    FLegs(.7f, .7f, .1f, .03f, FP.Walnut, true, .08f);
                    FCloth(new Vector3(0f, .32f, 0f), new Vector3(.68f, .3f, .66f), FP.Mustard);
                    FCloth(new Vector3(0f, .5f, -.04f), new Vector3(.5f, .12f, .54f), Shade(FP.Mustard, 1.05f));
                    FCloth(new Vector3(0f, .78f, .28f), new Vector3(.62f, .7f, .16f), FP.Mustard, null, 0f, 0f, -10f);
                    foreach (float x in new[]{ -1f, 1f }) FCloth(new Vector3(x * .3f, .56f, 0f), new Vector3(.12f, .22f, .62f), Shade(FP.Mustard, .92f));
                    FBox(new Vector3(.3f, .7f, -.1f), new Vector3(.12f, .03f, .16f), FP.Cloth, 10f, 5f);
                    FCloth(new Vector3(-.1f, .62f, .08f), new Vector3(.3f, .06f, .4f), FP.Navy, FP.Cream, 4f, 0f, -30f);
                    return true;
                case "window_seat":
                    FBench(1.5f, .46f, .42f, FP.CreamPaint, false, FP.Sky);
                    foreach (float x in new[]{ -1f, 1f }) FPlank(new Vector3(x * .7f, .95f, .26f), new Vector3(.06f, 1f, .06f), FP.CreamPaint);
                    FPlank(new Vector3(0f, 1.45f, .26f), new Vector3(1.46f, .06f, .06f), FP.CreamPaint); FPlank(new Vector3(0f, .5f, .26f), new Vector3(1.46f, .06f, .06f), FP.CreamPaint);
                    FBox(new Vector3(0f, .97f, .27f), new Vector3(1.34f, .9f, .02f), FP.Glass, 0f, 6f);
                    FBox(new Vector3(0f, .97f, .255f), new Vector3(.03f, .9f, .02f), FP.CreamPaint, 0f, 6f); FBox(new Vector3(0f, .97f, .255f), new Vector3(1.34f, .03f, .02f), FP.CreamPaint, 0f, 6f);
                    foreach (float x in new[]{ -1f, 1f }) FCloth(new Vector3(x * .6f, 1.05f, .2f), new Vector3(.2f, .82f, .05f), FP.Rose);
                    FCloth(new Vector3(-.45f, .6f, .1f), new Vector3(.26f, .22f, .1f), FP.Mustard, null, 0f, 15f, -10f); FCloth(new Vector3(.45f, .6f, .1f), new Vector3(.24f, .22f, .1f), FP.Navy, FP.Cream, 3f, -15f, -10f);
                    return true;
                case "round_table":
                    FTable(.84f, .74f, .84f, FP.Oak, FP.OakDark, 3);
                    FLathe(new Vector3(0f, .74f, 0f), new[]{ V(0, 0), V(.05f, 0), V(.06f, .12f), V(.03f, .2f), V(.04f, .22f), V(0, .22f) }, FP.Sky, 12);
                    FBlooms(new Vector3(0f, .98f, 0f), .1f, FP.Blossom, 6); FLeaves(new Vector3(0f, .93f, 0f), .06f, FP.LeafDark, FP.Leaf, 3);
                    return true;
                case "tea_table":
                    FTable(.72f, .42f, .52f, FP.Cherry, FP.Walnut, 1, 3);
                    FPot(new Vector3(-.12f, .42f, 0f), .14f, .08f, FP.Rose, FP.White, .55f);
                    FCurve(new[]{ new Vector3(-.04f, .47f, 0f), new Vector3(.02f, .52f, 0f), new Vector3(.04f, .55f, 0f) }, .009f, FP.Rose);
                    foreach (float x in new[]{ .1f, .22f }) { FCyl(new Vector3(x, .42f, -.1f), .008f, .04f, FP.White, 12); FLathe(new Vector3(x, .428f, -.1f), new[]{ V(0, 0), V(.02f, 0), V(.028f, .04f), V(0, .035f) }, FP.White, 10); }
                    FCyl(new Vector3(.16f, .42f, .12f), .012f, .08f, FP.CreamPaint, 14);
                    for (int i = 0; i < 4; i++) FCyl(new Vector3(.13f + (i % 2) * .06f, .432f, .1f + (i / 2) * .05f), .01f, .022f, FP.Pine, 10);
                    return true;
                case "kitchen_cupboard":
                    FCupboard(.84f, .82f, .48f, FP.Green, FP.Oak, 2, 1, false, false, null, .22f);
                    FUnder(new Vector3(0f, .82f, .08f), 0f, () =>
                    {
                        float[] tops = FShelves(.8f, .8f, .3f, FP.Green, 2, true, .1f);
                        FPlates(new Vector3(-.34f, tops[1], .05f), .68f, .07f, FP.Navy, FP.White);
                        for (int i = 0; i < 4; i++) { FCurve(new[]{ new Vector3(-.3f + i * .18f, tops[0] + .2f, 0f), new Vector3(-.3f + i * .18f, tops[0] + .16f, -.02f) }, .006f, FP.Brass, 4); FLathe(new Vector3(-.3f + i * .18f, tops[0] + .06f, -.04f), new[]{ V(0, 0), V(.025f, 0), V(.032f, .07f), V(0, .065f) }, FP.CreamPaint, 10); }
                        FJars(new Vector3(-.34f, tops[0], 0f), .68f, .12f);
                    });
                    return true;
                case "wall_mirror":
                    foreach (float x in new[]{ -1f, 1f }) { FRod(new Vector3(x * .28f, 0f, .12f), new Vector3(x * .28f, 1.3f, 0f), .02f, FP.Walnut); FPlank(new Vector3(x * .28f, .02f, 0f), new Vector3(.06f, .04f, .4f), FP.Walnut); }
                    var oval = new Vector3[25];
                    for (int i = 0; i < oval.Length; i++) { float a = i * Mathf.PI * 2f / 24f; oval[i] = new Vector3(Mathf.Sin(a) * .26f, .95f + Mathf.Cos(a) * .42f, .02f); }
                    FCurve(oval, .03f, FP.Gold, 8, false);
                    FAt(new Vector3(0f, .95f, .03f), Quaternion.Euler(90f, 0f, 0f));
                    fx.Pillow(Vector3.zero, new Vector3(.25f, .008f, .41f), 2f, 16, 6, d => FP.Glass);
                    foreach (float x in new[]{ -1f, 1f }) FBlob(new Vector3(x * .28f, .95f, .02f), Vector3.one * .025f, FP.Gold, 6, 4);
                    return true;
                case "laundry_hamper":
                    FBasket(Vector3.zero, .26f, .6f, FP.Hay);
                    FLathe(new Vector3(0f, .62f, .1f), new[]{ V(0, 0), V(.28f, 0), V(.28f, .03f), V(0, .05f) }, FP.Hay, 14, null, Quaternion.Euler(28f, 0f, 0f));
                    FCloth(new Vector3(-.05f, .62f, -.06f), new Vector3(.3f, .08f, .2f), FP.Sky, FP.White, 3f, 20f, -10f);
                    FCloth(new Vector3(.12f, .45f, -.24f), new Vector3(.14f, .3f, .04f), FP.Rose, null, 0f, 0f, 15f);
                    return true;
            }
            return false;
        }
    }
}
