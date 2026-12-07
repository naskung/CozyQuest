using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static CozyQuest.Editor.Sculpt;

namespace CozyQuest.Editor
{
    // ---- The vale's trees and bushes from Quaternius's Stylized Nature MegaKit (CC0, Imported/Quaternius/StylizedNatureMegaKit):
    // the nature half of step three of the storybook restyle (Manas, 2026-10-01: "do every step"). Five broadleaves and five
    // firs with painted bark and cut-out leaves, and two bushes, drawn in the Storybook kit shader as the houses are. Their
    // leaves are the kit's white leaf masks tinted, so the vale keeps its late-summer greens with a few trees turning gold and
    // orange. A tree is still an ordinary village tree (as Tree makes them): its trunk node holds the collider, the axe and a
    // thin stump of bark, hidden inside the kit's trunk while the tree stands; its crown node holds the whole kit tree, which
    // sways from its foot and falls whole.
    public static partial class VillageBuilder
    {
        const string StylizedModels = MegaKitImport.Folder + "Models/", StylizedTextures = MegaKitImport.Folder + "Textures/";
        static readonly string[] KitBroadleaves = { "CommonTree_1", "CommonTree_2", "CommonTree_3", "CommonTree_4", "CommonTree_5" };
        static readonly string[] KitFirs = { "Pine_1", "Pine_2", "Pine_3", "Pine_4", "Pine_5" };
        // The leaves' tones and how often each comes: deep and fresh greens, a yellow-green, a few turning gold and orange.
        static readonly (string name, string hex, int weight)[] KitLeafTones = { ("deep", "4F7D2F", 5), ("fresh", "6F9F36", 6), ("lime", "9DB847", 4), ("gold", "E0AE3C", 2), ("orange", "DC7432", 2),
            // The wide lands' own (never picked at random in the vale): the maple woods' rust, the marsh's dull olive.
            ("rust", "B8502E", 0), ("olive", "6E7A3A", 0) };
        static readonly (string name, string hex, int weight)[] KitNeedleTones = { ("deep", "3C6A3A", 1), ("blue", "426E58", 1) };
        static readonly (string name, string hex, int weight)[] KitBushTones = { ("deep", "4A7A30", 3), ("fresh", "6A9C38", 4), ("lime", "93B444", 2) };
        /// <summary>The materials of textured kit clusters laid by ValeProps (by the name it is given as a material).</summary>
        static readonly Dictionary<string, Material[]> kitLooks = new Dictionary<string, Material[]>();

        static string KitTone((string name, string hex, int weight)[] tones, System.Random rng)
        {
            int total = 0; foreach (var t in tones) total += t.weight;
            int pick = rng.Next(total);
            foreach (var t in tones) { if (pick < t.weight) return t.name; pick -= t.weight; }
            return tones[0].name;
        }

        /// <summary>Points of one of a kit model's materials gathered into a mesh of their own (uvs, normals and tangents kept).</summary>
        sealed class KitMeshBuilder
        {
            readonly List<Vector3> points = new List<Vector3>(), normals = new List<Vector3>();
            readonly List<Vector4> tangents = new List<Vector4>(); readonly List<Vector2> uvs = new List<Vector2>();
            readonly List<int> triangles = new List<int>();
            public bool Empty => triangles.Count == 0;
            public void Add(Mesh mesh, int sub, Matrix4x4 m)
            {
                Vector3[] v = mesh.vertices, n = mesh.normals; Vector4[] t = mesh.tangents; Vector2[] uv = mesh.uv;
                var map = new Dictionary<int, int>();
                int Index(int i)
                {
                    if (map.TryGetValue(i, out int k)) return k;
                    map[i] = k = points.Count;
                    points.Add(m.MultiplyPoint3x4(v[i]));
                    normals.Add(i < n.Length ? m.MultiplyVector(n[i]).normalized : Vector3.up);
                    if (i < t.Length) { Vector3 d = m.MultiplyVector(new Vector3(t[i].x, t[i].y, t[i].z)).normalized; tangents.Add(new Vector4(d.x, d.y, d.z, t[i].w)); }
                    else tangents.Add(new Vector4(1f, 0f, 0f, 1f));
                    uvs.Add(i < uv.Length ? uv[i] : Vector2.zero);
                    return k;
                }
                bool mirrored = m.determinant < 0f;
                int[] tri = mesh.GetTriangles(sub);
                for (int i = 0; i + 2 < tri.Length; i += 3)
                {
                    triangles.Add(Index(tri[i]));
                    triangles.Add(Index(mirrored ? tri[i + 2] : tri[i + 1]));
                    triangles.Add(Index(mirrored ? tri[i + 1] : tri[i + 2]));
                }
            }
            /// <summary>The middle of the points within a hand's breadth of the ground's height (the import's y = 0).</summary>
            public Vector3 Foot()
            {
                Vector3 sum = Vector3.zero; int count = 0;
                foreach (Vector3 p in points) if (p.y > -.05f && p.y < .6f) { sum += p; count++; }
                return count > 0 ? new Vector3(sum.x / count, 0f, sum.z / count) : Vector3.zero;
            }
            public Mesh Build(string name, Vector3 shift)
            {
                var moved = new List<Vector3>(points.Count);
                foreach (Vector3 p in points) moved.Add(p - shift);
                var mesh = new Mesh { name = name, indexFormat = moved.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
                mesh.SetVertices(moved); mesh.SetNormals(normals); mesh.SetTangents(tangents); mesh.SetUVs(0, uvs); mesh.SetTriangles(triangles, 0);
                mesh.RecalculateBounds();
                return mesh;
            }
        }

        sealed class KitTreeModel { public Mesh bark, leaves; public float height; }
        static readonly Dictionary<string, KitTreeModel> kitTreeModels = new Dictionary<string, KitTreeModel>();

        /// <summary>A kit tree's bark and its leaves, as two meshes with the trunk's foot at the origin.</summary>
        static KitTreeModel KitTreeMeshes(string name)
        {
            if (kitTreeModels.TryGetValue(name, out KitTreeModel model) && model.bark && model.leaves) return model;
            KitPiece piece = RawKitPiece(name, StylizedModels);
            var bark = new KitMeshBuilder(); var leaves = new KitMeshBuilder();
            foreach (var (mesh, materials, to) in piece.parts)
                for (int s = 0; s < mesh.subMeshCount; s++)
                    (materials[Mathf.Min(s, materials.Length - 1)].Contains("Bark") ? bark : leaves).Add(mesh, s, to);
            if (bark.Empty || leaves.Empty) throw new System.Exception("the kit tree " + name + " has no bark or no leaves");
            Vector3 foot = bark.Foot();
            model = new KitTreeModel
            {
                bark = SaveMesh("Kit tree " + name + " bark", bark.Build("Kit tree " + name + " bark", foot)),
                leaves = SaveMesh("Kit tree " + name + " leaves", RoundCrown(leaves.Build("Kit tree " + name + " leaves", foot))),
                height = piece.bounds.max.y,
            };
            kitTreeModels[name] = model;
            return model;
        }
        /// <summary>A kit model as one mesh, a submesh to each of its materials, at the size given: standing on the origin over
        /// its middle where asked (a prop), else where the kit put it (a plant, its foot at the origin already). The names of
        /// its materials come back in the submeshes' order.</summary>
        static Mesh KitModelMesh(string folder, string name, float scale, bool stand, out string[] materials)
        {
            KitPiece piece = RawKitPiece(name, folder);
            Matrix4x4 place = Matrix4x4.Scale(Vector3.one * scale);
            if (stand) place *= Matrix4x4.Translate(new Vector3(-piece.bounds.center.x, -piece.bounds.min.y, -piece.bounds.center.z));
            var parts = new Dictionary<string, KitMeshBuilder>();
            foreach (var (mesh, names, to) in piece.parts)
                for (int s = 0; s < mesh.subMeshCount; s++)
                {
                    string key = names[Mathf.Min(s, names.Length - 1)];
                    if (!parts.TryGetValue(key, out KitMeshBuilder b)) parts[key] = b = new KitMeshBuilder();
                    b.Add(mesh, s, place * to);
                }
            materials = new string[parts.Count];
            var combine = new CombineInstance[parts.Count];
            int k = 0;
            foreach (var pair in parts) { materials[k] = pair.Key; combine[k] = new CombineInstance { mesh = pair.Value.Build(name, Vector3.zero), transform = Matrix4x4.identity }; k++; }
            string asset = "Kit " + name + (Mathf.Approximately(scale, 1f) ? "" : " at " + scale.ToString("0.##"));
            var whole = new Mesh { name = asset };
            whole.CombineMeshes(combine, false, false);
            foreach (CombineInstance c in combine) Object.DestroyImmediate(c.mesh);
            whole.RecalculateBounds();
            return SaveMesh(asset, whole);
        }
        static Mesh KitBushMesh(string name, float scale, out string[] materials) => KitModelMesh(StylizedModels, name, scale, false, out materials);

        /// <summary>A plant from the kit (grass, flowers, ferns, clover...) at the size given, registered for ValeProps' textured
        /// clusters; returns the look's name.</summary>
        static string KitPlantLook(string name, float scale, out Mesh mesh)
        {
            string key = "Kit plant " + name;
            if (kitPlants.TryGetValue(key, out mesh) && mesh && kitLooks.ContainsKey(key)) return key;
            mesh = KitModelMesh(StylizedModels, name, scale, false, out string[] materials);
            kitPlants[key] = mesh;
            kitLooks[key] = System.Array.ConvertAll(materials, KitPlantMaterial);
            return key;
        }
        static readonly Dictionary<string, Mesh> kitPlants = new Dictionary<string, Mesh>();
        /// <summary>The nature kit's plants put down where given (each turned, and tipped forward by its tilt in degrees, as
        /// grass hangs over a wall's edge), one object a model in its textures, casting no shadow.</summary>
        static void KitScatter(string name, List<(string model, float scale, Vector3 at, float yaw, float tilt)> items, Transform parent)
        {
            var byModel = new Dictionary<string, List<CombineInstance>>();
            var models = new Dictionary<string, (Mesh mesh, string[] materials)>();
            foreach (var (model, scale, at, yaw, tilt) in items)
            {
                if (!byModel.TryGetValue(model, out var list))
                {
                    byModel[model] = list = new List<CombineInstance>();
                    Mesh made = KitModelMesh(StylizedModels, model, 1f, false, out string[] names);
                    models[model] = (made, names);
                }
                list.Add(new CombineInstance { mesh = models[model].mesh, transform = Matrix4x4.TRS(at, Quaternion.Euler(0f, yaw, 0f) * Quaternion.Euler(tilt, 0f, 0f), Vector3.one * scale) });
            }
            Transform group = Node(name, Vector3.zero, parent);
            foreach (var pair in byModel)
            {
                string[] materials = models[pair.Key].materials;
                var subs = new CombineInstance[materials.Length];
                for (int s = 0; s < materials.Length; s++)
                {
                    var parts = new List<CombineInstance>();
                    foreach (CombineInstance c in pair.Value) parts.Add(new CombineInstance { mesh = c.mesh, subMeshIndex = s, transform = c.transform });
                    var sub = new Mesh { indexFormat = IndexFormat.UInt32 };
                    sub.CombineMeshes(parts.ToArray(), true, true);
                    subs[s] = new CombineInstance { mesh = sub, transform = Matrix4x4.identity };
                }
                var whole = new Mesh { name = "Vale " + name + " " + pair.Key, indexFormat = IndexFormat.UInt32 };
                whole.CombineMeshes(subs, false, false);
                foreach (CombineInstance c in subs) Object.DestroyImmediate(c.mesh);
                var go = new GameObject(pair.Key, typeof(MeshFilter), typeof(MeshRenderer));
                go.transform.SetParent(group, false);
                go.GetComponent<MeshFilter>().sharedMesh = SaveMesh(whole.name, whole);
                var r = go.GetComponent<MeshRenderer>(); r.sharedMaterials = System.Array.ConvertAll(materials, KitPlantMaterial); r.shadowCastingMode = ShadowCastingMode.Off;
            }
        }
        // The plants of the drifts by the houses, walls, fences and lanes, and the size each is grown to.
        static readonly (string name, float scale)[] KitFlowerKinds = { ("Flower_3_Group", .3f), ("Flower_4_Group", .26f), ("Flower_3_Single", .3f), ("Flower_4_Single", .28f), ("Clover_1", .38f) };
        static readonly (string name, float scale)[] KitGrassKinds = { ("Grass_Common_Short", .38f), ("Grass_Wispy_Short", .45f), ("Grass_Common_Tall", .3f), ("Plant_1", .45f) };
        /// <summary>The material for one of the nature kit's material names on a plant.</summary>
        static Material KitPlantMaterial(string kitName)
        {
            if (kitName.Contains("Flower")) return KitFlowers();
            if (kitName.Contains("Leaves_NormalTree")) return KitLeaves("Leaves_NormalTree", "leaves", KitLeafTones, "fresh");
            if (kitName.Contains("Leaves_TwistedTree")) return KitLeaves("Leaves_TwistedTree", "bush leaves", KitBushTones, "fresh");
            if (kitName.Contains("Mushroom")) return KitMaterialAt("Kit mushrooms", StylizedTextures + "Mushrooms.png", null, Color.white, 0f, false, .1f);
            bool grass = kitName.Contains("Grass");
            Material m = grass ? KitMaterialAt("Kit grass", StylizedTextures + "Grass.png", null, Color.white, 0f, true, .04f)
                : KitMaterialAt("Kit plant leaves", StylizedTextures + "Leaves.png", null, Color.white, .5f, true, .04f);
            m.SetFloat("_Foliage", 1f); m.SetFloat("_Wrap", .6f); m.SetFloat("_Seasonal", grass ? .8f : .5f); m.SetFloat("_ShadowStrength", .7f);
            return m;
        }

        /// <summary>A crown lit as one soft mass rather than as its many leaf cards: each point's normal pointing out from the
        /// crown's middle, and its colour (Storybook kit's vertex shade) darker towards the middle and the underside, as the
        /// leaves inside a real crown are in each other's shade.</summary>
        static Mesh RoundCrown(Mesh mesh)
        {
            Bounds crown = mesh.bounds;
            Vector3[] points = mesh.vertices, normals = mesh.normals;
            var colours = new Color[points.Length];
            for (int i = 0; i < points.Length; i++)
            {
                Vector3 d = points[i] - crown.center;
                Vector3 e = new Vector3(d.x / Mathf.Max(crown.extents.x, .01f), d.y / Mathf.Max(crown.extents.y, .01f), d.z / Mathf.Max(crown.extents.z, .01f));
                float out01 = Mathf.Clamp01(e.magnitude), up01 = Mathf.Clamp01(e.y * .5f + .5f);
                normals[i] = e.sqrMagnitude > 1e-6f ? e.normalized : Vector3.up;
                float shade = Mathf.Clamp(.42f + .38f * out01 + .28f * up01, .42f, 1.05f);
                colours[i] = new Color(shade, shade, shade * .96f, 1f);
            }
            mesh.normals = normals; mesh.colors = colours;
            return mesh;
        }

        // ---- Their materials: painted bark with its normal map; leaves and needles cut out, both sides lit as one mass.
        static Material KitBark()
        {
            // The painted bark is a salmon brown (139, 88, 66 on average) that the golden light turns pink: recoloured, most
            // of the way, to a weathered grey-brown (its light and dark kept).
            string texture = StylizedTextures + "Bark_NormalTree.png";
            Material m = KitMaterialAt("Kit bark", texture, StylizedTextures + "Bark_NormalTree_Normal.png", Color.white, 0f, false, .05f);
            Color brown = Hex("514840");     // the warm sun browns it further
            m.SetColor("_Recolour", new Color(brown.r, brown.g, brown.b, 1f)); m.SetFloat("_RecolourLuma", KitTextureLuma(texture));
            m.SetFloat("_Rim", .1f);
            return m;
        }
        static Material KitLeaves(string texture, string kind, (string name, string hex, int weight)[] tones, string tone)
        {
            string hex = tones[0].hex;
            foreach (var t in tones) if (t.name == tone) hex = t.hex;
            Material m = KitMaterialAt("Kit " + kind + " " + tone, StylizedTextures + texture + ".png", null, Hex(hex), .5f, true, .04f);
            m.SetFloat("_Foliage", 1f); m.SetFloat("_Wrap", .6f); m.SetFloat("_Rim", .24f); m.SetFloat("_Seasonal", .5f); m.SetFloat("_VertexShade", 1f);
            m.SetFloat("_ShadowStrength", .55f);     // the leaves' shadows on each other soft, so the crown reads as one mass
            return m;
        }
        static Material KitFlowers()
        {
            Material m = KitMaterialAt("Kit flowers", StylizedTextures + "Flowers.png", null, Color.white, .5f, true, .06f);
            m.SetFloat("_Foliage", 1f); m.SetFloat("_Wrap", .5f);
            return m;
        }

        static Mesh kitStump, kitFirStump;
        /// <summary>The stump a felled kit tree leaves, and what fills its trunk node while it stands (hidden in the kit's
        /// trunk): a tapering cylinder of bark, in the trunk node's frame (y from -1 to 1, scaled .45 across and the tree's
        /// size up).</summary>
        static Mesh KitStump(bool fir)
        {
            Mesh made = fir ? kitFirStump : kitStump;
            if (made) return made;
            float bottom = fir ? .24f : .36f, top = fir ? .1f : .18f;
            const int sides = 10;
            var points = new List<Vector3>(); var normals = new List<Vector3>(); var uvs = new List<Vector2>(); var tris = new List<int>();
            for (int i = 0; i <= sides; i++)
            {
                float a = i * Mathf.PI * 2f / sides; var dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                points.Add(dir * bottom + Vector3.down); points.Add(dir * top + Vector3.up);
                normals.Add(dir); normals.Add(dir);
                uvs.Add(new Vector2(i / (float)sides, 0f)); uvs.Add(new Vector2(i / (float)sides, 1f));
                if (i < sides) { int b = i * 2; tris.AddRange(new[]{ b, b + 1, b + 2, b + 2, b + 1, b + 3 }); }
            }
            // The cut: a disc at the top (what shows once the stump is all that is left).
            int middle = points.Count; points.Add(Vector3.up); normals.Add(Vector3.up); uvs.Add(new Vector2(.5f, .5f));
            for (int i = 0; i <= sides; i++)
            {
                float a = i * Mathf.PI * 2f / sides;
                points.Add(new Vector3(Mathf.Cos(a) * top, 1f, Mathf.Sin(a) * top)); normals.Add(Vector3.up); uvs.Add(new Vector2(.5f + Mathf.Cos(a) * .1f, .5f + Mathf.Sin(a) * .1f));
                if (i < sides) tris.AddRange(new[]{ middle, middle + 2 + i, middle + 1 + i });
            }
            var mesh = new Mesh { name = fir ? "Kit fir stump" : "Kit stump" };
            mesh.SetVertices(points); mesh.SetNormals(normals); mesh.SetUVs(0, uvs); mesh.SetTriangles(tris, 0);
            mesh.RecalculateTangents(); mesh.RecalculateBounds();
            made = SaveMesh(mesh.name, mesh);
            if (fir) kitFirStump = made; else kitStump = made;
            return made;
        }

        /// <summary>A vale tree from the kit, an ordinary village tree (Tree) in every way but its looks: a broadleaf or a fir
        /// about 6.6 or 7.4 m tall at scale 1, its leaves in the tone given.</summary>
        static void KitTree(Vector3 pos, float scale, Transform p, bool fir, int variant, string tone)
        {
            KitTreeModel model = KitTreeMeshes((fir ? KitFirs : KitBroadleaves)[variant % 5]);
            float size = (fir ? 7.4f : 6.6f) * scale / Mathf.Max(model.height, 1f);
            var trunk = new GameObject("Tree trunk", typeof(MeshFilter), typeof(MeshRenderer));
            trunk.transform.SetParent(p, false); trunk.transform.localPosition = pos + Vector3.up * scale; trunk.transform.localScale = new Vector3(.45f, scale, .45f);
            trunk.GetComponent<MeshFilter>().sharedMesh = KitStump(fir);
            trunk.GetComponent<MeshRenderer>().sharedMaterial = KitBark();
            var solid = trunk.AddComponent<CapsuleCollider>(); solid.height = 2f; solid.radius = .5f;
            Transform crown = Node("Tree crown", pos, p);
            // The canopy first: what the orchard's apples and a felled tree's leaves are found from.
            Quaternion turn = Quaternion.Euler(0f, variant * 137.5f % 360f, 0f);
            foreach (var (name, mesh, material) in new[]{ (fir ? "Evergreen canopy" : "Broadleaf canopy", model.leaves, fir ? KitLeaves("Leaf_Pine", "needles", KitNeedleTones, tone) : KitLeaves("Leaves_NormalTree", "leaves", KitLeafTones, tone)), ("Tree bark", model.bark, KitBark()) })
            {
                var part = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
                part.transform.SetParent(crown, false); part.transform.localRotation = turn; part.transform.localScale = Vector3.one * size;
                part.GetComponent<MeshFilter>().sharedMesh = mesh; part.GetComponent<MeshRenderer>().sharedMaterial = material;
            }
            Sway(crown, 2.6f, pos.x * .37f + pos.z * .61f, 1.15f, .5f);
            var resource = trunk.AddComponent<ChoppableTree>(); resource.crown = crown;
            SetWorldId(resource, "tree", pos);
        }
    }
}
