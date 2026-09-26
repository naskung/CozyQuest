using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace CozyQuest.Editor
{
    // Reports what the imported characters are like (size, facing, the hand slot's axes, clip lengths, material colours)
    // to Library/CozyQuestProbe.txt, so they can be fitted to the village without guessing. Library/CozyQuestProbe.request.
    [InitializeOnLoad]
    public static class CharacterProbe
    {
        static double next;
        static CharacterProbe()
        {
            EditorApplication.update += () =>
            {
                if (EditorApplication.timeSinceStartup < next) return;
                next = EditorApplication.timeSinceStartup + 1d;
                // Library/CozyQuestStop.request leaves Play mode, for a run cut short from outside (a lost focus, a reload).
                if (File.Exists("Library/CozyQuestStop.request")) { File.Delete("Library/CozyQuestStop.request"); if (EditorApplication.isPlaying) EditorApplication.isPlaying = false; return; }
                if (EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode) return;
                if (!File.Exists("Library/CozyQuestProbe.request")) return;
                File.Delete("Library/CozyQuestProbe.request");
                Run();
            };
        }
        [MenuItem("CozyQuest/Probe imported characters")]
        public static void Run()
        {
            var report = new StringBuilder();
            foreach (string guid in AssetDatabase.FindAssets("t:Model", new[]{ "Assets/CozyQuest/Imported" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (!prefab) continue;
                var go = (GameObject)Object.Instantiate(prefab);
                go.hideFlags = HideFlags.HideAndDontSave;
                var bounds = new Bounds(go.transform.position, Vector3.zero); bool any = false;
                foreach (Renderer r in go.GetComponentsInChildren<Renderer>()) { if (!any) { bounds = r.bounds; any = true; } else bounds.Encapsulate(r.bounds); }
                report.AppendLine(path);
                report.AppendLine("  bounds centre " + bounds.center.ToString("F3") + " size " + bounds.size.ToString("F3") + ", root scale " + go.transform.localScale.ToString("F3"));
                foreach (Renderer r in go.GetComponentsInChildren<Renderer>())
                {
                    string mats = "";
                    foreach (Material m in r.sharedMaterials) if (m) mats += m.name + (m.HasProperty("_BaseColor") ? " " + m.GetColor("_BaseColor") : m.HasProperty("_Color") ? " " + m.GetColor("_Color") : "") + "; ";
                    report.AppendLine("  renderer " + r.name + " (" + r.GetType().Name + ") " + r.bounds.size.ToString("F3") + " mats: " + mats);
                }
                foreach (Transform t in go.GetComponentsInChildren<Transform>())
                    if (t.name == "handslot.r" || t.name == "handslot.l" || t.name == "head" || t.name == "hips" || t.name == "chest" || t.name == "hand.r" || t.name == "root" || t.name == "Rig")
                        report.AppendLine("  bone " + t.name + " at " + t.position.ToString("F3") + " right " + t.right.ToString("F2") + " up " + t.up.ToString("F2") + " fwd " + t.forward.ToString("F2") + " lossy " + t.lossyScale.ToString("F3"));
                foreach (Object o in AssetDatabase.LoadAllAssetsAtPath(path))
                    if (o is AnimationClip clip && !clip.name.StartsWith("__preview")) report.AppendLine("  clip " + clip.name + " " + clip.length.ToString("F2") + "s loop " + clip.isLooping);
                Object.DestroyImmediate(go);
            }
            // Which swatches of the 8 x 4 atlas each part of the Rogue uses, and how high on the body.
            foreach (string name in new[]{ "Rogue", "RogueHooded", "Barbarian" })
            {
                string path = "Assets/CozyQuest/Imported/KayKit/Adventurers/Characters/" + name + ".fbx";
                foreach (Object o in AssetDatabase.LoadAllAssetsAtPath(path))
                {
                    if (!(o is Mesh mesh)) continue;
                    var uv = mesh.uv; var v = mesh.vertices;
                    var count = new System.Collections.Generic.SortedDictionary<int, int>(); var high = new System.Collections.Generic.Dictionary<int, float>(); var front = new System.Collections.Generic.Dictionary<int, float>();
                    for (int i = 0; i < uv.Length; i++)
                    {
                        int cell = Mathf.Clamp(Mathf.FloorToInt((1f - uv[i].y) * 4f), 0, 3) * 8 + Mathf.Clamp(Mathf.FloorToInt(uv[i].x * 8f), 0, 7);
                        count[cell] = count.TryGetValue(cell, out int c) ? c + 1 : 1;
                        high[cell] = (high.TryGetValue(cell, out float h) ? h : 0f) + v[i].y; front[cell] = (front.TryGetValue(cell, out float f) ? f : 0f) + v[i].z;
                    }
                    report.Append(name + " mesh " + mesh.name + ":");
                    foreach (var kv in count) report.Append(" [" + kv.Key + ": " + kv.Value + " y" + (high[kv.Key] / kv.Value).ToString("F2") + " z" + (front[kv.Key] / kv.Value).ToString("F2") + "]");
                    report.AppendLine();
                }
            }
            File.WriteAllText("Library/CozyQuestProbe.txt", report.ToString());
            Debug.Log("CozyQuest: probe written to Library/CozyQuestProbe.txt");
        }
    }
}
