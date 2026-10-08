using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;

namespace CozyQuest.Editor
{
    // ---- A check on how the vale's things are placed (Manas, 2026-10-01: "placed oddly, not lined up, on top of each
    // other"): every pair of things whose boxes overlap by much, things standing in the river, things floating over the
    // ground or sunk into it. Library/CozyQuestValeAudit.request → Library/CozyQuestValeAudit.result (the report).
    public static partial class VillageBuilder
    {
        // Spread over the ground or meant to meet other things: not checked.
        static readonly string[] AuditSkip = { "ground", "grass", "flagstone", "water", "rock face", "plants", "drift", "flower", "tuft", "carpet",
            "leaves", "sunbeam", "smoke", "lit windows", "bunting", "rocks", "boulders", "fence", "field", "rails", "axle", "steps", "shadow", "glow", "mote" };

        public static void ValeAudit()
        {
            Transform root = GameObject.Find(ValeGroup)?.transform, details = GameObject.Find("Village details")?.transform;
            if (!root) { File.WriteAllText("Library/CozyQuestValeAudit.result", "FAIL: no " + ValeGroup + " in the open scene\n"); return; }
            valeLevels = null; valeRiverLine = null;
            // A thing: the topmost object under its group whose renderers make one model (a house with its windows, a prop).
            var things = new Dictionary<Transform, Bounds>();
            foreach (Transform top in new[]{ root, details })
            {
                if (!top) continue;
                foreach (Renderer r in top.GetComponentsInChildren<Renderer>(true))
                {
                    if (!r.enabled || !r.gameObject.activeInHierarchy || r is ParticleSystemRenderer) continue;
                    Transform t = r.transform;
                    while (t.parent && t.parent != top && t.parent.parent != top && t.parent.GetComponent<Renderer>()) t = t.parent;
                    string name = t.name.ToLowerInvariant();
                    if (AuditSkip.Any(name.Contains)) continue;
                    // Trees (a trunk in its crown) and the props' merged clusters (checked one by one as they are placed,
                    // VillageBuilder.ValePlacing.cs) are not things to compare box to box.
                    if (name.Contains("tree") || name.Contains("crown") || name.Contains("trunk") || name.Contains("canopy")) continue;
                    if (t.parent && t.parent.name == "Dressing" && t.GetComponent<TownModels>()) continue;
                    Bounds b = r.bounds;
                    if (b.size.x * b.size.z > 120f) continue;                 // spread over the land: not a thing
                    things[t] = things.TryGetValue(t, out Bounds was) ? Encapsulated(was, b) : b;
                }
            }
            var report = new StringBuilder();
            var list = things.ToList();
            int overlaps = 0, wet = 0, floating = 0, sunk = 0;
            for (int i = 0; i < list.Count; i++)
                for (int j = i + 1; j < list.Count; j++)
                {
                    Bounds a = list[i].Value, b = list[j].Value;
                    if (!a.Intersects(b)) continue;
                    Vector3 lo = Vector3.Max(a.min, b.min), hi = Vector3.Min(a.max, b.max), size = hi - lo;
                    float both = size.x * size.z, smaller = Mathf.Min(a.size.x * a.size.z, b.size.x * b.size.z);
                    if (smaller < .01f || both / smaller < .25f || size.y < .1f) continue;
                    if (list[i].Key.IsChildOf(list[j].Key) || list[j].Key.IsChildOf(list[i].Key)) continue;
                    report.AppendLine("overlap " + Mathf.RoundToInt(both / smaller * 100f) + "%: " + AuditName(list[i].Key) + "  <>  " + AuditName(list[j].Key) + "  at " + PlaceText(lo + size * .5f));
                    overlaps++;
                }
            foreach (var (t, b) in list)
            {
                string name = t.name.ToLowerInvariant();
                Vector2 c = new Vector2(b.center.x, b.center.z);
                bool bridge = name.Contains("bridge") || name.Contains("wheel") || name.Contains("reed");
                if (!bridge && (FromLine(c, ValeRiverLine, out float along) < ValeRiverWall(along) - .2f || Vector2.Distance(c, ValePoolAt) < ValePoolRadius))
                { report.AppendLine("in the river: " + AuditName(t) + " at " + PlaceText(b.center)); wet++; }
                if (name.Contains("eagle") || name.Contains("lantern") && b.min.y > 1.5f) continue;
                float ground = ValeHeight(c.x, c.y);
                if (b.min.y > ground + .3f && !bridge) { report.AppendLine("floating " + (b.min.y - ground).ToString("F2") + " m: " + AuditName(t) + " at " + PlaceText(b.center)); floating++; }
                else if (b.max.y < ground + .05f) { report.AppendLine("sunk: " + AuditName(t) + " at " + PlaceText(b.center)); sunk++; }
            }
            string head = "PASS: " + list.Count + " things checked: " + overlaps + " overlapping pairs, " + wet + " in the river, " + floating + " floating, " + sunk + " sunk\n";
            File.WriteAllText("Library/CozyQuestValeAudit.result", head + report);
        }
        /// <summary>What Unity makes of the Storybook kit shader and a kit house (Library/CozyQuestKitTest.request).</summary>
        public static void KitTest()
        {
            var sb = new StringBuilder();
            Shader sh = Shader.Find("CozyQuest/Storybook kit");
            sb.AppendLine("shader: " + (sh ? sh.name : "missing") + (sh ? " supported " + sh.isSupported + ", passes " + sh.passCount + ", errors " + UnityEditor.ShaderUtil.ShaderHasError(sh) : ""));
            if (sh) foreach (var m in UnityEditor.ShaderUtil.GetShaderMessages(sh)) sb.AppendLine("  " + m.severity + ": " + m.message + " (" + m.file + ":" + m.line + ") " + m.platform);
            var home = GameObject.Find("Vale home");
            if (home)
            {
                var r = home.GetComponent<MeshRenderer>(); var f = home.GetComponent<MeshFilter>();
                sb.AppendLine("home renderer " + (r ? r.enabled + " bounds " + r.bounds : "none") + " mesh " + (f && f.sharedMesh ? f.sharedMesh.name + " " + f.sharedMesh.vertexCount + " verts, " + f.sharedMesh.subMeshCount + " subs, bounds " + f.sharedMesh.bounds : "none"));
                if (r) foreach (Material m in r.sharedMaterials) sb.AppendLine("  material " + (m ? m.name + " / " + m.shader.name + " queue " + m.renderQueue + " pass ForwardLit " + m.GetShaderPassEnabled("UniversalForward") : "null"));
            }
            File.WriteAllText("Library/CozyQuestKitTest.result", sb.ToString());
        }
        /// <summary>Why a kit house may not show (Library/CozyQuestKitProbe.request): its object and renderer, its mesh's
        /// layout and submeshes, and shots of it in URP's own Lit material, as a fresh copy, and rebuilt without saving.</summary>
        public static void KitProbe()
        {
            var sb = new StringBuilder();
            foreach (Transform t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (t.name == "Vale home") sb.AppendLine("object " + AuditName(t) + " active " + t.gameObject.activeInHierarchy + " layer " + t.gameObject.layer + " scale " + t.lossyScale + " at " + t.position);
            var home = GameObject.Find("Vale home"); Camera main = Camera.main;
            if (!home || !main) { File.WriteAllText("Library/CozyQuestKitProbe.result", sb + "FAIL: no home or camera\n"); return; }
            var r = home.GetComponent<MeshRenderer>(); Mesh mesh = home.GetComponent<MeshFilter>().sharedMesh;
            sb.AppendLine("renderer forceOff " + r.forceRenderingOff + " layers " + r.renderingLayerMask + " shadows " + r.shadowCastingMode + " static batch " + r.isPartOfStaticBatch
                + " flags " + UnityEditor.GameObjectUtility.GetStaticEditorFlags(home) + " camera mask " + main.cullingMask + " materials " + r.sharedMaterials.Length);
            sb.AppendLine("mesh " + mesh.name + " path " + UnityEditor.AssetDatabase.GetAssetPath(mesh) + " verts " + mesh.vertexCount + " format " + mesh.indexFormat + " readable " + mesh.isReadable + " bounds " + mesh.bounds);
            foreach (var a in mesh.GetVertexAttributes()) sb.AppendLine("  attribute " + a.attribute + " " + a.format + " x" + a.dimension + " stream " + a.stream);
            for (int s = 0; s < mesh.subMeshCount; s++)
            {
                var d = mesh.GetSubMesh(s); int[] ix = mesh.GetIndices(s);
                sb.AppendLine("  sub " + s + " start " + d.indexStart + " count " + d.indexCount + " base " + d.baseVertex + " first " + d.firstVertex + " span " + d.vertexCount + " " + d.topology
                    + " max index " + (ix.Length > 0 ? ix.Max() : -1) + " bounds " + d.bounds);
            }
            Vector3[] v = mesh.vertices;
            for (int i = 0; i < v.Length; i += v.Length / 6) sb.AppendLine("  point " + i + " " + v[i] + " world " + home.transform.TransformPoint(v[i]));
            var follow = main.GetComponent<VillageCamera>();
            Vector3 view = follow ? follow.offset : DioramaOffset;
            Vector3 size = view.normalized * (7f / Mathf.Tan(DioramaFov * .5f * Mathf.Deg2Rad)), at = home.transform.position + Vector3.up * 3f;
            var lit = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            Material[] was = r.sharedMaterials;
            r.sharedMaterials = Enumerable.Repeat(lit, was.Length).ToArray();
            VillageShots.Shot(main, "probe-a-lit", at, size);
            r.sharedMaterials = was; r.enabled = false;
            GameObject Fresh(Mesh m, Material[] looks)
            {
                var go = new GameObject("Kit probe", typeof(MeshFilter), typeof(MeshRenderer));
                go.transform.SetPositionAndRotation(home.transform.position, home.transform.rotation);
                go.GetComponent<MeshFilter>().sharedMesh = m; go.GetComponent<MeshRenderer>().sharedMaterials = looks;
                return go;
            }
            Mesh copy = Object.Instantiate(mesh);
            GameObject probe = Fresh(copy, Enumerable.Repeat(lit, was.Length).ToArray());
            VillageShots.Shot(main, "probe-b-fresh-copy", at, size);
            Object.DestroyImmediate(probe);
            Mesh built = ValeKitHouse(ValeHouses[0], Vector3.back).stays.Build("Kit probe", out string[] names);
            sb.AppendLine("rebuilt " + built.vertexCount + " verts, " + built.subMeshCount + " subs, bounds " + built.bounds + " materials " + string.Join(", ", names));
            probe = Fresh(built, Enumerable.Repeat(lit, built.subMeshCount).ToArray());
            VillageShots.Shot(main, "probe-c-rebuilt-lit", at, size);
            probe.GetComponent<MeshRenderer>().sharedMaterials = names.Select(n => KitMaterialFor(n, ValeHouses[0])).ToArray();
            VillageShots.Shot(main, "probe-d-rebuilt-kit", at, size);
            Object.DestroyImmediate(probe);
            var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cube.transform.position = home.transform.position + Vector3.up * 2f; cube.transform.localScale = new Vector3(6f, 4f, 4f);
            cube.GetComponent<MeshRenderer>().sharedMaterial = lit;
            VillageShots.Shot(main, "probe-e-cube", at, size);
            Object.DestroyImmediate(cube); Object.DestroyImmediate(copy); Object.DestroyImmediate(built);
            r.enabled = true;
            File.WriteAllText("Library/CozyQuestKitProbe.result", sb.ToString());
        }
        /// <summary>The Stylized Nature MegaKit's trees as they come in (Library/CozyQuestTreeProbe.request): each one's size,
        /// its materials, and how thick its trunk is at a few heights.</summary>
        public static void TreeProbe()
        {
            var sb = new StringBuilder();
            foreach (string name in new[]{ "CommonTree_1", "CommonTree_2", "CommonTree_3", "CommonTree_4", "CommonTree_5", "Pine_1", "Pine_2", "Pine_3", "Pine_4", "Pine_5", "Bush_Common", "Bush_Common_Flowers" })
            {
                KitPiece piece = RawKitPiece(name, MegaKitImport.Folder + "Models/");
                sb.AppendLine(name + ": bounds " + piece.bounds + ", " + piece.parts.Count + " parts");
                foreach (var (mesh, materials, to) in piece.parts)
                {
                    sb.AppendLine("  " + mesh.name + " " + mesh.vertexCount + " points, materials " + string.Join(", ", materials) + ", matrix scale " + to.lossyScale + " rotation " + to.rotation.eulerAngles);
                    Vector3[] v = mesh.vertices;
                    for (int s = 0; s < mesh.subMeshCount; s++)
                    {
                        if (!materials[Mathf.Min(s, materials.Length - 1)].Contains("Bark")) continue;
                        var used = new HashSet<int>(mesh.GetTriangles(s));
                        foreach (float h in new[]{ .2f, 1f, 2f, 3f })
                        {
                            var ring = new List<float>();
                            foreach (int i in used) { Vector3 p = to.MultiplyPoint3x4(v[i]); if (Mathf.Abs(p.y - h) < .15f) ring.Add(new Vector2(p.x, p.z).magnitude); }
                            ring.Sort();
                            sb.AppendLine("    bark at " + h + " m: " + ring.Count + " points, nearest " + (ring.Count > 0 ? ring[0].ToString("F2") : "-") + ", median " + (ring.Count > 0 ? ring[ring.Count / 2].ToString("F2") : "-"));
                        }
                    }
                }
            }
            File.WriteAllText("Library/CozyQuestTreeProbe.result", sb.ToString());
        }
        /// <summary>The size and materials of kit pieces the vale may use (Library/CozyQuestPieceProbe.request).</summary>
        public static void PieceProbe()
        {
            var sb = new StringBuilder();
            void Report(string folder, params string[] names)
            {
                foreach (string name in names)
                {
                    try
                    {
                        KitPiece piece = RawKitPiece(name, folder);
                        var materials = new HashSet<string>();
                        foreach (var part in piece.parts) materials.UnionWith(part.materials);
                        sb.AppendLine(name + ": centre " + piece.bounds.center.ToString("F2") + " size " + piece.bounds.size.ToString("F2") + ", " + piece.parts.Count + " parts, " + string.Join(", ", materials));
                    }
                    catch (System.Exception e) { sb.AppendLine(name + ": " + e.Message); }
                }
            }
            Report(MedievalModels, "Prop_WoodenFence_Single", "Prop_WoodenFence_Extension1", "Prop_WoodenFence_Extension2", "Prop_Wagon", "Prop_Crate", "Door_1_Round", "Wall_Plaster_Door_Round", "DoorFrame_Round_WoodDark",
                "Prop_ExteriorBorder_Straight1", "Prop_Support", "Roof_RoundTile_2x1", "Stairs_Exterior_Straight", "Stair_Interior_Rails", "Stair_Interior_Solid", "Stair_Interior_Simple",
                "Stair_Interior_SolidExtended", "HoleCover_Straight", "HoleCover_StraightHalf", "HoleCover_90Stairs", "HoleCover_90Angle", "Balcony_Simple_Straight", "Floor_WoodLight", "Floor_WoodDark_Half1", "Wall_Plaster_Straight");
            Report(MegaKitImport.PropsFolder + "Models/", "Barrel", "Barrel_Apples", "Barrel_Holder", "Crate_Wooden", "FarmCrate_Apple", "FarmCrate_Carrot", "FarmCrate_Empty", "Bench", "Stall_Empty", "Stall_Cart_Empty",
                "Lantern_Wall", "Torch_Metal", "Bucket_Wooden_1", "Pot_1", "Table_Large", "Bed_Twin1", "Chair_1", "Stool", "Cabinet", "Bookcase_2", "Chest_Wood", "Workbench", "Cauldron", "Banner_1", "Shelf_Simple", "Nightstand_Shelf", "Anvil", "Bag", "Vase_2");
            Report(StylizedModels, "Grass_Common_Short", "Grass_Common_Tall", "Grass_Wispy_Short", "Flower_3_Group", "Flower_4_Group", "Fern_1", "Clover_1", "Mushroom_Common", "Plant_1", "Rock_Medium_1");
            // The interior stairs' profile: the highest point in each half metre along their length (which end is the top).
            foreach (string name in new[]{ "Stair_Interior_Solid", "Stair_Interior_Rails" })
            {
                KitPiece piece = RawKitPiece(name);
                var high = new SortedDictionary<int, float>();
                foreach (var part in piece.parts)
                    foreach (Vector3 v in part.mesh.vertices)
                    {
                        Vector3 p = part.to.MultiplyPoint3x4(v);
                        int slot = Mathf.FloorToInt(p.z / .5f);
                        high[slot] = high.TryGetValue(slot, out float y) ? Mathf.Max(y, p.y) : p.y;
                    }
                sb.Append(name + " profile (z: top):");
                foreach (var kv in high) sb.Append(" " + (kv.Key * .5f).ToString("0.0") + ": " + kv.Value.ToString("0.00"));
                sb.AppendLine();
            }
            File.WriteAllText("Library/CozyQuestPieceProbe.result", sb.ToString());
        }
        /// <summary>What in the scene still wears the old looks (Library/CozyQuestOldLooks.request): renderers by material and
        /// by the kind of model they draw (Kenney's, the crafted crowns, the kits'), with a few names of each.</summary>
        public static void OldLooks()
        {
            var byMaterial = new SortedDictionary<string, List<string>>();
            foreach (Renderer r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (r is ParticleSystemRenderer) continue;
                Mesh mesh = r.GetComponent<MeshFilter>() ? r.GetComponent<MeshFilter>().sharedMesh : r is SkinnedMeshRenderer sk ? sk.sharedMesh : null;
                string meshName = mesh ? mesh.name : "-";
                string kind = meshName.StartsWith("Kenney") ? "Kenney" : meshName.StartsWith("Kit") || meshName.StartsWith("Vale bank") ? "kit" : "ours";
                foreach (Material m in r.sharedMaterials)
                {
                    if (!m) continue;
                    string key = m.name + " | " + kind;
                    if (!byMaterial.TryGetValue(key, out var list)) byMaterial[key] = list = new List<string>();
                    list.Add(AuditName(r.transform) + " (" + meshName + ")");
                }
            }
            var sb = new StringBuilder();
            foreach (var pair in byMaterial) sb.AppendLine(pair.Value.Count.ToString().PadLeft(5) + "  " + pair.Key + ": " + string.Join("; ", pair.Value.Take(3)));
            File.WriteAllText("Library/CozyQuestOldLooks.result", sb.ToString());
        }
        static Bounds Encapsulated(Bounds a, Bounds b) { a.Encapsulate(b); return a; }
        static string AuditName(Transform t) => t.parent ? t.parent.name + "/" + t.name : t.name;
        static string PlaceText(Vector3 p) => "(" + p.x.ToString("F1") + ", " + p.z.ToString("F1") + ")";
    }
}
