using UnityEngine;
using static CozyQuest.Editor.Sculpt;

namespace CozyQuest.Editor
{
    // The designs, part four: decoration, the practical things of a settlement, and the big projects.
    public static partial class VillageBuilder
    {
        static bool DecorUtilityProjects(string id)
        {
            switch (id)
            {
                // ---- Decoration.
                case "planter_box": FPlanter(.84f, .36f, .44f, FP.Oak, FP.Leaf, FP.Pink); return true;
                case "flower_pot":
                    FLathe(Vector3.zero, new[]{ V(0, 0), V(.2f, 0), V(.22f, .02f), V(0, .02f) }, FP.Terracotta, 14);
                    FPotPlant(new Vector3(0f, .02f, 0f), .18f, .3f, FP.Terracotta, FP.Leaf, FP.Scarlet);
                    return true;
                case "hanging_basket":
                    FBox(new Vector3(0f, .04f, 0f), new Vector3(.22f, .08f, .22f), FP.StoneDark, 0f, 3f);
                    FCyl(new Vector3(0f, .08f, 0f), 1.6f, .022f, FP.IronDark, 8);
                    FCurve(new[]{ new Vector3(0f, 1.62f, 0f), new Vector3(0f, 1.7f, -.14f), new Vector3(0f, 1.62f, -.3f) }, .016f, FP.IronDark);
                    foreach (float a in new[]{ 0f, 120f, 240f }) FRod(new Vector3(0f, 1.6f, -.3f), new Vector3(0f, 1.2f, -.3f) + Quaternion.Euler(0f, a, 0f) * new Vector3(.14f, 0f, 0f), .004f, FP.Iron, 4);
                    FBasket(new Vector3(0f, 1.08f, -.3f), .16f, .14f, FP.Hay);
                    FLeaves(new Vector3(0f, 1.26f, -.3f), .14f, FP.LeafDark, FP.Leaf, 4); FBlooms(new Vector3(0f, 1.32f, -.3f), .14f, FP.Lilac, 6);
                    FPlants(() => { for (int i = 0; i < 4; i++) { float a = i * 1.6f; FCurve(new[]{ new Vector3(Mathf.Cos(a) * .14f, 1.2f, -.3f + Mathf.Sin(a) * .14f), new Vector3(Mathf.Cos(a) * .2f, 1.0f, -.3f + Mathf.Sin(a) * .2f), new Vector3(Mathf.Cos(a) * .18f, .86f, -.3f + Mathf.Sin(a) * .18f) }, .008f, FP.Leaf, 4); } });
                    return true;
                case "birdhouse":
                    FCyl(Vector3.zero, 1.3f, .035f, FP.OakDark, 8);
                    FBox(new Vector3(0f, 1.44f, 0f), new Vector3(.3f, .28f, .26f), FP.Blue, 0f, 5.5f);
                    FGable(new Vector3(0f, 1.58f, 0f), .36f, .34f, .14f, FP.Red);
                    FLathe(new Vector3(0f, 1.47f, -.132f), new[]{ V(0, 0), V(.045f, 0), V(.045f, .005f), V(0, .005f) }, FP.Ink, 12, null, Quaternion.Euler(90f, 0f, 0f));
                    FRod(new Vector3(0f, 1.39f, -.13f), new Vector3(0f, 1.39f, -.2f), .008f, FP.Oak);
                    FBlob(new Vector3(.08f, 1.8f, 0f), new Vector3(.05f, .04f, .07f), FP.Leather, 8, 5); FBlob(new Vector3(.08f, 1.84f, -.05f), Vector3.one * .03f, FP.Leather, 6, 4); FBlob(new Vector3(.08f, 1.84f, -.08f), new Vector3(.008f, .006f, .015f), FP.Blossom, 4, 3);
                    return true;
                case "birdbath":
                    FLathe(Vector3.zero, new[]{ V(0, 0), V(.2f, 0), V(.2f, .06f), V(.1f, .12f), V(.07f, .4f), V(.1f, .6f), V(0, .6f) }, FP.StoneWarm, 14);
                    FLathe(new Vector3(0f, .6f, 0f), new[]{ V(0, 0), V(.12f, 0), V(.36f, .1f), V(.38f, .14f), V(.34f, .13f), V(0, .07f) }, FP.Stone, 18);
                    FCyl(new Vector3(0f, .7f, 0f), .01f, .33f, FP.Water, 16);
                    FBlob(new Vector3(.28f, .78f, 0f), new Vector3(.04f, .035f, .06f), FP.Sky, 8, 5); FBlob(new Vector3(.28f, .82f, -.05f), Vector3.one * .025f, FP.Sky, 6, 4);
                    return true;
                case "garden_statue":
                    FBox(new Vector3(0f, .15f, 0f), new Vector3(.44f, .3f, .44f), FP.StoneWarm, 0f, 4f);
                    FBlob(new Vector3(0f, .46f, .04f), new Vector3(.16f, .18f, .2f), FP.Stone, 12, 7, .03f);
                    FBlob(new Vector3(0f, .66f, -.1f), new Vector3(.1f, .1f, .1f), FP.Stone, 10, 6, .03f);
                    foreach (float x in new[]{ -1f, 1f }) FBlob(new Vector3(x * .04f, .84f, -.08f), new Vector3(.025f, .1f, .02f), FP.Stone, 8, 5, .02f);
                    FBlob(new Vector3(0f, .4f, .24f), Vector3.one * .05f, FP.Stone, 8, 5);
                    FBlob(new Vector3(.08f, .6f, .1f), new Vector3(.06f, .02f, .05f), FP.Mossy, 6, 4);
                    return true;
                case "fountain":
                    FLathe(Vector3.zero, new[]{ V(0, 0), V(.42f, 0), V(.43f, .24f), V(.4f, .26f), V(.36f, .2f), V(0, .16f) }, FP.Stone, 20);
                    FCyl(new Vector3(0f, .2f, 0f), .01f, .38f, FP.Water, 20);
                    FLathe(new Vector3(0f, .2f, 0f), new[]{ V(0, 0), V(.07f, 0), V(.05f, .4f), V(.08f, .5f), V(0, .5f) }, FP.StoneWarm, 12);
                    FLathe(new Vector3(0f, .7f, 0f), new[]{ V(0, 0), V(.08f, 0), V(.2f, .08f), V(.21f, .12f), V(.18f, .1f), V(0, .06f) }, FP.Stone, 16);
                    FCyl(new Vector3(0f, .78f, 0f), .01f, .17f, FP.Water, 14);
                    FLathe(new Vector3(0f, .78f, 0f), new[]{ V(.02f, 0), V(.01f, .2f), V(0, .22f) }, FP.Water, 8);
                    for (int i = 0; i < 6; i++) { float a = i * Mathf.PI / 3f; FCurve(new[]{ new Vector3(Mathf.Cos(a) * .2f, .8f, Mathf.Sin(a) * .2f), new Vector3(Mathf.Cos(a) * .26f, .6f, Mathf.Sin(a) * .26f), new Vector3(Mathf.Cos(a) * .28f, .22f, Mathf.Sin(a) * .28f) }, .008f, FP.Water, 4); }
                    return true;
                case "cloth_rug":
                    FCloth(new Vector3(0f, .012f, 0f), new Vector3(.86f, .02f, .86f), FP.Cloth);
                    FCloth(new Vector3(0f, .02f, 0f), new Vector3(.66f, .02f, .66f), FP.Mustard, FP.Cream, 5f);
                    FCloth(new Vector3(0f, .028f, 0f), new Vector3(.24f, .015f, .24f), FP.Navy, null, 0f, 45f);
                    foreach (float z in new[]{ -1f, 1f }) for (float x = -.4f; x <= .41f; x += .05f) FRod(new Vector3(x, .01f, z * .43f), new Vector3(x, .006f, z * .48f), .005f, FP.Cream, 4);
                    return true;
                case "wall_tapestry":
                    foreach (float x in new[]{ -1f, 1f }) { FPlank(new Vector3(x * .4f, .85f, 0f), new Vector3(.05f, 1.7f, .05f), FP.Walnut); FPlank(new Vector3(x * .4f, .03f, 0f), new Vector3(.08f, .06f, .4f), FP.Walnut); }
                    FLying(new Vector3(0f, 1.64f, 0f), .9f, .02f, FP.Brass);
                    FCloth(new Vector3(0f, 1.12f, 0f), new Vector3(.66f, 1f, .02f), FP.Plum, FP.Mustard, 1.5f);
                    FCloth(new Vector3(0f, 1.12f, -.012f), new Vector3(.5f, .82f, .01f), FP.Navy);
                    FLeaves(new Vector3(0f, 1.24f, -.02f), .12f, FP.Moss, FP.Sage, 4); FRod(new Vector3(0f, .8f, -.02f), new Vector3(0f, 1.16f, -.02f), .015f, FP.Leather);
                    for (float x = -.3f; x <= .31f; x += .06f) FRod(new Vector3(x, .62f, 0f), new Vector3(x, .56f, 0f), .006f, FP.Mustard, 4);
                    return true;
                case "framed_map":
                    FRod(new Vector3(-.26f, 0f, .1f), new Vector3(-.12f, 1.3f, 0f), .018f, FP.Oak); FRod(new Vector3(.26f, 0f, .1f), new Vector3(.12f, 1.3f, 0f), .018f, FP.Oak); FRod(new Vector3(0f, 0f, .4f), new Vector3(0f, 1.25f, .02f), .018f, FP.Oak);
                    FPlank(new Vector3(0f, .62f, -.02f), new Vector3(.56f, .04f, .08f), FP.Oak);
                    FBox(new Vector3(0f, .9f, -.02f), new Vector3(.64f, .5f, .04f), FP.Walnut, 0f, 6f, -8f);
                    FBox(new Vector3(0f, .9f, -.045f), new Vector3(.54f, .4f, .01f), FP.Paper, 0f, 6f, -8f);
                    FBlob(new Vector3(-.1f, .95f, -.052f), new Vector3(.12f, .08f, .004f), FP.Sage, 8, 4); FBlob(new Vector3(.14f, .86f, -.052f), new Vector3(.1f, .06f, .004f), FP.Sky, 8, 4);
                    FCurve(new[]{ new Vector3(-.2f, .8f, -.054f), new Vector3(0f, .9f, -.056f), new Vector3(.18f, 1.02f, -.054f) }, .004f, FP.Scarlet, 4);
                    FBlob(new Vector3(.2f, 1.04f, -.055f), Vector3.one * .02f, FP.Scarlet, 6, 3);
                    return true;

                case "painted_planter":
                    FPot(Vector3.zero, .42f, .26f, FP.Teal, FP.White, .95f);
                    FCyl(new Vector3(0f, .39f, 0f), .02f, .23f, FP.Soil, 14);
                    FLeaves(new Vector3(0f, .52f, 0f), .24f, FP.LeafDark, FP.Leaf, 5); FBlooms(new Vector3(0f, .6f, 0f), .2f, FP.Lilac, 9);
                    return true;
                case "mosaic_fountain":
                {
                    Color[] tiles = { FP.Teal, FP.Navy, FP.Mustard, FP.White, FP.Sky };
                    FBox(new Vector3(0f, .15f, 0f), new Vector3(.84f, .3f, .84f), FP.StoneWarm, 0f, 4f);
                    FBox(new Vector3(0f, .28f, 0f), new Vector3(.7f, .02f, .7f), FP.Water, 0f, 5f);
                    for (int side = 0; side < 4; side++) FUnder(Vector3.zero, side * 90f, () => { for (float x = -.36f; x <= .37f; x += .06f) FBox(new Vector3(x, .2f, -.422f), new Vector3(.05f, .05f, .01f), tiles[fr.Next(tiles.Length)], 0f, 6f); });
                    FLathe(new Vector3(0f, .28f, 0f), new[]{ V(0, 0), V(.08f, 0), V(.06f, .3f), V(.1f, .36f), V(0, .38f) }, FP.Teal, 12);
                    FLathe(new Vector3(0f, .66f, 0f), new[]{ V(.02f, 0), V(.01f, .16f), V(0, .18f) }, FP.Water, 8);
                    for (int i = 0; i < 4; i++) { float a = i * Mathf.PI * .5f + .78f; FCurve(new[]{ new Vector3(Mathf.Cos(a) * .08f, .64f, Mathf.Sin(a) * .08f), new Vector3(Mathf.Cos(a) * .2f, .5f, Mathf.Sin(a) * .2f), new Vector3(Mathf.Cos(a) * .26f, .3f, Mathf.Sin(a) * .26f) }, .008f, FP.Water, 4); }
                    return true;
                }
                case "carved_totem":
                    FCyl(Vector3.zero, 1.6f, .15f, FP.Oak, 10);
                    FBlob(new Vector3(0f, .35f, -.08f), new Vector3(.14f, .14f, .1f), FP.Pine, 10, 6); FBlob(new Vector3(0f, .38f, -.18f), new Vector3(.05f, .03f, .04f), FP.OakDark, 6, 4);
                    FBlob(new Vector3(0f, .85f, -.1f), new Vector3(.15f, .12f, .08f), FP.Teal, 10, 6);
                    foreach (float x in new[]{ -.06f, .06f }) { FBlob(new Vector3(x, .88f, -.17f), Vector3.one * .03f, FP.CreamPaint, 6, 4); FBlob(new Vector3(x, .88f, -.19f), Vector3.one * .014f, FP.Ink, 5, 3); }
                    FLathe(new Vector3(0f, .8f, -.17f), new[]{ V(.02f, 0), V(0, .05f) }, FP.Mustard, 6, null, Quaternion.Euler(-90f, 0f, 0f));
                    foreach (float x in new[]{ -1f, 1f }) FBox(new Vector3(x * .26f, 1.3f, 0f), new Vector3(.24f, .1f, .04f), FP.Red, 0f, 3f, 0f, x * -15f);
                    FBlob(new Vector3(0f, 1.36f, -.08f), new Vector3(.14f, .12f, .1f), FP.Red, 10, 6);
                    FLathe(new Vector3(0f, 1.6f, 0f), new[]{ V(0, 0), V(.16f, 0), V(0, .12f) }, FP.Mustard, 8);
                    return true;
                case "flower_cart":
                {
                    FCart(1.5f, .8f, FP.Blue, FP.OakDark);
                    Color[] blooms = { FP.Pink, FP.Blossom, FP.Lilac, FP.White, FP.Scarlet, FP.Orange };
                    for (int i = 0; i < 6; i++) { var at = new Vector3(-.4f + (i % 3) * .3f, .5f, -.14f + (i / 3) * .28f); FPot(at, .14f, .07f, FP.Terracotta); FLeaves(at + Vector3.up * .2f, .08f, FP.LeafDark, FP.Leaf, 3); FBlooms(at + Vector3.up * .26f, .08f, blooms[i], 5); }
                    return true;
                }
                case "woven_screen":
                    for (int i = -1; i <= 1; i++)
                        FUnder(new Vector3(i * .27f, 0f, i == 0 ? 0f : .1f), i * -28f, () =>
                        {
                            foreach (float x in new[]{ -.13f, .13f }) FPlank(new Vector3(x, .7f, 0f), new Vector3(.04f, 1.4f, .04f), FP.OakDark);
                            foreach (float y in new[]{ .08f, 1.36f }) FPlank(new Vector3(0f, y, 0f), new Vector3(.28f, .04f, .04f), FP.OakDark);
                            FAt(new Vector3(0f, .72f, 0f), Quaternion.identity);
                            fx.Pillow(Vector3.zero, new Vector3(.12f, .6f, .01f), 6f, 12, 8, d => (Mathf.FloorToInt((d.x + 1f) * 5f) + Mathf.FloorToInt((d.y + 1f) * 12f)) % 2 == 0 ? FP.Straw : FP.Hay);
                        });
                    return true;
                case "ceramic_vase":
                    FPot(Vector3.zero, .6f, .2f, FP.Navy, FP.White, .45f);
                    for (int i = 0; i < 4; i++) { float a = i * 1.6f; var top = new Vector3(Mathf.Cos(a) * .22f, 1.2f + i * .05f, Mathf.Sin(a) * .15f);
                        FCurve(new[]{ new Vector3(0f, .58f, 0f), new Vector3(Mathf.Cos(a) * .08f, .9f, Mathf.Sin(a) * .06f), top }, .01f, FP.Bark, 5); FBlooms(top, .08f, FP.Pink, 5); FBlooms(Vector3.Lerp(new Vector3(0f, .9f, 0f), top, .6f), .05f, FP.White, 3); }
                    return true;
                case "wall_banner":
                    FBox(new Vector3(0f, .04f, 0f), new Vector3(.26f, .08f, .26f), FP.StoneDark, 0f, 3f);
                    FCyl(new Vector3(0f, .08f, 0f), 1.8f, .025f, FP.Walnut, 8);
                    FLying(new Vector3(0f, 1.78f, 0f), .6f, .02f, FP.Walnut); foreach (float x in new[]{ -1f, 1f }) FBlob(new Vector3(x * .31f, 1.78f, 0f), Vector3.one * .03f, FP.Gold, 6, 4);
                    FCloth(new Vector3(0f, 1.36f, -.03f), new Vector3(.5f, .78f, .02f), FP.Cloth);
                    FLathe(new Vector3(0f, .97f, -.03f), new[]{ V(0, 0), V(.25f, 0), V(0, .01f) }, FP.Cloth, 3, null, Quaternion.Euler(-90f, 0f, 0f));
                    FBlob(new Vector3(0f, 1.42f, -.045f), new Vector3(.1f, .1f, .01f), FP.Gold, 8, 5); FBlob(new Vector3(0f, 1.42f, -.05f), new Vector3(.05f, .05f, .01f), FP.Cloth, 6, 4);
                    return true;
                case "garden_clock":
                    FLathe(Vector3.zero, new[]{ V(0, 0), V(.2f, 0), V(.2f, .06f), V(.12f, .1f), V(.1f, .7f), V(.18f, .76f), V(0, .76f) }, FP.StoneWarm, 12);
                    FCyl(new Vector3(0f, .76f, 0f), .04f, .24f, FP.Stone, 20);
                    for (int i = 0; i < 12; i++) { float a = i * Mathf.PI / 6f; FBox(new Vector3(Mathf.Cos(a) * .19f, .805f, Mathf.Sin(a) * .19f), new Vector3(.03f, .006f, .01f), FP.StoneDark, -a * Mathf.Rad2Deg, 6f); }
                    FAt(new Vector3(0f, .8f, 0f), Quaternion.identity); fx.Facet(new Vector3(0f, 0f, -.15f), new Vector3(0f, .12f, .1f), new Vector3(0f, 0f, .1f), FP.Brass); fx.Facet(new Vector3(0f, 0f, .1f), new Vector3(0f, .12f, .1f), new Vector3(0f, 0f, -.15f), FP.Brass);
                    return true;
                case "music_box":
                    FTable(.5f, .6f, .4f, FP.Cherry, FP.Walnut, 1, 2);
                    FBox(new Vector3(0f, .66f, 0f), new Vector3(.28f, .12f, .2f), FP.Walnut, 0f, 5f);
                    FPlank(new Vector3(0f, .78f, .14f), new Vector3(.28f, .02f, .2f), FP.Walnut, 0f, -70f);
                    FBox(new Vector3(0f, .723f, 0f), new Vector3(.24f, .005f, .16f), FP.Rose, 0f, 6f);
                    FCyl(new Vector3(0f, .725f, 0f), .02f, .03f, FP.Gold, 10); FBlob(new Vector3(0f, .78f, 0f), new Vector3(.02f, .04f, .02f), FP.White, 6, 4); FBlob(new Vector3(0f, .83f, 0f), Vector3.one * .015f, FP.Pink, 6, 4);
                    FLathe(new Vector3(0f, .76f, 0f), new[]{ V(0, 0), V(.04f, 0), V(0, .03f) }, FP.White, 10);
                    FRod(new Vector3(.14f, .66f, 0f), new Vector3(.19f, .66f, 0f), .008f, FP.Brass); FRod(new Vector3(.19f, .66f, 0f), new Vector3(.19f, .62f, 0f), .008f, FP.Brass);
                    return true;
                case "story_stone":
                    FBlob(new Vector3(0f, .66f, 0f), new Vector3(.3f, .62f, .16f), FP.Stone, 12, 8, .05f);
                    FAt(Vector3.zero, Quaternion.identity);
                    {
                        var spiral = new Vector3[20];
                        for (int i = 0; i < spiral.Length; i++) { float a = i * .6f, r = .02f + i * .008f; spiral[i] = new Vector3(Mathf.Cos(a) * r, .78f + Mathf.Sin(a) * r, -.155f); }
                        FCurve(spiral, .008f, FP.StoneDark, 4, false);
                    }
                    for (int i = 0; i < 4; i++) FBox(new Vector3(-.1f + i * .07f, .45f, -.16f), new Vector3(.02f, .08f, .01f), FP.StoneDark, 0f, 6f, 0f, (i % 2) * 30f);
                    FBlob(new Vector3(.12f, 1.12f, 0f), new Vector3(.12f, .04f, .1f), FP.Mossy, 8, 4);
                    FBlooms(new Vector3(-.2f, .06f, -.2f), .08f, FP.Blossom, 5); FBlooms(new Vector3(.22f, .06f, -.18f), .06f, FP.Lilac, 4);
                    return true;

                // ---- The practical things of a settlement.
                case "tool_rack":
                    FFrame(.8f, 1.3f, .32f, FP.Oak, 2);
                    FBox(new Vector3(0f, .8f, .06f), new Vector3(.8f, .9f, .03f), FP.Pine, 0f, 6f);
                    FRod(new Vector3(-.26f, .3f, -.02f), new Vector3(-.26f, 1.26f, -.02f), .016f, FP.Oak); FBox(new Vector3(-.26f, 1.28f, -.08f), new Vector3(.14f, .03f, .12f), FP.Steel);
                    FRod(new Vector3(-.08f, .3f, -.02f), new Vector3(-.08f, 1.26f, -.02f), .016f, FP.Oak); FBox(new Vector3(-.08f, 1.28f, -.02f), new Vector3(.24f, .03f, .03f), FP.IronDark);
                    for (int t = 0; t < 6; t++) FRod(new Vector3(-.19f + t * .045f, 1.27f, -.02f), new Vector3(-.19f + t * .045f, 1.2f, -.03f), .006f, FP.IronDark);
                    FRod(new Vector3(.1f, .4f, -.02f), new Vector3(.1f, 1.26f, -.02f), .016f, FP.Oak); FBox(new Vector3(.1f, .3f, -.02f), new Vector3(.16f, .2f, .02f), FP.Steel, 0f, 4f);
                    FCurve(new[]{ new Vector3(.28f, .8f, -.02f), new Vector3(.36f, .95f, -.04f), new Vector3(.3f, 1.08f, -.04f) }, .01f, FP.Steel); FRod(new Vector3(.28f, .8f, -.02f), new Vector3(.28f, .64f, -.02f), .016f, FP.Oak);
                    return true;
                case "tool_cabinet":
                    FCupboard(.8f, 1.4f, .4f, FP.Green, FP.OakDark, 2, 1, false, false, FP.Steel, .15f);
                    FChest(.4f, .14f, .2f, FP.Red, FP.Red, FP.Iron, false, 1, false, false, 1.4f);
                    FPot(new Vector3(.28f, 1.4f, 0f), .12f, .05f, FP.Steel, null, .3f); FRod(new Vector3(.28f, 1.5f, 0f), new Vector3(.34f, 1.56f, 0f), .006f, FP.Steel);
                    return true;
                case "coat_stand":
                    FLathe(Vector3.zero, new[]{ V(0, 0), V(.2f, 0), V(.2f, .04f), V(.05f, .08f), V(0, .08f) }, FP.Walnut, 12);
                    FCyl(new Vector3(0f, .08f, 0f), 1.6f, .03f, FP.Walnut, 8); FBlob(new Vector3(0f, 1.7f, 0f), Vector3.one * .04f, FP.Walnut, 8, 5);
                    for (int i = 0; i < 4; i++) { float a = i * Mathf.PI * .5f; FCurve(new[]{ new Vector3(0f, 1.52f, 0f), new Vector3(Mathf.Cos(a) * .14f, 1.56f, Mathf.Sin(a) * .14f), new Vector3(Mathf.Cos(a) * .16f, 1.64f, Mathf.Sin(a) * .16f) }, .01f, FP.Brass); }
                    FCloth(new Vector3(0f, 1.1f, -.14f), new Vector3(.36f, .8f, .12f), FP.Navy);
                    FLathe(new Vector3(.16f, 1.62f, 0f), new[]{ V(0, 0), V(.13f, 0), V(.13f, .015f), V(.08f, .02f), V(.07f, .1f), V(0, .1f) }, FP.Leather, 14);
                    FCloth(new Vector3(-.12f, 1.35f, .06f), new Vector3(.06f, .5f, .04f), FP.Cloth, FP.Cream, 4f);
                    return true;
                case "wash_basin":
                    FTable(.62f, .8f, .46f, FP.Pine, FP.Oak, 1, 3);
                    FLathe(new Vector3(0f, .8f, 0f), new[]{ V(0, 0), V(.12f, 0), V(.19f, .08f), V(.2f, .1f), V(0, .08f) }, FP.CreamPaint, 16); FCyl(new Vector3(0f, .86f, 0f), .01f, .16f, FP.Water, 14);
                    FPot(new Vector3(.22f, .8f, .1f), .22f, .06f, FP.CreamPaint, FP.Sky, .5f);
                    FCloth(new Vector3(-.2f, .72f, -.23f), new Vector3(.2f, .2f, .02f), FP.White, FP.Sky, 3f);
                    FBox(new Vector3(-.2f, .82f, .12f), new Vector3(.08f, .03f, .05f), FP.Rose, 0f, 3f);
                    return true;
                case "clothesline":
                    foreach (float x in new[]{ -1f, 1f }) { FPlank(new Vector3(x * .8f, .8f, 0f), new Vector3(.07f, 1.6f, .07f), FP.OakDark); FPlank(new Vector3(x * .8f, 1.56f, 0f), new Vector3(.06f, .06f, .4f), FP.OakDark); }
                    foreach (float z in new[]{ -.14f, .14f }) FRod(new Vector3(-.8f, 1.55f, z), new Vector3(.8f, 1.55f, z), .004f, FP.Twine, 4);
                    FCloth(new Vector3(-.4f, 1.26f, -.14f), new Vector3(.5f, .58f, .015f), FP.Cream);
                    FCloth(new Vector3(.2f, 1.36f, -.14f), new Vector3(.28f, .36f, .015f), FP.Sky); FCloth(new Vector3(.2f, 1.36f, -.14f), new Vector3(.46f, .1f, .015f), FP.Sky);
                    FCloth(new Vector3(.55f, 1.44f, .14f), new Vector3(.08f, .2f, .015f), FP.Cloth); FCloth(new Vector3(.66f, 1.44f, .14f), new Vector3(.08f, .2f, .015f), FP.Cloth);
                    FCloth(new Vector3(-.1f, 1.3f, .14f), new Vector3(.4f, .5f, .015f), FP.Rose, FP.White, 4f);
                    for (int i = 0; i < 8; i++) FBox(new Vector3(-.6f + i * .17f, 1.56f, i % 2 == 0 ? -.14f : .14f), new Vector3(.015f, .05f, .02f), FP.Pine, 0f, 6f);
                    return true;
                case "wheelbarrow": Wheelbarrow(fx, FPlace(new Vector3(0f, 0f, .08f), Quaternion.identity, .88f), fr); return true;
                case "supply_cart":
                    FCart(1.6f, .8f, FP.Oak, FP.IronDark);
                    FBox(new Vector3(-.2f, .64f, -.08f), new Vector3(.3f, .3f, .3f), FP.Pine, 8f, 5.5f);
                    FBox(new Vector3(-.18f, .88f, -.06f), new Vector3(.22f, .18f, .22f), FP.Linen, -6f, 4f);
                    FCask(new Vector3(.3f, .46f, 0f), .38f, .14f, FP.Oak, FP.Iron, FP.OakDark);
                    FBlob(new Vector3(.02f, .6f, .16f), new Vector3(.14f, .12f, .1f), FP.Linen, 10, 6, .1f);
                    return true;
                case "market_stall":
                    FBox(new Vector3(0f, .45f, -.1f), new Vector3(1.5f, .9f, .5f), FP.Oak, 0f, 6f);
                    for (float x = -.64f; x <= .65f; x += .16f) FBox(new Vector3(x, .45f, -.355f), new Vector3(.012f, .88f, .006f), Shade(FP.Oak, .78f), 0f, 6f);
                    FTop(new Vector3(0f, .92f, -.1f), 1.56f, .56f, .04f, FP.Pine, 3);
                    foreach (float x in new[]{ -1f, 1f }) foreach (float z in new[]{ -.4f, .36f }) FPlank(new Vector3(x * .74f, 1.0f + (z > 0 ? .1f : 0f), z), new Vector3(.06f, 2.0f + (z > 0 ? .2f : 0f), .06f), FP.OakDark);
                    FCloth(new Vector3(0f, 2.0f, -.02f), new Vector3(1.66f, .03f, .92f), FP.Cloth, FP.Cream, 8f, 0f, -14f);
                    for (float x = -.76f; x <= .77f; x += .104f) FBlob(new Vector3(x, 1.88f, -.46f), new Vector3(.052f, .05f, .01f), (Mathf.RoundToInt(x * 10f) % 2 == 0) ? FP.Cloth : FP.Cream, 6, 3);
                    foreach (float x in new[]{ -.45f, 0f, .45f }) { FBasket(new Vector3(x, .94f, -.12f), .14f, .1f, FP.Straw); FProduce(new Vector3(x, 1.02f, -.12f), .18f, .18f, x < 0f ? FP.Scarlet : x > 0f ? FP.Orange : FP.LeafLight, x < 0f ? FP.Plum : FP.Blossom, 6); }
                    FBox(new Vector3(0f, 1.66f, -.44f), new Vector3(.4f, .16f, .03f), FP.CreamPaint, 0f, 6f); FBlob(new Vector3(-.1f, 1.66f, -.46f), new Vector3(.04f, .04f, .01f), FP.Scarlet, 6, 3); FBlob(new Vector3(.08f, 1.66f, -.46f), new Vector3(.05f, .03f, .01f), FP.LeafLight, 6, 3);
                    return true;
                case "notice_board":
                    FBoard(.9f, .7f, .8f, FP.OakDark, FP.Cork, true);
                    FNotes(new Vector3(0f, 1.15f, 0f), .9f, .7f, 6);
                    return true;
                case "mailbox":
                    FCyl(Vector3.zero, 1.0f, .04f, FP.OakDark, 8);
                    FPlank(new Vector3(0f, 1.0f, 0f), new Vector3(.14f, .03f, .42f), FP.OakDark);
                    FBox(new Vector3(0f, 1.1f, 0f), new Vector3(.22f, .18f, .4f), FP.Navy, 0f, 5f);
                    FVault(1.19f, .22f, .22f, .08f, FP.Navy, 5);
                    FRod(new Vector3(.12f, 1.1f, .05f), new Vector3(.12f, 1.3f, .05f), .008f, FP.Iron); FBox(new Vector3(.12f, 1.28f, .1f), new Vector3(.01f, .06f, .1f), FP.Scarlet, 0f, 6f);
                    FBox(new Vector3(0f, 1.12f, -.21f), new Vector3(.12f, .08f, .01f), FP.Paper, 0f, 6f, 20f);
                    return true;

                case "trade_counter":
                    FBox(new Vector3(0f, .46f, .02f), new Vector3(1.6f, .92f, .5f), FP.Oak, 0f, 6f);
                    for (int i = 0; i < 4; i++) { float x = -.6f + i * .4f; FBox(new Vector3(x, .46f, -.235f), new Vector3(.34f, .7f, .02f), Shade(FP.Oak, 1.08f), 0f, 6f); FBox(new Vector3(x, .46f, -.248f), new Vector3(.24f, .54f, .01f), Shade(FP.Oak, .88f), 0f, 6f); }
                    FTop(new Vector3(0f, .94f, 0f), 1.66f, .56f, .04f, FP.Walnut, 3);
                    FLathe(new Vector3(-.4f, .96f, 0f), new[]{ V(0, 0), V(.06f, 0), V(.02f, .02f), V(.015f, .3f), V(0, .3f) }, FP.Brass, 10);
                    FRod(new Vector3(-.58f, 1.26f, 0f), new Vector3(-.22f, 1.26f, 0f), .008f, FP.Brass);
                    foreach (float x in new[]{ -.56f, -.24f }) { FRod(new Vector3(x, 1.26f, 0f), new Vector3(x, 1.08f, 0f), .003f, FP.Brass, 4); FLathe(new Vector3(x, 1.06f, 0f), new[]{ V(0, 0), V(.06f, .02f), V(0, .02f) }, FP.Brass, 12); }
                    for (int i = 0; i < 6; i++) FCyl(new Vector3(.1f + (i % 3) * .05f, .96f + (i / 3) * .01f, -.05f), .01f, .022f, FP.Gold, 10);
                    FBox(new Vector3(.45f, .98f, 0f), new Vector3(.3f, .05f, .22f), FP.Cloth, 10f, 5f);
                    return true;
                case "quest_board":
                    FBoard(.66f, .8f, .8f, FP.Walnut, FP.Cork, true);
                    FNotes(new Vector3(0f, 1.2f, 0f), .66f, .8f, 6);
                    FBlob(new Vector3(.2f, 1.4f, -.04f), new Vector3(.03f, .03f, .01f), FP.Scarlet, 6, 3);
                    FCurve(new[]{ new Vector3(.38f, 1.5f, 0f), new Vector3(.44f, 1.53f, -.06f), new Vector3(.44f, 1.47f, -.12f) }, .01f, FP.IronDark); FLamp(new Vector3(.44f, 1.2f, -.12f), .22f, FP.IronDark);
                    return true;
                case "guest_bed":
                    FBed(.84f, 1.66f, FP.Pine, FP.Moss, FP.Cream, .6f, .4f, 0f, FP.Sage);
                    FCloth(new Vector3(0f, .52f, -.62f), new Vector3(.4f, .06f, .2f), FP.White, FP.Sky, 3f);
                    return true;
                case "camp_kitchen":
                    FUnder(new Vector3(-.45f, 0f, -.35f), 0f, () =>
                    {
                        for (int i = 0; i < 8; i++) { float a = i * Mathf.PI * .25f; FBlob(new Vector3(Mathf.Cos(a) * .26f, .05f, Mathf.Sin(a) * .26f), new Vector3(.08f, .06f, .07f), FP.StoneDark, 8, 5); }
                        FFlame(new Vector3(0f, .03f, 0f), .3f);
                        foreach (float a in new[]{ 0f, 120f, 240f }) FRod(Quaternion.Euler(0f, a, 0f) * new Vector3(0f, 0f, .34f), new Vector3(0f, 1.0f, 0f), .015f, FP.OakDark);
                        FRod(new Vector3(0f, 1f, 0f), new Vector3(0f, .6f, 0f), .005f, FP.IronDark); FPot(new Vector3(0f, .32f, 0f), .26f, .16f, FP.IronDark, null, .95f);
                    });
                    FUnder(new Vector3(.3f, 0f, .45f), 0f, () => FTable(1.0f, .78f, .5f, FP.Pine, FP.OakDark, 2, 3));
                    FBox(new Vector3(.1f, .83f, .45f), new Vector3(.3f, .03f, .2f), FP.Oak, 0f, 5f); FProduce(new Vector3(.5f, .82f, .45f), .2f, .2f, FP.Orange, FP.LeafLight, 5);
                    FBox(new Vector3(.62f, .2f, -.45f), new Vector3(.34f, .4f, .34f), FP.Pine, 0f, 5.5f); FCask(new Vector3(.2f, 0f, -.55f), .5f, .16f, FP.Oak, FP.Iron, FP.Water);
                    FUnder(new Vector3(-.75f, 0f, .6f), 0f, () => FLampPost(1.6f, FP.OakDark, FP.Iron));
                    return true;
                case "first_aid_cabinet":
                    FCupboard(.6f, 1.2f, .35f, FP.White, FP.Oak, 1, 1, false, true, FP.Steel, .2f);
                    FBlob(new Vector3(0f, .92f, -.2f), new Vector3(.08f, .1f, .01f), FP.Leaf, 8, 5); FBox(new Vector3(0f, .88f, -.21f), new Vector3(.012f, .12f, .006f), FP.LeafDark, 0f, 6f);
                    for (int i = 0; i < 3; i++) FLying(new Vector3(-.15f + i * .12f, 1.24f, -.02f), .08f, .035f, FP.White, 2, 10);
                    FPot(new Vector3(.2f, 1.2f, .05f), .14f, .04f, FP.Sky, null, .5f);
                    return true;
                case "packing_table":
                    FTable(1.5f, .8f, .6f, FP.Pine, FP.Oak, 0, 4);
                    for (int i = 0; i < 3; i++) { float w = .2f + i * .05f; var at = new Vector3(-.5f + i * .28f, .8f + (.1f + i * .02f), -.05f); FBox(at, new Vector3(w, .2f + i * .04f, .18f + i * .03f), FP.Linen, i * 10f - 10f, 5f); FBox(at, new Vector3(.012f, .205f + i * .04f, .185f + i * .03f), FP.Twine, i * 10f - 10f, 6f); }
                    FLathe(new Vector3(.3f, .8f, .1f), new[]{ V(0, 0), V(.06f, 0), V(.06f, .08f), V(0, .08f) }, FP.Twine, 12);
                    foreach (float x in new[]{ .45f, .7f }) FPlank(new Vector3(x, .9f, .2f), new Vector3(.03f, .2f, .03f), FP.OakDark);
                    FLying(new Vector3(.575f, .96f, .2f), .3f, .06f, FP.Paper);
                    FBox(new Vector3(.55f, .83f, -.15f), new Vector3(.08f, .05f, .08f), FP.Walnut, 0f, 4f); FBlob(new Vector3(.55f, .88f, -.15f), Vector3.one * .02f, FP.Scarlet, 6, 4);
                    return true;
                case "survey_tripod":
                    foreach (float a in new[]{ 0f, 120f, 240f }) FRod(Quaternion.Euler(0f, a, 0f) * new Vector3(0f, 0f, .36f), new Vector3(0f, 1.2f, 0f), .018f, FP.Oak);
                    FCyl(new Vector3(0f, 1.18f, 0f), .06f, .06f, FP.Brass, 12);
                    FLying(new Vector3(0f, 1.34f, 0f), .36f, .035f, FP.Brass, 0, 12); FLying(new Vector3(.2f, 1.34f, 0f), .06f, .045f, FP.Walnut, 0, 12);
                    FBox(new Vector3(0f, 1.28f, 0f), new Vector3(.08f, .06f, .08f), FP.Brass, 0f, 4f);
                    FRod(new Vector3(0f, 1.18f, 0f), new Vector3(0f, .6f, 0f), .002f, FP.Twine, 3); FLathe(new Vector3(0f, .52f, 0f), new[]{ V(0, 0), V(.025f, .06f), V(0, .08f) }, FP.Brass, 8);
                    return true;
                case "wayfinding_post":
                {
                    FBox(new Vector3(0f, .06f, 0f), new Vector3(.3f, .12f, .3f), FP.Stone, 0f, 3f);
                    FCyl(new Vector3(0f, .12f, 0f), 1.9f, .06f, FP.OakDark, 8);
                    FGable(new Vector3(0f, 2.02f, 0f), .3f, .3f, .14f, FP.Slate);
                    Color[] boards = { FP.Pine, FP.Birch, FP.CreamPaint, FP.Sky };
                    for (int i = 0; i < 4; i++)
                        FUnder(new Vector3(0f, .9f + i * .22f, 0f), i * 95f - 40f, () =>
                        {
                            FBox(new Vector3(.26f, 0f, 0f), new Vector3(.46f, .13f, .03f), boards[i], 0f, 6f);
                            FBox(new Vector3(.5f, 0f, 0f), new Vector3(.09f, .09f, .03f), boards[i], 0f, 6f, 0f, 45f);
                        });
                    FCurve(new[]{ new Vector3(0f, 1.9f, 0f), new Vector3(0f, 1.92f, -.14f), new Vector3(0f, 1.86f, -.2f) }, .012f, FP.IronDark); FLamp(new Vector3(0f, 1.6f, -.2f), .2f, FP.IronDark);
                    return true;
                }
                case "supply_depot":
                    FBox(new Vector3(-.18f, .18f, .12f), new Vector3(.4f, .36f, .4f), FP.Pine, 0f, 5.5f); FBox(new Vector3(-.18f, .48f, .14f), new Vector3(.34f, .24f, .32f), FP.Oak, 10f, 5.5f);
                    FCask(new Vector3(.24f, 0f, .18f), .56f, .18f, FP.Oak, FP.Iron, FP.OakDark);
                    FBlob(new Vector3(.2f, .14f, -.24f), new Vector3(.16f, .14f, .12f), FP.Linen, 10, 6, .1f); FBlob(new Vector3(-.12f, .12f, -.26f), new Vector3(.12f, .12f, .1f), FP.Hay, 10, 6, .1f);
                    FCloth(new Vector3(-.18f, .62f, .14f), new Vector3(.4f, .03f, .4f), FP.Moss, null, 0f, 14f, 8f);
                    return true;
                case "community_bell":
                    foreach (float x in new[]{ -1f, 1f }) { FPlank(new Vector3(x * .36f, .9f, 0f), new Vector3(.1f, 1.8f, .1f), FP.OakDark); FPlank(new Vector3(x * .36f, .04f, 0f), new Vector3(.14f, .08f, .5f), FP.OakDark); }
                    FPlank(new Vector3(0f, 1.78f, 0f), new Vector3(.86f, .1f, .12f), FP.Oak);
                    FGable(new Vector3(0f, 1.83f, 0f), .96f, .44f, .2f, FP.Red);
                    FLathe(new Vector3(0f, 1.3f, 0f), new[]{ V(0, 0), V(.2f, 0), V(.21f, .04f), V(.16f, .12f), V(.12f, .3f), V(.08f, .38f), V(0, .4f) }, FP.Copper, 16);
                    FBlob(new Vector3(0f, 1.3f, 0f), Vector3.one * .04f, FP.IronDark, 6, 4);
                    FRod(new Vector3(0f, 1.3f, 0f), new Vector3(.06f, .6f, -.1f), .008f, FP.Twine, 4);
                    return true;

                // ---- The big projects.
                case "greenhouse_frame":
                    FBricks(new Vector3(0f, .15f, -.78f), new Vector3(1.7f, .3f, .1f), FP.Brick); FBricks(new Vector3(0f, .15f, .78f), new Vector3(1.7f, .3f, .1f), FP.Brick);
                    foreach (float x in new[]{ -1f, 1f }) FUnder(new Vector3(x * .82f, 0f, 0f), 90f, () => FBricks(new Vector3(0f, .15f, 0f), new Vector3(1.5f, .3f, .1f), FP.Brick));
                    foreach (float x in new[]{ -1f, 0f, 1f }) foreach (float z in new[]{ -1f, 1f }) FPlank(new Vector3(x * .8f, .95f, z * .78f), new Vector3(.06f, 1.3f, .06f), FP.CreamPaint);
                    for (float x = -.8f; x <= .81f; x += .4f) foreach (float side in new[]{ -1f, 1f }) FPlank(new Vector3(x, 1.83f, side * .39f), new Vector3(.05f, .05f, .9f), FP.CreamPaint, 0f, side * 30f);
                    FPlank(new Vector3(0f, 2.06f, 0f), new Vector3(1.7f, .06f, .06f), FP.CreamPaint);
                    FBox(new Vector3(-.4f, .95f, -.79f), new Vector3(.74f, 1.2f, .01f), FP.Glass, 0f, 6f); FBox(new Vector3(.4f, 1.83f, -.39f), new Vector3(.74f, .01f, .9f), FP.Glass, 0f, 6f, -30f);
                    FUnder(new Vector3(0f, 0f, .4f), 0f, () => FTable(1.2f, .7f, .4f, FP.Drift, FP.OakDark, 0, 3));
                    for (int i = 0; i < 4; i++) FPotPlant(new Vector3(-.45f + i * .3f, .7f, .4f), .07f, .1f, FP.Terracotta, FP.LeafLight, i % 2 == 0 ? FP.Blossom : (Color?)null);
                    return true;
                case "root_cellar_shelf":
                {
                    float[] tops = FShelves(.84f, 1.2f, .4f, FP.StoneWarm, 3);
                    FBasket(new Vector3(-.2f, tops[0], 0f), .13f, .12f, FP.Straw); FProduce(new Vector3(-.2f, tops[0] + .12f, 0f), .18f, .18f, FP.Pine, FP.Leather, 6);
                    FBasket(new Vector3(.2f, tops[0], 0f), .13f, .12f, FP.Hay); FProduce(new Vector3(.2f, tops[0] + .12f, 0f), .18f, .18f, FP.White, FP.Lilac, 5);
                    for (int i = 0; i < 5; i++) FLathe(new Vector3(-.3f + i * .03f, tops[1], -.05f), new[]{ V(.02f, 0), V(0, .16f) }, FP.Orange, 8, null, Quaternion.Euler(0f, i * 12f, 86f));
                    FPot(new Vector3(.2f, tops[1], 0f), .2f, .08f, FP.Clay, FP.CreamPaint);
                    FBlob(new Vector3(-.15f, tops[2] + .08f, 0f), new Vector3(.16f, .08f, .12f), FP.Linen, 10, 6, .1f); FJars(new Vector3(.05f, tops[2], 0f), .3f, .14f);
                    return true;
                }
                case "icebox":
                    FCupboard(.7f, .92f, .5f, FP.Oak, FP.OakDark, 2, 0, false, false, FP.Steel);
                    foreach (float x in new[]{ -.34f, .34f }) foreach (float y in new[]{ .25f, .7f }) FBox(new Vector3(x * .95f, y, -.26f), new Vector3(.05f, .04f, .02f), FP.Steel, 0f, 6f);
                    FBox(new Vector3(-.08f, 1.0f, 0f), new Vector3(.3f, .16f, .24f), FP.Snow, 8f, 3f); FBox(new Vector3(.18f, .98f, .05f), new Vector3(.2f, .12f, .18f), FP.Snow, -12f, 3f);
                    FBox(new Vector3(0f, .02f, -.3f), new Vector3(.5f, .02f, .12f), FP.Steel, 0f, 5f);
                    return true;
                case "water_trough":
                    FLegs(1.5f, .5f, .3f, .04f, FP.OakDark, false, .1f);
                    FBox(new Vector3(0f, .45f, 0f), new Vector3(1.5f, .3f, .5f), FP.Oak, 0f, 5f);
                    FBox(new Vector3(0f, .6f, 0f), new Vector3(1.38f, .02f, .38f), FP.Water, 0f, 5f);
                    foreach (float x in new[]{ -1f, 1f }) FBox(new Vector3(x * .5f, .45f, -.255f), new Vector3(.04f, .32f, .01f), FP.Iron, 0f, 6f);
                    FCyl(new Vector3(.66f, .6f, .3f), .5f, .05f, FP.IronDark, 10);
                    FRod(new Vector3(.66f, 1.0f, .3f), new Vector3(.62f, .98f, .18f), .02f, FP.IronDark); FRod(new Vector3(.66f, 1.1f, .3f), new Vector3(.66f, 1.2f, .6f), .014f, FP.IronDark);
                    return true;
                case "feed_trough":
                    FLegs(1.5f, .5f, .34f, .04f, FP.OakDark, false, .1f);
                    foreach (float side in new[]{ -1f, 1f }) FPlank(new Vector3(0f, .48f, side * .14f), new Vector3(1.5f, .03f, .34f), FP.Oak, 0f, side * 40f);
                    foreach (float x in new[]{ -1f, 1f }) FUnder(new Vector3(x * .75f, .36f, 0f), 90f, () => FLathe(Vector3.zero, new[]{ V(0, 0), V(.28f, .26f), V(0, .26f) }, FP.OakDark, 3));
                    FBlob(new Vector3(0f, .56f, 0f), new Vector3(.66f, .08f, .18f), FP.Hay, 14, 5, .2f);
                    for (int i = 0; i < 12; i++) FRod(new Vector3(Range(fr, -.6f, .6f), .6f, Range(fr, -.12f, .12f)), new Vector3(Range(fr, -.6f, .6f), .66f, Range(fr, -.16f, .16f)), .005f, FP.Straw, 3);
                    return true;
                case "small_animal_shelter":
                    FUnder(new Vector3(0f, 0f, .4f), 0f, () => FHut(1.3f, .9f, .66f, .4f, FP.Pine, FP.Red, FP.OakDark, false));
                    FUnder(new Vector3(0f, 0f, -.46f), 0f, () => FFence(1.66f, .5f, FP.Oak, false));
                    foreach (float x in new[]{ -1f, 1f }) FUnder(new Vector3(x * .8f, 0f, -.02f), 90f, () => FFence(.8f, .5f, FP.Oak, false));
                    FPlank(new Vector3(.35f, .1f, -.15f), new Vector3(.2f, .03f, .5f), FP.Pine, 0f, -18f);
                    FBlob(new Vector3(-.3f, .08f, -.2f), new Vector3(.08f, .07f, .1f), FP.White, 8, 5); FBlob(new Vector3(-.3f, .14f, -.28f), Vector3.one * .05f, FP.White, 6, 4);
                    foreach (float x in new[]{ -.32f, -.28f }) FBlob(new Vector3(x, .22f, -.28f), new Vector3(.012f, .05f, .012f), FP.White, 5, 3);
                    return true;
                case "apiary_shed":
                    FShelter(1.7f, 1.4f, 1.45f, .45f, FP.Oak, FP.Slate);
                    FUnder(new Vector3(0f, 0f, .2f), 0f, () => FBench(1.4f, .4f, .4f, FP.OakDark));
                    for (int i = 0; i < 3; i++) { var at = new Vector3(-.46f + i * .46f, .4f, .2f); for (int k = 0; k < 2; k++) FBox(at + Vector3.up * (.1f + k * .18f), new Vector3(.36f, .17f, .32f), k == 0 ? FP.CreamPaint : FP.Yellow, 0f, 5.5f); FBox(at + new Vector3(0f, .4f, 0f), new Vector3(.4f, .04f, .36f), FP.Oak, 0f, 5f); }
                    FCask(new Vector3(.62f, 0f, -.45f), .44f, .15f, FP.Oak, FP.Iron, FP.Honey);
                    return true;
                case "outdoor_kitchen":
                    FShelter(1.72f, 1.5f, 1.8f, .5f, FP.Oak, FP.Slate);
                    FBox(new Vector3(-.2f, .45f, .5f), new Vector3(1.2f, .9f, .44f), FP.StoneWarm, 0f, 4f); FTop(new Vector3(-.2f, .92f, .5f), 1.26f, .48f, .04f, FP.Oak, 3);
                    FUnder(new Vector3(.55f, 0f, .45f), 0f, () => { FStones(new Vector3(0f, .3f, 0f), new Vector3(.5f, .6f, .5f), FP.Stone, FP.StoneWarm, .2f); FLathe(new Vector3(0f, .6f, 0f), new[]{ V(0, 0), V(.24f, 0), V(.22f, .16f), V(.1f, .3f), V(0, .32f) }, FP.Clay, 14); FBox(new Vector3(0f, .66f, -.22f), new Vector3(.14f, .12f, .06f), FP.Ember, 0f, 3f); });
                    FPot(new Vector3(-.5f, .94f, .5f), .14f, .1f, FP.Copper, null, .9f); FProduce(new Vector3(-.1f, .98f, .5f), .3f, .2f, FP.Orange, FP.LeafLight, 5);
                    for (int i = 0; i < 3; i++) { FRod(new Vector3(-.5f + i * .2f, 1.76f, .66f), new Vector3(-.5f + i * .2f, 1.5f, .66f), .004f, FP.IronDark, 4); FLathe(new Vector3(-.5f + i * .2f, 1.38f, .66f), new[]{ V(0, 0), V(.07f, 0), V(.08f, .1f), V(0, .1f) }, FP.Copper, 12); }
                    return true;
                case "map_table":
                    FTable(.84f, .8f, .84f, FP.Walnut, FP.OakDark, 1, 4);
                    FBox(new Vector3(0f, .805f, 0f), new Vector3(.7f, .006f, .6f), FP.Paper, 4f, 6f);
                    FBlob(new Vector3(-.15f, .81f, .05f), new Vector3(.18f, .003f, .12f), FP.Sage, 10, 3); FBlob(new Vector3(.15f, .81f, -.1f), new Vector3(.12f, .003f, .1f), FP.Sky, 10, 3);
                    FCurve(new[]{ new Vector3(-.25f, .812f, -.2f), new Vector3(0f, .812f, -.05f), new Vector3(.2f, .812f, .2f) }, .004f, FP.Scarlet, 4);
                    FCyl(new Vector3(.25f, .8f, .2f), .02f, .06f, FP.Brass, 14); FBox(new Vector3(.25f, .825f, .2f), new Vector3(.01f, .004f, .09f), FP.Scarlet, 30f, 6f);
                    FCandle(new Vector3(-.3f, .8f, .28f), .12f); FLying(new Vector3(.3f, .83f, -.3f), .3f, .03f, FP.Paper, 2);
                    return true;
                case "settlement_beacon":
                    FStones(new Vector3(0f, .2f, 0f), new Vector3(.6f, .4f, .6f), FP.Stone, FP.StoneDark, .22f);
                    FCyl(new Vector3(0f, .4f, 0f), 1.9f, .07f, FP.OakDark, 8);
                    FLathe(new Vector3(0f, 2.3f, 0f), new[]{ V(0, 0), V(.1f, 0), V(.26f, .14f), V(.28f, .18f), V(.24f, .16f), V(0, .08f) }, FP.IronDark, 14);
                    FFlame(new Vector3(0f, 2.36f, 0f), .36f);
                    FAt(Vector3.zero, Quaternion.identity);
                    fx.Facet(new Vector3(0f, 2.1f, -.02f), new Vector3(.5f, 1.98f, -.02f), new Vector3(0f, 1.8f, -.02f), FP.Cloth); fx.Facet(new Vector3(0f, 1.8f, -.02f), new Vector3(.5f, 1.98f, -.02f), new Vector3(0f, 2.1f, -.02f), FP.Cloth);
                    return true;

                case "glass_greenhouse":
                    FBricks(new Vector3(0f, .15f, -.8f), new Vector3(1.72f, .3f, .1f), FP.Brick); FBricks(new Vector3(0f, .15f, .8f), new Vector3(1.72f, .3f, .1f), FP.Brick);
                    foreach (float x in new[]{ -1f, 1f }) FUnder(new Vector3(x * .84f, 0f, 0f), 90f, () => FBricks(new Vector3(0f, .15f, 0f), new Vector3(1.5f, .3f, .1f), FP.Brick));
                    foreach (float z in new[]{ -.8f, .8f }) { FBox(new Vector3(0f, .95f, z), new Vector3(1.66f, 1.3f, .015f), FP.Glass, 0f, 6f); for (float x = -.8f; x <= .81f; x += .4f) FPlank(new Vector3(x, .95f, z), new Vector3(.04f, 1.3f, .04f), FP.White); FPlank(new Vector3(0f, 1.6f, z), new Vector3(1.7f, .05f, .05f), FP.White); }
                    foreach (float x in new[]{ -.84f, .84f }) FBox(new Vector3(x, .95f, 0f), new Vector3(.015f, 1.3f, 1.56f), FP.Glass, 0f, 6f);
                    foreach (float side in new[]{ -1f, 1f }) FBox(new Vector3(0f, 1.89f, side * .4f), new Vector3(1.72f, .015f, .99f), FP.Glass, 0f, 6f, side * 36f);
                    FGableEnds(1.7f, 1.6f, 1.6f, .58f, FP.Glass); FPlank(new Vector3(0f, 2.18f, 0f), new Vector3(1.74f, .05f, .05f), FP.White);
                    FBox(new Vector3(0f, .75f, -.81f), new Vector3(.4f, .9f, .02f), FP.White, 0f, 6f); FBox(new Vector3(0f, .75f, -.82f), new Vector3(.3f, .78f, .01f), FP.Glass, 0f, 6f);
                    for (int i = 0; i < 6; i++) FPotPlant(new Vector3(-.6f + (i % 3) * .6f, .3f, -.3f + (i / 3) * .6f), .1f, .14f, FP.Terracotta, FP.Leaf, i % 2 == 0 ? FP.Scarlet : FP.Blossom);
                    return true;
                case "animal_coop":
                    FLegs(1.1f, .9f, .42f, .04f, FP.OakDark, false, .06f);
                    FUnder(new Vector3(0f, .34f, .2f), 0f, () => FHut(1.1f, .9f, .66f, .38f, FP.Red, FP.Slate, FP.CreamPaint, true));
                    FPlank(new Vector3(-.2f, .2f, -.5f), new Vector3(.22f, .03f, .6f), FP.Pine, 0f, -38f);
                    for (int i = 0; i < 4; i++) FPlank(new Vector3(-.2f, .12f + i * .08f, -.7f + i * .1f), new Vector3(.2f, .015f, .02f), FP.OakDark, 0f, -38f);
                    FBox(new Vector3(.66f, .7f, .2f), new Vector3(.24f, .26f, .5f), FP.Red, 0f, 5.5f); FPlank(new Vector3(.66f, .85f, .2f), new Vector3(.3f, .03f, .56f), FP.Slate, 0f, 0f, -20f);
                    FBlob(new Vector3(.3f, .12f, -.6f), new Vector3(.1f, .09f, .13f), FP.White, 10, 6); FBlob(new Vector3(.3f, .22f, -.7f), Vector3.one * .06f, FP.White, 8, 5);
                    FBlob(new Vector3(.3f, .29f, -.71f), new Vector3(.012f, .03f, .03f), FP.Scarlet, 5, 3); FLathe(new Vector3(.3f, .22f, -.76f), new[]{ V(.015f, 0), V(0, .03f) }, FP.Blossom, 6, null, Quaternion.Euler(-90f, 0f, 0f));
                    return true;
                case "animal_pen":
                    foreach (float z in new[]{ -1f, 1f }) FUnder(new Vector3(0f, 0f, z * .8f), 0f, () => FFence(1.7f, .7f, FP.Oak, false));
                    FUnder(new Vector3(-.82f, 0f, 0f), 90f, () => FFence(1.6f, .7f, FP.Oak, false));
                    FUnder(new Vector3(.82f, 0f, .45f), 90f, () => FFence(.7f, .7f, FP.Oak, false));
                    FUnder(new Vector3(.82f, 0f, -.35f), 90f + 30f, () => { FPlank(new Vector3(0f, .35f, -.02f), new Vector3(.8f, .06f, .03f), FP.Oak); FPlank(new Vector3(0f, .15f, -.02f), new Vector3(.8f, .06f, .03f), FP.Oak); FPlank(new Vector3(0f, .25f, -.02f), new Vector3(.8f, .06f, .03f), FP.Oak, 0f, 0f, 14f); });
                    FUnder(new Vector3(-.3f, 0f, .5f), 0f, () => { FLegs(.8f, .3f, .2f, .03f, FP.OakDark, false, .06f); FBox(new Vector3(0f, .28f, 0f), new Vector3(.8f, .16f, .3f), FP.Oak, 0f, 5f); FBlob(new Vector3(0f, .36f, 0f), new Vector3(.34f, .04f, .1f), FP.Hay, 10, 4); });
                    FBlob(new Vector3(.3f, .15f, .3f), new Vector3(.3f, .15f, .25f), FP.Hay, 12, 6, .2f);
                    return true;
                case "stable_shelter":
                    FBox(new Vector3(0f, .8f, .8f), new Vector3(1.7f, 1.6f, .08f), FP.OakDark, 0f, 6f);
                    for (float x = -.75f; x <= .76f; x += .15f) FBox(new Vector3(x, .8f, .755f), new Vector3(.012f, 1.6f, .01f), Shade(FP.OakDark, .8f), 0f, 6f);
                    foreach (float x in new[]{ -1f, 1f }) FPlank(new Vector3(x * .8f, .75f, -.7f), new Vector3(.1f, 1.5f, .1f), FP.OakDark);
                    FPlank(new Vector3(0f, 1.48f, -.7f), new Vector3(1.72f, .1f, .1f), FP.OakDark);
                    FBox(new Vector3(0f, 1.72f, .06f), new Vector3(1.86f, .05f, 1.8f), FP.Slate, 0f, 5f, -4f);
                    for (int i = 0; i < 3; i++) FBox(new Vector3(-.5f + (i % 2) * .3f, .15f + (i / 2) * .3f, .5f), new Vector3(.5f, .3f, .3f), FP.Hay, i * 8f, 3f);
                    FLathe(new Vector3(.5f, 0f, .4f), new[]{ V(0, 0), V(.12f, 0), V(.14f, .24f), V(0, .24f) }, FP.Oak, 12); FCyl(new Vector3(.5f, .22f, .4f), .01f, .13f, FP.Water, 12);
                    FRod(new Vector3(-.2f, 1.0f, .74f), new Vector3(.3f, 1.0f, .74f), .02f, FP.Oak); FCloth(new Vector3(.05f, .92f, .7f), new Vector3(.36f, .14f, .24f), FP.Leather, null, 0f, 0f, 0f);
                    return true;
                case "honey_house":
                    FUnder(new Vector3(0f, 0f, .26f), 0f, () => FHut(1.4f, 1.1f, 1.15f, .5f, FP.Yellow, FP.OakDark, FP.Oak, true));
                    Skeps(fx, FPlace(new Vector3(0f, 0f, -.62f), Quaternion.identity, .95f));
                    FCyl(new Vector3(.72f, 0f, -.3f), .14f, .06f, FP.Honey, 10); FCyl(new Vector3(.72f, .14f, -.3f), .02f, .062f, FP.Cloth, 10);
                    return true;
                case "workshop_pavilion":
                    FShelter(1.72f, 1.6f, 1.9f, .6f, FP.Oak, FP.Slate);
                    FUnder(new Vector3(0f, 0f, .3f), 0f, () => FTable(1.4f, .82f, .6f, FP.Pine, FP.OakDark, 2, 4));
                    FBox(new Vector3(-.4f, .88f, .3f), new Vector3(.16f, .1f, .12f), FP.Iron, 0f, 5f); FRod(new Vector3(.2f, .87f, .2f), new Vector3(.46f, .87f, .2f), .018f, FP.Oak);
                    FPlank(new Vector3(0f, .88f, .4f), new Vector3(.9f, .04f, .14f), FP.Birch);
                    foreach (float x in new[]{ -.8f, .8f }) { FRod(new Vector3(x, 1.2f, .74f), new Vector3(x, 1.2f, .66f), .01f, FP.IronDark); FRod(new Vector3(x, 1.18f, .66f), new Vector3(x, .6f, .66f), .015f, FP.Oak); }
                    return true;
                case "bathhouse_tub":
                    FCask(new Vector3(0f, 0f, .1f), .62f, .72f, FP.Oak, FP.Iron, FP.Water);
                    for (int i = 0; i < 2; i++) FPlank(new Vector3(0f, .12f + i * .2f, -.78f + i * .1f), new Vector3(.5f, .06f, .2f), FP.Pine);
                    for (int i = 0; i < 4; i++) FBlob(new Vector3(Range(fr, -.4f, .4f), .8f + i * .1f, .1f + Range(fr, -.3f, .3f)), new Vector3(.14f, .08f, .12f), FP.Snow, 8, 5, .15f);
                    FLathe(new Vector3(.62f, 0f, -.62f), new[]{ V(0, 0), V(.1f, 0), V(.12f, .22f), V(0, .22f) }, FP.Oak, 12);
                    foreach (float x in new[]{ -1f, 1f }) FRod(new Vector3(-.3f + x * .2f, 0f, -.7f), new Vector3(-.3f + x * .2f, .7f, -.7f), .018f, FP.OakDark);
                    FRod(new Vector3(-.52f, .68f, -.7f), new Vector3(-.08f, .68f, -.7f), .015f, FP.OakDark); FCloth(new Vector3(-.3f, .56f, -.7f), new Vector3(.3f, .26f, .03f), FP.White, FP.Sky, 3f);
                    return true;
                case "observatory_table":
                    FTable(.84f, .76f, .84f, FP.Walnut, FP.OakDark, 3);
                    FBox(new Vector3(-.1f, .765f, .1f), new Vector3(.4f, .004f, .3f), FP.Navy, 8f, 6f);
                    for (int i = 0; i < 9; i++) FBlob(new Vector3(-.1f + Range(fr, -.16f, .16f), .77f, .1f + Range(fr, -.12f, .12f)), Vector3.one * .008f, FP.Gold, 4, 3);
                    foreach (float a in new[]{ 0f, 120f, 240f }) FRod(new Vector3(.18f, .76f, -.15f) + Quaternion.Euler(0f, a, 0f) * new Vector3(0f, 0f, .12f), new Vector3(.18f, 1.02f, -.15f), .008f, FP.Brass);
                    FUnder(new Vector3(.18f, 1.06f, -.15f), 0f, () => FLathe(Vector3.zero, new[]{ V(.025f, -.2f), V(.03f, -.2f), V(.035f, .05f), V(.045f, .2f), V(.03f, .2f) }, FP.Brass, 12, null, Quaternion.Euler(-40f, 0f, 0f)));
                    var ring = new Vector3[17];
                    for (int i = 0; i < ring.Length; i++) { float a = i * Mathf.PI / 8f; ring[i] = new Vector3(-.2f + Mathf.Cos(a) * .1f, .92f, -.15f + Mathf.Sin(a) * .1f); }
                    FCurve(ring, .005f, FP.Brass, 4, false); FRod(new Vector3(-.2f, .76f, -.15f), new Vector3(-.2f, .92f, -.15f), .006f, FP.Brass); FBlob(new Vector3(-.2f, .92f, -.15f), Vector3.one * .03f, FP.Mustard, 6, 4); FBlob(new Vector3(-.1f, .92f, -.15f), Vector3.one * .015f, FP.Sky, 5, 3);
                    FCandle(new Vector3(-.28f, .76f, .26f), .1f);
                    return true;
                case "expedition_chest":
                    FChest(.84f, .56f, .54f, FP.Leather, Shade(FP.Leather, .9f), FP.Brass, false, 3, true);
                    FLying(new Vector3(0f, .72f, .04f), .7f, .1f, FP.Moss, 0, 12);
                    foreach (float x in new[]{ -.2f, .2f }) FLathe(new Vector3(x, .72f, .04f), new[]{ V(.105f, -.015f), V(.11f, 0f), V(.105f, .015f) }, FP.Walnut, 12, null, Quaternion.Euler(0f, 0f, 90f));
                    FLying(new Vector3(.2f, .65f, -.22f), .36f, .03f, FP.Paper, 0, 8);
                    FLamp(new Vector3(-.5f, 0f, -.2f), .24f, FP.Brass);
                    return true;
                case "grand_hearth":
                    foreach (float x in new[]{ -1f, 1f }) FStones(new Vector3(x * .62f, .55f, .1f), new Vector3(.44f, 1.1f, .5f), FP.StoneWarm, FP.Stone, .22f);
                    FStones(new Vector3(0f, 1.0f, .1f), new Vector3(1.68f, .26f, .52f), FP.StoneWarm, FP.Stone, .22f);
                    FStones(new Vector3(0f, 1.65f, .2f), new Vector3(.8f, 1.1f, .34f), FP.Stone, FP.StoneWarm, .2f);
                    FBox(new Vector3(0f, .45f, .26f), new Vector3(.8f, .9f, .16f), FP.Ink, 0f, 5f);
                    FBox(new Vector3(0f, .05f, -.08f), new Vector3(1.4f, .1f, .4f), FP.Stone, 0f, 4f);
                    for (int i = 0; i < 3; i++) Log(fx, FPlace(new Vector3(0f, .15f + (i % 2) * .05f, .1f), Quaternion.Euler(0f, 90f + i * 20f, 90f)), .5f, .05f, i);
                    FFlame(new Vector3(0f, .14f, .1f), .5f);
                    FPlank(new Vector3(0f, 1.18f, -.02f), new Vector3(1.74f, .08f, .5f), FP.Walnut);
                    foreach (float x in new[]{ -.7f, -.55f, .6f }) FCandle(new Vector3(x, 1.22f, -.05f), .1f + (x > 0f ? .04f : 0f));
                    FBox(new Vector3(0f, 1.5f, .02f), new Vector3(.5f, .36f, .04f), FP.Gold, 0f, 6f); FBox(new Vector3(0f, 1.5f, -.005f), new Vector3(.42f, .28f, .01f), FP.Sage, 0f, 6f); FBlob(new Vector3(0f, 1.46f, -.012f), new Vector3(.1f, .06f, .004f), FP.Leaf, 8, 3);
                    FRod(new Vector3(-.42f, .9f, 0f), new Vector3(0f, .9f, .05f), .012f, FP.IronDark); FRod(new Vector3(0f, .9f, .05f), new Vector3(0f, .66f, .05f), .005f, FP.IronDark); FPot(new Vector3(0f, .4f, .05f), .26f, .16f, FP.IronDark, null, .95f);
                    return true;
            }
            return false;
        }
    }
}
