using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace CozyQuest.Editor
{
    /// <summary>While the game plays: what puts a blaze on screen (Library/CozyQuestBlazeProbe.request → .result). The main
    /// camera's view is drawn into a high-range image without the post effects, and the points that are not numbers, endless
    /// or far brighter than anything lit should be are counted — as it is, then with each suspect put out of the picture.</summary>
    [InitializeOnLoad]
    static class BlazeProbe
    {
        const string Request = "Library/CozyQuestBlazeProbe.request", Result = "Library/CozyQuestBlazeProbe.result";
        static BlazeProbe() { EditorApplication.update += Watch; }
        static void Watch()
        {
            if (!EditorApplication.isPlaying || !File.Exists(Request)) return;
            File.Delete(Request);
            try { File.WriteAllText(Result, Probe()); }
            catch (System.Exception e) { File.WriteAllText(Result, "FAIL: " + e); }
        }

        static string Probe()
        {
            Camera main = Camera.main;
            if (!main) return "FAIL: no main camera";
            var sb = new StringBuilder();
            sb.AppendLine("camera at " + main.transform.position.ToString("F1") + ", ortho " + main.orthographic + " size " + main.orthographicSize.ToString("F1"));
            string Count(string label)
            {
                var (bad, box, worst) = HotPixels(main);
                string line = label + ": " + bad + " hot points" + (bad > 0 ? " in " + box + ", worst " + worst : "");
                sb.AppendLine(line);
                return line;
            }
            Count("as it is");
            // Suspects, one at a time.
            var lights = new List<Light>(Object.FindObjectsByType<Light>(FindObjectsSortMode.None));
            void WithLights(string label, System.Predicate<Light> which)
            {
                var off = lights.FindAll(l => l.enabled && which(l));
                foreach (Light l in off) l.enabled = false;
                Count(label + " (" + off.Count + " off)");
                foreach (Light l in off) l.enabled = true;
            }
            WithLights("door lamps off", l => l.name.Contains("door lamp"));
            WithLights("house lamps off", l => l.name.EndsWith(" lamp") && !l.name.Contains("door"));
            WithLights("every point and spot light off", l => l.type != LightType.Directional);
            var renderers = new List<Renderer>(Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None));
            void Without(string label, System.Predicate<Renderer> which)
            {
                var off = renderers.FindAll(r => r.enabled && which(r));
                foreach (Renderer r in off) r.enabled = false;
                Count(label + " (" + off.Count + " hidden)");
                foreach (Renderer r in off) r.enabled = true;
            }
            bool Uses(Renderer r, string shader, string material = null)
            {
                foreach (Material m in r.sharedMaterials)
                    if (m && m.shader && m.shader.name == shader && (material == null || m.name.StartsWith(material))) return true;
                return false;
            }
            Without("Storybook kit hidden", r => Uses(r, "CozyQuest/Storybook kit"));
            Without("kit props hidden", r => Uses(r, "CozyQuest/Storybook kit", "Kit props"));
            Without("kit leaves and plants hidden", r => Uses(r, "CozyQuest/Storybook kit", "Kit leaves") || Uses(r, "CozyQuest/Storybook kit", "Kit needles") || Uses(r, "CozyQuest/Storybook kit", "Kit grass") || Uses(r, "CozyQuest/Storybook kit", "Kit plant") || Uses(r, "CozyQuest/Storybook kit", "Kit bush") || Uses(r, "CozyQuest/Storybook kit", "Kit flowers"));
            Without("kit houses hidden", r => r.GetComponentInParent<HouseCutaway>());
            Without("window glow hidden", r => Uses(r, "CozyQuest/Window glow"));
            Without("Storybook lit hidden", r => Uses(r, "CozyQuest/Storybook lit"));
            Without("water hidden", r => r.sharedMaterial && r.sharedMaterial.shader && r.sharedMaterial.shader.name.Contains("Water"));
            Without("particles hidden", r => r is ParticleSystemRenderer);
            return sb.ToString();
        }

        /// <summary>How many of the view's points are not numbers, endless or brighter than 40, where, and the worst value.</summary>
        static (int bad, string box, string worst) HotPixels(Camera main)
        {
            const int width = 960, height = 540;
            var go = new GameObject("Blaze probe camera") { hideFlags = HideFlags.HideAndDontSave };
            var camera = go.AddComponent<Camera>();
            camera.CopyFrom(main);
            var data = go.AddComponent<UniversalAdditionalCameraData>();
            data.renderPostProcessing = false; data.antialiasing = AntialiasingMode.None;
            var mainData = main.GetComponent<UniversalAdditionalCameraData>();
            if (mainData) data.renderShadows = mainData.renderShadows;
            var target = new RenderTexture(width, height, 24, RenderTextureFormat.ARGBFloat);
            var request = new RenderPipeline.StandardRequest { destination = target };
            if (RenderPipeline.SupportsRenderRequest(camera, request)) RenderPipeline.SubmitRenderRequest(camera, request);
            else { camera.targetTexture = target; camera.Render(); camera.targetTexture = null; }
            var previous = RenderTexture.active; RenderTexture.active = target;
            var image = new Texture2D(width, height, TextureFormat.RGBAFloat, false);
            image.ReadPixels(new Rect(0, 0, width, height), 0, 0); image.Apply();
            RenderTexture.active = previous;
            Color[] px = image.GetPixels();
            int bad = 0, x0 = width, y0 = height, x1 = -1, y1 = -1; Color worst = Color.black; float worstValue = 0f;
            for (int i = 0; i < px.Length; i++)
            {
                Color c = px[i];
                float most = Mathf.Max(c.r, Mathf.Max(c.g, c.b));
                bool broken = float.IsNaN(c.r) || float.IsNaN(c.g) || float.IsNaN(c.b) || float.IsInfinity(most) || most > 40f;
                if (!broken) continue;
                bad++;
                int x = i % width, y = height - 1 - i / width;
                x0 = Mathf.Min(x0, x); x1 = Mathf.Max(x1, x); y0 = Mathf.Min(y0, y); y1 = Mathf.Max(y1, y);
                float v = float.IsNaN(most) ? float.PositiveInfinity : most;
                if (v >= worstValue) { worstValue = v; worst = c; }
            }
            Object.DestroyImmediate(image); target.Release(); Object.DestroyImmediate(target); Object.DestroyImmediate(go);
            return (bad, "x " + x0 + "–" + x1 + ", y " + y0 + "–" + y1 + " (of " + width + " × " + height + ", from the top left)", worst.ToString("F2"));
        }
    }
}
