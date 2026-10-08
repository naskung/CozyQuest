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
            // The storybook restyle (2026-10-01): a painted stone face (StoneFaces), drawn by ValeRock with the list it was
            // laid into, in place of Kenney's fluted pieces (which read as brown planks).
            if (paintedStone)
            {
                if (!stoneRuns.TryGetValue(into, out var runs)) stoneRuns[into] = runs = new List<(Vector2, Vector2, float, float, Vector2, float)>();
                runs.Add((a, b, foot, top, face.normalized, outset));
                return Mathf.Max(1, Mathf.RoundToInt(length / piece));
            }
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
            GameObject made = null;
            if (stoneRuns.TryGetValue(facets, out var runs)) { made = StoneFaces(name, runs, parent, seed); stoneRuns.Remove(facets); }
            if (stoneBoulders.TryGetValue(facets, out var rocks)) { GameObject b = KitBoulders(name, rocks, parent); made = made ? made : b; stoneBoulders.Remove(facets); }
            if (facets.Count == 0) return made;
            NatureLook look = ValeRockLook(seed); look.mossy = mossy;
            return MeshObject(name, NatureMesh("Vale " + name, facets, look), Vector3.zero, Vector3.one, ValeStoneMat(), parent);
        }

        // ---- Painted stone (the storybook restyle, Manas 2026-10-01: "every model to the new theme"): the vale's rock faces as
        // gently uneven faces of the Stylized Nature MegaKit's painted rocks (Rocks_Diffuse, blue-grey stone with moss), and its
        // boulders the kit's own rocks, in the Storybook kit shader.
        static bool paintedStone = true;
        static readonly Dictionary<List<Facet>, List<(Vector2 a, Vector2 b, float foot, float top, Vector2 face, float outset)>> stoneRuns =
            new Dictionary<List<Facet>, List<(Vector2, Vector2, float, float, Vector2, float)>>();
        static readonly Dictionary<List<Facet>, List<(Vector3 at, float across, float yaw, bool tall, int kind)>> stoneBoulders =
            new Dictionary<List<Facet>, List<(Vector3, float, float, bool, int)>>();
        /// <summary>The walls' stone: the Medieval Village MegaKit's fieldstone in mortar (the west house's ground storey), with
        /// its normal map, a shade greener and darker so it sits in the grass (Manas: the nature kit's painted rock, its moss
        /// dark blobs on a flat sheet, "looked cut out and pasted on").</summary>
        static Material PaintedRock()
        {
            Material m = KitMaterialAt("Kit stone wall", MedievalTextures + "T_UnevenBrick_BaseColor.png", MedievalTextures + "Normals/T_UnevenBrick_Normal.png", Hex("D9DCCB"), 0f, false, .06f);
            m.SetFloat("_Wrap", .45f); m.SetFloat("_Rim", .1f); m.SetFloat("_SeeThrough", 1f); m.SetFloat("_BumpScale", 1.1f);
            return m;
        }
        /// <summary>Stone walls along lines, each a solid block of the kit's fieldstone (Manas: a sheet "looks like paper" where
        /// a wall ends): its face from its foot to under its top a little out from the line, a few centimetres past each end
        /// (so turns close), nearly flat and leaning back a little; a course of capstones standing a hand out over it; its top
        /// as deep as the wall, its back in the bank and both its ends closed. The stone 2 m to a repeat.</summary>
        static GameObject StoneFaces(string name, List<(Vector2 a, Vector2 b, float foot, float top, Vector2 face, float outset)> runs, Transform parent, int seed)
        {
            var points = new List<Vector3>(); var uvs = new List<Vector2>(); var tris = new List<int>();
            const float thick = .55f, capOut = .07f, capFoot = .2f, capTop = .06f;
            // A flat four-sided face of its own points, wound to look along `outward`.
            void Quad(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, Vector2 u0, Vector2 u1, Vector2 u2, Vector2 u3, Vector3 outward)
            {
                int k = points.Count;
                points.Add(p0); points.Add(p1); points.Add(p2); points.Add(p3); uvs.Add(u0); uvs.Add(u1); uvs.Add(u2); uvs.Add(u3);
                if (Vector3.Dot(Vector3.Cross(p1 - p0, p2 - p0), outward) >= 0f) tris.AddRange(new[]{ k, k + 1, k + 2, k, k + 2, k + 3 });
                else tris.AddRange(new[]{ k, k + 2, k + 1, k, k + 3, k + 2 });
            }
            foreach (var (a0, b0, foot, top, face, outset) in runs)
            {
                float length = Vector2.Distance(a0, b0);
                Vector2 dir = (b0 - a0) / length, a = a0 - dir * .12f, b = b0 + dir * .12f;
                length += .24f;
                float lean = -.08f * (top - foot), under = top - capFoot;
                Vector3 Raise(Vector2 p, float y) => new Vector3(p.x, y, p.y);
                float U(Vector2 p) => (p.x * dir.x + p.y * dir.y) / 2f;
                // The face.
                int nu = Mathf.Max(2, Mathf.CeilToInt(length / .45f)), nv = Mathf.Max(2, Mathf.CeilToInt((under - foot) / .4f));
                int start = points.Count;
                for (int j = 0; j <= nv; j++)
                    for (int i = 0; i <= nu; i++)
                    {
                        float t = i / (float)nu, h = j / (float)nv, y = Mathf.Lerp(foot, under, h);
                        Vector2 p = Vector2.Lerp(a, b, t) + face * outset;
                        // A built wall: nearly flat, bellying a little here and there (not at its ends and top, where it
                        // meets the ends and the capstones), leaning back as dry-stone walls do.
                        float edge = Mathf.Min(1f, Mathf.Min(t, 1f - t) * 8f) * (j == nv ? 0f : 1f);
                        float bulge = (Mathf.PerlinNoise(p.x * .9f + seed * .01f, y * 1.1f + p.y * .7f) - .5f) * .08f * edge;
                        Vector2 at = p + face * (bulge + lean * h);
                        points.Add(Raise(at, y));
                        uvs.Add(new Vector2(U(p), y / 2f));
                    }
                Vector3 along = new Vector3(dir.x, 0f, dir.y), outward = new Vector3(face.x, 0f, face.y);
                bool flip = Vector3.Dot(Vector3.Cross(Vector3.up, along), outward) < 0f;
                for (int j = 0; j < nv; j++)
                    for (int i = 0; i < nu; i++)
                    {
                        int p00 = start + j * (nu + 1) + i, p10 = p00 + 1, p01 = p00 + nu + 1, p11 = p01 + 1;
                        if (!flip) tris.AddRange(new[]{ p00, p01, p10, p10, p01, p11 });
                        else tris.AddRange(new[]{ p00, p10, p01, p10, p11, p01 });
                    }
                // The block round it: where its face, its capstones and its back stand from the line, at each end.
                Vector2 A = a + face * outset, B = b + face * outset;
                Vector2 faceA = A + face * lean, faceB = B + face * lean, capA = A + face * (lean + capOut), capB = B + face * (lean + capOut);
                Vector2 backA = A + face * (lean - thick), backB = B + face * (lean - thick), footBackA = A - face * thick, footBackB = B - face * thick;
                float high = top + capTop;
                // The capstones: their underside, their front and their top (as deep as the wall), and the back into the bank.
                Quad(Raise(faceA, under), Raise(faceB, under), Raise(capB, under), Raise(capA, under), new Vector2(U(A), 0f), new Vector2(U(B), 0f), new Vector2(U(B), capOut / 2f), new Vector2(U(A), capOut / 2f), Vector3.down);
                Quad(Raise(capA, under), Raise(capB, under), Raise(capB, high), Raise(capA, high), new Vector2(U(A), under / 2f), new Vector2(U(B), under / 2f), new Vector2(U(B), high / 2f), new Vector2(U(A), high / 2f), outward);
                Quad(Raise(capA, high), Raise(capB, high), Raise(backB, high), Raise(backA, high), new Vector2(U(A), .3f), new Vector2(U(B), .3f), new Vector2(U(B), .3f + (thick + capOut) / 2f), new Vector2(U(A), .3f + (thick + capOut) / 2f), Vector3.up);
                Quad(Raise(backA, high), Raise(backB, high), Raise(footBackB, foot), Raise(footBackA, foot), new Vector2(U(A), high / 2f), new Vector2(U(B), high / 2f), new Vector2(U(B), foot / 2f), new Vector2(U(A), foot / 2f), -outward);
                // Both ends closed: the wall's thickness from its foot to under the capstones, and the capstones' over it.
                foreach (var (end, cap, back, footBack, sign) in new[]{ (A, capA, backA, footBackA, -1f), (B, capB, backB, footBackB, 1f) })
                {
                    Vector3 outEnd = along * sign;
                    Vector2 faceTop = end + face * lean;
                    float d = thick / 2f;
                    Quad(Raise(end, foot), Raise(faceTop, under), Raise(back + (footBack - back) * 0f, under), Raise(footBack, foot), new Vector2(0f, foot / 2f), new Vector2(0f, under / 2f), new Vector2(d, under / 2f), new Vector2(d, foot / 2f), outEnd);
                    Quad(Raise(cap, under), Raise(cap, high), Raise(back, high), Raise(back, under), new Vector2(0f, under / 2f), new Vector2(0f, high / 2f), new Vector2(d, high / 2f), new Vector2(d, under / 2f), outEnd);
                }
            }
            var mesh = new Mesh { name = "Vale " + name, indexFormat = points.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            mesh.SetVertices(points); mesh.SetUVs(0, uvs); mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals(); mesh.RecalculateTangents(); mesh.RecalculateBounds();
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(parent, false);
            go.GetComponent<MeshFilter>().sharedMesh = SaveMesh("Vale " + name, mesh);
            go.GetComponent<MeshRenderer>().sharedMaterial = PaintedRock();
            return go;
        }
        /// <summary>Boulders as the nature kit's rocks (three shapes), each about as wide as asked, its foot sunk a little; a
        /// tall one stood up half as high again. One object in the kit's rock texture.</summary>
        static GameObject KitBoulders(string name, List<(Vector3 at, float across, float yaw, bool tall, int kind)> rocks, Transform parent)
        {
            var parts = new List<CombineInstance>();
            foreach (var (at, across, yaw, tall, kind) in rocks)
            {
                Mesh rock = KitModelMesh(StylizedModels, "Rock_Medium_" + (kind + 1), 1f, true, out _);
                float k = across / Mathf.Max(rock.bounds.size.x, rock.bounds.size.z);
                Vector3 size = new Vector3(k, k * (tall ? 1.5f : 1f), k);
                parts.Add(new CombineInstance { mesh = rock, transform = Matrix4x4.TRS(at - Vector3.up * across * .12f, Quaternion.Euler(0f, yaw, 0f), size) });
            }
            var whole = new Mesh { name = "Vale " + name + " (kit)", indexFormat = IndexFormat.UInt32 };
            whole.CombineMeshes(parts.ToArray(), true, true);
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(parent, false);
            go.GetComponent<MeshFilter>().sharedMesh = SaveMesh("Vale " + name + " (kit)", whole);
            Material rockLook = KitMaterialAt("Kit rock", StylizedTextures + "Rocks_Diffuse.png", null, Color.white, 0f, false, .06f);
            go.GetComponent<MeshRenderer>().sharedMaterial = rockLook;
            return go;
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
            if (paintedStone)
            {
                if (!stoneBoulders.TryGetValue(into, out var list)) stoneBoulders[into] = list = new List<(Vector3, float, float, bool, int)>();
                list.Add((at, across, yaw, shapes == ValeTallRockShapes, rng.Next(3)));
                return;
            }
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
