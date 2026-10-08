using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace CozyQuest
{
    /// <summary>What makes built things look made by hand rather than by a machine (2026-09-28; Manas: the buildings looked
    /// stiff and lifeless). <see cref="Bend"/>: walls lean and wander by a few centimetres and roofs sag and ripple by more,
    /// while nothing moves at the ground. The bend depends only on where a point is in the world, so blocks side by side,
    /// and the parts of one building, bend alike and never come apart. <see cref="WindowLight"/>: a copy of a mesh's glass
    /// that glows warm through the evening (the Window glow shader), each window lit and put out at an hour of its own.
    /// Used by the town's buildings (<see cref="TownModels"/>) and by what the hammer builds (<see cref="BuildWorld"/>).</summary>
    public static class Handmade
    {
        static readonly List<Vector3> points = new List<Vector3>(), normals = new List<Vector3>();
        static readonly List<Color32> colours = new List<Color32>();
        static readonly List<int> corners = new List<int>();

        // A smooth wave over the ground, about -1..1, of three crossing swells.
        static float Wave(float x, float z, float s) =>
            (Sine(x * .53f + z * .21f + s) + .8f * Sine(z * .47f - x * .29f + s * 1.7f) + .6f * Sine(x * .83f + z * .67f + s * 2.3f)) * (1f / 2.4f);
        // A sine good to a thousandth, several times quicker than Mathf.Sin (the town bends millions of points as it loads).
        static float Sine(float x)
        {
            x -= 6.2831853f * Mathf.Floor((x + 3.1415927f) * .15915494f);
            float y = 1.2732395f * x - .40528473f * x * Mathf.Abs(x);
            return .225f * (y * Mathf.Abs(y) - y) + y;
        }

        /// <summary>How far a point in the world is moved. Its height sets how much: a lean growing upwards, a gentle wander
        /// along walls, and a sag only well above the ground, where the roofs are.</summary>
        public static Vector3 Offset(Vector3 p)
        {
            float h = Mathf.Max(0f, p.y), x = p.x, z = p.z;
            float lean = .024f * h + .07f * Mathf.Clamp01((h - 2f) / 2.5f);
            float wander = .032f * Mathf.Clamp01(h / .5f + .3f);
            float sag = .24f * Mathf.SmoothStep(0f, 1f, (h - 1.7f) / 2.6f), ripple = .03f * Mathf.Clamp01(h / .5f);
            return new Vector3(
                lean * Wave(x * 1.2f, z * 1.2f, 1.3f) + wander * Wave(x * 3.1f + h * .9f, z * 2.7f, 4.1f),
                sag * Wave(x * 1.4f, z * 1.4f, 7.9f) + ripple * Wave(x * 3.3f, z * 3.3f, 3.7f),
                lean * Wave(z * 1.2f, x * 1.2f, 2.9f) + wander * Wave(z * 3.1f + h * .9f, x * 2.7f, 5.3f));
        }

        /// <summary>Bends a mesh whose points <paramref name="toWorld"/> takes into the world.</summary>
        public static void Bend(Mesh mesh, Matrix4x4 toWorld)
        {
            if (!mesh || mesh.vertexCount == 0) return;
            Matrix4x4 toLocal = toWorld.inverse;
            mesh.GetVertices(points);
            for (int i = 0; i < points.Count; i++) points[i] += toLocal.MultiplyVector(Offset(toWorld.MultiplyPoint3x4(points[i])));
            mesh.SetVertices(points);
            mesh.RecalculateBounds();
        }

        /// <summary>Glass as the build kits colour it: pale blue (A8D0DC, kept in linear space like every vertex colour, so
        /// about 100, 160, 184), gloss .9.</summary>
        public static bool IsGlass(Color32 c) => c.a >= 219 && c.a <= 240 && c.r > 70 && c.b > c.r + 40 && c.g > c.r + 30;

        /// <summary>Fills <paramref name="into"/> with the glass of <paramref name="source"/>, a hair in front of it. Each
        /// window's red and green hold two numbers of its own (from where it is), which the shader turns into the hours its
        /// light goes on and off. Returns whether there was any glass.</summary>
        public static bool WindowLight(Mesh source, Matrix4x4 toWorld, Mesh into)
        {
            into.Clear();
            if (!source || source.vertexCount == 0) return false;
            source.GetVertices(points); source.GetNormals(normals); source.GetColors(colours);
            if (colours.Count != points.Count || normals.Count != points.Count) return false;
            var p = new List<Vector3>(); var n = new List<Vector3>(); var c = new List<Color32>(); var t = new List<int>();
            for (int sub = 0; sub < source.subMeshCount; sub++)
            {
                source.GetTriangles(corners, sub);
                for (int i = 0; i < corners.Count; i += 3)
                {
                    int a = corners[i], b = corners[i + 1], d = corners[i + 2];
                    if (!IsGlass(colours[a]) || !IsGlass(colours[b]) || !IsGlass(colours[d])) continue;
                    // A pane is a fan round its middle, the first corner of each of its triangles: one window, one hash.
                    Vector3 middle = toWorld.MultiplyPoint3x4(points[a]);
                    uint hash = Hash(Mathf.RoundToInt(middle.x * 4f), Mathf.RoundToInt(middle.y * 4f), Mathf.RoundToInt(middle.z * 4f));
                    var tag = new Color32((byte)(hash & 255), (byte)((hash >> 8) & 255), (byte)((hash >> 16) & 255), 255);
                    foreach (int k in new[]{ a, b, d })
                    {
                        t.Add(p.Count);
                        p.Add(points[k] + normals[k] * .004f); n.Add(normals[k]); c.Add(tag);
                    }
                }
            }
            if (t.Count == 0) return false;
            into.indexFormat = p.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16;
            into.SetVertices(p); into.SetNormals(n); into.SetColors(c); into.SetTriangles(t, 0);
            into.RecalculateBounds();
            return true;
        }

        static uint Hash(int x, int y, int z)
        {
            unchecked
            {
                uint h = (uint)x * 73856093u ^ (uint)y * 19349663u ^ (uint)z * 83492791u;
                h ^= h >> 13; h *= 0x5bd1e995u; h ^= h >> 15;
                return h;
            }
        }
    }
}
