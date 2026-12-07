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
                if (File.Exists("Library/CozyQuestMeshDump.request")) { File.Delete("Library/CozyQuestMeshDump.request"); DumpMeshes(); return; }
                if (!File.Exists("Library/CozyQuestProbe.request")) return;
                File.Delete("Library/CozyQuestProbe.request");
                Run();
            };
        }
        /// <summary>The pack's held pieces as JSON (in their hand slot's space: points, normals, UVs, triangles), to study how they
        /// are built: Library/CozyQuestMeshes/*.json. Library/CozyQuestMeshDump.request.</summary>
        static void DumpMeshes()
        {
            Directory.CreateDirectory("Library/CozyQuestMeshes");
            foreach (string name in new[]{ "Barbarian", "Knight", "Mage", "Rogue" })
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CozyQuest/Imported/KayKit/Adventurers/Characters/" + name + ".fbx");
                foreach (MeshFilter f in prefab.GetComponentsInChildren<MeshFilter>(true))
                {
                    if (!f.transform.parent || !f.transform.parent.name.StartsWith("handslot")) continue;
                    Mesh m = f.sharedMesh;
                    Matrix4x4 place = Matrix4x4.TRS(f.transform.localPosition, f.transform.localRotation, f.transform.localScale);
                    var json = new StringBuilder("{\"model\":\"" + name + "\",\"part\":\"" + f.name + "\",\"slot\":\"" + f.transform.parent.name + "\",\"v\":[");
                    Vector3[] v = m.vertices, n = m.normals; Vector2[] uv = m.uv;
                    for (int i = 0; i < v.Length; i++)
                    {
                        Vector3 p = place.MultiplyPoint3x4(v[i]), q = place.MultiplyVector(n[i]).normalized;
                        json.Append((i > 0 ? "," : "") + "[" + p.x.ToString("F4") + "," + p.y.ToString("F4") + "," + p.z.ToString("F4") + "," + q.x.ToString("F3") + "," + q.y.ToString("F3") + "," + q.z.ToString("F3")
                            + "," + uv[i].x.ToString("F4") + "," + uv[i].y.ToString("F4") + "]");
                    }
                    json.Append("],\"t\":[" + string.Join(",", m.triangles) + "]}");
                    File.WriteAllText("Library/CozyQuestMeshes/" + name + "_" + f.name + ".json", json.ToString());
                }
            }
            Debug.Log("CozyQuest: pack meshes written to Library/CozyQuestMeshes");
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
            // How the pack holds its own things: each held piece's parent bone and local pose, and where its far end points.
            foreach (string name in new[]{ "Barbarian", "Mage", "Knight" })
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CozyQuest/Imported/KayKit/Adventurers/Characters/" + name + ".fbx");
                var go = (GameObject)Object.Instantiate(prefab); go.hideFlags = HideFlags.HideAndDontSave;
                foreach (MeshRenderer r in go.GetComponentsInChildren<MeshRenderer>(true))
                {
                    Transform slot = r.transform.parent;
                    Bounds b = r.GetComponent<MeshFilter>().sharedMesh.bounds;
                    report.AppendLine(name + " held " + r.name + " on " + (slot ? slot.name : "-") + " local pos " + r.transform.localPosition.ToString("F3") + " rot " + r.transform.localEulerAngles.ToString("F1")
                        + " scale " + r.transform.localScale.ToString("F2") + " mesh centre " + b.center.ToString("F3") + " size " + b.size.ToString("F3")
                        + " centre in slot " + (slot ? slot.InverseTransformPoint(r.transform.TransformPoint(b.center)).ToString("F3") : ""));
                }
                Object.DestroyImmediate(go);
            }
            foreach (string acc in new[]{ "axe_1handed", "mug_full", "spellbook_closed" })
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CozyQuest/Imported/KayKit/Adventurers/Accessories/" + acc + ".fbx");
                report.AppendLine("accessory " + acc + " root rot " + prefab.transform.localEulerAngles.ToString("F1") + " scale " + prefab.transform.localScale.ToString("F2")
                    + " child " + (prefab.transform.childCount > 0 ? prefab.transform.GetChild(0).name + " rot " + prefab.transform.GetChild(0).localEulerAngles.ToString("F1") : "none"));
            }
            // Which clips carry a held axe head up: the Barbarian holding its one-handed axe, each clip sampled through, how
            // far the head's middle is above the fist (in the pack's units), lowest and highest, and how often it is below.
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/CozyQuest/Imported/KayKit/Adventurers/Characters/Barbarian.fbx");
                var go = (GameObject)Object.Instantiate(prefab); go.hideFlags = HideFlags.HideAndDontSave;
                Renderer axe = null, mug = null;
                foreach (MeshRenderer r in go.GetComponentsInChildren<MeshRenderer>(true)) { if (r.name == "1H_Axe") axe = r; if (r.name == "Mug") mug = r; }
                foreach (Object o in AssetDatabase.LoadAllAssetsAtPath("Assets/CozyQuest/Imported/KayKit/Adventurers/Characters/Rogue.fbx"))
                {
                    if (!(o is AnimationClip clip) || clip.name.StartsWith("__preview") || !axe) continue;
                    if (!(clip.name.StartsWith("Walking") || clip.name.StartsWith("Running") || clip.name.Contains("Idle") || clip.name is "Interact" or "PickUp" or "Cheer" or "Use_Item")) continue;
                    float low = 9f, high = -9f, mugLow = 9f; int below = 0; const int steps = 32;
                    Vector3 hand = Vector3.zero;
                    for (int i = 0; i < steps; i++)
                    {
                        clip.SampleAnimation(go, clip.length * i / steps);
                        float above = axe.bounds.center.y - axe.transform.parent.position.y;
                        low = Mathf.Min(low, above); high = Mathf.Max(high, above); if (above < -.06f) below++;
                        if (mug) mugLow = Mathf.Min(mugLow, Vector3.Dot(mug.transform.up, Vector3.up));
                        hand += go.transform.InverseTransformPoint(axe.transform.parent.position) / steps;
                    }
                    report.AppendLine("clip " + clip.name + ": axe head " + low.ToString("F2") + " to " + high.ToString("F2") + " above the fist, below it in " + below + "/" + steps + "; mug upright at least " + mugLow.ToString("F2") + "; right hand on average at " + hand.ToString("F2"));
                }
                Object.DestroyImmediate(go);
            }
            File.WriteAllText("Library/CozyQuestProbe.txt", report.ToString());
            Debug.Log("CozyQuest: probe written to Library/CozyQuestProbe.txt");
        }
    }
}
