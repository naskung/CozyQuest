using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace CozyQuest.Editor
{
    // ---- The wide lands (2026-10-05): the map grown to 1000 m round the vale, its monsters, hamlets and ruins, and the
    // shovel that digs out stumps (cleared for good inside a homestead flag's claim). Each part installs itself into the
    // scene from here; the open editor picks up its request files on its own (WideLandsRequests).
    public static partial class VillageBuilder
    {
        /// <summary>The homestead claims: the border's material, and the component on the build world that draws the
        /// borders while the shovel or hammer is in hand (HomesteadClaim).</summary>
        static string InstallClaims()
        {
            var world = Object.FindAnyObjectByType<BuildWorld>();
            if (!world) return "Claims: no build world in the scene";
            Material line = ShaderMaterial("Homestead claim border", "Universal Render Pipeline/Unlit");
            line.SetColor("_BaseColor", new Color(1f, .84f, .42f));
            EditorUtility.SetDirty(line);
            var claim = world.GetComponent<HomesteadClaim>();
            if (!claim) claim = world.gameObject.AddComponent<HomesteadClaim>();
            claim.line = line;
            claim.belt = Object.FindAnyObjectByType<PlayerToolbelt>();
            EditorUtility.SetDirty(claim);
            return "Claims: every homestead flag claims " + HomesteadClaim.Size + " x " + HomesteadClaim.Size + " m; its border shows with the shovel or hammer in hand";
        }

        public const string LandsBytes = Root + "/World/Wide lands.bytes", LandsJson = Root + "/World/Wide lands.json";
        /// <summary>The map grown to the wide lands (Documentation/Tools/make_wide_lands.py's baked map, 1000 × 1000 m round
        /// the vale): the environment reads it for the streamed ground over all of it; the streamer loads 5 × 5 chunks round
        /// the wanderer and draws a ring past them (not the whole map); the chunk kit gets the lands' trees (autumn and marsh
        /// families) and their water.</summary>
        static string InstallWideLands()
        {
            AssetDatabase.ImportAsset(LandsBytes, ImportAssetOptions.ForceUpdate); AssetDatabase.ImportAsset(LandsJson, ImportAssetOptions.ForceUpdate);
            var lands = AssetDatabase.LoadAssetAtPath<TextAsset>(LandsBytes); var places = AssetDatabase.LoadAssetAtPath<TextAsset>(LandsJson);
            if (!lands || !places) return "Wide lands: no baked map (run Documentation/Tools/make_wide_lands.py)";
            var env = Object.FindAnyObjectByType<EnvironmentSystem>();
            var streamer = Object.FindAnyObjectByType<WorldStreamer>();
            if (!env || !streamer) return "Wide lands: no streamed world in the scene";
            WideLands.Unload();
            if (!WideLands.Load(lands)) return "Wide lands: the baked map could not be read";
            EnvironmentPreview.Clear(env);
            env.lands = lands; env.landsPlaces = places;
            env.streamedGround = true;
            env.streamedArea = WideLands.Area;
            streamer.drawWholeMap = false; streamer.nearReach = 2; streamer.farReach = 4;
            string kit = StorybookWildKit(streamer.kit);
            // The ground's grey takes the painted stone (rock faces, scree), its greens the soft mottle as before.
            Material weave = streamer.kit.ground;
            if (weave)
            {
                string painted = Root + "/Textures/Painted/";
                weave.SetFloat("_Detail", .4f);
                weave.SetTexture("_DetailStone", AssetDatabase.LoadAssetAtPath<Texture2D>(painted + "Painted stone.png"));
                Vector4 luma = weave.GetVector("_DetailLuma"); luma.y = KitTextureLuma(painted + "Painted stone.png");
                weave.SetVector("_DetailLuma", luma);
                // A hill or a ridge between the camera and the wanderer thins out as the trees and roofs do.
                weave.SetFloat("_SeeThrough", 1f);
                EditorUtility.SetDirty(weave);
            }
            env.Scan();
            EditorUtility.SetDirty(env); EditorUtility.SetDirty(streamer);
            // What stands out in the lands: the falls and bridges (then the hamlets, the ruins and the creatures).
            LoadPalette();
            if (!palette.ContainsKey(CraftMat)) CraftMaterials();
            parent = GameObject.Find("Willowmere Village")?.transform;
            if (!parent) return "Wide lands: no village in the scene";
            Transform root = FreshArt(parent, LandsGroup);
            WideLandsPlaces spots = WideLandsPlaces.Read(env.landsPlaces);
            string falls = BuildLandsFalls(root, spots), bridges = BuildLandsBridges(root, spots);
            string hamlets = BuildLandsHamlets(root, spots, Object.FindAnyObjectByType<VillagePlayer>()), ruins = BuildLandsRuins(root, spots);
            string creatures = BuildLandsMonsters(root);
            RejoinTownsfolkController();
            string mapped = LandsMapParts(Object.FindAnyObjectByType<WorldMap>(FindObjectsInactive.Include));
            return "Wide lands: " + env.worldBounds.width + " x " + env.worldBounds.height + " m, " + env.ChunkCount + " chunks of " + env.chunkSize
                + " m (5 x 5 loaded round the wanderer, a ring of 9 x 9 drawn from afar); heights " + LandsRange() + "\n" + kit + "\n" + falls + "\n" + bridges + "\n" + hamlets + "\n" + ruins + "\n" + creatures + "\n" + mapped;
        }
        /// <summary>Gives every one of the townsfolk who has lost their controller (made afresh by an older build of the
        /// hamlets, which left the vale's people standing stiff) the one there is now.</summary>
        static void RejoinTownsfolkController()
        {
            var controller = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(CharactersFolder + "/Townsfolk.controller");
            if (!controller) return;
            foreach (Townsfolk folk in Object.FindObjectsByType<Townsfolk>(FindObjectsInactive.Include))
                foreach (Animator animator in folk.GetComponentsInChildren<Animator>(true))
                    if (!animator.runtimeAnimatorController) { animator.runtimeAnimatorController = controller; EditorUtility.SetDirty(animator); }
        }
        static string LandsRange()
        {
            float low = float.MaxValue, high = float.MinValue;
            for (float x = WideLands.OriginX; x <= WideLands.OriginX + WideLands.Span; x += 4f)
                for (float z = WideLands.OriginZ; z <= WideLands.OriginZ + WideLands.Span; z += 4f) { float h = WideLands.Height(x, z); low = Mathf.Min(low, h); high = Mathf.Max(high, h); }
            return low.ToString("0.0") + "–" + high.ToString("0.0") + " m";
        }

        /// <summary>The map window's whole-lands view: the painted map (Documentation/Tools/make_wide_lands.py) and the line at
        /// its top right saying a click on the map turns it between the land round the wanderer and the whole lands.</summary>
        static string LandsMapParts(WorldMap map)
        {
            if (!map || !map.panel) return "Map: no map window";
            const string path = Root + "/Textures/UI/Wide lands map.png";
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            if (AssetImporter.GetAtPath(path) is TextureImporter importer)
            {
                importer.textureType = TextureImporterType.Default; importer.mipmapEnabled = true; importer.wrapMode = TextureWrapMode.Clamp;
                importer.maxTextureSize = 1024; importer.textureCompression = TextureImporterCompression.CompressedHQ; importer.SaveAndReimport();
            }
            map.landsMap = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            Transform old = map.panel.Find("Lands hint");
            if (old) Object.DestroyImmediate(old.gameObject);
            float width = map.panel.rect.width;
            Text hint = Label("Lands hint", map.panel, Lang.T("map.hint_lands"), new Vector2(width - 32f - 300f, -40f), new Vector2(300f, 18f), 12, FontStyle.Normal);
            hint.color = InkMuted; hint.alignment = TextAnchor.UpperRight;
            map.landsHint = hint;
            EditorUtility.SetDirty(map);
            return "Map: the whole lands on a click (" + (map.landsMap ? map.landsMap.width + " px" : "no picture") + ")";
        }

        [MenuItem("CozyQuest/Wide lands/Install the wide lands")]
        public static void InstallWideLandsMenu()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            Scene scene = SceneManager.GetActiveScene();
            if (scene.path != "Assets/Scenes/SampleScene.unity") scene = EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity");
            string said;
            try { said = InstallWideLands(); }
            catch (System.Exception e) { said = "FAIL: " + e; }
            EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene); AssetDatabase.SaveAssets();
            File.WriteAllText("Library/CozyQuestLands.result", (said.StartsWith("Wide lands: ") && !said.Contains(": no ") && !said.Contains("could not") ? "PASS: " : "FAIL: ") + said + "\n");
            Debug.Log("CozyQuest: " + said);
        }

        [MenuItem("CozyQuest/Wide lands/Install homestead claims")]
        public static void InstallClaimsMenu()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            Scene scene = SceneManager.GetActiveScene();
            if (scene.path != "Assets/Scenes/SampleScene.unity") scene = EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity");
            string said = InstallClaims();
            EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene); AssetDatabase.SaveAssets();
            File.WriteAllText("Library/CozyQuestClaims.result", (said.Contains("no build world") ? "FAIL: " : "PASS: ") + said + "\n");
            Debug.Log("CozyQuest: " + said);
        }
    }

    /// <summary>Request files for the wide lands' passes, left by an agent outside Unity and picked up by the open editor
    /// within a second (as VillageBuilder's own): Library/CozyQuestClaims.request installs the homestead claims.</summary>
    [InitializeOnLoad]
    static class WideLandsRequests
    {
        static double next;
        static WideLandsRequests() { EditorApplication.update += Watch; }
        static void Watch()
        {
            if (EditorApplication.timeSinceStartup < next) return;
            next = EditorApplication.timeSinceStartup + 1d;
            if (EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isPlaying) return;
            if (Taken("Library/CozyQuestClaims.request")) VillageBuilder.InstallClaimsMenu();
            else if (Taken("Library/CozyQuestLands.request")) VillageBuilder.InstallWideLandsMenu();
            else if (Taken("Library/CozyQuestWildLineup.request")) VillageBuilder.WildLineup();
        }
        static bool Taken(string path)
        {
            if (!File.Exists(path)) return false;
            File.Delete(path);
            return true;
        }
    }
}
