using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace CozyQuest
{
    /// <summary>One loaded chunk near the wanderer: its ground (and, at the world's edge, the rising wildwood past it),
    /// a grass carpet with the wildflowers in it, one flora mesh for every tree, stump, bush and rock (the rocks in a
    /// second submesh of their own material), and a pooled collider for each tree, rock, bush, berry bush, log and stump,
    /// each as big as what it draws at body height (<see cref="Solidity"/>). Three renderers, whatever
    /// grows in it; a tree or rock being struck is lifted out into a renderer of its own while it shakes and falls.
    /// Pooled by <see cref="WorldStreamer"/>: loading refills the same meshes rather than making new objects.</summary>
    public sealed class WorldChunk : MonoBehaviour
    {
        public Vector2Int Coord { get; private set; }
        public string Id => WorldGrid.Id(Coord);
        public ChunkLayout Layout { get; private set; }
        public MeshFilter Grass => grass;
        public IReadOnlyList<ChunkTree> Trees => trees;
        public IReadOnlyList<BreakableRock> Rocks => rocks;
        public IReadOnlyList<BerryBush> BerryBushes => berries;
        WorldStreamer streamer;
        MeshFilter ground, grass, flora;
        MeshRenderer floraRenderer;
        Mesh groundMesh, grassMesh, floraMesh, leafPart, stonePart;
        // Rocks drawn on their own while struck, and which rocks the flora mesh last drew.
        readonly HashSet<BreakableRock> lifted = new HashSet<BreakableRock>();
        readonly List<bool> drawn = new List<bool>();
        Transform floor;
        readonly List<BoxCollider> floors = new List<BoxCollider>();
        readonly List<ChunkTree> trees = new List<ChunkTree>();
        readonly List<BreakableRock> rocks = new List<BreakableRock>();
        readonly List<BerryBush> berries = new List<BerryBush>();
        readonly List<CapsuleCollider> undergrowth = new List<CapsuleCollider>();

        // Shared scratch lists; chunks are built one at a time on the main thread.
        static readonly List<Vector3> points = new List<Vector3>();
        static readonly List<Color> tints = new List<Color>();
        static readonly List<int> corners = new List<int>(), kept = new List<int>();
        static readonly List<CombineInstance> parts = new List<CombineInstance>();

        internal void Setup(WorldStreamer owner)
        {
            streamer = owner;
            ChunkKit kit = owner.kit;
            ground = Part("Ground", kit.ground, ShadowCastingMode.Off, out groundMesh);
            grass = Part("Grass", kit.grass, ShadowCastingMode.Off, out grassMesh);
            flora = Part("Flora", kit.flora, ShadowCastingMode.On, out floraMesh);
            floraRenderer = flora.GetComponent<MeshRenderer>();
            leafPart = new Mesh { name = "Flora leaves", indexFormat = IndexFormat.UInt32 };
            stonePart = new Mesh { name = "Flora stones", indexFormat = IndexFormat.UInt32 };
            floor = new GameObject("Floor").transform; floor.SetParent(transform, false);
            floor.gameObject.AddComponent<GroundTile>();
        }
        MeshFilter Part(string name, Material material, ShadowCastingMode shadows, out Mesh mesh)
        {
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(transform, false);
            mesh = new Mesh { name = name, indexFormat = IndexFormat.UInt32 };
            mesh.MarkDynamic();
            var filter = go.GetComponent<MeshFilter>(); filter.sharedMesh = mesh;
            var renderer = go.GetComponent<MeshRenderer>(); renderer.sharedMaterial = material;
            renderer.shadowCastingMode = shadows; renderer.receiveShadows = true;
            renderer.lightProbeUsage = LightProbeUsage.BlendProbes; renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            return filter;
        }

        /// <summary>Grows this pooled chunk at <paramref name="coord"/>, with the player's changes to it.</summary>
        internal void Load(Vector2Int coord, ChunkLayout layout)
        {
            Coord = coord; Layout = layout;
            name = "Chunk " + coord.x + ", " + coord.y;
            transform.position = WorldGrid.Centre(coord);
            gameObject.SetActive(true);
            BuildGround();
            BuildFloor();
            BuildGrass();
            int today = WorldStreamer.Today;
            ChunkKit kit = streamer.kit;
            for (int i = 0; i < layout.trees.Count; i++)
            {
                ChunkLayout.Plant plant = layout.trees[i];
                string id = WorldGrid.ResourceId(coord, "tree", plant.cell);
                int felled = streamer.ChangedOn(id);
                if (felled >= 0 && today >= felled + ChunkTree.RegrowDays) { streamer.Forget(id); felled = -1; }
                ChunkTree tree = streamer.TakeTree();
                tree.Plant(this, i, id, plant.at, plant.yaw, plant.scale, streamer.TreeHeight(plant.variant) * plant.scale, felled >= 0,
                    plant.variant < kit.trees.Length ? kit.trees[plant.variant] : null, kit.stump);
                trees.Add(tree);
            }
            for (int i = 0; i < layout.rocks.Count; i++)
            {
                ChunkLayout.Plant plant = layout.rocks[i];
                string id = WorldGrid.ResourceId(coord, "rock", plant.cell);
                BreakableRock rock = streamer.TakeRock(plant, id);
                int broken = streamer.ChangedOn(id);
                if (broken >= 0 && today >= broken + rock.regrowDays) { streamer.Forget(id); broken = -1; }
                if (broken >= 0) rock.Break(broken);
                rock.Struck += Lift;
                rocks.Add(rock);
            }
            for (int i = 0; i < layout.berries.Count; i++)
            {
                ChunkLayout.Plant plant = layout.berries[i];
                string id = WorldGrid.ResourceId(coord, "berry", plant.cell);
                BerryKind kind = Berries.Kind(plant.variant);
                int picked = streamer.ChangedOn(id);
                if (picked >= 0 && today >= picked + kind.regrowDays) { streamer.Forget(id); picked = -1; }
                BerryBush bush = streamer.TakeBerry();
                bush.Plant(this, i, id, kind, plant.at, plant.yaw, plant.scale, picked,
                    kit.berryBushes != null && plant.variant < kit.berryBushes.Length ? kit.berryBushes[plant.variant] : null);
                berries.Add(bush);
            }
            // Bushes, fallen logs and stumps stand in the way; mushrooms and ferns are walked through like the grass.
            foreach (ChunkLayout.Plant plant in layout.bushes)
                if (plant.variant < kit.bushes.Length) Solid(plant, kit.bushes[plant.variant]);
            if (kit.details != null)
                foreach (ChunkLayout.Plant plant in layout.details)
                    if (plant.variant < kit.details.Length && ChunkKit.SolidDetail(plant.variant)) Solid(plant, kit.details[plant.variant]);
            RebuildFlora();
        }
        /// <summary>Hands its trees and rocks back to the pool and hides.</summary>
        internal void Unload()
        {
            foreach (ChunkTree tree in trees) streamer.GiveBack(tree);
            foreach (BreakableRock rock in rocks) { rock.Struck -= Lift; streamer.GiveBack(rock); }
            foreach (BerryBush bush in berries) streamer.GiveBack(bush);
            foreach (CapsuleCollider solid in undergrowth) streamer.GiveBack(solid);
            trees.Clear(); rocks.Clear(); berries.Clear(); undergrowth.Clear(); lifted.Clear();
            Layout = null;
            gameObject.SetActive(false);
        }

        void Solid(ChunkLayout.Plant plant, Mesh look)
        {
            CapsuleCollider solid = look ? streamer.TakeSolid(plant, look) : null;
            if (solid) undergrowth.Add(solid);
        }

        /// <summary>Whether the streamed ground is drawn at this point: where the streamed chunks lay the ground (not where
        /// the scene brings its own, the village meadow, a terrain), and on the rising land past the world's edge.</summary>
        public static bool DrawsGround(float x, float z) => ChunkLayout.Outside(x, z) > 0f || EnvironmentRules.StreamedAt(x, z);

        // ---- The ground: flat where the world is farmed and built on, with holes where the scene has ground of its own.
        void BuildGround()
        {
            Rect area = Layout.area;
            const float step = 1f;
            int nx = Mathf.RoundToInt(area.width / step), nz = Mathf.RoundToInt(area.height / step);
            points.Clear(); tints.Clear(); corners.Clear();
            for (int j = 0; j <= nz; j++) for (int i = 0; i <= nx; i++)
            {
                float x = area.xMin + i * step, z = area.yMin + j * step;
                points.Add(new Vector3(x, ChunkLayout.Height(x, z), z) - transform.position);
                tints.Add(Tone(x, z));
            }
            for (int j = 0; j < nz; j++) for (int i = 0; i < nx; i++)
            {
                if (!DrawsGround(area.xMin + (i + .5f) * step, area.yMin + (j + .5f) * step)) continue;
                int a = j * (nx + 1) + i;
                corners.Add(a); corners.Add(a + nx + 1); corners.Add(a + nx + 2);
                corners.Add(a); corners.Add(a + nx + 2); corners.Add(a + 1);
            }
            groundMesh.Clear();
            groundMesh.SetVertices(points); groundMesh.SetColors(tints); groundMesh.SetTriangles(corners, 0);
            groundMesh.RecalculateNormals(); groundMesh.RecalculateBounds();
        }
        static readonly Color Deep = ArtPalette.GrassDeep, Light = ArtPalette.GrassLight, Sun = ArtPalette.GrassSun, Moss = ArtPalette.GrassMoss,
            Hill = ArtPalette.GrassHill, Clover = ArtPalette.GrassClover, Ochre = ArtPalette.GrassDry, Earth = ArtPalette.EarthWorn;
        /// <summary>The ground's colour, in linear space: the meadow's greens with broad patches of clover and sun-dried
        /// grass, mossier under the woods and duller on the hills past the edge; out past the village, soft patches of bare
        /// earth and a worn verge along the paths, round the buildings and at the edges of the fields, so they sit in the
        /// land. The village meadow is painted from this same function (VillageBuilder.MeadowTone) and none of that reaches
        /// it, so there is never a seam at its edge.</summary>
        public static Color Tone(float x, float z)
        {
            float cloud = Mathf.PerlinNoise(x * .13f + 28f, z * .13f + 39f), small = Mathf.PerlinNoise(x * .69f + 10f, z * .69f + 18f);
            Color color = Color.Lerp(Color.Lerp(Deep, Light, Mathf.SmoothStep(0f, 1f, cloud)), Sun, small * .2f);
            float fromVillage = Mathf.Max(Mathf.Abs(x), Mathf.Abs(z));
            float away = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(24f, 36f, fromVillage));
            // Broad patches of deeper clover and warm, sun-dried grass, so open land is never one flat green: softer in the
            // village, where paths and gardens already break it up, and only a little stronger out in the wild, so the land
            // past the village reads as the same meadow from the high camera (no seam at its edge).
            float varied = Mathf.Lerp(.7f, .8f, away);
            float patch = Mathf.PerlinNoise(x * .031f + 71f, z * .031f + 13f), dry = Mathf.PerlinNoise(x * .022f + 5f, z * .022f + 90f);
            color = Color.Lerp(color, Clover, Mathf.SmoothStep(.45f, .75f, patch) * .45f * varied);
            color = Color.Lerp(color, Ochre, Mathf.SmoothStep(.55f, .8f, dry) * .35f * varied);
            float woods = ChunkLayout.Wood(x, z) * away;
            color = Color.Lerp(color, Moss, woods * .55f);
            if (away > 0f)
            {
                float bare = Mathf.SmoothStep(.6f, .8f, Mathf.PerlinNoise(x * .05f + 300f, z * .05f + 120f)) * .32f * (1f - woods * .5f)
                    * (.55f + .45f * Mathf.PerlinNoise(x * .23f + 61f, z * .23f + 17f));
                float verge = 1f - Mathf.SmoothStep(0f, 1f, EnvironmentRules.FromEdge(new Vector3(x, 0f, z), 2.4f) / 2.4f);
                color = Color.Lerp(color, Earth, Mathf.Max(bare, verge * .5f) * away);
            }
            float outside = ChunkLayout.Outside(x, z);
            if (outside > 0f) color = Color.Lerp(color, Hill, Mathf.Clamp01(outside / 50f) * .6f);
            return color.linear;
        }
        // The solid ground: a box a metre deep under the chunk where the streamed ground lies, cut round wherever the scene
        // brings ground of its own (the village meadow…).
        void BuildFloor()
        {
            var boxes = new List<Rect>();
            Rect chunk = WorldGrid.Bounds(Coord);
            if (EnvironmentRules.HasStreamed && chunk.Overlaps(EnvironmentRules.Streamed))
            {
                Rect s = EnvironmentRules.Streamed;
                boxes.Add(Rect.MinMaxRect(Mathf.Max(chunk.xMin, s.xMin), Mathf.Max(chunk.yMin, s.yMin), Mathf.Min(chunk.xMax, s.xMax), Mathf.Min(chunk.yMax, s.yMax)));
                foreach (Rect hole in EnvironmentRules.OwnGround)
                {
                    var cut = new List<Rect>();
                    foreach (Rect r in boxes) Subtract(r, hole, cut);
                    boxes = cut;
                }
            }
            while (floors.Count < boxes.Count) floors.Add(floor.gameObject.AddComponent<BoxCollider>());
            for (int i = 0; i < floors.Count; i++)
            {
                floors[i].enabled = i < boxes.Count;
                if (i >= boxes.Count) continue;
                Rect r = boxes[i];
                floors[i].center = new Vector3(r.center.x, -.5f, r.center.y) - transform.position;
                floors[i].size = new Vector3(r.width, 1f, r.height);
            }
        }

        // What is left of a rectangle with another taken out of it: up to four rectangles round the hole.
        static void Subtract(Rect r, Rect hole, List<Rect> into)
        {
            if (!r.Overlaps(hole)) { into.Add(r); return; }
            Rect h = Rect.MinMaxRect(Mathf.Max(r.xMin, hole.xMin), Mathf.Max(r.yMin, hole.yMin), Mathf.Min(r.xMax, hole.xMax), Mathf.Min(r.yMax, hole.yMax));
            if (h.yMin > r.yMin) into.Add(Rect.MinMaxRect(r.xMin, r.yMin, r.xMax, h.yMin));
            if (h.yMax < r.yMax) into.Add(Rect.MinMaxRect(r.xMin, h.yMax, r.xMax, r.yMax));
            if (h.xMin > r.xMin) into.Add(Rect.MinMaxRect(r.xMin, h.yMin, h.xMin, h.yMax));
            if (h.xMax < r.xMax) into.Add(Rect.MinMaxRect(h.xMax, h.yMin, r.xMax, h.yMax));
        }

        // ---- The grass carpet: tiles of blades and the wildflowers, minus whatever has been cut or built on.
        void BuildGrass()
        {
            ChunkKit kit = streamer.kit;
            parts.Clear();
            float tile = ChunkLayout.GrassTile;
            foreach (Vector4 g in Layout.grass)
            {
                int variant = (int)g.z;
                if (variant < 0 || variant >= kit.grassTiles.Length || !kit.grassTiles[variant]) continue;
                Vector3 centre = new Vector3(g.x + tile * .5f, 0f, g.y + tile * .5f) - transform.position;
                parts.Add(new CombineInstance { mesh = kit.grassTiles[variant], transform = Matrix4x4.TRS(centre, Quaternion.Euler(0f, g.w * 90f, 0f), Vector3.one) });
            }
            foreach (ChunkLayout.Plant plant in Layout.flowers)
                if (plant.variant < kit.flowers.Length && kit.flowers[plant.variant])
                    parts.Add(new CombineInstance { mesh = kit.flowers[plant.variant], transform = Placed(plant) });
            foreach (ChunkLayout.Plant plant in Layout.tufts)
                if (plant.variant < kit.tufts.Length && kit.tufts[plant.variant])
                    parts.Add(new CombineInstance { mesh = kit.tufts[plant.variant], transform = Placed(plant) });
            grassMesh.Clear();
            if (parts.Count > 0) grassMesh.CombineMeshes(parts.ToArray(), true, true);
            parts.Clear();
            // Grass the sickle cut or a block covered stays gone, and none grows through paths, buildings, fields, water,
            // hand-made places or ground the scene brings itself.
            MeadowFarming field = streamer.field;
            bool shaped = EnvironmentRules.AnyIn(WorldGrid.Bounds(Coord));
            if (shaped || (field && field.AnyCut(Bounds())))
            {
                grassMesh.GetVertices(points);
                grassMesh.GetTriangles(corners, 0);
                kept.Clear();
                Vector3 origin = transform.position;
                for (int i = 0; i < corners.Count; i += 3)
                {
                    bool gone = false;
                    for (int k = 0; k < 3 && !gone; k++)
                    {
                        Vector3 p = points[corners[i + k]] + origin;
                        gone = (field && field.IsCut(p)) || (k == 0 && shaped && (EnvironmentRules.Blocked(p, .15f) || EnvironmentRules.OnOwnGround(p.x, p.z)));
                    }
                    if (!gone) { kept.Add(corners[i]); kept.Add(corners[i + 1]); kept.Add(corners[i + 2]); }
                }
                grassMesh.SetTriangles(kept, 0);
            }
            grassMesh.RecalculateBounds();
        }
        Matrix4x4 Placed(ChunkLayout.Plant plant) =>
            Matrix4x4.TRS(plant.at - transform.position, Quaternion.Euler(0f, plant.yaw, 0f), Vector3.one * plant.scale);
        /// <summary>The chunk on the ground, a little above and below.</summary>
        public Bounds Bounds()
        {
            Rect r = new Rect(WorldGrid.Corner(Coord).x, WorldGrid.Corner(Coord).z, WorldGrid.ChunkSize, WorldGrid.ChunkSize);
            return new Bounds(new Vector3(r.center.x, 0f, r.center.y), new Vector3(r.width, 4f, r.height));
        }

        // ---- The flora: standing trees, stumps, bushes and rocks in one mesh. A tree being chopped or falling, or a rock
        // being struck, is drawn on its own.
        public void RebuildFlora()
        {
            ChunkKit kit = streamer.kit;
            parts.Clear();
            for (int i = 0; i < trees.Count && i < Layout.trees.Count; i++)
            {
                ChunkTree tree = trees[i]; ChunkLayout.Plant plant = Layout.trees[i];
                if (tree.IsStump) { if (kit.stump) parts.Add(new CombineInstance { mesh = kit.stump, transform = Placed(plant) }); }
                else if (!tree.Lifted && plant.variant < kit.trees.Length) parts.Add(new CombineInstance { mesh = kit.trees[plant.variant], transform = Placed(plant) });
            }
            foreach (ChunkLayout.Plant plant in Layout.wildwood)
                if (plant.variant < kit.trees.Length) parts.Add(new CombineInstance { mesh = kit.trees[plant.variant], transform = Placed(plant) });
            foreach (ChunkLayout.Plant plant in Layout.bushes)
                if (plant.variant < kit.bushes.Length) parts.Add(new CombineInstance { mesh = kit.bushes[plant.variant], transform = Placed(plant) });
            // The woodland floor: logs, stumps, mushrooms and ferns.
            if (kit.details != null)
                foreach (ChunkLayout.Plant plant in Layout.details)
                    if (plant.variant < kit.details.Length && kit.details[plant.variant]) parts.Add(new CombineInstance { mesh = kit.details[plant.variant], transform = Placed(plant) });
            // Berry bushes laden while ripe, bare once picked or out of season.
            for (int i = 0; i < berries.Count && i < Layout.berries.Count; i++)
            {
                ChunkLayout.Plant plant = Layout.berries[i];
                Mesh[] looks = berries[i].Ripe ? kit.berryBushes : kit.berryBare;
                if (looks != null && plant.variant < looks.Length && looks[plant.variant]) parts.Add(new CombineInstance { mesh = looks[plant.variant], transform = Placed(plant) });
            }
            leafPart.Clear();
            if (parts.Count > 0) leafPart.CombineMeshes(parts.ToArray(), true, true);
            parts.Clear();
            drawn.Clear();
            for (int i = 0; i < rocks.Count && i < Layout.rocks.Count; i++)
            {
                bool shown = Shown(rocks[i]);
                drawn.Add(shown);
                ChunkLayout.Plant plant = Layout.rocks[i];
                if (shown && kit.rocks.Length > 0) parts.Add(new CombineInstance { mesh = kit.rocks[Mathf.Clamp(plant.variant, 0, kit.rocks.Length - 1)], transform = Placed(plant) });
            }
            foreach (ChunkLayout.Plant plant in Layout.pebbles)
                if (plant.variant < kit.pebbles.Length && kit.pebbles[plant.variant]) parts.Add(new CombineInstance { mesh = kit.pebbles[plant.variant], transform = Placed(plant) });
            stonePart.Clear();
            if (parts.Count > 0) stonePart.CombineMeshes(parts.ToArray(), true, true);
            parts.Clear();
            floraMesh.Clear();
            // Leaves and stones: two submeshes, two materials, one renderer.
            bool stones = stonePart.vertexCount > 0;
            if (stones) floraMesh.CombineMeshes(new[]{ new CombineInstance { mesh = leafPart }, new CombineInstance { mesh = stonePart } }, false, false);
            else if (leafPart.vertexCount > 0) floraMesh.CombineMeshes(new[]{ new CombineInstance { mesh = leafPart } }, true, false);
            floraRenderer.sharedMaterials = stones ? new[]{ kit.flora, kit.stone } : new[]{ kit.flora };
            floraMesh.RecalculateBounds();
        }
        bool Shown(BreakableRock rock) => !rock.Broken && !lifted.Contains(rock);
        // The first blow on a rock lifts it into its own renderer, so it can shake.
        void Lift(BreakableRock rock)
        {
            if (!lifted.Add(rock)) return;
            streamer.ShowRock(rock, true);
            RebuildFlora();
        }
        /// <summary>A rock broken or grown back since the flora mesh was last built: build it again.</summary>
        internal void TendRocks()
        {
            for (int i = 0; i < rocks.Count && i < drawn.Count; i++)
                if (Shown(rocks[i]) != drawn[i]) { RebuildFlora(); return; }
        }
        /// <summary>A tree was felled: its stump shows, and the chunk remembers the day.</summary>
        internal void Felled(ChunkTree tree)
        {
            streamer.Record(tree.Id, WorldStreamer.Today);
            RebuildFlora();
        }
        /// <summary>A berry bush was picked: it shows bare, and the chunk remembers the day.</summary>
        internal void Picked(BerryBush bush)
        {
            streamer.Record(bush.Id, bush.PickedOn);
            RebuildFlora();
        }
        /// <summary>Stumps whose day has come grow back, and berry bushes fruit again (or come into or go out of season).
        /// True when any did.</summary>
        internal bool Regrow(int today)
        {
            bool any = berries.Count > 0;
            foreach (BerryBush bush in berries) if (bush.Regrow(today)) streamer.Forget(bush.Id);
            foreach (ChunkTree tree in trees)
            {
                if (!tree.IsStump || tree.Felling) continue;
                int felled = streamer.ChangedOn(tree.Id);
                if (felled >= 0 && today < felled + ChunkTree.RegrowDays) continue;
                streamer.Forget(tree.Id); tree.Regrow(); any = true;
            }
            if (any) RebuildFlora();
            return any;
        }
        /// <summary>Whether a bush grows on this square (for building and tilling, which it is in the way of).</summary>
        public bool Undergrowth(Vector3 at, float half)
        {
            if (Layout == null) return false;
            foreach (ChunkLayout.Plant bush in Layout.bushes)
            {
                float reach = half + .55f * bush.scale;
                if (Mathf.Abs(bush.at.x - at.x) < reach && Mathf.Abs(bush.at.z - at.z) < reach) return true;
            }
            foreach (ChunkLayout.Plant bush in Layout.berries)
            {
                float reach = half + .5f * bush.scale;
                if (Mathf.Abs(bush.at.x - at.x) < reach && Mathf.Abs(bush.at.z - at.z) < reach) return true;
            }
            return false;
        }
    }
}
