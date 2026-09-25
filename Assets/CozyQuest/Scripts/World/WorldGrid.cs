using UnityEngine;

namespace CozyQuest
{
    /// <summary>The world's grid of chunks. Willowmere village is chunk (0, 0), centred on the world origin; chunk (x, z)
    /// covers world x from x·64 − 32 to x·64 + 32 (and the same for z). The world is 8 × 8 chunks, 512 × 512 m: chunk
    /// coordinates run from −4 to 3 each way. A chunk's id is fixed by its coordinates, so the world can grow by more
    /// zones later (new coordinates) without any existing id or save changing.</summary>
    public static class WorldGrid
    {
        public const float ChunkSize = 64f;
        /// <summary>The chunks that exist, each way (inclusive).</summary>
        public const int Min = -4, Max = 3;
        public const int Count = Max - Min + 1;
        public static readonly Vector2Int Village = Vector2Int.zero;
        /// <summary>The world's edge in metres: x and z both run from Low to High.</summary>
        public static float Low => Min * ChunkSize - ChunkSize * .5f;
        public static float High => Max * ChunkSize + ChunkSize * .5f;

        public static Vector2Int ChunkOf(Vector3 world) =>
            new Vector2Int(Mathf.FloorToInt((world.x + ChunkSize * .5f) / ChunkSize), Mathf.FloorToInt((world.z + ChunkSize * .5f) / ChunkSize));
        public static bool Exists(Vector2Int chunk) => chunk.x >= Min && chunk.x <= Max && chunk.y >= Min && chunk.y <= Max;
        /// <summary>Whether a point is inside the world, at least <paramref name="margin"/> metres from its edge.</summary>
        public static bool Inside(Vector3 world, float margin = 0f) =>
            world.x >= Low + margin && world.x <= High - margin && world.z >= Low + margin && world.z <= High - margin;
        public static Vector3 Centre(Vector2Int chunk) => new Vector3(chunk.x * ChunkSize, 0f, chunk.y * ChunkSize);
        public static Vector3 Corner(Vector2Int chunk) => Centre(chunk) - new Vector3(ChunkSize * .5f, 0f, ChunkSize * .5f);
        /// <summary>The chunk's stable id, as saves and resource ids use it.</summary>
        public static string Id(Vector2Int chunk) => "chunk_" + chunk.x + "_" + chunk.y;
        /// <summary>A resource's stable id: its chunk and its place in that chunk's layout.</summary>
        public static string ResourceId(Vector2Int chunk, string kind, int index) => Id(chunk) + "/" + kind + "_" + index;
        /// <summary>The seed a chunk's contents are grown from: the same chunk always grows the same.</summary>
        public static int Seed(Vector2Int chunk) => unchecked(chunk.x * 73856093 ^ chunk.y * 19349663 ^ 0x2F6B3A1);
        /// <summary>Chebyshev distance in chunks.</summary>
        public static int Distance(Vector2Int a, Vector2Int b) => Mathf.Max(Mathf.Abs(a.x - b.x), Mathf.Abs(a.y - b.y));
    }
}
