using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace CozyQuest
{
    /// <summary>A building (or a cluster of props) of the town, put together when it loads from models that already exist
    /// — the hammer's build kit blocks and the furniture catalogue's pieces — so the town adds nothing heavy to the
    /// project: it keeps only which model goes where. One mesh and one renderer each, in the craft material. Built in the
    /// editor too, so the town shows while the scene is edited (the built mesh is never saved).</summary>
    [ExecuteAlways]
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public sealed class TownModels : MonoBehaviour
    {
        [Serializable]
        public struct Piece
        {
            public Mesh mesh;
            public Vector3 at;
            public float yaw;
        }
        public Piece[] pieces = Array.Empty<Piece>();
        [Tooltip("A closed building's inside, in its own space: faces wholly within it are never seen (the inner faces of its "
            + "walls) and are left out. Zero size: nothing left out.")] public Bounds hollow;
        Mesh made;
        /// <summary>How many points the built mesh has (0 before it is built), for the checks.</summary>
        public int Vertices => made ? made.vertexCount : 0;

        void OnEnable() => Build();
        void OnDisable()
        {
            if (!made) return;
            var filter = GetComponent<MeshFilter>();
            if (filter && filter.sharedMesh == made) filter.sharedMesh = null;
            if (Application.isPlaying) Destroy(made); else DestroyImmediate(made);
            made = null;
        }
        public void Build()
        {
            var filter = GetComponent<MeshFilter>();
            if (!filter) return;
            var parts = new List<CombineInstance>(pieces.Length);
            foreach (Piece p in pieces)
                if (p.mesh && p.mesh.isReadable)
                    parts.Add(new CombineInstance { mesh = p.mesh, transform = Matrix4x4.TRS(p.at, Quaternion.Euler(0f, p.yaw, 0f), Vector3.one) });
            if (!made) made = new Mesh { name = name + " (put together)", hideFlags = HideFlags.DontSave, indexFormat = IndexFormat.UInt32 };
            else made.Clear();
            made.CombineMeshes(parts.ToArray(), true, true);
            if (hollow.size.sqrMagnitude > 0f) Hollow();
            made.RecalculateBounds();
            filter.sharedMesh = made;
        }
        // Leaves out every triangle whose middle is inside the hollow, and the points only they used.
        void Hollow()
        {
            Vector3[] points = made.vertices; Vector3[] normals = made.normals; Color32[] colours = made.colors32;
            int[] triangles = made.triangles;
            var keep = new List<int>(triangles.Length);
            for (int i = 0; i < triangles.Length; i += 3)
            {
                Vector3 middle = (points[triangles[i]] + points[triangles[i + 1]] + points[triangles[i + 2]]) / 3f;
                if (!hollow.Contains(middle)) { keep.Add(triangles[i]); keep.Add(triangles[i + 1]); keep.Add(triangles[i + 2]); }
            }
            var remap = new int[points.Length];
            for (int i = 0; i < remap.Length; i++) remap[i] = -1;
            var p = new List<Vector3>(points.Length); var n = new List<Vector3>(points.Length); var c = new List<Color32>(points.Length);
            bool hasNormals = normals.Length == points.Length, hasColours = colours.Length == points.Length;
            for (int i = 0; i < keep.Count; i++)
            {
                int old = keep[i];
                if (remap[old] < 0)
                {
                    remap[old] = p.Count; p.Add(points[old]);
                    if (hasNormals) n.Add(normals[old]);
                    if (hasColours) c.Add(colours[old]);
                }
                keep[i] = remap[old];
            }
            made.Clear();
            made.SetVertices(p);
            if (hasNormals) made.SetNormals(n);
            if (hasColours) made.SetColors(c);
            made.SetTriangles(keep, 0);
        }
    }
}
