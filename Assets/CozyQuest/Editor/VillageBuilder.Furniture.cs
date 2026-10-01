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
    // The 200 furnishings of the homestead catalogue (Furnishings.cs), each modelled on its own with Sculpt in the
    // village's storybook style: soft-edged planks a shade apart, turned legs, casks, masonry, cloth, lamps with warm
    // glass, plants. One vertex-coloured mesh each, fitted to its footprint (0.88 m a square), front to -z, standing on
    // the ground at y 0; and a picture of each rendered from that model. Baked into Furniture/Furniture catalogue.asset.
    public static partial class VillageBuilder
    {
        const string FurnitureFolder = Root + "/Furniture", FurnitureIconFolder = Root + "/Textures/Icons/Furniture";
        const string FurnitureCatalogPath = FurnitureFolder + "/Furniture catalogue.asset";
        /// <summary>Bump when a design changes: every rebuild path bakes the catalogue again when the saved one is older.</summary>
        const int FurnitureDesigns = 8;
        // Walked through, under or over: their colliders only find them for picking up.
        static readonly HashSet<string> OpenFurniture = new HashSet<string>{ "garden_arch", "pergola", "porch_deck", "wooden_path", "stone_path", "footbridge_kit",
            "cloth_rug", "stone_steps", "water_channel", "garden_pavilion", "workshop_pavilion", "stable_shelter", "rain_canopy", "sun_awning", "clothesline",
            "wall_tapestry", "wall_banner", "hanging_basket", "hanging_lantern", "candle_chandelier", "wind_chime", "paper_lamp" };

        [MenuItem("CozyQuest/Rebuild furniture catalogue")]
        public static void RebuildFurnitureMenu()
        {
            LoadPalette();
            BuildFurnitureCatalog(true);
            var hud = Object.FindAnyObjectByType<VillageHud>(); var player = Object.FindAnyObjectByType<VillagePlayer>();
            if (hud && player) InstallFurniture(player, hud);
            AssetDatabase.SaveAssets();
        }
        /// <summary>The catalogue on the placed-furniture layer and the bag's icons, and the CRAFT page with its category tabs.</summary>
        static void InstallFurniture(VillagePlayer player, VillageHud hud)
        {
            if (!parent || !player || !hud) return;
            FurnitureCatalog catalog = BuildFurnitureCatalog(false);
            var world = parent.GetComponent<FurnitureWorld>() ?? parent.gameObject.AddComponent<FurnitureWorld>();
            world.catalog = catalog; EditorUtility.SetDirty(world);
            FurniturePlacement.Ensure(player);
            if (!player.GetComponent<PlayerBuffs>()) player.gameObject.AddComponent<PlayerBuffs>();
            var icons = AssetDatabase.LoadAssetAtPath<ItemIcons>(ItemIconsPath);
            if (icons) { icons.furniture = catalog; EditorUtility.SetDirty(icons); }
            BuildCraftTab(hud, player);
            BuildFurnitureWindow(hud, player);
        }

        static FurnitureCatalog BuildFurnitureCatalog(bool force)
        {
            if (!palette.ContainsKey(CraftMat)) CraftMaterials();
            Directory.CreateDirectory(FurnitureFolder); Directory.CreateDirectory(FurnitureIconFolder);
            var catalog = AssetDatabase.LoadAssetAtPath<FurnitureCatalog>(FurnitureCatalogPath);
            if (!catalog) { catalog = ScriptableObject.CreateInstance<FurnitureCatalog>(); AssetDatabase.CreateAsset(catalog, FurnitureCatalogPath); }
            catalog.material = palette[CraftMat];
            if (palette.ContainsKey(FoliageMat)) catalog.leaves = palette[FoliageMat];
            var build = Object.FindAnyObjectByType<BuildTool>();
            if (build) { catalog.ghostGood = build.ghostGood; catalog.ghostBad = build.ghostBad; }
            bool current = catalog.version == FurnitureDesigns && catalog.entries.Length == Furnishings.All.Count
                && Array.TrueForAll(catalog.entries, e => e != null && e.mesh && e.icon);
            if (current && !force) { EditorUtility.SetDirty(catalog); return catalog; }

            var kept = new Dictionary<string, Mesh>();
            foreach (Object sub in AssetDatabase.LoadAllAssetRepresentationsAtPath(FurnitureCatalogPath)) if (sub is Mesh mesh) kept[mesh.name] = mesh;
            var entries = new List<FurnitureCatalog.Entry>();
            Mesh Keep(Mesh built, string name)
            {
                built.name = name;
                if (kept.TryGetValue(name, out Mesh saved)) { Refill(saved, built); Object.DestroyImmediate(built); EditorUtility.SetDirty(saved); kept.Remove(name); return saved; }
                AssetDatabase.AddObjectToAsset(built, catalog);
                return built;
            }
            foreach (FurnitureDefinition definition in Furnishings.All)
            {
                fGlows.Clear();
                Mesh mesh = Keep(FurnitureModel(definition), "Furniture " + definition.id);
                Vector3 glow = Vector3.zero;
                foreach (Vector3 at in fGlows) glow += at / fGlows.Count;
                // The other look: put out, bare soil, or open.
                FurnitureUse use = FurnitureUses.For(definition.id);
                Mesh alt = null;
                if (use.light || use.Burns) { fUnlit = true; alt = Keep(FurnitureModel(definition), "Furniture " + definition.id + " unlit"); fUnlit = false; }
                else if (use.Planter) { fBare = true; alt = Keep(FurnitureModel(definition), "Furniture " + definition.id + " bare"); fBare = false; }
                else if (use.special == Special.Gate) { fOpen = true; alt = Keep(FurnitureModel(definition), "Furniture " + definition.id + " open"); fOpen = false; }
                entries.Add(new FurnitureCatalog.Entry { id = definition.id, mesh = mesh, alt = alt, glow = glow, open = OpenFurniture.Contains(definition.id) });
            }
            foreach (Mesh stale in kept.Values) Object.DestroyImmediate(stale, true);
            catalog.entries = entries.ToArray();
            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssets();
            BakeFurnitureIcons(catalog);
            // The props kit's own furniture where it has the thing (VillageBuilder.CraftKit.cs).
            KitFurniture(catalog);
            catalog.version = FurnitureDesigns;
            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssets();
            Debug.Log("CozyQuest: furniture catalogue baked (" + catalog.entries.Length + " designs).");
            return catalog;
        }

        // A three-quarter view from a little above, each piece filling its picture.
        static void BakeFurnitureIcons(FurnitureCatalog catalog)
        {
            Vector3 look = new Vector3(.6f * Mathf.Cos(25f * Mathf.Deg2Rad), -Mathf.Sin(25f * Mathf.Deg2Rad), .8f * Mathf.Cos(25f * Mathf.Deg2Rad));
            Quaternion view = Quaternion.LookRotation(look, Vector3.up);
            var camera = new GameObject("Furniture icon camera") { hideFlags = HideFlags.HideAndDontSave }.AddComponent<Camera>();
            camera.orthographic = true; camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = Color.clear;
            camera.allowHDR = false; camera.allowMSAA = false; camera.nearClipPlane = .01f; camera.farClipPlane = 30f;
            var data = camera.gameObject.AddComponent<UniversalAdditionalCameraData>(); data.renderPostProcessing = false; data.renderShadows = false;
            camera.transform.rotation = view;
            Quaternion pose = Quaternion.AngleAxis(-18f, Vector3.right) * Quaternion.AngleAxis(32f, Vector3.up);
            foreach (FurnitureCatalog.Entry entry in catalog.entries)
            {
                var model = new GameObject(entry.id + " icon") { hideFlags = HideFlags.HideAndDontSave };
                model.transform.SetPositionAndRotation(IconStudio, view * pose);
                model.AddComponent<MeshFilter>().sharedMesh = entry.mesh;
                var renderer = model.AddComponent<MeshRenderer>(); renderer.sharedMaterial = catalog.material; renderer.shadowCastingMode = ShadowCastingMode.Off;
                Frame(camera, model.transform);
                string path = FurnitureIconFolder + "/" + entry.id + ".png";
                SaveIcon(camera, path, 128, true);
                entry.icon = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                Object.DestroyImmediate(model);
            }
            Object.DestroyImmediate(camera.gameObject);
        }

        // ---- The palette: woods, stones, metals, cloths and greens, in the Cozy Crafted look (our own; Documentation/
        // ART_DIRECTION.md). The shared families come from ArtPalette, the village's own palette, so the furnishings sit with
        // the buildings; the rest are the furniture's own accents: paints, cloths, glass and produce. Matt, as the rules ask.
        static class FP
        {
            public static readonly Color Oak = ArtPalette.Oak.Gloss(.08f), OakDark = ArtPalette.OakDark.Gloss(.07f), Pine = ArtPalette.Pine.Gloss(.07f), Walnut = ArtPalette.Walnut.Gloss(.08f),
                Birch = Hex("E0CDA8", .07f), Cherry = Hex("9A4F35", .1f), Drift = ArtPalette.Weathered.Gloss(.06f), Bark = ArtPalette.Bark.Gloss(.05f),
                Blue = Hex("5C85A6", .16f), Green = Hex("6F9A5A", .16f), Red = Hex("B0513E", .16f), CreamPaint = Hex("EDE2C4", .14f), Yellow = Hex("E0B64E", .16f), Teal = Hex("4C8C88", .16f),
                Stone = ArtPalette.StoneCool.Gloss(.06f), StoneDark = ArtPalette.StoneDark.Gloss(.05f), StoneWarm = ArtPalette.StoneWarm.Gloss(.06f), Brick = Hex("A85A40", .05f), Clay = ArtPalette.Clay.Gloss(.08f),
                Terracotta = Hex("C8704A", .08f), Slate = ArtPalette.Slate.Gloss(.15f), Mortar = ArtPalette.Mortar.Gloss(.04f),
                Iron = ArtPalette.Iron.Gloss(.35f), IronDark = ArtPalette.IronDark.Gloss(.3f), Brass = ArtPalette.Brass.Gloss(.45f), Copper = Hex("B8713F", .4f), Steel = Hex("9AA4AC", .4f),
                Cloth = Hex("B5503F", .04f), Rose = Hex("D98C8C", .04f), Navy = Hex("4E78A8", .04f), Sky = Hex("8FB5D9", .04f), Moss = Hex("5F9150", .04f), Sage = Hex("9DB48A", .04f),
                Cream = Hex("EFE4C8", .04f), Linen = Hex("DDD2B6", .03f), Mustard = Hex("D9A441", .05f), Plum = Hex("7E5A8C", .05f), Leather = Hex("8A4E2E", .2f),
                Leaf = Hex("5E9A3E", .1f), LeafLight = Hex("8FC45A", .1f), LeafDark = Hex("3F6E32", .1f), Straw = ArtPalette.Thatch.Gloss(.06f), Hay = Hex("C8A85A", .05f),
                Soil = ArtPalette.Soil.Gloss(.04f), Mossy = Hex("6E8F45", .04f), Water = Hex("5BA7C2", .7f), Glass = Hex("BCE0E6", .85f),
                Candle = Hex("F2E8CF", .3f), Honey = Hex("E9A93A", .5f), Paper = Hex("F1E6CC", .05f),
                Ink = Hex("3A3530"), Pink = ArtPalette.Campion.Gloss(.1f), White = ArtPalette.Daisy.Gloss(.1f), Blossom = ArtPalette.Buttercup.Gloss(.1f), Lilac = Hex("B89BD8", .1f),
                Orange = Hex("F29A4A", .1f), Scarlet = Hex("D9483B", .1f), Gold = Hex("E3B64C", .45f), Snow = Hex("E8EEF2", .3f),
                Cork = Hex("B98E5A", .05f), Hide = Hex("C49A6C", .08f), Twine = Hex("C8A870", .04f);
            // Fire and lamplight, and how they look put out (the unlit bake of anything that burns or glows).
            static readonly Color flame = Hex("FF9E3D", .3f), flameCore = Hex("FFE08A", .4f), ember = Hex("E2552F", .2f), glow = Hex("FFD27A", .6f),
                ash = Hex("5E5750", .04f), charcoal = Hex("3E3A36", .04f), dark = Hex("8E949A", .7f);
            public static Color Flame => fUnlit ? ash : flame;
            public static Color FlameCore => fUnlit ? ash : flameCore;
            public static Color Ember => fUnlit ? charcoal : ember;
            public static Color Glow => fUnlit ? dark : glow;
        }

        // ---- The modelling vocabulary. Everything goes through fx, placed by fRoot (the piece's own frame).
        // A piece is baked twice when it has another look: put out (fUnlit), its planter bare for the crop that grows
        // there (fBare), or its gate swung open (fOpen). Parts left out are still built, into nothing, so the random
        // choices after them come out the same and the two looks match.
        static bool fUnlit, fBare, fOpen;
        static readonly System.Collections.Generic.List<Vector3> fGlows = new System.Collections.Generic.List<Vector3>();
        static void FSkip(Action draw) { Sculpt keep = fx; fx = new Sculpt(); draw(); fx = keep; }
        /// <summary>Plants that grow in a planter: left out of its bare look, where the crop sown there is drawn instead.</summary>
        static void FPlants(Action draw) { if (fBare) FSkip(draw); else draw(); }
        static void FGlowAt(Vector3 at) => fGlows.Add(fRoot.MultiplyPoint3x4(at));
        static Sculpt fx;
        static System.Random fr;
        static Matrix4x4 fRoot = Matrix4x4.identity;
        // One colour for a part; its KayKit shading (light at the top, darker below) comes from Grade.
        static Func<Vector3, Color> Lit(Color c) => d => c;
        /// <summary>How the KayKit pieces are shaded: soft over gentle turns, crisp at corners (Sculpt.crease).</summary>
        const float FurnitureCrease = 50f;
        // At most this many sides round anything turned: chunky, like the pack's.
        static int Sides(int sides) => Mathf.Min(sides, 8);
        static void FAt(Vector3 at, Quaternion turn) => fx.place = fRoot * Matrix4x4.TRS(at, turn, Vector3.one);
        /// <summary>A box. `round` under 4 is a soft pillow (a cushion, a stone); from 4 up a box with its edges cut off
        /// at 45 degrees as the KayKit pieces are, less the squarer it is (6 is a crisp plank).</summary>
        static void FBox(Vector3 c, Vector3 size, Color col, float yaw = 0f, float round = 4.5f, float pitch = 0f, float roll = 0f)
        {
            FAt(c, Quaternion.Euler(pitch, yaw, roll));
            int from = fx.VertexCount;
            if (round < 4f) fx.Pillow(Vector3.zero, size * .5f, round, 8, 5, Lit(col));
            else
            {
                float least = Mathf.Min(size.x, Mathf.Min(size.y, size.z)) * .5f;
                fx.Chamfer(size * .5f, Mathf.Min(least * Mathf.Lerp(.4f, .18f, Mathf.InverseLerp(4f, 6f, round)), .035f), col);
            }
            fx.Grade(from);
        }
        /// <summary>A plank: a crisper box, each one a shade apart like real boards.</summary>
        static void FPlank(Vector3 c, Vector3 size, Color col, float yaw = 0f, float pitch = 0f, float roll = 0f)
            => FBox(c, size, Shade(col, Range(fr, .9f, 1.07f)), yaw, 6f, pitch, roll);
        static void FLathe(Vector3 bottom, Vector2[] profile, Color col, int sides = 14, Func<float, float, Color> paint = null, Quaternion? turn = null)
        {
            FAt(bottom, turn ?? Quaternion.identity);
            int from = fx.VertexCount;
            fx.Lathe(profile, Sides(sides), paint ?? ((t, a) => col));
            fx.Grade(from);
        }
        static void FCyl(Vector3 bottom, float h, float r, Color col, int sides = 12, float top = 1f)
            => FLathe(bottom, new[]{ V(0, 0), V(r, 0), V(r * top, h), V(0, h) }, col, sides);
        /// <summary>A cylinder lying along x (axis 0) or z (axis 2), centred on c.</summary>
        static void FLying(Vector3 c, float length, float r, Color col, int axis = 0, int sides = 10)
        {
            FAt(c, axis == 0 ? Quaternion.Euler(0f, 0f, 90f) : Quaternion.Euler(90f, 0f, 0f));
            int from = fx.VertexCount;
            fx.Lathe(new[]{ V(0, -length * .5f), V(r, -length * .5f), V(r, length * .5f), V(0, length * .5f) }, Sides(sides), (t, a) => col);
            fx.Grade(from);
        }
        static void FBlob(Vector3 c, Vector3 r, Color col, int segments = 10, int rings = 6, float dent = .06f)
        {
            FAt(Vector3.zero, Quaternion.identity);
            int from = fx.VertexCount;
            fx.Blob(c, r, Mathf.Min(segments, 8), Mathf.Min(rings, 5), fr, Lit(col), dent);
            fx.Grade(from);
        }
        static void FRod(Vector3 a, Vector3 b, float r, Color col, int sides = 6)
        {
            FAt(Vector3.zero, Quaternion.identity);
            int from = fx.VertexCount;
            fx.Tube(new[]{ a, b }, t => r, sides, t => col);
            fx.Grade(from);
        }
        static void FCurve(Vector3[] points, float r, Color col, int sides = 6, bool caps = true)
        {
            FAt(Vector3.zero, Quaternion.identity);
            int from = fx.VertexCount;
            fx.Tube(points, t => r, sides, t => col, caps);
            fx.Grade(from);
        }
        /// <summary>A turned leg: foot, bead, swell, neck, collar.</summary>
        static void FLeg(Vector3 bottom, float h, float r, Color col)
            => FLathe(bottom, new[]{ V(0, 0), V(r * .8f, 0), V(r, h * .08f), V(r * .7f, h * .2f), V(r * 1.12f, h * .38f), V(r * .72f, h * .58f), V(r * .88f, h * .88f), V(r * 1.05f, h), V(0, h) }, col, 8);
        /// <summary>Four legs at the corners of a w by d frame, turned or square.</summary>
        static void FLegs(float w, float d, float h, float r, Color col, bool turned = false, float inset = .06f)
        {
            foreach (float x in new[]{ -1f, 1f }) foreach (float z in new[]{ -1f, 1f })
            {
                var at = new Vector3(x * (w * .5f - inset), 0f, z * (d * .5f - inset));
                if (turned) FLeg(at, h, r, col); else FPlank(at + Vector3.up * h * .5f, new Vector3(r * 2f, h, r * 2f), col);
            }
        }
        /// <summary>A flame: glowing embers at its foot, a pointed tongue that is yellow at the heart and orange to red
        /// at the tip, and two smaller tongues leaning out from it.</summary>
        static void FFlame(Vector3 bottom, float size)
        {
            FGlowAt(bottom + Vector3.up * size * .5f);
            FBlob(bottom + Vector3.up * size * .06f, new Vector3(size * .5f, size * .1f, size * .5f), FP.Ember, 8, 4);
            if (fUnlit) { FSkip(() => FTongues(bottom, size)); return; }
            FTongues(bottom, size);
        }
        static void FTongues(Vector3 bottom, float size)
        {
            Func<float, float, Color> heat = (t, a) => t < .35f ? FP.FlameCore : t < .7f ? Mix(FP.FlameCore, FP.Flame, (t - .35f) / .35f) : Mix(FP.Flame, FP.Ember, (t - .7f) / .3f);
            FLathe(bottom + Vector3.up * size * .04f, new[]{ V(0, 0), V(size * .26f, size * .08f), V(size * .3f, size * .26f), V(size * .2f, size * .56f), V(size * .07f, size * .84f), V(0, size) }, FP.Flame, 10, heat);
            foreach (float turn in new[]{ 35f, -145f })
                FLathe(bottom + Quaternion.Euler(0f, turn, 0f) * new Vector3(size * .2f, size * .04f, 0f), new[]{ V(0, 0), V(size * .13f, size * .06f), V(size * .12f, size * .24f), V(size * .04f, size * .46f), V(0, size * .56f) },
                    FP.Flame, 8, heat, Quaternion.Euler(0f, turn, 0f) * Quaternion.Euler(0f, 0f, -18f));
        }
        /// <summary>A leafy mound of a few lobes.</summary>
        static void FLeaves(Vector3 c, float r, Color dark, Color light, int lobes = 5)
        {
            if (fBare) { fBare = false; FSkip(() => FLeaves(c, r, dark, light, lobes)); fBare = true; return; }
            for (int i = 0; i < lobes; i++)
            {
                float a = i * 2.4f, spread = i == 0 ? 0f : r * .55f;
                var at = c + new Vector3(Mathf.Cos(a) * spread, (i == 0 ? r * .25f : Range(fr, -.1f, .2f) * r), Mathf.Sin(a) * spread);
                FBlob(at, Vector3.one * r * Range(fr, .55f, .75f), Mix(dark, light, Range(fr, .2f, .9f)), 8, 5, .12f);
            }
        }
        /// <summary>A few flower heads over leaves.</summary>
        static void FBlooms(Vector3 c, float r, Color petal, int count)
        {
            if (fBare) { fBare = false; FSkip(() => FBlooms(c, r, petal, count)); fBare = true; return; }
            for (int i = 0; i < count; i++)
            {
                float a = i * 2.39f + Range(fr, 0f, .5f), d = r * Mathf.Sqrt((i + .5f) / count);
                FBlob(c + new Vector3(Mathf.Cos(a) * d, Range(fr, 0f, r * .4f), Mathf.Sin(a) * d), Vector3.one * Range(fr, .035f, .055f), Shade(petal, Range(fr, .9f, 1.08f)), 6, 4);
            }
        }
        /// <summary>A plant in a pot: a turned pot, soil, and leaves (and flowers).</summary>
        static void FPotPlant(Vector3 bottom, float r, float h, Color pot, Color leaf, Color? petal = null)
        {
            FLathe(bottom, new[]{ V(0, 0), V(r * .72f, 0), V(r * .8f, h * .1f), V(r, h * .85f), V(r * 1.1f, h * .9f), V(r * 1.1f, h), V(r * .9f, h), V(0, h * .92f) }, pot, 14);
            FCyl(bottom + Vector3.up * h * .88f, .01f, r * .88f, FP.Soil, 12);
            FLeaves(bottom + Vector3.up * (h + r * .5f), r * 1.05f, FP.LeafDark, leaf, 5);
            if (petal.HasValue) FBlooms(bottom + Vector3.up * (h + r * .9f), r * .9f, petal.Value, 7);
        }
        /// <summary>A row of books standing on a shelf, from `from` along +x over `length`.</summary>
        static void FBooks(Vector3 from, float length, float height)
        {
            Color[] spines = { FP.Cloth, FP.Navy, FP.Moss, FP.Mustard, FP.Plum, FP.Leather, FP.Teal };
            float x = 0f;
            while (x < length - .04f)
            {
                float w = Range(fr, .035f, .06f), h = height * Range(fr, .75f, 1f);
                FBox(from + new Vector3(x + w * .5f, h * .5f, 0f), new Vector3(w * .9f, h, .16f), spines[fr.Next(spines.Length)], 0f, 6f, 0f, x > length * .7f && fr.NextDouble() < .3 ? -8f : 0f);
                x += w;
            }
        }
        /// <summary>Jars, crocks and bottles along a shelf.</summary>
        static void FJars(Vector3 from, float length, float height)
        {
            Color[] bodies = { FP.Clay, FP.Terracotta, FP.Glass, FP.CreamPaint, FP.Honey, FP.Sage };
            for (float x = .06f; x < length - .05f; x += Range(fr, .1f, .15f))
            {
                float h = height * Range(fr, .5f, .95f), r = Range(fr, .035f, .055f);
                Color body = bodies[fr.Next(bodies.Length)];
                FLathe(from + new Vector3(x, 0f, 0f), new[]{ V(0, 0), V(r, 0), V(r * 1.1f, h * .5f), V(r, h * .8f), V(r * .6f, h * .88f), V(r * .65f, h), V(0, h) }, body, 10);
                if (fr.NextDouble() < .5) FCyl(from + new Vector3(x, h, 0f), .015f, r * .7f, FP.Cork, 8);
            }
        }
        /// <summary>Plates standing on edge along the back of a shelf.</summary>
        static void FPlates(Vector3 from, float length, float r, Color rim, Color face)
        {
            for (float x = r + .02f; x < length - r; x += r * 2.1f)
                FLathe(from + new Vector3(x, r, 0f), new[]{ V(0, -.008f), V(r, -.008f), V(r, .008f), V(0, .008f) }, face, 16, (t, a) => t > .3f && t < .7f ? rim : face, Quaternion.Euler(80f, 0f, 0f));
        }
        /// <summary>A lantern: a cap, four posts round warm glass, and a base; `lit` shows its flame.</summary>
        static void FLamp(Vector3 bottom, float size, Color frame, bool hook = true)
        {
            float w = size * .45f, h = size;
            FGlowAt(bottom + Vector3.up * h * .45f);
            FBox(bottom + Vector3.up * .03f * size, new Vector3(w * 1.2f, .06f * size, w * 1.2f), frame);
            FBox(bottom + Vector3.up * h * .45f, new Vector3(w * .9f, h * .72f, w * .9f), FP.Glow, 0f, 3f);
            foreach (float x in new[]{ -1f, 1f }) foreach (float z in new[]{ -1f, 1f })
                FBox(bottom + new Vector3(x * w * .5f, h * .45f, z * w * .5f), new Vector3(.018f * size + .01f, h * .8f, .018f * size + .01f), frame, 0f, 6f);
            FLathe(bottom + Vector3.up * h * .82f, new[]{ V(0, 0), V(w * .8f, 0), V(w * .85f, .03f * size), V(w * .25f, h * .22f), V(0, h * .24f) }, frame, 4);
            if (hook) FCurve(new[]{ bottom + Vector3.up * h * 1.04f, bottom + new Vector3(0f, h * 1.14f, w * .12f), bottom + Vector3.up * h * 1.2f }, .012f * size + .006f, frame);
        }
        /// <summary>A candle with its flame.</summary>
        static void FCandle(Vector3 bottom, float h, float r = .025f)
        {
            FCyl(bottom, h, r, FP.Candle, 8);
            FFlame(bottom + Vector3.up * h, r * 2.4f);
        }
        /// <summary>A wooden cask: bulging staves, iron hoops, a lid or an open top.</summary>
        static void FCask(Vector3 bottom, float h, float r, Color wood, Color hoop, Color? top = null)
        {
            FLathe(bottom, new[]{ V(0, 0), V(r * .86f, 0), V(r * .95f, h * .15f), V(r, h * .5f), V(r * .95f, h * .85f), V(r * .86f, h), V(0, h) }, wood, 16,
                (t, a) => Shade(wood, Mathf.FloorToInt(a / (Mathf.PI * 2f) * 16f) % 2 == 0 ? .92f : 1.04f));
            foreach (float y in new[]{ .12f, .82f, .47f })
            {
                float ry = y < .3f || y > .7f ? r * .96f : r * 1.01f;
                FLathe(bottom + Vector3.up * h * y, new[]{ V(ry, 0), V(ry + .012f, .01f), V(ry + .012f, .04f), V(ry, .05f) }, hoop, 16);
            }
            if (top.HasValue) FCyl(bottom + Vector3.up * (h - .005f), .012f, r * .84f, top.Value, 16);
        }
        /// <summary>A turned crock or pot, from a profile of (radius, height) pairs scaled by r and h.</summary>
        static void FPot(Vector3 bottom, float h, float r, Color body, Color? band = null, float neck = .7f)
        {
            FLathe(bottom, new[]{ V(0, 0), V(r * .7f, 0), V(r * .95f, h * .2f), V(r, h * .5f), V(r * neck, h * .85f), V(r * (neck + .08f), h * .95f), V(r * neck, h), V(0, h * .97f) }, body, 16,
                (t, a) => band.HasValue && t > .45f && t < .6f ? band.Value : t > .8f ? Shade(body, 1.08f) : body);
        }
        /// <summary>A stone wall of rounded stones laid in courses, filling a box.</summary>
        static void FStones(Vector3 c, Vector3 size, Color a, Color b, float stone = .2f)
        {
            int rows = Mathf.Max(1, Mathf.RoundToInt(size.y / (stone * .7f)));
            float course = size.y / rows;
            for (int row = 0; row < rows; row++)
            {
                float y = c.y - size.y * .5f + course * (row + .5f), x = -size.x * .5f + (row % 2 == 0 ? 0f : stone * .45f);
                while (x < size.x * .5f - .02f)
                {
                    float w = Mathf.Min(stone * Range(fr, .8f, 1.25f), size.x * .5f - x);
                    if (w > .04f) FBox(new Vector3(c.x + x + w * .5f, y, c.z), new Vector3(w * .96f, course * .94f, size.z * Range(fr, .92f, 1f)), Mix(a, b, (float)fr.NextDouble()), 0f, 2.8f);
                    x += w;
                }
            }
        }
        /// <summary>Brickwork: small bricks in stretcher bond over mortar.</summary>
        static void FBricks(Vector3 c, Vector3 size, Color brick, float course = .1f)
        {
            FBox(c, size * .98f, FP.Mortar, 0f, 6f);
            int rows = Mathf.Max(1, Mathf.RoundToInt(size.y / course));
            float h = size.y / rows, len = .22f;
            for (int row = 0; row < rows; row++)
            {
                float y = c.y - size.y * .5f + h * (row + .5f), x = -size.x * .5f + (row % 2 == 0 ? 0f : len * .5f);
                for (; x < size.x * .5f - .02f; x += len)
                {
                    float w = Mathf.Min(len, size.x * .5f - x);
                    if (w > .05f) FBox(new Vector3(c.x + x + w * .5f, y, c.z - size.z * .5f + .01f), new Vector3(w - .018f, h - .016f, .03f), Shade(brick, Range(fr, .85f, 1.1f)), 0f, 6f);
                }
            }
        }
        /// <summary>A pitched roof over a w by d rectangle, its ridge along x at `top`.</summary>
        static void FGable(Vector3 centre, float w, float d, float rise, Color col, float thickness = .06f)
        {
            float half = d * .5f, slope = Mathf.Sqrt(half * half + rise * rise), angle = Mathf.Atan2(rise, half) * Mathf.Rad2Deg;
            foreach (float side in new[]{ -1f, 1f })
                FBox(centre + new Vector3(0f, rise * .5f, side * half * .5f), new Vector3(w, thickness, slope + .04f), col, 0f, 5f, side * angle);
            FBox(centre + new Vector3(0f, rise + thickness * .3f, 0f), new Vector3(w + .04f, thickness * 1.4f, thickness * 1.6f), Shade(col, .8f), 0f, 4f);
        }
        /// <summary>A spoked wheel turning about x, centred on c.</summary>
        static void FWheel(Vector3 c, float r, float width, Color wood, Color rim)
        {
            var ring = new Vector3[17];
            for (int i = 0; i < ring.Length; i++) { float a = i * Mathf.PI * 2f / 16f; ring[i] = c + new Vector3(0f, Mathf.Sin(a) * r, Mathf.Cos(a) * r); }
            FCurve(ring, width * .5f, rim, 6, false);
            for (int i = 0; i < 6; i++) { float a = i * Mathf.PI / 3f; FRod(c, c + new Vector3(0f, Mathf.Sin(a), Mathf.Cos(a)) * r * .95f, width * .2f, wood); }
            FLying(c, width * 1.4f, r * .16f, rim, 0, 8);
        }
        /// <summary>Cloth: a soft slab with stripes of a second colour across x.</summary>
        static void FCloth(Vector3 c, Vector3 size, Color a, Color? stripe = null, float stripes = 5f, float yaw = 0f, float pitch = 0f)
        {
            FAt(c, Quaternion.Euler(pitch, yaw, 0f));
            int from = fx.VertexCount;
            // Stripes by where a point is across the cloth (the pillow's own squash of its direction), so they run straight.
            fx.Pillow(Vector3.zero, size * .5f, 3.2f, 16, 6, d =>
            {
                float across = Mathf.Sign(d.x) * Mathf.Pow(Mathf.Abs(d.x), 2f / 3.2f);
                return stripe.HasValue && Mathf.FloorToInt((across + 1f) * stripes) % 2 == 1 ? stripe.Value : Lit(a)(d);
            });
            fx.Grade(from, .84f);
        }
        /// <summary>A rack of rails between two uprights, w wide and h tall.</summary>
        static void FFrame(float w, float h, float d, Color wood, int rails)
        {
            foreach (float x in new[]{ -1f, 1f })
            {
                FPlank(new Vector3(x * w * .5f, h * .5f, 0f), new Vector3(.07f, h, .07f), wood);
                FPlank(new Vector3(x * w * .5f, .03f, 0f), new Vector3(.08f, .06f, d), wood);
            }
            for (int i = 0; i < rails; i++) FPlank(new Vector3(0f, h * (rails == 1 ? .95f : .35f + .6f * i / (rails - 1)), 0f), new Vector3(w + .06f, .05f, .05f), wood);
        }
        /// <summary>A small bundle of herbs or grain hanging from a point.</summary>
        static void FBundle(Vector3 top, float length, Color col)
        {
            FRod(top, top + Vector3.down * .04f, .008f, FP.Straw);
            FLathe(top + Vector3.down * (length + .04f), new[]{ V(0, 0), V(.05f, .02f), V(.06f, length * .5f), V(.02f, length * .95f), V(0, length) }, col, 8);
        }
        /// <summary>A board with a bevelled face, lying flat (a tabletop) or upright (a sign).</summary>
        static void FTop(Vector3 c, float w, float d, float t, Color wood, int boards = 4)
        {
            float each = d / boards;
            for (int i = 0; i < boards; i++) FPlank(new Vector3(c.x, c.y, c.z - d * .5f + each * (i + .5f)), new Vector3(w, t, each * .97f), wood);
        }
    }
}
