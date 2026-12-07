using System;
using System.Collections.Generic;
using UnityEngine;

namespace CozyQuest
{
    /// <summary>The environment over the whole map. It finds the map from the scene itself — every Unity terrain, every
    /// ground mesh marked <see cref="EnvironmentGround"/>, and the streamed ground's area (set below) — and covers all of
    /// it, however big it grows, with chunks of the size set here (<see cref="WorldGrid"/>). Every chunk grows its trees,
    /// bushes, rocks, grass, weeds, flowers and pebbles by the rules of the land it is on (<see cref="ChunkLayout"/>,
    /// <see cref="EnvironmentRules"/>): woods and open meadow in the wild; in a village or town (<see cref="EnvironmentArea"/>)
    /// fewer trees and more flowers; nothing on paths, buildings, fields or water, but grass, flowers and pebbles along
    /// their edges. The scan runs whenever this wakes (in the editor too), so widening the ground, adding a terrain or
    /// marking more ground is found on its own; the Inspector's buttons scan, preview the whole map, and show it all.</summary>
    [ExecuteAlways]
    [DefaultExecutionOrder(-200)]
    public sealed class EnvironmentSystem : MonoBehaviour
    {
        [Header("Chunks")]
        [Tooltip("Metres each chunk spans: a multiple of 8 (32, 64, 128…). Changing it regrows the whole world: the player's "
            + "felled trees and broken rocks are let go.")]
        [Min(16)] public int chunkSize = 64;
        [Header("What the map is made of")]
        [Tooltip("Every Unity terrain in the scene is part of the map.")] public bool terrains = true;
        [Tooltip("Every ground mesh marked EnvironmentGround is part of the map.")] public bool markedGround = true;
        [Tooltip("The streamed ground: flat land the chunks lay themselves, where nothing else is. Widen it to widen the "
            + "map (then Refresh World Bounds); add terrains or marked ground anywhere beyond it and the map takes them in.")]
        public bool streamedGround = true;
        [Tooltip("The streamed ground's extent, world metres (x, z).")] public Rect streamedArea = Rect.MinMaxRect(-288f, -288f, 224f, 224f);
        [Tooltip("The layers a raycast looks for ground on, where something grows on a terrain or marked ground.")]
        public LayerMask groundLayers = ~0;
        [Header("The wide lands")]
        [Tooltip("The baked map (World/Wide lands.bytes, made by Documentation/Tools/make_wide_lands.py): the streamed ground's "
            + "height every metre, and its kinds of land, water and paths. None: the streamed ground is flat.")]
        public TextAsset lands;
        [Tooltip("Its places (World/Wide lands.json): hamlets, ruins, falls, rivers, lakes, paths and bridges.")] public TextAsset landsPlaces;
        [Header("Found by the last scan")]
        [Tooltip("The whole map, world metres.")] public Rect worldBounds;
        public Vector2Int chunkMin, chunkMax;
        public List<Source> sources = new List<Source>();
        public List<AreaCount> areas = new List<AreaCount>();
        [Header("Editor")]
        [Tooltip("The chunk Regenerate Selected Chunk rebuilds (a chunk's coordinates: x, z).")] public Vector2Int selectedChunk;
        [Tooltip("The chunks previewed in the editor so far.")] public List<Vector2Int> generated = new List<Vector2Int>();
        public bool gizmos = true;

        [Serializable] public struct Source { public string name, kind; public Bounds bounds; }
        [Serializable] public struct AreaCount { public EnvironmentAreaKind kind; public int count; }
        public static EnvironmentSystem Active { get; private set; }
        public int ChunkCount => (chunkMax.x - chunkMin.x + 1) * (chunkMax.y - chunkMin.y + 1);
        public Rect ChunkArea
        {
            get
            {
                float s = chunkSize;
                return Rect.MinMaxRect(chunkMin.x * s - s * .5f, chunkMin.y * s - s * .5f, chunkMax.x * s + s * .5f, chunkMax.y * s + s * .5f);
            }
        }

        // In the editor it scans as it wakes; in play once everything has woken, so every collider it reads is in place
        // (it runs before the streamer starts: DefaultExecutionOrder).
        void OnEnable() { Active = this; if (!Application.isPlaying) Scan(); }
        void Start() { if (Application.isPlaying) Scan(); }
        void OnDisable() { if (Active == this) Active = null; }
        void OnValidate() { chunkSize = Mathf.Max(16, Mathf.RoundToInt(chunkSize / 8f) * 8); }

        /// <summary>Finds the map in the scene and covers it: the ground's bounds, the chunks over them, the areas.</summary>
        public void Scan()
        {
            chunkSize = Mathf.Max(16, Mathf.RoundToInt(chunkSize / 8f) * 8);
            WideLands.Load(lands); WideLands.LoadPlaces(landsPlaces);
            sources.Clear();
            var holes = new List<Rect>();
            var terrainList = new List<Terrain>();
            bool any = false; var total = new Bounds();
            void Take(string name, string kind, Bounds b)
            {
                sources.Add(new Source { name = name, kind = kind, bounds = b });
                if (!any) { total = b; any = true; } else total.Encapsulate(b);
            }
            if (terrains)
                foreach (Terrain t in FindObjectsByType<Terrain>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
                {
                    if (!t.terrainData) continue;
                    Vector3 size = t.terrainData.size;
                    Take(t.name, "terrain", new Bounds(t.transform.position + size * .5f, size));
                    terrainList.Add(t);
                }
            if (markedGround)
                foreach (EnvironmentGround g in FindObjectsByType<EnvironmentGround>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
                {
                    if (!g.TryBounds(out Bounds b)) continue;
                    Take(g.name, "ground mesh", b);
                    if (g.ownsGround) holes.Add(Rect.MinMaxRect(b.min.x, b.min.z, b.max.x, b.max.z));
                }
            if (streamedGround && streamedArea.width > 0f && streamedArea.height > 0f)
                Take("Streamed ground", "streamed tiles", new Bounds(new Vector3(streamedArea.center.x, 0f, streamedArea.center.y), new Vector3(streamedArea.width, 0f, streamedArea.height)));
            worldBounds = any ? Rect.MinMaxRect(total.min.x, total.min.z, total.max.x, total.max.z) : new Rect(0f, 0f, chunkSize, chunkSize);
            WorldGrid.Covering(worldBounds, out chunkMin, out chunkMax, chunkSize);
            // The areas, as rectangles on the ground.
            var shapes = new List<EnvironmentRules.Shape>();
            var boxes = new List<Bounds>();
            var counts = new Dictionary<EnvironmentAreaKind, int>();
            foreach (EnvironmentArea a in FindObjectsByType<EnvironmentArea>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                boxes.Clear(); a.Shapes(boxes);
                foreach (Bounds b in boxes)
                    shapes.Add(new EnvironmentRules.Shape { kind = a.kind, rect = Rect.MinMaxRect(b.min.x, b.min.z, b.max.x, b.max.z) });
                counts[a.kind] = (counts.TryGetValue(a.kind, out int n) ? n : 0) + boxes.Count;
            }
            areas.Clear();
            foreach (var pair in counts) areas.Add(new AreaCount { kind = pair.Key, count = pair.Value });
            EnvironmentRules.Load(shapes, holes, terrainList, streamedGround, streamedArea, groundLayers);
            WorldGrid.Configure(chunkSize, chunkMin, chunkMax, worldBounds);
        }

        /// <summary>Whether every piece of ground the scan found lies inside the chunks, and which does not.</summary>
        public bool CoversAll(out string outside)
        {
            Rect area = ChunkArea;
            var missing = new List<string>();
            foreach (Source s in sources)
                if (s.bounds.min.x < area.xMin - .01f || s.bounds.min.z < area.yMin - .01f || s.bounds.max.x > area.xMax + .01f || s.bounds.max.z > area.yMax + .01f)
                    missing.Add(s.name);
            outside = string.Join(", ", missing);
            return missing.Count == 0;
        }
        public IEnumerable<Vector2Int> Chunks()
        {
            for (int z = chunkMin.y; z <= chunkMax.y; z++) for (int x = chunkMin.x; x <= chunkMax.x; x++) yield return new Vector2Int(x, z);
        }

        // ---- Seeing it: the map's bounds, every chunk (previewed ones green), the ground found, and the areas by kind.
        static readonly Color BoundsColour = Color.white, ChunkColour = new Color(1f, 1f, 1f, .25f), DoneColour = new Color(.3f, 1f, .4f, .5f),
            GroundColour = new Color(.2f, .8f, 1f, .8f);
        public static Color ColourOf(EnvironmentAreaKind kind) => kind switch
        {
            EnvironmentAreaKind.Settlement => new Color(1f, .5f, .85f, .9f), EnvironmentAreaKind.Handmade => new Color(.75f, .55f, 1f, .9f),
            EnvironmentAreaKind.Path => new Color(1f, .6f, .15f, .9f), EnvironmentAreaKind.Building => new Color(1f, .2f, .2f, .9f),
            EnvironmentAreaKind.Farm => new Color(1f, .9f, .2f, .9f), EnvironmentAreaKind.Water => new Color(.2f, .45f, 1f, .9f),
            _ => new Color(.6f, .6f, .6f, .9f),
        };
        void OnDrawGizmos()
        {
            if (!gizmos) return;
            void Box(Rect r, float y, Color c) { Gizmos.color = c; Gizmos.DrawWireCube(new Vector3(r.center.x, y, r.center.y), new Vector3(r.width, 0f, r.height)); }
            float s = chunkSize;
            var done = new HashSet<Vector2Int>(generated);
            foreach (Vector2Int c in Chunks())
                Box(new Rect(c.x * s - s * .5f, c.y * s - s * .5f, s, s), .15f, done.Contains(c) ? DoneColour : ChunkColour);
            Box(worldBounds, .4f, BoundsColour);
            foreach (Source src in sources) Box(Rect.MinMaxRect(src.bounds.min.x, src.bounds.min.z, src.bounds.max.x, src.bounds.max.z), .6f, GroundColour);
            foreach (EnvironmentRules.Shape shape in EnvironmentRules.Shapes) Box(shape.rect, .8f, ColourOf(shape.kind));
        }
    }
}
