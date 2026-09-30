using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace CozyQuest.Editor
{
    // ---- "Cozy Crafted Fantasy": the original look of the environment, the buildings, nature, the player's builds and the
    // furnishings (Documentation/ART_DIRECTION.md, "Cozy Crafted Fantasy"). The rules every piece follows: chunky but soft
    // low-poly shapes; turned and tubed forms of six to ten sides; small bevels and never a sharp default cube; each part one
    // colour from the limited warm palette (ArtPalette), shaded light at its top and darker below, and nudged a little so no
    // two boards, stones or tiles are alike; no texture atlases; one scale for everything, for the high isometric camera.
    // The characters, the animals, the tools and the inventory are not part of this look's rebuild and are never touched here.
    public static partial class VillageBuilder
    {
        /// <summary>A sculpt that builds by the Cozy Crafted rules: soft creases, bevelled boxes, six to ten sides round,
        /// each part graded (unless <paramref name="grade"/> is off, for things that lie flat or are painted by height
        /// already) and its colour nudged, the same way every rebuild.</summary>
        static Sculpt Crafted(int seed, bool grade = true, float bevel = .03f) =>
            new Sculpt { crease = 50f, bevel = bevel, maxSides = 10, grade = grade ? .8f : 0f, vary = .06f, varySeed = seed };

        /// <summary>Rebuilds only the environment in the Cozy Crafted look: the paths, the village props and the mine, the
        /// cottage, the trees and the meadow, the hedgerows and garden dressing, the brook, the footbridge, the workshop and
        /// the highland, the streamed world's wild trees and rocks, the furnishings and the player's building blocks. The wanderer, the villagers, the animals, the
        /// tools, their icons and the inventory are not rebuilt (Library/CozyQuestEnvironment.request).</summary>
        [MenuItem("CozyQuest/Rebuild environment (Cozy Crafted)")]
        public static void RebuildEnvironment()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            Scene scene = SceneManager.GetActiveScene();
            if (scene.path != "Assets/Scenes/SampleScene.unity") scene = EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity");
            parent = GameObject.Find("Willowmere Village")?.transform;
            if (!parent) { Debug.LogError("CozyQuest: no village to restyle; build it first."); return; }
            LoadPalette();
            var player = Object.FindAnyObjectByType<VillagePlayer>();
            // The furnishings first: the cottage is furnished from their catalogue.
            BuildFurnitureCatalog(true);
            BlockCatalog blocks = BuildBlockCatalog();
            ReshapeHomestead();
            ApplyStorybookArt();
            Transform golden = FreshArt(parent, GoldenGroup);
            BuildHedgerows(golden);
            BuildGardenDressing(golden);
            BuildTulipBed(golden);
            BuildSunbeams(golden);
            BuildHomestead(player);
            // The streamed world round the village: its kit of wild trees, bushes and rocks, in the same look.
            InstallWorld(player);
            // The gameplay the rebuilt places carry, put back on them: the well that fills the can, the seed stall and the
            // order board, the breakable rocks, where the hammer may build, the build palette, the lamps the night brightens,
            // the map's named places and the ground each footstep sounds on. The wildlife's lamps and perching trees are
            // pointed at the new ones; the creatures themselves are not rebuilt.
            var hud = Object.FindAnyObjectByType<VillageHud>();
            var belt = player ? player.GetComponent<PlayerToolbelt>() : null;
            MeadowFarming field = belt && belt.field ? belt.field : parent.GetComponentInChildren<MeadowFarming>(true);
            RenovateWell();
            BuildWellAndStall(hud);
            if (field) { field.well = parent.Find("Village details/Village well"); EditorUtility.SetDirty(field); }
            if (player) InstallEconomyParts(player);
            BuildRocks(field);
            var world = parent.GetComponentInChildren<BuildWorld>(true);
            if (world) { world.catalog = blocks; ClearForBuilding(world); }
            var build = player ? player.GetComponent<BuildTool>() : null;
            if (hud && build) BuildPalette(hud, player, build);
            RebindEnvironmentLights();
            if (player && hud) InstallMap(player, hud);
            BuildGround(field);
            KeepKenneyNature();
            EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene); AssetDatabase.SaveAssets();
            File.WriteAllText("Library/CozyQuestEnvironment.result", "PASS: Environment rebuilt in the Cozy Crafted look.\n");
            Debug.Log("CozyQuest: environment rebuilt in the Cozy Crafted look; characters, animals, tools and inventory untouched.");
        }

        /// <summary>The lamps the night brightens, the sunbeams the day shows, and the lamps and trees the wildlife uses,
        /// found again among the rebuilt village.</summary>
        static void RebindEnvironmentLights()
        {
            var lamps = new System.Collections.Generic.List<Light>();
            foreach (Light light in parent.GetComponentsInChildren<Light>(true)) if (light.type == LightType.Point) lamps.Add(light);
            var daylight = Object.FindAnyObjectByType<VillageDaylight>();
            if (daylight)
            {
                daylight.lamps = lamps.ToArray();
                daylight.sunbeams = null;
                foreach (Renderer renderer in parent.GetComponentsInChildren<Renderer>(true)) if (renderer.name == "Sunbeams") daylight.sunbeams = renderer;
                EditorUtility.SetDirty(daylight);
            }
            var wild = Object.FindAnyObjectByType<Wildlife>();
            if (wild)
            {
                wild.lamps = lamps.ConvertAll(l => l.transform).ToArray();
                var trees = new System.Collections.Generic.List<Transform>();
                foreach (ChoppableTree tree in parent.GetComponentsInChildren<ChoppableTree>(true)) if (tree.crown) trees.Add(tree.crown);
                wild.trees = trees.ToArray();
                EditorUtility.SetDirty(wild);
            }
        }
    }
}
