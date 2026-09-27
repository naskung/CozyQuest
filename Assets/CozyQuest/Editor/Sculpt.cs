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
        /// <summary>Shading like the KayKit adventurers' pieces: above zero, faces meeting at up to this many degrees are
        /// shaded as one soft surface and sharper corners stay crisp, whether or not they share points. Zero smooths over
        /// shared points only, as before.</summary>
        public float crease;
        // ---- The Cozy Crafted Fantasy switches (Documentation/ART_DIRECTION.md), all off unless a builder turns them on:
        /// <summary>Above zero, a plain box is drawn with its edges cut off by this much (never a sharp default cube).</summary>
        public float bevel;
        /// <summary>Above zero, anything turned or tubed has between 6 and this many sides (chunky, soft forms).</summary>
        public int maxSides;
        /// <summary>Above zero, each part is shaded light at its top down to this much of its colour at its foot.</summary>
        public float grade;
        /// <summary>Above zero, each part's colour is nudged by up to this much, so no two boards or stones are alike.</summary>
        public float vary;
        /// <summary>Where the nudges come from, so a rebuild comes out the same.</summary>
        public int varySeed = 1;
        System.Random varyRng;
        int Sides(int sides) => maxSides > 0 ? Mathf.Clamp(sides, Mathf.Min(6, sides), maxSides) : sides;
        // The finish every part gets under the switches: a nudge of its colour, then its light-to-dark shading.
        void Finish(int from)
        {
            if (vary > 0f && from < vertices.Count)
            {
                varyRng ??= new System.Random(varySeed);
                float light = 1f + ((float)varyRng.NextDouble() * 2f - 1f) * vary, warm = ((float)varyRng.NextDouble() * 2f - 1f) * vary * .5f;
                for (int i = from; i < vertices.Count; i++)
                {
                    Color c = colors[i];
                    colors[i] = new Color(Mathf.Clamp01(c.r * light * (1f + warm)), Mathf.Clamp01(c.g * light), Mathf.Clamp01(c.b * light * (1f - warm)), c.a);
                }
            }
            // Flat things (a path, a board lying down, water) are left alone: the shading is for what stands up.
            if (grade > 0f)
            {
                float low = float.MaxValue, high = float.MinValue;
                for (int i = from; i < vertices.Count; i++) { low = Mathf.Min(low, vertices[i].y); high = Mathf.Max(high, vertices[i].y); }
                if (high - low >= .06f) Grade(from, grade);
            }
        }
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
            int finishFrom = VertexCount; sides = Sides(sides);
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
            Finish(finishFrom);
        }

        // A round tube along a spine, with a radius for each point along it.
        public void Tube(Vector3[] spine, Func<float, float> radius, int sides, Func<float, Color> paint, bool caps = true)
        {
            int finishFrom = VertexCount; sides = Sides(sides);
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
            if (!caps) { Finish(finishFrom); return; }
            int bottom = Point(spine[0], paint(0)), top = Point(spine[count - 1], paint(1));
            for (int s = 0; s < sides; s++)
            {
                Triangle(bottom, rings[0, s], rings[0, (s + 1) % sides]);
                Triangle(top, rings[count - 1, (s + 1) % sides], rings[count - 1, s]);
            }
            Finish(finishFrom);
        }

        /// <summary>A box with its edges and corners cut off at 45 degrees by <paramref name="bevel"/>, as the KayKit pieces
        /// are made (with <see cref="crease"/> the cuts shade softly into the faces).</summary>
        public void Chamfer(Vector3 half, float bevel, Color color)
        {
            int finishFrom = VertexCount;
            bevel = Mathf.Clamp(bevel, 0f, Mathf.Min(half.x, Mathf.Min(half.y, half.z)) * .9f);
            Vector3 b = new Vector3(half.x - bevel, half.y - bevel, half.z - bevel);
            bool mirrored = place.determinant < 0f;
            void Face(Vector3 outward, params Vector3[] p)
            {
                var id = new int[p.Length];
                for (int i = 0; i < p.Length; i++) id[i] = Point(p[i], color);
                bool flip = Vector3.Dot(Vector3.Cross(p[1] - p[0], p[2] - p[0]), outward) < 0f;
                if (mirrored) flip = !flip;
                for (int i = 1; i < p.Length - 1; i++) { if (flip) Triangle(id[0], id[i + 1], id[i]); else Triangle(id[0], id[i], id[i + 1]); }
            }
            // A face's corner, an edge's end and a corner's point, each on the side `s` of every axis.
            Vector3 On(int axis, Vector3 s) => axis == 0 ? new Vector3(s.x * half.x, s.y * b.y, s.z * b.z) : axis == 1 ? new Vector3(s.x * b.x, s.y * half.y, s.z * b.z) : new Vector3(s.x * b.x, s.y * b.y, s.z * half.z);
            for (int axis = 0; axis < 3; axis++)
                foreach (float side in new[]{ -1f, 1f })
                {
                    Vector3 n = Vector3.zero; n[axis] = side;
                    int u = (axis + 1) % 3, v = (axis + 2) % 3;
                    Vector3 S(float su, float sv) { Vector3 s = Vector3.zero; s[axis] = side; s[u] = su; s[v] = sv; return s; }
                    Face(n, On(axis, S(-1, -1)), On(axis, S(1, -1)), On(axis, S(1, 1)), On(axis, S(-1, 1)));
                    // The cut along the edge this face shares with the next axis round.
                    foreach (float other in new[]{ -1f, 1f })
                    {
                        Vector3 m = n; m[u] = other;
                        Vector3 s0 = Vector3.zero, s1 = Vector3.zero; s0[axis] = side; s0[u] = other; s0[v] = -1f; s1 = s0; s1[v] = 1f;
                        Face(m, On(axis, s0), On(axis, s1), On(u, s1), On(u, s0));
                    }
                }
            foreach (float x in new[]{ -1f, 1f }) foreach (float y in new[]{ -1f, 1f }) foreach (float z in new[]{ -1f, 1f })
            {
                var s = new Vector3(x, y, z);
                Face(s, On(0, s), On(1, s), On(2, s));
            }
            Finish(finishFrom);
        }
        /// <summary>Shades what was added since <paramref name="from"/> as the KayKit atlas does: its full colour at its top,
        /// darker towards its foot (to <paramref name="foot"/> of it).</summary>
        public void Grade(int from, float foot = .76f)
        {
            float low = float.MaxValue, high = float.MinValue;
            for (int i = from; i < vertices.Count; i++) { low = Mathf.Min(low, vertices[i].y); high = Mathf.Max(high, vertices[i].y); }
            if (high - low < 1e-5f) return;
            for (int i = from; i < vertices.Count; i++) colors[i] = Shade(colors[i], Mathf.Lerp(1.04f, foot, (high - vertices[i].y) / (high - low)));
        }

        // A crisp, flat-shaded box.
        public void Block(Vector3 centre, Vector3 size, Color color) => Block(centre, size, Quaternion.identity, color);
        public void Block(Vector3 centre, Vector3 size, Quaternion rotation, Color color)
        {
            if (bevel > 0f)
            {
                // Under the Cozy Crafted switches a box is never sharp: its edges are cut off, a little less on thin boards.
                Matrix4x4 was = place;
                place = was * Matrix4x4.TRS(centre, rotation, Vector3.one);
                float least = Mathf.Min(Mathf.Abs(size.x), Mathf.Min(Mathf.Abs(size.y), Mathf.Abs(size.z))) * .5f;
                Chamfer(new Vector3(Mathf.Abs(size.x), Mathf.Abs(size.y), Mathf.Abs(size.z)) * .5f, Mathf.Min(bevel, least * .45f), color);
                place = was;
                return;
            }
            int finishFrom = VertexCount;
            Vector3 C(float x, float y, float z) => centre + rotation * Vector3.Scale(new Vector3(x, y, z), size * .5f);
            void Face(Vector3 a, Vector3 b, Vector3 c, Vector3 d) => Quad(Point(a, color), Point(b, color), Point(c, color), Point(d, color));
            Face(C(1, -1, -1), C(1, 1, -1), C(1, 1, 1), C(1, -1, 1));
            Face(C(-1, -1, 1), C(-1, 1, 1), C(-1, 1, -1), C(-1, -1, -1));
            Face(C(-1, 1, -1), C(-1, 1, 1), C(1, 1, 1), C(1, 1, -1));
            Face(C(-1, -1, -1), C(1, -1, -1), C(1, -1, 1), C(-1, -1, 1));
            Face(C(1, -1, 1), C(1, 1, 1), C(-1, 1, 1), C(-1, -1, 1));
            Face(C(-1, -1, -1), C(-1, 1, -1), C(1, 1, -1), C(1, -1, -1));
            Finish(finishFrom);
        }

        // A smooth, slightly irregular ellipsoid. paint receives the unit direction from the centre.
        public void Blob(Vector3 centre, Vector3 radius, int segments, int rings, System.Random rng, Func<Vector3, Color> paint, float dent = .08f)
        {
            int finishFrom = VertexCount; segments = Sides(segments);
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
            Finish(finishFrom);
        }

        // A rounded box: a superellipsoid that is squarer as `square` grows (2 is an ellipsoid). paint receives the
        // unit direction from the centre, so a flap or a seam can be coloured by which face it is on.
        public void Pillow(Vector3 centre, Vector3 half, float square, int segments, int rings, Func<Vector3, Color> paint)
        {
            int finishFrom = VertexCount; segments = Sides(segments);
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
            Finish(finishFrom);
        }
        /// <summary>The vector made one long, or zero only when it truly has no length (no 1e-5 cut-off).</summary>
        static Vector3 Unit(Vector3 v) { float m = v.magnitude; return m > 1e-20f ? v / m : Vector3.zero; }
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
            if (crease > 0f && !skinned) return Creased(mesh);
            if (vertices.Count > 65000) mesh.indexFormat = IndexFormat.UInt32;
            mesh.SetVertices(vertices);
            var linear = new List<Color>(colors.Count);
            foreach (Color color in colors) linear.Add(color.linear);
            mesh.SetColors(linear);
            mesh.SetTriangles(triangles, 0);
            if (skinned) mesh.boneWeights = weights.ToArray();
            mesh.RecalculateNormals(); mesh.RecalculateBounds();
            MendNormals(mesh);
            return mesh;
        }
        // A point that lies only on faces of no size is given no normal, and a normal of no length lights as NaN (a black
        // spot that bloom spreads into a white blaze). Such a point takes the way of a face of its own that has a size, or
        // up when it has none.
        void MendNormals(Mesh mesh)
        {
            Vector3[] normals = mesh.normals;
            var bad = new HashSet<int>();
            for (int i = 0; i < normals.Length; i++) if (!(normals[i].sqrMagnitude > 1e-12f)) bad.Add(i);
            if (bad.Count == 0) return;
            for (int t = 0; t < triangles.Count && bad.Count > 0; t += 3)
            {
                Vector3 face = Unit(Vector3.Cross(vertices[triangles[t + 1]] - vertices[triangles[t]], vertices[triangles[t + 2]] - vertices[triangles[t]]));
                if (face == Vector3.zero) continue;
                for (int k = 0; k < 3; k++) if (bad.Remove(triangles[t + k])) normals[triangles[t + k]] = face;
            }
            foreach (int i in bad) normals[i] = Vector3.up;
            mesh.normals = normals;
        }
        // Each corner of each face gets the normal of the faces round its point that meet its own face at no more than
        // `crease` degrees; points are then shared again wherever position, normal and colour agree.
        Mesh Creased(Mesh mesh)
        {
            int faces = triangles.Count / 3;
            var face = new Vector3[faces];
            for (int f = 0; f < faces; f++)
                face[f] = Vector3.Cross(vertices[triangles[f * 3 + 1]] - vertices[triangles[f * 3]], vertices[triangles[f * 3 + 2]] - vertices[triangles[f * 3]]);
            Vector3Int Key(Vector3 p) => new Vector3Int(Mathf.RoundToInt(p.x * 20000f), Mathf.RoundToInt(p.y * 20000f), Mathf.RoundToInt(p.z * 20000f));
            var round = new Dictionary<Vector3Int, List<int>>();
            for (int c = 0; c < triangles.Count; c++)
            {
                Vector3Int key = Key(vertices[triangles[c]]);
                if (!round.TryGetValue(key, out List<int> list)) round[key] = list = new List<int>();
                list.Add(c / 3);
            }
            float soft = Mathf.Cos(crease * Mathf.Deg2Rad);
            var points = new List<Vector3>(); var normals = new List<Vector3>(); var linear = new List<Color>(); var indices = new List<int>();
            var shared = new Dictionary<(Vector3Int, Vector3Int, Color), int>();
            for (int c = 0; c < triangles.Count; c++)
            {
                // Unity's `normalized` gives zero for anything shorter than 1e-5, which a millimetre face is; a zero normal
                // lights as not-a-number and blooms into a white blaze. So the faces are made unit by hand, and a face with
                // no direction of its own takes the faces round it (or up, if nothing round it has one either).
                Vector3 at = vertices[triangles[c]], own = Unit(face[c / 3]), sum = Vector3.zero, all = Vector3.zero;
                foreach (int f in round[Key(at)])
                {
                    all += face[f];
                    if (own != Vector3.zero && Vector3.Dot(Unit(face[f]), own) >= soft) sum += face[f];
                }
                Vector3 normal = Unit(sum);
                if (normal == Vector3.zero) normal = own != Vector3.zero ? own : Unit(all);
                if (normal == Vector3.zero) normal = Vector3.up;
                Color colour = colors[triangles[c]].linear;
                var key = (Key(at), new Vector3Int(Mathf.RoundToInt(normal.x * 1000f), Mathf.RoundToInt(normal.y * 1000f), Mathf.RoundToInt(normal.z * 1000f)), colour);
                if (!shared.TryGetValue(key, out int index))
                {
                    index = shared[key] = points.Count;
                    points.Add(at); normals.Add(normal); linear.Add(colour);
                }
                indices.Add(index);
            }
            if (points.Count > 65000) mesh.indexFormat = IndexFormat.UInt32;
            mesh.SetVertices(points); mesh.SetNormals(normals); mesh.SetColors(linear); mesh.SetTriangles(indices, 0);
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
