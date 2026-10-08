using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using static CozyQuest.Editor.Sculpt;

namespace CozyQuest.Editor
{
    // ---- The streamed world's nature from the Stylized Nature MegaKit (CC0, Imported/Quaternius/StylizedNatureMegaKit): the
    // storybook restyle (Manas, 2026-10-01: "every model to the new theme ... all of nature"). The woods round the vale grow
    // the kit's broadleaves and firs, its bushes, rocks, mushrooms and ferns, as the vale's own trees are. A chunk's flora is
    // one mesh in one material (WorldChunk), so every kit texture is a slice of one texture array (World/Nature layers) and
    // each point names its slice (Shaders/WildKit.shader); the old vertex-coloured models (logs, stumps, berry bushes, the
    // trees seen from afar) draw from the plain white slice as before. The order of each kind is kept, so the woods grow in
    // the same places and the same kinds of things are solid.
    public static partial class VillageBuilder
    {
        // The texture array's slices (0 is plain white for the old models).
        // The texture array's slices: 0 plain white for the old models, the last plain white for a kit model's painted parts.
        static readonly string[] WildLayerFiles = { null, "Bark_NormalTree", "Leaves_NormalTree", "Leaf_Pine", "Leaves_TwistedTree", "Flowers", "Leaves", "Mushrooms", "Rocks_Diffuse", null };
        const int SliceBark = 1, SliceLeaves = 2, SliceNeedles = 3, SliceBushLeaves = 4, SliceFlowers = 5, SlicePlants = 6, SliceMushrooms = 7, SliceRock = 8, SlicePainted = 9;
        const int WildLayerSize = 1024;
        const float WildCutoff = .45f;

        /// <summary>The nature kit's textures as one texture array, the bark recoloured grey-brown as the vale's is.</summary>
        static Texture2DArray WildLayers()
        {
            var files = System.Array.ConvertAll(WildLayerFiles, f => f == null ? null : StylizedTextures + f + ".png");
            return LayerArray(WorldFolder + "/Nature layers.asset", "Nature layers", files, WildCutoff, (slice, px) =>
            {
                if (slice != SliceBark) return;
                // As the vale's bark (KitBark): its light and dark kept, its hue a weathered grey-brown.
                Color brown = Hex("514840").linear;
                var lumas = new float[px.Length]; float sum = 0f;
                for (int k = 0; k < px.Length; k++) { Color c = px[k]; lumas[k] = .2126f * Mathf.GammaToLinearSpace(c.r) + .7152f * Mathf.GammaToLinearSpace(c.g) + .0722f * Mathf.GammaToLinearSpace(c.b); sum += lumas[k]; }
                float mean = sum / px.Length;
                for (int k = 0; k < px.Length; k++)
                {
                    float s = lumas[k] / Mathf.Max(mean, 1e-3f);
                    px[k] = new Color(Mathf.LinearToGammaSpace(Mathf.Clamp01(brown.r * s)), Mathf.LinearToGammaSpace(Mathf.Clamp01(brown.g * s)), Mathf.LinearToGammaSpace(Mathf.Clamp01(brown.b * s)), 1f);
                }
            });
        }

        /// <summary>Textures as one texture array (BC3, each slice 1024 square, a null file plain white), each slice's mip
        /// maps keeping its cut-out coverage at <paramref name="cutoff"/> (each mip's alpha scaled so as much of it passes as at
        /// full size, else a crown thins to twigs in the distance); <paramref name="adjust"/> may repaint a slice first.
        /// Saved at <paramref name="path"/> (made again each time).</summary>
        static Texture2DArray LayerArray(string path, string name, string[] files, float cutoff, System.Action<int, Color32[]> adjust = null)
        {
            int n = files.Length, size = WildLayerSize;
            var array = new Texture2DArray(size, size, n, TextureFormat.DXT5, true, false) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, anisoLevel = 4, name = name };
            for (int i = 0; i < n; i++)
            {
                var px = new Color32[size * size];
                if (files[i] == null) { for (int k = 0; k < px.Length; k++) px[k] = new Color32(255, 255, 255, 255); }
                else
                {
                    var source = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                    source.LoadImage(File.ReadAllBytes(files[i]));
                    for (int y = 0; y < size; y++)
                        for (int x = 0; x < size; x++)
                            px[y * size + x] = source.GetPixelBilinear((x + .5f) / size, (y + .5f) / size);
                    Object.DestroyImmediate(source);
                    adjust?.Invoke(i, px);
                }
                var slice = new Texture2D(size, size, TextureFormat.RGBA32, true, false);
                slice.SetPixels32(px); slice.Apply(true, false);
                float Coverage(Color32[] p, float scale) { int pass = 0; foreach (Color32 c in p) if (c.a / 255f * scale > cutoff) pass++; return pass / (float)p.Length; }
                float want = Coverage(px, 1f);
                if (want < .995f)
                {
                    for (int mip = 1; mip < slice.mipmapCount; mip++)
                    {
                        Color32[] p = slice.GetPixels32(mip);
                        float lo = .5f, hi = 4f;
                        for (int step = 0; step < 12; step++) { float mid = (lo + hi) * .5f; if (Coverage(p, mid) < want) lo = mid; else hi = mid; }
                        float scale = (lo + hi) * .5f;
                        for (int k = 0; k < p.Length; k++) p[k].a = (byte)Mathf.Clamp(Mathf.RoundToInt(p[k].a * scale), 0, 255);
                        slice.SetPixels32(p, mip);
                    }
                    slice.Apply(false, false);
                }
                EditorUtility.CompressTexture(slice, TextureFormat.DXT5, TextureCompressionQuality.Normal);
                for (int mip = 0; mip < slice.mipmapCount; mip++) array.SetPixelData(slice.GetPixelData<byte>(mip).ToArray(), mip, i);
                Object.DestroyImmediate(slice);
            }
            array.Apply(false, false);
            if (AssetDatabase.LoadAssetAtPath<Texture2DArray>(path)) AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(array, path);
            return array;
        }

        /// <summary>What one of the kit's materials is drawn as in the streamed world: its slice, its colour, whether it is leaves.</summary>
        struct WildLook { public int layer; public Color tint; public bool leaf; public float season; }

        /// <summary>A kit model for the streamed world as one mesh: uv0 its own, uv1 (slice, lean, season, leaf), its colours
        /// the tint (and for leaves the crown's shade, its normals out from the crown as the vale's trees have them). It
        /// leans in the wind up to <paramref name="leanTop"/> metres at its top.</summary>
        static Mesh WildKitMesh(string asset, string model, float height, System.Func<string, WildLook> look, float leanTop, bool sizeByWidth = false, Vector3? fit = null, bool save = true)
        {
            KitPiece piece = RawKitPiece(model, StylizedModels);
            float scale = height / Mathf.Max(sizeByWidth ? Mathf.Max(piece.bounds.size.x, piece.bounds.size.z) : piece.bounds.max.y, .01f);
            var points = new List<Vector3>(); var normals = new List<Vector3>(); var uvs = new List<Vector2>(); var data = new List<Vector4>(); var colours = new List<Color>(); var tris = new List<int>();
            var leafPoints = new List<int>();
            Matrix4x4 size = Matrix4x4.Scale(Vector3.one * scale);
            foreach (var (mesh, names, to) in piece.parts)
            {
                Matrix4x4 m = size * to;
                Vector3[] v = mesh.vertices, nm = mesh.normals; Vector2[] uv = mesh.uv;
                for (int s = 0; s < mesh.subMeshCount; s++)
                {
                    WildLook l = look(names[Mathf.Min(s, names.Length - 1)]);
                    var map = new Dictionary<int, int>();
                    foreach (int i in mesh.GetTriangles(s))
                    {
                        if (!map.TryGetValue(i, out int k))
                        {
                            map[i] = k = points.Count;
                            points.Add(m.MultiplyPoint3x4(v[i])); normals.Add(i < nm.Length ? m.MultiplyVector(nm[i]).normalized : Vector3.up);
                            uvs.Add(i < uv.Length ? uv[i] : Vector2.zero);
                            data.Add(new Vector4(l.layer, 0f, l.season, l.leaf ? 1f : 0f)); colours.Add(l.tint.linear);
                            if (l.leaf) leafPoints.Add(k);
                        }
                        tris.Add(k);
                    }
                }
            }
            // Stretched to a size, where asked (a berry bush the size of the one it stands in for).
            if (fit.HasValue && points.Count > 0)
            {
                var span = new Bounds(points[0], Vector3.zero);
                foreach (Vector3 p in points) span.Encapsulate(p);
                Vector3 k = new Vector3(fit.Value.x / Mathf.Max(span.size.x, .01f), fit.Value.y / Mathf.Max(span.size.y, .01f), fit.Value.z / Mathf.Max(span.size.z, .01f));
                for (int i = 0; i < points.Count; i++) points[i] = Vector3.Scale(points[i], k);
            }
            // Its foot on the origin over its trunk (or its middle, for a bush or a rock).
            float minY = float.MaxValue, maxY = float.MinValue; Vector3 sum = Vector3.zero; int low = 0;
            foreach (Vector3 p in points) { minY = Mathf.Min(minY, p.y); maxY = Mathf.Max(maxY, p.y); }
            foreach (Vector3 p in points) if (p.y < minY + .4f) { sum += p; low++; }
            Vector3 foot = low > 0 ? new Vector3(sum.x / low, Mathf.Max(minY, -.3f), sum.z / low) : Vector3.zero;
            for (int k = 0; k < points.Count; k++) points[k] -= new Vector3(foot.x, 0f, foot.z);
            float top = Mathf.Max(maxY, .01f);
            for (int k = 0; k < points.Count; k++) { float t = Mathf.Clamp01(points[k].y / top); data[k] = new Vector4(data[k].x, leanTop * t * t, data[k].z, data[k].w); }
            // Leaves: lit as one mass, darker inside and under.
            if (leafPoints.Count > 0)
            {
                var crown = new Bounds(points[leafPoints[0]], Vector3.zero);
                foreach (int k in leafPoints) crown.Encapsulate(points[k]);
                foreach (int k in leafPoints)
                {
                    Vector3 d = points[k] - crown.center;
                    Vector3 e = new Vector3(d.x / Mathf.Max(crown.extents.x, .01f), d.y / Mathf.Max(crown.extents.y, .01f), d.z / Mathf.Max(crown.extents.z, .01f));
                    normals[k] = e.sqrMagnitude > 1e-6f ? e.normalized : Vector3.up;
                    float shade = Mathf.Clamp(.42f + .38f * Mathf.Clamp01(e.magnitude) + .28f * Mathf.Clamp01(e.y * .5f + .5f), .42f, 1.05f);
                    colours[k] = new Color(colours[k].r * shade, colours[k].g * shade, colours[k].b * shade * .96f, 1f);
                }
            }
            var made = new Mesh { name = asset, indexFormat = points.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            made.SetVertices(points); made.SetNormals(normals); made.SetUVs(0, uvs); made.SetUVs(1, data); made.SetColors(colours); made.SetTriangles(tris, 0);
            made.RecalculateBounds();
            return save ? SaveMesh(asset, made) : made;
        }

        static WildLook Leaves(int layer, Color tint, float season = .5f) => new WildLook { layer = layer, tint = tint, leaf = true, season = season };
        static WildLook Solid(int layer, Color tint) => new WildLook { layer = layer, tint = tint };
        static string Tone((string name, string hex, int weight)[] tones, string name) { foreach (var t in tones) if (t.name == name) return t.hex; return tones[0].hex; }

        /// <summary>A tree seen from afar: a few soft lumps for its crown in its leaves' colour over a plain trunk, the size of
        /// the near tree (old-style vertex colours: the white slice).</summary>
        static Mesh WildFarTree(string asset, Mesh near, Color leaf, bool fir, int seed)
        {
            Bounds b = near.bounds; var s = Crafted(seed); var rng = new System.Random(seed);
            Color trunk = Hex("5A4A3C");
            s.Tube(new[]{ Vector3.zero, Vector3.up * b.max.y * .55f }, t => Mathf.Lerp(.28f, .14f, t), 6, t => trunk);
            if (fir)
                for (int k = 0; k < 3; k++)
                {
                    float y0 = b.max.y * (.28f + k * .22f), r = Mathf.Lerp(b.extents.x, b.extents.x * .35f, k / 2.5f);
                    s.At(Matrix4x4.Translate(Vector3.up * y0));
                    s.Lathe(new[]{ V(r, 0f), V(r * .55f, b.max.y * .16f), V(0f, b.max.y * .32f) }, 7, (t, q) => Shade(leaf, .82f + .25f * t), 0f, rng.Next());
                    s.At(Matrix4x4.identity);
                }
            else
                for (int k = 0; k < 5; k++)
                {
                    Vector3 at = new Vector3(Range(rng, -.45f, .45f) * b.extents.x, Mathf.Lerp(b.max.y * .45f, b.max.y * .8f, Range(rng, 0f, 1f)), Range(rng, -.45f, .45f) * b.extents.z);
                    s.Blob(at, Vector3.one * Mathf.Min(b.extents.x, b.extents.z) * Range(rng, .55f, .75f), 8, 5, rng, d => Shade(leaf, .78f + .3f * Mathf.Clamp01(d.y * .5f + .5f)), .1f);
                }
            return SaveMesh(asset, s.Build(asset));
        }

        /// <summary>A stump for a felled wild tree: bark round it, pale wood on its cut (the bark slice and the white one).</summary>
        static Mesh WildStumpMesh()
        {
            var points = new List<Vector3>(); var normals = new List<Vector3>(); var uvs = new List<Vector2>(); var data = new List<Vector4>(); var colours = new List<Color>(); var tris = new List<int>();
            const int sides = 12; const float r0 = .36f, r1 = .3f, h = .45f;
            for (int i = 0; i <= sides; i++)
            {
                float a = i * Mathf.PI * 2f / sides; var dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                points.Add(dir * r0 + Vector3.down * .05f); points.Add(dir * r1 + Vector3.up * h);
                normals.Add(dir); normals.Add(dir); uvs.Add(new Vector2(i / (float)sides, 0f)); uvs.Add(new Vector2(i / (float)sides, .35f));
                data.Add(new Vector4(SliceBark, 0f, 0f, 0f)); data.Add(new Vector4(SliceBark, 0f, 0f, 0f)); colours.Add(Color.white); colours.Add(Color.white);
                if (i < sides) { int b = i * 2; tris.AddRange(new[]{ b, b + 1, b + 2, b + 2, b + 1, b + 3 }); }
            }
            int middle = points.Count; Color wood = Hex("C9A27A").linear;
            points.Add(Vector3.up * h); normals.Add(Vector3.up); uvs.Add(Vector2.zero); data.Add(new Vector4(SlicePainted, 0f, 0f, 0f)); colours.Add(wood);
            for (int i = 0; i <= sides; i++)
            {
                float a = i * Mathf.PI * 2f / sides;
                points.Add(new Vector3(Mathf.Cos(a) * r1, h, Mathf.Sin(a) * r1)); normals.Add(Vector3.up); uvs.Add(Vector2.zero); data.Add(new Vector4(SlicePainted, 0f, 0f, 0f)); colours.Add(Shade(wood, .85f));
                if (i < sides) tris.AddRange(new[]{ middle, middle + 2 + i, middle + 1 + i });
            }
            var mesh = new Mesh { name = "Wild kit stump" };
            mesh.SetVertices(points); mesh.SetNormals(normals); mesh.SetUVs(0, uvs); mesh.SetUVs(1, data); mesh.SetColors(colours); mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            return SaveMesh("Wild kit stump", mesh);
        }

        /// <summary>Gives the streamed world's chunk kit the nature kit's trees, stump, bushes, rocks and woodland floor, and the
        /// Wild kit material for its flora and its stone; the berry bushes the kit's leaves round their own berries. Its grass,
        /// flowers, tufts, pebbles and logs stay.</summary>
        static string StorybookWildKit(ChunkKit kit)
        {
            if (!kit) return "Wild kit: no chunk kit";
            Texture2DArray layers = WildLayers();
            Material wild = ShaderMaterial("Wild kit", "CozyQuest/Wild kit");
            wild.SetTexture("_Layers", layers); wild.SetFloat("_Cutoff", WildCutoff); wild.SetFloat("_Wrap", .55f); wild.SetFloat("_Rim", .2f);
            wild.SetFloat("_Glow", .35f); wild.SetFloat("_Seasonal", .5f); wild.SetFloat("_LeafShadow", .6f); wild.SetFloat("_SeeThrough", 1f); wild.SetFloat("_Wind", 1f);
            EditorUtility.SetDirty(wild);
            Color bark = Color.white;
            // Eight trees as before: five broadleaves in the vale's greens (one turning gold) and three firs; then the wide
            // lands' own (2026-10-05): the maple woods' orange, gold and rust broadleaves, the marsh's dull olive ones and a
            // stunted fir. Each tree's family is what the kinds of land choose from (ChunkLayout.TreeFamily).
            var trees = new (string model, float height, bool fir, string tone, int family)[]
            {
                ("CommonTree_1", 6.4f, false, "fresh", 0), ("CommonTree_2", 6.8f, false, "deep", 0), ("CommonTree_3", 7.4f, false, "lime", 0), ("CommonTree_4", 7.2f, false, "fresh", 0),
                ("CommonTree_5", 6.2f, false, "gold", 0), ("Pine_1", 7.4f, true, "deep", 1), ("Pine_2", 7.8f, true, "blue", 1), ("Pine_4", 8.6f, true, "deep", 1),
                ("CommonTree_1", 6.6f, false, "orange", 2), ("CommonTree_3", 7.2f, false, "gold", 2), ("CommonTree_2", 7.0f, false, "rust", 2), ("CommonTree_5", 6.4f, false, "orange", 2),
                ("CommonTree_4", 5.6f, false, "olive", 3), ("CommonTree_2", 5.2f, false, "olive", 3), ("Pine_2", 5.4f, true, "deep", 3),
            };
            int n = trees.Length;
            kit.trees = new Mesh[n]; kit.farTrees = new Mesh[n]; kit.treeHeights = new float[n]; kit.treeFamily = new int[n];
            for (int i = 0; i < n; i++) kit.treeFamily[i] = trees[i].family;
            for (int i = 0; i < n; i++)
            {
                var t = trees[i];
                Color leaf = Hex(t.fir ? Tone(KitNeedleTones, t.tone) : Tone(KitLeafTones, t.tone));
                kit.trees[i] = WildKitMesh("Wild kit tree " + i, t.model, t.height, name => name.Contains("Bark") ? Solid(SliceBark, bark) : Leaves(t.fir ? SliceNeedles : SliceLeaves, leaf), .22f);
                // (The sculpt makes its colours linear itself: given the linear leaf, the far firs' deep greens went black.)
                kit.farTrees[i] = WildFarTree("Wild kit tree afar " + i, kit.trees[i], leaf, t.fir, 600 + i);
                kit.treeHeights[i] = kit.trees[i].bounds.max.y;
            }
            kit.stump = WildStumpMesh();
            string[] bushTones = { "deep", "fresh", "lime" };
            kit.bushes = new Mesh[bushTones.Length];
            for (int i = 0; i < bushTones.Length; i++)
            {
                Color leaf = Hex(Tone(KitBushTones, bushTones[i]));
                kit.bushes[i] = WildKitMesh("Wild kit bush " + i, i == 1 ? "Bush_Common_Flowers" : "Bush_Common", 1.1f + i * .12f,
                    name => name.Contains("Flower") ? Solid(SliceFlowers, Color.white) : name.Contains("Twisted") ? Leaves(SliceBushLeaves, leaf) : Leaves(SliceLeaves, leaf), .08f);
            }
            // The rocks the size the old ones were (the pickaxe's collider round them is the same).
            float[] rockSizes = { 1.45f, 1.35f, 1.5f };
            kit.rocks = new Mesh[3];
            for (int i = 0; i < 3; i++) kit.rocks[i] = WildKitMesh("Wild kit rock " + i, "Rock_Medium_" + (i + 1), rockSizes[i], _ => Solid(SliceRock, Color.white), 0f, true);
            // The woodland floor in its old order (log, old stump, red and pale mushrooms, low stump, fern): the mushrooms and the
            // fern from the kit, the wood as it was.
            if (kit.details != null && kit.details.Length >= 6)
            {
                kit.details[2] = WildKitMesh("Wild kit red mushrooms", "Mushroom_Common", .42f, _ => Solid(SliceMushrooms, Color.white), .02f);
                kit.details[3] = WildKitMesh("Wild kit pale mushrooms", "Mushroom_Common", .36f, _ => Solid(SliceMushrooms, Hex("F2E2C8")), .02f);
                kit.details[5] = WildKitMesh("Wild kit fern", "Fern_1", 1.3f, _ => Leaves(SlicePlants, Color.white), .05f, true);
            }
            // The berry bushes: the kit's bush leaves in each kind's green, the size of its old bush, with its own berries, stems
            // and flowers as before (they draw from the white slice by their colours).
            int kinds = Berries.All.Length;
            if (kit.berryBushes == null || kit.berryBushes.Length != kinds) { kit.berryBushes = new Mesh[kinds]; kit.berryBare = new Mesh[kinds]; }
            for (int i = 0; i < kinds && i < BerryLooks.Length; i++)
            {
                BerryLook b = BerryLooks[i];
                Color leaf = Hex(b.leaf);
                Mesh leaves = WildKitMesh("berry leaves", "Bush_Common", b.height, _ => Leaves(SliceBushLeaves, leaf), .06f, false, new Vector3(b.width * 1.1f, b.height * 1.05f, b.width * 1.1f), false);
                foreach (bool laden in new[]{ true, false })
                {
                    berryKitLeaves = true;
                    Mesh rest = BerryBushMesh(i, laden);
                    berryKitLeaves = false;
                    var whole = new Mesh { name = "Wild kit berry bush " + Berries.All[i].id + (laden ? "" : " bare"), indexFormat = IndexFormat.UInt32 };
                    whole.CombineMeshes(new[]{ new CombineInstance { mesh = leaves, transform = Matrix4x4.identity }, new CombineInstance { mesh = rest, transform = Matrix4x4.identity } }, true, true);
                    Object.DestroyImmediate(rest);
                    Mesh saved = SaveMesh(whole.name, whole);
                    if (laden) kit.berryBushes[i] = saved; else kit.berryBare[i] = saved;
                }
                Object.DestroyImmediate(leaves);
            }
            kit.flora = wild; kit.stone = wild;
            kit.water = AssetDatabase.LoadAssetAtPath<Material>(Root + "/Materials/Vale river water (Uber).mat");
            EditorUtility.SetDirty(kit);
            int points = 0;
            foreach (Mesh m in kit.trees) points += m.vertexCount;
            return "Wild kit: the streamed woods' " + n + " trees (5 broadleaves, 3 firs, 4 autumn, 3 marsh), stump, " + kit.bushes.Length + " bushes, 3 rocks, mushrooms and fern from the Stylized Nature MegaKit in one texture array of "
                + layers.depth + " slices (" + points + " points across the trees); far trees " + kit.farTrees[0].vertexCount + "–" + kit.farTrees[n - 1].vertexCount + " points";
        }
    }
}
