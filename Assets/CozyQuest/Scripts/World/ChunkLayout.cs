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
        /// <summary>Boulders of the wide lands (a rock model several times its size: the variant is the rock), on steep and
        /// rocky ground, the tors, the mesas' feet: drawn with the rocks, each standing in the way, never broken.</summary>
        public readonly List<Plant> boulders = new List<Plant>();
        /// <summary>Wild berry bushes (their kind is the variant, as in <see cref="Berries.All"/>), picked with {Use}.</summary>
        public readonly List<Plant> berries = new List<Plant>();
        /// <summary>The woodland floor: fallen logs, old stumps, mushrooms and ferns (their kind is the variant, as in
        /// <see cref="ChunkKit.details"/>). Drawn with the trees; nothing to collide with.</summary>
        public readonly List<Plant> details = new List<Plant>();
        /// <summary>Grass tiles: the tile's south-west corner (x, z), its variant (z) and quarter turns (w).</summary>
        public readonly List<Vector4> grass = new List<Vector4>();
        /// <summary>The ground this chunk draws: the chunk itself, and past the world's edge the rising wildwood.</summary>
        public Rect area;

        /// <summary>Metres of wildwood drawn past the world's edge.</summary>
        public const float Skirt = 44f;
        public const float TreeCell = 5.2f, FlowerCell = 2f, GrassTile = 8f;

        ChunkLayout(Vector2Int chunk) { this.chunk = chunk; }

        /// <summary>How wooded the land is here, 0 open meadow to 1 deep wood: drifts of woodland, opening out into meadow
        /// round every village, town and hand-made place (<see cref="EnvironmentRules.FromSettlement"/>), and closing into
        /// forest at the edge of the world.</summary>
        public static float Wood(float x, float z)
        {
            float n = Mathf.PerlinNoise(x * .012f + 31.7f, z * .012f + 17.3f) * .7f + Mathf.PerlinNoise(x * .041f + 5.1f, z * .041f + 9.4f) * .3f;
            float wood = Mathf.Clamp01((n - .47f) * 3.2f);
            // In the wide lands each kind of land is as wooded as it is (forests close, the steppe and the snow bare, the meadows
            // in drifts as before), blended across the cells so one runs into the next.
            if (WideLands.Loaded && WideLands.Inside(x, z))
            {
                WideLands.Blend(x, z, blendKinds, blendWeights);
                float sum = 0f;
                for (int k = 0; k < 4; k++) sum += blendWeights[k] * BiomeWood(blendKinds[k], wood, n);
                wood = sum;
            }
            float fromHome = EnvironmentRules.FromSettlement(x, z, 48f);
            wood *= Mathf.Lerp(.2f, 1f, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(6f, 48f, fromHome)));
            float edge = Mathf.Min(Mathf.Min(x - WorldGrid.LowX, WorldGrid.HighX - x), Mathf.Min(z - WorldGrid.LowZ, WorldGrid.HighZ - z));
            return Mathf.Max(wood, 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(3f, 20f, edge)));
        }
        static readonly Biome[] blendKinds = new Biome[4];
        static readonly float[] blendWeights = new float[4];
        /// <summary>How wooded a kind of land is, given the meadow's own drifts of wood (<paramref name="drift"/>) and the noise
        /// they come from (to vary a forest's thickness).</summary>
        static float BiomeWood(Biome biome, float drift, float n) => biome switch
        {
            Biome.Forest => Mathf.Clamp01(.74f + (n - .5f) * .8f),
            Biome.Pine => Mathf.Clamp01(.7f + (n - .5f) * .8f),
            Biome.Autumn => Mathf.Clamp01(.72f + (n - .5f) * .8f),
            Biome.Hills => drift * .55f,
            Biome.Lakeshore => .08f,
            Biome.Marsh => Mathf.Clamp01(.18f + (n - .5f) * .5f),
            Biome.Steppe => .02f,
            Biome.Rock => .1f,
            Biome.Snow => 0f,
            Biome.Meadow => drift * .85f,
            _ => drift,
        };
        /// <summary>How far past the world's edge a point is, in metres (0 inside).</summary>
        public static float Outside(float x, float z) =>
            Mathf.Max(Mathf.Max(WorldGrid.LowX - x, x - WorldGrid.HighX), Mathf.Max(Mathf.Max(WorldGrid.LowZ - z, z - WorldGrid.HighZ), 0f));
        /// <summary>The ground's height: flat in the world, where everything is farmed and built on, rising into
        /// wooded hills past its edge.</summary>
        public static float Height(float x, float z)
        {
            float outside = Outside(x, z);
            // The wide lands' ground where they are laid (WideLands, the baked map); flat without them.
            float h = WideLands.Loaded ? WideLands.Height(x, z) : 0f;
            if (outside <= 0f) return h;
            return h + Mathf.SmoothStep(0f, 1f, outside / 36f) * (2f + 7f * Mathf.PerlinNoise(x * .03f + 7f, z * .03f + 3f));
        }
        /// <summary>Whether nothing may grow here in the wide lands: a path, water, a bridge, a hamlet's or a ruin's ground, a
        /// waterfall's spray (their flags).</summary>
        public static bool KeptClear(Vector3 at) => WideLands.Loaded && (WideLands.FlagsAt(at.x, at.z) & (LandFlag.Clear | LandFlag.Water | LandFlag.Path | LandFlag.Bridge)) != 0;
        /// <summary>Which family of tree a kind of land grows (0 broadleaf, 1 fir, 2 autumn-coloured, 3 bare and dark), from a
        /// roll of the dice.</summary>
        public static int TreeFamily(Biome biome, float roll) => biome switch
        {
            Biome.Pine => roll < .9f ? 1 : 0,
            Biome.Rock or Biome.Snow => 1,
            Biome.Autumn => roll < .72f ? 2 : roll < .9f ? 0 : 1,
            Biome.Marsh => roll < .55f ? 3 : roll < .8f ? 1 : 0,
            Biome.Hills => roll < .7f ? 0 : 1,
            Biome.Forest => roll < .82f ? 0 : roll < .9f ? 2 : 1,
            Biome.Lakeshore or Biome.Steppe => 0,
            Biome.Vale => -1,
            _ => roll < .86f ? 0 : 1,
        };
        static float Next(System.Random rng) => (float)rng.NextDouble();
        // Where something may stand: inside the world, on ground, and clear of whatever is there (within the margin). Sets
        // its height to the ground's.
        static bool Room(ref Vector3 at, float edgeMargin, float margin)
        {
            if (!WorldGrid.Inside(at, edgeMargin) || EnvironmentRules.Blocked(at, margin)) return false;
            // The wide lands: nothing on paths, water or bridges; nothing big on ground kept clear (a hamlet's, a ruin's, a
            // path's verges, a fall's spray).
            if (WideLands.Loaded)
            {
                LandFlag f = WideLands.FlagsAt(at.x, at.z);
                if ((f & (LandFlag.Water | LandFlag.Path | LandFlag.Bridge)) != 0 || margin >= .9f && (f & LandFlag.Clear) != 0) return false;
            }
            if (!EnvironmentRules.Surface(at.x, at.z, out float y)) return false;
            at.y = y;
            return true;
        }
        /// <summary>What a kind of land lets a little thing grow: 1 freely, less in poor ground, 0 never.</summary>
        static float Grows(Vector3 at, float onRock, float onSteppe, float onMarsh)
        {
            if (!WideLands.Loaded || !WideLands.Inside(at.x, at.z)) return 1f;
            if (WideLands.Slope(at.x, at.z) > .7f) return 0f;
            return WideLands.BiomeAt(at.x, at.z) switch
            {
                Biome.Rock => onRock, Biome.Snow => 0f, Biome.Steppe => onSteppe, Biome.Marsh => onMarsh, _ => 1f,
            };
        }

        /// <summary>Grows a chunk's layout by the rules of the land it lies on (<see cref="EnvironmentRules"/>): woods and
        /// meadow in the wild; in a village or town few trees and more flowers; nothing on its paths, buildings, fields,
        /// water or hand-made places, but grass, weeds, flowers and pebbles gathered along their edges.</summary>
        public static ChunkLayout Grow(Vector2Int chunk, int treeKinds, int bushKinds, int rockKinds, int flowerKinds, int grassKinds,
            int tuftKinds = 0, int pebbleKinds = 0, int berryKinds = 0, int detailKinds = 0, int[] treeFamilies = null)
        {
            // The trees of each family (by the kit's own list; the first five broadleaves and the rest firs when it has none).
            var family = new List<int>[4];
            for (int f = 0; f < 4; f++) family[f] = new List<int>();
            for (int v = 0; v < treeKinds; v++)
                family[Mathf.Clamp(treeFamilies != null && v < treeFamilies.Length ? treeFamilies[v] : v < 5 ? 0 : 1, 0, 3)].Add(v);
            bool lands = WideLands.Loaded;
            var layout = new ChunkLayout(chunk);
            Vector3 corner = WorldGrid.Corner(chunk);
            float size = WorldGrid.ChunkSize;
            // Past the edge of the world, an edge chunk also draws the wildwood beyond it.
            float west = chunk.x == WorldGrid.MinX ? Skirt : 0f, east = chunk.x == WorldGrid.MaxX ? Skirt : 0f;
            float south = chunk.y == WorldGrid.MinZ ? Skirt : 0f, north = chunk.y == WorldGrid.MaxZ ? Skirt : 0f;
            layout.area = new Rect(corner.x - west, corner.z - south, size + west + east, size + south + north);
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
                // Clear of the wall at the world's edge, and of paths, buildings, fields, water and hand-made places.
                if (!Room(ref plant.at, .8f, 2.5f)) continue;
                bool town = EnvironmentRules.InSettlement(plant.at);
                float wood = Wood(at.x, at.z);
                // The wide lands: nothing on their paths, water, bridges, hamlets' and ruins' ground; boulders where it is
                // steep or rocky; the tree of the land's own kind.
                Biome biome = lands ? WideLands.BiomeAt(at.x, at.z) : Biome.Vale;
                float slope = lands ? WideLands.Slope(at.x, at.z) : 0f;
                if (lands && WideLands.Inside(at.x, at.z))
                {
                    if (KeptClear(plant.at)) continue;
                    town |= WideLands.Has(at.x, at.z, LandFlag.Settle);
                    bool rocky = biome is Biome.Rock or Biome.Snow || slope > .75f;
                    float boulderChance = rocky ? .28f : biome == Biome.Steppe ? .05f : slope > .45f ? .08f : .006f;
                    if (rockKinds > 0 && h < boulderChance && !town)
                    {
                        layout.boulders.Add(new Plant { cell = cell, at = plant.at - Vector3.up * (.25f + slope * .4f), yaw = e * 360f, scale = 2.2f + 2.6f * f * f,
                            variant = Mathf.Min((int)(d * rockKinds), rockKinds - 1) });
                        continue;
                    }
                    if (slope > .85f || biome == Biome.Snow) continue;
                }
                // In a village or town, only now and then a tree, well clear of its paths and houses.
                bool tree = town ? c < wood * .1f && EnvironmentRules.FromEdge(plant.at, 3.5f) > 3.5f : c < wood * .82f || c > .985f && biome != Biome.Steppe;
                if (tree)
                {
                    int kin = lands ? TreeFamily(biome, h) : -1;
                    if (kin >= 0 && family[kin].Count == 0) kin = 0;
                    if (kin >= 0 && family[kin].Count > 0) plant.variant = family[kin][Mathf.Min((int)(d * family[kin].Count), family[kin].Count - 1)];
                    // The vale's own woods keep the greens and firs they always grew.
                    else if (family[0].Count + family[1].Count > 0)
                    {
                        int pick = Mathf.Min((int)(d * (family[0].Count + family[1].Count)), family[0].Count + family[1].Count - 1);
                        plant.variant = pick < family[0].Count ? family[0][pick] : family[1][pick - family[0].Count];
                    }
                    layout.trees.Add(plant);
                    if (g < .12f + wood * .3f)
                    {
                        float turn = h * Mathf.PI * 2f;
                        var bush = new Plant { cell = cell, at = plant.at + new Vector3(Mathf.Cos(turn), 0f, Mathf.Sin(turn)) * 1.9f, yaw = h * 720f, scale = .8f + .5f * g,
                            variant = Mathf.Min((int)(f * bushKinds), bushKinds - 1) };
                        if (Room(ref bush.at, 1f, 1.5f)) layout.bushes.Add(bush);
                    }
                }
                else if (!town && c > (biome is Biome.Rock or Biome.Steppe or Biome.Pine ? .9f : biome == Biome.Hills ? .93f : .955f) && wood < .6f && rockKinds > 0)
                {
                    plant.variant = Mathf.Min((int)(d * rockKinds), rockKinds - 1); plant.scale = .8f + .45f * f;
                    layout.rocks.Add(plant);
                }
                else if (g < (town ? .05f : .09f) && wood < .45f && (!town || EnvironmentRules.FromEdge(plant.at, 1.5f) > 1.2f))
                {
                    // Now and then a lone bush out in the open (in a town, clear of the paths).
                    plant.variant = Mathf.Min((int)(d * bushKinds), bushKinds - 1); plant.scale = .75f + .4f * h;
                    layout.bushes.Add(plant);
                }
            }

            // Wildflowers in drifts, out in the open; more of them in villages and towns, and gathered along the edges of
            // paths, round the feet of buildings and at the margins of fields.
            if (flowerKinds > 0)
            {
                int n = Mathf.RoundToInt(size / FlowerCell);
                for (int iz = 0; iz < n; iz++) for (int ix = 0; ix < n; ix++)
                {
                    float a = Next(rng), b = Next(rng), c = Next(rng), e = Next(rng), f = Next(rng);
                    var at = new Vector3(corner.x + (ix + a) * FlowerCell, 0f, corner.z + (iz + b) * FlowerCell);
                    float drift = Mathf.PerlinNoise(at.x * .06f + 50f, at.z * .06f + 80f);
                    if (drift < .4f || c > .85f || !Room(ref at, 1f, .35f)) continue;
                    bool edge = EnvironmentRules.FromEdge(at, 1.6f) <= 1.6f, town = EnvironmentRules.InSettlement(at);
                    if (drift < (edge ? .4f : town ? .46f : .52f) || c > (edge ? .85f : .7f)) continue;
                    float grows = Grows(at, 0f, .25f, .35f);
                    if (Wood(at.x, at.z) > .55f || f > grows) continue;
                    // A drift is mostly one colour, with a stray or two of the next.
                    float hue = Mathf.PerlinNoise(at.x * .021f + 11f, at.z * .021f + 3f) * flowerKinds * 1.6f + (f < .15f ? 1f : 0f);
                    layout.flowers.Add(new Plant { cell = ix + iz * n, at = at, yaw = e * 360f, scale = .85f + .35f * f, variant = Mathf.Abs((int)hue) % flowerKinds });
                }
            }

            // Tall grass and weeds in drifts of their own, thickest at the woods' edges and gathered along paths, walls and
            // field margins, and a scatter of pebbles, more of them along the paths.
            if (tuftKinds > 0 || pebbleKinds > 0)
            {
                const float cell = 1.6f;
                int n = Mathf.RoundToInt(size / cell);
                for (int iz = 0; iz < n; iz++) for (int ix = 0; ix < n; ix++)
                {
                    float a = Next(rng), b = Next(rng), c = Next(rng), e = Next(rng), f = Next(rng);
                    var at = new Vector3(corner.x + (ix + a) * cell, 0f, corner.z + (iz + b) * cell);
                    if (!Room(ref at, 1f, .3f)) continue;
                    float wood = Wood(at.x, at.z), fromEdge = EnvironmentRules.FromEdge(at, 1.4f);
                    bool edge = fromEdge <= 1.4f;
                    float grows = Grows(at, .15f, .8f, 1f);
                    if (grows <= 0f) continue;
                    // Reeds and rushes thick in the marsh and along the shores; dry tufts on the steppe.
                    bool wet = WideLands.Loaded && (WideLands.BiomeAt(at.x, at.z) is Biome.Marsh or Biome.Lakeshore || WideLands.Has(at.x, at.z, LandFlag.Shore));
                    float drift = Mathf.PerlinNoise(at.x * .045f + 140f, at.z * .045f + 20f) + (wood > .2f && wood < .7f ? .12f : 0f) + (edge ? .22f : 0f)
                        + (EnvironmentRules.InSettlement(at) ? .05f : 0f) + (wet ? .3f : 0f) - (1f - grows) * .4f;
                    if (tuftKinds > 0 && drift > .6f && c < .5f)
                        layout.tufts.Add(new Plant { cell = ix + iz * n, at = at, yaw = e * 360f, scale = .8f + .5f * f, variant = Mathf.Min((int)(f * tuftKinds), tuftKinds - 1) });
                    else if (pebbleKinds > 0 && c > (edge ? .93f : grows < 1f && !wet ? .94f : .985f))
                        layout.pebbles.Add(new Plant { cell = ix + iz * n, at = at, yaw = e * 360f, scale = .7f + .6f * f, variant = Mathf.Min((int)(f * pebbleKinds), pebbleKinds - 1) });
                }
            }

            // Grass in eight-metre tiles, each one of the variants at a quarter turn, wherever the streamed chunks lay the
            // ground (not where the scene brings its own; a tile's blades on paths, buildings and fields are cut when drawn).
            if (grassKinds > 0)
            {
                int n = Mathf.RoundToInt(size / GrassTile);
                for (int iz = 0; iz < n; iz++) for (int ix = 0; ix < n; ix++)
                {
                    int variant = rng.Next(grassKinds), turn = rng.Next(4);
                    float x = corner.x + ix * GrassTile, z = corner.z + iz * GrassTile;
                    var tile = new Rect(x, z, GrassTile, GrassTile);
                    if (!EnvironmentRules.HasStreamed || !EnvironmentRules.Streamed.Overlaps(tile) || EnvironmentRules.AllOwnGround(tile)) continue;
                    layout.grass.Add(new Vector4(x, z, variant, turn));
                }
            }

            // Wild berry bushes, from a seed of their own so nothing grown before them moves: thickest at the woods' edges
            // and round villages and towns (never in them), each stretch of land mostly one kind with a stray or two of another.
            if (berryKinds > 0)
            {
                var picks = new System.Random(WorldGrid.Seed(chunk) ^ 0x6B3E15);
                const float cell = BerryCell;
                int n = Mathf.RoundToInt(size / cell);
                for (int iz = 0; iz < n; iz++) for (int ix = 0; ix < n; ix++)
                {
                    float a = Next(picks), b = Next(picks), c = Next(picks), e = Next(picks), f = Next(picks);
                    var at = new Vector3(corner.x + (ix + .15f + .7f * a) * cell, 0f, corner.z + (iz + .15f + .7f * b) * cell);
                    if (!Room(ref at, 1.5f, 1.4f) || EnvironmentRules.InSettlement(at)) continue;
                    float grows = Grows(at, 0f, .1f, .3f);
                    if (grows <= 0f || f > grows || WideLands.Has(at.x, at.z, LandFlag.Settle)) continue;
                    float wood = Wood(at.x, at.z);
                    float chance = .16f + (wood > .12f && wood < .72f ? .2f : 0f) + (EnvironmentRules.FromSettlement(at.x, at.z, 30f) < 30f ? .3f : 0f);
                    if (c > chance || Crowded(layout, at, 1.8f)) continue;
                    int stretch = Mathf.FloorToInt(at.x / 40f) * 7919 + Mathf.FloorToInt(at.z / 40f) * 104729 + chunk.x * 31 + chunk.y * 17;
                    int kind = f < .72f ? Mathf.Abs(stretch) % berryKinds : Mathf.Min((int)(e * berryKinds), berryKinds - 1);
                    layout.berries.Add(new Plant { cell = ix + iz * n, at = at, yaw = e * 360f, scale = 1.05f + .3f * f, variant = kind });
                }
            }

            // The woodland floor, from a seed of its own so nothing grown before it moves: thick in the deep woods (logs,
            // stumps, mushrooms), thinner at their edges, now and then a low stump or a fern out in the open, and none in
            // villages and towns or on anything they keep clear. Clear of trees, rocks and bushes.
            if (detailKinds > 0)
            {
                var floor = new System.Random(WorldGrid.Seed(chunk) ^ 0x3D17A9);
                const float cell = DetailCell;
                int n = Mathf.RoundToInt(size / cell);
                for (int iz = 0; iz < n; iz++) for (int ix = 0; ix < n; ix++)
                {
                    float a = Next(floor), b = Next(floor), c = Next(floor), e = Next(floor), f = Next(floor), g = Next(floor);
                    var at = new Vector3(corner.x + (ix + .15f + .7f * a) * cell, 0f, corner.z + (iz + .15f + .7f * b) * cell);
                    float wood = Wood(at.x, at.z);
                    if (c > DetailChance(wood) || !Room(ref at, 1.2f, .9f) || EnvironmentRules.InSettlement(at) || Crowded(layout, at, 1.2f) || Near(layout.berries, at, 1.3f)
                        || KeptClear(at) || WideLands.Has(at.x, at.z, LandFlag.Settle) || g > Grows(at, 0f, .2f, .6f)) continue;
                    int kind = detailKinds < 3 || wood > .5f ? (int)(g * detailKinds) : wood > .2f ? 1 + (int)(g * (detailKinds - 1)) : detailKinds - 2 + (int)(g * 2f);
                    layout.details.Add(new Plant { cell = ix + iz * n, at = at, yaw = e * 360f, scale = .8f + .4f * f, variant = Mathf.Clamp(kind, 0, detailKinds - 1) });
                }
            }
            return layout;
        }
        /// <summary>The grid berry bushes are grown on, in metres.</summary>
        public const float BerryCell = 8f;
        /// <summary>The grid the woodland floor is grown on, in metres.</summary>
        public const float DetailCell = 4f;
        /// <summary>How likely a cell of the woodland floor holds something, by how wooded the land is: dense in the deep
        /// woods, medium at their edges, sparse in the open.</summary>
        public static float DetailChance(float wood) => wood > .5f ? .42f : wood > .2f ? .18f : .035f;
        static bool Near(List<Plant> list, Vector3 at, float gap)
        {
            float gap2 = gap * gap;
            foreach (Plant plant in list)
            {
                float dx = plant.at.x - at.x, dz = plant.at.z - at.z;
                if (dx * dx + dz * dz < gap2) return true;
            }
            return false;
        }
        // Whether a tree, a rock or a bush already grows this close.
        static bool Crowded(ChunkLayout layout, Vector3 at, float gap)
        {
            float gap2 = gap * gap;
            foreach (List<Plant> list in new[]{ layout.trees, layout.rocks, layout.bushes, layout.boulders })
                foreach (Plant plant in list)
                {
                    float dx = plant.at.x - at.x, dz = plant.at.z - at.z;
                    if (dx * dx + dz * dz < gap2) return true;
                }
            return false;
        }
    }
}
