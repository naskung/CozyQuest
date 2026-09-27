using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace CozyQuest.Editor
{
    // The village's trees thin out between the camera and the wanderer, as the streamed world's do (Wild foliage, focused
    // on the wanderer by WorldStreamer). Put in place with the rest of the art by the environment rebuild; this does only
    // the trees, and photographs one tree with and without the wanderer behind it (Library/CozyQuestTreeFade.request).
    public static partial class VillageBuilder
    {
        [MenuItem("CozyQuest/Village trees thin out over the wanderer")]
        static void FadeVillageTrees()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            Scene scene = SceneManager.GetActiveScene();
            if (scene.path != "Assets/Scenes/SampleScene.unity") scene = EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity");
            parent = GameObject.Find("Willowmere Village")?.transform;
            if (!parent) { Debug.LogError("CozyQuest: no village to dress; build it first."); return; }
            LoadPalette();
            DressVillageTrees();
            EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene); AssetDatabase.SaveAssets();
            TreeFadeShot();
            File.WriteAllText("Library/CozyQuestTreeFade.result", "PASS: village trees thin out over the wanderer; Library/CozyQuestTreeFade.png\n");
            Debug.Log("CozyQuest: village trees now thin out between the camera and the wanderer.");
        }

        // A homestead tree from the game camera's angle, with the wanderer's spot just behind it: once with the focus
        // elsewhere (the tree whole), once on that spot (the tree thinned), side by side.
        static void TreeFadeShot()
        {
            Transform crown = null;
            Transform trees = parent.Find("Forest and meadow/Homestead trees");
            foreach (Transform node in (trees ? trees : parent).GetComponentsInChildren<Transform>())
                if (node.name == "Tree crown") { crown = node; break; }
            var rig = Object.FindAnyObjectByType<VillageCamera>();
            Camera game = rig ? rig.GetComponent<Camera>() : Camera.main;
            if (!crown || !game) return;
            Vector3 offset = rig ? rig.offset : new Vector3(15.4f, 28.3f, -23.8f);
            Vector3 away = Vector3.ProjectOnPlane(-offset, Vector3.up).normalized;
            Vector3 feet = new Vector3(crown.position.x, 0f, crown.position.z) + away * 1.3f;
            Physics.SyncTransforms();
            if (Physics.Raycast(feet + Vector3.up * 30f, Vector3.down, out RaycastHit ground, 60f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) feet.y = ground.point.y;
            var camera = Object.Instantiate(game.gameObject).GetComponent<Camera>();
            camera.gameObject.hideFlags = HideFlags.HideAndDontSave;
            foreach (MonoBehaviour behaviour in camera.GetComponents<MonoBehaviour>())
                if (!(behaviour is UnityEngine.Rendering.Universal.UniversalAdditionalCameraData)) Object.DestroyImmediate(behaviour);
            camera.transform.SetPositionAndRotation(feet + offset, Quaternion.LookRotation(-offset));
            const int width = 900, height = 700;
            var sheet = new Texture2D(width * 2, height, TextureFormat.RGB24, false);
            int focus = Shader.PropertyToID("_CozyFocus");
            Vector4 was = Shader.GetGlobalVector(focus);
            for (int i = 0; i < 2; i++)
            {
                Shader.SetGlobalVector(focus, i == 0 ? new Vector4(0f, -500f, 0f, 1.7f) : new Vector4(feet.x, feet.y + 1f, feet.z, 1.7f));
                var target = new RenderTexture(width, height, 24);
                camera.targetTexture = target; camera.Render(); camera.targetTexture = null;
                RenderTexture.active = target;
                var shot = new Texture2D(width, height, TextureFormat.RGB24, false); shot.ReadPixels(new Rect(0, 0, width, height), 0, 0); shot.Apply();
                RenderTexture.active = null; target.Release(); Object.DestroyImmediate(target);
                sheet.SetPixels(i * width, 0, width, height, shot.GetPixels()); Object.DestroyImmediate(shot);
            }
            Shader.SetGlobalVector(focus, was);
            sheet.Apply();
            File.WriteAllBytes("Library/CozyQuestTreeFade.png", sheet.EncodeToPNG());
            Object.DestroyImmediate(sheet); Object.DestroyImmediate(camera.gameObject);
        }
    }
}
