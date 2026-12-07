using System;
using UnityEngine;

namespace CozyQuest
{
    /// <summary>What streamed chunks are made from: a handful of tree, bush, flower, rock and woodland-floor models, baked
    /// in the editor (Kenney's CC0 nature models, recoloured into our palette: VillageBuilder.KenneyNature.cs), and the
    /// materials the village itself uses. Each chunk combines them into a few meshes.</summary>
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
        [Tooltip("The woodland floor, drawn with the trees: in this order, a fallen log, an old stump, red mushrooms, pale "
            + "mushrooms, a low stump and a fern (the last two the only ones out in the open). The log and stumps stand in the "
            + "way; the mushrooms and fern are walked through.")]
        public Mesh[] details = Array.Empty<Mesh>();
        /// <summary>Whether a woodland-floor piece stops the wanderer: the log and the stumps (see <see cref="details"/>).</summary>
        public static bool SolidDetail(int variant) => variant == 0 || variant == 1 || variant == 4;
        [Tooltip("The ground, vertex-coloured, taking the season.")] public Material ground;
        [Tooltip("The grass carpet and wildflowers, vertex-coloured, taking the season.")] public Material grass;
        [Tooltip("Trees, stumps and bushes. Thins out between the camera and the wanderer, so the woods never hide them.")] public Material flora;
        [Tooltip("Rocks.")] public Material stone;
        [Tooltip("The wide lands' rivers, lakes and pools (the vale's river water).")] public Material water;
        [Tooltip("Which family each tree is (0 broadleaf, 1 fir, 2 autumn-coloured, 3 bare and dark), for the kinds of land "
            + "(ChunkLayout.TreeFamily); empty: the first five broadleaves, the rest firs.")] public int[] treeFamily = Array.Empty<int>();
    }
}
