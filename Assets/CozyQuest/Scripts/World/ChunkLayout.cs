using System.Collections.Generic;
using UnityEngine;

namespace CozyQuest
{
    /// <summary>What grows in one chunk, worked out from its seed alone, so a chunk is the same on every visit and
    /// nothing about it but the player's changes needs saving. Trees and rocks are numbered by the cell of the
    /// layout grid they grow in; that number is part of their id and never depends on what the other cells grew.</summary>
    public sealed class ChunkLayout
    {
        public struct Plant
        {
            /// <summary>The layout cell it grows in: its id within the chunk.</summary>
            public int cell;
            public Vector3 at;
            public float yaw, scale;
            public int variant;
        }
        public readonly Vector2Int chunk;
        /// <summary>Trees in the world, with colliders, that the axe can fell.</summary>
        public readonly List<Plant> trees = new List<Plant>();
        /// <summary>The forest past the edge of the world: drawn only.</summary>
        public readonly List<Plant> wildwood = new List<Plant>();
        public readonly List<Plant> bushes = new List<Plant>();
        public readonly List<Plant> rocks = new List<Plant>();
        public readonly List<Plant> flowers = new List<Plant>();
        /// <summary>Tall grass, in the grass carpet with the flowers.</summary>
        public readonly List<Plant> tufts = new List<Plant>();
        /// <summary>Loose pebbles, drawn with the rocks; nothing to collide with.</summary>
        public readonly List<Plant> pebbles = new List<Plant>();
        /// <summary>Wild berry bushes (their kind is the variant, as in <see cref="Berries.All"/>), picked with {Use}.</summary>
        public readonly List<Plant> berries = new List<Plant>();
        /// <summary>Grass tiles: the tile's south-west corner (x, z), its variant (z) and quarter turns (w).</summary>
        public readonly List<Vector4> grass = new List<Vector4>();
        /// <summary>The ground this chunk draws: the chunk itself, and past the world's edge the rising wildwood.</summary>
        public Rect area;

        /// <summary>Metres of wildwood drawn past the world's edge.</summary>
        public const float Skirt = 44f;
        public const float TreeCell = 5.2f, FlowerCell = 2f, GrassTile = 8f;
        /// <summary>The village meadow's half width: chunk (0, 0) grows nothing inside it.</summary>
        public const float VillageHalf = 24f;
        /// <summary>Where Willowmere's town stands, south of the meadow (2026-09-28): nothing wild grows there, whatever the
        /// chunk; its lanes, gardens and trees are its own. Only ever grown: a tree's id is its layout cell, so leaving
        /// cells empty moves nothing elsewhere.</summary>
        public static readonly Rect[] Towns = { Rect.MinMaxRect(-46f, -98f, 46f, -23f) };
        public static bool InTown(Vector3 at, float margin)
        {
            foreach (Rect r in Towns)
                if (at.x > r.xMin - margin && at.x < r.xMax + margin && at.z > r.yMin - margin && at.z < r.yMax + margin) return true;
            return false;
        }

        ChunkLayout(Vector2Int chunk) { this.chunk = chunk; }

        /// <summary>How wooded the land is here, 0 open meadow to 1 deep wood: drifts of woodland, opening out into
        /// meadow round the village, and closing into forest at the edge of the world.</summary>
        public static float Wood(float x, float z)
        {
            float n = Mathf.PerlinNoise(x * .012f + 31.7f, z * .012f + 17.3f) * .7f + Mathf.PerlinNoise(x * .041f + 5.1f, z * .041f + 9.4f) * .3f;
            float wood = Mathf.Clamp01((n - .47f) * 3.2f);
            float fromVillage = Mathf.Max(Mathf.Abs(x), Mathf.Abs(z));
            wood *= Mathf.Lerp(.2f, 1f, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(30f, 72f, fromVillage)));
            float edge = Mathf.Min(Mathf.Min(x - WorldGrid.Low, WorldGrid.High - x), Mathf.Min(z - WorldGrid.Low, WorldGrid.High - z));
            return Mathf.Max(wood, 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(3f, 20f, edge)));
        }
        /// <summary>How far past the world's edge a point is, in metres (0 inside).</summary>
        public static float Outside(float x, float z) =>
            Mathf.Max(Mathf.Max(WorldGrid.Low - x, x - WorldGrid.High), Mathf.Max(Mathf.Max(WorldGrid.Low - z, z - WorldGrid.High), 0f));
        /// <summary>The ground's height: flat in the world, where everything is farmed and built on, rising into
        /// wooded hills past its edge.</summary>
        public static float Height(float x, float z)
        {
            float outside = Outside(x, z);
            if (outside <= 0f) return 0f;
            return Mathf.SmoothStep(0f, 1f, outside / 36f) * (2f + 7f * Mathf.PerlinNoise(x * .03f + 7f, z * .03f + 3f));
        }
        static bool InVillage(Vector3 at, float margin) => Mathf.Abs(at.x) < VillageHalf + margin && Mathf.Abs(at.z) < VillageHalf + margin;
        static bool KeptOut(IList<Bounds> keepOut, Vector3 at, float margin)
        {
            if (keepOut == null) return false;
            for (int i = 0; i < keepOut.Count; i++)
            {
                Bounds b = keepOut[i];
                if (at.x > b.min.x - margin && at.x < b.max.x + margin && at.z > b.min.z - margin && at.z < b.max.z + margin) return true;
            }
            return false;
        }
        static float Next(System.Random rng) => (float)rng.NextDouble();

        /// <summary>Grows a chunk's layout. <paramref name="keepOut"/> is what the village already has past its meadow.</summary>
        public static ChunkLayout Grow(Vector2Int chunk, int treeKinds, int bushKinds, int rockKinds, int flowerKinds, int grassKinds, IList<Bounds> keepOut,
            int tuftKinds = 0, int pebbleKinds = 0, int berryKinds = 0)
        {
            var layout = new ChunkLayout(chunk);
            Vector3 corner = WorldGrid.Corner(chunk);
            float size = WorldGrid.ChunkSize;
            // Past the edge of the world, an edge chunk also draws the wildwood beyond it.
            float west = chunk.x == WorldGrid.Min ? Skirt : 0f, east = chunk.x == WorldGrid.Max ? Skirt : 0f;
            float south = chunk.y == WorldGrid.Min ? Skirt : 0f, north = chunk.y == WorldGrid.Max ? Skirt : 0f;
            layout.area = new Rect(corner.x - west, corner.z - south, size + west + east, size + south + north);
            bool village = chunk == WorldGrid.Village;
            var rng = new System.Random(WorldGrid.Seed(chunk));

            // Trees, a few rocks and the bushes at the woods' feet, on a jittered grid. Every cell draws the same
            // numbers whatever it grows, so one cell's choice never moves another's.
            int nx = Mathf.CeilToInt(layout.area.width / TreeCell), nz = Mathf.CeilToInt(layout.area.height / TreeCell);
            for (int iz = 0; iz < nz; iz++) for (int ix = 0; ix < nx; ix++)
            {
                float a = Next(rng), b = Next(rng), c = Next(rng), d = Next(rng), e = Next(rng), f = Next(rng), g = Next(rng), h = Next(rng);
                var at = new Vector3(layout.area.xMin + (ix + .15f + .7f * a) * TreeCell, 0f, layout.area.yMin + (iz + .15f + .7f * b) * TreeCell);
                if (at.x >= layout.area.xMax || at.z >= layout.area.yMax) continue;
                int cell = ix + iz * nx;
                var plant = new Plant { cell = cell, at = at, yaw = e * 360f, scale = .85f + .45f * f, variant = Mathf.Min((int)(d * treeKinds), treeKinds - 1) };
                float outside = Outside(at.x, at.z);
                if (outside > 0f)
                {
                    // The wildwood: close-set, on the rising ground, never reached.
                    if (c < .85f) { plant.at.y = Height(at.x, at.z) - .1f; plant.scale *= 1.1f; layout.wildwood.Add(plant); }
                    continue;
                }
                // Clear of the wall at the world's edge, and of the village and what it already has past its meadow.
                if (!WorldGrid.Inside(at, .8f) || (village && (InVillage(at, 2.5f) || KeptOut(keepOut, at, 2.5f))) || InTown(at, 2.5f)) continue;
                float wood = Wood(at.x, at.z);
                if (c < wood * .82f || c > .985f)
                {
                    layout.trees.Add(plant);
                    if (g < .12f + wood * .3f)
                    {
                        float turn = h * Mathf.PI * 2f;
                        var bush = new Plant { cell = cell, at = at + new Vector3(Mathf.Cos(turn), 0f, Mathf.Sin(turn)) * 1.9f, yaw = h * 720f, scale = .8f + .5f * g,
                            variant = Mathf.Min((int)(f * bushKinds), bushKinds - 1) };
                        if (WorldGrid.Inside(bush.at, 1f) && !(village && (InVillage(bush.at, 1.5f) || KeptOut(keepOut, bush.at, 1.5f))) && !InTown(bush.at, 1.5f)) layout.bushes.Add(bush);
                    }
                }
                else if (c > .955f && wood < .6f && rockKinds > 0)
                {
                    plant.variant = Mathf.Min((int)(d * rockKinds), rockKinds - 1); plant.scale = .8f + .45f * f;
                    layout.rocks.Add(plant);
                }
                else if (g < .09f && wood < .45f)
                {
                    // Now and then a lone bush out in the open.
                    plant.variant = Mathf.Min((int)(d * bushKinds), bushKinds - 1); plant.scale = .75f + .4f * h;
                    layout.bushes.Add(plant);
                }
            }

            // Wildflowers in drifts, out in the open.
            if (flowerKinds > 0)
            {
                int n = Mathf.RoundToInt(size / FlowerCell);
                for (int iz = 0; iz < n; iz++) for (int ix = 0; ix < n; ix++)
                {
                    float a = Next(rng), b = Next(rng), c = Next(rng), e = Next(rng), f = Next(rng);
                    var at = new Vector3(corner.x + (ix + a) * FlowerCell, 0f, corner.z + (iz + b) * FlowerCell);
                    float drift = Mathf.PerlinNoise(at.x * .06f + 50f, at.z * .06f + 80f);
                    if (drift < .52f || c > .7f || !WorldGrid.Inside(at, 1f) || (village && (InVillage(at, .6f) || KeptOut(keepOut, at, .6f))) || InTown(at, .6f)) continue;
                    if (Wood(at.x, at.z) > .55f) continue;
                    // A drift is mostly one colour, with a stray or two of the next.
                    float hue = Mathf.PerlinNoise(at.x * .021f + 11f, at.z * .021f + 3f) * flowerKinds * 1.6f + (f < .15f ? 1f : 0f);
                    layout.flowers.Add(new Plant { cell = ix + iz * n, at = at, yaw = e * 360f, scale = .85f + .35f * f, variant = Mathf.Abs((int)hue) % flowerKinds });
                }
            }

            // Tall grass in drifts of its own, thickest at the woods' edges, and a scatter of pebbles. (After the
            // flowers and trees, so adding these moved nothing already grown.)
            if (tuftKinds > 0 || pebbleKinds > 0)
            {
                const float cell = 1.6f;
                int n = Mathf.RoundToInt(size / cell);
                for (int iz = 0; iz < n; iz++) for (int ix = 0; ix < n; ix++)
                {
                    float a = Next(rng), b = Next(rng), c = Next(rng), e = Next(rng), f = Next(rng);
                    var at = new Vector3(corner.x + (ix + a) * cell, 0f, corner.z + (iz + b) * cell);
                    if (!WorldGrid.Inside(at, 1f) || (village && (InVillage(at, .6f) || KeptOut(keepOut, at, .6f))) || InTown(at, .6f)) continue;
                    float wood = Wood(at.x, at.z);
                    float drift = Mathf.PerlinNoise(at.x * .045f + 140f, at.z * .045f + 20f) + (wood > .2f && wood < .7f ? .12f : 0f);
                    if (tuftKinds > 0 && drift > .6f && c < .5f)
                        layout.tufts.Add(new Plant { cell = ix + iz * n, at = at, yaw = e * 360f, scale = .8f + .5f * f, variant = Mathf.Min((int)(f * tuftKinds), tuftKinds - 1) });
                    else if (pebbleKinds > 0 && c > .985f)
                        layout.pebbles.Add(new Plant { cell = ix + iz * n, at = at, yaw = e * 360f, scale = .7f + .6f * f, variant = Mathf.Min((int)(f * pebbleKinds), pebbleKinds - 1) });
                }
            }

            // Grass in eight-metre tiles, each one of the variants at a quarter turn.
            if (grassKinds > 0)
            {
                int n = Mathf.RoundToInt(size / GrassTile);
                for (int iz = 0; iz < n; iz++) for (int ix = 0; ix < n; ix++)
                {
                    int variant = rng.Next(grassKinds), turn = rng.Next(4);
                    float x = corner.x + ix * GrassTile, z = corner.z + iz * GrassTile;
                    // The village meadow has its own grass.
                    if (village && x >= -VillageHalf && x + GrassTile <= VillageHalf && z >= -VillageHalf && z + GrassTile <= VillageHalf) continue;
                    layout.grass.Add(new Vector4(x, z, variant, turn));
                }
            }

            // Wild berry bushes, from a seed of their own so nothing grown before them moves: thickest at the woods' edges
            // and round the village, each stretch of land mostly one kind with a stray or two of another.
            if (berryKinds > 0)
            {
                var picks = new System.Random(WorldGrid.Seed(chunk) ^ 0x6B3E15);
                const float cell = BerryCell;
                int n = Mathf.RoundToInt(size / cell);
                for (int iz = 0; iz < n; iz++) for (int ix = 0; ix < n; ix++)
                {
                    float a = Next(picks), b = Next(picks), c = Next(picks), e = Next(picks), f = Next(picks);
                    var at = new Vector3(corner.x + (ix + .15f + .7f * a) * cell, 0f, corner.z + (iz + .15f + .7f * b) * cell);
                    if (!WorldGrid.Inside(at, 1.5f) || (village && (InVillage(at, 1.4f) || KeptOut(keepOut, at, 1.4f))) || InTown(at, 2f)) continue;
                    float wood = Wood(at.x, at.z);
                    float chance = .16f + (wood > .12f && wood < .72f ? .2f : 0f) + (village ? .3f : 0f);
                    if (c > chance || Crowded(layout, at, 1.8f)) continue;
                    int stretch = Mathf.FloorToInt(at.x / 40f) * 7919 + Mathf.FloorToInt(at.z / 40f) * 104729 + chunk.x * 31 + chunk.y * 17;
                    int kind = f < .72f ? Mathf.Abs(stretch) % berryKinds : Mathf.Min((int)(e * berryKinds), berryKinds - 1);
                    layout.berries.Add(new Plant { cell = ix + iz * n, at = at, yaw = e * 360f, scale = 1.05f + .3f * f, variant = kind });
                }
            }
            return layout;
        }
        /// <summary>The grid berry bushes are grown on, in metres.</summary>
        public const float BerryCell = 8f;
        // Whether a tree, a rock or a bush already grows this close.
        static bool Crowded(ChunkLayout layout, Vector3 at, float gap)
        {
            float gap2 = gap * gap;
            foreach (List<Plant> list in new[]{ layout.trees, layout.rocks, layout.bushes })
                foreach (Plant plant in list)
                {
                    float dx = plant.at.x - at.x, dz = plant.at.z - at.z;
                    if (dx * dx + dz * dz < gap2) return true;
                }
            return false;
        }
    }
}
