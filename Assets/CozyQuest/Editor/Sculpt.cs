using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace CozyQuest.Editor
{
    // A small vertex-coloured modelling kit. Every part is appended to one mesh, so a finished prop is a single
    // draw call. Colours are authored in sRGB; vertex alpha is how glossy that part is in the Storybook lit shader.
    public sealed class Sculpt
    {
        readonly List<Vector3> vertices = new List<Vector3>();
        readonly List<Color> colors = new List<Color>();
        readonly List<int> triangles = new List<int>();
        readonly List<BoneWeight> weights = new List<BoneWeight>();
        bool skinned;
        // Where the next part goes. Compose with `root * Matrix4x4.TRS(...)` for parts of parts.
        public Matrix4x4 place = Matrix4x4.identity;
        public int VertexCount => vertices.Count;
        /// <summary>Bone weights for the points added from now on, from where each lands (after `place`). Set it and the
        /// built mesh carries weights for a SkinnedMeshRenderer; points added while it is null go wholly to bone 0.</summary>
        public Func<Vector3, BoneWeight> Skin;

        public static Color Hex(string hex, float gloss = 0f)
        {
            ColorUtility.TryParseHtmlString("#" + hex, out var color);
            color.a = gloss; return color;
        }
        public static Color Shade(Color color, float amount) => new Color(color.r * amount, color.g * amount, color.b * amount, color.a);
        public static Color Mix(Color a, Color b, float t) => Color.Lerp(a, b, t);
        // A rounded 0-1-0 swell for leaf and petal widths. Sine dips a hair below zero at the ends, so clamp before the power.
        public static float Arch(float t, float power = 1f) => Mathf.Pow(Mathf.Max(0f, Mathf.Sin(Mathf.PI * Mathf.Clamp01(t))), power);
        public static Vector3[] Curve(Vector3 a, Vector3 b, Vector3 c, int count)
        {
            var points = new Vector3[count];
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)(count - 1), u = 1 - t;
                points[i] = u * u * a + 2 * u * t * b + t * t * c;
            }
            return points;
        }

        public Sculpt At(Matrix4x4 matrix) { place = matrix; return this; }
        public Sculpt At(Vector3 position, Quaternion rotation, Vector3 scale) => At(Matrix4x4.TRS(position, rotation, scale));
        public Sculpt At(Vector3 position, Quaternion rotation) => At(Matrix4x4.TRS(position, rotation, Vector3.one));
        public Sculpt At(Vector3 position) => At(Matrix4x4.Translate(position));

        public int Point(Vector3 position, Color color)
        {
            Vector3 at = place.MultiplyPoint3x4(position);
            vertices.Add(at); colors.Add(color);
            skinned |= Skin != null;
            weights.Add(Skin != null ? Skin(at) : new BoneWeight { weight0 = 1f });
            return vertices.Count - 1;
        }
        public void Triangle(int a, int b, int c) { triangles.Add(a); triangles.Add(b); triangles.Add(c); }
        public void Quad(int a, int b, int c, int d) { Triangle(a, b, c); Triangle(a, c, d); }
        public void Facet(Vector3 a, Vector3 b, Vector3 c, Color color) => Triangle(Point(a, color), Point(b, color), Point(c, color));

        // A surface of revolution about local Y, bottom to top. x is the radius, y the height. A zero radius closes the end.
        public void Lathe(Vector2[] profile, int sides, Func<float, float, Color> paint, float wobble = 0f, int seed = 0) => Lathe(profile, sides, paint, null, wobble, seed);
        // The same, with each point raised by lift(along, angle): a brim that waves or turns up at the back.
        public void Lathe(Vector2[] profile, int sides, Func<float, float, Color> paint, Func<float, float, float> lift, float wobble = 0f, int seed = 0)
        {
            var rng = new System.Random(seed);
            var dent = new float[sides];
            for (int s = 0; s < sides; s++) dent[s] = 1f + wobble * ((float)rng.NextDouble() * 2f - 1f);
            var ids = new int[profile.Length, sides];
            for (int r = 0; r < profile.Length; r++)
            {
                float along = r / (float)(profile.Length - 1);
                if (profile[r].x < 1e-5f)
                {
                    int pole = Point(new Vector3(0, profile[r].y, 0), paint(along, 0));
                    for (int s = 0; s < sides; s++) ids[r, s] = pole;
                    continue;
                }
                for (int s = 0; s < sides; s++)
                {
                    float angle = s * Mathf.PI * 2f / sides;
                    float y = profile[r].y + (lift != null ? lift(along, angle) : 0f);
                    ids[r, s] = Point(new Vector3(Mathf.Cos(angle) * profile[r].x * dent[s], y, Mathf.Sin(angle) * profile[r].x * dent[s]), paint(along, angle));
                }
            }
            for (int r = 0; r < profile.Length - 1; r++)
                for (int s = 0; s < sides; s++)
                {
                    int n = (s + 1) % sides;
                    if (ids[r, s] == ids[r, n]) Triangle(ids[r, s], ids[r + 1, s], ids[r + 1, n]);
                    else if (ids[r + 1, s] == ids[r + 1, n]) Triangle(ids[r, s], ids[r + 1, s], ids[r, n]);
                    else Quad(ids[r, s], ids[r + 1, s], ids[r + 1, n], ids[r, n]);
                }
        }

        // A round tube along a spine, with a radius for each point along it.
        public void Tube(Vector3[] spine, Func<float, float> radius, int sides, Func<float, Color> paint, bool caps = true)
        {
            int count = spine.Length;
            var rings = new int[count, sides];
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
                    float angle = s * Mathf.PI * 2f / sides;
                    rings[i, s] = Point(spine[i] + (normal * Mathf.Cos(angle) + binormal * Mathf.Sin(angle)) * radius(t), paint(t));
                }
            }
            for (int i = 0; i < count - 1; i++)
                for (int s = 0; s < sides; s++) Quad(rings[i, s], rings[i + 1, s], rings[i + 1, (s + 1) % sides], rings[i, (s + 1) % sides]);
            if (!caps) return;
            int bottom = Point(spine[0], paint(0)), top = Point(spine[count - 1], paint(1));
            for (int s = 0; s < sides; s++)
            {
                Triangle(bottom, rings[0, s], rings[0, (s + 1) % sides]);
                Triangle(top, rings[count - 1, (s + 1) % sides], rings[count - 1, s]);
            }
        }

        // A crisp, flat-shaded box.
        public void Block(Vector3 centre, Vector3 size, Color color) => Block(centre, size, Quaternion.identity, color);
        public void Block(Vector3 centre, Vector3 size, Quaternion rotation, Color color)
        {
            Vector3 C(float x, float y, float z) => centre + rotation * Vector3.Scale(new Vector3(x, y, z), size * .5f);
            void Face(Vector3 a, Vector3 b, Vector3 c, Vector3 d) => Quad(Point(a, color), Point(b, color), Point(c, color), Point(d, color));
            Face(C(1, -1, -1), C(1, 1, -1), C(1, 1, 1), C(1, -1, 1));
            Face(C(-1, -1, 1), C(-1, 1, 1), C(-1, 1, -1), C(-1, -1, -1));
            Face(C(-1, 1, -1), C(-1, 1, 1), C(1, 1, 1), C(1, 1, -1));
            Face(C(-1, -1, -1), C(1, -1, -1), C(1, -1, 1), C(-1, -1, 1));
            Face(C(1, -1, 1), C(1, 1, 1), C(-1, 1, 1), C(-1, -1, 1));
            Face(C(-1, -1, -1), C(-1, 1, -1), C(1, 1, -1), C(1, -1, -1));
        }

        // A smooth, slightly irregular ellipsoid. paint receives the unit direction from the centre.
        public void Blob(Vector3 centre, Vector3 radius, int segments, int rings, System.Random rng, Func<Vector3, Color> paint, float dent = .08f)
        {
            int top = Point(centre + Vector3.up * radius.y, paint(Vector3.up));
            int first = VertexCount;
            for (int r = 1; r < rings; r++)
            {
                float polar = Mathf.PI * r / rings;
                for (int i = 0; i < segments; i++)
                {
                    float around = Mathf.PI * 2f * i / segments;
                    Vector3 unit = new Vector3(Mathf.Sin(polar) * Mathf.Cos(around), Mathf.Cos(polar), Mathf.Sin(polar) * Mathf.Sin(around));
                    float bump = 1f + dent * ((float)rng.NextDouble() * 2f - 1f);
                    Point(centre + Vector3.Scale(unit, radius) * bump, paint(unit));
                }
            }
            int bottom = Point(centre - Vector3.up * radius.y, paint(Vector3.down));
            for (int i = 0; i < segments; i++) Triangle(top, first + (i + 1) % segments, first + i);
            for (int r = 0; r < rings - 2; r++)
                for (int i = 0; i < segments; i++)
                {
                    int n = (i + 1) % segments;
                    Quad(first + r * segments + i, first + r * segments + n, first + (r + 1) * segments + n, first + (r + 1) * segments + i);
                }
            int last = first + (rings - 2) * segments;
            for (int i = 0; i < segments; i++) Triangle(bottom, last + i, last + (i + 1) % segments);
        }

        // A rounded box: a superellipsoid that is squarer as `square` grows (2 is an ellipsoid). paint receives the
        // unit direction from the centre, so a flap or a seam can be coloured by which face it is on.
        public void Pillow(Vector3 centre, Vector3 half, float square, int segments, int rings, Func<Vector3, Color> paint)
        {
            float e = 2f / square;
            Vector3 Map(Vector3 unit) => centre + Vector3.Scale(new Vector3(Squash(unit.x, e), Squash(unit.y, e), Squash(unit.z, e)), half);
            int top = Point(Map(Vector3.up), paint(Vector3.up));
            int first = VertexCount;
            for (int r = 1; r < rings; r++)
            {
                float polar = Mathf.PI * r / rings;
                for (int i = 0; i < segments; i++)
                {
                    float around = Mathf.PI * 2f * i / segments;
                    Vector3 unit = new Vector3(Mathf.Sin(polar) * Mathf.Cos(around), Mathf.Cos(polar), Mathf.Sin(polar) * Mathf.Sin(around));
                    Point(Map(unit), paint(unit));
                }
            }
            int bottom = Point(Map(Vector3.down), paint(Vector3.down));
            for (int i = 0; i < segments; i++) Triangle(top, first + (i + 1) % segments, first + i);
            for (int r = 0; r < rings - 2; r++)
                for (int i = 0; i < segments; i++)
                {
                    int n = (i + 1) % segments;
                    Quad(first + r * segments + i, first + r * segments + n, first + (r + 1) * segments + n, first + (r + 1) * segments + i);
                }
            int last = first + (rings - 2) * segments;
            for (int i = 0; i < segments; i++) Triangle(bottom, last + i, last + (i + 1) % segments);
        }
        static float Squash(float v, float e) => Mathf.Sign(v) * Mathf.Pow(Mathf.Abs(v), e);

        // A leaf blade along a curved spine, facing roughly `up`. width(t) is the half width from base (0) to tip (1),
        // cup lifts the edges towards the face, and paint(t, edge) colours it from the midrib (0) out to the rim (1).
        // Both sides are built, so a leaf reads from any angle.
        public void Leaf(Vector3[] spine, Vector3 up, Func<float, float> width, float cup, Func<float, float, Color> paint, float ridge = 0f)
        {
            const int across = 5;
            int count = spine.Length;
            var front = new int[count, across]; var back = new int[count, across];
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)(count - 1);
                Vector3 tangent = (spine[Mathf.Min(i + 1, count - 1)] - spine[Mathf.Max(i - 1, 0)]).normalized;
                Vector3 side = Vector3.Cross(up, tangent).normalized;
                Vector3 face = Vector3.Cross(tangent, side).normalized;
                float w = width(t);
                for (int k = 0; k < across; k++)
                {
                    float s = k / (float)(across - 1) * 2f - 1f;
                    Vector3 p = spine[i] + side * (s * w) + face * (cup * w * s * s + (k == across / 2 ? ridge * w : 0f));
                    Color color = paint(t, Mathf.Abs(s));
                    front[i, k] = Point(p, color); back[i, k] = Point(p, color);
                }
            }
            for (int i = 0; i < count - 1; i++)
                for (int k = 0; k < across - 1; k++)
                {
                    Quad(front[i, k], front[i + 1, k], front[i + 1, k + 1], front[i, k + 1]);
                    Quad(back[i, k], back[i, k + 1], back[i + 1, k + 1], back[i + 1, k]);
                }
        }

        public Mesh Build(string name)
        {
            foreach (Vector3 p in vertices)
                if (float.IsNaN(p.x) || float.IsNaN(p.y) || float.IsNaN(p.z)) { Debug.LogError("CozyQuest: " + name + " has an invalid vertex."); break; }
            var mesh = new Mesh { name = name };
            if (vertices.Count > 65000) mesh.indexFormat = IndexFormat.UInt32;
            mesh.SetVertices(vertices);
            var linear = new List<Color>(colors.Count);
            foreach (Color color in colors) linear.Add(color.linear);
            mesh.SetColors(linear);
            mesh.SetTriangles(triangles, 0);
            if (skinned) mesh.boneWeights = weights.ToArray();
            mesh.RecalculateNormals(); mesh.RecalculateBounds();
            return mesh;
        }
    }
}
