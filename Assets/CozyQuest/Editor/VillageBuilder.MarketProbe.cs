using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace CozyQuest.Editor
{
    // Looking before building the market's workshops and weapons: the vale from straight above in picture space, and the
    // weapons' models as they come.
    public static partial class VillageBuilder
    {
        /// <summary>The vale from straight above, picture u to the right and v up, 12 pixels a metre, a line every 5 m (darker
        /// every 10, red through u 0 and v 0) — Library/CozyQuestValeTop.png (Library/CozyQuestValeTop.request).</summary>
        public static void ValeTopShot()
        {
            const float u0 = -45f, u1 = 85f, v0 = -50f, v1 = 45f, ppm = 12f;
            int w = Mathf.RoundToInt((u1 - u0) * ppm), h = Mathf.RoundToInt((v1 - v0) * ppm);
            var go = new GameObject("Vale top camera") { hideFlags = HideFlags.HideAndDontSave };
            var cam = go.AddComponent<Camera>();
            var data = go.AddComponent<UniversalAdditionalCameraData>(); data.renderPostProcessing = false;
            cam.orthographic = true; cam.orthographicSize = (v1 - v0) * .5f; cam.aspect = w / (float)h;
            cam.nearClipPlane = 1f; cam.farClipPlane = 200f; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.black;
            Vector2 mid = VW((u0 + u1) * .5f, (v0 + v1) * .5f);
            cam.transform.SetPositionAndRotation(new Vector3(mid.x, 90f, mid.y), Quaternion.LookRotation(Vector3.down, new Vector3(-.7071f, 0f, .7071f)));
            var rt = new RenderTexture(w, h, 24);
            cam.targetTexture = rt; cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            RenderTexture.active = null; cam.targetTexture = null;
            Object.DestroyImmediate(rt); Object.DestroyImmediate(go);
            for (float u = Mathf.Ceil(u0 / 5f) * 5f; u <= u1; u += 5f)
            {
                int x = Mathf.RoundToInt((u - u0) * ppm);
                Color c = u == 0f ? Color.red : Mathf.Abs(u % 10f) < .01f ? new Color(0f, 0f, 0f) : new Color(.3f, .3f, .3f);
                for (int y = 0; y < h; y++) tex.SetPixel(x, y, Color.Lerp(tex.GetPixel(x, y), c, .6f));
            }
            for (float v = Mathf.Ceil(v0 / 5f) * 5f; v <= v1; v += 5f)
            {
                int y = Mathf.RoundToInt((v - v0) * ppm);
                Color c = v == 0f ? Color.red : Mathf.Abs(v % 10f) < .01f ? new Color(0f, 0f, 0f) : new Color(.3f, .3f, .3f);
                for (int x = 0; x < w; x++) tex.SetPixel(x, y, Color.Lerp(tex.GetPixel(x, y), c, .6f));
            }
            tex.Apply();
            File.WriteAllBytes("Library/CozyQuestValeTop.png", tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            File.WriteAllText("Library/CozyQuestValeTop.result", "u " + u0 + ".." + u1 + ", v " + v0 + ".." + v1 + ", " + ppm + " px/m, " + w + " x " + h);
        }

        /// <summary>Why some of the folk's places are cut off: around each, the ground's cells (. walkable, # solid, ~ water,
        /// @ the place) and the colliders standing near (Library/CozyQuestFolkProbe.request → .result).</summary>
        public static void FolkProbe()
        {
            var sb = new StringBuilder();
            TownLife life = Object.FindAnyObjectByType<TownLife>();
            if (!life) { File.WriteAllText("Library/CozyQuestFolkProbe.result", "no TownLife"); return; }
            string wanted = File.Exists("Library/CozyQuestFolkProbe.txt") ? File.ReadAllText("Library/CozyQuestFolkProbe.txt") : "greenhouse,bench homea,bench homeb";
            foreach (string name in wanted.Split(','))
            {
                int index = System.Array.FindIndex(life.spots, x => x.name == name.Trim());
                if (index < 0) { sb.AppendLine(name + ": no such place"); continue; }
                TownSpot spot = life.spots[index];
                sb.AppendLine(name + " at " + spot.at.ToString("F2") + " cell " + life.Cell(spot.at) + " walkable " + life.Walkable(spot.at));
                for (int dz = 8; dz >= -8; dz--)
                {
                    var row = new StringBuilder("  ");
                    for (int dx = -8; dx <= 8; dx++)
                    {
                        Vector3 q = spot.at + new Vector3(dx * .5f, 0f, dz * .5f);
                        int c = life.Cell(q);
                        row.Append(dx == 0 && dz == 0 ? '@' : c == 0 ? '#' : (char)('a' + Mathf.Clamp((c - 1) / 10, 0, 25)));
                    }
                    sb.AppendLine(row.ToString());
                }
                // Which of the cells round it the square reaches, and which it reaches from its own front.
                Vector3 square = new Vector3(VW(0f, -3.6f).x, 0f, VW(0f, -3.6f).y);
                if (Solidity.Floor(square + Vector3.up * 3f, 1f, 6f, 3f, out float sy)) square.y = sy;
                for (int dz = 2; dz >= -8; dz -= 2)
                {
                    var row = new StringBuilder("  reach dz " + dz + ": ");
                    for (int dx = -8; dx <= 8; dx += 2)
                    {
                        Vector3 q = spot.at + new Vector3(dx * .5f, 0f, dz * .5f);
                        if (Solidity.Floor(q + Vector3.up * 2f, 1f, 4f, 2f, out float qy)) q.y = qy;
                        row.Append(life.Cell(q) == 0 ? '#' : life.Reachable(square, q) ? 'R' : 'x');
                    }
                    sb.AppendLine(row.ToString());
                }
                foreach (Collider c in Physics.OverlapSphere(spot.at + Vector3.up, 2.5f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                    sb.AppendLine("  near: " + c.name + " (" + c.GetType().Name + ") at " + c.bounds.center.ToString("F1") + " size " + c.bounds.size.ToString("F1") + " under " + (c.transform.parent ? c.transform.parent.name : "-"));
            }
            // What stands at points asked for (Library/CozyQuestFolkProbe.points: x,y,z per line), triggers too.
            if (File.Exists("Library/CozyQuestFolkProbe.points"))
                foreach (string line in File.ReadAllLines("Library/CozyQuestFolkProbe.points"))
                {
                    string[] f = line.Split(','); if (f.Length < 3) continue;
                    var q = new Vector3(float.Parse(f[0]), float.Parse(f[1]), float.Parse(f[2]));
                    sb.AppendLine("at " + q.ToString("F2") + " cell " + life.Cell(q));
                    foreach (Collider c in Physics.OverlapSphere(q, .6f, Physics.AllLayers, QueryTriggerInteraction.Collide))
                        sb.AppendLine("  " + c.name + " (" + c.GetType().Name + (c.isTrigger ? ", trigger" : "") + ") centre " + c.bounds.center.ToString("F2") + " size " + c.bounds.size.ToString("F2") + " under " + (c.transform.parent ? c.transform.parent.name : "-"));
                }
            File.WriteAllText("Library/CozyQuestFolkProbe.result", sb.ToString());
        }
        /// <summary>The Modular Weapons models as they come: their size, and each material's colour and where its points are
        /// (Library/CozyQuestWeaponProbe.request → .result).</summary>
        public static void WeaponProbe()
        {
            var sb = new StringBuilder();
            foreach (string name in new[]{ "Hammer_Double", "Spear", "Bow_Wooden", "Arrow", "Sword" })
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(MegaKitImport.WeaponsFolder + "Models/" + name + ".fbx");
                if (!prefab) { sb.AppendLine(name + ": missing"); continue; }
                foreach (MeshFilter f in prefab.GetComponentsInChildren<MeshFilter>(true))
                {
                    Mesh m = f.sharedMesh;
                    Matrix4x4 to = prefab.transform.worldToLocalMatrix * f.transform.localToWorldMatrix;
                    var r = f.GetComponent<MeshRenderer>();
                    var b = new Bounds(); bool any = false;
                    foreach (Vector3 p in m.vertices) { Vector3 q = to.MultiplyPoint3x4(p); if (!any) b = new Bounds(q, Vector3.zero); else b.Encapsulate(q); any = true; }
                    sb.AppendLine(name + "/" + f.name + ": " + m.vertexCount + " points, bounds centre " + b.center.ToString("F3") + " size " + b.size.ToString("F3") + ", " + m.subMeshCount + " parts");
                    Vector3[] vs = m.vertices;
                    for (int s = 0; s < m.subMeshCount; s++)
                    {
                        Material mat = r && s < r.sharedMaterials.Length ? r.sharedMaterials[s] : null;
                        Vector3 sum = Vector3.zero; int n = 0;
                        foreach (int i in m.GetTriangles(s)) { sum += to.MultiplyPoint3x4(vs[i]); n++; }
                        Color c = mat ? (mat.HasProperty("_BaseColor") ? mat.GetColor("_BaseColor") : mat.color) : Color.magenta;
                        sb.AppendLine("  " + (mat ? mat.name : "none") + " colour " + ColorUtility.ToHtmlStringRGB(c) + " centroid " + (n > 0 ? (sum / n).ToString("F3") : "-"));
                    }
                }
            }
            File.WriteAllText("Library/CozyQuestWeaponProbe.result", sb.ToString());
        }
    }
}
