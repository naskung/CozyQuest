using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;
using static CozyQuest.Editor.Sculpt;

namespace CozyQuest.Editor
{
    // ---- Kenney nature (2026-09-30): the map's trees, bushes, rocks, tall grass, wildflowers and woodland floor are Kenney's
    // (CC0) — the Nature Kit (Imported/Kenney/NatureKit) and the Fantasy Town Kit's firs and round tree — recoloured into our
    // palette face by face: darker below and sunlit on top, each face nudged a little so no two are alike. They stand where
    // the old ones stood (the same chunk layouts, the same village trees, bushes and rocks, the same colliders) and are drawn
    // in the same materials, so a wood still thins out between the camera and the wanderer and the seasons still colour it.
    // The map, its areas, the camera, the farm, the building, the wanderer: none of them change, and the pass checks that
    // they did not (Library/CozyQuestNature.txt). A copy of the scene as it was is kept first (Assets/Scenes/Backups).
    public static partial class VillageBuilder
    {
        const string NatureModels = KenneyImport.NatureFolder + "Models/";
        const string NatureBackup = "Assets/Scenes/Backups/SampleScene (before Kenney nature).unity";

        // What a face is made of: from its material's name in the Nature Kit, from the palette under it in the Town Kit.
        enum Matter { Leaf, Grass, Bark, Heart, Stone, Earth, Bloom, Pale }
        struct Facet { public Vector3 a, b, c; public Matter stuff; }

        /// <summary>How a model is coloured: its leaves (shade, body, sunlit tip), its grass, bark, cut wood, stone and moss,
        /// its flowers or mushroom caps, and whatever is pale (a mushroom's stalk).</summary>
        sealed class NatureLook
        {
            public Color[] leaf = ArtPalette.Crowns[0];
            public Color[] grass = { ArtPalette.GrassDeep, ArtPalette.GrassBlade, ArtPalette.GrassSun };
            public Color bark = ArtPalette.Bark, barkLight = ArtPalette.BarkLight, heart = Hex("D4AE78"), ring = Hex("B48A58");
            public Color stone = Mix(ArtPalette.StoneWarm, ArtPalette.StoneCool, .5f), stoneLight = ArtPalette.StonePale, stoneDark = ArtPalette.StoneDark, moss = ArtPalette.StoneMoss;
            public Color bloom = ArtPalette.Daisy, pale = Hex("F2E8D6");
            /// <summary>Grass on it is moss (a rock's top), and its bark is a birch's.</summary>
            public bool mossy, birch;
            public int seed = 1;
            /// <summary>Above zero, the leaves are drawn as soft round clumps of about this much of the crown's width, set over
            /// the Kenney crown's own faces (its silhouette kept), instead of its flat facets.</summary>
            public float puff;
            /// <summary>Above zero, faces meeting at up to this many degrees are shaded as one soft surface (firs, rocks).</summary>
            public float soft;
            /// <summary>How far its top leans in the wind, in metres (baked into the model's uv.x, rising as height ^ swayPower).</summary>
            public float sway, swayPower = 1.6f;
            /// <summary>For a tree: no clump hangs lower than this, in metres above its foot (the model stands on y 0), so what
            /// stops the wanderer and the townsfolk under it (the trunk's reach round its crown at body height,
            /// ChoppableTree.Skirt) is no wider than the old crown's. Zero for bushes, which sit on the ground.</summary>
            public float clearUnder;
            public NatureLook Flat() { var copy = (NatureLook)MemberwiseClone(); copy.puff = 0f; return copy; }
        }
        // The six crowns of the palette, the third (spring green) a little deeper, so it stays green in the evening sun.
        static Color[] CrownTones(int crown) => crown == 2 ? new[]{ Hex("4F7A2E"), Hex("86A83E"), Hex("B2C55A") } : ArtPalette.Crowns[crown];
        // Broadleaves, birches and willows are clumped (NatureLook.puff), firs and rocks soft-shaded, and everything that grows
        // leans a little in the wind (the isometric village look, 2026-09-30).
        static NatureLook Broadleaf(int crown, int seed) => new NatureLook { leaf = CrownTones(crown), grass = CrownTones(crown), pale = ArtPalette.BarkLight, seed = seed, puff = .21f, sway = .1f, clearUnder = 2.25f };
        static NatureLook Fir(bool dark, int seed) => new NatureLook
        {
            leaf = dark ? new[]{ Hex("1F4632"), Hex("2F6040"), Hex("52804F") } : new[]{ ArtPalette.NeedleDeep, Hex("3B6C45"), Hex("6E9A58") },
            bark = Mix(ArtPalette.Bark, ArtPalette.ClayAged, .3f), seed = seed, soft = 58f, sway = .08f,
        };
        static NatureLook Birch(int seed) => new NatureLook { leaf = new[]{ Hex("4E7A34"), Hex("7FA848"), Hex("A8C860") }, birch = true, seed = seed, puff = .19f, sway = .11f, clearUnder = 2.25f };
        static NatureLook Willow(int seed) => new NatureLook { leaf = new[]{ Hex("35592E"), ArtPalette.WillowDeep, ArtPalette.WillowLight }, bark = Mix(ArtPalette.Bark, ArtPalette.StoneDark, .35f), seed = seed, puff = .22f, sway = .1f, clearUnder = 2.25f };
        static NatureLook Rocky(int seed) => new NatureLook { mossy = true, seed = seed, soft = 40f };
        static NatureLook Grassy(int tone, int seed) => new NatureLook
        {
            grass = tone == 2 ? new[]{ Hex("7C7A40"), Hex("A0A054"), Hex("BDB872") } : tone == 1 ? new[]{ Hex("4E8236"), Hex("74A444"), Hex("9CC05C") }
                : new[]{ ArtPalette.GrassMoss, Hex("5E9444"), Hex("86B458") },
            seed = seed, sway = .07f, swayPower = 1.3f,
        };

        /// <summary>Whether the Nature Kit is in the project (the pass needs it; without it everything stays as it is).</summary>
        static bool NatureReady() => AssetDatabase.LoadAssetAtPath<GameObject>(NatureModels + "tree_oak.fbx") && AssetDatabase.LoadAssetAtPath<GameObject>(KitModels + "tree.fbx");

        static Matter MadeOf(string material)
        {
            string m = material.ToLowerInvariant();
            if (m.Contains("leaf") || m.Contains("leafs")) return Matter.Leaf;
            if (m.Contains("grass")) return Matter.Grass;
            if (m.Contains("inner")) return Matter.Heart;
            if (m.Contains("wood") || m.Contains("bark")) return Matter.Bark;
            if (m.Contains("stone")) return Matter.Stone;
            if (m.Contains("dirt")) return Matter.Earth;
            if (m.Contains("color")) return Matter.Bloom;
            return Matter.Pale;
        }
        // A Town Kit face by the palette under it: green is leaves, warm is wood, the rest is stone.
        static Matter KitMatter(Vector2 uv)
        {
            Vector2 at = KitNudge(uv);
            Color t = kitPalette.GetPixelBilinear(at.x, at.y);
            if (t.g > t.r + .04f && t.g >= t.b) return Matter.Leaf;
            return t.r > t.b + .06f ? Matter.Bark : Matter.Stone;
        }

        /// <summary>A Kenney model's faces in its own space, each with what it is made of: a Nature Kit model by name, a Town
        /// Kit model with "ftk:" before its name.</summary>
        static List<Facet> KenneyFacets(string model)
        {
            var facets = new List<Facet>();
            bool town = model.StartsWith("ftk:");
            string file = town ? KitModels + model.Substring(4) + ".fbx" : NatureModels + model + ".fbx";
            var go = AssetDatabase.LoadAssetAtPath<GameObject>(file);
            if (!go) { Debug.LogWarning("CozyQuest: no Kenney model " + file); return facets; }
            if (town && !KitLoad()) return facets;
            foreach (MeshFilter f in go.GetComponentsInChildren<MeshFilter>(true))
            {
                Mesh m = f.sharedMesh;
                if (!m) continue;
                Matrix4x4 to = go.transform.worldToLocalMatrix * f.transform.localToWorldMatrix;
                Material[] materials = f.TryGetComponent(out MeshRenderer r) ? r.sharedMaterials : Array.Empty<Material>();
                Vector3[] v = m.vertices; Vector2[] uv = m.uv;
                for (int s = 0; s < m.subMeshCount; s++)
                {
                    Matter named = MadeOf(s < materials.Length && materials[s] ? materials[s].name : "");
                    int[] t = m.GetTriangles(s);
                    for (int i = 0; i + 2 < t.Length; i += 3)
                    {
                        Matter stuff = !town ? named : uv.Length == v.Length ? KitMatter((uv[t[i]] + uv[t[i + 1]] + uv[t[i + 2]]) / 3f) : Matter.Bark;
                        facets.Add(new Facet { a = to.MultiplyPoint3x4(v[t[i]]), b = to.MultiplyPoint3x4(v[t[i + 1]]), c = to.MultiplyPoint3x4(v[t[i + 2]]), stuff = stuff });
                    }
                }
            }
            return facets;
        }
        static Bounds FacetBounds(List<Facet> facets)
        {
            var b = new Bounds(facets.Count > 0 ? facets[0].a : Vector3.zero, Vector3.zero);
            foreach (Facet f in facets) { b.Encapsulate(f.a); b.Encapsulate(f.b); b.Encapsulate(f.c); }
            return b;
        }
        static List<Facet> Moved(List<Facet> facets, Matrix4x4 m)
        {
            var moved = new List<Facet>(facets.Count);
            foreach (Facet f in facets) moved.Add(new Facet { a = m.MultiplyPoint3x4(f.a), b = m.MultiplyPoint3x4(f.b), c = m.MultiplyPoint3x4(f.c), stuff = f.stuff });
            return moved;
        }
        /// <summary>The model stood on the ground at the origin (the middle of its foot) and sized: to a height, or across.</summary>
        static List<Facet> Fit(List<Facet> facets, float height = 0f, float across = 0f)
        {
            if (facets.Count == 0) return facets;
            Bounds b = FacetBounds(facets);
            float k = height > 0f ? height / Mathf.Max(b.size.y, 1e-4f) : across / Mathf.Max(Mathf.Max(b.size.x, b.size.z), 1e-4f);
            // The middle of its foot: the points in the lowest few hundredths of it (a tree's trunk, a rock's base).
            Vector3 foot = Vector3.zero; int n = 0;
            foreach (Facet f in facets)
                foreach (Vector3 p in new[]{ f.a, f.b, f.c })
                    if (p.y <= b.min.y + b.size.y * .06f) { foot += p; n++; }
            foot = n > 0 ? foot / n : b.center; foot.y = b.min.y;
            return Moved(facets, Matrix4x4.Scale(Vector3.one * k) * Matrix4x4.Translate(-foot));
        }
        static List<Facet> Model(string model, float height = 0f, float across = 0f) => Fit(KenneyFacets(model), height, across);
        static float natureUnit;
        // What one of the Nature Kit's own units comes in as (its tree_default stands 1.708 of them), so its small things
        // keep their sizes against each other: a buttercup lower than a tulip, a tuft higher than a clover.
        static float NatureUnit()
        {
            if (natureUnit <= 0f) natureUnit = Mathf.Max(FacetBounds(KenneyFacets("tree_default")).size.y / 1.708f, 1e-4f);
            return natureUnit;
        }
        /// <summary>A Nature Kit model at <paramref name="metres"/> metres to each of its own units.</summary>
        static List<Facet> Sized(string model, float metres)
        {
            List<Facet> facets = KenneyFacets(model);
            return Fit(facets, FacetBounds(facets).size.y / NatureUnit() * metres);
        }
        /// <summary>A bush: a Kenney tree's crown sat on the ground, a little squat and sunk into the grass, and now and then
        /// a smaller one beside it.</summary>
        static Mesh Bush(string name, string model, float across, bool pair, NatureLook look)
        {
            var rng = new System.Random(look.seed);
            List<Facet> Crown(float wide) => Moved(Fit(KenneyFacets(model).FindAll(f => f.stuff == Matter.Leaf), 0f, wide), Matrix4x4.Scale(new Vector3(1f, .78f, 1f)));
            var facets = Crown(pair ? across * .78f : across);
            if (pair)
            {
                float a = Range(rng, 0f, 6.28f);
                facets.AddRange(Moved(Crown(across * .5f), Matrix4x4.TRS(new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * across * .4f, Quaternion.Euler(0f, Range(rng, 0f, 360f), 0f), Vector3.one)));
            }
            if (look.puff <= 0f) look.puff = .3f;
            if (look.sway <= 0f) look.sway = .045f;
            look.clearUnder = 0f;
            return NatureMesh(name, Moved(facets, Matrix4x4.Translate(Vector3.down * across * .06f)), look);
        }

        static Color Ramp(Color[] tones, float t) =>
            t < .5f ? Color.Lerp(tones[0], tones[1], t * 2f) : Color.Lerp(tones[1], tones[tones.Length - 1], (t - .5f) * 2f);
        // One face's colour: its stuff's colour, graded by how high it sits in its part (t) and which way it faces, and nudged.
        static Color Paint(NatureLook look, Matter stuff, float t, Vector3 normal, System.Random rng)
        {
            float up = normal.y, sun = Mathf.Max(0f, up);
            Color c; float gloss;
            switch (stuff)
            {
                case Matter.Leaf:
                    c = Ramp(look.leaf, Mathf.Clamp01(t * .75f + sun * .3f));
                    if (up < -.25f) c = Color.Lerp(c, look.leaf[0], .45f);
                    gloss = .04f; break;
                case Matter.Grass when look.mossy:
                    c = Color.Lerp(look.moss, ArtPalette.GrassDeep, .35f * sun); gloss = .04f; break;
                case Matter.Grass:
                    c = Ramp(look.grass, Mathf.Clamp01(t * .9f + sun * .08f)); gloss = .03f; break;
                case Matter.Bark:
                    c = look.birch ? (rng.NextDouble() < .22 ? ArtPalette.BirchMark : Color.Lerp(ArtPalette.BirchBark, Hex("D6CAB4"), (float)rng.NextDouble() * .6f))
                        : Color.Lerp(look.bark, look.barkLight, Mathf.Clamp01(.2f + .5f * t + .2f * sun));
                    gloss = .06f; break;
                case Matter.Heart:
                    c = up > .5f ? look.heart : look.ring; gloss = .1f; break;
                case Matter.Stone: case Matter.Earth:
                    c = Color.Lerp(look.stoneDark, look.stone, Mathf.Clamp01(.45f + .35f * t + .25f * sun));
                    if (up > .65f) c = Color.Lerp(c, look.stoneLight, .35f);
                    gloss = .1f; break;
                case Matter.Bloom:
                    c = Color.Lerp(look.bloom, Color.white, .12f * sun); gloss = .12f; break;
                default:
                    c = look.pale; gloss = .08f; break;
            }
            float nudge = 1f + ((float)rng.NextDouble() - .5f) * .1f;
            return new Color(Mathf.Clamp01(c.r * nudge), Mathf.Clamp01(c.g * nudge), Mathf.Clamp01(c.b * nudge), gloss);
        }
        /// <summary>Faces as a mesh, each coloured by <see cref="Paint"/> (stored in linear space, as every vertex colour of ours
        /// is), and saved as a mesh asset: flat facets, or softly shaded ones (<see cref="NatureLook.soft"/>), with the leaves
        /// drawn as round clumps when the look asks (<see cref="NatureLook.puff"/>). uv.x says how far each point leans in the
        /// wind (<see cref="NatureLook.sway"/>; the Wild foliage and Storybook lit shaders read it).</summary>
        static Mesh NatureMesh(string name, List<Facet> facets, NatureLook look)
        {
            var low = new Dictionary<Matter, float>(); var high = new Dictionary<Matter, float>();
            foreach (Facet f in facets)
            {
                float lo = Mathf.Min(f.a.y, Mathf.Min(f.b.y, f.c.y)), hi = Mathf.Max(f.a.y, Mathf.Max(f.b.y, f.c.y));
                low[f.stuff] = low.TryGetValue(f.stuff, out float l) ? Mathf.Min(l, lo) : lo;
                high[f.stuff] = high.TryGetValue(f.stuff, out float h) ? Mathf.Max(h, hi) : hi;
            }
            var rng = new System.Random(look.seed);
            var points = new List<Vector3>(facets.Count * 3); var normals = new List<Vector3>(facets.Count * 3);
            var colours = new List<Color>(facets.Count * 3); var tris = new List<int>(facets.Count * 3);
            List<Facet> leaves = look.puff > 0f ? facets.FindAll(f => f.stuff == Matter.Leaf) : null;
            bool puffed = leaves != null && leaves.Count > 0;
            var kept = puffed ? facets.FindAll(f => f.stuff != Matter.Leaf) : facets;
            // Soft shading: each corner takes the faces round its point that turn from its own by no more than look.soft.
            Dictionary<Vector3Int, List<Vector3>> round = null;
            Vector3Int Key(Vector3 p) => new Vector3Int(Mathf.RoundToInt(p.x * 5000f), Mathf.RoundToInt(p.y * 5000f), Mathf.RoundToInt(p.z * 5000f));
            if (look.soft > 0f)
            {
                round = new Dictionary<Vector3Int, List<Vector3>>();
                foreach (Facet f in kept)
                {
                    Vector3 face = Vector3.Cross(f.b - f.a, f.c - f.a);
                    if (face.sqrMagnitude < 1e-12f) continue;
                    foreach (Vector3 p in new[]{ f.a, f.b, f.c })
                    {
                        if (!round.TryGetValue(Key(p), out List<Vector3> list)) round[Key(p)] = list = new List<Vector3>();
                        list.Add(face);
                    }
                }
            }
            float softCos = Mathf.Cos(look.soft * Mathf.Deg2Rad);
            foreach (Facet f in kept)
            {
                Vector3 n = Vector3.Cross(f.b - f.a, f.c - f.a);
                if (n.sqrMagnitude < 1e-12f) continue;
                n.Normalize();
                float y = (f.a.y + f.b.y + f.c.y) / 3f;
                Color colour = Paint(look, f.stuff, Mathf.InverseLerp(low[f.stuff], high[f.stuff], y), n, rng);
                Color linear = colour.linear; linear.a = colour.a;
                foreach (Vector3 p in new[]{ f.a, f.b, f.c })
                {
                    Vector3 normal = n;
                    if (round != null && round.TryGetValue(Key(p), out List<Vector3> faces))
                    {
                        Vector3 sum = Vector3.zero;
                        foreach (Vector3 face in faces) if (Vector3.Dot(face.normalized, n) >= softCos) sum += face;
                        if (sum.sqrMagnitude > 1e-12f) normal = sum.normalized;
                    }
                    tris.Add(points.Count); points.Add(p); normals.Add(normal); colours.Add(linear);
                }
            }
            if (puffed) Clumps(leaves, look, rng, points, normals, colours, tris);
            // How far each point leans: nothing at the model's foot, most at its top.
            var sway = new List<Vector2>(points.Count);
            float bottom = float.MaxValue, top = float.MinValue;
            foreach (Vector3 p in points) { bottom = Mathf.Min(bottom, p.y); top = Mathf.Max(top, p.y); }
            foreach (Vector3 p in points)
                sway.Add(new Vector2(look.sway > 0f ? look.sway * Mathf.Pow(Mathf.Clamp01(Mathf.InverseLerp(bottom, top, p.y)), look.swayPower) : 0f, 0f));
            var mesh = new Mesh { name = name, indexFormat = points.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            mesh.SetVertices(points); mesh.SetNormals(normals); mesh.SetColors(colours); mesh.SetTriangles(tris, 0);
            if (look.sway > 0f) mesh.SetUVs(0, sway);
            mesh.RecalculateBounds();
            return SaveMesh(name, mesh);
        }

        /// <summary>A crown of soft round clumps over the Kenney crown's own faces: a dark heart, then clumps spread evenly over
        /// its surface (picked by area, never closer than most of a clump), each sunk a little into it, so the silhouette is the
        /// Kenney tree's but bumpy and soft, like a painted tree. Shaded light at the top and on the sun's side, darker below and
        /// deep inside, each clump a shade of its own and every point nudged, so the crown reads as many leaves.</summary>
        static void Clumps(List<Facet> leaves, NatureLook look, System.Random rng, List<Vector3> points, List<Vector3> normals, List<Color> colours, List<int> tris)
        {
            Bounds crown = FacetBounds(leaves);
            Vector3 mid = crown.center;
            float r = Mathf.Max(crown.size.x, Mathf.Max(crown.size.z, crown.size.y * .8f)) * look.puff;
            var areas = new float[leaves.Count]; float total = 0f;
            for (int i = 0; i < leaves.Count; i++) areas[i] = total += Vector3.Cross(leaves[i].b - leaves[i].a, leaves[i].c - leaves[i].a).magnitude * .5f;
            var anchors = new List<Vector3>();
            for (int tries = 0; tries < 1200 && anchors.Count < 30 && total > 0f; tries++)
            {
                int k = Array.BinarySearch(areas, (float)rng.NextDouble() * total);
                if (k < 0) k = ~k;
                Facet f = leaves[Mathf.Clamp(k, 0, leaves.Count - 1)];
                float u = (float)rng.NextDouble(), v = (float)rng.NextDouble();
                if (u + v > 1f) { u = 1f - u; v = 1f - v; }
                Vector3 p = f.a + (f.b - f.a) * u + (f.c - f.a) * v;
                bool crowded = false;
                foreach (Vector3 a in anchors) if ((a - p).sqrMagnitude < r * r * .64f) { crowded = true; break; }
                if (!crowded) anchors.Add(p);
            }
            Vector3 toSun = -(GoldenSun * Vector3.forward);
            Vector3 reach = Vector3.Max(crown.extents, Vector3.one * .05f);
            Color Shade(Vector3 at, Vector3 normal, float nudge)
            {
                float height = Mathf.InverseLerp(crown.min.y, crown.max.y, at.y);
                Vector3 d = at - mid; float outer = new Vector3(d.x / reach.x, d.y / reach.y, d.z / reach.z).magnitude;
                float t = Mathf.Clamp01(.08f + height * .42f + Mathf.Max(0f, Vector3.Dot(normal, toSun)) * .3f + Mathf.Max(0f, normal.y) * .14f + (outer - .75f) * .4f);
                Color c = Ramp(look.leaf, t);
                if (normal.y < -.35f) c = Color.Lerp(c, look.leaf[0], .4f);
                float speckle = nudge * (1f + ((float)rng.NextDouble() - .5f) * .07f);
                Color linear = new Color(Mathf.Clamp01(c.r * speckle), Mathf.Clamp01(c.g * speckle), Mathf.Clamp01(c.b * speckle)).linear;
                linear.a = .04f;
                return linear;
            }
            void Blob(Vector3 centre, Vector3 radius, int segments, int rings, float nudge)
            {
                int top = points.Count;
                void Add(Vector3 unit, float bump)
                {
                    Vector3 at = centre + Vector3.Scale(unit, radius) * bump;
                    Vector3 normal = new Vector3(unit.x / radius.x, unit.y / radius.y, unit.z / radius.z).normalized;
                    points.Add(at); normals.Add(normal); colours.Add(Shade(at, normal, nudge));
                }
                Add(Vector3.up, 1f);
                int first = points.Count;
                for (int ring = 1; ring < rings; ring++)
                {
                    float polar = Mathf.PI * ring / rings;
                    for (int i = 0; i < segments; i++)
                    {
                        float around = Mathf.PI * 2f * (i + (ring % 2) * .5f) / segments;
                        Add(new Vector3(Mathf.Sin(polar) * Mathf.Cos(around), Mathf.Cos(polar), Mathf.Sin(polar) * Mathf.Sin(around)), 1f + .09f * ((float)rng.NextDouble() * 2f - 1f));
                    }
                }
                int bottom = points.Count;
                Add(Vector3.down, 1f);
                for (int i = 0; i < segments; i++) { tris.Add(top); tris.Add(first + (i + 1) % segments); tris.Add(first + i); }
                for (int ring = 0; ring < rings - 2; ring++)
                    for (int i = 0; i < segments; i++)
                    {
                        int n = (i + 1) % segments;
                        int a = first + ring * segments + i, b = first + ring * segments + n, c = first + (ring + 1) * segments + n, d = first + (ring + 1) * segments + i;
                        tris.Add(a); tris.Add(b); tris.Add(c); tris.Add(a); tris.Add(c); tris.Add(d);
                    }
                int last = first + (rings - 2) * segments;
                for (int i = 0; i < segments; i++) { tris.Add(bottom); tris.Add(last + i); tris.Add(last + (i + 1) % segments); }
            }
            Vector3 heart = crown.extents * .6f;
            if (look.clearUnder > 0f) heart.y = Mathf.Min(heart.y, Mathf.Max(.05f, (mid.y - look.clearUnder) / 1.1f));
            Blob(mid, heart, 10, 6, .82f);
            foreach (Vector3 p in anchors)
            {
                Vector3 outward = p - mid; outward.y *= .6f;
                outward = outward.sqrMagnitude > 1e-6f ? outward.normalized : Vector3.up;
                float k = Range(rng, .82f, 1.18f);
                var radius = new Vector3(r * k, r * k * .86f, r * k);
                Vector3 centre = p - outward * r * .42f;
                // Nothing hangs lower than the old leaves did (nor, on a tree, into the height a body walks at), so what stops
                // the wanderer and the townsfolk under a tree is no wider than it was.
                centre.y = Mathf.Max(centre.y, Mathf.Max(crown.min.y, look.clearUnder) + radius.y * 1.12f);
                Blob(centre, radius, 9, 6, Range(rng, .93f, 1.07f));
            }
        }

        // ---- Composites: a patch of wildflowers, a cluster of pebbles, a drift of grass clumps.
        static readonly string[] KenneyFlowers = { "flower_redA", "flower_redB", "flower_redC", "flower_yellowA", "flower_yellowB", "flower_yellowC", "flower_purpleA", "flower_purpleB", "flower_purpleC" };
        /// <summary>A few flowers of one colour on their stems, with a leafy clump or two at their feet.</summary>
        static Mesh FlowerPatch(string name, Color petal, int flowers, float reach, float small, float big, int seed)
        {
            var rng = new System.Random(seed);
            var facets = new List<Facet>();
            for (int i = 0; i < flowers; i++)
            {
                float a = i * 2.4f + Range(rng, -.4f, .4f), r = i == 0 ? 0f : reach * Mathf.Sqrt(Range(rng, .25f, 1f));
                var at = new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r);
                facets.AddRange(Moved(Sized(KenneyFlowers[rng.Next(KenneyFlowers.Length)], Range(rng, small, big)), Matrix4x4.TRS(at, Quaternion.Euler(0f, Range(rng, 0f, 360f), 0f), Vector3.one)));
            }
            for (int i = 0; i < 2; i++)
            {
                float a = Range(rng, 0f, 6.28f);
                facets.AddRange(Moved(Sized("grass_leafs", small), Matrix4x4.TRS(new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * reach * .6f, Quaternion.Euler(0f, Range(rng, 0f, 360f), 0f), Vector3.one)));
            }
            return NatureMesh(name, facets, new NatureLook { bloom = petal, grass = new[]{ ArtPalette.Stem, ArtPalette.StemLeaf, Hex("86B458") }, seed = seed, sway = .045f, swayPower = 1.2f });
        }
        /// <summary>Two or three stones lying together.</summary>
        static Mesh Pebbles(string name, (string model, float across)[] stones, int seed)
        {
            var rng = new System.Random(seed);
            var facets = new List<Facet>();
            for (int i = 0; i < stones.Length; i++)
            {
                float a = i * 2.2f + Range(rng, -.3f, .3f), r = i == 0 ? 0f : Range(rng, .18f, .3f);
                facets.AddRange(Moved(Model(stones[i].model, 0f, stones[i].across), Matrix4x4.TRS(new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r), Quaternion.Euler(0f, Range(rng, 0f, 360f), 0f), Vector3.one)));
            }
            return NatureMesh(name, facets, Rocky(seed));
        }
        /// <summary>A drift of grass clumps over <paramref name="reach"/> metres round, for the village's big grass patches.</summary>
        static Mesh GrassDrift(string name, string[] clumps, int count, float reach, float small, float big, NatureLook look, int seed)
        {
            var rng = new System.Random(seed);
            var facets = new List<Facet>();
            for (int i = 0; i < count; i++)
            {
                float a = i * 2.4f + Range(rng, -.5f, .5f), r = i == 0 ? 0f : reach * Mathf.Sqrt(Range(rng, .1f, 1f));
                facets.AddRange(Moved(Sized(clumps[rng.Next(clumps.Length)], Range(rng, small, big)), Matrix4x4.TRS(new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r), Quaternion.Euler(0f, Range(rng, 0f, 360f), 0f), Vector3.one)));
            }
            return NatureMesh(name, facets, look);
        }

        // ---- The streamed world's kit. The same number of each kind as before, so every chunk grows in the same places.
        static readonly (string model, float height, int crown)[] WildKenneyTrees =
        {
            ("tree_oak", 5.6f, 0), ("tree_default", 5.4f, 1), ("ftk:tree-high-round", 6f, 2), ("tree_detailed", 5.6f, 0),
            ("tree_fat", 5f, 3), ("tree_oak", 5.4f, 5), ("ftk:tree", 6f, -1), ("ftk:tree-high", 7f, -2),
        };
        static NatureLook TreeLook(int crown, int seed) => crown == -1 ? Fir(false, seed) : crown == -2 ? Fir(true, seed) : Broadleaf(crown, seed);

        /// <summary>Gives the chunk kit Kenney's trees, stump, bushes, flowers, tall grass, pebbles, rocks and woodland floor.
        /// Its grass tiles, berry bushes and materials stay as they are.</summary>
        static string KenneyChunkKit(ChunkKit kit)
        {
            int n = WildKenneyTrees.Length;
            kit.trees = new Mesh[n]; kit.farTrees = new Mesh[n]; kit.treeHeights = new float[n];
            for (int i = 0; i < n; i++)
            {
                var (model, height, crown) = WildKenneyTrees[i];
                // Near: the clumped crown; far (seen only from afar): the Kenney tree's own few dozen flat faces.
                NatureLook look = TreeLook(crown, 300 + i);
                kit.trees[i] = NatureMesh("Kenney wild tree " + i, Model(model, height), look);
                kit.farTrees[i] = look.puff > 0f ? NatureMesh("Kenney wild tree far " + i, Model(model, height), look.Flat()) : kit.trees[i];
                kit.treeHeights[i] = kit.trees[i].bounds.max.y;
            }
            kit.stump = NatureMesh("Kenney wild stump", Model("stump_roundDetailed", 0f, .74f), new NatureLook { seed = 311 });
            kit.bushes = new[]
            {
                Bush("Kenney wild bush 0", "tree_fat", 1.5f, false, Broadleaf(0, 320)),
                Bush("Kenney wild bush 1", "tree_default", 1.5f, true, new NatureLook { leaf = new[]{ Hex("24503A"), Hex("3E7A45"), Hex("7FAE56") }, seed = 321 }),
                Bush("Kenney wild bush 2", "tree_oak", 1.3f, false, new NatureLook { leaf = new[]{ Hex("4F6E2C"), Hex("7E9A3C"), Hex("A8BC5A") }, seed = 322 }),
            };
            Color[] petals = { ArtPalette.Daisy, ArtPalette.Campion, ArtPalette.Cornflower, ArtPalette.Buttercup };
            kit.flowers = new Mesh[petals.Length];
            for (int i = 0; i < petals.Length; i++) kit.flowers[i] = FlowerPatch("Kenney wildflowers " + i, petals[i], 5 + i % 2, .3f, 1.15f, 1.55f, 330 + i);
            kit.tufts = new[]
            {
                GrassDrift("Kenney wild tuft 0", new[]{ "grass_large" }, 1, 0f, 2f, 2f, Grassy(0, 340), 340),
                GrassDrift("Kenney wild tuft 1", new[]{ "grass" }, 1, 0f, 1.8f, 1.8f, Grassy(1, 341), 341),
                GrassDrift("Kenney wild tuft 2", new[]{ "grass_large" }, 1, 0f, 2.2f, 2.2f, Grassy(2, 342), 342),
            };
            kit.pebbles = new[]
            {
                Pebbles("Kenney wild pebbles 0", new[]{ ("stone_smallFlatA", .32f), ("stone_smallB", .22f), ("stone_smallFlatC", .2f) }, 350),
                Pebbles("Kenney wild pebbles 1", new[]{ ("rock_smallA", .3f), ("stone_smallC", .2f), ("stone_smallFlatB", .26f) }, 351),
            };
            // Rocks the size the old ones were: the pickaxe's collider round them is the same.
            kit.rocks = new[]
            {
                NatureMesh("Kenney wild rock 0", Model("rock_largeA", 0f, 1.45f), Rocky(360)),
                NatureMesh("Kenney wild rock 1", Model("rock_largeD", 0f, 1.35f), Rocky(361)),
                NatureMesh("Kenney wild rock 2", Model("rock_largeF", 0f, 1.5f), Rocky(362)),
            };
            kit.details = new[]
            {
                NatureMesh("Kenney woodland log", Model("log", 0f, 1.5f), new NatureLook { seed = 370 }),
                NatureMesh("Kenney woodland old stump", Model("stump_old", .7f), new NatureLook { seed = 371 }),
                NatureMesh("Kenney woodland red mushrooms", Model("mushroom_redGroup", .38f), new NatureLook { bloom = Hex("D9503A"), seed = 372 }),
                NatureMesh("Kenney woodland pale mushrooms", Model("mushroom_tanGroup", .4f), new NatureLook { bloom = Hex("D8A86C"), seed = 373 }),
                NatureMesh("Kenney woodland low stump", Model("stump_round", 0f, .62f), new NatureLook { seed = 374 }),
                NatureMesh("Kenney woodland fern", Model("plant_bushSmall", .5f), new NatureLook { grass = new[]{ ArtPalette.GrassMoss, Hex("5E9444"), Hex("A0C45C") }, leaf = new[]{ ArtPalette.GrassMoss, Hex("5E9444"), Hex("A0C45C") }, seed = 375, sway = .03f }),
            };
            EditorUtility.SetDirty(kit);
            int faces = 0;
            foreach (Mesh[] set in new[]{ kit.trees, kit.bushes, kit.flowers, kit.tufts, kit.pebbles, kit.rocks, kit.details }) foreach (Mesh m in set) faces += m.triangles.Length / 3;
            return "Streamed world (whole map, every chunk): " + n + " trees (Nature Kit oak, default, detailed, fat; Town Kit round tree and two firs), a stump, "
                + kit.bushes.Length + " bushes, " + kit.flowers.Length + " wildflower patches, " + kit.tufts.Length + " tall grass clumps, " + kit.pebbles.Length + " pebble clusters, "
                + kit.rocks.Length + " rocks and " + kit.details.Length + " woodland-floor pieces (log, old stump, red and pale mushrooms, low stump, fern): " + faces + " faces in all";
        }

        // ---- The village's own trees, bushes, grass, flowers and rocks: new looks on the same objects.
        /// <summary>Crown top heights (in the crown's own space, where the trunk reaches 2.12) and the models of each kind.</summary>
        static (string model, NatureLook look) VillageCrownModel(TreeKind kind, int index)
        {
            switch (kind)
            {
                case TreeKind.Pine: return index % 2 == 0 ? ("ftk:tree", Fir(false, 400)) : ("ftk:tree-crooked", Fir(true, 401));
                case TreeKind.Birch: return index % 2 == 0 ? ("tree_thin", Birch(402)) : ("tree_detailed", Birch(403));
                case TreeKind.Willow: return index % 2 == 0 ? ("tree_fat", Willow(404)) : ("tree_default", Willow(405));
                default:
                    string[] shapes = { "tree_oak", "tree_default", "ftk:tree-high-round", "tree_fat", "tree_oak", "tree_default" };
                    return (shapes[index % 6], Broadleaf(index % 6, 410 + index % 6));
            }
        }
        static float VillageCrownHeight(TreeKind kind) => kind == TreeKind.Pine ? 6.4f : kind == TreeKind.Birch ? 5.9f : kind == TreeKind.Willow ? 4.7f : 4.8f;
        static readonly Dictionary<string, Mesh> natureMeshes = new Dictionary<string, Mesh>();
        static Mesh NatureOnce(string name, Func<Mesh> make)
        {
            if (natureMeshes.TryGetValue(name, out Mesh mesh) && mesh) return mesh;
            return natureMeshes[name] = make();
        }
        // A village tree's crown: the Kenney tree's leaves, and its bark above where our trunk ends (2.12 in the crown's
        // space, where the crown is drawn a little low and at the tree's scale).
        static Mesh KenneyCrown(TreeKind kind, int index) => NatureOnce("Kenney crown " + kind + " " + (kind == TreeKind.Broadleaf ? index % 6 : index % 2), () =>
        {
            var (model, look) = VillageCrownModel(kind, index);
            var kept = Model(model, VillageCrownHeight(kind)).FindAll(f => f.stuff != Matter.Bark || (f.a.y + f.b.y + f.c.y) / 3f > 1.95f);
            return NatureMesh("Kenney crown " + kind + " " + (kind == TreeKind.Broadleaf ? index % 6 : index % 2), kept, look);
        });
        /// <summary>A trunk in the unit cylinder the village trunks fill (y −1 to 1, radius ½; the scene scales it .45 ×
        /// height × .45): six flat sides narrowing upwards from a flare of roots, and the cut heartwood on top, which is what
        /// a felled tree's stump shows.</summary>
        static Mesh KenneyTrunk(TreeKind kind) => NatureOnce("Kenney trunk " + kind, () =>
        {
            var facets = new List<Facet>();
            const int sides = 6;
            float width = kind == TreeKind.Birch ? .72f : kind == TreeKind.Willow ? 1.12f : kind == TreeKind.Pine ? .86f : 1f;
            float[] ys = { -1f, -.84f, .2f, 1f }, rs = { .64f, .48f, .42f, .36f };
            Vector3 P(int ring, int side) { float a = (side + (ring % 2) * .5f) * Mathf.PI * 2f / sides; return new Vector3(Mathf.Cos(a) * rs[ring] * width, ys[ring], Mathf.Sin(a) * rs[ring] * width); }
            void Add(Vector3 a, Vector3 b, Vector3 c, Matter stuff, Vector3 outward)
            {
                if (Vector3.Dot(Vector3.Cross(b - a, c - a), outward) < 0f) (b, c) = (c, b);
                facets.Add(new Facet { a = a, b = b, c = c, stuff = stuff });
            }
            for (int ring = 0; ring + 1 < ys.Length; ring++)
                for (int side = 0; side < sides; side++)
                {
                    Vector3 a = P(ring, side), b = P(ring, (side + 1) % sides), c = P(ring + 1, side), d = P(ring + 1, (side + 1) % sides);
                    Vector3 outward = new Vector3(a.x + b.x + c.x + d.x, 0f, a.z + b.z + c.z + d.z);
                    Add(a, b, c, Matter.Bark, outward); Add(b, d, c, Matter.Bark, outward);
                }
            // The cut: a ring of bark-coloured rim round pale heartwood.
            var top = new Vector3(0f, 1f, 0f);
            for (int side = 0; side < sides; side++)
            {
                Vector3 a = P(ys.Length - 1, side), b = P(ys.Length - 1, (side + 1) % sides);
                Vector3 ia = Vector3.Lerp(top, a, .78f), ib = Vector3.Lerp(top, b, .78f);
                Add(top, ia, ib, Matter.Heart, Vector3.up);
                Add(ia, a, b, Matter.Bark, Vector3.up); Add(ia, b, ib, Matter.Bark, Vector3.up);
            }
            NatureLook look = kind == TreeKind.Birch ? Birch(430) : kind == TreeKind.Pine ? Fir(false, 431) : kind == TreeKind.Willow ? Willow(432) : new NatureLook { seed = 433 };
            // The trunk stands still: the whole tree bends with its crown (VillageSway).
            look.sway = 0f; look.soft = 0f;
            return NatureMesh("Kenney trunk " + kind, facets, look);
        });
        static readonly (string model, bool pair)[] VillageBushShapes = { ("tree_fat", false), ("tree_default", true), ("tree_oak", false), ("tree_fat", true) };
        static Mesh KenneyVillageBush(int index, bool light) => NatureOnce("Kenney bush " + (light ? "light " : "") + index % 4, () =>
        {
            Color[] tones = light ? new[]{ Hex("3E7A35"), Hex("79A843"), Hex("B6D163") } : new[]{ Hex("2A5E34"), Hex("4E8A3E"), Hex("8FBE58") };
            var (model, pair) = VillageBushShapes[index % 4];
            return Bush("Kenney bush " + (light ? "light " : "") + index % 4, model, 1.5f, pair, new NatureLook { leaf = tones, seed = 440 + index % 4 + (light ? 10 : 0) });
        });
        static Mesh KenneyGrassPatch(int index, int tone) => NatureOnce("Kenney grass patch " + tone + " " + index % 6, () =>
        {
            string[][] clumps = { new[]{ "grass_large", "grass" }, new[]{ "grass_large" }, new[]{ "grass" }, new[]{ "grass", "grass_large", "grass_leafs" },
                new[]{ "grass_large", "grass_leafs" }, new[]{ "grass" , "grass_large" } };
            return GrassDrift("Kenney grass patch " + tone + " " + index % 6, clumps[index % 6], 4 + index % 2, .95f, 1.5f, 2.2f, Grassy(tone, 460 + index % 6 + tone * 10), 460 + index % 6 + tone * 10);
        });
        static readonly Color[] VillageFlowerPetals = { ArtPalette.Buttercup, ArtPalette.Lavender, ArtPalette.Daisy, ArtPalette.Campion, ArtPalette.Cornflower };
        static Mesh KenneyVillageFlower(int variant) => NatureOnce("Kenney wildflower cluster " + variant, () =>
            FlowerPatch("Kenney wildflower cluster " + variant, VillageFlowerPetals[Mathf.Clamp(variant, 0, VillageFlowerPetals.Length - 1)], 3, .09f, 1.2f, 1.5f, 480 + variant));
        static readonly string[] VillageRockShapes = { "rock_largeA", "rock_largeB", "rock_largeE", "rock_largeD", "rock_largeF", "rock_largeC", "rock_largeA" };
        static Mesh KenneyMeadowRock(int index, float across) => NatureOnce("Kenney meadow rock " + index, () =>
            NatureMesh("Kenney meadow rock " + index, Model(VillageRockShapes[index % VillageRockShapes.Length], 0f, across), Rocky(500 + index)));

        /// <summary>The village's trees, bushes, grass patches, wildflowers and meadow rocks given Kenney's looks, where they
        /// stand, with their colliders, sway and gameplay untouched. The town is not the village's (KenneyTown).</summary>
        static string KenneyVillage()
        {
            natureMeshes.Clear();
            Material foliage = VertexMaterial("Orchard foliage"), bark = VertexMaterial("Orchard bark");
            // Bushes and grass patches keep the village's own year-round look (Storybook foliage), as their flat colours did.
            Material low = AssetDatabase.LoadAssetAtPath<Material>(Root + "/Materials/" + FoliageMat + ".mat") ?? foliage;
            int trees = 0, bushes = 0, patches = 0, flowers = 0, rocks = 0;
            foreach (Transform node in parent.GetComponentsInChildren<Transform>(true))
            {
                if (!node || InTownGroup(node)) continue;
                switch (node.name)
                {
                    case "Tree crown":
                    {
                        TreeKind kind = KindOfTree(node.position);
                        Mesh crown = KenneyCrown(kind, Mathf.Abs(Mathf.RoundToInt(node.position.x * 11 + node.position.z * 7)));
                        foreach (Transform child in node)
                        {
                            if (child.name == "Felled trunk") continue;
                            if (!child.TryGetComponent(out MeshFilter filter)) continue;
                            filter.sharedMesh = crown; child.GetComponent<Renderer>().sharedMaterial = foliage;
                        }
                        foreach (Transform sibling in node.parent)
                            if (sibling.name == "Tree trunk" && Vector3.ProjectOnPlane(sibling.position - node.position, Vector3.up).sqrMagnitude < .01f && sibling.TryGetComponent(out MeshFilter trunk))
                            { trunk.sharedMesh = KenneyTrunk(kind); sibling.GetComponent<Renderer>().sharedMaterial = bark; }
                        trees++;
                        break;
                    }
                    case "Leafy bush" when node.TryGetComponent(out MeshFilter bush):
                    {
                        Renderer r = node.GetComponent<Renderer>();
                        bool light = r && r.sharedMaterial && r.sharedMaterial.name.Contains("light");
                        if (bush.sharedMesh && bush.sharedMesh.name.StartsWith("Kenney bush")) light = bush.sharedMesh.name.Contains("light");
                        bush.sharedMesh = KenneyVillageBush(Spot(node.position), light);
                        if (r) r.sharedMaterial = low;
                        bushes++;
                        break;
                    }
                    case "Grass patch" when node.TryGetComponent(out MeshFilter patch):
                    {
                        Renderer r = node.GetComponent<Renderer>();
                        string was = r && r.sharedMaterial ? r.sharedMaterial.name : "";
                        int tone = was.Contains("dry") ? 2 : was.Contains("light") ? 1 : 0;
                        if (patch.sharedMesh && patch.sharedMesh.name.StartsWith("Kenney grass patch ")) int.TryParse(patch.sharedMesh.name.Substring("Kenney grass patch ".Length, 1), out tone);
                        patch.sharedMesh = KenneyGrassPatch(Spot(node.position), tone);
                        if (r) r.sharedMaterial = low;
                        patches++;
                        break;
                    }
                    case "Wildflower":
                        foreach (Transform child in node)
                        {
                            if (!child.TryGetComponent(out MeshFilter bloom) || !bloom.sharedMesh) continue;
                            string mesh = bloom.sharedMesh.name, tail = mesh.Substring(mesh.LastIndexOf(' ') + 1);
                            if (!int.TryParse(tail, out int variant)) continue;
                            bloom.sharedMesh = KenneyVillageFlower(variant);
                            flowers++;
                        }
                        break;
                    case "Meadow rock":
                        foreach (Transform child in node)
                        {
                            if (child.name != "Rock" || !child.TryGetComponent(out MeshFilter stone) || !stone.sharedMesh) continue;
                            Bounds was = stone.sharedMesh.bounds;
                            stone.sharedMesh = KenneyMeadowRock(rocks, Mathf.Max(was.size.x, was.size.z));
                            rocks++;
                        }
                        break;
                }
            }
            return "Village: " + trees + " trees (Kenney crowns on six-sided trunks; broadleaves from the Nature Kit's oak, default and fat trees and the Town Kit's round tree, "
                + "firs from the Town Kit, birches from the Nature Kit's thin and tall trees, willows by the water), " + bushes + " bushes, " + patches + " grass patches, "
                + flowers + " wildflower clusters, " + rocks + " meadow rocks";
        }

        // ---- The town's garden trees and shrubs (build kit blocks placed as props) drawn as Kenney's.
        /// <summary>The Kenney model a town prop of this block is drawn with, or null to draw the block itself.</summary>
        static Mesh TownGreenery(string id, Vector3 at)
        {
            if (!NatureReady()) return null;
            int spot = Spot(at);
            switch (id)
            {
                case "young_tree":
                {
                    string[] shapes = { "tree_default", "tree_oak", "ftk:tree-high-round" };
                    int k = spot % 3;
                    return NatureOnce("Kenney town tree " + k, () => NatureMesh("Kenney town tree " + k, Model(shapes[k], k == 2 ? 4.8f : 4.4f), Broadleaf(k == 1 ? 0 : k == 0 ? 1 : 2, 520 + k)));
                }
                case "birch_tree":
                    return NatureOnce("Kenney town birch", () => NatureMesh("Kenney town birch", Model("tree_thin", 4.8f), Birch(525)));
                case "bush":
                {
                    int k = spot % 2;
                    return NatureOnce("Kenney town bush " + k, () => Bush("Kenney town bush " + k, k == 0 ? "tree_fat" : "tree_oak", 1.05f, false, Broadleaf(k, 530 + k)));
                }
                default: return null;
            }
        }
        /// <summary>The town as it stands: every prop drawn from a garden tree, birch or bush block drawn as Kenney's instead,
        /// in place (nothing else of the town is rebuilt).</summary>
        static string KenneyTown()
        {
            Transform town = parent.Find(TownGroup);
            var world = parent.GetComponentInChildren<BuildWorld>(true);
            if (!town || !world || !world.catalog) return "Town: not found";
            var ids = new Dictionary<Mesh, string>();
            foreach (string id in new[]{ "young_tree", "birch_tree", "bush" }) { BlockType b = world.catalog.Find(id); if (b != null && b.mesh) ids[b.mesh] = id; }
            // Drawn before (a second run): known by name.
            int swapped = 0;
            foreach (TownModels models in town.GetComponentsInChildren<TownModels>(true))
            {
                bool changed = false;
                for (int i = 0; i < models.pieces.Length; i++)
                {
                    TownModels.Piece p = models.pieces[i];
                    if (!p.mesh) continue;
                    string id = ids.TryGetValue(p.mesh, out string known) ? known : p.mesh.name.StartsWith("Kenney town tree") ? "young_tree"
                        : p.mesh.name.StartsWith("Kenney town birch") ? "birch_tree" : p.mesh.name.StartsWith("Kenney town bush") ? "bush" : null;
                    if (id == null) continue;
                    Mesh green = TownGreenery(id, models.transform.TransformPoint(p.at));
                    if (!green) continue;
                    p.mesh = green; models.pieces[i] = p; changed = true; swapped++;
                }
                if (!changed) continue;
                EditorUtility.SetDirty(models);
                models.Build();
            }
            return "Town: " + swapped + " garden trees, birches and shrubs";
        }

        /// <summary>After a pass that rebuilds the village or the town: their nature drawn as Kenney's again.</summary>
        static void KeepKenneyNature()
        {
            if (!NatureReady()) return;
            KenneyVillage(); KenneyTown();
        }

        // ---- Nothing about play changes: the camera, the wanderer, the farm, the building, every collider and the map.
        static string PlaySnapshot()
        {
            var s = new StringBuilder();
            void Json(string label, Object o) { if (o) s.AppendLine(label + ": " + EditorJsonUtility.ToJson(o)); }
            Camera main = Camera.main;
            if (main)
            {
                s.AppendLine("camera " + main.transform.position.ToString("F3") + " " + main.transform.eulerAngles.ToString("F3") + " fov " + main.fieldOfView + " orthographic " + main.orthographic
                    + " size " + main.orthographicSize + " near " + main.nearClipPlane + " far " + main.farClipPlane);
                Json("camera follow", main.GetComponent<VillageCamera>());
            }
            var player = Object.FindAnyObjectByType<VillagePlayer>();
            if (player)
            {
                s.AppendLine("wanderer at " + player.transform.position.ToString("F3") + " facing " + player.transform.eulerAngles.ToString("F2"));
                Json("wanderer", player); Json("controller", player.GetComponent<CharacterController>()); Json("tool belt", player.GetComponent<PlayerToolbelt>()); Json("build tool", player.GetComponent<BuildTool>());
            }
            Json("farm", Object.FindAnyObjectByType<MeadowFarming>());
            var plots = new List<string>();
            foreach (FarmPlot plot in Object.FindObjectsByType<FarmPlot>(FindObjectsInactive.Include, FindObjectsSortMode.None)) plots.Add("plot " + plot.transform.position.ToString("F2") + " " + plot.cropId);
            plots.Sort(StringComparer.Ordinal); foreach (string p in plots) s.AppendLine(p);
            Json("build world", Object.FindAnyObjectByType<BuildWorld>());
            var solids = new List<string>();
            foreach (Collider c in Object.FindObjectsByType<Collider>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                solids.Add(c.GetType().Name + (c.isTrigger ? " trigger " : " ") + c.enabled + " " + c.bounds.center.ToString("F2") + " " + c.bounds.size.ToString("F2"));
            solids.Sort(StringComparer.Ordinal);
            s.AppendLine(solids.Count + " colliders"); foreach (string c in solids) s.AppendLine("  " + c);
            var env = Object.FindAnyObjectByType<EnvironmentSystem>();
            if (env)
            {
                env.Scan();
                s.AppendLine("map " + env.worldBounds + " chunks " + env.chunkMin + ".." + env.chunkMax + " of " + env.chunkSize + " m");
                var areas = new List<string>();
                foreach (EnvironmentRules.Shape shape in EnvironmentRules.Shapes) areas.Add(shape.kind + " " + shape.rect);
                areas.Sort(StringComparer.Ordinal); foreach (string a in areas) s.AppendLine("  " + a);
            }
            var streamer = Object.FindAnyObjectByType<WorldStreamer>();
            ChunkKit kit = streamer ? streamer.kit : null;
            if (kit && env)
            {
                // Every chunk's layout: where each tree, bush, rock, berry bush, flower and tuft grows.
                int count = 0; long print = 17;
                foreach (Vector2Int c in env.Chunks())
                {
                    ChunkLayout l = ChunkLayout.Grow(c, kit.trees.Length, kit.bushes.Length, kit.rocks.Length, kit.flowers.Length, kit.grassTiles.Length, kit.tufts.Length, kit.pebbles.Length,
                        Mathf.Min(kit.berryBushes.Length, Berries.All.Length));
                    foreach (var list in new[]{ l.trees, l.bushes, l.rocks, l.berries, l.flowers, l.tufts, l.pebbles })
                        foreach (ChunkLayout.Plant p in list) { count++; unchecked { print = print * 31 + Mathf.RoundToInt(p.at.x * 100f) * 7 + Mathf.RoundToInt(p.at.z * 100f) + p.variant; } }
                }
                s.AppendLine("chunk layouts: " + count + " plants, fingerprint " + print);
            }
            return s.ToString();
        }

        /// <summary>Gives the whole map Kenney's nature (Library/CozyQuestNature.request): keeps a copy of the scene first,
        /// then the streamed world's kit, the village and the town; checks that nothing about play changed; previews the
        /// whole map again; and reports (Library/CozyQuestNature.txt).</summary>
        [MenuItem("CozyQuest/Kenney nature (whole map)")]
        public static void KenneyNatureMenu()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            void Fail(string why) { File.WriteAllText("Library/CozyQuestNature.result", "FAIL: " + why + "\n"); Debug.LogError("CozyQuest: " + why); }
            Scene scene = SceneManager.GetActiveScene();
            if (scene.path != "Assets/Scenes/SampleScene.unity") scene = EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity");
            parent = GameObject.Find("Willowmere Village")?.transform;
            if (!parent) { Fail("no village in the scene"); return; }
            if (!NatureReady()) { Fail("the Kenney Nature Kit is not imported (" + NatureModels + ")"); return; }
            LoadPalette();
            if (!palette.ContainsKey(CraftMat)) CraftMaterials();
            var report = new StringBuilder();
            // A copy of the scene as it was before the first run (a later run keeps that first copy).
            if (!AssetDatabase.IsValidFolder("Assets/Scenes/Backups")) AssetDatabase.CreateFolder("Assets/Scenes", "Backups");
            if (!File.Exists(NatureBackup)) AssetDatabase.CopyAsset(scene.path, NatureBackup);
            report.AppendLine("Backup of the scene: " + NatureBackup + (File.Exists(NatureBackup) ? "" : " (MISSING)"));
            string before = PlaySnapshot();

            var streamer = Object.FindAnyObjectByType<WorldStreamer>();
            ChunkKit kit = streamer && streamer.kit ? streamer.kit : AssetDatabase.LoadAssetAtPath<ChunkKit>(WorldFolder + "/Chunk kit.asset");
            if (kit) report.AppendLine(KenneyChunkKit(kit));
            report.AppendLine(KenneyVillage());
            report.AppendLine(KenneyTown());
            EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene); AssetDatabase.SaveAssets();

            string after = PlaySnapshot();
            string[] a = before.Split('\n'), b = after.Split('\n');
            var changed = new List<string>();
            for (int i = 0; i < Mathf.Max(a.Length, b.Length) && changed.Count < 12; i++)
            {
                string x = i < a.Length ? a[i] : "(none)", y = i < b.Length ? b[i] : "(none)";
                if (x != y) changed.Add("  was: " + x.Substring(0, Mathf.Min(x.Length, 220)) + "\n  now: " + y.Substring(0, Mathf.Min(y.Length, 220)));
            }
            bool same = before == after;
            report.AppendLine(same ? "Unchanged (checked before and after, " + a.Length + " lines): the camera (place, angle, lens, follow), the wanderer and their controller, tool belt and build tool, "
                + "the farm and every plot, the building world, every collider in the scene, the map's bounds, chunks and areas, and where every plant of every chunk grows."
                : "CHANGED:\n" + string.Join("\n", changed));
            var env = Object.FindAnyObjectByType<EnvironmentSystem>();
            if (env) { EnvironmentPreview.Generate(env, true); EditorUtility.SetDirty(env); EditorSceneManager.SaveScene(scene); }
            File.WriteAllText("Library/CozyQuestNature.txt", (same ? "PASS" : "FAIL") + "\n" + report);
            File.WriteAllText("Library/CozyQuestNature.result", (same ? "PASS: " : "FAIL: ") + report + "\n");
            Debug.Log("CozyQuest: Kenney nature over the whole map.\n" + report);
        }
    }
}
