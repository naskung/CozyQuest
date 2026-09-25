using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;
using static CozyQuest.Editor.Sculpt;

namespace CozyQuest.Editor
{
    // Inventory and hotbar icons are rendered from the very models the wanderer holds and harvests, so a
    // hoe in the hand and a hoe in the slot are the same hoe. Also: the felled trunk and the leaf burst.
    public static partial class VillageBuilder
    {
        static readonly string[] IconNames = { "Hoe", "Axe", "Seeds", "Sickle", "WateringCan", "FertiliserGrowth", "FertiliserQuality", "Turnip", "Cabbage", "Beet", "Wood", "Fibre",
            "Hammer", "FishingRod", "Stone", "Pickaxe", "Shovel", "BugNet", "Lantern", "Item",
            "FurnitureCrate", "FurnitureChest", "FurnitureBench", "FurnitureFire", "FurnitureBed", "FurnitureRack", "FurnitureBarrel", "FurnitureBin", "FurnitureScarecrow", "FurnitureStool", "FurnitureTable", "FurnitureLantern" };
        const string IconFolder = Root + "/Textures/Icons";
        static readonly Vector3 IconStudio = new Vector3(0, -300f, 0);

        [MenuItem("CozyQuest/Bake item icons")]
        public static void BakeIconsMenu() { LoadPalette(); BakeIcons(); }
        static void BakeIcons()
        {
            if (!palette.ContainsKey(CraftMat)) CraftMaterials();
            Directory.CreateDirectory(IconFolder);
            // Seen from a little above, with the golden sun coming from the upper left of the icon.
            Vector3 look = new Vector3(.6f * Mathf.Cos(25f * Mathf.Deg2Rad), -Mathf.Sin(25f * Mathf.Deg2Rad), .8f * Mathf.Cos(25f * Mathf.Deg2Rad));
            Quaternion view = Quaternion.LookRotation(look, Vector3.up);
            var camera = new GameObject("Icon camera") { hideFlags = HideFlags.HideAndDontSave }.AddComponent<Camera>();
            camera.orthographic = true; camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = Color.clear;
            camera.allowHDR = false; camera.allowMSAA = false; camera.nearClipPlane = .01f; camera.farClipPlane = 20f;
            var data = camera.gameObject.AddComponent<UniversalAdditionalCameraData>(); data.renderPostProcessing = false; data.renderShadows = false;
            camera.transform.rotation = view;
            foreach (string name in IconNames)
            {
                var made = new List<Mesh>();
                var model = new GameObject(name + " icon model") { hideFlags = HideFlags.HideAndDontSave }.transform;
                model.SetPositionAndRotation(IconStudio, view * IconPose(name));
                BuildIconModel(name, model, made);
                Frame(camera, model);
                SaveIcon(camera, name);
                Object.DestroyImmediate(model.gameObject);
                foreach (Mesh mesh in made) Object.DestroyImmediate(mesh);
            }
            Object.DestroyImmediate(camera.gameObject);
        }
        // Poses in the icon camera's frame: x right, y up, z away from the viewer.
        static Quaternion IconPose(string name)
        {
            switch (name)
            {
                case "Hoe":
                    Quaternion hoe = Quaternion.AngleAxis(-45f, Vector3.forward) * Quaternion.AngleAxis(90f, Vector3.up);
                    return Quaternion.AngleAxis(-40f, hoe * Vector3.forward) * hoe;
                case "Axe": return Quaternion.AngleAxis(-30f, Vector3.forward) * Quaternion.AngleAxis(25f, Vector3.up);
                case "Hammer": return Quaternion.AngleAxis(-35f, Vector3.forward) * Quaternion.AngleAxis(20f, Vector3.up);
                case "Pickaxe": case "Shovel": return Quaternion.AngleAxis(-40f, Vector3.forward) * Quaternion.AngleAxis(80f, Vector3.up);
                case "BugNet": return Quaternion.AngleAxis(-38f, Vector3.forward) * Quaternion.AngleAxis(30f, Vector3.up);
                case "Lantern": return Quaternion.AngleAxis(-15f, Vector3.right) * Quaternion.AngleAxis(30f, Vector3.up);
                case "FishingRod": return Quaternion.AngleAxis(-42f, Vector3.forward) * Quaternion.AngleAxis(-70f, Vector3.up);
                case "Stone": return Quaternion.AngleAxis(-25f, Vector3.right) * Quaternion.AngleAxis(20f, Vector3.up);
                case "Sickle": return Quaternion.AngleAxis(-35f, Vector3.forward) * Quaternion.AngleAxis(-90f, Vector3.up);
                case "WateringCan": return Quaternion.AngleAxis(-6f, Vector3.forward) * Quaternion.AngleAxis(-12f, Vector3.right) * Quaternion.AngleAxis(65f, Vector3.up);
                case "Fibre": return Quaternion.AngleAxis(-40f, Vector3.forward) * Quaternion.AngleAxis(-20f, Vector3.right);
                case "Seeds": case "Item": case "FertiliserGrowth": case "FertiliserQuality": return Quaternion.AngleAxis(-8f, Vector3.forward) * Quaternion.AngleAxis(-28f, Vector3.right);
                case "Cabbage": return Quaternion.AngleAxis(-35f, Vector3.right);
                case "Wood": return Quaternion.AngleAxis(-12f, Vector3.right) * Quaternion.AngleAxis(30f, Vector3.up);
                default: return Quaternion.AngleAxis(-35f, Vector3.forward) * Quaternion.AngleAxis(-20f, Vector3.right);
            }
        }
        static void BuildIconModel(string name, Transform model, List<Mesh> made)
        {
            void Part(string part, Mesh mesh, Vector3 position, Vector3 scale, string material)
            {
                made.Add(mesh);
                MeshObject(part, mesh, position, scale, material, model);
            }
            if (name.StartsWith("Furniture"))
            {
                Part("Furnishing", FurnitureIconMesh(name.Substring("Furniture".Length)), Vector3.zero, Vector3.one, CraftMat);
                foreach (Renderer renderer in model.GetComponentsInChildren<Renderer>()) renderer.shadowCastingMode = ShadowCastingMode.Off;
                return;
            }
            switch (name)
            {
                // The held tool, piece for piece, at the same offsets it has in the hand.
                case "Hoe":
                    Part("Handle", ToolHandleMesh(), new Vector3(0, .28f, 0), HandleScale, CraftMat);
                    Part("Hoe head", HoeHeadMesh(), new Vector3(.03f, .66f, .12f), HoeScale, CraftMat); break;
                case "Axe":
                    Part("Handle", ToolHandleMesh(), new Vector3(0, .28f, 0), HandleScale, CraftMat);
                    Part("Axe head", AxeHeadMesh(), new Vector3(.09f, .63f, 0), AxeScale, CraftMat); break;
                case "Seeds": Part("Pouch", SeedPouchMesh(true), Vector3.zero, Vector3.one, CraftMat); break;
                case "Sickle":
                    Part("Sickle handle", SickleMesh(Fit(SickleHandleAt, SickleHandleScale), true, false), SickleHandleAt, SickleHandleScale, CraftMat);
                    Part("Sickle blade", SickleMesh(Fit(SickleBladeAt, SickleBladeScale), false, true), SickleBladeAt, SickleBladeScale, CraftMat); break;
                case "Fibre": Part("Fibre", FibreMesh(), Vector3.zero, Vector3.one, CraftMat); break;
                case "Hammer":
                    Part("Hammer handle", HammerHandleMesh(), Vector3.zero, Vector3.one, CraftMat);
                    Part("Hammer head", HammerHeadMesh(), Vector3.zero, Vector3.one, CraftMat); break;
                case "FishingRod":
                    // Shortened for the picture, with the float hanging from the tip.
                    Part("Rod butt", RodButtMesh(), Vector3.zero, Vector3.one, CraftMat);
                    Part("Rod shaft", RodShaftMesh(), new Vector3(0, .12f, 0), new Vector3(1.6f, .42f, 1.6f), CraftMat);
                    var hanging = new Sculpt();
                    float tip = .12f + RodTop * .42f;
                    hanging.Tube(new[]{ new Vector3(0, tip, .01f), new Vector3(.02f, tip - .2f, .03f), new Vector3(.03f, tip - .38f, .04f) }, t => .003f, 3, t => Hex("EEEADE", .3f), false);
                    Part("Line", hanging.Build("Line"), Vector3.zero, Vector3.one, CraftMat);
                    Part("Float", BobberMesh(), new Vector3(.03f, tip - .42f, .04f), Vector3.one * 1.3f, CraftMat); break;
                case "Stone": Part("Stone", StoneMesh(), Vector3.zero, Vector3.one, CraftMat); break;
                case "Pickaxe":
                    Part("Handle", ToolHandleMesh(), new Vector3(0, .28f, 0), HandleScale, CraftMat);
                    Part("Pickaxe head", PickHeadMesh(), Vector3.zero, Vector3.one, CraftMat); break;
                case "Shovel":
                    Part("Handle", ToolHandleMesh(), new Vector3(0, .28f, 0), HandleScale, CraftMat);
                    Part("Shovel blade", ShovelBladeMesh(), Vector3.zero, Vector3.one, CraftMat); break;
                case "BugNet":
                    Part("Net handle", NetHandleMesh(), Vector3.zero, Vector3.one, CraftMat);
                    Part("Net hoop", NetHoopMesh(), Vector3.zero, Vector3.one, CraftMat); break;
                case "Lantern": Part("Hand lantern", LanternMesh(), Vector3.zero, Vector3.one, CraftMat); break;
                case "WateringCan": Part("Watering can", WateringCanMesh(Matrix4x4.identity, true, true, true, "Watering can"), Vector3.zero, Vector3.one, CraftMat); break;
                case "Item": Part("Sack", SeedPouchMesh(false), Vector3.zero, Vector3.one, CraftMat); break;
                case "FertiliserGrowth": Part("Fertiliser", FertiliserMesh(false), Vector3.zero, Vector3.one, CraftMat); break;
                case "FertiliserQuality": Part("Fertiliser", FertiliserMesh(true), Vector3.zero, Vector3.one, CraftMat); break;
                case "Wood":
                    var logs = new Sculpt();
                    Log(logs, Matrix4x4.TRS(Vector3.zero, Quaternion.Euler(0, 0, 90f), Vector3.one), .62f, .11f, 1);
                    Log(logs, Matrix4x4.TRS(new Vector3(-.04f, .19f, .05f), Quaternion.Euler(0, -12f, 90f), Vector3.one), .56f, .1f, 2);
                    Part("Logs", logs.Build("Wood icon"), Vector3.zero, Vector3.one, CraftMat); break;
                default:
                    var crop = name == "Turnip" ? Crop.Turnip : name == "Cabbage" ? Crop.Cabbage : Crop.Beet;
                    Part("Root", CropRoot(crop), Vector3.zero, Vector3.one, CraftMat);
                    Part("Leaves", CropLeaves(crop, 2), Vector3.zero, Vector3.one, FoliageMat); break;
            }
            foreach (Renderer renderer in model.GetComponentsInChildren<Renderer>()) renderer.shadowCastingMode = ShadowCastingMode.Off;
        }
        // Twelve readable silhouettes cover the 200-item catalogue. The item title carries the individual identity,
        // while these make a chest, table, bed, flame, or lamp recognisable at bag-icon size.
        static Mesh FurnitureIconMesh(string form)
        {
            var s = new Sculpt();
            Color wood = Hex("A7693B", .16f), dark = Hex("5D3422", .16f), iron = Hex("4D5960", .55f), stone = Hex("778074", .16f);
            Color cloth = Hex("4F8F70", .2f), straw = Hex("D3A946", .24f), glow = Hex("F6B63F", .7f), leaf = Hex("67A54A", .2f);
            void Legs(float height, float wide = .7f, float deep = .46f)
            {
                foreach (float x in new[]{ -wide * .5f, wide * .5f }) foreach (float z in new[]{ -deep * .5f, deep * .5f })
                    s.Block(new Vector3(x, height * .5f, z), new Vector3(.1f, height, .1f), dark);
            }
            switch (form)
            {
                case "Chest":
                    s.Block(new Vector3(0, .26f, 0), new Vector3(.78f, .52f, .56f), wood);
                    s.Block(new Vector3(0, .57f, 0), new Vector3(.84f, .12f, .62f), dark);
                    s.Block(new Vector3(0, .36f, -.3f), new Vector3(.1f, .16f, .05f), iron); break;
                case "Bench":
                    s.Block(new Vector3(0, .45f, 0), new Vector3(.96f, .12f, .42f), wood); Legs(.42f, .78f, .3f); break;
                case "Table":
                    s.Block(new Vector3(0, .58f, 0), new Vector3(.94f, .13f, .7f), wood); Legs(.55f, .74f, .5f); break;
                case "Stool":
                    s.Lathe(new[]{ V(0, .43f), V(.28f, .43f), V(.3f, .5f), V(.25f, .57f), V(0, .57f) }, 10, (t, a) => wood); Legs(.42f, .5f, .5f); break;
                case "Bed":
                    s.Block(new Vector3(0, .2f, 0), new Vector3(.9f, .18f, .7f), dark);
                    s.Block(new Vector3(0, .36f, -.05f), new Vector3(.82f, .16f, .61f), cloth);
                    s.Pillow(new Vector3(0, .47f, .22f), new Vector3(.68f, .12f, .2f), 2f, 8, 4, d => straw); break;
                case "Rack":
                    s.Block(new Vector3(0, .65f, .18f), new Vector3(.8f, 1.25f, .08f), dark);
                    for (int i = 0; i < 3; i++) s.Block(new Vector3(0, .22f + i * .38f, 0), new Vector3(.86f, .07f, .52f), wood); break;
                case "Barrel":
                    s.Lathe(new[]{ V(0,0), V(.25f,.02f), V(.31f,.12f), V(.29f,.48f), V(.22f,.58f), V(0,.6f) }, 12, (t, a) => wood);
                    foreach (float y in new[]{ .16f, .43f }) s.Lathe(new[]{ V(.315f,y), V(.33f,y+.025f), V(.32f,y+.06f), V(.305f,y+.08f) }, 12, (t, a) => iron); break;
                case "Bin":
                    s.Block(new Vector3(0, .2f, 0), new Vector3(.84f, .4f, .68f), wood);
                    s.Block(new Vector3(0, .43f, 0), new Vector3(.7f, .07f, .54f), stone);
                    for (int i = -1; i <= 1; i++) s.Pillow(new Vector3(i * .18f, .62f, 0), new Vector3(.16f,.36f,.16f), 3f, 8, 4, d => leaf); break;
                case "Scarecrow":
                    s.Block(new Vector3(0, .63f, 0), new Vector3(.1f, 1.26f, .1f), dark);
                    s.Block(new Vector3(0, .93f, 0), new Vector3(.85f, .09f, .09f), dark);
                    s.Pillow(new Vector3(0, 1.28f, 0), new Vector3(.34f,.34f,.34f), 2f, 8, 5, d => straw);
                    s.Lathe(new[]{ V(0,1.45f), V(.32f,1.45f), V(.28f,1.52f), V(0,1.54f) }, 10, (t,a) => leaf); break;
                case "Fire":
                    s.Lathe(new[]{ V(0,0), V(.45f,.02f), V(.48f,.12f), V(.38f,.2f), V(0,.2f) }, 10, (t,a) => stone);
                    s.Pillow(new Vector3(0,.42f,0), new Vector3(.28f,.58f,.28f), 3f, 8, 5, d => glow); break;
                case "Lantern":
                    s.Block(new Vector3(0,.75f,0), new Vector3(.11f,1.5f,.11f), dark);
                    s.Block(new Vector3(0,1.18f,0), new Vector3(.32f,.4f,.32f), iron);
                    s.Pillow(new Vector3(0,1.18f,0), new Vector3(.2f,.26f,.2f), 2f, 8, 5, d => glow); break;
                default: // Crate
                    s.Block(new Vector3(0,.25f,0), new Vector3(.76f,.5f,.68f), wood);
                    foreach (float x in new[]{ -.26f, 0f, .26f }) s.Block(new Vector3(x,.52f,0), new Vector3(.07f,.06f,.73f), dark); break;
            }
            return s.Build("Furniture " + form + " icon");
        }
        // Fits the icon camera tightly around the model's actual vertices, with a little air round the edge.
        static void Frame(Camera camera, Transform model)
        {
            Quaternion toCamera = Quaternion.Inverse(camera.transform.rotation);
            Vector3 min = Vector3.one * float.MaxValue, max = -min;
            foreach (MeshFilter filter in model.GetComponentsInChildren<MeshFilter>())
                foreach (Vector3 vertex in filter.sharedMesh.vertices)
                {
                    Vector3 p = toCamera * filter.transform.TransformPoint(vertex);
                    min = Vector3.Min(min, p); max = Vector3.Max(max, p);
                }
            Vector3 centre = (min + max) * .5f;
            camera.orthographicSize = Mathf.Max(max.x - min.x, max.y - min.y) * .5f * 1.1f;
            camera.transform.position = camera.transform.rotation * new Vector3(centre.x, centre.y, min.z - 2f);
        }
        // Rendered four times larger and box-filtered down, which gives clean, soft edges on a transparent background.
        static void SaveIcon(Camera camera, string name) => SaveIcon(camera, IconFolder + "/" + name + ".png", 256);
        static void SaveIcon(Camera camera, string path, int icon)
        {
            const int step = 4; int size = icon * step;
            var target = new RenderTexture(size, size, 24, RenderTextureFormat.ARGB32);
            var request = new RenderPipeline.StandardRequest { destination = target };
            if (RenderPipeline.SupportsRenderRequest(camera, request)) RenderPipeline.SubmitRenderRequest(camera, request);
            else { camera.targetTexture = target; camera.Render(); camera.targetTexture = null; }
            var previous = RenderTexture.active; RenderTexture.active = target;
            var full = new Texture2D(size, size, TextureFormat.RGBA32, false);
            full.ReadPixels(new Rect(0, 0, size, size), 0, 0); full.Apply();
            RenderTexture.active = previous; target.Release(); Object.DestroyImmediate(target);
            Color[] source = full.GetPixels(); Object.DestroyImmediate(full);
            var pixels = new Color[icon * icon];
            for (int y = 0; y < icon; y++) for (int x = 0; x < icon; x++)
            {
                Color sum = Color.clear;
                for (int j = 0; j < step; j++) for (int i = 0; i < step; i++)
                {
                    Color c = source[(y * step + j) * size + x * step + i];
                    sum += new Color(c.r * c.a, c.g * c.a, c.b * c.a, c.a);
                }
                sum /= step * step;
                pixels[y * icon + x] = sum.a > .001f ? new Color(sum.r / sum.a, sum.g / sum.a, sum.b / sum.a, sum.a) : Color.clear;
            }
            var small = new Texture2D(icon, icon, TextureFormat.RGBA32, false); small.SetPixels(pixels); small.Apply();
            File.WriteAllBytes(path, small.EncodeToPNG()); Object.DestroyImmediate(small);
            AssetDatabase.ImportAsset(path);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite; importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = true; importer.mipmapEnabled = true; importer.filterMode = FilterMode.Trilinear;
            importer.textureCompression = TextureImporterCompression.Uncompressed; importer.wrapMode = TextureWrapMode.Clamp;
            importer.SaveAndReimport();
        }

        // A burlap pouch tied at the neck. With seeds, a handful shows at the mouth and one has sprouted.
        static Mesh SeedPouchMesh(bool seeds)
        {
            var s = new Sculpt(); var rng = new System.Random(8);
            Color cloth = seeds ? Hex("C99A55", .1f) : Hex("DDB871", .1f), weave = Shade(cloth, .84f), tie = Hex("7B4E2E", .1f);
            var profile = new[]{ new Vector2(0,0), new Vector2(.1f,.004f), new Vector2(.145f,.04f), new Vector2(.16f,.1f), new Vector2(.152f,.16f), new Vector2(.12f,.21f),
                new Vector2(.08f,.24f), new Vector2(.072f,.255f), new Vector2(.095f,.28f), new Vector2(.11f,.3f), new Vector2(.1f,.31f), new Vector2(.075f,.302f), new Vector2(0,.29f) };
            s.Lathe(profile, 14, (t, a) => (Mathf.FloorToInt(t * 14f) + Mathf.FloorToInt(a * 2.2f)) % 2 == 0 ? cloth : weave, .05f, 3);
            s.Lathe(new[]{ new Vector2(.076f,.236f), new Vector2(.086f,.242f), new Vector2(.086f,.258f), new Vector2(.076f,.263f) }, 12, (t, a) => tie);
            foreach (float side in new[]{ -1f, 1f })
                s.Tube(new[]{ new Vector3(.08f,.25f,0), new Vector3(.1f,.23f,side * .02f), new Vector3(.11f,.19f,side * .035f) }, t => .007f, 5, t => tie);
            if (!seeds) return s.Build("Sack");
            Color husk = Hex("E6C688", .3f), dark = Hex("A97B45", .3f), sprout = Hex("7DB553", .2f), vein = Hex("B9DA7E", .2f);
            for (int i = 0; i < 14; i++)
            {
                float a = i * 2.4f, r = .012f + (i % 5) * .012f;
                s.Blob(new Vector3(Mathf.Cos(a) * r, .296f + (i % 3) * .004f, Mathf.Sin(a) * r), new Vector3(.011f, .007f, .008f), 6, 4, rng, d => i % 3 == 0 ? dark : husk, .1f);
            }
            s.Tube(new[]{ new Vector3(0,.29f,0), new Vector3(.003f,.33f,0), new Vector3(0,.36f,.004f) }, t => .005f, 5, t => sprout, false);
            foreach (float side in new[]{ -1f, 1f })
                s.Leaf(Curve(new Vector3(0,.355f,0), new Vector3(side * .03f,.385f,0), new Vector3(side * .07f,.38f,0), 6), Vector3.up,
                    t => .022f * Arch(t, .6f), .3f, (t, e) => e < .2f ? vein : sprout);
            return s.Build("Seed pouch");
        }
        // A tall sack of fertiliser, rolled open at the top over dark granules, with a painted band: a green sprout for
        // growth, a gold star for quality.
        static Mesh FertiliserMesh(bool quality)
        {
            var s = new Sculpt(); var rng = new System.Random(quality ? 12 : 11);
            Color cloth = Hex("D8C08E", .08f), weave = Shade(cloth, .86f), band = quality ? Hex("D9A43A", .45f) : Hex("6FA64A", .25f), emblem = quality ? Hex("FFE7A0", .6f) : Hex("E9F2C8", .2f);
            Color granule = quality ? Hex("5A4630", .2f) : Hex("4A3A2A", .15f), fleck = quality ? Hex("E8C860", .5f) : Hex("8EBE5A", .2f);
            var profile = new[]{ new Vector2(0,0), new Vector2(.11f,.004f), new Vector2(.15f,.04f), new Vector2(.16f,.14f), new Vector2(.155f,.26f), new Vector2(.15f,.33f),
                new Vector2(.16f,.35f), new Vector2(.155f,.37f), new Vector2(.13f,.365f), new Vector2(0,.35f) };
            s.Lathe(profile, 16, (t, a) =>
            {
                float y = profile[Mathf.RoundToInt(t * (profile.Length - 1))].y;
                if (y > .1f && y < .22f) return band;
                return (Mathf.FloorToInt(t * 16f) + Mathf.FloorToInt(a * 2.5f)) % 2 == 0 ? cloth : weave;
            }, .04f, quality ? 5 : 4);
            // The emblem on the band, facing forward.
            if (quality)
                for (int i = 0; i < 5; i++) Leaflet(s, new Vector3(0, .16f, -.163f), Quaternion.AngleAxis(i * 72f, Vector3.forward) * Vector3.up, Vector3.back, .04f, .016f, emblem);
            else
            {
                s.Tube(new[]{ new Vector3(0, .12f, -.162f), new Vector3(0, .15f, -.165f), new Vector3(.004f, .18f, -.165f) }, t => .004f, 4, t => emblem, false);
                foreach (float side in new[]{ -1f, 1f }) Leaflet(s, new Vector3(0, .175f, -.165f), new Vector3(side, .6f, 0), Vector3.back, .035f, .012f, emblem);
            }
            for (int i = 0; i < 24; i++)
            {
                float a = i * 2.4f, r = .02f + (i % 6) * .02f;
                s.Blob(new Vector3(Mathf.Cos(a) * r, .352f + (i % 3) * .004f, Mathf.Sin(a) * r), Vector3.one * .012f, 5, 3, rng, d => i % 4 == 0 ? fleck : granule, .2f);
            }
            return s.Build(quality ? "Quality fertiliser" : "Growth fertiliser");
        }
        // A split log lying along local y: bark on the side, pale growth rings on both cut ends.
        static void Log(Sculpt s, Matrix4x4 at, float length, float radius, int seed)
        {
            Color bark = Hex("74502F", .08f), barkLight = Hex("956A40", .08f), ring = Hex("E4BE84", .12f), ringDark = Hex("C99A60", .12f), heart = Hex("A8743F", .12f);
            float h = length * .5f;
            var profile = new[]{ new Vector2(0,-h), new Vector2(radius*.25f,-h), new Vector2(radius*.5f,-h), new Vector2(radius*.72f,-h), new Vector2(radius*.88f,-h),
                new Vector2(radius*.97f,-h+.006f), new Vector2(radius,-h+.02f), new Vector2(radius*1.04f,-h*.45f), new Vector2(radius*.98f,0), new Vector2(radius*1.03f,h*.5f),
                new Vector2(radius,h-.02f), new Vector2(radius*.97f,h-.006f), new Vector2(radius*.88f,h), new Vector2(radius*.72f,h), new Vector2(radius*.5f,h), new Vector2(radius*.25f,h), new Vector2(0,h) };
            Color[] faces = { heart, ringDark, ring, ringDark, ring, bark, bark, bark, bark, bark, bark, bark, ring, ringDark, ring, ringDark, heart };
            s.At(at);
            s.Lathe(profile, 12, (t, a) =>
            {
                int index = Mathf.RoundToInt(t * (profile.Length - 1));
                return faces[index] == bark ? Mix(bark, barkLight, .5f + .5f * Mathf.Sin(a * 5f + index)) : faces[index];
            }, .05f, seed);
            s.At(Matrix4x4.identity);
        }
        // The trunk above the cut, one unit tall: scaled to each tree and hidden until the tree comes down.
        static Mesh FelledTrunkMesh()
        {
            var s = new Sculpt(); var rng = new System.Random(19);
            Color bark = Hex("8E5B36", .08f), barkDark = Hex("6E4529", .08f), wood = Hex("DDB57C", .12f);
            s.Lathe(new[]{ new Vector2(0,.012f), new Vector2(.12f,.018f), new Vector2(.2f,.008f), new Vector2(.226f,.03f), new Vector2(.222f,.5f), new Vector2(.2f,.98f), new Vector2(0,1f) }, 10,
                (t, a) => t < .2f ? wood : Mix(barkDark, bark, .5f + .5f * Mathf.Sin(a * 4f + t * 9f)), .06f, 5);
            // Splinters where the last chop tore the fibres.
            for (int i = 0; i < 7; i++)
            {
                float a = i * .9f + (float)rng.NextDouble() * .4f;
                Vector3 root = new Vector3(Mathf.Cos(a) * .15f, .015f, Mathf.Sin(a) * .15f);
                s.Tube(new[]{ root, root + new Vector3(0, -.03f, 0), root + new Vector3(Mathf.Cos(a) * .01f, -.06f - (float)rng.NextDouble() * .03f, Mathf.Sin(a) * .01f) },
                    t => .024f * (1f - t), 4, t => wood, false);
            }
            return s.Build("Felled trunk");
        }
        static void DressFelledTrunk(ChoppableTree tree, Mesh trunk)
        {
            if (!tree.crown) return;
            Transform stale = tree.crown.Find("Felled trunk");
            if (stale) Object.DestroyImmediate(stale.gameObject);
            float height = tree.transform.localScale.y * 2f;
            var felled = MeshObject("Felled trunk", trunk, Vector3.up * ChoppableTree.StumpHeight, new Vector3(1f, height - ChoppableTree.StumpHeight, 1f), CraftMat, tree.crown);
            felled.SetActive(false);
            tree.felledTrunk = felled;
        }
        // One shared burst of leaves; every felled tree throws its own colours into it where it lands.
        static ParticleSystem FellingLeaves()
        {
            Transform weather = parent.Find("Weather") ?? Group("Weather");
            Transform stale = weather.Find("Felled tree leaves");
            if (stale) Object.DestroyImmediate(stale.gameObject);
            var go = new GameObject("Felled tree leaves"); go.transform.SetParent(weather, false);
            var system = go.AddComponent<ParticleSystem>();
            var main = system.main;
            main.loop = true; main.playOnAwake = true; main.maxParticles = 300; main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.6f, 2.8f); main.startSpeed = 0f; main.gravityModifier = .28f;
            main.startSize = new ParticleSystem.MinMaxCurve(.14f, .24f);
            main.startRotation3D = true;
            main.startRotationX = main.startRotationY = main.startRotationZ = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            var emission = system.emission; emission.rateOverTime = 0f;
            var shape = system.shape; shape.enabled = false;
            var spin = system.rotationOverLifetime; spin.enabled = true; spin.separateAxes = true;
            spin.x = spin.y = spin.z = new ParticleSystem.MinMaxCurve(-4f, 4f);
            var drag = system.limitVelocityOverLifetime; drag.enabled = true; drag.drag = 1.4f;
            var noise = system.noise; noise.enabled = true; noise.strength = .6f; noise.frequency = .5f;
            var shrink = system.sizeOverLifetime; shrink.enabled = true;
            shrink.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0, 1), new Keyframe(.75f, 1), new Keyframe(1, 0)));
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Mesh; renderer.alignment = ParticleSystemRenderSpace.World;
            renderer.mesh = leaf ? leaf : AssetDatabase.LoadAssetAtPath<Mesh>(Root + "/Meshes/Leaf.asset");
            renderer.sharedMaterial = palette[FoliageMat]; renderer.shadowCastingMode = ShadowCastingMode.Off;
            return system;
        }
    }
}
