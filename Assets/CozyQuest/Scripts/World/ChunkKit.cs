using System;
using UnityEngine;

namespace CozyQuest
{
    /// <summary>What streamed chunks are made from: a handful of tree, bush, flower and rock models, baked in the editor
    /// in the storybook style, and the materials the village itself uses. Each chunk combines them into a few meshes.</summary>
    [CreateAssetMenu(menuName = "CozyQuest/Chunk kit")]
    public sealed class ChunkKit : ScriptableObject
    {
        [Tooltip("Standing trees, their origin at the foot of the trunk.")] public Mesh[] trees = Array.Empty<Mesh>();
        [Tooltip("How tall each tree is, for its collider.")] public float[] treeHeights = Array.Empty<float>();
        public Mesh stump;
        [Tooltip("The same trees, a handful of faces each, for chunks seen from afar.")] public Mesh[] farTrees = Array.Empty<Mesh>();
        public Mesh[] bushes = Array.Empty<Mesh>();
        public Mesh[] flowers = Array.Empty<Mesh>();
        [Tooltip("Tufts of tall grass, drifting over open ground; the sickle cuts them with the grass.")] public Mesh[] tufts = Array.Empty<Mesh>();
        [Tooltip("A few pebbles, drawn with the rocks.")] public Mesh[] pebbles = Array.Empty<Mesh>();
        public Mesh[] rocks = Array.Empty<Mesh>();
        [Tooltip("The wild berry bushes laden with berries, one for each kind in Berries.All, in that order.")] public Mesh[] berryBushes = Array.Empty<Mesh>();
        [Tooltip("The same bushes bare: picked, or out of season.")] public Mesh[] berryBare = Array.Empty<Mesh>();
        [Tooltip("Eight-metre squares of grass blades, centred on the origin, vertex-coloured.")] public Mesh[] grassTiles = Array.Empty<Mesh>();
        [Tooltip("The ground, vertex-coloured, taking the season.")] public Material ground;
        [Tooltip("The grass carpet and wildflowers, vertex-coloured, taking the season.")] public Material grass;
        [Tooltip("Trees, stumps and bushes. Thins out between the camera and the wanderer, so the woods never hide them.")] public Material flora;
        [Tooltip("Rocks.")] public Material stone;
    }
}
