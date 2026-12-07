using UnityEngine;

namespace CozyQuest
{
    /// <summary>The world's grid of chunks. The grid's lines are fixed (chunk (x, z) covers world x from x·size − size/2 to
    /// x·size + size/2, and the same for z, so a chunk's id never moves), but how many chunks there are, and how big, is
    /// not: the <see cref="EnvironmentSystem"/> scans the scene for its ground (terrains, marked ground meshes, the
    /// streamed ground) and <see cref="Configure"/>s the grid to cover all of it, with the chunk size set in its
    /// Inspector. Until it has, the grid is the first world's: 8 × 8 chunks of 64 m round the village.</summary>
    public static class WorldGrid
    {
        public static float ChunkSize { get; private set; } = 64f;
        /// <summary>The chunks that exist, inclusive, each way.</summary>
        public static int MinX { get; private set; } = -4;
        public static int MaxX { get; private set; } = 3;
        public static int MinZ { get; private set; } = -4;
        public static int MaxZ { get; private set; } = 3;
        public static int CountX => MaxX - MinX + 1;
        public static int CountZ => MaxZ - MinZ + 1;
        /// <summary>Changes whenever the grid does, so what was worked out from the old one is let go.</summary>
        public static int Version { get; private set; }
        public static readonly Vector2Int Village = Vector2Int.zero;
        /// <summary>The world's edges in metres: the map as the scan found it (its ground's bounds), which the chunks cover
        /// (they may reach past it, where the wildwood rises).</summary>
        public static Rect Area { get; private set; } = Rect.MinMaxRect(-288f, -288f, 224f, 224f);
        public static float LowX => Area.xMin;
        public static float HighX => Area.xMax;
        public static float LowZ => Area.yMin;
        public static float HighZ => Area.yMax;

        /// <summary>Sets the grid: this chunk size, the chunks from <paramref name="min"/> to <paramref name="max"/>, and the
        /// world's edges (<paramref name="area"/>, inside those chunks).</summary>
        public static void Configure(float chunkSize, Vector2Int min, Vector2Int max, Rect area)
        {
            chunkSize = Mathf.Max(8f, chunkSize);
            if (Mathf.Approximately(chunkSize, ChunkSize) && min.x == MinX && min.y == MinZ && max.x == MaxX && max.y == MaxZ && area == Area) return;
            ChunkSize = chunkSize;
            MinX = Mathf.Min(min.x, max.x); MaxX = Mathf.Max(min.x, max.x); MinZ = Mathf.Min(min.y, max.y); MaxZ = Mathf.Max(min.y, max.y);
            Area = area;
            Version++;
        }
        /// <summary>The chunks a stretch of world falls in (every chunk it touches, so nothing of it is left out).</summary>
        public static void Covering(Rect area, out Vector2Int min, out Vector2Int max, float chunkSize)
        {
            int Low(float v) => Mathf.FloorToInt((v + chunkSize * .5f) / chunkSize);
            int High(float v) => Mathf.CeilToInt((v + chunkSize * .5f) / chunkSize) - 1;
            min = new Vector2Int(Low(area.xMin), Low(area.yMin));
            max = new Vector2Int(Mathf.Max(min.x, High(area.xMax)), Mathf.Max(min.y, High(area.yMax)));
        }

        public static Vector2Int ChunkOf(Vector3 world) =>
            new Vector2Int(Mathf.FloorToInt((world.x + ChunkSize * .5f) / ChunkSize), Mathf.FloorToInt((world.z + ChunkSize * .5f) / ChunkSize));
        public static bool Exists(Vector2Int chunk) => chunk.x >= MinX && chunk.x <= MaxX && chunk.y >= MinZ && chunk.y <= MaxZ;
        /// <summary>Whether a point is inside the world, at least <paramref name="margin"/> metres from its edge.</summary>
        public static bool Inside(Vector3 world, float margin = 0f) =>
            world.x >= LowX + margin && world.x <= HighX - margin && world.z >= LowZ + margin && world.z <= HighZ - margin;
        public static Vector3 Centre(Vector2Int chunk) => new Vector3(chunk.x * ChunkSize, 0f, chunk.y * ChunkSize);
        public static Vector3 Corner(Vector2Int chunk) => Centre(chunk) - new Vector3(ChunkSize * .5f, 0f, ChunkSize * .5f);
        public static Rect Bounds(Vector2Int chunk) { Vector3 c = Corner(chunk); return new Rect(c.x, c.z, ChunkSize, ChunkSize); }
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
