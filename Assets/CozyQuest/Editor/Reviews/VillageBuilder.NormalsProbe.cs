using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace CozyQuest.Editor
{
    // Some saved meshes carry normals of no length at a few points (the fishing rod, the wildlife, the old wanderer's head,
    // crop leaves, pond plants). A shader that normalises such a normal lights it as NaN: a black spot that ambient
    // occlusion blurs round and bloom spreads into a white blaze. The probe renders those meshes from all round into a
    // high-range image and counts the pixels that are not numbers: once in Storybook lit (which should give none) and once
    // in URP's Lit as a control (which does give them). Library/CozyQuestNaNProbe.request → Library/CozyQuestNaN.txt.
    public static partial class VillageBuilder
    {
        [MenuItem("CozyQuest/Probe for NaN pixels")]
        static void NaNProbe()
        {
            LoadPalette();
            if (!palette.ContainsKey(CraftMat)) CraftMaterials();
            var meshes = new List<Mesh>();
            foreach (string name in new[]{ "Rod shaft", "Ground fishingrod 1", "Wanderer head", "Seed pouch on strap", "Pond plants", "Ground seeds 0", "Meadow cabbage leaves 3", "Wear ranger cap" })
            {
                var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(Root + "/Meshes/" + name + ".asset");
                if (mesh) meshes.Add(mesh);
            }
            foreach (Object sub in AssetDatabase.LoadAllAssetRepresentationsAtPath(Root + "/Wildlife/Creature catalogue.asset"))
                if (sub is Mesh mesh && (mesh.name == "owl 0" || mesh.name == "fox 0" || mesh.name == "jay 0")) meshes.Add(mesh);
            var control = new Material(Shader.Find("Universal Render Pipeline/Lit")) { hideFlags = HideFlags.HideAndDontSave };
            var camera = new GameObject("NaN probe camera") { hideFlags = HideFlags.HideAndDontSave }.AddComponent<Camera>();
            camera.orthographic = true; camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = Color.gray;
            camera.allowHDR = true; camera.allowMSAA = false; camera.nearClipPlane = .01f; camera.farClipPlane = 50f;
            var data = camera.gameObject.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>(); data.renderPostProcessing = false;
            const int size = 384;
            var target = new RenderTexture(size, size, 24, RenderTextureFormat.ARGBHalf);
            var read = new Texture2D(size, size, TextureFormat.RGBAHalf, false);
            var report = new List<string>();
            int total = 0, controlTotal = 0;
            foreach (Mesh mesh in meshes)
            {
                var model = new GameObject("NaN probe model") { hideFlags = HideFlags.HideAndDontSave }.transform;
                model.position = IconStudio + Vector3.right * 120f;
                var renderer = MeshObject("Model", mesh, Vector3.zero, Vector3.one, CraftMat, model).GetComponent<Renderer>();
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                Material storybook = renderer.sharedMaterial;
                int ours = 0, theirs = 0;
                for (int view = 0; view < 10; view++)
                {
                    float yaw = view * 36f, pitch = view % 2 == 0 ? 25f : -20f;
                    camera.transform.rotation = Quaternion.Euler(pitch, yaw, 0);
                    Frame(camera, model);
                    foreach (bool isControl in new[]{ false, true })
                    {
                        renderer.sharedMaterial = isControl ? control : storybook;
                        camera.targetTexture = target; camera.Render(); camera.targetTexture = null;
                        RenderTexture.active = target; read.ReadPixels(new Rect(0, 0, size, size), 0, 0); read.Apply(); RenderTexture.active = null;
                        int bad = 0;
                        foreach (Color c in read.GetPixels())
                            if (float.IsNaN(c.r) || float.IsNaN(c.g) || float.IsNaN(c.b) || float.IsInfinity(c.r) || float.IsInfinity(c.g) || float.IsInfinity(c.b)) bad++;
                        if (isControl) theirs += bad; else ours += bad;
                    }
                }
                report.Add(mesh.name + ": " + ours + " NaN pixels in Storybook lit, " + theirs + " in URP Lit (control)");
                total += ours; controlTotal += theirs;
                Object.DestroyImmediate(model.gameObject);
            }
            Object.DestroyImmediate(camera.gameObject); Object.DestroyImmediate(control); Object.DestroyImmediate(read);
            target.Release(); Object.DestroyImmediate(target);
            report.Insert(0, (total == 0 ? "PASS" : "FAIL") + ": " + meshes.Count + " meshes with normals of no length, 10 views each: " + total + " NaN pixels in Storybook lit, " + controlTotal + " in URP Lit (control).");
            File.WriteAllLines("Library/CozyQuestNaN.txt", report);
            Debug.Log("CozyQuest: " + report[0]);
        }
    }
}
