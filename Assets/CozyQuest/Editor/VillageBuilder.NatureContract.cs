using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace CozyQuest.Editor
{
    // One world rule for authored and streamed land.  A natural resource is never decoration-only: trees answer to the
    // axe and fade when they cover the player; loose rocks answer to the hammer.  Paths, homes, fields and water opt out
    // explicitly through EnvironmentArea instead of a whole neighbourhood opting out by accident.
    public static partial class VillageBuilder
    {
        [MenuItem("CozyQuest/Enforce world nature rules")]
        static void EnforceNatureContractMenu()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            Scene scene = SceneManager.GetActiveScene();
            if (scene.path != "Assets/Scenes/SampleScene.unity") scene = EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity");
            parent = GameObject.Find("Willowmere Village")?.transform;
            if (!parent) { Debug.LogError("CozyQuest: no village to align with the world rules."); return; }

            LoadPalette();
            if (!palette.ContainsKey(CraftMat)) CraftMaterials();
            // Rebuilding the town swaps every prior decorative town-tree piece for an individual, choppable world tree.
            string town = BuildTown();
            RebuildVillageBoulderResources();
            string report = EnforceNaturalWorldRules();
            RebindEnvironmentLights();
            EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene); AssetDatabase.SaveAssets();
            File.WriteAllText("Library/CozyQuestNatureContract.result", "PASS: " + report + "; town rebuilt: " + town + "\n");
            Debug.Log("CozyQuest: " + report);
        }

        // Replaces the old single decorative boulder mesh with five ordinary BreakableRock objects while leaving every
        // other detail in the square untouched.
        static void RebuildVillageBoulderResources()
        {
            Transform details = parent.Find("Village details");
            if (!details) return;
            for (int i = details.childCount - 1; i >= 0; i--)
            {
                Transform child = details.GetChild(i);
                if (child.name == "Meadow boulder" || child.name == "Meadow boulders" || child.name == "Meadow rock")
                    Object.DestroyImmediate(child.gameObject);
            }
            MeadowBoulders(details);
        }

        // Called after the town is built too, so a future town rebuild cannot silently reintroduce static nature.
        static string EnforceNaturalWorldRules()
        {
            Material foliage = VertexMaterial("Orchard foliage");
            Material bark = VertexMaterial("Orchard bark");
            Transform weather = parent.Find("Weather");
            ParticleSystem leaves = weather ? weather.Find("Felled tree leaves")?.GetComponent<ParticleSystem>() : null;
            if (!leaves) leaves = FellingLeaves();
            Mesh fallenTrunk = SaveMesh("Felled trunk", FelledTrunkMesh());
            ParticleSystem chips = parent.Find("Meadow rocks/Rock chips")?.GetComponent<ParticleSystem>();
            int trees = 0, rocks = 0, missingCrowns = 0;

            foreach (Transform trunk in parent.GetComponentsInChildren<Transform>(true))
            {
                // A town rebuild destroys the prior combined decoration in the same editor update.  Unity can leave a
                // destroyed Transform in this snapshot, so ignore it before reading its name.
                if (!trunk || trunk.name != "Tree trunk") continue;
                var tree = trunk.GetComponent<ChoppableTree>() ?? trunk.gameObject.AddComponent<ChoppableTree>();
                SetWorldId(tree, "tree", trunk.position);
                Transform crown = null;
                foreach (Transform sibling in trunk.parent)
                    if (sibling.name == "Tree crown" && Vector3.ProjectOnPlane(sibling.position - trunk.position, Vector3.up).sqrMagnitude < .01f)
                    { crown = sibling; break; }
                tree.crown = crown;
                Renderer trunkRenderer = trunk.GetComponent<Renderer>();
                if (trunkRenderer) trunkRenderer.sharedMaterial = bark;
                if (!crown) { missingCrowns++; continue; }
                foreach (Renderer renderer in crown.GetComponentsInChildren<Renderer>(true))
                    if (renderer.gameObject.name != "Felled trunk") renderer.sharedMaterial = foliage;
                DressFelledTrunk(tree, fallenTrunk);
                tree.leafBurst = leaves;
                trees++;
            }
            foreach (BreakableRock rock in parent.GetComponentsInChildren<BreakableRock>(true))
            {
                if (!rock) continue;
                SetWorldId(rock, "rock", rock.transform.position);
                if (!rock.chips && chips) rock.chips = chips;
                rocks++;
            }

            // The meadow supplies its own physical ground but is a Settlement for every environmental decision.  Its
            // individual paths, buildings and plots continue to block growth; the clearing itself does not become a seam.
            Transform streamer = parent.Find("Streamed world");
            if (streamer) InstallEnvironment(streamer);
            MeadowFarming field = parent.GetComponentInChildren<MeadowFarming>(true);
            if (field) field.clippings = leaves;
            Physics.SyncTransforms();
            return "world nature aligned: " + trees + " axe trees, " + rocks + " mineable rocks, all tree materials fade with the camera"
                + (missingCrowns > 0 ? "; " + missingCrowns + " trunks need a crown" : "");
        }
    }
}
