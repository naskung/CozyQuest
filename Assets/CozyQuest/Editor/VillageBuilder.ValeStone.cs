using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using static CozyQuest.Editor.Sculpt;

namespace CozyQuest.Editor
{
    // ---- The vale's stone, from free kits in place of rows of little stones (Manas, 2026-10-01: "the stones along the sides
    // are little stones set in a row and look silly — change everything made like that"). Rock faces are Kenney's Nature Kit
    // cliff pieces (CC0) stood side by side along any line, a plain lower tier and a top tier with a lip of grass; boulders
    // are its rocks; paving is Quaternius's Stylized Nature MegaKit flagstones (CC0), coloured from the kit's own painted
    // texture. Everything is recoloured into our palette and drawn in the craft material, like the rest of the map.
    public static partial class VillageBuilder
    {
        // ---- Rock faces.
        static readonly Dictionary<string, List<Facet>> cliffCells = new Dictionary<string, List<Facet>>();
        /// <summary>A Kenney cliff piece's faces in a unit cell: x across (-.5 to .5), y up (0 to 1), z from its face (0)
        /// back into the bank (1). Kenney's pieces face -z; which way is worked out from the faces, so an import that turns
        /// them round cannot put the flutes at the back.</summary>
        static List<Facet> CliffCell(string model)
        {
            if (cliffCells.TryGetValue(model, out List<Facet> cell)) return cell;
            List<Facet> f = KenneyFacets(model);
            if (f.Count == 0) throw new System.Exception("the Kenney model " + model + " is missing (" + NatureModels + ")");
            Bounds b = FacetBounds(f);
            int front = 0, rear = 0;                          // the fluted face is many faces, the back a plain one
            foreach (Facet t in f)
            {
                Vector3 n = Vector3.Cross(t.b - t.a, t.c - t.a).normalized;
                if (n.z < -.2f) front++; else if (n.z > .2f) rear++;
            }
            float flip = front >= rear ? 1f : -1f;
            var m = Matrix4x4.Scale(new Vector3(1f / b.size.x, 1f / b.size.y, flip / b.size.z))
                * Matrix4x4.Translate(new Vector3(-b.center.x, -b.min.y, flip > 0f ? -b.min.z : -b.max.z));
            cell = Moved(f, m);
            if (flip < 0f)                                   // a mirror turns faces inside out: wind them back
                for (int i = 0; i < cell.Count; i++) cell[i] = new Facet { a = cell[i].a, b = cell[i].c, c = cell[i].b, stuff = cell[i].stuff };
            cliffCells[model] = cell;
            return cell;
        }

        /// <summary>One cliff piece filling a box: <paramref name="foot"/> the middle of its face at the bottom, across along
        /// <paramref name="right"/> (its full width), up <paramref name="height"/>, back <paramref name="depth"/> away from
        /// <paramref name="face"/>.</summary>
        static void CliffPiece(List<Facet> into, string model, Vector3 foot, Vector3 right, float height, Vector3 face, float depth)
        {
            Vector3 back = -face.normalized * depth, up = Vector3.up * height;
            if (Vector3.Dot(Vector3.Cross(right, up), back) < 0f) right = -right;     // keep the cell right-handed
            var m = new Matrix4x4(right, up, back, new Vector4(foot.x, foot.y, foot.z, 1f));
            into.AddRange(Moved(CliffCell(model), m));
        }

        /// <summary>A rock face along a line on the ground, from <paramref name="foot"/> up to <paramref name="top"/>, facing
        /// <paramref name="face"/>: pieces about <paramref name="piece"/> metres wide, each a little wider than its share, turned
        /// a degree or two and set in or out a few centimetres, so they read as one rough face. Faces taller than 1.7 m are two
        /// tiers. With <paramref name="grass"/> the top tier carries Kenney's lip of grass over its edge.</summary>
        static int CliffRun(List<Facet> into, Vector2 a, Vector2 b, float foot, float top, Vector2 face, System.Random rng,
            bool grass = true, float depth = .55f, float piece = 1.25f, float outset = .06f)
        {
            float length = Vector2.Distance(a, b), height = top - foot;
            if (length < .05f || height < .05f) return 0;
            Vector2 along = (b - a) / length;
            face = face.normalized;
            int n = Mathf.Max(1, Mathf.RoundToInt(length / piece));
            bool tiers = height > 1.7f;
            for (int k = 0; k < n; k++)
            {
                Vector2 middle = Vector2.Lerp(a, b, (k + .5f) / n);
                float turn = Range(rng, -2.5f, 2.5f) * Mathf.Deg2Rad;
                Vector2 dir = new Vector2(along.x * Mathf.Cos(turn) - along.y * Mathf.Sin(turn), along.x * Mathf.Sin(turn) + along.y * Mathf.Cos(turn));
                Vector2 out2 = Vector2.Dot(new Vector2(dir.y, -dir.x), face) >= 0f ? new Vector2(dir.y, -dir.x) : new Vector2(-dir.y, dir.x);
                Vector3 right = new Vector3(dir.x, 0f, dir.y) * (length / n * Range(rng, 1.06f, 1.14f));
                Vector3 facing = new Vector3(out2.x, 0f, out2.y);
                Vector2 at = middle + out2 * (outset + Range(rng, -.035f, .035f));
                if (tiers)
                {
                    float split = foot + height * Range(rng, .48f, .56f);
                    CliffPiece(into, "cliff_large_rock", new Vector3(at.x, foot, at.y), right, split - foot + .06f, facing, depth);
                    Vector2 upper = at + out2 * Range(rng, -.06f, .02f) + dir * Range(rng, -.12f, .12f);
                    CliffPiece(into, grass ? "cliff_top_rock" : "cliff_rock", new Vector3(upper.x, split - .04f, upper.y), right, top - split + .04f, facing, depth * .8f);
                }
                else CliffPiece(into, grass ? "cliff_top_rock" : "cliff_large_rock", new Vector3(at.x, foot, at.y), right, height, facing, depth);
            }
            return n;
        }

        /// <summary>How the vale's rock is coloured: a slate grey stone, so it stands apart from the sunlit grass (a warm or
        /// mid-grey one read as pale yellow walls under the golden 15:30 sun), darker low down, paler where it faces up, with the Kenney pieces'
        /// grass in the meadow's greens.</summary>
        static NatureLook ValeRockLook(int seed) => new NatureLook
        {
            seed = seed,
            stone = Mix(ArtPalette.StoneDark, ArtPalette.StoneCool, .25f), stoneDark = Mix(ArtPalette.StoneDark, Hex("4A4741"), .5f),
            stoneLight = Mix(ArtPalette.StoneCool, ArtPalette.StoneDark, .3f),
            // Kenney's grass hanging over the edge in the meadow's own light greens (its darkest read as dark teeth).
            grass = new[]{ Mix(ArtPalette.GrassDeep, ArtPalette.GrassBlade, .6f), ArtPalette.GrassBlade, ArtPalette.GrassSun },
        };
        /// <summary>Rock faces (or boulders) as one object in the craft material, saved as the mesh "Vale <name>".</summary>
        static GameObject ValeRock(string name, List<Facet> facets, Transform parent, int seed, bool mossy = false)
        {
            if (facets.Count == 0) return null;
            NatureLook look = ValeRockLook(seed); look.mossy = mossy;
            return MeshObject(name, NatureMesh("Vale " + name, facets, look), Vector3.zero, Vector3.one, ValeStoneMat(), parent);
        }
        const string StoneMat = "Storybook stone";
        /// <summary>Storybook craft as it is, but its painted detail stone on everything but the green (the grass lips keep
        /// a soft mottle), so earthy brown rock faces never take wood grain (the craft material guesses from colour).</summary>
        static string ValeStoneMat()
        {
            Material stone = ShaderMaterial(StoneMat, "CozyQuest/Storybook lit");
            var craft = AssetDatabase.LoadAssetAtPath<Material>(Root + "/Materials/Storybook craft.mat");
            if (craft) stone.CopyPropertiesFromMaterial(craft);
            string painted = Root + "/Textures/Painted/";
            stone.SetFloat("_Detail", .8f); stone.SetFloat("_DetailScale", .5f);
            stone.SetTexture("_DetailWood", AssetDatabase.LoadAssetAtPath<Texture2D>(painted + "Painted stone.png"));
            stone.SetTexture("_DetailStone", AssetDatabase.LoadAssetAtPath<Texture2D>(painted + "Painted stone.png"));
            stone.SetTexture("_DetailSoft", AssetDatabase.LoadAssetAtPath<Texture2D>(painted + "Painted soft.png"));
            stone.SetVector("_DetailLuma", new Vector4(KitTextureLuma(painted + "Painted stone.png"), KitTextureLuma(painted + "Painted stone.png"), KitTextureLuma(painted + "Painted soft.png"), 0f));
            EditorUtility.SetDirty(stone);
            palette[StoneMat] = stone;
            return StoneMat;
        }

        // ---- Boulders.
        static readonly string[] ValeBoulderShapes = { "rock_largeA", "rock_largeB", "rock_largeC", "rock_largeD", "rock_largeE", "rock_largeF" };
        static readonly string[] ValeTallRockShapes = { "rock_tallA", "rock_tallB", "rock_tallC" };
        static readonly string[] ValeSmallRockShapes = { "rock_smallB", "rock_smallC", "rock_smallD" };
        /// <summary>A Kenney rock set on the ground at <paramref name="at"/> (its foot sunk a little), about
        /// <paramref name="across"/> metres across, turned to <paramref name="yaw"/>.</summary>
        static void Boulder(List<Facet> into, string[] shapes, Vector3 at, float across, float yaw, System.Random rng)
        {
            List<Facet> rock = Model(shapes[rng.Next(shapes.Length)], 0f, across);
            into.AddRange(Moved(rock, Matrix4x4.TRS(at - Vector3.up * across * .08f, Quaternion.Euler(0f, yaw, 0f), Vector3.one)));
        }

        // ---- Flagstones.
        /// <summary>A MegaKit model's triangles, each corner with its normal and its colour read from the kit's painted
        /// texture (in linear space, as every vertex colour of ours is).</summary>
        sealed class PaintedModel { public Vector3[] points, normals; public Color[] colours; public Vector2[] uvs; public int[] triangles; public Bounds bounds; }
        static readonly Dictionary<string, PaintedModel> paintedModels = new Dictionary<string, PaintedModel>();
        static readonly Dictionary<string, Texture2D> megaKitTextures = new Dictionary<string, Texture2D>();
        static PaintedModel MegaKitModel(string model, string texture)
        {
            if (paintedModels.TryGetValue(model, out PaintedModel painted)) return painted;
            if (!megaKitTextures.TryGetValue(texture, out Texture2D tex) || !tex)
            {
                string file = MegaKitImport.Folder + "Textures/" + texture + ".png";
                if (!File.Exists(file)) throw new System.Exception("the MegaKit texture " + file + " is missing");
                tex = new Texture2D(2, 2, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave };
                tex.LoadImage(File.ReadAllBytes(file));
                megaKitTextures[texture] = tex;
            }
            var go = AssetDatabase.LoadAssetAtPath<GameObject>(MegaKitImport.Folder + "Models/" + model + ".fbx");
            if (!go) throw new System.Exception("the MegaKit model " + model + " is missing (" + MegaKitImport.Folder + "Models)");
            var points = new List<Vector3>(); var normals = new List<Vector3>(); var colours = new List<Color>(); var uvs = new List<Vector2>(); var tris = new List<int>();
            foreach (MeshFilter f in go.GetComponentsInChildren<MeshFilter>(true))
            {
                Mesh m = f.sharedMesh;
                if (!m) continue;
                Matrix4x4 to = go.transform.worldToLocalMatrix * f.transform.localToWorldMatrix;
                Vector3[] v = m.vertices, nm = m.normals; Vector2[] uv = m.uv;
                int start = points.Count;
                for (int i = 0; i < v.Length; i++)
                {
                    points.Add(to.MultiplyPoint3x4(v[i]));
                    normals.Add(i < nm.Length ? to.MultiplyVector(nm[i]).normalized : Vector3.up);
                    Color c = i < uv.Length ? tex.GetPixelBilinear(uv[i].x, uv[i].y) : Color.gray;
                    Color linear = c.linear; linear.a = .08f;    // alpha is the craft material's gloss
                    colours.Add(linear);
                    uvs.Add(i < uv.Length ? uv[i] : Vector2.zero);
                }
                foreach (int t in m.triangles) tris.Add(start + t);
            }
            painted = new PaintedModel { points = points.ToArray(), normals = normals.ToArray(), colours = colours.ToArray(), uvs = uvs.ToArray(), triangles = tris.ToArray() };
            painted.bounds = new Bounds(painted.points.Length > 0 ? painted.points[0] : Vector3.zero, Vector3.zero);
            foreach (Vector3 p in painted.points) painted.bounds.Encapsulate(p);
            paintedModels[model] = painted;
            return painted;
        }

        /// <summary>The flagstones drawn in the kit's own painted texture (Storybook kit), not the colours read from it.</summary>
        static string FlagstoneMat()
        {
            Material m = KitMaterialAt("Kit path stones", MegaKitImport.Folder + "Textures/PathRocks_Diffuse.png", null, Color.white, 0f, false, .08f);
            m.SetFloat("_SeeThrough", 0f);
            palette["Kit path stones"] = m;
            return "Kit path stones";
        }
        /// <summary>Flagstones put down one model at a time and saved as one mesh.</summary>
        sealed class Flagstones
        {
            public readonly List<Vector3> points = new List<Vector3>(), normals = new List<Vector3>();
            public readonly List<Color> colours = new List<Color>(); public readonly List<Vector2> uvs = new List<Vector2>(); public readonly List<int> triangles = new List<int>();
            public int count;
            /// <summary>A MegaKit path model laid with its middle at <paramref name="at"/> (x, z; y the ground there), turned
            /// <paramref name="yaw"/> and scaled to about <paramref name="across"/> metres, pressed flat to a little under half
            /// its height and sunk, so its stones' tops lie nearly level, a few centimetres proud of the ground.</summary>
            public void Lay(string model, Vector3 at, float yaw, float across)
            {
                PaintedModel p = MegaKitModel(model, "PathRocks_Diffuse");
                float k = across / Mathf.Max(.01f, Mathf.Max(p.bounds.size.x, p.bounds.size.z));
                Matrix4x4 m = Matrix4x4.TRS(at - Vector3.up * .03f, Quaternion.Euler(0f, yaw, 0f), new Vector3(k, k * .4f, k))
                    * Matrix4x4.Translate(new Vector3(-p.bounds.center.x, 0f, -p.bounds.center.z));
                int start = points.Count;
                for (int i = 0; i < p.points.Length; i++)
                {
                    points.Add(m.MultiplyPoint3x4(p.points[i]));
                    normals.Add(m.MultiplyVector(p.normals[i]).normalized);
                    colours.Add(p.colours[i]);
                    uvs.Add(p.uvs[i]);
                }
                foreach (int t in p.triangles) triangles.Add(start + t);
                count++;
            }
            public Mesh Build(string name)
            {
                var mesh = new Mesh { name = name, indexFormat = points.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
                mesh.SetVertices(points); mesh.SetNormals(normals); mesh.SetColors(colours); mesh.SetUVs(0, uvs); mesh.SetTriangles(triangles, 0);
                mesh.RecalculateTangents();
                mesh.RecalculateBounds();
                return SaveMesh(name, mesh);
            }
        }
        static readonly string[] FlagstonesWide = { "RockPath_Round_Wide", "RockPath_Square_Wide" };
        static readonly string[] FlagstonesThin = { "RockPath_Round_Thin", "RockPath_Square_Thin" };
        static readonly string[] FlagstonesSmall = { "RockPath_Round_Small_1", "RockPath_Round_Small_2", "RockPath_Round_Small_3", "RockPath_Square_Small_1", "RockPath_Square_Small_2", "RockPath_Square_Small_3" };
    }
}
