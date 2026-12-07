using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace CozyQuest.Editor
{
    // A plan of the whole village seen straight down, with a metre grid, for choosing where new things go.
    // Library/CozyQuestMap.request -> Library/CozyQuestMap.png (1 pixel = 2.5 cm; the grid lines every 2 m).
    [InitializeOnLoad]
    public static class VillageMap
    {
        static double next;
        static VillageMap() { EditorApplication.update += Watch; }
        static void Watch()
        {
            if (EditorApplication.timeSinceStartup < next) return;
            next = EditorApplication.timeSinceStartup + 1d;
            if (EditorApplication.isCompiling || EditorApplication.isPlayingOrWillChangePlaymode || !File.Exists("Library/CozyQuestMap.request")) return;
            File.Delete("Library/CozyQuestMap.request");
            Capture();
        }
        [MenuItem("CozyQuest/Capture village map")]
        public static void Capture()
        {
            const int size = 1920; const float half = 24f;
            var go = new GameObject("Map camera") { hideFlags = HideFlags.HideAndDontSave };
            var camera = go.AddComponent<Camera>();
            camera.orthographic = true; camera.orthographicSize = half; camera.nearClipPlane = .1f; camera.farClipPlane = 80f;
            camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = Color.black;
            go.AddComponent<UniversalAdditionalCameraData>().renderPostProcessing = false;
            go.transform.SetPositionAndRotation(new Vector3(0, 40f, 0), Quaternion.Euler(90f, 0f, 0f));
            var target = new RenderTexture(size, size, 24, RenderTextureFormat.ARGB32);
            var request = new RenderPipeline.StandardRequest { destination = target };
            if (RenderPipeline.SupportsRenderRequest(camera, request)) RenderPipeline.SubmitRenderRequest(camera, request);
            else { camera.targetTexture = target; camera.Render(); camera.targetTexture = null; }
            var previous = RenderTexture.active; RenderTexture.active = target;
            var image = new Texture2D(size, size, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, size, size), 0, 0);
            RenderTexture.active = previous;
            // Grid every 2 m, darker every 10 m; world x runs right, z runs up.
            for (int m = -24; m <= 24; m += 2)
            {
                int p = Mathf.RoundToInt((m + half) / (2f * half) * (size - 1));
                Color line = m % 10 == 0 ? new Color(0, 0, 0, 1) : new Color(1, 1, 1, 1);
                for (int i = 0; i < size; i++)
                {
                    image.SetPixel(p, i, Color.Lerp(image.GetPixel(p, i), line, m % 10 == 0 ? .7f : .35f));
                    image.SetPixel(i, p, Color.Lerp(image.GetPixel(i, p), line, m % 10 == 0 ? .7f : .35f));
                }
            }
            image.Apply();
            File.WriteAllBytes("Library/CozyQuestMap.png", image.EncodeToPNG());
            Object.DestroyImmediate(image); target.Release(); Object.DestroyImmediate(target); Object.DestroyImmediate(go);
        }
    }
}
