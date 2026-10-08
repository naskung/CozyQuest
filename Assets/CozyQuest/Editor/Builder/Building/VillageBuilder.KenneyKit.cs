using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using static CozyQuest.Editor.Sculpt;
using Object = UnityEngine.Object;

namespace CozyQuest.Editor
{
    // The town kit (2026-09-29; Manas: the build kit and the town looked stiff, use Kenney's free kit instead): Kenney's
    // Fantasy Town Kit 2.0 (CC0, Imported/Kenney/FantasyTownKit) turned into the hammer's blocks. Each model is taken as
    // it is, three times its size (its one unit is a storey: a door 2.1 m high, a storey 3 m), and coloured from its
    // palette texture into our own palette per point, so it draws in the craft material and our light like everything else.
    // A window is given a pane in its hole, so it shines of an evening. A piece stands on a three-metre lattice and claims
    // only the cells it needs (a wall the middle of its edge, a floor the middle, a roof the column above it), so a floor,
    // walls on its edges and a roof share one square, as the kit is made to be put together.
    public static partial class VillageBuilder
    {
        const string KitModels = KenneyImport.Folder + "Models/", KitPaletteFile = KenneyImport.Folder + "Textures/colormap.png";
        const float KitSize = 3f;
        enum KitSlot { Edge, Floor, Roof, Solid }

        // Kenney's palette, a grid of 16 × 4 swatches (each a gentle gradient), into ours: swatch → colour (alpha: gloss).
        static readonly Dictionary<Vector2Int, Color> KitSwatches = new Dictionary<Vector2Int, Color>
        {
            [new Vector2Int(9, 3)] = Color.Lerp(ArtPalette.Oak, ArtPalette.Pine, .45f).Gloss(.12f),   // wood: posts, frames, planks, fences
            [new Vector2Int(8, 3)] = Color.Lerp(ArtPalette.Oak, ArtPalette.Pine, .45f).Gloss(.12f),
            [new Vector2Int(11, 3)] = ArtPalette.OakDark.Gloss(.1f),                                  // dark wood: boarded walls, trim
            [new Vector2Int(3, 2)] = Hex("E9DDC2", .05f),                                             // walls: warm lime plaster, pale stone
            [new Vector2Int(2, 2)] = ArtPalette.StonePale.Gloss(.08f),                                // paving
            [new Vector2Int(14, 3)] = ArtPalette.StoneCool.Gloss(.08f),                               // kerbs
            [new Vector2Int(15, 3)] = ArtPalette.StoneDark.Gloss(.08f),                               // dark stone: chimney pots, rims
            [new Vector2Int(3, 3)] = Hex("6E7C86", .22f),                                             // low roofs: slate
            [new Vector2Int(1, 3)] = Hex("C0583A", .22f),                                             // steep roofs: clay tile
            [new Vector2Int(0, 3)] = ArtPalette.ClayAged.Gloss(.14f),                                 // deep red: banners, trims
            [new Vector2Int(7, 3)] = ArtPalette.GrassDeep.Gloss(.06f),                                // hedges and leaves
            [new Vector2Int(5, 2)] = ArtPalette.Daisy.Gloss(.1f),                                     // white
            [new Vector2Int(5, 3)] = ArtPalette.Canvas.Gloss(.06f),                                   // sailcloth
            [new Vector2Int(0, 0)] = ArtPalette.Teal.Gloss(.8f),                                      // water
            [new Vector2Int(15, 0)] = ArtPalette.Teal.Gloss(.8f),
        };
        static readonly Vector2Int[] KitWallSwatches = { new Vector2Int(3, 2), new Vector2Int(11, 3) };
        // A few models take a swatch in a colour of their own: the street lantern's post is iron, not plaster.
        static readonly Dictionary<string, Dictionary<Vector2Int, Color>> KitModelSwatches = new Dictionary<string, Dictionary<Vector2Int, Color>>
        {
            ["lantern"] = new Dictionary<Vector2Int, Color> { [new Vector2Int(3, 2)] = ArtPalette.IronDark.Gloss(.35f), [new Vector2Int(15, 3)] = ArtPalette.Iron.Gloss(.35f) },
        };
        // And a few are drawn smaller than three times Kenney's size: the lantern would stand a storey and a half.
        static float KitScaleOf(string model) => model == "lantern" ? .72f : 1f;
        static Texture2D kitPalette;
        static readonly Dictionary<Vector2Int, float> kitSwatchLight = new Dictionary<Vector2Int, float>();
        static float kitUnit;

        static float Light(Color c) => c.r * .3f + c.g * .59f + c.b * .11f;
        // Many of the kit's points sit exactly on the line between two swatches (the low roofs on the top edge of theirs):
        // a fifth of a pixel into the swatch below and to the right is the one meant.
        static Vector2 KitNudge(Vector2 uv) => new Vector2(uv.x + .2f / 512f, uv.y - .2f / 512f);
        static Vector2Int KitSwatch(Vector2 uv)
        {
            uv = KitNudge(uv);
            return new Vector2Int(Mathf.Clamp(Mathf.FloorToInt(uv.x * 16f), 0, 15), Mathf.Clamp(Mathf.FloorToInt((1f - uv.y) * 4f), 0, 3));
        }
        // A point's colour: its swatch in our palette, as light or dark as it sits in Kenney's gradient.
        static Color KitColour(Vector2 uv, string model = null)
        {
            Vector2 at = KitNudge(uv);
            Color texel = kitPalette.GetPixelBilinear(at.x, at.y);
            Vector2Int swatch = KitSwatch(uv);
            Color ours;
            if (!(model != null && KitModelSwatches.TryGetValue(model, out var own) && own.TryGetValue(swatch, out ours)) && !KitSwatches.TryGetValue(swatch, out ours)) return texel.Gloss(.08f);
            if (!kitSwatchLight.TryGetValue(swatch, out float mean))
            {
                float sum = 0f; int n = 0;
                for (int x = swatch.x * 32 + 4; x < swatch.x * 32 + 28; x += 4)
                    for (int y = 4; y < 124; y += 8) { sum += Light(kitPalette.GetPixel(x, kitPalette.height - 1 - (swatch.y * 128 + y))); n++; }
                kitSwatchLight[swatch] = mean = n > 0 ? sum / n : 1f;
            }
            float k = Mathf.Clamp(mean > .02f ? Light(texel) / mean : 1f, .74f, 1.24f);
            return new Color(Mathf.Clamp01(ours.r * k), Mathf.Clamp01(ours.g * k), Mathf.Clamp01(ours.b * k), ours.a);
        }
        static bool KitLoad()
        {
            if (!kitPalette) kitPalette = AssetDatabase.LoadAssetAtPath<Texture2D>(KitPaletteFile);
            if (!kitPalette || !kitPalette.isReadable) { Debug.LogError("CozyQuest: the town kit's palette " + KitPaletteFile + " is missing or not readable."); return false; }
            if (kitUnit <= 0f)
            {
                var wall = AssetDatabase.LoadAssetAtPath<GameObject>(KitModels + "wall.fbx");
                if (!wall) { Debug.LogError("CozyQuest: the town kit is not imported (" + KitModels + ")."); return false; }
                var b = new Bounds(); bool first = true;
                foreach (MeshFilter f in wall.GetComponentsInChildren<MeshFilter>(true))
                {
                    Matrix4x4 to = wall.transform.worldToLocalMatrix * f.transform.localToWorldMatrix;
                    foreach (Vector3 v in f.sharedMesh.vertices) { Vector3 p = to.MultiplyPoint3x4(v); if (first) { b = new Bounds(p, Vector3.zero); first = false; } else b.Encapsulate(p); }
                }
                kitUnit = b.size.y > .01f ? KitSize / b.size.y : KitSize;
            }
            return true;
        }

        /// <summary>A kit model as one of our meshes: every part in the model's own space, three times as big (a storey 3 m),
        /// its colours from our palette; the part named <paramref name="apart"/> (a door's leaf) made a mesh of its own.
        /// <paramref name="swatches"/> gets each point's swatch.</summary>
        static Mesh KitMesh(string model, string apart, out Mesh leaf, List<Vector2Int> swatches = null)
        {
            leaf = null;
            var go = AssetDatabase.LoadAssetAtPath<GameObject>(KitModels + model + ".fbx");
            if (!go) { Debug.LogWarning("CozyQuest: the town kit has no model " + model); return null; }
            Mesh Take(Func<MeshFilter, bool> which, string name, List<Vector2Int> kinds)
            {
                var p = new List<Vector3>(); var n = new List<Vector3>(); var c = new List<Color32>(); var t = new List<int>();
                foreach (MeshFilter f in go.GetComponentsInChildren<MeshFilter>(true))
                {
                    if (!which(f) || !f.sharedMesh) continue;
                    Mesh m = f.sharedMesh;
                    Matrix4x4 to = Matrix4x4.Scale(Vector3.one * kitUnit * KitScaleOf(model)) * go.transform.worldToLocalMatrix * f.transform.localToWorldMatrix;
                    Matrix4x4 turn = (go.transform.worldToLocalMatrix * f.transform.localToWorldMatrix).inverse.transpose;
                    Vector3[] v = m.vertices, normals = m.normals; Vector2[] uv = m.uv;
                    int start = p.Count;
                    for (int i = 0; i < v.Length; i++)
                    {
                        p.Add(to.MultiplyPoint3x4(v[i]));
                        n.Add(normals.Length == v.Length ? turn.MultiplyVector(normals[i]).normalized : Vector3.up);
                        Vector2 at = uv.Length == v.Length ? uv[i] : Vector2.zero;
                        // Stored in linear space, as Sculpt stores every colour (the craft shader reads them so).
                        Color colour = KitColour(at, model);
                        Color linear = colour.linear; linear.a = colour.a;
                        c.Add(linear);
                        kinds?.Add(KitSwatch(at));
                    }
                    for (int s = 0; s < m.subMeshCount; s++) foreach (int k in m.GetTriangles(s)) t.Add(start + k);
                }
                if (t.Count == 0) return null;
                var mesh = new Mesh { name = name, indexFormat = p.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
                mesh.SetVertices(p); mesh.SetNormals(n); mesh.SetColors(c); mesh.SetTriangles(t, 0);
                mesh.RecalculateBounds();
                return mesh;
            }
            Mesh whole = Take(f => apart == null || f.name != apart, model, swatches);
            if (apart != null) leaf = Take(f => f.name == apart, model + " leaf", null);
            return whole;
        }

        // ---- Roof tiles (the isometric village look, 2026-09-30): the kit's roofs are smooth sheets, so each sloped roof
        // plane of a roof piece is laid with courses of real tiles, as the village's own roofs are: rows staggered like
        // brickwork, each tile lifted at its foot over the row below, a little askew, in several clay tones (or slates), with
        // the sheet under them darkened so the gaps between them read as grooves from the high camera.
        static readonly Color[] ClayTiles = { ArtPalette.RoofRed, ArtPalette.Clay, ArtPalette.ClaySun, ArtPalette.ClayRose, ArtPalette.RoofRed, ArtPalette.ClayAged, Hex("C9603E") };
        static readonly Color[] SlateTiles = { Hex("6E7C86"), Hex("5F6C77"), Hex("7C8A93"), Hex("687480"), ArtPalette.Slate };
        static Mesh KitRoofTiles(Mesh made, List<Vector2Int> swatches, bool slate, string id)
        {
            var roofSwatch = slate ? new Vector2Int(3, 3) : new Vector2Int(1, 3);
            Vector3[] v = made.vertices; int[] t = made.triangles;
            var colours = new List<Color32>(); made.GetColors(colours);
            if (swatches == null || swatches.Count != v.Length) return made;
            // The sloped roof faces, gathered by the plane they lie in.
            var planes = new Dictionary<(Vector3Int, int), List<int>>();
            var under = new HashSet<int>();
            for (int i = 0; i + 2 < t.Length; i += 3)
            {
                if (swatches[t[i]] != roofSwatch || swatches[t[i + 1]] != roofSwatch || swatches[t[i + 2]] != roofSwatch) continue;
                Vector3 n = Vector3.Cross(v[t[i + 1]] - v[t[i]], v[t[i + 2]] - v[t[i]]);
                if (n.sqrMagnitude < 1e-8f) continue;
                n.Normalize();
                if (n.y < .2f || n.y > .985f) continue;
                var key = (new Vector3Int(Mathf.RoundToInt(n.x * 40f), Mathf.RoundToInt(n.y * 40f), Mathf.RoundToInt(n.z * 40f)), Mathf.RoundToInt(Vector3.Dot(n, v[t[i]]) * 12f));
                if (!planes.TryGetValue(key, out List<int> list)) planes[key] = list = new List<int>();
                list.Add(i);
                under.Add(t[i]); under.Add(t[i + 1]); under.Add(t[i + 2]);
            }
            if (planes.Count == 0) return made;
            var rng = new System.Random(id.GetHashCode() & 0x7fffffff);
            var tiles = new Sculpt { vary = .05f, varySeed = id.Length * 131 + 7 };
            Color[] tones = slate ? SlateTiles : ClayTiles;
            const float Wide = .5f, Row = .42f, Long = .52f, Thick = .065f;
            foreach (List<int> faces in planes.Values)
            {
                Vector3 n = Vector3.Cross(v[t[faces[0] + 1]] - v[t[faces[0]]], v[t[faces[0] + 2]] - v[t[faces[0]]]).normalized;
                Vector3 down = Vector3.ProjectOnPlane(Vector3.down, n).normalized, along = Vector3.Cross(n, down).normalized;
                float depth = Vector3.Dot(n, v[t[faces[0]]]);
                Vector2 ToPlane(Vector3 p) => new Vector2(Vector3.Dot(p, along), Vector3.Dot(p, down));
                var flat = new List<(Vector2 a, Vector2 b, Vector2 c)>();
                Vector2 min = new Vector2(float.MaxValue, float.MaxValue), max = -min;
                foreach (int i in faces)
                {
                    var tri = (ToPlane(v[t[i]]), ToPlane(v[t[i + 1]]), ToPlane(v[t[i + 2]]));
                    flat.Add(tri);
                    foreach (Vector2 p in new[]{ tri.Item1, tri.Item2, tri.Item3 }) { min = Vector2.Min(min, p); max = Vector2.Max(max, p); }
                }
                bool Inside(Vector2 p)
                {
                    foreach (var (a, b, c) in flat)
                    {
                        float d1 = (p.x - b.x) * (a.y - b.y) - (a.x - b.x) * (p.y - b.y), d2 = (p.x - c.x) * (b.y - c.y) - (b.x - c.x) * (p.y - c.y), d3 = (p.x - a.x) * (c.y - a.y) - (c.x - a.x) * (p.y - a.y);
                        bool neg = d1 < -1e-5f || d2 < -1e-5f || d3 < -1e-5f, pos = d1 > 1e-5f || d2 > 1e-5f || d3 > 1e-5f;
                        if (!(neg && pos)) return true;
                    }
                    return false;
                }
                Quaternion lie = Quaternion.LookRotation(down, n);
                int row = 0;
                // From the ridge down: each course laps over the one below it, the lowest hangs a little over the eave.
                for (float y = min.y + Row * .5f; y < max.y + Row * .3f; y += Row, row++)
                    for (float x = min.x + (row % 2 == 0 ? Wide * .5f : Wide); x < max.x; x += Wide)
                    {
                        var at = new Vector2(x, y);
                        if (!Inside(at) || !Inside(at - new Vector2(0f, Row * .45f)) || !Inside(at + new Vector2(Wide * .3f, 0f)) || !Inside(at - new Vector2(Wide * .3f, 0f))) continue;
                        Vector3 centre = along * x + down * y + n * (depth + Thick * .5f + .012f);
                        Quaternion turn = lie * Quaternion.Euler(-7f + Range(rng, -1.5f, 1.5f), Range(rng, -1.6f, 1.6f), Range(rng, -1.2f, 1.2f));
                        Color tone = tones[rng.Next(tones.Length)];
                        if (!slate && rng.NextDouble() < .05) tone = Color.Lerp(tone, ArtPalette.StoneMoss, .3f);
                        tiles.Block(centre, new Vector3(Wide * .96f, Thick, Long), turn, tone.Gloss(slate ? .12f : .08f));
                    }
            }
            if (tiles.VertexCount == 0) return made;
            // The sheet under the tiles darkened, so the gaps read as shadowed grooves.
            foreach (int i in under) { Color32 c = colours[i]; colours[i] = new Color32((byte)(c.r * .62f), (byte)(c.g * .6f), (byte)(c.b * .6f), c.a); }
            made.SetColors(colours);
            Mesh laid = tiles.Build(id + " tiles");
            var both = new Mesh { name = made.name, indexFormat = IndexFormat.UInt32 };
            both.CombineMeshes(new[]{ new CombineInstance { mesh = made, transform = Matrix4x4.identity }, new CombineInstance { mesh = laid, transform = Matrix4x4.identity } }, true, false);
            both.RecalculateBounds();
            Object.DestroyImmediate(laid);
            return both;
        }

        // A window's hole given a pane of glass, in the middle of the wall: the wall's faces hide it but for the hole,
        // and it lights up of an evening (Handmade.WindowLight knows glass by its colour).
        static Mesh KitGlaze(Mesh mesh, List<Vector2Int> swatches)
        {
            Vector3[] v = mesh.vertices, n = mesh.normals;
            // The wall's two faces: its points of the wall's swatches whose normal is level. Which way they face tells which
            // way the wall runs.
            float nx = 0f, nz = 0f;
            for (int i = 0; i < v.Length; i++) if (Array.IndexOf(KitWallSwatches, swatches[i]) >= 0) { nx += Mathf.Abs(n[i].x); nz += Mathf.Abs(n[i].z); }
            bool acrossX = nx >= nz;
            float plane = 0f; int count = 0;
            float lo = float.MaxValue, hi = float.MinValue, bottom = float.MaxValue, top = float.MinValue;
            for (int i = 0; i < v.Length; i++)
            {
                if (Array.IndexOf(KitWallSwatches, swatches[i]) < 0 || Mathf.Abs(acrossX ? n[i].x : n[i].z) < .9f) continue;
                plane += acrossX ? v[i].x : v[i].z; count++;
                float along = acrossX ? v[i].z : v[i].x;
                // Points inside the wall's outline are the hole's.
                if (Mathf.Abs(along) > KitSize * .5f - .12f || v[i].y < .15f || v[i].y > KitSize - .15f) continue;
                lo = Mathf.Min(lo, along); hi = Mathf.Max(hi, along); bottom = Mathf.Min(bottom, v[i].y); top = Mathf.Max(top, v[i].y);
            }
            if (count == 0 || lo >= hi || bottom >= top) return mesh;
            plane /= count;
            var s = new Sculpt();
            Color glass = Glass;
            Vector3 P(float along, float y) => acrossX ? new Vector3(plane, y, along) : new Vector3(along, y, plane);
            Vector3 normal = acrossX ? Vector3.right : Vector3.forward;
            foreach (float side in new[]{ 1f, -1f })
            {
                Vector3 o = normal * side * .004f;
                int a = s.Point(P(lo, bottom) + o, glass), b = s.Point(P(hi, bottom) + o, glass), c = s.Point(P(hi, top) + o, glass), d = s.Point(P(lo, top) + o, glass);
                if (side * (acrossX ? 1f : -1f) > 0f) { s.Triangle(a, b, c); s.Triangle(a, c, d); } else { s.Triangle(a, c, b); s.Triangle(a, d, c); }
            }
            Mesh pane = s.Build("pane");
            var whole = new Mesh { name = mesh.name, indexFormat = mesh.indexFormat };
            whole.CombineMeshes(new[]{ new CombineInstance { mesh = mesh, transform = Matrix4x4.identity }, new CombineInstance { mesh = pane, transform = Matrix4x4.identity } }, true, true);
            Object.DestroyImmediate(pane);
            Object.DestroyImmediate(mesh);
            return whole;
        }

        // The cells a piece claims, from its origin cell (the middle of its square, at its foot).
        static Vector3Int[] KitFills(Mesh mesh, KitSlot slot, out int height)
        {
            Bounds b = mesh.bounds;
            height = Mathf.Max(1, Mathf.CeilToInt(b.max.y - .05f));
            var fills = new HashSet<Vector3Int>();
            switch (slot)
            {
                case KitSlot.Floor: fills.Add(Vector3Int.zero); break;
                case KitSlot.Roof: for (int y = 1; y < Mathf.Max(2, height); y++) fills.Add(new Vector3Int(0, y, 0)); break;
                default:
                {
                    Vector3[] v = mesh.vertices; int[] t = mesh.triangles;
                    var area = new Dictionary<Vector3Int, float>();
                    int Cell(float x) => Mathf.Clamp(Mathf.FloorToInt(x + 1.5f) - 1, -1, 1);
                    // The edges an edge piece runs along: its upright faces in the middle stretch of an edge, facing across it.
                    var along = new Dictionary<Vector2Int, float>();
                    if (slot == KitSlot.Edge)
                        for (int i = 0; i < t.Length; i += 3)
                        {
                            Vector3 a = v[t[i]], c = v[t[i + 1]], d = v[t[i + 2]];
                            Vector3 cross = Vector3.Cross(c - a, d - a); float size = cross.magnitude * .5f;
                            if (size < 1e-5f) continue;
                            Vector3 normal = cross / (size * 2f), middle = (a + c + d) / 3f;
                            if (Mathf.Abs(normal.y) > .5f) continue;
                            if (Mathf.Abs(normal.x) > Mathf.Abs(normal.z) && Mathf.Abs(middle.z) < 1f && Mathf.Abs(middle.x) > .3f)
                            { var e = new Vector2Int(middle.x > 0f ? 1 : -1, 0); along[e] = (along.TryGetValue(e, out float g) ? g : 0f) + size; }
                            else if (Mathf.Abs(normal.z) > Mathf.Abs(normal.x) && Mathf.Abs(middle.x) < 1f && Mathf.Abs(middle.z) > .3f)
                            { var e = new Vector2Int(0, middle.z > 0f ? 1 : -1); along[e] = (along.TryGetValue(e, out float g) ? g : 0f) + size; }
                        }
                    bool Runs(int x, int z) => along.TryGetValue(new Vector2Int(x, z), out float got) && got > .3f;
                    for (int i = 0; i < t.Length; i += 3)
                    {
                        Vector3 a = v[t[i]], c = v[t[i + 1]], d = v[t[i + 2]];
                        Vector3 cross = Vector3.Cross(c - a, d - a);
                        float size = cross.magnitude * .5f;
                        if (size < 1e-5f) continue;
                        Vector3 normal = cross / (size * 2f), middle = (a + c + d) / 3f;
                        foreach (Vector3 q in new[]{ middle, Vector3.Lerp(middle, a, .8f), Vector3.Lerp(middle, c, .8f), Vector3.Lerp(middle, d, .8f) })
                        {
                            int x = Cell(q.x), z = Cell(q.z), y = Mathf.Clamp(Mathf.FloorToInt(q.y - .01f), 0, height - 1);
                            // An edge piece's corner cell belongs to the edge its face looks out of: walls on two edges of a
                            // square never meet in a cell.
                            if (slot == KitSlot.Edge && along.Count > 0)
                            {
                                // Only the middles of the edges it runs along.
                                if (x != 0 && Runs(x, 0)) z = 0;
                                else if (z != 0 && Runs(0, z)) x = 0;
                                else continue;
                            }
                            var key = new Vector3Int(x, y, z);
                            area[key] = (area.TryGetValue(key, out float got) ? got : 0f) + size * .25f;
                        }
                    }
                    foreach (var pair in area) if (pair.Value > (slot == KitSlot.Edge ? .08f : .03f)) fills.Add(pair.Key);
                    if (fills.Count == 0) fills.Add(Vector3Int.zero);
                    break;
                }
            }
            var list = new List<Vector3Int>(fills);
            list.Sort((p, q) => p.y != q.y ? p.y.CompareTo(q.y) : p.x != q.x ? p.x.CompareTo(q.x) : p.z.CompareTo(q.z));
            return list.ToArray();
        }

        // ---- The designs: each in the materials the kit has it in (stone and boards; slate low and tile steep), with
        // what it takes to build.
        sealed class KitDesign
        {
            public string id; public BuildCategory tab; public KitSlot slot; public BlockShape shape = BlockShape.Boxes;
            public (string stuff, string model)[] looks; public int amount; public (string item, int count)[] extra = new (string, int)[0];
        }
        static KitDesign KD(string id, BuildCategory tab, KitSlot slot, int amount, params (string stuff, string model)[] looks) =>
            new KitDesign { id = "town_" + id, tab = tab, slot = slot, amount = amount, looks = looks };
        static KitDesign With(this KitDesign d, BlockShape shape) { d.shape = shape; return d; }
        static KitDesign Plus(this KitDesign d, params (string item, int count)[] extra) { d.extra = extra; return d; }
        // Stone and board versions of a wall piece: Kenney's "wall-…" and "wall-wood-…".
        static KitDesign Pair(string id, BuildCategory tab, int amount, string model) =>
            KD(id, tab, KitSlot.Edge, amount, ("plaster", "wall" + model), ("plank", "wall-wood" + model));
        // Low slate and steep tile versions of a roof piece: Kenney's "roof-…" and "roof-high-…".
        static KitDesign Roofs(string id, int amount, string model, string high = null) =>
            KD(id, BuildCategory.Roofs, KitSlot.Roof, amount, ("slate", "roof" + model), ("clay_tile", "roof-high" + (high ?? model)));
        static List<KitDesign> TownKitDesigns()
        {
            const BuildCategory W = BuildCategory.Walls, O = BuildCategory.Openings, F = BuildCategory.Floors, R = BuildCategory.Frame,
                S = BuildCategory.Stairs, N = BuildCategory.Fences, X = BuildCategory.Fixtures, L = BuildCategory.Landscape;
            string glass = Goods.Item("glass"), cloth = Goods.Item("cloth"), iron = Goods.Item("iron");
            return new List<KitDesign>
            {
                // Walls, each a storey high along one edge of its square (a corner along two).
                Pair("wall", W, 4, ""), Pair("wall_half", W, 2, "-half"), Pair("wall_corner", W, 6, "-corner"), Pair("wall_corner_post", W, 5, "-corner-edge"),
                Pair("wall_end", W, 2, "-side"), Pair("wall_gable", W, 3, "-slope"), Pair("wall_diagonal", W, 5, "-diagonal"),
                Pair("wall_corner_diagonal", W, 6, "-corner-diagonal"), Pair("wall_corner_diagonal_half", W, 3, "-corner-diagonal-half"),
                Pair("wall_curved", W, 5, "-curved"), Pair("wall_rounded", W, 5, "-rounded"), Pair("wall_braced", W, 5, "-detail-diagonal"),
                Pair("wall_crossed", W, 5, "-detail-cross"), Pair("wall_railed", W, 5, "-detail-horizontal"), Pair("wall_broken", W, 3, "-broken"),
                Pair("wall_block", W, 8, "-block").Slot(KitSlot.Solid), Pair("wall_block_half", W, 4, "-block-half").Slot(KitSlot.Solid),
                Pair("wall_arch", W, 4, "-arch"), Pair("wall_arch_top", W, 3, "-arch-top"), Pair("wall_arch_top_carved", W, 4, "-arch-top-detail"),
                // Doors, doorways and windows.
                Pair("door", O, 3, "-door").With(BlockShape.Door).Plus((Items.Wood, 2)), Pair("doorway", O, 3, "-doorway-square"),
                Pair("doorway_round", O, 3, "-doorway-round"), Pair("doorway_wide", O, 3, "-doorway-square-wide"),
                Pair("doorway_wide_round", O, 3, "-doorway-square-wide-curved"), Pair("doorway_low", O, 3, "-doorway-base"),
                Pair("window", O, 3, "-window-glass").Plus((glass, 1)), Pair("window_shutters", O, 3, "-window-shutters").Plus((glass, 1), (Items.Wood, 1)),
                Pair("window_round", O, 3, "-window-round").Plus((glass, 1)), Pair("window_small", O, 3, "-window-small").Plus((glass, 1)),
                Pair("window_stone", O, 3, "-window-stone").Plus((glass, 1), (Items.Stone, 1)),
                // Roofs, low in slate or steep in tile.
                Roofs("roof", 3, "").Plus((Items.Wood, 1)), Roofs("roof_hip", 4, "-corner").Plus((Items.Wood, 1)), Roofs("roof_valley", 4, "-corner-inner", "-cornerinner").Plus((Items.Wood, 1)),
                Roofs("roof_round", 4, "-corner-round").Plus((Items.Wood, 1)), Roofs("roof_flat", 2, "-flat").Plus((Items.Wood, 1)), Roofs("roof_gable", 4, "-gable").Plus((Items.Wood, 1)),
                Roofs("roof_gable_end", 3, "-gable-end").Plus((Items.Wood, 1)), Roofs("roof_ridge", 2, "-gable-top").Plus((Items.Wood, 1)),
                Roofs("roof_gable_carved", 4, "-gable-detail").Plus((Items.Wood, 2)), Roofs("roof_verge_left", 3, "-left").Plus((Items.Wood, 2)),
                Roofs("roof_verge_right", 3, "-right").Plus((Items.Wood, 2)), Roofs("roof_point", 4, "-point").Plus((Items.Wood, 1)),
                Roofs("roof_dormer", 4, "-window").Plus((Items.Wood, 1), (glass, 1)),
                // Floors and paving.
                KD("floor", F, KitSlot.Floor, 3, ("plank", "planks")), KD("floor_half", F, KitSlot.Floor, 2, ("plank", "planks-half")),
                KD("floor_hatch", F, KitSlot.Floor, 2, ("plank", "planks-opening")), KD("paving", F, KitSlot.Floor, 3, ("stone", "road")),
                KD("paving_edge", F, KitSlot.Floor, 3, ("stone", "road-edge")), KD("paving_corner", F, KitSlot.Floor, 3, ("stone", "road-corner")),
                KD("paving_inner_corner", F, KitSlot.Floor, 3, ("stone", "road-corner-inner")), KD("paving_bend", F, KitSlot.Floor, 3, ("stone", "road-bend")),
                KD("paving_kerb", F, KitSlot.Floor, 3, ("stone", "road-curb")), KD("paving_kerb_end", F, KitSlot.Floor, 3, ("stone", "road-curb-end")),
                KD("paving_slope", F, KitSlot.Solid, 4, ("stone", "road-slope")).With(BlockShape.Stairs), KD("paving_edge_slope", F, KitSlot.Solid, 4, ("stone", "road-edge-slope")).With(BlockShape.Stairs),
                // Posts, beams, the jetty under an upper floor, balconies.
                KD("pillar", R, KitSlot.Solid, 2, ("stone", "pillar-stone"), ("plank", "pillar-wood")), KD("posts", R, KitSlot.Solid, 2, ("plank", "poles")),
                KD("beams", R, KitSlot.Solid, 2, ("plank", "poles-horizontal")), KD("jetty", R, KitSlot.Edge, 2, ("plank", "overhang")),
                KD("balcony", R, KitSlot.Edge, 3, ("plank", "balcony-wall")), KD("balcony_rail", R, KitSlot.Edge, 3, ("plank", "balcony-wall-fence")),
                // Stairs, a storey high.
                KD("stairs", S, KitSlot.Solid, 5, ("stone", "stairs-stone"), ("plank", "stairs-wood")).With(BlockShape.Stairs),
                KD("stairs_rail", S, KitSlot.Solid, 6, ("stone", "stairs-stone-handrail"), ("plank", "stairs-wood-handrail")).With(BlockShape.Stairs),
                KD("stairs_wide", S, KitSlot.Solid, 8, ("stone", "stairs-wide-stone"), ("plank", "stairs-wide-wood")).With(BlockShape.Stairs),
                KD("stairs_wide_rail", S, KitSlot.Solid, 9, ("stone", "stairs-wide-stone-handrail"), ("plank", "stairs-wide-wood-handrail")).With(BlockShape.Stairs),
                KD("steps", S, KitSlot.Solid, 4, ("stone", "stairs-full")).With(BlockShape.Stairs), KD("steps_inner", S, KitSlot.Solid, 4, ("stone", "stairs-full-corner-inner")).With(BlockShape.Stairs),
                KD("steps_outer", S, KitSlot.Solid, 4, ("stone", "stairs-full-corner-outer")).With(BlockShape.Stairs), KD("stairs_turn", S, KitSlot.Solid, 6, ("stone", "stairs-stone-corner")).With(BlockShape.Stairs),
                KD("stairs_spiral", S, KitSlot.Solid, 6, ("stone", "stairs-stone-round")).With(BlockShape.Stairs),
                // Fences and hedges, along an edge.
                KD("fence", N, KitSlot.Edge, 2, ("plank", "fence")), KD("fence_broken", N, KitSlot.Edge, 1, ("plank", "fence-broken")),
                KD("fence_curved", N, KitSlot.Edge, 2, ("plank", "fence-curved")), KD("fence_gate", N, KitSlot.Edge, 3, ("plank", "fence-gate")),
                KD("hedge", N, KitSlot.Edge, 3, ("greenery", "hedge")), KD("hedge_curved", N, KitSlot.Edge, 3, ("greenery", "hedge-curved")),
                KD("hedge_gap", N, KitSlot.Edge, 2, ("greenery", "hedge-gate")), KD("hedge_tall", N, KitSlot.Edge, 5, ("greenery", "hedge-large")),
                KD("hedge_tall_curved", N, KitSlot.Edge, 5, ("greenery", "hedge-large-curved")), KD("hedge_tall_gap", N, KitSlot.Edge, 4, ("greenery", "hedge-large-gate")),
                // Chimneys, lamps, banners, the market's stalls, carts.
                KD("chimney", X, KitSlot.Solid, 3, ("stone", "chimney")), KD("chimney_foot", X, KitSlot.Solid, 3, ("stone", "chimney-base")),
                KD("chimney_top", X, KitSlot.Solid, 3, ("stone", "chimney-top")), KD("lantern", X, KitSlot.Solid, 1, ("plank", "lantern")).Plus((iron, 1)),
                KD("banner_red", X, KitSlot.Solid, 2, ("canvas", "banner-red")).Plus((Items.Wood, 1)), KD("banner_green", X, KitSlot.Solid, 2, ("canvas", "banner-green")).Plus((Items.Wood, 1)),
                KD("stall", X, KitSlot.Solid, 6, ("plank", "stall")), KD("stall_red", X, KitSlot.Solid, 6, ("plank", "stall-red")).Plus((cloth, 2)),
                KD("stall_green", X, KitSlot.Solid, 6, ("plank", "stall-green")).Plus((cloth, 2)), KD("stall_bench", X, KitSlot.Solid, 2, ("plank", "stall-bench")),
                KD("stall_stool", X, KitSlot.Solid, 1, ("plank", "stall-stool")), KD("cart", X, KitSlot.Solid, 6, ("plank", "cart")).Plus((iron, 1)),
                KD("cart_tall", X, KitSlot.Solid, 7, ("plank", "cart-high")).Plus((iron, 1)), KD("wheel", X, KitSlot.Solid, 3, ("plank", "wheel")),
                // Trees, rocks, fountains, the windmill and the watermill.
                KD("tree", L, KitSlot.Solid, 3, ("greenery", "tree")).Plus((Items.Wood, 1)), KD("tree_crooked", L, KitSlot.Solid, 3, ("greenery", "tree-crooked")).Plus((Items.Wood, 1)),
                KD("tree_tall", L, KitSlot.Solid, 4, ("greenery", "tree-high")).Plus((Items.Wood, 1)), KD("tree_tall_crooked", L, KitSlot.Solid, 4, ("greenery", "tree-high-crooked")).Plus((Items.Wood, 1)),
                KD("tree_tall_round", L, KitSlot.Solid, 4, ("greenery", "tree-high-round")).Plus((Items.Wood, 1)),
                KD("rock", L, KitSlot.Solid, 3, ("stone", "rock-small")), KD("rock_large", L, KitSlot.Solid, 6, ("stone", "rock-large")), KD("rock_wide", L, KitSlot.Solid, 5, ("stone", "rock-wide")),
                KD("fountain", L, KitSlot.Solid, 8, ("stone", "fountain-round")), KD("fountain_carved", L, KitSlot.Solid, 9, ("stone", "fountain-round-detail")),
                KD("fountain_square", L, KitSlot.Solid, 8, ("stone", "fountain-square")), KD("fountain_square_carved", L, KitSlot.Solid, 9, ("stone", "fountain-square-detail")),
                KD("pool_centre", L, KitSlot.Solid, 4, ("stone", "fountain-center")), KD("pool_edge", L, KitSlot.Solid, 3, ("stone", "fountain-edge")),
                KD("pool_corner", L, KitSlot.Solid, 3, ("stone", "fountain-corner")), KD("pool_inner_corner", L, KitSlot.Solid, 3, ("stone", "fountain-corner-inner")),
                KD("pool_inner_corner_square", L, KitSlot.Solid, 3, ("stone", "fountain-corner-inner-square")), KD("pool_curve", L, KitSlot.Solid, 3, ("stone", "fountain-curved")),
                KD("windmill", L, KitSlot.Solid, 20, ("plank", "windmill")).Plus((cloth, 4), (Items.Stone, 6)), KD("windmill_sails", L, KitSlot.Solid, 6, ("plank", "blade")).Plus((cloth, 4)),
                KD("watermill", L, KitSlot.Solid, 14, ("plank", "watermill")).Plus((Items.Stone, 4)), KD("watermill_wide", L, KitSlot.Solid, 16, ("plank", "watermill-wide")).Plus((Items.Stone, 4)),
            };
        }
        static KitDesign Slot(this KitDesign d, KitSlot slot) { d.slot = slot; return d; }
        static string KitItem(string stuff) => stuff switch
        {
            "stone" or "slate" => Items.Stone, "plank" => Items.Wood, "plaster" => Goods.Item("clay"), "clay_tile" => Goods.Item("tile"), "greenery" => Items.Fibre, "canvas" => Goods.Item("cloth"), _ => Items.Wood,
        };
        static string KitBlockId(KitDesign d, string stuff) => d.looks.Length > 1 ? d.id + "_" + stuff : d.id;

        /// <summary>The town kit's blocks, their models kept in <paramref name="home"/>, their pictures queued in
        /// <paramref name="shots"/>.</summary>
        static List<BlockType> TownKitBlocks(Func<string, Mesh, Object, Mesh> keep, Object home, List<(Mesh, string, Quaternion)> shots, string iconFolder)
        {
            var blocks = new List<BlockType>();
            if (!KitLoad()) return blocks;
            Quaternion look = Quaternion.AngleAxis(-14f, Vector3.right) * Quaternion.AngleAxis(135f, Vector3.up);
            foreach (KitDesign d in TownKitDesigns())
                foreach (var (stuff, model) in d.looks)
                {
                    string id = KitBlockId(d, stuff);
                    var swatches = new List<Vector2Int>();
                    Mesh made = KitMesh(model, d.shape == BlockShape.Door ? "door" : null, out Mesh leaf, swatches);
                    if (!made) continue;
                    if (model.Contains("window")) made = KitGlaze(made, swatches);
                    Vector3Int[] fills = KitFills(made, d.slot, out int height);
                    // Measured before the tiles go on, so a tile over the eave never claims the next square.
                    if (d.slot == KitSlot.Roof) made = KitRoofTiles(made, swatches, stuff == "slate", id);
                    Mesh mesh = keep(id + " block", made, home);
                    var cost = new List<(string item, int count)>();
                    void Add(string item, int n) { int at = cost.FindIndex(c => c.item == item); if (at >= 0) cost[at] = (item, cost[at].count + n); else cost.Add((item, n)); }
                    Add(KitItem(stuff), d.amount);
                    foreach (var c in d.extra) Add(c.item, c.count);
                    var block = new BlockType
                    {
                        id = id, design = d.id, material = stuff, category = d.tab, shape = d.shape, height = height, span = BuildWorld.Lattice, fills = fills,
                        costItems = cost.ConvertAll(c => c.item).ToArray(), costCounts = cost.ConvertAll(c => c.count).ToArray(), mesh = mesh, faces = true,
                    };
                    if (leaf)
                    {
                        block.collider = keep(id + " leaf", leaf, home);
                        Bounds b = block.collider.bounds;
                        block.hinge = new Vector3(b.center.x, 0f, b.min.z);
                    }
                    if (model == "lantern") block.glow = new Vector3(0f, mesh.bounds.max.y - .55f, 0f);
                    blocks.Add(block);
                    Mesh picture = mesh;
                    if (block.collider)
                    {
                        picture = new Mesh { indexFormat = IndexFormat.UInt32 };
                        picture.CombineMeshes(new[]{ new CombineInstance { mesh = mesh, transform = Matrix4x4.identity }, new CombineInstance { mesh = block.collider, transform = Matrix4x4.identity } }, true, true);
                    }
                    shots.Add((picture, iconFolder + "/" + id + ".png", look));
                }
            return blocks;
        }

        // ---- A house of the kit, square by square: w × d squares of three metres, a storey (3 m) each, its front to -z with
        // the door in the middle. Walls go on each square's outer edges (turned: -x 0, +z 1, +x 2, -z 3); the roof closes as
        // the kit's roofs close — hipped over two squares deep (a corner at each end, slopes between), a gable over one
        // deep and one or two long, a point over a tower — low in slate or steep in tile, with a dormer and a chimney.
        sealed class KitHouseSpec
        {
            public int w = 2, d = 2, storeys = 1; public string lower = "stone", upper; public bool steep, dormer, chimney = true, shutters = true;
            [Tooltip("The ground floor's front: all open doorways of this kind (\"-doorway-square-wide\": a smithy), the door's square only for a curved one (a barn); null: a door and windows.")]
            public string front;
            public int seed, gableTurn;
        }
        struct KitPart { public string model; public Vector3Int square; public int turn; }
        static List<KitPart> KitHouse(KitHouseSpec h)
        {
            var parts = new List<KitPart>();
            var rng = new System.Random(h.seed);
            void Put(string model, int x, int storey, int z, int turn) => parts.Add(new KitPart { model = model, square = new Vector3Int(x, storey, z), turn = turn });
            int door = h.w / 2;
            for (int s = 0; s < h.storeys; s++)
            {
                string pre = s > 0 && h.upper != null ? (h.upper == "wood" ? "wall-wood" : "wall") : h.lower == "wood" ? "wall-wood" : "wall";
                string Window() => pre + (h.shutters && rng.NextDouble() < .55 ? "-window-shutters" : rng.NextDouble() < .7 ? "-window-glass" : "-window-small");
                string Plain() => pre + (s > 0 && h.upper == "wood" && rng.NextDouble() < .5 ? "-detail-cross" : "");
                for (int x = 0; x < h.w; x++)
                    for (int z = 0; z < h.d; z++)
                    {
                        if (z == 0)
                        {
                            bool opening = s == 0 && h.front != null && (x == door || !h.front.EndsWith("curved"));
                            Put(opening ? pre + h.front : s == 0 && x == door ? pre + "-door" : Window(), x, s, z, 3);
                        }
                        if (z == h.d - 1) Put(h.d == 1 && s == 0 && x == door ? Window() : rng.NextDouble() < .6 ? Window() : Plain(), x, s, z, 1);
                        if (x == 0) Put(h.d > 1 && z == h.d - 1 || h.d == 1 && rng.NextDouble() < .5 ? pre + "-window-small" : Plain(), x, s, z, 0);
                        if (x == h.w - 1) Put(z == 0 && h.d > 1 ? pre + "-window-small" : Plain(), x, s, z, 2);
                    }
            }
            string roof = h.steep ? "roof-high" : "roof";
            int top = h.storeys;
            if (h.w == 1 && h.d == 1) Put(roof + "-point", 0, top, 0, 0);
            else if (h.w == 1)
            {
                // One square wide and deep: gabled pieces one behind another, the gable to the street.
                for (int z = 0; z < h.d; z++) Put(roof + "-gable", 0, top, z, 1);
                if (h.chimney) Put("chimney", 0, top, h.d - 1, 0);
            }
            else if (h.d == 1)
            {
                // Gabled pieces in a row, their ridges running along it: the gables inside meet and only the ends show.
                for (int x = 0; x < h.w; x++) Put(roof + "-gable", x, top, 0, h.gableTurn);
            }
            else
            {
                // Hipped: a corner at each end of each row, slopes between; a row between the front and back (a house
                // three deep) flat on top.
                int dormerAt = h.dormer && h.w >= 3 ? 1 + rng.Next(h.w - 2) : -1;
                for (int x = 0; x < h.w; x++)
                    for (int z = 0; z < h.d; z++)
                    {
                        bool front = z == 0, back = z == h.d - 1, west = x == 0, east = x == h.w - 1;
                        if (front && west) Put(roof + "-corner", x, top, z, 1);
                        else if (front && east) Put(roof + "-corner", x, top, z, 2);
                        else if (back && east) Put(roof + "-corner", x, top, z, 3);
                        else if (back && west) Put(roof + "-corner", x, top, z, 0);
                        else if (front) Put(x == dormerAt ? roof + "-window" : roof, x, top, z, 1);
                        else if (back) Put(roof, x, top, z, 3);
                        else if (west) Put(roof, x, top, z, 0);
                        else if (east) Put(roof, x, top, z, 2);
                        else Put(roof + "-flat", x, top, z, 0);
                    }
                if (h.chimney) Put("chimney", h.w > 2 ? h.w - 2 : h.w - 1, top, h.d - 1, 3);
            }
            return parts;
        }
        // Which block a kit model is, as the catalogue names it.
        static Dictionary<string, string> kitBlockOf;
        static string KitBlockOf(string model)
        {
            if (kitBlockOf == null)
            {
                kitBlockOf = new Dictionary<string, string>();
                foreach (KitDesign d in TownKitDesigns()) foreach (var (stuff, m) in d.looks) kitBlockOf[m] = KitBlockId(d, stuff);
            }
            return kitBlockOf.TryGetValue(model, out string id) ? id : null;
        }
        /// <summary>A kit house as a plan for the hammer: every piece a cell on the three-metre lattice.</summary>
        static Blueprint KitPlan(string id, KitHouseSpec h)
        {
            var cells = new List<BlueprintCell>();
            foreach (KitPart part in KitHouse(h))
            {
                string block = KitBlockOf(part.model);
                if (block == null) { Debug.LogWarning("CozyQuest: no town kit block for " + part.model); continue; }
                cells.Add(new BlueprintCell { at = part.square * BuildWorld.Lattice, block = block, turn = part.turn });
            }
            return new Blueprint { id = id, size = new Vector3Int(h.w * 3, (h.storeys + 1) * 3, h.d * 3), cells = cells.ToArray() };
        }
        /// <summary>The hammer's plans, all of the town kit.</summary>
        static Blueprint[] KitPlans() => new[]
        {
            KitPlan("town_cottage", new KitHouseSpec { w = 2, d = 2, seed = 11 }),
            KitPlan("town_cabin", new KitHouseSpec { w = 2, d = 1, lower = "wood", steep = true, seed = 12 }),
            KitPlan("town_house", new KitHouseSpec { w = 3, d = 2, dormer = true, seed = 13 }),
            KitPlan("town_timber_house", new KitHouseSpec { w = 3, d = 2, storeys = 2, upper = "wood", steep = true, dormer = true, seed = 14 }),
            KitPlan("town_boarded_house", new KitHouseSpec { w = 2, d = 2, lower = "wood", steep = true, seed = 15 }),
            KitPlan("town_tower", new KitHouseSpec { w = 1, d = 1, storeys = 3, steep = true, chimney = false, shutters = false, seed = 16 }),
            KitPlan("town_hut", new KitHouseSpec { w = 1, d = 1, lower = "wood", chimney = false, seed = 17 }),
            KitPlan("town_hall", new KitHouseSpec { w = 4, d = 2, storeys = 2, steep = true, dormer = true, shutters = false, seed = 18 }),
        };

        // Houses put together from the kit, to see how its roofs close: a hipped roof of corners, gables with barge-
        // boarded ends and sloped gable walls, steep tiles, a long narrow house under ridge pieces. Seen from the front
        // and from behind, to Library/CozyQuestKit-houses-front.png and -back.png.
        static void KitTestHouses(Camera camera, List<Mesh> made)
        {
            var root = new GameObject("Kit houses") { hideFlags = HideFlags.HideAndDontSave }.transform;
            root.position = IconStudio + Vector3.right * 320f;
            var cache = new Dictionary<string, Mesh>();
            // A piece in a square of the lattice (x, z) at a storey, turned; the door's leaf with it.
            void Put(string model, int x, int storey, int z, int turn, float originX)
            {
                if (!cache.TryGetValue(model, out Mesh mesh))
                {
                    var swatches = new List<Vector2Int>();
                    mesh = KitMesh(model, "door", out Mesh leaf, swatches);
                    if (!mesh) return;
                    if (model.Contains("window")) mesh = KitGlaze(mesh, swatches);
                    made.Add(mesh); cache[model] = mesh;
                    if (leaf) { made.Add(leaf); cache[model + " leaf"] = leaf; }
                }
                var at = new Vector3(originX + x * KitSize, storey * KitSize, z * KitSize);
                MeshObject(model, mesh, at, Vector3.one, CraftMat, root).transform.localRotation = Quaternion.Euler(0f, 90f * turn, 0f);
                if (cache.TryGetValue(model + " leaf", out Mesh door)) MeshObject(model + " leaf", door, at, Vector3.one, CraftMat, root).transform.localRotation = Quaternion.Euler(0f, 90f * turn, 0f);
            }
            // The walls of a w × d house, its door in the middle of the front (-z), windows elsewhere. A wall's edge, turned:
            // -x 0, +z 1, +x 2, -z 3.
            void Walls(int w, int d, float ox, string stuff, int storeys = 1)
            {
                string pre = stuff == "wood" ? "wall-wood" : "wall";
                for (int s = 0; s < storeys; s++)
                    for (int x = 0; x < w; x++)
                        for (int z = 0; z < d; z++)
                        {
                            if (z == 0) Put(s == 0 && x == w / 2 ? pre + "-door" : pre + "-window-shutters", x, s, z, 3, ox);
                            if (z == d - 1) Put(pre + "-window-glass", x, s, z, 1, ox);
                            if (x == 0) Put(z == d / 2 ? pre + "-window-small" : pre, x, s, z, 0, ox);
                            if (x == w - 1) Put(pre, x, s, z, 2, ox);
                        }
            }
            float ox = 0f;
            foreach (var spec in new[]{ new KitHouseSpec { w = 2, d = 2, seed = 11 }, new KitHouseSpec { w = 2, d = 1, lower = "wood", steep = true, seed = 12 },
                new KitHouseSpec { w = 2, d = 1, lower = "wood", steep = true, seed = 12, gableTurn = 1 }, new KitHouseSpec { w = 3, d = 1, seed = 19 }, new KitHouseSpec { w = 3, d = 1, seed = 19, gableTurn = 1 },
                new KitHouseSpec { w = 3, d = 2, dormer = true, seed = 13 }, new KitHouseSpec { w = 3, d = 2, storeys = 2, upper = "wood", steep = true, dormer = true, seed = 14 },
                new KitHouseSpec { w = 1, d = 1, storeys = 3, steep = true, chimney = false, shutters = false, seed = 16 }, new KitHouseSpec { w = 1, d = 1, lower = "wood", chimney = false, seed = 17 },
                new KitHouseSpec { w = 4, d = 2, storeys = 2, steep = true, dormer = true, shutters = false, seed = 18 } })
            {
                foreach (KitPart part in KitHouse(spec)) Put(part.model, part.square.x, part.square.y, part.square.z, part.turn, ox);
                ox += spec.w * KitSize + 5f;
            }
            foreach (Renderer r in root.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = ShadowCastingMode.Off;
            foreach (var (name, turn) in new[]{ ("front", 0f), ("back", 180f) })
            {
                var bounds = new Bounds(root.position, Vector3.zero);
                foreach (Renderer r in root.GetComponentsInChildren<Renderer>()) bounds.Encapsulate(r.bounds);
                Quaternion view = Quaternion.Euler(0f, turn, 0f) * Quaternion.LookRotation(new Vector3(-.45f, -.6f, 1f), Vector3.up);
                camera.transform.rotation = view;
                float w = 0f, h = 0f;
                foreach (float x in new[]{ -1f, 1f }) foreach (float y in new[]{ -1f, 1f }) foreach (float z in new[]{ -1f, 1f })
                {
                    Vector3 corner = Quaternion.Inverse(view) * Vector3.Scale(bounds.extents, new Vector3(x, y, z));
                    w = Mathf.Max(w, Mathf.Abs(corner.x)); h = Mathf.Max(h, Mathf.Abs(corner.y));
                }
                camera.orthographicSize = Mathf.Max(h, w / camera.aspect) * 1.04f;
                camera.transform.position = bounds.center - view * Vector3.forward * 150f;
                var target = new RenderTexture(2400, 1500, 24);
                camera.targetTexture = target; camera.Render(); camera.targetTexture = null;
                RenderTexture.active = target;
                var shot = new Texture2D(2400, 1500, TextureFormat.RGB24, false); shot.ReadPixels(new Rect(0, 0, 2400, 1500), 0, 0); shot.Apply();
                RenderTexture.active = null; target.Release(); Object.DestroyImmediate(target);
                File.WriteAllBytes("Library/CozyQuestKit-houses-" + name + ".png", shot.EncodeToPNG());
                Object.DestroyImmediate(shot);
            }
            Object.DestroyImmediate(root.gameObject);
        }

        // ---- A look at the kit: every model converted, in rows, photographed to Library/CozyQuestKit-{n}.png, with what
        // each claims written to Library/CozyQuestKit.txt (Library/CozyQuestKitPreview.request).
        [MenuItem("CozyQuest/Preview town kit")]
        static void KitLineup()
        {
            LoadPalette();
            if (!palette.ContainsKey(CraftMat)) CraftMaterials();
            if (!KitLoad()) { File.WriteAllText("Library/CozyQuestKitPreview.result", "FAIL: town kit not imported\n"); return; }
            var names = new List<string>();
            foreach (string file in Directory.GetFiles(KitModels, "*.fbx")) names.Add(Path.GetFileNameWithoutExtension(file));
            // Where a few models' points fall on the palette, to check the swatches.
            var probe = new System.Text.StringBuilder();
            foreach (string model in new[]{ "roof", "roof-high", "wall", "planks", "hedge" })
            {
                var go = AssetDatabase.LoadAssetAtPath<GameObject>(KitModels + model + ".fbx");
                var seen = new SortedDictionary<string, int>();
                foreach (MeshFilter f in go.GetComponentsInChildren<MeshFilter>(true))
                    foreach (Vector2 uv in f.sharedMesh.uv)
                    {
                        Color t = kitPalette.GetPixelBilinear(uv.x, uv.y);
                        string key = "u" + (uv.x * 512f).ToString("F2") + " vTop" + ((1f - uv.y) * 512f).ToString("F2") + " cell" + KitSwatch(uv) + " #" + ColorUtility.ToHtmlStringRGB(t);
                        seen[key] = seen.TryGetValue(key, out int n) ? n + 1 : 1;
                    }
                probe.AppendLine(model + ":");
                foreach (var pair in seen) probe.AppendLine("  " + pair.Key + " ×" + pair.Value);
            }
            File.WriteAllText("Library/CozyQuestKit-uv.txt", probe.ToString());
            names.Sort(StringComparer.Ordinal);
            var report = new System.Text.StringBuilder();
            report.AppendLine("unit " + kitUnit);
            var made = new List<Mesh>();
            var camera = new GameObject("Lineup camera") { hideFlags = HideFlags.HideAndDontSave }.AddComponent<Camera>();
            camera.orthographic = true; camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = new Color(.86f, .88f, .8f);
            camera.nearClipPlane = .1f; camera.farClipPlane = 400f;
            var data = camera.gameObject.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>(); data.renderPostProcessing = false;
            const int width = 2400, height = 1500, perSheet = 24, across = 8;
            camera.aspect = width / (float)height;
            foreach (string stale in Directory.GetFiles("Library", "CozyQuestKit-*.png")) File.Delete(stale);
            for (int sheet = 0; sheet * perSheet < names.Count; sheet++)
            {
                var root = new GameObject("Kit lineup") { hideFlags = HideFlags.HideAndDontSave }.transform;
                root.position = IconStudio + Vector3.right * 160f;
                for (int i = 0; i < perSheet && sheet * perSheet + i < names.Count; i++)
                {
                    string name = names[sheet * perSheet + i];
                    var swatches = new List<Vector2Int>();
                    Mesh mesh = KitMesh(name, "door", out Mesh leaf, swatches);
                    if (!mesh) continue;
                    if (name.Contains("window")) mesh = KitGlaze(mesh, swatches);
                    made.Add(mesh); if (leaf) made.Add(leaf);
                    var at = new Vector3((i % across) * 4.2f, 0f, -(i / across) * 4.8f);
                    MeshObject(name, mesh, at, Vector3.one, CraftMat, root);
                    if (leaf) MeshObject(name + " leaf", leaf, at, Vector3.one, CraftMat, root);
                    // A dark post at the square's -x -z corner, to tell which way a piece faces.
                    var post = MeshObject("corner", Resources.GetBuiltinResource<Mesh>("Cube.fbx"), at + new Vector3(-1.5f, .15f, -1.5f), new Vector3(.12f, .3f, .12f), CraftMat, root);
                    KitSlot slot = name.StartsWith("roof") ? KitSlot.Roof : name.StartsWith("planks") || name.StartsWith("road") ? KitSlot.Floor
                        : name.StartsWith("wall") || name.StartsWith("fence") || name.StartsWith("hedge") || name.StartsWith("balcony") ? KitSlot.Edge : KitSlot.Solid;
                    Vector3Int[] fills = KitFills(mesh, slot, out int tall);
                    report.AppendLine("sheet " + (sheet + 1) + " #" + (i + 1) + " " + name + ": bounds " + mesh.bounds.min.ToString("F2") + ".." + mesh.bounds.max.ToString("F2")
                        + ", " + slot + " height " + tall + " fills " + string.Join(" ", Array.ConvertAll(fills, f => "(" + f.x + "," + f.y + "," + f.z + ")")) + (leaf ? ", leaf " + leaf.bounds.ToString("F2") : ""));
                }
                var bounds = new Bounds(root.position, Vector3.zero);
                foreach (Renderer r in root.GetComponentsInChildren<Renderer>()) { r.shadowCastingMode = ShadowCastingMode.Off; bounds.Encapsulate(r.bounds); }
                Quaternion view = Quaternion.LookRotation(new Vector3(.35f, -.75f, -1f), Vector3.up);
                camera.transform.rotation = view;
                float w = 0f, h = 0f;
                foreach (float x in new[]{ -1f, 1f }) foreach (float y in new[]{ -1f, 1f }) foreach (float z in new[]{ -1f, 1f })
                {
                    Vector3 corner = Quaternion.Inverse(view) * Vector3.Scale(bounds.extents, new Vector3(x, y, z));
                    w = Mathf.Max(w, Mathf.Abs(corner.x)); h = Mathf.Max(h, Mathf.Abs(corner.y));
                }
                camera.orthographicSize = Mathf.Max(h, w / camera.aspect) * 1.04f;
                camera.transform.position = bounds.center - view * Vector3.forward * 150f;
                var target = new RenderTexture(width, height, 24);
                camera.targetTexture = target; camera.Render(); camera.targetTexture = null;
                RenderTexture.active = target;
                var shot = new Texture2D(width, height, TextureFormat.RGB24, false); shot.ReadPixels(new Rect(0, 0, width, height), 0, 0); shot.Apply();
                RenderTexture.active = null; target.Release(); Object.DestroyImmediate(target);
                File.WriteAllBytes("Library/CozyQuestKit-" + (sheet + 1) + ".png", shot.EncodeToPNG());
                Object.DestroyImmediate(shot);
                Object.DestroyImmediate(root.gameObject);
            }
            KitTestHouses(camera, made);
            Object.DestroyImmediate(camera.gameObject);
            foreach (Mesh m in made) Object.DestroyImmediate(m);
            File.WriteAllText("Library/CozyQuestKit.txt", report.ToString());
            File.WriteAllText("Library/CozyQuestKitPreview.result", "PASS: " + names.Count + " town kit models rendered.\n");
        }
    }
}
