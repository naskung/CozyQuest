using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using static CozyQuest.Editor.Sculpt;

namespace CozyQuest.Editor
{
    // Late-afternoon light and the dressing that goes with it: a low warm sun, a world that carries on past the
    // meadow, hedgerows, a working kitchen garden and pollen drifting through the sunbeams.
    public static partial class VillageBuilder
    {
        const string GoldenGroup = "Golden hour";
        public static readonly Vector3 DioramaOffset = new Vector3(15.4f, 28.3f, -23.8f);
        public const float DioramaFov = 27f;
        static readonly Quaternion GoldenSun = Quaternion.Euler(46f, 76f, 0f);

        // In place: gameplay, colliders, the cottage, plots and the inventory are kept; the art around them is rebuilt.
        [MenuItem("CozyQuest/Apply golden hour art")]
        public static void ApplyGoldenHourArt()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            Scene scene = SceneManager.GetActiveScene();
            if (scene.path != "Assets/Scenes/SampleScene.unity") scene = EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity");
            parent = GameObject.Find("Willowmere Village")?.transform;
            if (!parent) { Build(); return; }
            LoadPalette();
            ApplyStorybookArt();
            Transform garden = parent.Find("Kitchen garden");
            if (garden) Object.DestroyImmediate(garden.gameObject);
            BuildGarden();
            var player = Object.FindAnyObjectByType<VillagePlayer>();
            if (player) BuildWandererModel(player, BuildWardrobeCatalog());
            BuildTools(player);
            if (player) PortraitLayer(player);
            var hud = Object.FindAnyObjectByType<VillageHud>();
            // Icons are rendered from the new models, so the HUD is rebuilt with them.
            if (hud && player) { BakeIcons(); BakeUiSprites(); BuildHudLayout(hud, player); BuildWindows(hud, player); }
            BuildGroundItems();
            InstallCrops(player, hud);
            InstallTime(player, hud);
            InstallCraft(player, hud);
            InstallMap(player, hud);
            InstallWildlife(player);
            BuildGoldenHour(player);
            BuildAudio(player);
            EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene); AssetDatabase.SaveAssets();
            File.WriteAllText("Library/CozyQuestLook.result", "PASS: Golden hour art applied to SampleScene.\n");
            Debug.Log("CozyQuest: Golden hour art applied. Gameplay, plots, cottage and inventory are unchanged.");
        }
        static void BuildGoldenHour(VillagePlayer player)
        {
            Transform root = FreshArt(parent, GoldenGroup);
            BuildOuterLand(root);
            BuildHedgerows(root);
            BuildGardenDressing(root);
            BuildTulipBed(root);
            BuildSunbeams(root);
            if (player) BuildPollen(player);
        }
        static Material ShaderMaterial(string name, string shader)
        {
            string path = Root + "/Materials/" + name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (!material) { material = new Material(Shader.Find(shader)); AssetDatabase.CreateAsset(material, path); }
            material.shader = Shader.Find(shader); EditorUtility.SetDirty(material); return material;
        }
        static GameObject CraftObject(string name, Sculpt s, Transform p, string material = CraftMat, bool shadows = true)
        {
            var go = MeshObject(name, SaveMesh(name, s.Build(name)), Vector3.zero, Vector3.one, material, p);
            if (!shadows) NoShadow(go);
            return go;
        }
        static void Blocker(string name, Vector3 centre, Vector3 size, float yaw, Transform p)
        {
            var node = Node(name, centre, p); node.localRotation = Quaternion.Euler(0, yaw, 0);
            node.gameObject.AddComponent<BoxCollider>().size = size;
        }

        // ---- The world past the meadow, so the camera never looks off the edge of the map.
        static Color MeadowTone(float x, float z)
        {
            float cloud = Mathf.PerlinNoise(x * .13f + 28, z * .13f + 39), small = Mathf.PerlinNoise(x * .69f + 10, z * .69f + 18);
            Color color = Color.Lerp(ColorHex("5C963E"), ColorHex("95BF4E"), Mathf.SmoothStep(0, 1, cloud));
            return Color.Lerp(color, ColorHex("C2D46E"), small * .2f);
        }
        static void BuildOuterLand(Transform root)
        {
            var ground = new Sculpt();
            const float step = 3f, reach = 114f;
            int cells = Mathf.RoundToInt(reach * 2 / step);
            var ids = new int[cells + 1, cells + 1];
            for (int i = 0; i <= cells; i++) for (int j = 0; j <= cells; j++)
            {
                float x = -reach + i * step, z = -reach + j * step;
                float outside = Mathf.Max(0, Mathf.Max(Mathf.Abs(x), Mathf.Abs(z)) - 24f);
                float hills = Mathf.SmoothStep(0, 1, outside / 45f) * (1.5f + 5f * Mathf.PerlinNoise(x * .03f + 7, z * .03f + 3));
                Color tone = Color.Lerp(MeadowTone(x, z), ColorHex("A5A55A"), Mathf.Clamp01(outside / 70f) * .5f);
                ids[i, j] = ground.Point(new Vector3(x, -.01f + hills, z), tone);
            }
            for (int i = 0; i < cells; i++) for (int j = 0; j < cells; j++)
            {
                float x = -reach + (i + .5f) * step, z = -reach + (j + .5f) * step;
                if (Mathf.Abs(x) < 24f && Mathf.Abs(z) < 24f) continue;
                ground.Quad(ids[i, j], ids[i, j + 1], ids[i + 1, j + 1], ids[i + 1, j]);
            }
            // Same matte material as the meadow inside, so the edge of the map has no seam.
            CraftObject("Outer meadow", ground, root, palette.ContainsKey("Meadow weave") ? "Meadow weave" : CraftMat, false);
            // Woodland all round, thinning with distance. The camera side starts further out so it never hides the wanderer.
            var rng = new System.Random(2718);
            var near = new Sculpt(); var far = new Sculpt();
            // Past about 80 m the haze has swallowed everything, so the ring stops there.
            for (int i = 0; i < 1000; i++)
            {
                float x = Range(rng, -80f, 80f), z = Range(rng, -80f, 80f);
                float edge = Mathf.Max(Mathf.Abs(x), Mathf.Abs(z));
                if (edge < 25.5f || (z < -24f && z > -31f) || (x > 24f && x < 28f && z < 0f)) continue;
                if (rng.NextDouble() > Mathf.Lerp(.95f, .4f, Mathf.InverseLerp(26f, 80f, edge))) continue;
                float outside = edge - 24f;
                float y = -.01f + Mathf.SmoothStep(0, 1, outside / 45f) * (1.5f + 5f * Mathf.PerlinNoise(x * .03f + 7, z * .03f + 3));
                ForestTree(edge < 40f ? near : far, new Vector3(x, y - .1f, z), Range(rng, .85f, 1.35f), rng, edge < 40f);
            }
            CraftObject("Outer woodland near", near, root, FoliageMat, true);
            CraftObject("Outer woodland far", far, root, FoliageMat, false);
        }
        static readonly string[][] Canopies =
        {
            new[]{"2F6A36","5E9A3E","9CC45A"}, new[]{"3E7A35","79A843","B6D163"}, new[]{"587F2E","9AAE42","CFD06A"},
            new[]{"A2461B","DD7A2A","F4B04A"}, new[]{"8E2E1E","C9502A","EC8544"}, new[]{"B47E1F","E2B53F","F6DB78"},
        };
        static void ForestTree(Sculpt s, Vector3 at, float scale, System.Random rng, bool detailed)
        {
            int kind = rng.Next(100);
            Color bark = Hex("6E4B34"), barkLight = Hex("8A6444");
            s.At(Matrix4x4.TRS(at, Quaternion.Euler(0, Range(rng, 0, 360), 0), Vector3.one * scale));
            if (kind < 16)
            {
                // A fir: a short trunk and four stacked, drooping tiers.
                s.Lathe(new[]{ new Vector2(.2f,0), new Vector2(.16f,1f), new Vector2(0,1.3f) }, 6, (t, a) => bark);
                Color deep = Hex("26513A"), light = Hex("4F8454");
                for (int tier = 0; tier < 4; tier++)
                {
                    float y = 1f + tier * 1.05f, r = 1.7f - tier * .36f;
                    s.Lathe(new[]{ new Vector2(0, y - .1f), new Vector2(r, y), new Vector2(r * .72f, y + .3f), new Vector2(0, y + 1.5f) }, detailed ? 9 : 7,
                        (t, a) => Mix(deep, light, t * .8f + .1f * Mathf.Sin(a * 3)), .12f, rng.Next());
                }
                return;
            }
            string[] palette = Canopies[kind < 52 ? rng.Next(3) : kind < 78 ? 3 + rng.Next(3) : rng.Next(2)];
            Color shade = Hex(palette[0]), body = Hex(palette[1]), tip = Hex(palette[2]);
            s.Lathe(new[]{ new Vector2(.3f,0), new Vector2(.2f,.6f), new Vector2(.17f,2f), new Vector2(.08f,2.9f) }, 7, (t, a) => Mix(bark, barkLight, t));
            int lobes = detailed ? 7 : 4;
            for (int i = 0; i < lobes; i++)
            {
                float angle = i * 2.4f, spread = i == 0 ? 0 : Range(rng, .6f, 1.2f);
                var centre = new Vector3(Mathf.Cos(angle) * spread, 3.1f + Range(rng, -.3f, .9f) + (i == 0 ? .6f : 0), Mathf.Sin(angle) * spread);
                var radius = new Vector3(Range(rng, 1f, 1.4f), Range(rng, .9f, 1.2f), Range(rng, 1f, 1.4f));
                s.Blob(centre, radius, detailed ? 12 : 8, detailed ? 7 : 5, rng, d => d.y > .35f ? Mix(body, tip, (d.y - .35f) * 1.2f) : Mix(shade, body, d.y + .65f), .1f);
            }
        }

        // ---- Hedgerows behind the fences: one autumn run, the rest in two greens.
        static void BuildHedgerows(Transform root)
        {
            var rng = new System.Random(515);
            var s = new Sculpt(); Transform blockers = Node("Hedge colliders", Vector3.zero, root);
            Hedge(s, new Vector3(-12.85f,0,-10.4f), new Vector3(-12.85f,0,-1.6f), 1.25f, .95f, "8E2E1E", "C9502A", "EF8A46", rng, blockers);
            Hedge(s, new Vector3(-12.85f,0,.4f), new Vector3(-12.85f,0,9.3f), 1.35f, .95f, "A2461B", "DD7A2A", "F4B04A", rng, blockers);
            Hedge(s, new Vector3(-12.3f,0,-10.85f), new Vector3(-3.2f,0,-10.85f), 1.1f, .9f, "2F6A36", "5E9A3E", "A5CB5E", rng, blockers);
            Hedge(s, new Vector3(-12.3f,0,9.85f), new Vector3(-3.6f,0,9.85f), 1.3f, .95f, "3E7A35", "79A843", "BBD466", rng, blockers);
            CraftObject("Hedgerows", s, root, FoliageMat);
        }
        static void Hedge(Sculpt s, Vector3 a, Vector3 b, float height, float depth, string low, string mid, string high, System.Random rng, Transform blockers)
        {
            Color dark = Hex(low), body = Hex(mid), tip = Hex(high);
            Vector3 along = (b - a).normalized; Vector3 side = Vector3.Cross(Vector3.up, along);
            int steps = Mathf.CeilToInt(Vector3.Distance(a, b) / .45f);
            s.At(Matrix4x4.identity);
            for (int i = 0; i <= steps; i++)
            {
                Vector3 at = Vector3.Lerp(a, b, i / (float)steps) + side * Range(rng, -.07f, .07f);
                float h = height * Range(rng, .88f, 1.1f);
                s.Blob(at + Vector3.up * h * .5f, new Vector3(depth * .56f, h * .55f, .5f * Range(rng, .9f, 1.2f)), 10, 7, rng,
                    d => Mix(dark, body, Mathf.Clamp01(d.y * .6f + .55f)), .1f);
                for (int k = 0; k < 4; k++)
                {
                    var dir = new Vector3(Range(rng, -1f, 1f), Range(rng, .15f, 1f), Range(rng, -1f, 1f)).normalized;
                    Vector3 on = at + Vector3.up * h * .5f + side * dir.x * depth * .5f + Vector3.up * dir.y * h * .5f + along * dir.z * .3f;
                    s.Blob(on, Vector3.one * Range(rng, .15f, .25f), 8, 5, rng, d => Mix(body, tip, Mathf.Clamp01(d.y * .8f + .2f)), .18f);
                }
            }
            var node = Node("Hedge", (a + b) * .5f + Vector3.up * height * .5f, blockers);
            node.rotation = Quaternion.LookRotation(along);
            node.gameObject.AddComponent<BoxCollider>().size = new Vector3(depth, height, Vector3.Distance(a, b) + .4f);
        }

        // ---- A garden that is worked in: barrow, crates, baskets, a scarecrow and two skeps.
        static void BuildGardenDressing(Transform root)
        {
            var s = new Sculpt(); var rng = new System.Random(77); Transform blockers = Node("Garden prop colliders", Vector3.zero, root);
            Wheelbarrow(s, Matrix4x4.TRS(new Vector3(-3.35f,0,-8.85f), Quaternion.Euler(0, -35f, 0), Vector3.one), rng);
            Blocker("Wheelbarrow", new Vector3(-3.35f,.4f,-8.85f), new Vector3(.8f,.8f,1.7f), -35f, blockers);
            Crate(s, Matrix4x4.TRS(new Vector3(-3.6f,0,-4.1f), Quaternion.Euler(0, 12f, 0), Vector3.one), Crop.Cabbage, rng);
            Crate(s, Matrix4x4.TRS(new Vector3(-3.5f,.46f,-4.15f), Quaternion.Euler(0, -8f, 0), Vector3.one * .92f), Crop.Turnip, rng);
            Crate(s, Matrix4x4.TRS(new Vector3(-2.85f,0,-3.85f), Quaternion.Euler(0, 40f, 0), Vector3.one), Crop.Beet, rng);
            Blocker("Crates", new Vector3(-3.25f,.45f,-4f), new Vector3(1.4f,.9f,.75f), 12f, blockers);
            Basket(s, Matrix4x4.TRS(new Vector3(-2.55f,0,-7.3f), Quaternion.identity, Vector3.one), Crop.Beet, rng);
            Basket(s, Matrix4x4.TRS(new Vector3(-2.35f,0,-4.75f), Quaternion.identity, Vector3.one * .9f), Crop.Turnip, rng);
            Scarecrow(s, Matrix4x4.TRS(new Vector3(-11.1f,0,-.8f), Quaternion.Euler(0, -30f, 0), Vector3.one));
            Blocker("Scarecrow", new Vector3(-11.1f,.9f,-.8f), new Vector3(.3f,1.8f,.3f), 0f, blockers);
            Skeps(s, Matrix4x4.TRS(new Vector3(-3.4f,0,-14f), Quaternion.Euler(0, 90f, 0), Vector3.one));
            Blocker("Bee stand", new Vector3(-3.4f,.5f,-14f), new Vector3(.6f,1f,1.3f), 0f, blockers);
            CraftObject("Garden dressing", s, root);
        }
        static readonly Dictionary<Crop, Mesh> produce = new Dictionary<Crop, Mesh>();
        // Harvested crops are the garden's own models, lying every which way in their crate or basket.
        static void Produce(Sculpt s, Matrix4x4 at, Crop crop, System.Random rng, float spread, int count)
        {
            if (!produce.TryGetValue(crop, out Mesh model) || !model) produce[crop] = model = CropRoot(crop);
            for (int i = 0; i < count; i++)
            {
                var p = new Vector3(Range(rng, -spread, spread), Range(rng, 0, .05f), Range(rng, -spread * .7f, spread * .7f));
                var turn = crop == Crop.Cabbage ? Quaternion.Euler(Range(rng, -25, 25), Range(rng, 0, 360), Range(rng, -25, 25)) : Quaternion.Euler(Range(rng, 60, 100), Range(rng, 0, 360), 0);
                s.place = at * Matrix4x4.TRS(p + (crop == Crop.Cabbage ? Vector3.down * .06f : Vector3.zero), turn, Vector3.one * (crop == Crop.Cabbage ? .9f : .72f));
                AppendMesh(s, model);
            }
        }
        static void Crate(Sculpt s, Matrix4x4 at, Crop crop, System.Random rng)
        {
            Color slat = Hex("C08A55", .12f), slat2 = Hex("A87444", .12f), post = Hex("80583A", .1f);
            s.At(at);
            foreach (float x in new[]{ -.3f, .3f }) foreach (float z in new[]{ -.21f, .21f }) s.Block(new Vector3(x, .22f, z), new Vector3(.05f, .44f, .05f), post);
            s.Block(new Vector3(0, .03f, 0), new Vector3(.6f, .03f, .42f), slat2);
            for (int row = 0; row < 3; row++)
            {
                float y = .08f + row * .14f; Color c = row % 2 == 0 ? slat : slat2;
                foreach (float z in new[]{ -.225f, .225f }) s.Block(new Vector3(0, y, z), new Vector3(.62f, .09f, .02f), c);
                foreach (float x in new[]{ -.315f, .315f }) s.Block(new Vector3(x, y, 0), new Vector3(.02f, .09f, .42f), c);
            }
            Produce(s, at * Matrix4x4.Translate(new Vector3(0, .36f, 0)), crop, rng, .2f, crop == Crop.Cabbage ? 5 : 9);
        }
        static void Basket(Sculpt s, Matrix4x4 at, Crop crop, System.Random rng)
        {
            Color reed = Hex("CFA05E", .15f), reedDark = Hex("A97B42", .12f), rim = Hex("8C6236", .12f);
            s.At(at);
            s.Lathe(new[]{ new Vector2(0,.01f), new Vector2(.17f,.01f), new Vector2(.21f,.08f), new Vector2(.235f,.18f), new Vector2(.245f,.26f), new Vector2(.225f,.275f),
                new Vector2(.21f,.2f), new Vector2(.185f,.09f), new Vector2(0,.07f) }, 14,
                (t, a) => t > .5f && t < .7f ? rim : (Mathf.FloorToInt(t * 14f) + Mathf.FloorToInt(a * 2.2f)) % 2 == 0 ? reed : reedDark);
            Produce(s, at * Matrix4x4.Translate(new Vector3(0, .2f, 0)), crop, rng, .11f, 7);
        }
        static void Wheelbarrow(Sculpt s, Matrix4x4 at, System.Random rng)
        {
            Color plank = Hex("B07A47", .12f), rim = Hex("7A5030", .1f), iron = Hex("50555C", .5f), grip = Hex("5E3E28", .1f);
            s.At(at);
            s.Block(new Vector3(0,.4f,0), new Vector3(.56f,.04f,.8f), plank);
            foreach (float x in new[]{ -1f, 1f }) s.Block(new Vector3(x * .31f,.52f,0), new Vector3(.04f,.24f,.92f), Quaternion.Euler(0,0,-x * 12f), plank);
            s.Block(new Vector3(0,.52f,.45f), new Vector3(.66f,.24f,.04f), Quaternion.Euler(14f,0,0), plank);
            s.Block(new Vector3(0,.52f,-.43f), new Vector3(.66f,.24f,.04f), Quaternion.Euler(-14f,0,0), plank);
            s.Block(new Vector3(0,.64f,.47f), new Vector3(.7f,.04f,.05f), rim);
            foreach (float x in new[]{ -1f, 1f })
            {
                s.Tube(new[]{ new Vector3(x*.24f,.42f,.5f), new Vector3(x*.27f,.48f,-.4f), new Vector3(x*.3f,.6f,-1.05f) }, t => .026f, 6, t => t > .8f ? grip : rim);
                s.Block(new Vector3(x*.22f,.2f,-.33f), new Vector3(.05f,.4f,.05f), rim);
            }
            s.At(at * Matrix4x4.TRS(new Vector3(0,.21f,.66f), Quaternion.Euler(0,0,90f), Vector3.one));
            s.Lathe(new[]{ new Vector2(0,-.045f), new Vector2(.19f,-.045f), new Vector2(.21f,-.03f), new Vector2(.21f,.03f), new Vector2(.19f,.045f), new Vector2(0,.045f) }, 14,
                (t, a) => t > .25f && t < .75f ? iron : rim);
            s.Lathe(new[]{ new Vector2(0,-.07f), new Vector2(.035f,-.07f), new Vector2(.035f,.07f), new Vector2(0,.07f) }, 8, (t, a) => iron);
            Produce(s, at * Matrix4x4.Translate(new Vector3(0,.5f,0)), Crop.Cabbage, rng, .22f, 5);
            Produce(s, at * Matrix4x4.Translate(new Vector3(0,.6f,-.1f)), Crop.Turnip, rng, .15f, 4);
        }
        static void Scarecrow(Sculpt s, Matrix4x4 at)
        {
            Color pole = Hex("7B5434", .08f), shirt = Hex("A2433A", .1f), check = Hex("D3A95B", .1f), straw = Hex("E3BD5E", .1f), burlap = Hex("D6BE8A", .08f), dark = Hex("3A2A22");
            s.At(at);
            s.Tube(new[]{ Vector3.zero, new Vector3(0,1f,0), new Vector3(0,1.95f,0) }, t => .045f, 6, t => pole);
            s.Tube(new[]{ new Vector3(-.62f,1.38f,0), new Vector3(0,1.4f,0), new Vector3(.62f,1.38f,0) }, t => .032f, 6, t => pole);
            s.Lathe(new[]{ new Vector2(.22f,.95f), new Vector2(.25f,1.05f), new Vector2(.23f,1.3f), new Vector2(.2f,1.46f), new Vector2(.08f,1.52f), new Vector2(0,1.53f) }, 10,
                (t, a) => (Mathf.FloorToInt(t * 8f) + Mathf.FloorToInt(a * 1.6f)) % 3 == 0 ? check : shirt);
            foreach (float x in new[]{ -1f, 1f })
            {
                s.Tube(new[]{ new Vector3(x*.18f,1.4f,0), new Vector3(x*.4f,1.39f,0), new Vector3(x*.55f,1.38f,0) }, t => Mathf.Lerp(.1f,.085f,t), 8, t => t > .4f && t < .55f ? check : shirt);
                for (int k = 0; k < 4; k++)
                    s.Tube(new[]{ new Vector3(x*.55f,1.38f,0), new Vector3(x*(.64f + k*.012f),1.34f - k*.03f,(k - 1.5f)*.03f) }, t => .012f * (1 - t), 4, t => straw, false);
            }
            for (int k = 0; k < 7; k++)
            {
                float a = k * .9f;
                s.Tube(new[]{ new Vector3(Mathf.Cos(a)*.2f,.98f,Mathf.Sin(a)*.2f), new Vector3(Mathf.Cos(a)*.26f,.84f,Mathf.Sin(a)*.26f) }, t => .016f * (1 - t), 4, t => straw, false);
            }
            s.Blob(new Vector3(0,1.72f,0), new Vector3(.17f,.19f,.16f), 12, 8, new System.Random(4), d => burlap, .04f);
            foreach (float x in new[]{ -.06f, .06f }) s.Blob(new Vector3(x,1.75f,-.15f), Vector3.one * .022f, 6, 4, new System.Random(5), d => dark, 0f);
            for (int k = 0; k < 5; k++) s.Block(new Vector3(-.06f + k * .03f, 1.64f + Mathf.Abs(k - 2) * .008f, -.155f), new Vector3(.018f,.006f,.01f), dark);
            s.Lathe(new[]{ new Vector2(0,1.84f), new Vector2(.34f,1.83f), new Vector2(.36f,1.86f), new Vector2(.15f,1.88f), new Vector2(.14f,2.02f), new Vector2(.06f,2.05f), new Vector2(0,2.05f) }, 12,
                (t, a) => Shade(straw, .92f + .1f * Mathf.Sin(a * 9f)));
        }
        static void Skeps(Sculpt s, Matrix4x4 at)
        {
            Color plank = Hex("9C6A3E", .1f), coil = Hex("C9953A", .12f), coilDark = Hex("8E6124", .1f), door = Hex("3A2A1E");
            s.At(at);
            s.Block(new Vector3(0,.45f,0), new Vector3(1.3f,.07f,.5f), plank);
            foreach (float x in new[]{ -.5f, .5f }) s.Block(new Vector3(x,.21f,0), new Vector3(.08f,.42f,.4f), plank);
            foreach (float x in new[]{ -.33f, .33f })
            {
                s.At(at * Matrix4x4.Translate(new Vector3(x,.485f,0)));
                s.Lathe(new[]{ new Vector2(0,0), new Vector2(.26f,0), new Vector2(.28f,.07f), new Vector2(.275f,.16f), new Vector2(.245f,.26f), new Vector2(.19f,.35f),
                    new Vector2(.12f,.41f), new Vector2(.05f,.445f), new Vector2(0,.45f) }, 14, (t, a) => Mathf.FloorToInt(t * 8f) % 2 == 0 ? coil : coilDark);
                s.Block(new Vector3(0,.035f,-.265f), new Vector3(.09f,.05f,.03f), door);
            }
        }

        // ---- A tulip bed in five coloured rows, walled on the far side.
        static void BuildTulipBed(Transform root)
        {
            var s = new Sculpt(); var rng = new System.Random(4242);
            string[] blooms = { "E8698F", "D9413F", "F2C94C", "F4EEDF", "C84B8A" };
            Color stem = Hex("5C9A44", .15f), leaf = Hex("6BA650", .2f), soil = Hex("6A472E"), crest = Hex("7F5A3B");
            for (int row = 0; row < 5; row++)
            {
                float z = -12.9f - row * .8f;
                s.At(Matrix4x4.identity);
                s.Blob(new Vector3(-7.5f,-.02f,z), new Vector3(3.2f,.08f,.3f), 20, 6, rng, d => Mix(soil, crest, Mathf.Clamp01(d.y)), .05f);
                Color bloom = Hex(blooms[row], .35f);
                for (float x = -10.5f; x < -4.5f; x += .24f)
                {
                    var at = new Vector3(x + Range(rng, -.06f, .06f), 0, z + Range(rng, -.1f, .1f));
                    float h = Range(rng, .3f, .44f); var lean = new Vector3(Range(rng, -.04f, .04f), 0, Range(rng, -.04f, .04f));
                    s.At(Matrix4x4.identity);
                    s.Tube(new[]{ at, at + Vector3.up * h * .5f + lean * .3f, at + Vector3.up * h + lean }, t => .009f, 4, t => stem, false);
                    for (int k = 0; k < 2; k++)
                    {
                        float a = Range(rng, 0, 6.3f); var dir = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                        s.Leaf(Curve(at, at + Vector3.up * .14f + dir * .03f, at + Vector3.up * .2f + dir * .1f, 5), -dir, t => .03f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(t * .9f + .1f)), .3f, (t, e) => leaf);
                    }
                    s.At(Matrix4x4.TRS(at + Vector3.up * h + lean, Quaternion.Euler(0, Range(rng, 0, 360), 0), Vector3.one * Range(rng, .9f, 1.15f)));
                    s.Lathe(new[]{ new Vector2(0,-.01f), new Vector2(.03f,0), new Vector2(.048f,.03f), new Vector2(.052f,.065f), new Vector2(.042f,.095f), new Vector2(.03f,.1f) }, 6,
                        (t, a) => Mix(Shade(bloom, .78f), bloom, t), .15f, rng.Next());
                }
            }
            s.At(Matrix4x4.identity);
            Color[] stones = { Hex("8F8D80"), Hex("A5A293"), Hex("7C7A6E"), Hex("9A9687") };
            Color moss = Hex("7E8F55");
            for (int course = 0; course < 3; course++)
                for (float x = -11.6f + course * .17f; x < -3.9f; x += Range(rng, .32f, .42f))
                {
                    Color c = stones[rng.Next(stones.Length)];
                    s.Blob(new Vector3(x, .12f + course * .19f, -17.35f + Range(rng, -.04f, .04f)), new Vector3(Range(rng, .17f, .23f), .11f, Range(rng, .16f, .2f)), 7, 4, rng,
                        d => course == 2 && d.y > .4f ? Mix(c, moss, .55f) : c, .12f);
                }
            CraftObject("Tulip bed and wall", s, root);
            Blocker("Garden wall", new Vector3(-7.75f,.35f,-17.35f), new Vector3(7.8f,.7f,.45f), 0f, Node("Wall collider", Vector3.zero, root));
        }

        // ---- Shafts of sun slanting through the western woods, and pollen hanging in them.
        static void BuildSunbeams(Transform root)
        {
            Vector3 light = GoldenSun * Vector3.forward;
            var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var width = new List<Vector2>(); var c = new List<Color>(); var t = new List<int>();
            var feet = new[]{ new Vector4(-15f,14f,2.6f,.75f), new Vector4(-11.5f,5.5f,1.8f,.55f), new Vector4(-16f,-3f,3.2f,.7f), new Vector4(-13.5f,-13f,2.2f,.6f),
                new Vector4(-6f,17.5f,2.8f,.6f), new Vector4(1.5f,20f,2.2f,.5f), new Vector4(-2.5f,5f,1.6f,.28f), new Vector4(-18f,8f,2.4f,.8f), new Vector4(-9f,-19f,2f,.5f),
                new Vector4(-7f,10.5f,2.2f,.55f), new Vector4(-10f,-6.5f,1.8f,.4f) };
            foreach (Vector4 foot in feet)
            {
                Vector3 bottom = new Vector3(foot.x, 0, foot.y), top = bottom - light * 34f;
                Color tint = Color.Lerp(ColorHex("FFD08A"), ColorHex("FFE9C0"), foot.w); tint.a = foot.w;
                int i = v.Count;
                foreach (var (at, along) in new[]{ (top, 0f), (bottom, 1f) })
                    foreach (float side in new[]{ -1f, 1f })
                    { v.Add(at); n.Add(light); uv.Add(new Vector2(side, along)); width.Add(new Vector2(foot.z * .55f, foot.z)); c.Add(tint); }
                t.AddRange(new[]{ i, i + 2, i + 1, i + 1, i + 2, i + 3 });
            }
            var mesh = new Mesh { name = "Sunbeams" };
            mesh.SetVertices(v); mesh.SetNormals(n); mesh.SetUVs(0, uv); mesh.SetUVs(1, width); mesh.SetColors(c); mesh.SetTriangles(t, 0);
            mesh.RecalculateBounds(); var bounds = mesh.bounds; bounds.Expand(8f); mesh.bounds = bounds;
            palette["Sunbeam"] = ShaderMaterial("Sunbeam", "CozyQuest/Sunbeam"); palette["Sunbeam"].SetFloat("_Intensity", .8f);
            var beams = MeshObject("Sunbeams", SaveMesh("Sunbeams", mesh), Vector3.zero, Vector3.one, "Sunbeam", root);
            var renderer = beams.GetComponent<MeshRenderer>(); renderer.shadowCastingMode = ShadowCastingMode.Off; renderer.receiveShadows = false;
        }
        static void BuildPollen(VillagePlayer player)
        {
            foreach (Transform stale in player.GetComponentsInChildren<Transform>(true))
                if (stale && stale.name == "Sunlit pollen") Object.DestroyImmediate(stale.gameObject);
            var go = new GameObject("Sunlit pollen");
            go.transform.SetParent(player.transform, false); go.transform.localPosition = new Vector3(-2f, 2.2f, 5f);
            var system = go.AddComponent<ParticleSystem>();
            var main = system.main;
            main.loop = true; main.prewarm = true; main.maxParticles = 320; main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = new ParticleSystem.MinMaxCurve(7f, 12f); main.startSpeed = new ParticleSystem.MinMaxCurve(.03f, .14f);
            main.startSize = new ParticleSystem.MinMaxCurve(.045f, .11f); main.gravityModifier = -.004f;
            main.startColor = new ParticleSystem.MinMaxGradient(ColorHex("FFD58C"), ColorHex("FFF1CF"));
            var emission = system.emission; emission.rateOverTime = 30f;
            var shape = system.shape; shape.shapeType = ParticleSystemShapeType.Box; shape.scale = new Vector3(34f, 4.5f, 26f);
            var noise = system.noise; noise.enabled = true; noise.strength = .22f; noise.frequency = .22f; noise.scrollSpeed = .08f;
            var fade = system.colorOverLifetime; fade.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(new[]{ new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
                new[]{ new GradientAlphaKey(0, 0), new GradientAlphaKey(.9f, .25f), new GradientAlphaKey(.9f, .7f), new GradientAlphaKey(0, 1) });
            fade.color = gradient;
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = ShaderMaterial("Glow mote", "CozyQuest/Glow mote");
            renderer.shadowCastingMode = ShadowCastingMode.Off; renderer.receiveShadows = false; renderer.renderMode = ParticleSystemRenderMode.Billboard;
        }
    }
}
