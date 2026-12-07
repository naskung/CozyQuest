using System.IO;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

namespace CozyQuest.Editor
{
    /// <summary>What every editor tool here does the same way: open the village's scene, take a request file, write the
    /// result its caller waits for. A tool started from outside Unity (a Library/CozyQuest*.request file, see AGENTS.md)
    /// answers in Library/CozyQuest{Name}.result, "PASS: …" or "FAIL: …".</summary>
    public static class EditorCommon
    {
        /// <summary>The one playable scene: the village and everything round it.</summary>
        public const string VillageScenePath = "Assets/Scenes/SampleScene.unity";

        /// <summary>The village's scene, opened if another one is.</summary>
        public static Scene OpenVillageScene()
        {
            Scene scene = SceneManager.GetActiveScene();
            return scene.path == VillageScenePath ? scene : EditorSceneManager.OpenScene(VillageScenePath);
        }
        /// <summary>Whether a request file is there; it is taken away, so the request runs once.</summary>
        public static bool Requested(string path)
        {
            if (!File.Exists(path)) return false;
            File.Delete(path);
            return true;
        }
        /// <summary>Writes Library/CozyQuest{name}.result for whoever is waiting on it.</summary>
        public static void Result(string name, bool pass, string report) =>
            File.WriteAllText("Library/CozyQuest" + name + ".result", (pass ? "PASS: " : "FAIL: ") + report + "\n");
    }
}
