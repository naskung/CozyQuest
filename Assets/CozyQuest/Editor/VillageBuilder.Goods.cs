using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using static CozyQuest.Editor.Sculpt;
using Object = UnityEngine.Object;

namespace CozyQuest.Editor
{
    // The goods the homestead makes (Goods.cs): a small model of each, in the furniture's storybook style, rendered to a
    // picture for the bag (Textures/Icons/Goods/<id>.png) and listed in the item icons by its bag key.
    public static partial class VillageBuilder
    {
        const string GoodsIconFolder = Root + "/Textures/Icons/Goods";
        /// <summary>Bump when a good's model changes: the pictures are baked again.</summary>
        const int GoodsDesigns = 5;

        [MenuItem("CozyQuest/Bake goods icons")]
        public static void BakeGoodsIconsMenu() { LoadPalette(); BakeGoodsIcons(true); BuildItemIcons(); AssetDatabase.SaveAssets(); }

        /// <summary>The goods' pictures, when missing or older than the designs.</summary>
        static void BakeGoodsIcons(bool force)
        {
            if (!palette.ContainsKey(CraftMat)) CraftMaterials();
            Directory.CreateDirectory(GoodsIconFolder);
            string stamp = GoodsIconFolder + "/version.txt";
            bool current = File.Exists(stamp) && File.ReadAllText(stamp).Trim() == GoodsDesigns.ToString();
            bool all = true;
            foreach (Good good in Goods.All) all &= File.Exists(GoodsIconFolder + "/" + good.id + ".png");
            if (!force && current && all) return;
            Vector3 look = new Vector3(.6f * Mathf.Cos(25f * Mathf.Deg2Rad), -Mathf.Sin(25f * Mathf.Deg2Rad), .8f * Mathf.Cos(25f * Mathf.Deg2Rad));
            Quaternion view = Quaternion.LookRotation(look, Vector3.up);
            var camera = new GameObject("Goods icon camera") { hideFlags = HideFlags.HideAndDontSave }.AddComponent<Camera>();
            camera.orthographic = true; camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = Color.clear;
            camera.allowHDR = false; camera.allowMSAA = false; camera.nearClipPlane = .01f; camera.farClipPlane = 30f;
            var data = camera.gameObject.AddComponent<UniversalAdditionalCameraData>(); data.renderPostProcessing = false; data.renderShadows = false;
            camera.transform.rotation = view;
            Quaternion pose = Quaternion.AngleAxis(-24f, Vector3.right) * Quaternion.AngleAxis(28f, Vector3.up);
            foreach (Good good in Goods.All)
            {
                Mesh mesh = GoodModel(good.id);
                var model = new GameObject(good.id + " icon") { hideFlags = HideFlags.HideAndDontSave };
                model.transform.SetPositionAndRotation(IconStudio, view * pose);
                model.AddComponent<MeshFilter>().sharedMesh = mesh;
                var renderer = model.AddComponent<MeshRenderer>(); renderer.sharedMaterial = palette[CraftMat]; renderer.shadowCastingMode = ShadowCastingMode.Off;
                Frame(camera, model.transform);
                SaveIcon(camera, GoodsIconFolder + "/" + good.id + ".png", 128, true);
                Object.DestroyImmediate(model); Object.DestroyImmediate(mesh);
            }
            Object.DestroyImmediate(camera.gameObject);
            File.WriteAllText(stamp, GoodsDesigns.ToString());
            AssetDatabase.ImportAsset(stamp);
            Debug.Log("CozyQuest: goods icons baked (" + Goods.All.Count + ").");
        }
        /// <summary>The item icon names and pictures for the goods, by their bag keys.</summary>
        static void AddGoodsIcons(List<string> names, List<Sprite> sprites)
        {
            foreach (Good good in Goods.All)
            {
                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(GoodsIconFolder + "/" + good.id + ".png");
                if (!sprite) continue;
                names.Add(Goods.Item(good.id)); sprites.Add(sprite);
            }
        }

        // ---- The models, built with the furniture's vocabulary.
        static Mesh GoodModel(string id)
        {
            fx = new Sculpt { crease = FurnitureCrease }; fRoot = Matrix4x4.identity;
            int seed = 29; foreach (char c in id) seed = unchecked(seed * 31 + c);
            fr = new System.Random(seed);
            DrawGood(id);
            Mesh mesh = fx.Build("Good " + id);
            fx = null;
            return mesh;
        }
        static readonly Color GJam = Hex("B8323A", .3f), GPickle = Hex("7A9A3A", .2f), GPreserve = Hex("E08A3A", .25f), GKraut = Hex("D8D08A", .2f), GKimchi = Hex("D2553A", .2f),
            GMilk = Hex("F4F0E6", .15f), GTonic = Hex("5FA86A", .4f), GOil = Hex("E0A83A", .5f), GDye = Hex("7E4FA0", .3f), GSoup = Hex("E0823A", .15f), GStew = Hex("8A5530", .15f),
            GCream = Hex("EEDDB0", .1f), GCrust = Hex("D89A50", .1f), GFish = Hex("B8B2A0", .3f), GGrill = Hex("A8683A", .15f), GBerry = Hex("A83250", .15f);
        static void GJar(Color contents, Color lid, bool label = true, float h = .2f, float r = .08f)
        {
            FLathe(Vector3.zero, new[]{ V(0, 0), V(r * .9f, 0), V(r, h * .1f), V(r, h * .8f), V(r * .82f, h * .9f), V(r * .82f, h), V(0, h) }, contents, 16,
                (t, a) => t < .12f || t > .86f ? Mix(FP.Glass, contents, .4f) : contents);
            FCyl(new Vector3(0f, h * .96f, 0f), h * .14f, r * .9f, lid, 16);
            if (label) FLathe(new Vector3(0f, h * .3f, 0f), new[]{ V(r * 1.01f, 0), V(r * 1.01f, h * .32f) }, FP.Paper, 16);
        }
        static void GBottle(Color liquid, Color cork, float h = .28f, float r = .07f)
        {
            FLathe(Vector3.zero, new[]{ V(0, 0), V(r, 0), V(r, h * .55f), V(r * .45f, h * .75f), V(r * .32f, h * .9f), V(r * .34f, h), V(0, h) }, liquid, 14,
                (t, a) => t > .6f ? Mix(FP.Glass, liquid, .3f) : liquid);
            FCyl(new Vector3(0f, h * .95f, 0f), h * .1f, r * .33f, cork, 8);
        }
        static void GBowl(Color food, Color bowl, float r = .13f, Action top = null)
        {
            FLathe(Vector3.zero, new[]{ V(0, 0), V(r * .5f, 0), V(r * .55f, .015f), V(r, r * .45f), V(r * 1.04f, r * .52f), V(r * .9f, r * .5f), V(0, r * .3f) }, bowl, 18);
            FCyl(new Vector3(0f, r * .38f, 0f), r * .08f, r * .9f, food, 18);
            top?.Invoke();
        }
        static void GPlate(Action food, float r = .17f)
        {
            FLathe(Vector3.zero, new[]{ V(0, 0), V(r * .6f, 0), V(r, .02f), V(r * 1.02f, .03f), V(0, .012f) }, FP.CreamPaint, 20, (t, a) => t > .6f && t < .85f ? FP.Sky : FP.CreamPaint);
            food();
        }
        static void GFishShape(Vector3 at, float length, Color skin, Color belly, float yaw = 0f)
        {
            FUnder(at, yaw, () =>
            {
                FBlob(Vector3.zero, new Vector3(length * .5f, length * .16f, length * .12f), skin, 10, 6, .04f);
                FBlob(new Vector3(0f, -length * .05f, 0f), new Vector3(length * .42f, length * .1f, length * .11f), belly, 8, 5, .02f);
                FLathe(new Vector3(length * .5f, 0f, 0f), new[]{ V(0, 0), V(length * .16f, length * .02f), V(0, length * .04f) }, skin, 4, null, Quaternion.Euler(0f, 0f, -90f));
            });
        }
        static void DrawGood(string id)
        {
            if (DrawBerries(id)) return;
            switch (id)
            {
                // ---- Materials
                case "plank": for (int i = 0; i < 3; i++) FPlank(new Vector3(0f, .03f + i * .05f, (i - 1) * .02f), new Vector3(.5f, .045f, .12f), FP.Pine, i * 6f); break;
                case "seasoned_plank": for (int i = 0; i < 3; i++) FPlank(new Vector3(0f, .03f + i * .05f, 0f), new Vector3(.5f, .045f, .12f), FP.OakDark, i * 4f);
                    FBox(new Vector3(0f, .09f, 0f), new Vector3(.04f, .17f, .14f), FP.Twine, 0f, 5f); break;
                case "cut_stone": FBox(new Vector3(0f, .08f, 0f), new Vector3(.22f, .16f, .16f), FP.StoneWarm, 0f, 5f); FBox(new Vector3(.12f, .05f, .12f), new Vector3(.14f, .1f, .1f), FP.Stone, 20f, 5f); break;
                case "tile": for (int i = 0; i < 3; i++) FBox(new Vector3(i * .03f, .012f + i * .026f, i * .02f), new Vector3(.16f, .024f, .16f), i == 1 ? FP.Terracotta : FP.Clay, i * 10f, 5.5f); break;
                case "rope":
                {
                    var coil = new List<Vector3>();
                    for (int i = 0; i <= 60; i++) { float a = i * .42f, r = .12f - (i / 60f) * .02f; coil.Add(new Vector3(Mathf.Cos(a) * r, .02f + i * .0022f, Mathf.Sin(a) * r)); }
                    FCurve(coil.ToArray(), .022f, FP.Twine, 6, true); break;
                }
                case "thread": FCyl(Vector3.zero, .02f, .07f, FP.Oak, 12); FCyl(new Vector3(0f, .02f, 0f), .14f, .055f, FP.Cream, 14); FCyl(new Vector3(0f, .16f, 0f), .02f, .07f, FP.Oak, 12); break;
                case "yarn": FBlob(new Vector3(0f, .09f, 0f), Vector3.one * .09f, FP.Rose, 12, 8, .03f);
                    for (int i = 0; i < 5; i++) FCurve(new[]{ new Vector3(-.09f, .05f + i * .02f, -.02f), new Vector3(0f, .12f + i * .015f, -.09f), new Vector3(.09f, .06f + i * .02f, -.01f) }, .006f, Shade(FP.Rose, .88f), 4, false); break;
                case "cloth": for (int i = 0; i < 3; i++) FCloth(new Vector3(0f, .03f + i * .045f, 0f), new Vector3(.34f, .045f, .22f), FP.Linen, null, 0f, i * 5f); break;
                case "dyed_cloth": for (int i = 0; i < 3; i++) FCloth(new Vector3(0f, .03f + i * .045f, 0f), new Vector3(.34f, .045f, .22f), i == 0 ? FP.Navy : i == 1 ? FP.Rose : FP.Mustard, i == 1 ? FP.Cream : (Color?)null, 4f, i * 5f); break;
                case "dye": GBottle(GDye, FP.Cork, .22f, .065f); break;
                case "clay": FBlob(new Vector3(0f, .06f, 0f), new Vector3(.13f, .07f, .11f), FP.Clay, 12, 7, .12f); break;
                case "sand": FLathe(Vector3.zero, new[]{ V(0, 0), V(.16f, 0), V(.1f, .05f), V(.03f, .09f), V(0, .1f) }, Hex("E3CD94", .05f), 16); break;
                case "brick": FBox(new Vector3(0f, .04f, 0f), new Vector3(.24f, .08f, .11f), FP.Brick, 0f, 5.5f); FBox(new Vector3(.03f, .12f, .01f), new Vector3(.24f, .08f, .11f), Shade(FP.Brick, 1.08f), 12f, 5.5f); break;
                case "clay_pot": FPot(Vector3.zero, .2f, .1f, FP.Terracotta, FP.Clay); break;
                case "charcoal": for (int i = 0; i < 5; i++) FBlob(new Vector3(Range(fr, -.08f, .08f), .03f + (i / 3) * .04f, Range(fr, -.06f, .06f)), new Vector3(.06f, .035f, .04f), Hex("34302C", .1f), 8, 5, .2f); break;
                case "ore": FBlob(new Vector3(0f, .07f, 0f), new Vector3(.12f, .08f, .1f), FP.StoneDark, 10, 6, .2f);
                    for (int i = 0; i < 6; i++) FBlob(new Vector3(Range(fr, -.08f, .08f), .08f + Range(fr, 0f, .06f), -.08f + Range(fr, 0f, .04f)), Vector3.one * .018f, Hex("B8683A", .3f), 5, 3); break;
                case "iron": FLathe(Vector3.zero, new[]{ V(0, 0), V(.12f, 0), V(.1f, .07f), V(0, .07f) }, FP.Iron, 4, null, Quaternion.Euler(0f, 45f, 0f)); break;
                case "nails":
                    // A handful of iron nails, heads to one side, points to the other, in a little heap.
                    for (int i = 0; i < 6; i++)
                    {
                        var at = new Vector3(Range(fr, -.05f, .05f), .012f + (i / 3) * .016f, (i % 3 - 1) * .035f);
                        FUnder(at, Range(fr, -25f, 25f), () =>
                        {
                            FLying(new Vector3(.01f, 0f, 0f), .17f, .01f, FP.IronDark, 0, 6);
                            FLathe(new Vector3(-.075f, 0f, 0f), new[]{ V(0, 0), V(.024f, 0), V(.024f, .008f), V(0, .012f) }, FP.Iron, 10, null, Quaternion.Euler(0f, 0f, 90f));
                            FLathe(new Vector3(.095f, 0f, 0f), new[]{ V(0, 0), V(.01f, 0), V(0, .025f) }, FP.IronDark, 6, null, Quaternion.Euler(0f, 0f, -90f));
                        });
                    }
                    break;
                case "glass": FBox(new Vector3(0f, .12f, 0f), new Vector3(.22f, .24f, .015f), FP.Glass, 0f, 6f, -8f); FBox(new Vector3(.03f, .1f, .03f), new Vector3(.2f, .2f, .015f), Mix(FP.Glass, FP.Sky, .3f), 20f, 6f, -8f); break;
                case "jar": GJar(Mix(FP.Glass, FP.White, .2f), FP.Brass, false); break;
                case "leather": FCloth(new Vector3(0f, .03f, 0f), new Vector3(.3f, .03f, .24f), FP.Leather); FCloth(new Vector3(.02f, .06f, .02f), new Vector3(.26f, .03f, .2f), Shade(FP.Leather, 1.1f), null, 0f, 12f); break;
                case "strap":
                    // A leather strap coiled on itself, with its brass buckle.
                    {
                        var loop = new List<Vector3>();
                        for (int i = 0; i <= 24; i++) { float a = i * .36f, r = .1f - i * .0022f; loop.Add(new Vector3(Mathf.Cos(a) * r, .015f + i * .002f, Mathf.Sin(a) * r)); }
                        FUnder(Vector3.zero, 0f, () => { for (int i = 0; i < loop.Count - 1; i++) FBox((loop[i] + loop[i + 1]) * .5f, new Vector3(.03f, .012f, (loop[i + 1] - loop[i]).magnitude + .006f), Shade(FP.Leather, i % 2 == 0 ? 1f : .92f), Mathf.Atan2(loop[i + 1].x - loop[i].x, loop[i + 1].z - loop[i].z) * Mathf.Rad2Deg, 5f); });
                        FBox(loop[0] + new Vector3(.02f, .01f, 0f), new Vector3(.05f, .012f, .045f), FP.Brass, 0f, 6f);
                    }
                    break;
                case "felt": for (int i = 0; i < 2; i++) FCloth(new Vector3(0f, .03f + i * .05f, 0f), new Vector3(.26f, .05f, .2f), i == 0 ? FP.Sage : FP.Mustard, null, 0f, i * 8f); break;
                case "wool": for (int i = 0; i < 6; i++) FBlob(new Vector3(Range(fr, -.07f, .07f), .06f + Range(fr, 0f, .05f), Range(fr, -.05f, .05f)), Vector3.one * Range(fr, .05f, .07f), FP.Cream, 8, 6, .15f); break;
                case "wax": FBox(new Vector3(0f, .05f, 0f), new Vector3(.18f, .1f, .12f), Hex("F0D27A", .3f), 0f, 4f); break;
                case "candle": for (int i = 0; i < 3; i++) FCandle(new Vector3((i - 1) * .06f, 0f, (i % 2) * .03f), .14f + i * .02f, .018f); break;
                case "lamp_oil": GBottle(GOil, FP.Cork, .26f, .07f); break;
                case "feather": FCurve(new[]{ new Vector3(0f, 0f, 0f), new Vector3(.02f, .14f, 0f), new Vector3(0f, .28f, 0f) }, .004f, FP.Cream, 4, false);
                    for (int i = 1; i < 9; i++) foreach (float side in new[]{ -1f, 1f }) FRod(new Vector3(.015f * Mathf.Sin(i * .4f), i * .03f, 0f), new Vector3(side * .04f * Mathf.Sin(i / 9f * Mathf.PI) + .01f, i * .03f + .025f, 0f), .006f, i < 3 ? FP.Straw : FP.White, 4); break;
                case "bowl": GBowl(Shade(FP.Oak, .8f), FP.Oak, .12f); break;
                case "carving": FBlob(new Vector3(0f, .08f, 0f), new Vector3(.08f, .06f, .05f), FP.Pine, 10, 6, .04f); FBlob(new Vector3(.07f, .13f, 0f), new Vector3(.035f, .035f, .035f), FP.Pine, 8, 5);
                    FLathe(new Vector3(.1f, .13f, 0f), new[]{ V(0, 0), V(.015f, 0), V(0, .03f) }, FP.OakDark, 6, null, Quaternion.Euler(0f, 0f, -90f)); FBox(new Vector3(0f, .015f, 0f), new Vector3(.18f, .03f, .1f), FP.OakDark, 0f, 5f); break;
                case "pressed_flowers": FBox(new Vector3(0f, .12f, 0f), new Vector3(.2f, .24f, .02f), FP.Oak, 0f, 6f, -12f); FBox(new Vector3(0f, .12f, -.012f), new Vector3(.16f, .2f, .005f), FP.Paper, 0f, 6f, -12f);
                    for (int i = 0; i < 4; i++) FBlob(new Vector3(Range(fr, -.05f, .05f), .08f + i * .03f, -.02f - i * .005f), new Vector3(.02f, .02f, .004f), i % 2 == 0 ? FP.Lilac : FP.Blossom, 6, 3); break;
                case "produce_crate": FChest(.36f, .16f, .26f, FP.Pine, FP.Pine, FP.Twine); FProduce(new Vector3(0f, .17f, 0f), .3f, .2f, FP.Orange, FP.Red, 8); break;
                // ---- Produce
                case "egg": for (int i = 0; i < 3; i++) FLathe(new Vector3((i - 1) * .07f, 0f, (i % 2) * .04f), new[]{ V(0, 0), V(.03f, .005f), V(.04f, .035f), V(.03f, .075f), V(0, .09f) }, i == 1 ? Hex("E8D8C0", .15f) : Hex("D8B890", .15f), 12); break;
                case "honeycomb": FBox(new Vector3(0f, .03f, 0f), new Vector3(.24f, .05f, .18f), FP.Honey, 0f, 5f);
                    for (int x = 0; x < 4; x++) for (int z = 0; z < 3; z++) FLathe(new Vector3(-.08f + x * .05f + (z % 2) * .025f, .055f, -.05f + z * .045f), new[]{ V(.02f, 0), V(.02f, .005f), V(0, .005f) }, Hex("F0C04A", .5f), 6); break;
                case "honey": GJar(FP.Honey, FP.Cloth); FCloth(new Vector3(0f, .22f, 0f), new Vector3(.2f, .02f, .2f), FP.Cloth, FP.Cream, 3f); break;
                case "mushroom": for (int i = 0; i < 3; i++) { var at = new Vector3((i - 1) * .07f, 0f, (i % 2) * .04f); FCyl(at, .06f, .02f, FP.Cream, 8); FLathe(at + Vector3.up * .05f, new[]{ V(0, 0), V(.05f, 0), V(.045f, .03f), V(0, .045f) }, i == 1 ? Hex("C0703A", .1f) : Hex("A8784A", .1f), 12); } break;
                case "apple": FBlob(new Vector3(0f, .07f, 0f), new Vector3(.075f, .07f, .075f), Hex("C83A2A", .3f), 12, 8, .02f); FRod(new Vector3(0f, .13f, 0f), new Vector3(.01f, .17f, 0f), .006f, FP.Bark, 4);
                    FBlob(new Vector3(.03f, .16f, 0f), new Vector3(.03f, .008f, .015f), FP.Leaf, 6, 3); break;
                case "flour": FBasket(Vector3.zero, .1f, .02f, FP.Linen); FBlob(new Vector3(0f, .1f, 0f), new Vector3(.12f, .12f, .1f), FP.Linen, 12, 8, .05f);
                    FBlob(new Vector3(0f, .21f, 0f), new Vector3(.05f, .03f, .05f), FP.Linen, 8, 4); FLathe(new Vector3(0f, .19f, 0f), new[]{ V(.05f, 0), V(.052f, .015f) }, FP.Twine, 10); break;
                case "butter": FBox(new Vector3(0f, .04f, 0f), new Vector3(.16f, .08f, .1f), Hex("F2DC7A", .2f), 0f, 5f); FBox(new Vector3(0f, .015f, 0f), new Vector3(.22f, .02f, .14f), FP.Paper, 0f, 6f); break;
                case "milk": GBottle(GMilk, FP.Sky, .28f, .07f); break;
                // ---- Meals
                case "bread": FBlob(new Vector3(0f, .07f, 0f), new Vector3(.16f, .08f, .1f), GCrust, 12, 7, .02f);
                    for (int i = 0; i < 3; i++) FBox(new Vector3((i - 1) * .07f, .14f, 0f), new Vector3(.015f, .01f, .12f), Shade(GCrust, 1.2f), 20f, 5f); break;
                case "cheese": FCyl(Vector3.zero, .1f, .14f, Hex("F0C85A", .15f), 20); FLathe(new Vector3(0f, .1f, 0f), new[]{ V(.14f, 0), V(.14f, .006f), V(0, .006f) }, Hex("E8B84A", .15f), 20); break;
                case "jam": GJar(GJam, FP.Cloth); break;
                case "pickles": GJar(GPickle, FP.Brass); break;
                case "preserves": GJar(GPreserve, FP.Brass); break;
                case "sauerkraut": GJar(GKraut, FP.Moss); break;
                case "kimchi": GJar(GKimchi, FP.Clay); break;
                case "dried_herbs": FBundle(new Vector3(0f, .28f, 0f), .22f, FP.Sage); FCurve(new[]{ new Vector3(-.04f, .28f, 0f), new Vector3(0f, .3f, 0f), new Vector3(.04f, .28f, 0f) }, .006f, FP.Twine, 4); break;
                case "dried_fruit": GBowl(GBerry, FP.Oak, .12f, () => { for (int i = 0; i < 6; i++) FBlob(new Vector3(Range(fr, -.07f, .07f), .07f, Range(fr, -.07f, .07f)), new Vector3(.03f, .012f, .03f), i % 2 == 0 ? GBerry : FP.Orange, 6, 3); }); break;
                case "dried_mushrooms": FCurve(new[]{ new Vector3(-.15f, .2f, 0f), new Vector3(0f, .14f, 0f), new Vector3(.15f, .2f, 0f) }, .005f, FP.Twine, 4, false);
                    for (int i = 0; i < 5; i++) { float t = (i + .5f) / 5f; var at = new Vector3(-.13f + t * .26f, .2f - Mathf.Sin(t * Mathf.PI) * .06f - .03f, 0f); FBlob(at, new Vector3(.025f, .018f, .01f), Hex("8A6040", .1f), 6, 4); } break;
                case "smoked_fish": GPlate(() => GFishShape(new Vector3(0f, .04f, 0f), .26f, Hex("A0602E", .2f), Hex("C8904A", .2f), 20f)); break;
                case "grilled_fish": GPlate(() => { GFishShape(new Vector3(0f, .04f, 0f), .26f, GFish, Hex("E0D8C0", .2f), 20f); for (int i = 0; i < 3; i++) FBox(new Vector3((i - 1) * .05f, .07f, 0f), new Vector3(.01f, .004f, .05f), GGrill, 20f, 6f); FBlob(new Vector3(.1f, .04f, .08f), new Vector3(.03f, .01f, .02f), FP.Leaf, 6, 3); }); break;
                case "baked_potato": GPlate(() => { FBlob(new Vector3(0f, .06f, 0f), new Vector3(.11f, .06f, .07f), Hex("A87A4A", .1f), 10, 6, .06f); FBlob(new Vector3(0f, .11f, 0f), new Vector3(.05f, .015f, .03f), Hex("F2DC7A", .3f), 8, 4); }); break;
                case "popcorn": GBowl(FP.Cream, FP.Red, .12f, () => { for (int i = 0; i < 14; i++) FBlob(new Vector3(Range(fr, -.08f, .08f), .07f + Range(fr, 0f, .05f), Range(fr, -.08f, .08f)), Vector3.one * .02f, FP.Cream, 6, 4, .2f); }); break;
                case "roast_vegetables": GPlate(() => { for (int i = 0; i < 7; i++) FBlob(new Vector3(Range(fr, -.1f, .1f), .045f, Range(fr, -.08f, .08f)), new Vector3(.035f, .025f, .03f), i % 3 == 0 ? FP.Orange : i % 3 == 1 ? Hex("C8A060", .1f) : Hex("8A3050", .1f), 8, 4, .1f); }); break;
                case "soup": GBowl(GSoup, FP.CreamPaint, .13f, () => FBlob(new Vector3(.03f, .065f, 0f), new Vector3(.02f, .006f, .02f), FP.Leaf, 6, 3)); break;
                case "stew": GBowl(GStew, FP.Clay, .13f, () => { for (int i = 0; i < 5; i++) FBlob(new Vector3(Range(fr, -.06f, .06f), .065f, Range(fr, -.06f, .06f)), Vector3.one * .02f, i % 2 == 0 ? FP.Orange : Hex("C8B070", .1f), 6, 4); }); break;
                case "pie": FLathe(Vector3.zero, new[]{ V(0, 0), V(.14f, 0), V(.16f, .05f), V(.15f, .06f), V(0, .055f) }, GCrust, 20);
                    for (int i = -2; i <= 2; i++) { FBox(new Vector3(i * .05f, .065f, 0f), new Vector3(.018f, .01f, .26f - Mathf.Abs(i) * .04f), Shade(GCrust, 1.12f), 0f, 5f); FBox(new Vector3(0f, .07f, i * .05f), new Vector3(.26f - Mathf.Abs(i) * .04f, .01f, .018f), Shade(GCrust, 1.12f), 0f, 5f); } break;
                case "salad": GBowl(FP.LeafLight, FP.CreamPaint, .13f, () => { for (int i = 0; i < 8; i++) FBlob(new Vector3(Range(fr, -.07f, .07f), .07f, Range(fr, -.07f, .07f)), new Vector3(.03f, .012f, .025f), i % 4 == 0 ? FP.Scarlet : FP.Leaf, 6, 3, .2f); }); break;
                case "sushi": GPlate(() => { for (int i = 0; i < 3; i++) { var at = new Vector3((i - 1) * .07f, .02f, 0f); FCyl(at, .04f, .03f, Hex("2E3A2A", .2f), 12); FCyl(at + Vector3.up * .038f, .006f, .024f, FP.White, 12); FBlob(at + Vector3.up * .046f, new Vector3(.014f, .006f, .014f), FP.Orange, 6, 3); } }); break;
                case "sandwich": GPlate(() => { FBox(new Vector3(0f, .035f, 0f), new Vector3(.18f, .025f, .14f), GCrust, 0f, 4f); FBox(new Vector3(0f, .055f, 0f), new Vector3(.19f, .015f, .15f), FP.Leaf, 0f, 3f);
                    FBox(new Vector3(0f, .07f, 0f), new Vector3(.17f, .015f, .13f), Hex("F0C85A", .15f), 0f, 5f); FBox(new Vector3(0f, .09f, 0f), new Vector3(.18f, .025f, .14f), GCrust, 0f, 4f); }); break;
                case "omelette": GPlate(() => { FBlob(new Vector3(0f, .035f, 0f), new Vector3(.12f, .02f, .07f), Hex("F2D05A", .15f), 12, 6, .03f); for (int i = 0; i < 3; i++) FBlob(new Vector3((i - 1) * .04f, .055f, 0f), new Vector3(.012f, .004f, .012f), FP.Leaf, 5, 3); }); break;
                case "pancakes": GPlate(() => { for (int i = 0; i < 4; i++) FCyl(new Vector3(0f, .02f + i * .022f, 0f), .02f, .1f, GCrust, 18); FBlob(new Vector3(0f, .11f, 0f), new Vector3(.03f, .012f, .03f), Hex("F2DC7A", .3f), 8, 4); }); break;
                case "porridge": GBowl(GCream, FP.CreamPaint, .13f, () => { for (int i = 0; i < 4; i++) FBlob(new Vector3(Range(fr, -.05f, .05f), .066f, Range(fr, -.05f, .05f)), Vector3.one * .012f, GBerry, 6, 3); }); break;
                case "fish_pie": FLathe(Vector3.zero, new[]{ V(0, 0), V(.14f, 0), V(.16f, .05f), V(.15f, .06f), V(.08f, .08f), V(0, .085f) }, GCrust, 20); GFishShape(new Vector3(0f, .085f, 0f), .12f, GFish, GFish, 30f); break;
                case "skewers": GPlate(() => { foreach (float z in new[]{ -.03f, .04f }) { FLying(new Vector3(0f, .045f, z), .3f, .004f, FP.Pine, 0, 4); for (int i = 0; i < 5; i++) FBox(new Vector3(-.1f + i * .05f, .045f, z), new Vector3(.03f, .03f, .03f), i % 3 == 0 ? FP.Red : i % 3 == 1 ? FP.Leaf : Hex("E0C070", .1f), 0f, 4f); } }); break;
                case "feast": GPlate(() => { FBlob(new Vector3(0f, .07f, 0f), new Vector3(.1f, .06f, .08f), GGrill, 10, 6, .03f); FBlob(new Vector3(-.12f, .04f, .06f), new Vector3(.04f, .03f, .04f), FP.Orange, 8, 4); FBlob(new Vector3(.12f, .04f, -.05f), new Vector3(.04f, .03f, .04f), FP.Red, 8, 4);
                    FBlob(new Vector3(.1f, .04f, .09f), new Vector3(.05f, .025f, .03f), GCrust, 8, 4); for (int i = 0; i < 4; i++) FBlob(new Vector3(-.1f + i * .06f, .03f, -.12f), new Vector3(.02f, .015f, .02f), FP.Leaf, 6, 3); }, .26f); break;
                // ---- Drinks
                case "tea": FLathe(Vector3.zero, new[]{ V(0, 0), V(.035f, 0), V(.05f, .02f), V(.06f, .07f), V(.056f, .075f), V(0, .06f) }, FP.CreamPaint, 16);
                    FCyl(new Vector3(0f, .06f, 0f), .008f, .054f, Hex("A8683A", .3f), 16); FCurve(new[]{ new Vector3(.055f, .06f, 0f), new Vector3(.085f, .045f, 0f), new Vector3(.055f, .025f, 0f) }, .007f, FP.CreamPaint, 5, false);
                    FLathe(new Vector3(0f, -.005f, 0f), new[]{ V(0, 0), V(.09f, 0), V(.09f, .008f), V(0, .006f) }, FP.CreamPaint, 18); break;
                case "tonic": GBottle(GTonic, FP.Cork, .24f, .06f); break;
                // The apothecary's potions: a little red bottle and a big round flask (Monster's bites).
                case "potion_small": GBottle(Hex("D8344A", .45f), FP.Cork, .2f, .055f); break;
                case "potion_big": FLathe(Vector3.zero, new[]{ V(0, 0), V(.06f, 0), V(.1f, .05f), V(.1f, .12f), V(.05f, .19f), V(.03f, .22f), V(.034f, .27f), V(0, .27f) }, Hex("C42A40", .5f), 18,
                        (t, a) => t > .75f ? Mix(FP.Glass, Hex("C42A40", .5f), .3f) : Hex("C42A40", .5f));
                    FCyl(new Vector3(0f, .27f, 0f), .03f, .028f, FP.Cork, 8); break;
                // What the woods' creatures leave: a jar of slime, a bone, a bat's wing.
                case "slime_gel": GJar(Hex("7BD06A", .6f), FP.Cork, false, .14f, .07f); break;
                case "bone":
                    FBox(new Vector3(0f, .03f, 0f), new Vector3(.24f, .036f, .036f), Hex("EEE6D2", .1f), 0f, 8f);
                    foreach (float x in new[]{ -.13f, .13f }) foreach (float z in new[]{ -.025f, .025f }) FBlob(new Vector3(x, .03f, z), Vector3.one * .032f, Hex("EEE6D2", .1f));
                    break;
                case "bat_wing":
                    for (int i = 0; i < 4; i++) FPlank(new Vector3(-.06f + i * .05f, .01f, (i - 1.5f) * .02f), new Vector3(.06f, .01f, .18f - i * .03f), Hex("3A2E3E", .1f), -20f + i * 14f);
                    break;
                // What the bow and the crossbow shoot: a sheaf of arrows (iron heads, red flights), a few short bolts.
                case "arrow":
                    for (int i = 0; i < 3; i++)
                    {
                        float z = (i - 1) * .036f, y = .014f + (i == 1 ? .008f : 0f);
                        FBox(new Vector3(-.01f, y, z), new Vector3(.3f, .011f, .011f), Hex("B88A58", .1f), 0f, 8f);
                        FBox(new Vector3(.155f, y, z), new Vector3(.034f, .014f, .03f), Hex("A9AEB6", .45f), 0f, 2f);
                        FPlank(new Vector3(-.135f, y + .004f, z), new Vector3(.06f, .004f, .03f), Hex("C0393B", .1f));
                    }
                    break;
                case "bolt":
                    for (int i = 0; i < 3; i++)
                    {
                        float z = (i - 1) * .04f, y = .016f + (i == 1 ? .01f : 0f);
                        FBox(new Vector3(-.01f, y, z), new Vector3(.2f, .016f, .016f), Hex("6E4A2C", .1f), 0f, 8f);
                        FBox(new Vector3(.105f, y, z), new Vector3(.03f, .02f, .028f), Hex("8D939C", .45f), 0f, 2f);
                        FPlank(new Vector3(-.09f, y + .005f, z), new Vector3(.04f, .004f, .026f), Hex("E8DCC0", .1f));
                    }
                    break;
                default: FChest(.3f, .2f, .2f, FP.Pine, FP.Pine, FP.Twine); break;
            }
        }
    }
}
