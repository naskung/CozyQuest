using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace CozyQuest.Editor
{
    // ---- An empty map (2026-10-01): Manas asked for the whole map to go, and the 512 m streamed world with it, before the
    // new village is built. Everything drawn as the map goes — the village, the homestead, the highland, the brook and the
    // pond, the town and its townsfolk, the well and the market stall, the trees, rocks and props, the leftover solid boxes,
    // the drinking places and the environment's marks. What plays stays: the wanderer, the HUD, the farm, the build world,
    // the clock and the light, the weather, the wildlife, the map camera, what lies on the ground, the villagers and the
    // animals. Left: one level square of plain meadow, 64 m across, the whole of the world (the streamed chunks cover only
    // it and grow nothing on it; their walls stand at its edges).
    // CozyQuest → Clear the map (empty ground), or Library/CozyQuestClearMap.request; the same with "dry" as the request's
    // text only reports what it would keep and take away (Library/CozyQuestClearMap.txt). A copy of the scene as it was is
    // kept first (Assets/Scenes/Backups).
    public static partial class VillageBuilder
    {
        const string ClearBackup = "Assets/Scenes/Backups/SampleScene (before clearing the map).unity";
        /// <summary>The empty map's side, in metres.</summary>
        public const float EmptyMapSize = 64f;
        // The village's groups that are play, not map, kept by name (the wanderer is kept by what it is).
        static readonly string[] PlayGroups =
        {
            "Village HUD", "EventSystem", "Meadow farming", "Village clock", "Fishing gear", "Built things", "Map camera", "Wildlife", "Weather",
            "Ground items", "Streamed world", "Ground surfaces", "Landscape", VillagersGroup, CreaturesGroup, "Cottage arrival", "Garden arrival", "Mine arrival",
        };

        [MenuItem("CozyQuest/Clear the map (empty ground)")]
        public static void ClearMapMenu() => ClearMap(false);

        static void ClearMap(bool dry)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            void Fail(string why) { File.WriteAllText("Library/CozyQuestClearMap.result", "FAIL: " + why + "\n"); Debug.LogError("CozyQuest: " + why); }
            Scene scene = SceneManager.GetActiveScene();
            if (scene.path != "Assets/Scenes/SampleScene.unity") scene = EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity");
            parent = GameObject.Find("Willowmere Village")?.transform;
            if (!parent) { Fail("no village in the scene"); return; }
            var player = Object.FindAnyObjectByType<VillagePlayer>();
            var report = new StringBuilder(dry ? "DRY RUN: nothing changed\n" : "");
            var gone = new List<Transform>();
            report.AppendLine("KEPT");
            foreach (Transform child in parent)
            {
                bool play = (player && child == player.transform) || System.Array.IndexOf(PlayGroups, child.name) >= 0;
                if (play) report.AppendLine("  " + child.name);
                else gone.Add(child);
            }
            // In the landscape only the meadow (the ground) stays.
            Transform landscape = parent.Find("Landscape");
            var landscapeGone = new List<Transform>();
            if (landscape) foreach (Transform child in landscape) if (child.name != "Village meadow") landscapeGone.Add(child);
            report.AppendLine("TAKEN AWAY");
            foreach (Transform t in gone) report.AppendLine("  " + t.name + " (" + t.GetComponentsInChildren<Renderer>(true).Length + " renderers, " + t.GetComponentsInChildren<Collider>(true).Length + " colliders)");
            foreach (Transform t in landscapeGone) report.AppendLine("  Landscape/" + t.name);
            var env = Object.FindAnyObjectByType<EnvironmentSystem>();
            if (env) report.AppendLine("WORLD was " + env.worldBounds + " in chunks of " + env.chunkSize + " m (streamed ground " + env.streamedGround + ", " + env.streamedArea + ")");
            if (dry)
            {
                File.WriteAllText("Library/CozyQuestClearMap.txt", report.ToString());
                File.WriteAllText("Library/CozyQuestClearMap.result", "PASS: dry run, " + gone.Count + " groups would go\n");
                return;
            }

            // A copy of the scene as it was (a later run keeps the first copy).
            if (!AssetDatabase.IsValidFolder("Assets/Scenes/Backups")) AssetDatabase.CreateFolder("Assets/Scenes", "Backups");
            if (!File.Exists(ClearBackup)) { EditorSceneManager.SaveScene(scene); AssetDatabase.CopyAsset(scene.path, ClearBackup); }
            LoadPalette();
            foreach (Transform t in gone) if (t) Object.DestroyImmediate(t.gameObject);
            foreach (Transform t in landscapeGone) if (t) Object.DestroyImmediate(t.gameObject);

            // The ground: the meadow, 64 m square, its top level with y 0, plain grass in the meadow's own tones.
            MeadowFarming field = player && player.GetComponent<PlayerToolbelt>() ? player.GetComponent<PlayerToolbelt>().field : Object.FindAnyObjectByType<MeadowFarming>();
            Transform meadow = landscape ? landscape.Find("Village meadow") : null;
            if (!meadow && field && field.meadow) meadow = field.meadow.transform;
            if (!meadow) { Fail("no meadow to stand on"); return; }
            meadow.localPosition = new Vector3(0f, -.45f, 0f); meadow.localRotation = Quaternion.identity; meadow.localScale = new Vector3(EmptyMapSize, .9f, EmptyMapSize);
            var box = meadow.GetComponent<BoxCollider>() ?? meadow.gameObject.AddComponent<BoxCollider>();
            box.center = Vector3.zero; box.size = Vector3.one; box.enabled = true;
            var filter = meadow.GetComponent<MeshFilter>() ?? meadow.gameObject.AddComponent<MeshFilter>();
            var look = meadow.GetComponent<MeshRenderer>() ?? meadow.gameObject.AddComponent<MeshRenderer>();
            filter.sharedMesh = SaveMesh("Empty ground", EmptyGroundMesh());
            if (!palette.ContainsKey("Meadow weave")) palette["Meadow weave"] = AssetDatabase.LoadAssetAtPath<Material>(Root + "/Materials/Meadow weave.mat");
            look.sharedMaterial = palette["Meadow weave"]; look.enabled = true;
            look.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; look.receiveShadows = true;
            // The meadow is all the world there is: nothing grows on it.
            foreach (EnvironmentArea area in meadow.GetComponents<EnvironmentArea>()) { area.kind = EnvironmentAreaKind.Handmade; area.boxes = new Bounds[0]; area.label = "empty map"; EditorUtility.SetDirty(area); }
            if (!meadow.GetComponent<EnvironmentArea>()) { var area = meadow.gameObject.AddComponent<EnvironmentArea>(); area.kind = EnvironmentAreaKind.Handmade; area.label = "empty map"; }
            var ground = meadow.GetComponent<EnvironmentGround>() ?? meadow.gameObject.AddComponent<EnvironmentGround>();
            ground.ownsGround = true; ground.extent = new Bounds(Vector3.zero, new Vector3(EmptyMapSize, 0f, EmptyMapSize)); EditorUtility.SetDirty(ground);

            // The 512 m streamed world goes: the world is the meadow, in four chunks, and nothing streams past it.
            if (env)
            {
                env.streamedGround = false;
                env.streamedArea = Rect.MinMaxRect(-EmptyMapSize * .5f, -EmptyMapSize * .5f, EmptyMapSize * .5f, EmptyMapSize * .5f);
                env.chunkSize = 32;
                env.Scan();
                EnvironmentPreview.Clear(env);
                EditorUtility.SetDirty(env);
                report.AppendLine("WORLD now " + env.worldBounds + " in " + (env.chunkMax.x - env.chunkMin.x + 1) + " x " + (env.chunkMax.y - env.chunkMin.y + 1) + " chunks of " + env.chunkSize + " m");
            }

            // What pointed at the old map is let go: the farm's protected ground and grass, the well, where the hammer may
            // not build, the footsteps' surfaces, the daylight's sunbeams and lamps.
            if (field)
            {
                field.protectedGround = new Bounds[0]; field.grassCarpets = new MeshFilter[0]; field.tufts = new Transform[0]; field.well = null;
                // Only the farm's own pool of plots stays (the kitchen garden's beds went with the garden).
                var plots = new List<FarmPlot>(); foreach (FarmPlot plot in field.plots) if (plot) plots.Add(plot);
                field.plots = plots.ToArray();
                EditorUtility.SetDirty(field);
            }
            var world = Object.FindAnyObjectByType<BuildWorld>();
            if (world) { world.keepClear = new Bounds[0]; EditorUtility.SetDirty(world); }
            var surfaces = Object.FindAnyObjectByType<VillageGround>();
            if (surfaces) { surfaces.patches = new VillageGround.Patch[0]; EditorUtility.SetDirty(surfaces); }
            var daylight = Object.FindAnyObjectByType<VillageDaylight>();
            if (daylight)
            {
                daylight.sunbeams = null;
                var lamps = new List<Light>(); foreach (Light l in daylight.lamps) if (l) lamps.Add(l);
                daylight.lamps = lamps.ToArray(); EditorUtility.SetDirty(daylight);
            }
            var map = Object.FindAnyObjectByType<WorldMap>();
            if (map)
            {
                var places = new List<Transform>(); var keys = new List<string>(); var pins = new List<RectTransform>();
                for (int i = 0; i < map.places.Length; i++)
                    if (map.places[i]) { places.Add(map.places[i]); if (i < map.placeKeys.Length) keys.Add(map.placeKeys[i]); if (i < map.pins.Length) pins.Add(map.pins[i]); }
                    else if (i < map.pins.Length && map.pins[i]) map.pins[i].gameObject.SetActive(false);
                map.places = places.ToArray(); map.placeKeys = keys.ToArray(); map.pins = pins.ToArray(); EditorUtility.SetDirty(map);
            }
            // The wanderer starts in the middle of it.
            if (player) { player.transform.position = new Vector3(0f, .05f, 0f); player.transform.rotation = Quaternion.identity; EditorUtility.SetDirty(player.transform); }
            var follow = Object.FindAnyObjectByType<VillageCamera>();
            if (follow) follow.Snap();
            Physics.SyncTransforms();

            EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene); AssetDatabase.SaveAssets();
            report.AppendLine("GROUND " + EmptyMapSize + " x " + EmptyMapSize + " m of plain meadow at y 0; the wanderer in its middle; backup " + ClearBackup);
            File.WriteAllText("Library/CozyQuestClearMap.txt", report.ToString());
            File.WriteAllText("Library/CozyQuestClearMap.result", "PASS: map cleared, " + gone.Count + " groups taken away\n");
            Debug.Log("CozyQuest: the map is cleared.\n" + report);
        }

        // One flat square, its top at the meadow box's top (local y .5), in the meadow's own tones, half a metre a step.
        static Mesh EmptyGroundMesh()
        {
            var s = new Sculpt();
            const float step = .5f;
            int n = Mathf.RoundToInt(EmptyMapSize / step);
            var ids = new int[n + 1, n + 1];
            for (int i = 0; i <= n; i++)
                for (int k = 0; k <= n; k++)
                {
                    float u = i / (float)n - .5f, v = k / (float)n - .5f;
                    ids[i, k] = s.Point(new Vector3(u, .5f, v), MeadowTone(u * EmptyMapSize, v * EmptyMapSize));
                }
            for (int i = 0; i < n; i++) for (int k = 0; k < n; k++) s.Quad(ids[i, k], ids[i, k + 1], ids[i + 1, k + 1], ids[i + 1, k]);
            Mesh mesh = s.Build("Empty ground");
            var normals = new Vector3[mesh.vertexCount];
            for (int i = 0; i < normals.Length; i++) normals[i] = Vector3.up;
            mesh.normals = normals;
            return mesh;
        }
    }
}
