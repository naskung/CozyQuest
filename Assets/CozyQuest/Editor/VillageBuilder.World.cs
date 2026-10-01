using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using UnityEngine;
using static CozyQuest.Editor.Sculpt;

namespace CozyQuest.Editor
{
    // The streamed world past the village: 512 × 512 metres in 64-metre chunks (see WorldGrid), grown round the
    // wanderer by WorldStreamer from a chunk kit baked here in the village's own storybook style: trees and firs, a
    // stump, bushes, wildflower clusters, rocks and tiles of grass. Installing it takes down the meadow's boundary
    // walls and the painted land that used to stand past them.
    public static partial class VillageBuilder
    {
        const string WorldFolder = Root + "/World";

        static void InstallWorld(VillagePlayer player)
        {
            if (!parent || !player) return;
            // The meadow is no longer the edge of the map.
            foreach (Transform old in parent.GetComponentsInChildren<Transform>(true))
                if (old && (old.name == "Meadow boundary" || old.name == "Outer meadow" || old.name == "Outer woodland near" || old.name == "Outer woodland far"))
                    Object.DestroyImmediate(old.gameObject);
            ChunkKit kit = BuildChunkKit();
            Transform node = parent.Find("Streamed world");
            if (!node) node = Group("Streamed world");
            // The chunks, colliders and pools are made at run time; only the streamer itself is saved.
            for (int i = node.childCount - 1; i >= 0; i--) Object.DestroyImmediate(node.GetChild(i).gameObject);
            var streamer = node.GetComponent<WorldStreamer>() ?? node.gameObject.AddComponent<WorldStreamer>();
            var belt = player.GetComponent<PlayerToolbelt>();
            streamer.kit = kit; streamer.player = player;
            streamer.field = belt ? belt.field : Object.FindAnyObjectByType<MeadowFarming>();
            streamer.leafBurst = streamer.field ? streamer.field.clippings : null;
            BreakableRock villageRock = null;
            foreach (BreakableRock rock in parent.GetComponentsInChildren<BreakableRock>(true)) if (rock.chips) { villageRock = rock; break; }
            streamer.rockChips = villageRock ? villageRock.chips : null;
            EditorUtility.SetDirty(streamer);
            InstallEnvironment(node);
        }

        /// <summary>Puts the whole-map environment into the scene as it stands (Library/CozyQuestEnvironmentInstall.request):
        /// the system on the streamed world, the village's marks, the town rebuilt with its areas; then scans, previews the
        /// whole map and reports (Library/CozyQuestEnvironment.txt).</summary>
        [MenuItem("CozyQuest/Install whole-map environment")]
        public static void InstallEnvironmentMenu()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            Scene scene = SceneManager.GetActiveScene();
            if (scene.path != "Assets/Scenes/SampleScene.unity") scene = EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity");
            parent = GameObject.Find("Willowmere Village")?.transform;
            if (!parent) { Debug.LogError("CozyQuest: no village to give an environment; build it first."); return; }
            LoadPalette();
            if (!palette.ContainsKey(CraftMat)) CraftMaterials();
            Transform node = parent.Find("Streamed world");
            if (node) InstallEnvironment(node);
            BuildTown();
            RebindEnvironmentLights();
            EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene); AssetDatabase.SaveAssets();
            EnvironmentPreview.ScanAndReport();
            File.WriteAllText("Library/CozyQuestEnvironmentInstall.result", File.ReadAllText("Library/CozyQuestEnvironment.txt"));
        }

        // The environment over the whole map (EnvironmentSystem, on the streamed world): the village meadow marked as
        // ground of its own and laid out by hand, and whatever the village has past its meadow (the lanes out of it, the
        // mine's hill, the hedges, the highland) marked hand-made too, so the wild keeps off it. The town marks its own
        // areas (VillageBuilder.Town). Everything else is found by the system's scan.
        static void InstallEnvironment(Transform node)
        {
            var env = node.GetComponent<EnvironmentSystem>();
            // New, or still on the first draft's centred area: the streamed ground is the world as it has always been (the
            // eight chunks of 64 m from −288 to 224 each way). Widen it in the Inspector to widen the world.
            if (!env || env.streamedArea == Rect.MinMaxRect(-256f, -256f, 256f, 256f))
            {
                if (!env) env = node.gameObject.AddComponent<EnvironmentSystem>();
                env.streamedArea = Rect.MinMaxRect(-288f, -288f, 224f, 224f);
            }
            var field = Object.FindAnyObjectByType<MeadowFarming>();
            if (field && field.meadow)
            {
                GameObject meadow = field.meadow.gameObject;
                var ground = meadow.GetComponent<EnvironmentGround>() ?? meadow.AddComponent<EnvironmentGround>();
                ground.ownsGround = true; ground.extent = field.meadow.bounds;
                var area = meadow.GetComponent<EnvironmentArea>() ?? meadow.AddComponent<EnvironmentArea>();
                // The starter clearing is the first part of Willowmere, not a separate ruleset.  Its paths, houses,
                // plots and water still mark their own exclusions; the rest shares the town's settlement rules.
                area.kind = EnvironmentAreaKind.Settlement; area.label = "Willowmere village meadow"; area.boxes = new[]{ field.meadow.bounds };
                EditorUtility.SetDirty(ground); EditorUtility.SetDirty(area);
            }
            Transform holder = parent.Find("Environment areas") ?? Group("Environment areas");
            var around = holder.GetComponent<EnvironmentArea>() ?? holder.gameObject.AddComponent<EnvironmentArea>();
            around.kind = EnvironmentAreaKind.Handmade; around.label = "village surroundings"; around.boxes = VillageKeepOut(node);
            EditorUtility.SetDirty(around);
            env.Scan();
            EditorUtility.SetDirty(env);
        }

        // Whatever the village already has past its meadow (the lanes leaving it, the mine's hill, the hedges): chunk
        // (0, 0) grows nothing there.
        // The town is not the village's: it marks its own areas.
        static bool InTownGroup(Transform t) { Transform town = parent.Find(TownGroup); return town && t.IsChildOf(town); }
        static Bounds[] VillageKeepOut(Transform streamer)
        {
            var areas = new List<Bounds>();
            var names = new List<string>();
            foreach (MeshRenderer renderer in parent.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (renderer.transform.IsChildOf(streamer) || renderer.GetComponentInParent<VillagePlayer>() || renderer.GetComponentInParent<Canvas>() || InTownGroup(renderer.transform)) continue;
                Bounds b = renderer.bounds;
                bool past = b.max.x > 23.8f || b.min.x < -23.8f || b.max.z > 23.8f || b.min.z < -23.8f;
                // The meadow floor, the soil under it and the sunbeams span the whole village and are not in the way.
                if (!past || b.size.x > 40f || b.size.z > 40f || b.max.y < -.2f) continue;
                b.center = new Vector3(b.center.x, 0f, b.center.z); b.size = new Vector3(b.size.x, 4f, b.size.z);
                areas.Add(b); names.Add(renderer.name);
            }
            foreach (Collider solid in parent.GetComponentsInChildren<Collider>(true))
            {
                if (solid.transform.IsChildOf(streamer) || solid.GetComponentInParent<VillagePlayer>() || solid.isTrigger || InTownGroup(solid.transform)) continue;
                Bounds b = solid.bounds;
                bool past = b.max.x > 23.8f || b.min.x < -23.8f || b.max.z > 23.8f || b.min.z < -23.8f;
                if (!past || b.size.x > 40f || b.size.z > 40f || b.max.y < -.2f) continue;
                b.center = new Vector3(b.center.x, 0f, b.center.z); b.size = new Vector3(b.size.x, 4f, b.size.z);
                areas.Add(b); names.Add(solid.name);
            }
            Debug.Log("CozyQuest: the village keeps " + areas.Count + " areas past its meadow clear of the wild: " + string.Join(", ", names));
            return areas.ToArray();
        }

        // ---- The chunk kit.
        static ChunkKit BuildChunkKit()
        {
            if (!AssetDatabase.IsValidFolder(WorldFolder)) AssetDatabase.CreateFolder(Root, "World");
            string path = WorldFolder + "/Chunk kit.asset";
            var kit = AssetDatabase.LoadAssetAtPath<ChunkKit>(path);
            if (!kit) { kit = ScriptableObject.CreateInstance<ChunkKit>(); AssetDatabase.CreateAsset(kit, path); }
            const int kinds = 8;
            kit.trees = new Mesh[kinds]; kit.farTrees = new Mesh[kinds]; kit.treeHeights = new float[kinds];
            for (int i = 0; i < kinds; i++)
            {
                // Cozy Crafted (VillageBuilder.CozyCrafted.cs), like the village's own trees.
                var near = Crafted(300 + i); var far = Crafted(300 + i);
                WildTree(near, i, new System.Random(300 + i * 17), true);
                WildTree(far, i, new System.Random(300 + i * 17), false);
                kit.trees[i] = SaveMesh("Wild tree " + i, near.Build("Wild tree " + i));
                kit.farTrees[i] = SaveMesh("Wild tree afar " + i, far.Build("Wild tree afar " + i));
                kit.treeHeights[i] = kit.trees[i].bounds.max.y;
            }
            kit.stump = SaveMesh("Wild stump", WildStump());
            kit.bushes = new Mesh[3];
            for (int i = 0; i < kit.bushes.Length; i++) kit.bushes[i] = SaveMesh("Wild bush " + i, WildBush(i));
            kit.flowers = new Mesh[4];
            for (int i = 0; i < kit.flowers.Length; i++) kit.flowers[i] = SaveMesh("Wildflowers " + i, Wildflowers(i));
            kit.tufts = new Mesh[3];
            for (int i = 0; i < kit.tufts.Length; i++) kit.tufts[i] = SaveMesh("Wild tuft " + i, TallTuft(i));
            kit.pebbles = new Mesh[2];
            for (int i = 0; i < kit.pebbles.Length; i++) kit.pebbles[i] = SaveMesh("Wild pebbles " + i, Pebbles(i));
            kit.rocks = new Mesh[3];
            for (int i = 0; i < kit.rocks.Length; i++) kit.rocks[i] = SaveMesh("Wild rock " + i, WildRock(i));
            kit.grassTiles = new Mesh[4];
            for (int i = 0; i < kit.grassTiles.Length; i++) { kit.grassTiles[i] = SaveMesh("Wild grass " + i, GrassTile(i)); Leaning(kit.grassTiles[i], .06f, 1.5f); }
            // The ten wild berry bushes, laden and bare (VillageBuilder.Survival.cs).
            BuildBerryKit(kit);
            // With Kenney's Nature Kit in the project, the trees, bushes, rocks, flowers, grass and woodland floor are its.
            if (NatureReady()) KenneyChunkKit(kit);

            kit.ground = AssetDatabase.LoadAssetAtPath<Material>(Root + "/Materials/Meadow weave.mat");
            if (!kit.ground) kit.ground = VertexMaterial("Meadow weave");
            // Lit like the meadow ground it stands on (Storybook lit, taking the whole season's colour), so blades read as
            // a soft texture over the ground, not as dark marks on it.
            kit.grass = ShaderMaterial("Wild grass", "CozyQuest/Storybook lit");
            kit.grass.SetColor("_BaseColor", Color.white); kit.grass.SetFloat("_Gloss", 0f); kit.grass.SetFloat("_Wrap", .5f);
            kit.grass.SetFloat("_Rim", .08f); kit.grass.SetFloat("_Glow", .15f); kit.grass.SetFloat("_Seasonal", 1f); kit.grass.SetFloat("_Wind", 1f);
            kit.flora = ShaderMaterial("Wild foliage", "CozyQuest/Wild foliage");
            // Lit like the orchard crowns in the village.
            kit.flora.SetColor("_BaseColor", Color.white); kit.flora.SetFloat("_Gloss", 0f); kit.flora.SetFloat("_Wrap", .5f);
            kit.flora.SetFloat("_Rim", .22f); kit.flora.SetFloat("_Glow", .4f); kit.flora.SetFloat("_Seasonal", .5f); kit.flora.SetFloat("_SeeThrough", 1f); kit.flora.SetFloat("_Wind", 1f);
            kit.stone = AssetDatabase.LoadAssetAtPath<Material>(Root + "/Materials/" + CraftMat + ".mat");
            EditorUtility.SetDirty(kit.grass); EditorUtility.SetDirty(kit.flora); EditorUtility.SetDirty(kit);
            // The storybook restyle: the kit's trees, bushes, rocks and woodland floor from the Stylized Nature MegaKit
            // (VillageBuilder.WildKit.cs), in the Wild kit material.
            StorybookWildKit(kit);
            return kit;
        }

        // A broadleaf in one of the village's six crowns (three greens, three autumn), or a fir. Its foot is at the origin.
        // Up close it has seven lobes and a crunchy edge of small leafy clumps; afar, three plain lobes.
        static void WildTree(Sculpt s, int variant, System.Random rng, bool detailed)
        {
            Color bark = Hex("6E4B34"), barkLight = Hex("8A6444");
            s.At(Matrix4x4.identity);
            if (variant >= 6)
            {
                // A fir: a short trunk and stacked, drooping tiers; the second kind darker and taller.
                float tall = variant == 7 ? 1.15f : 1f;
                s.Lathe(new[]{ V(.22f, 0f), V(.17f, 1f), V(0f, 1.3f) }, detailed ? 7 : 5, (t, a) => Mix(bark, barkLight, t));
                Color deep = Hex(variant == 7 ? "1F4632" : "26513A"), light = Hex(variant == 7 ? "3F7348" : "4F8454");
                int tiers = detailed ? 4 : 2;
                for (int tier = 0; tier < tiers; tier++)
                {
                    float k = tier / (float)(tiers - 1);
                    float y = (1f + k * 3.15f) * tall, r = (1.7f - k * 1.08f) * (variant == 7 ? .92f : 1f);
                    s.Lathe(new[]{ V(0f, y - .1f), V(r, y), V(r * .72f, y + .3f), V(0f, y + 1.5f * tall) }, detailed ? 9 : 6,
                        (t, a) => Mix(deep, light, t * .8f + .1f * Mathf.Sin(a * 3f)), detailed ? .12f : 0f, rng.Next());
                }
                return;
            }
            Color[] tones = Canopies[variant];
            Color shade = tones[0], body = tones[1], tip = tones[2];
            s.Lathe(new[]{ V(.32f, 0f), V(.21f, .6f), V(.18f, 2f), V(.08f, 2.9f) }, detailed ? 8 : 6, (t, a) => Mix(bark, barkLight, t));
            // Layered foliage, as the village's broadleaves: tiers of chunky leaf cushions, each dark underneath and sunlit on
            // top, narrowing upwards. Afar, fewer tiers and lobes make the same shape.
            int layers = detailed ? 3 : 2;
            for (int tier = 0; tier < layers; tier++)
            {
                float k = tier / (float)(layers - 1);
                float y = Mathf.Lerp(2.8f, 4.5f, k), radius = Mathf.Lerp(1.95f, .95f, k);
                Color under = Mix(shade, body, Mathf.Lerp(.3f, .8f, k)), sun = Mix(body, tip, .45f + .4f * k);
                s.Pillow(new Vector3(Range(rng, -.1f, .1f), y, Range(rng, -.1f, .1f)), new Vector3(radius * .78f, .55f - .12f * k, radius * .78f), 2.3f, 9, 5, d => d.y > .3f ? sun : under);
                if (tier == layers - 1) continue;
                int lobes = detailed ? (tier == 0 ? 7 : 5) : 4;
                float turn = Range(rng, 0f, 6.28f);
                for (int i = 0; i < lobes; i++)
                {
                    float angle = turn + i * Mathf.PI * 2f / lobes, reach = radius * Range(rng, .72f, .9f), r = Range(rng, .6f, .78f) * (1f - .2f * k);
                    s.Pillow(new Vector3(Mathf.Cos(angle) * reach, y + Range(rng, -.15f, .12f), Mathf.Sin(angle) * reach), new Vector3(r, r * .68f, r), 2.3f, 8, 5, d => d.y > .25f ? sun : under);
                }
            }
        }
        static Mesh WildStump()
        {
            var s = Crafted(1651);
            Color bark = Hex("6E4B34"), barkLight = Hex("8A6444"), heart = Hex("D4AE78"), ring = Hex("B48A58");
            s.Lathe(new[]{ V(.36f, 0f), V(.31f, .07f), V(.29f, .3f), V(.28f, .36f), V(.16f, .37f), V(0f, .372f) }, 9,
                (t, a) => t > .85f ? heart : t > .7f ? ring : Mix(bark, barkLight, .5f + .5f * Mathf.Sin(a * 5f)));
            return s.Build("Wild stump");
        }
        // A green bush, a dark one with red berries, and one turning russet.
        static Mesh WildBush(int variant)
        {
            var s = Crafted(1741); var rng = new System.Random(911 + variant * 7);
            string[][] tones = { new[]{ "2F6A36", "5E9A3E", "A5CB5E" }, new[]{ "24503A", "3E7A45", "7FAE56" }, new[]{ "8E2E1E", "C9502A", "EF8A46" } };
            Color dark = Hex(tones[variant][0]), body = Hex(tones[variant][1]), tip = Hex(tones[variant][2]);
            int lobes = 5 + rng.Next(3);
            for (int i = 0; i < lobes; i++)
            {
                float around = i * Mathf.PI * 2f / lobes + Range(rng, 0f, 1f), reach = Range(rng, .2f, .45f);
                var centre = new Vector3(Mathf.Cos(around) * reach, Range(rng, .35f, .6f), Mathf.Sin(around) * reach);
                s.Blob(centre, new Vector3(.46f, .38f, .46f) * Range(rng, .75f, 1.15f), 10, 6, rng, d => Mix(dark, Mix(body, tip, Mathf.Clamp01(d.y)), Mathf.Clamp01(d.y * .7f + .6f)), .12f);
            }
            if (variant == 1)
                for (int i = 0; i < 12; i++)
                {
                    var dir = new Vector3(Range(rng, -1f, 1f), Range(rng, 0f, 1f), Range(rng, -1f, 1f)).normalized;
                    s.Blob(new Vector3(dir.x * .72f, .5f + dir.y * .45f, dir.z * .72f), Vector3.one * .05f, 6, 4, rng, d => Hex("C8323A", .4f), 0f);
                }
            return s.Build("Wild bush");
        }
        // A handful of wildflowers on thin stems: daisies, pink campion, blue cornflowers or buttercups.
        static Mesh Wildflowers(int variant)
        {
            var s = new Sculpt(); var rng = new System.Random(515 + variant * 29);
            string[] petals = { "FFFBEE", "F58FAE", "93B4F2", "FFD95C" }, hearts = { "F2C43C", "FFE07A", "FFF2B8", "E8A032" };
            Color petal = Hex(petals[variant]), heart = Hex(hearts[variant]), stem = Hex("4F7F36"), leaf = Hex("5E9444");
            int count = 6 + rng.Next(5);
            for (int i = 0; i < count; i++)
            {
                var foot = new Vector3(Range(rng, -.36f, .36f), 0f, Range(rng, -.36f, .36f));
                float h = Range(rng, .2f, .42f), lean = Range(rng, -.05f, .05f);
                Vector3 top = foot + new Vector3(lean, h, -lean);
                Vector3 side = new Vector3(.009f, 0f, .009f);
                s.Facet(foot - side, top, foot + side, stem); s.Facet(foot + side, top, foot - side, stem);
                float size = Range(rng, .085f, .115f), turn = Range(rng, 0f, 6.3f);
                for (int p = 0; p < 5; p++)
                {
                    float a = turn + p * Mathf.PI * 2f / 5f;
                    Vector3 edgeA = top + new Vector3(Mathf.Cos(a - .3f), .15f, Mathf.Sin(a - .3f)) * size, edgeB = top + new Vector3(Mathf.Cos(a + .3f), .15f, Mathf.Sin(a + .3f)) * size;
                    Vector3 tipAt = top + new Vector3(Mathf.Cos(a), .25f, Mathf.Sin(a)) * size * 1.5f;
                    s.Facet(top, edgeA, tipAt, petal); s.Facet(top, tipAt, edgeB, petal);
                    s.Facet(tipAt, edgeA, top, petal); s.Facet(edgeB, tipAt, top, petal);
                }
                s.Blob(top + Vector3.up * .012f, new Vector3(.018f, .012f, .018f), 6, 3, rng, d => heart, 0f);
                // A leaf at the stem's foot.
                float yaw = Range(rng, 0f, 6.3f);
                Vector3 out1 = new Vector3(Mathf.Cos(yaw), 0f, Mathf.Sin(yaw));
                Vector3 across = Vector3.Cross(Vector3.up, out1) * .025f;
                Vector3 leafTip = foot + out1 * .12f + Vector3.up * .07f;
                s.Facet(foot + across, leafTip, foot - across + Vector3.up * .02f, leaf); s.Facet(foot - across + Vector3.up * .02f, leafTip, foot + across, leaf);
            }
            return SoftNormals(s.Build("Wildflowers"), .6f);
        }
        // A tuft of long grass: lush, deep green, or sun-dried gold.
        static Mesh TallTuft(int variant)
        {
            var s = new Sculpt(); var rng = new System.Random(733 + variant * 41);
            string[][] tones = { new[]{ "5E9A3E", "A8CF62" }, new[]{ "4E8438", "8FBE55" }, new[]{ "9E9A48", "E0D98A" } };
            Color root = Hex(tones[variant][0]), tip = Hex(tones[variant][1]);
            int blades = 12 + rng.Next(6);
            for (int b = 0; b < blades; b++)
            {
                float around = Range(rng, 0f, Mathf.PI * 2f);
                var outward = new Vector3(Mathf.Cos(around), 0f, Mathf.Sin(around));
                Vector3 foot = outward * Range(rng, 0f, .14f);
                float tall = Range(rng, .34f, .62f), bend = Range(rng, .25f, .55f);
                Vector3 wide = Vector3.Cross(Vector3.up, outward) * Range(rng, .02f, .035f);
                Vector3 middle = foot + outward * tall * bend * .35f + Vector3.up * tall * .55f;
                Vector3 top = foot + outward * tall * bend + Vector3.up * tall;
                Color mid = Mix(root, tip, .55f);
                int a0 = s.Point(foot - wide, root), a1 = s.Point(foot + wide, root), m0 = s.Point(middle - wide * .7f, mid), m1 = s.Point(middle + wide * .7f, mid), t = s.Point(top, tip);
                s.Triangle(a0, m0, m1); s.Triangle(a0, m1, a1); s.Triangle(m0, t, m1);
                int b0 = s.Point(foot - wide, root), b1 = s.Point(foot + wide, root), n0 = s.Point(middle - wide * .7f, mid), n1 = s.Point(middle + wide * .7f, mid), u = s.Point(top, tip);
                s.Triangle(b0, n1, n0); s.Triangle(b0, b1, n1); s.Triangle(n0, n1, u);
            }
            return SoftNormals(s.Build("Wild tuft"), .55f);
        }
        // Three to five little stones in the grass.
        static Mesh Pebbles(int variant)
        {
            var s = Crafted(2521, false); var rng = new System.Random(2027 + variant * 5);
            Color grey = Hex("8E8B84", .12f), dark = Hex("6B6862", .08f), warm = Hex("A39A86", .1f);
            int count = 3 + rng.Next(3);
            for (int i = 0; i < count; i++)
            {
                float r = Range(rng, .05f, .12f);
                var at = new Vector3(Range(rng, -.35f, .35f), r * .35f, Range(rng, -.35f, .35f));
                Color c = i % 3 == 0 ? warm : grey;
                s.Pillow(at, new Vector3(r, r * .6f, r * Range(rng, .8f, 1.2f)), 2.4f, 8, 5, d => d.y < -.2f ? dark : c);
            }
            return s.Build("Wild pebbles");
        }
        // Thin things lit mostly from above, like the ground they stand on: soft, never dark edge-on.
        static Mesh SoftNormals(Mesh mesh, float lift)
        {
            var normals = mesh.normals;
            for (int i = 0; i < normals.Length; i++) normals[i] = Vector3.Lerp(normals[i], Vector3.up, lift).normalized;
            mesh.normals = normals;
            return mesh;
        }
        // Grey boulders of two or three lumps with a little moss on top, like the meadow's rocks.
        static Mesh WildRock(int variant)
        {
            var s = Crafted(2751); var rng = new System.Random(4411 + variant * 13);
            Color grey = Hex("75736E", .14f), light = Hex("8E8B84", .14f), dark = Hex("55534E", .08f), moss = Hex("5E7E3A", .04f);
            int lumps = 2 + variant % 2;
            for (int i = 0; i < lumps; i++)
            {
                float r = Range(rng, .32f, .5f) * (i == 0 ? 1.2f : .8f), a = Range(rng, 0f, 6.28f);
                Vector3 c = i == 0 ? Vector3.zero : new Vector3(Mathf.Cos(a) * .45f, 0f, Mathf.Sin(a) * .45f);
                s.Pillow(c + Vector3.up * r * .55f, new Vector3(r, r * .7f, r * Range(rng, .8f, 1.1f)), 2.4f, 12, 8,
                    d => d.y > .85f && (int)(d.x * 10f) % 4 == 0 ? moss : d.y > .5f ? light : d.y < -.1f ? dark : grey);
            }
            return s.Build("Wild rock");
        }
        // An eight-metre square of grass blades, centred on the origin: three greens, darker at the root.
        static Mesh GrassTile(int variant)
        {
            var s = new Sculpt(); var rng = new System.Random(8080 + variant * 101);
            Color[] shades = { Hex("7BB04A"), Hex("9CC35A"), Hex("6E9E48") };
            float half = ChunkLayout.GrassTile * .5f;
            int clumps = Mathf.RoundToInt(ChunkLayout.GrassTile * ChunkLayout.GrassTile * .95f);
            for (int i = 0; i < clumps; i++)
            {
                var at = new Vector3(Range(rng, -half, half), 0f, Range(rng, -half, half));
                Color shade = shades[rng.Next(shades.Length)];
                Color root = Shade(shade, .8f), tipColour = Mix(shade, Hex("D8E08A"), .22f);
                float yaw = Range(rng, 0f, 360f) * Mathf.Deg2Rad, height = .16f + Range(rng, 0f, .2f);
                for (int b = 0; b < 3; b++)
                {
                    float around = yaw + b * Mathf.PI * 2f / 3f + Range(rng, -.45f, .45f);
                    var outward = new Vector3(Mathf.Cos(around), 0f, Mathf.Sin(around));
                    Vector3 wide = Vector3.Cross(Vector3.up, outward) * (.028f + Range(rng, 0f, .024f));
                    float tall = height * (.65f + Range(rng, 0f, .7f));
                    Vector3 foot = at + outward * Range(rng, 0f, .1f);
                    Vector3 tip = foot + new Vector3(outward.x * tall * .5f, tall, outward.z * tall * .5f);
                    // Both faces, each with its own points so they light apart.
                    s.Triangle(s.Point(foot - wide, root), s.Point(tip, tipColour), s.Point(foot + wide, root));
                    s.Triangle(s.Point(foot + wide, root), s.Point(tip, tipColour), s.Point(foot - wide, root));
                }
            }
            return SoftNormals(s.Build("Wild grass"), .8f);
        }
    }
}
