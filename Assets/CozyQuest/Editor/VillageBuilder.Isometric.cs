using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace CozyQuest.Editor
{
    // ---- The isometric village look (2026-09-30). Manas (Thai) asked for the whole game to read as a warm, detailed
    // fantasy village seen from a high isometric camera: orthographic, 50–60° down, far enough out to see houses, the market,
    // the fields, the brook and the paths at once, following softly, with a zoom that goes out far enough for building;
    // warm afternoon light, soft shadows, occlusion and a warm grade; trees and roofs thinning out over the wanderer; nature
    // that is soft rather than boxy and sways in the wind. This pass puts all of that in place without touching play:
    //   the camera, sun, sky fill, haze and grade (ConfigureVillageLighting, VillageCamera);
    //   the materials' switches: roofs, walls and props thin out over the wanderer (Storybook craft), leaves and grass lean
    //   in the wind (Wild foliage, Orchard foliage, Wild grass, Storybook foliage), the sunbeams only a hint;
    //   ambient occlusion a little deeper for the higher view;
    //   the nature rebuilt by the Kenney pass (clumped crowns, soft firs and rocks, wind in the models), which checks that
    //   nothing about play changed, and the chunk kit's grass tiles given their lean;
    //   review shots (Library/CozyQuestShots/iso-*.png).
    // Menu CozyQuest → Isometric village look, or Library/CozyQuestIso.request (result in Library/CozyQuestIso.result).
    public static partial class VillageBuilder
    {
        [MenuItem("CozyQuest/Isometric village look")]
        public static void IsometricLookMenu()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            Scene scene = SceneManager.GetActiveScene();
            if (scene.path != "Assets/Scenes/SampleScene.unity") scene = EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity");
            parent = GameObject.Find("Willowmere Village")?.transform;
            if (!parent) { File.WriteAllText("Library/CozyQuestIso.result", "FAIL: no village in the scene\n"); return; }
            LoadPalette();
            if (!palette.ContainsKey(CraftMat)) CraftMaterials();
            var report = new StringBuilder();
            ConfigureVillageLighting();
            report.AppendLine("Camera: orthographic, 52° down from the south-east, zoom " + IsoZoom + " m (wheel 6.5–24, 34 with the hammer); warm grade, haze and sky fill.");
            report.AppendLine(IsometricMaterials());
            report.AppendLine(IsometricOcclusion());
            EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene); AssetDatabase.SaveAssets();
            if (NatureReady())
            {
                KenneyNatureMenu();
                string nature = File.Exists("Library/CozyQuestNature.result") ? File.ReadAllText("Library/CozyQuestNature.result") : "no result";
                report.AppendLine("Nature: " + nature.Split('\n')[0]);
                if (!nature.StartsWith("PASS")) { File.WriteAllText("Library/CozyQuestIso.result", "FAIL: the nature pass reports a change to play\n" + report); return; }
            }
            report.AppendLine(LeaningGrass());
            AssetDatabase.SaveAssets();
            VillageShots.Isometric();
            File.WriteAllText("Library/CozyQuestIso.result", "PASS\n" + report);
            Debug.Log("CozyQuest: the isometric village look.\n" + report);
        }

        /// <summary>What stands round the start, for placing dressing by hand (Library/CozyQuestIsoProbe.request →
        /// Library/CozyQuestIsoProbe.txt): every renderer and collider of the village within 34 m of the middle, the areas
        /// kept clear for building and farming, the environment's areas and the farm plots.</summary>
        static void IsometricProbe()
        {
            var s = new StringBuilder();
            var reach = new Bounds(new Vector3(0f, 0f, -10f), new Vector3(70f, 60f, 60f));
            string Path(Transform t) { string p = t.name; for (Transform u = t.parent; u && u.name != "Willowmere Village"; u = u.parent) p = u.name + "/" + p; return p; }
            string B(Bounds b) => "x " + b.min.x.ToString("F1") + ".." + b.max.x.ToString("F1") + " z " + b.min.z.ToString("F1") + ".." + b.max.z.ToString("F1") + " y " + b.min.y.ToString("F1") + ".." + b.max.y.ToString("F1");
            Transform village = GameObject.Find("Willowmere Village")?.transform;
            if (village)
            {
                s.AppendLine("RENDERERS");
                foreach (Renderer r in village.GetComponentsInChildren<Renderer>())
                    if (reach.Intersects(r.bounds) && r.bounds.size.magnitude < 40f) s.AppendLine("  " + Path(r.transform) + " | " + B(r.bounds));
                s.AppendLine("COLLIDERS");
                foreach (Collider c in village.GetComponentsInChildren<Collider>())
                    if (!c.isTrigger && reach.Intersects(c.bounds) && c.bounds.size.magnitude < 40f) s.AppendLine("  " + Path(c.transform) + " | " + B(c.bounds));
            }
            var world = Object.FindAnyObjectByType<BuildWorld>();
            if (world) { s.AppendLine("KEEP CLEAR (build)"); foreach (Bounds b in world.keepClear) if (reach.Intersects(b)) s.AppendLine("  " + B(b)); }
            var farm = Object.FindAnyObjectByType<MeadowFarming>();
            if (farm) { s.AppendLine("PROTECTED GROUND (farm)"); foreach (Bounds b in farm.protectedGround) if (reach.Intersects(b)) s.AppendLine("  " + B(b)); }
            var env = Object.FindAnyObjectByType<EnvironmentSystem>();
            if (env) { env.Scan(); s.AppendLine("ENVIRONMENT AREAS"); foreach (EnvironmentRules.Shape a in EnvironmentRules.Shapes) if (a.rect.Overlaps(new Rect(-35f, -40f, 70f, 60f))) s.AppendLine("  " + a.kind + " " + a.rect); }
            s.AppendLine("PLOTS");
            foreach (FarmPlot plot in Object.FindObjectsByType<FarmPlot>(FindObjectsInactive.Include, FindObjectsSortMode.None)) s.AppendLine("  " + plot.name + " " + plot.transform.position.ToString("F1"));
            File.WriteAllText("Library/CozyQuestIsoProbe.txt", s.ToString());
        }

        /// <summary>Why the townsfolk's paths fall apart, if they do (Library/CozyQuestWays.request → Library/CozyQuestWays.txt):
        /// the path graph's separate pieces, and for every two nodes of different pieces within 3.4 m, what stands in the way
        /// of a body walking between them (as ClearTownWays tests it, trees reaching round their crowns).</summary>
        static void WaysProbe()
        {
            parent = GameObject.Find("Willowmere Village")?.transform;
            TownLife life = parent ? parent.GetComponentInChildren<TownLife>(true) : null;
            var s = new StringBuilder();
            if (!life) { File.WriteAllText("Library/CozyQuestWays.txt", "no town\n"); return; }
            var probes = new List<GameObject>();
            foreach (ChoppableTree tree in parent.GetComponentsInChildren<ChoppableTree>())
            {
                var trunk = tree.GetComponent<CapsuleCollider>();
                if (!trunk) continue;
                var probe = new GameObject("Skirt probe"); probe.transform.SetParent(tree.transform, false);
                var c = probe.AddComponent<CapsuleCollider>(); c.direction = trunk.direction; c.radius = trunk.radius; c.height = trunk.height; c.center = trunk.center;
                ChoppableTree.Skirt(c, tree.crown, tree.felledTrunk);
                probes.Add(probe);
            }
            Physics.SyncTransforms();
            try
            {
                Vector3[] nodes = life.nodes; int[] links = life.links;
                var root = new int[nodes.Length];
                for (int i = 0; i < root.Length; i++) root[i] = i;
                int Find(int x) { while (root[x] != x) x = root[x] = root[root[x]]; return x; }
                for (int i = 0; i + 1 < links.Length; i += 2) root[Find(links[i])] = Find(links[i + 1]);
                var sizes = new Dictionary<int, int>();
                for (int i = 0; i < nodes.Length; i++) { int r = Find(i); sizes[r] = sizes.TryGetValue(r, out int n) ? n + 1 : 1; }
                s.AppendLine("pieces: " + string.Join(", ", sizes.Values));
                string Path(Transform t) { string p = t.name; for (Transform u = t.parent; u && u != parent; u = u.parent) p = u.name + "/" + p; return p; }
                var hits = new RaycastHit[32];
                for (int a = 0; a < nodes.Length; a++)
                    for (int b = a + 1; b < nodes.Length; b++)
                    {
                        if (Find(a) == Find(b)) continue;
                        Vector3 way = nodes[b] - nodes[a]; way.y = 0f;
                        if (way.magnitude > 3.4f || way.magnitude < .01f) continue;
                        Vector3 low = nodes[a] + Vector3.up * .58f, high = nodes[a] + Vector3.up * 1.32f;
                        int n = Physics.CapsuleCastNonAlloc(low, high, .28f, way.normalized, hits, way.magnitude, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
                        var what = new List<string>();
                        for (int i = 0; i < n; i++)
                        {
                            Collider c = hits[i].collider;
                            if (c.GetComponentInParent<Townsfolk>() || c.GetComponentInParent<VillagePlayer>() || c.GetComponentInParent<VillageNpc>() || c.GetComponentInParent<AmbientCreature>()) continue;
                            what.Add(Path(c.transform) + " " + c.GetType().Name + " " + c.bounds.center.ToString("F1") + " " + c.bounds.size.ToString("F1"));
                        }
                        s.AppendLine(nodes[a].ToString("F1") + " -> " + nodes[b].ToString("F1") + ": " + (what.Count == 0 ? "clear?" : string.Join(" | ", what)));
                    }
            }
            finally { foreach (GameObject p in probes) Object.DestroyImmediate(p); }
            File.WriteAllText("Library/CozyQuestWays.txt", s.ToString());
        }

        static string IsometricMaterials()
        {
            var said = new List<string>();
            void Set(string name, string property, float value)
            {
                var material = AssetDatabase.LoadAssetAtPath<Material>(Root + "/Materials/" + name + ".mat");
                if (!material || !material.HasProperty(property)) { said.Add(name + " has no " + property); return; }
                material.SetFloat(property, value); EditorUtility.SetDirty(material);
                said.Add(name + " " + property + " " + value);
            }
            // Roofs, walls, fences and props between the camera and the wanderer thin out as the trees do.
            Set(CraftMat, "_SeeThrough", 1f);
            // Everything whose model says how far it leans (the Kenney nature, the grass tiles) leans in the wind.
            Set("Wild foliage", "_Wind", 1f); Set("Orchard foliage", "_Wind", 1f); Set("Wild grass", "_Wind", 1f); Set(FoliageMat, "_Wind", 1f);
            Set("Sunbeam", "_Intensity", SunbeamIntensity);
            return "Materials: " + string.Join(", ", said);
        }

        // A little deeper contact shade for the higher, further view: under eaves, round the feet of walls, props and trees.
        static string IsometricOcclusion()
        {
            var data = AssetDatabase.LoadAssetAtPath<UniversalRendererData>("Assets/Settings/PC_Renderer.asset");
            if (!data) return "Occlusion: no PC renderer";
            foreach (ScriptableRendererFeature feature in data.rendererFeatures)
            {
                if (!feature || feature.GetType().Name != "ScreenSpaceAmbientOcclusion") continue;
                var so = new SerializedObject(feature);
                SerializedProperty intensity = so.FindProperty("m_Settings.Intensity"), radius = so.FindProperty("m_Settings.Radius");
                if (intensity == null || radius == null) return "Occlusion: settings not found";
                intensity.floatValue = .95f; radius.floatValue = .45f;
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(feature); EditorUtility.SetDirty(data);
                return "Occlusion: intensity .95, radius .45 m";
            }
            return "Occlusion: no ambient occlusion feature";
        }

        /// <summary>Bakes how far each point of a model leans in the wind into its uv.x: nothing at its foot, <paramref
        /// name="metres"/> at its top, rising as height ^ <paramref name="power"/> (read by Storybook lit and Wild foliage).</summary>
        static void Leaning(Mesh mesh, float metres, float power)
        {
            if (!mesh || !mesh.isReadable) return;
            Vector3[] points = mesh.vertices;
            if (points.Length == 0) return;
            float low = float.MaxValue, high = float.MinValue;
            foreach (Vector3 p in points) { low = Mathf.Min(low, p.y); high = Mathf.Max(high, p.y); }
            var lean = new Vector2[points.Length];
            for (int i = 0; i < points.Length; i++) lean[i] = new Vector2(metres * Mathf.Pow(Mathf.Clamp01(Mathf.InverseLerp(low, high, points[i].y)), power), 0f);
            mesh.uv = lean;
            EditorUtility.SetDirty(mesh);
        }
        // The chunk kit's grass tiles lean with the rest (their blades are a few tens of centimetres tall).
        static string LeaningGrass()
        {
            var streamer = Object.FindAnyObjectByType<WorldStreamer>();
            ChunkKit kit = streamer && streamer.kit ? streamer.kit : AssetDatabase.LoadAssetAtPath<ChunkKit>(WorldFolder + "/Chunk kit.asset");
            if (!kit) return "Grass tiles: no chunk kit";
            foreach (Mesh tile in kit.grassTiles) Leaning(tile, .06f, 1.5f);
            return "Grass tiles: " + kit.grassTiles.Length + " lean in the wind";
        }
    }
}
