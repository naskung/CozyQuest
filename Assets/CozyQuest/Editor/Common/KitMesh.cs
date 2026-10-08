using System;
using System.Collections.Generic;
using UnityEngine;

namespace CozyQuest.Editor
{
    /// <summary>How a piece of a KitMesh is painted: from one swatch of the KayKit adventurers' gradient atlas (or two given
    /// colours), light where the piece reaches furthest along <see cref="light"/> and darker away from it, as the pack paints
    /// its own weapons. The alpha is the gloss.</summary>
    public struct KitPaint
    {
        public int swatch;
        public float gloss;
        public Vector3 light;
        public Color? top, bottom;
        public KitPaint(int swatch, float gloss, Vector3 light) { this.swatch = swatch; this.gloss = gloss; this.light = light; top = bottom = null; }
        public KitPaint(int swatch, float gloss = .1f) : this(swatch, gloss, Vector3.up) { }
        /// <summary>Two colours of our own (sRGB), for what the atlas has no swatch for, such as lamplit glass.</summary>
        public static KitPaint Between(Color top, Color bottom, float gloss, Vector3 light) => new KitPaint(-1, gloss, light) { top = top, bottom = bottom };
    }

    /// <summary>Builds meshes the way the KayKit adventurers' own pieces are built (their axe is the model): a few chunky,
    /// bevelled parts; edges softened where the faces meet at up to <see cref="crease"/> degrees and sharp beyond; each part
    /// painted from the pack's atlas, light at its top and darker below. Every face is given the way it faces, so winding is
    /// never guessed. Points are placed through <see cref="place"/>.</summary>
    public sealed class KitMesh
    {
        const string Atlas = "Assets/CozyQuest/Imported/KayKit/Adventurers/Characters/barbarian_texture.png";
        static Texture2D atlas;
        /// <summary>A swatch of the Barbarian's 8 x 4 gradient atlas, from its light top (0) to its dark foot (1), sRGB. The
        /// pack uses about the top tenth to the lowest fifth of each swatch, and so does this.</summary>
        public static Color Swatch(int cell, float t)
        {
            if (!atlas)
            {
                atlas = new Texture2D(2, 2, TextureFormat.RGBA32, false) { hideFlags = HideFlags.HideAndDontSave };
                atlas.LoadImage(System.IO.File.ReadAllBytes(Atlas));
            }
            int col = cell % 8, row = cell / 8;
            float within = Mathf.Lerp(.1f, .8f, Mathf.Clamp01(t));
            return atlas.GetPixelBilinear((col + .5f) / 8f, 1f - (row + within) / 4f);
        }

        public Matrix4x4 place = Matrix4x4.identity;
        /// <summary>Faces meeting at up to this many degrees are shaded as one soft surface.</summary>
        public float crease = 50f;
        readonly List<Vector3> corners = new List<Vector3>();
        readonly List<Color> colours = new List<Color>();
        readonly List<Vector3> kept = new List<Vector3>();
        int piece;

        public KitMesh At(Matrix4x4 matrix) { place = matrix; return this; }
        public KitMesh At(Vector3 position, Quaternion rotation) => At(Matrix4x4.TRS(position, rotation, Vector3.one));

        // ---- Faces. Points are in the local space `place` maps from; `outward` is the way the face looks.
        public void Tri(Vector3 a, Vector3 b, Vector3 c, Vector3 outward)
        {
            a = place.MultiplyPoint3x4(a); b = place.MultiplyPoint3x4(b); c = place.MultiplyPoint3x4(c);
            Vector3 facing = place.MultiplyVector(outward);
            if (Vector3.Cross(b - a, c - a).sqrMagnitude < 1e-14f) return;
            if (Vector3.Dot(Vector3.Cross(b - a, c - a), facing) < 0f) (b, c) = (c, b);
            corners.Add(a); corners.Add(b); corners.Add(c);
            for (int i = 0; i < 3; i++) { colours.Add(Color.white); kept.Add(Vector3.zero); }
        }
        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 outward) { Tri(a, b, c, outward); Tri(a, c, d, outward); }

        /// <summary>Paints every face added since the last piece.</summary>
        public void Paint(KitPaint paint)
        {
            Vector3 light = paint.light.sqrMagnitude > 1e-6f ? paint.light.normalized : Vector3.up;
            float low = float.MaxValue, high = float.MinValue;
            for (int i = piece; i < corners.Count; i++) { float d = Vector3.Dot(corners[i], light); low = Mathf.Min(low, d); high = Mathf.Max(high, d); }
            for (int i = piece; i < corners.Count; i++)
            {
                float t = high - low > 1e-5f ? (high - Vector3.Dot(corners[i], light)) / (high - low) : .5f;
                Color c = paint.swatch >= 0 ? Swatch(paint.swatch, t) : Color.Lerp(paint.top.Value, paint.bottom.Value, t);
                c = c.linear; c.a = paint.gloss;
                colours[i] = c;
            }
            piece = corners.Count;
        }

        // ---- Shapes.
        /// <summary>A slab: <paramref name="outline"/> in the local x-y plane, <paramref name="depth"/> thick along z, its
        /// edges bevelled by <paramref name="bevel"/> (so they catch the light softly, as the pack's do).</summary>
        public void Slab(Vector2[] outline, float depth, float bevel, KitPaint paint)
        {
            var o = new List<Vector2>(outline);
            if (Area(o) < 0f) o.Reverse();
            int n = o.Count;
            bevel = Mathf.Min(bevel, depth * .45f);
            Vector2[] inset = Inset(o, bevel);
            float front = depth * .5f, side = depth * .5f - bevel;
            Vector3 P(Vector2 p, float z) => new Vector3(p.x, p.y, z);
            foreach (int[] t in EarClip(inset))
            {
                Tri(P(inset[t[0]], front), P(inset[t[1]], front), P(inset[t[2]], front), Vector3.forward);
                Tri(P(inset[t[0]], -front), P(inset[t[1]], -front), P(inset[t[2]], -front), Vector3.back);
            }
            for (int i = 0; i < n; i++)
            {
                int j = (i + 1) % n;
                Vector2 d = o[j] - o[i];
                Vector3 edge = new Vector3(d.y, -d.x, 0f).normalized;
                Quad(P(inset[i], front), P(inset[j], front), P(o[j], side), P(o[i], side), edge + Vector3.forward);
                if (side > 1e-5f) Quad(P(o[i], side), P(o[j], side), P(o[j], -side), P(o[i], -side), edge);
                Quad(P(o[i], -side), P(o[j], -side), P(inset[j], -front), P(inset[i], -front), edge + Vector3.back);
            }
            Paint(paint);
        }
        /// <summary>A bevelled box.</summary>
        public void Box(Vector3 centre, Vector3 size, float bevel, Quaternion turn, KitPaint paint)
        {
            Matrix4x4 was = place;
            place = was * Matrix4x4.TRS(centre, turn, Vector3.one);
            float x = size.x * .5f, y = size.y * .5f;
            Slab(new[]{ new Vector2(-x, -y), new Vector2(x, -y), new Vector2(x, y), new Vector2(-x, y) }, size.z, bevel, paint);
            place = was;
        }
        public void Box(Vector3 centre, Vector3 size, float bevel, KitPaint paint) => Box(centre, size, bevel, Quaternion.identity, paint);
        /// <summary>A surface turned about the local y axis, bottom to top; x is the radius. A zero radius closes an end.</summary>
        public void Lathe(Vector2[] profile, int sides, KitPaint paint, float turn = 0f, bool inside = false)
        {
            var ring = new Vector3[profile.Length, sides];
            for (int r = 0; r < profile.Length; r++)
                for (int s = 0; s < sides; s++)
                {
                    float a = (s + turn) * Mathf.PI * 2f / sides;
                    ring[r, s] = new Vector3(Mathf.Cos(a) * profile[r].x, profile[r].y, Mathf.Sin(a) * profile[r].x);
                }
            for (int r = 0; r < profile.Length - 1; r++)
            {
                Vector2 d = profile[r + 1] - profile[r];
                for (int s = 0; s < sides; s++)
                {
                    int u = (s + 1) % sides;
                    float a = (s + .5f + turn) * Mathf.PI * 2f / sides;
                    Vector3 radial = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                    Vector3 outward = radial * d.y - Vector3.up * d.x;
                    if (outward.sqrMagnitude < 1e-10f) outward = radial;
                    if (inside) outward = -outward;
                    if (profile[r].x < 1e-5f) Tri(ring[r, s], ring[r + 1, s], ring[r + 1, u], outward);
                    else if (profile[r + 1].x < 1e-5f) Tri(ring[r, s], ring[r + 1, s], ring[r, u], outward);
                    else Quad(ring[r, s], ring[r, u], ring[r + 1, u], ring[r + 1, s], outward);
                }
            }
            Paint(paint);
        }
        /// <summary>A tube along a spine, <paramref name="sides"/> faces round, its radius along it (0 to 1).</summary>
        public void Tube(Vector3[] spine, Func<float, float> radius, int sides, KitPaint paint, bool caps = true, float turn = 0f)
        {
            int count = spine.Length;
            var ring = new Vector3[count, sides];
            var round = new Vector3[count, sides];
            Vector3 first = (spine[1] - spine[0]).normalized;
            Vector3 normal = Vector3.Cross(first, Mathf.Abs(first.y) < .9f ? Vector3.up : Vector3.right).normalized;
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)(count - 1);
                Vector3 tangent = (spine[Mathf.Min(i + 1, count - 1)] - spine[Mathf.Max(i - 1, 0)]).normalized;
                normal = Vector3.Cross(Vector3.Cross(tangent, normal), tangent).normalized;
                Vector3 binormal = Vector3.Cross(normal, tangent);
                for (int s = 0; s < sides; s++)
                {
                    float a = (s + turn) * Mathf.PI * 2f / sides;
                    round[i, s] = normal * Mathf.Cos(a) + binormal * Mathf.Sin(a);
                    ring[i, s] = spine[i] + round[i, s] * radius(t);
                }
            }
            for (int i = 0; i < count - 1; i++)
                for (int s = 0; s < sides; s++)
                {
                    int u = (s + 1) % sides;
                    Quad(ring[i, s], ring[i, u], ring[i + 1, u], ring[i + 1, s], round[i, s] + round[i, u] + round[i + 1, s] + round[i + 1, u]);
                }
            if (caps)
            {
                Vector3 back = spine[0] - spine[1], ahead = spine[count - 1] - spine[count - 2];
                for (int s = 0; s < sides; s++)
                {
                    int u = (s + 1) % sides;
                    Tri(spine[0], ring[0, s], ring[0, u], back);
                    Tri(spine[count - 1], ring[count - 1, s], ring[count - 1, u], ahead);
                }
            }
            Paint(paint);
        }
        /// <summary>Another mesh's faces (a piece of the pack itself), already coloured (linear) and shaded.</summary>
        public void Import(Mesh mesh, Matrix4x4 transform)
        {
            Vector3[] v = mesh.vertices, n = mesh.normals; Color[] c = mesh.colors; int[] t = mesh.triangles;
            Matrix4x4 at = place * transform, turn = at.inverse.transpose;
            for (int i = 0; i < t.Length; i++)
            {
                corners.Add(at.MultiplyPoint3x4(v[t[i]]));
                kept.Add(turn.MultiplyVector(n[t[i]]).normalized);
                colours.Add(c.Length > 0 ? c[t[i]] : Color.white);
            }
            if (at.determinant < 0f)
                for (int i = corners.Count - t.Length; i < corners.Count; i += 3) { (corners[i + 1], corners[i + 2]) = (corners[i + 2], corners[i + 1]); (kept[i + 1], kept[i + 2]) = (kept[i + 2], kept[i + 1]); (colours[i + 1], colours[i + 2]) = (colours[i + 2], colours[i + 1]); }
            piece = corners.Count;
        }

        /// <summary>The mesh: soft where faces meet gently, sharp at corners, vertices shared where they can be.</summary>
        public Mesh Build(string name)
        {
            int count = corners.Count;
            var face = new Vector3[count / 3];
            for (int f = 0; f < face.Length; f++) face[f] = Vector3.Cross(corners[f * 3 + 1] - corners[f * 3], corners[f * 3 + 2] - corners[f * 3]);
            var at = new Dictionary<Vector3Int, List<int>>();
            Vector3Int Key(Vector3 p) => new Vector3Int(Mathf.RoundToInt(p.x * 20000f), Mathf.RoundToInt(p.y * 20000f), Mathf.RoundToInt(p.z * 20000f));
            for (int i = 0; i < count; i++)
            {
                if (!at.TryGetValue(Key(corners[i]), out List<int> list)) at[Key(corners[i])] = list = new List<int>();
                list.Add(i);
            }
            float soft = Mathf.Cos(crease * Mathf.Deg2Rad);
            var vertices = new List<Vector3>(); var normals = new List<Vector3>(); var paints = new List<Color>(); var triangles = new List<int>();
            var shared = new Dictionary<(Vector3Int, Vector3Int, Color), int>();
            for (int i = 0; i < count; i++)
            {
                Vector3 normal = kept[i];
                if (normal == Vector3.zero)
                {
                    // Made unit by hand: Unity's `normalized` gives zero under 1e-5, which a tiny face is, and a zero normal
                    // lights as not-a-number (a white blaze under bloom).
                    Vector3 own = Unit(face[i / 3]), sum = Vector3.zero, all = Vector3.zero;
                    foreach (int j in at[Key(corners[i])])
                    {
                        if (kept[j] != Vector3.zero) continue;
                        all += face[j / 3];
                        if (own != Vector3.zero && Vector3.Dot(Unit(face[j / 3]), own) >= soft) sum += face[j / 3];
                    }
                    normal = Unit(sum);
                    if (normal == Vector3.zero) normal = own != Vector3.zero ? own : Unit(all);
                    if (normal == Vector3.zero) normal = Vector3.up;
                }
                var key = (Key(corners[i]), new Vector3Int(Mathf.RoundToInt(normal.x * 1000f), Mathf.RoundToInt(normal.y * 1000f), Mathf.RoundToInt(normal.z * 1000f)), colours[i]);
                if (!shared.TryGetValue(key, out int index))
                {
                    index = shared[key] = vertices.Count;
                    vertices.Add(corners[i]); normals.Add(normal); paints.Add(colours[i]);
                }
                triangles.Add(index);
            }
            var mesh = new Mesh { name = name };
            mesh.SetVertices(vertices); mesh.SetNormals(normals); mesh.SetColors(paints); mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        static Vector3 Unit(Vector3 v) { float m = v.magnitude; return m > 1e-20f ? v / m : Vector3.zero; }

        // ---- Outlines.
        static float Area(List<Vector2> p)
        {
            float a = 0f;
            for (int i = 0; i < p.Count; i++) { Vector2 q = p[i], r = p[(i + 1) % p.Count]; a += q.x * r.y - r.x * q.y; }
            return a * .5f;
        }
        // Each corner of an anticlockwise outline moved in by `by` (a sharp corner no further than three times that).
        static Vector2[] Inset(List<Vector2> p, float by)
        {
            int n = p.Count;
            var inset = new Vector2[n];
            for (int i = 0; i < n; i++)
            {
                Vector2 a = (p[i] - p[(i + n - 1) % n]).normalized, b = (p[(i + 1) % n] - p[i]).normalized;
                Vector2 na = new Vector2(-a.y, a.x), nb = new Vector2(-b.y, b.x), bisector = (na + nb).normalized;
                if (bisector.sqrMagnitude < 1e-6f) bisector = na;
                inset[i] = p[i] + bisector * Mathf.Min(by / Mathf.Max(Vector2.Dot(bisector, na), .33f), by * 3f);
            }
            return inset;
        }
        // Triangles filling a simple anticlockwise outline.
        static List<int[]> EarClip(Vector2[] p)
        {
            var left = new List<int>(); for (int i = 0; i < p.Length; i++) left.Add(i);
            var result = new List<int[]>();
            int guard = 0;
            while (left.Count > 3 && guard++ < 1000)
            {
                bool clipped = false;
                for (int k = 0; k < left.Count; k++)
                {
                    int a = left[(k + left.Count - 1) % left.Count], b = left[k], c = left[(k + 1) % left.Count];
                    Vector2 ab = p[b] - p[a], bc = p[c] - p[b];
                    if (ab.x * bc.y - ab.y * bc.x <= 1e-9f) continue;
                    bool inside = false;
                    foreach (int o in left)
                        if (o != a && o != b && o != c && InTriangle(p[o], p[a], p[b], p[c])) { inside = true; break; }
                    if (inside) continue;
                    result.Add(new[]{ a, b, c }); left.RemoveAt(k); clipped = true; break;
                }
                if (!clipped) break;
            }
            if (left.Count >= 3) for (int k = 1; k < left.Count - 1; k++) result.Add(new[]{ left[0], left[k], left[k + 1] });
            return result;
        }
        static bool InTriangle(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
        {
            float Side(Vector2 q, Vector2 r, Vector2 s) => (r.x - q.x) * (s.y - q.y) - (r.y - q.y) * (s.x - q.x);
            return Side(a, b, p) >= 0f && Side(b, c, p) >= 0f && Side(c, a, p) >= 0f;
        }
    }
}
