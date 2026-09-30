using System.Collections.Generic;
using UnityEngine;

namespace CozyQuest
{
    /// <summary>What the environment knows of the map as the <see cref="EnvironmentSystem"/> last scanned it: every area
    /// (<see cref="EnvironmentArea"/>) as rectangles on the ground in a grid for quick lookups, the ground the scene brings
    /// itself (where the streamed chunks lay none), where the streamed ground is, and the terrains. <see cref="ChunkLayout"/>
    /// asks it, for every place something might grow, what is there and how near the nearest path, building or field is.</summary>
    public static class EnvironmentRules
    {
        public struct Shape { public EnvironmentAreaKind kind; public Rect rect; }
        const float Cell = 16f, Reach = 8f;
        static readonly List<Shape> shapes = new List<Shape>();
        static readonly Dictionary<Vector2Int, List<int>> grid = new Dictionary<Vector2Int, List<int>>();
        static readonly List<Rect> settlements = new List<Rect>(), ownGround = new List<Rect>();
        static readonly List<Terrain> terrains = new List<Terrain>();
        static readonly List<int> found = new List<int>();
        /// <summary>Where the streamed chunks lay ground of their own (flat, farmed and built on).</summary>
        public static Rect Streamed { get; private set; } = Rect.MinMaxRect(-288f, -288f, 224f, 224f);
        public static bool HasStreamed { get; private set; } = true;
        public static LayerMask GroundLayers { get; private set; } = ~0;
        /// <summary>Changes whenever the rules do, so layouts grown under the old ones are let go.</summary>
        public static int Version { get; private set; }
        public static IReadOnlyList<Shape> Shapes => shapes;
        public static IReadOnlyList<Rect> OwnGround => ownGround;

        public static void Load(List<Shape> areas, List<Rect> groundHoles, List<Terrain> terrainList, bool hasStreamed, Rect streamed, LayerMask groundLayers)
        {
            shapes.Clear(); grid.Clear(); settlements.Clear(); ownGround.Clear(); terrains.Clear();
            shapes.AddRange(areas); ownGround.AddRange(groundHoles); terrains.AddRange(terrainList);
            HasStreamed = hasStreamed; Streamed = streamed; GroundLayers = groundLayers;
            for (int i = 0; i < shapes.Count; i++)
            {
                Rect r = shapes[i].rect;
                if (shapes[i].kind == EnvironmentAreaKind.Settlement) { settlements.Add(r); continue; }
                int x0 = Mathf.FloorToInt((r.xMin - Reach) / Cell), x1 = Mathf.FloorToInt((r.xMax + Reach) / Cell);
                int z0 = Mathf.FloorToInt((r.yMin - Reach) / Cell), z1 = Mathf.FloorToInt((r.yMax + Reach) / Cell);
                for (int z = z0; z <= z1; z++) for (int x = x0; x <= x1; x++)
                {
                    var key = new Vector2Int(x, z);
                    if (!grid.TryGetValue(key, out List<int> list)) grid[key] = list = new List<int>();
                    list.Add(i);
                }
            }
            Version++;
        }

        static float Distance(Rect r, float x, float z)
        {
            float dx = Mathf.Max(r.xMin - x, 0f, x - r.xMax), dz = Mathf.Max(r.yMin - z, 0f, z - r.yMax);
            return Mathf.Sqrt(dx * dx + dz * dz);
        }
        static List<int> Near(float x, float z) => grid.TryGetValue(new Vector2Int(Mathf.FloorToInt(x / Cell), Mathf.FloorToInt(z / Cell)), out List<int> list) ? list : null;

        /// <summary>Whether anything stands here, within <paramref name="margin"/>: a hand-made place, a path, a building,
        /// a field, water, a place kept clear. (A settlement alone does not keep things out; its parts do.)</summary>
        public static bool Blocked(Vector3 at, float margin) => Blocked(at, margin, out _);
        public static bool Blocked(Vector3 at, float margin, out EnvironmentAreaKind kind)
        {
            kind = EnvironmentAreaKind.Clear;
            List<int> list = Near(at.x, at.z);
            if (list == null) return false;
            foreach (int i in list)
                if (Distance(shapes[i].rect, at.x, at.z) <= margin) { kind = shapes[i].kind; return true; }
            return false;
        }
        /// <summary>How far the nearest path, building or field is (their edges, where grass, flowers and pebbles gather),
        /// up to <paramref name="within"/>; beyond it, <paramref name="within"/> + 1.</summary>
        public static float FromEdge(Vector3 at, float within)
        {
            float best = within + 1f;
            List<int> list = Near(at.x, at.z);
            if (list == null) return best;
            foreach (int i in list)
            {
                EnvironmentAreaKind k = shapes[i].kind;
                if (k != EnvironmentAreaKind.Path && k != EnvironmentAreaKind.Building && k != EnvironmentAreaKind.Farm) continue;
                best = Mathf.Min(best, Distance(shapes[i].rect, at.x, at.z));
            }
            return best;
        }
        public static bool InSettlement(Vector3 at)
        {
            foreach (Rect r in settlements) if (r.Contains(new Vector2(at.x, at.z))) return true;
            return false;
        }
        /// <summary>How far the nearest village or town is, or the nearest hand-made place (the woods open out round
        /// them), up to <paramref name="within"/>.</summary>
        public static float FromSettlement(float x, float z, float within)
        {
            float best = within;
            foreach (Rect r in settlements) best = Mathf.Min(best, Distance(r, x, z));
            foreach (Rect r in ownGround) best = Mathf.Min(best, Distance(r, x, z));
            return best;
        }
        /// <summary>Whether any area or ground of the scene's own touches a stretch of the map.</summary>
        public static bool AnyIn(Rect area)
        {
            foreach (Shape shape in shapes) if (shape.kind != EnvironmentAreaKind.Settlement && shape.rect.Overlaps(area)) return true;
            foreach (Rect r in ownGround) if (r.Overlaps(area)) return true;
            return false;
        }
        /// <summary>Whether the scene brings its own ground here (the village meadow…): no streamed ground under it.</summary>
        public static bool OnOwnGround(float x, float z)
        {
            foreach (Rect r in ownGround) if (r.Contains(new Vector2(x, z))) return true;
            return false;
        }
        /// <summary>Whether a whole rectangle lies on ground the scene brings itself.</summary>
        public static bool AllOwnGround(Rect area)
        {
            foreach (Rect r in ownGround) if (r.xMin <= area.xMin && r.yMin <= area.yMin && r.xMax >= area.xMax && r.yMax >= area.yMax) return true;
            return false;
        }
        /// <summary>Whether the streamed chunks lay the ground here.</summary>
        public static bool StreamedAt(float x, float z) => HasStreamed && Streamed.Contains(new Vector2(x, z)) && !OnOwnGround(x, z);

        /// <summary>How high the ground is here: the streamed ground's height where it lies, else a terrain's, else the
        /// first ground collider straight down. False where there is no ground at all.</summary>
        public static bool Surface(float x, float z, out float y)
        {
            y = 0f;
            if (StreamedAt(x, z)) { y = ChunkLayout.Height(x, z); return true; }
            foreach (Terrain t in terrains)
            {
                if (!t || !t.terrainData) continue;
                Vector3 p = t.transform.position, size = t.terrainData.size;
                if (x < p.x || z < p.z || x > p.x + size.x || z > p.z + size.z) continue;
                y = t.SampleHeight(new Vector3(x, 0f, z)) + p.y;
                return true;
            }
            // Only what is ground: a marked ground mesh or a terrain's collider, not a roof or a tree over it.
            RaycastHit[] hits = Physics.RaycastAll(new Vector3(x, 500f, z), Vector3.down, 1000f, GroundLayers, QueryTriggerInteraction.Ignore);
            float top = float.MinValue;
            foreach (RaycastHit hit in hits)
                if (hit.point.y > top && (hit.collider is TerrainCollider || hit.collider.GetComponentInParent<EnvironmentGround>())) top = hit.point.y;
            if (top > float.MinValue) { y = top; return true; }
            // Past the world's edge the wildwood stands on its own rising ground.
            if (ChunkLayout.Outside(x, z) > 0f) { y = ChunkLayout.Height(x, z); return true; }
            return false;
        }
    }
}
