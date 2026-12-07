using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace CozyQuest
{
    /// <summary>Marks a built block's collider, so a click on it finds the block.</summary>
    public sealed class BuiltBlock : MonoBehaviour { public Vector3Int cell; }

    /// <summary>Everything built with the hammer: blocks on a one-metre grid over the meadow, up to eight high. Blocks
    /// are drawn as one mesh for each eight-by-eight patch and each level, so a house is a handful of draw calls; each
    /// block keeps its own collider. Standing inside a building, everything above the floor you stand on is hidden, so
    /// the camera sees in. Doors open with {Use}; lanterns light up after dark.</summary>
    public sealed class BuildWorld : MonoBehaviour
    {
        public BlockCatalog catalog;
        public Material material;
        [Tooltip("Chimney smoke (ChimneySmoke), from any chimney built with a mouth.")] public Material smoke;
        [Tooltip("Windows lit of an evening (Handmade.WindowLight); none: no lit windows.")] public Material windowLight;
        [Tooltip("Tall grass and wildflowers grown along the outside foot of walls built on the ground (the streamed world's own), "
            + "in this material; none: bare feet.")] public Material edgeGrass;
        public Mesh[] edgeTufts = Array.Empty<Mesh>(), edgeFlowers = Array.Empty<Mesh>();
        public MeadowFarming field;
        [Tooltip("The lanes, the buildings, the props and the pond: areas in world space that are not built on.")] public Bounds[] keepClear = Array.Empty<Bounds>();
        [Tooltip("Bushes that give way to a block built over them, and come back when it is taken down.")] public Transform[] undergrowth = Array.Empty<Transform>();
        public const int MaxLevel = 15, Chunk = 8;
        /// <summary>The town kit's pieces stand on a lattice of this many metres.</summary>
        public const int Lattice = 3;
        /// <summary>How high a floor stands.</summary>
        public const float SlabTop = .15f;
        public float ground = 0f;
        public static BuildWorld Active { get; private set; }
        struct Placed { public string block; public int turn; public Vector3Int origin; }
        readonly Dictionary<Vector3Int, Placed> cells = new Dictionary<Vector3Int, Placed>();
        // Every block by its origin: a town kit wall fills only its edge, not the cell it stands from.
        readonly Dictionary<Vector3Int, Placed> origins = new Dictionary<Vector3Int, Placed>();
        readonly Dictionary<Vector3Int, GameObject> solids = new Dictionary<Vector3Int, GameObject>();
        readonly Dictionary<Vector3Int, MeshRenderer> patches = new Dictionary<Vector3Int, MeshRenderer>();
        readonly Dictionary<Vector3Int, MeshRenderer> litPatches = new Dictionary<Vector3Int, MeshRenderer>();
        readonly Dictionary<Vector3Int, MeshFilter> edgePatches = new Dictionary<Vector3Int, MeshFilter>();
        readonly HashSet<Vector3Int> dirty = new HashSet<Vector3Int>();
        readonly List<Light> lanterns = new List<Light>();
        readonly HashSet<Transform> tucked = new HashSet<Transform>();
        Transform root;
        VillagePlayer player;
        public event Action Changed;
        /// <summary>How many blocks stand, counting a door once.</summary>
        public int Count => origins.Count;
        public bool Inside { get; private set; }
        bool hasHome;
        Vector3Int homeCell;
        /// <summary>Whether the player has claimed one of their buildable homestead flags as their active home.</summary>
        public bool HasHome => hasHome;
        public Vector3Int HomeCell => homeCell;

        void OnEnable() { Active = this; root = transform; }
        void OnDisable() { if (Active == this) Active = null; }

        /// <summary>The cell of the ground in a column: the wide lands' hills (their height, to the nearest metre, a little sunk
        /// rather than floating), 0 on the vale's own level ground and wherever they are not.</summary>
        public static int GroundCell(int x, int z) =>
            WideLands.Loaded && WideLands.Inside(x + .5f, z + .5f) && !EnvironmentRules.OnOwnGround(x + .5f, z + .5f) ? Mathf.RoundToInt(WideLands.Height(x + .5f, z + .5f) - .15f) : 0;
        public Vector3Int CellOf(Vector3 world) => new Vector3Int(Mathf.FloorToInt(world.x), Mathf.FloorToInt(world.y - ground + .02f), Mathf.FloorToInt(world.z));
        public Vector3 Base(Vector3Int cell) => new Vector3(cell.x + .5f, ground + cell.y, cell.z + .5f);
        public Vector3 Centre(Vector3Int cell) => Base(cell) + Vector3.up * .5f;
        public bool Has(Vector3Int cell) => cells.ContainsKey(cell);
        /// <summary>Whether a block stands from this cell (its origin), whether or not it fills it.</summary>
        public bool Stands(Vector3Int cell) => origins.ContainsKey(cell);
        public BlockType At(Vector3Int cell, out Vector3Int origin, out int turn)
        {
            origin = cell; turn = 0;
            if (!cells.TryGetValue(cell, out Placed placed) && !origins.TryGetValue(cell, out placed)) return null;
            origin = placed.origin; turn = placed.turn;
            return catalog ? catalog.Find(placed.block) : null;
        }
        /// <summary>The highest free cell of a column, for building up where you stand facing.</summary>
        public Vector3Int Top(int x, int z)
        {
            int ground = GroundCell(x, z), level = ground;
            while (level <= ground + MaxLevel && cells.ContainsKey(new Vector3Int(x, level, z))) level++;
            return new Vector3Int(x, level, z);
        }

        /// <summary>Why this block cannot go here, or null when it can. A plan checks its cells with support already given.</summary>
        public string Blocked(Vector3Int cell, BlockType block, VillagePlayer by, bool needsSupport = true, int turn = 0)
        {
            if (block == null) return Lang.T("build.nothing");
            if (block.span > 1 && cell != Snap(cell)) return Lang.T("build.taken");
            foreach (Vector3Int off in block.Cells(turn & 3))
            {
                var at = cell + off;
                int ground = GroundCell(at.x, at.z);
                if (at.y < ground - 1 || at.y > ground + MaxLevel) return Lang.T("build.too_high");
                if (cells.ContainsKey(at)) return Lang.T("build.taken");
                string reason = Ground(at, by);
                if (reason != null) return reason;
            }
            if (needsSupport && cell.y > GroundCell(cell.x, cell.z) && !Supported(cell, block, turn & 3)) return Lang.T("build.unsupported");
            return null;
        }
        // Something under it, or beside it, holds it up. A town kit piece is held up by what stands under or beside any
        // cell of its footprint, or anywhere in the square beneath it.
        bool Supported(Vector3Int cell, BlockType block, int turn)
        {
            var own = new HashSet<Vector3Int>();
            foreach (Vector3Int off in block.Cells(turn)) own.Add(cell + off);
            foreach (Vector3Int at in own)
            {
                foreach (var side in new[]{ Vector3Int.down, Vector3Int.left, Vector3Int.right, new Vector3Int(0, 0, 1), new Vector3Int(0, 0, -1) })
                    if (!own.Contains(at + side) && cells.ContainsKey(at + side)) return true;
            }
            if (block.span > 1)
                for (int x = -1; x <= 1; x++) for (int z = -1; z <= 1; z++) if (cells.ContainsKey(cell + new Vector3Int(x, -1, z))) return true;
            return false;
        }
        /// <summary>The town kit's lattice square a cell falls in: its middle cell, at the foot of its storey.</summary>
        public static Vector3Int Snap(Vector3Int cell)
        {
            // Its storeys counted from the ground under the square's middle (level ground: from 0, as always).
            int x = FloorTo(cell.x) + 1, z = FloorTo(cell.z) + 1, ground = GroundCell(x, z);
            return new Vector3Int(x, ground + FloorTo(cell.y - ground), z);
        }
        static int FloorTo(int v) => Mathf.FloorToInt(v / (float)Lattice) * Lattice;
        // The ground and whatever stands in the cell: paths, buildings, plots, the pond, trees, the wanderer.
        string Ground(Vector3Int cell, VillagePlayer by)
        {
            Vector3 centre = Centre(cell);
            var box = new Bounds(centre, new Vector3(.9f, .9f, .9f));
            if (field)
            {
                if (cell.y == GroundCell(cell.x, cell.z) && field.meadow && !OnGround(centre)) return Lang.T("build.off_meadow");
                foreach (FarmPlot plot in field.plots)
                    if (plot && plot.gameObject.activeSelf && Mathf.Abs(plot.transform.position.x - centre.x) < .5f + MeadowFarming.TileSize * .5f
                        && Mathf.Abs(plot.transform.position.z - centre.z) < .5f + MeadowFarming.TileSize * .5f && cell.y < 2) return Lang.T("build.on_plot");
            }
            foreach (Bounds area in keepClear) if (area.Intersects(box)) return Lang.T("build.keep_clear");
            if (cell.y < 2 && WorldStreamer.Active && WorldStreamer.Active.Undergrowth(centre, .45f)) return Lang.T("till.in_way");
            foreach (Collider hit in Physics.OverlapBox(centre, box.extents, Quaternion.identity, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                if (field && field.IsGround(hit)) continue;
                if (hit.GetComponentInParent<BuiltBlock>() || hit.GetComponentInParent<VillagePlayer>()) continue;
                return Lang.T("till.in_way");
            }
            if (by)
            {
                Vector3 feet = by.transform.position;
                if (Mathf.Abs(feet.x - centre.x) < .8f && Mathf.Abs(feet.z - centre.z) < .8f && feet.y < centre.y + .5f && feet.y + 1.8f > centre.y - .5f)
                    return Lang.T("build.step_aside");
            }
            return null;
        }

        // The village meadow, or loaded ground anywhere in the world clear of its edge.
        bool OnGround(Vector3 centre)
        {
            Bounds meadow = field.meadow.bounds;
            if (meadow.Contains(new Vector3(centre.x, meadow.center.y, centre.z))) return true;
            return WorldStreamer.Active && WorldStreamer.Active.Roams(centre, 1f);
        }

        /// <summary>The cell a block is known by: its own for a one-metre block; for a town kit piece the first cell it
        /// fills (a wall's edge, a floor's middle, a roof's column), so one square holds a floor, walls on its edges and a
        /// roof at once. <paramref name="cell"/> may be any cell of the square.</summary>
        public static Vector3Int KeyOf(Vector3Int cell, BlockType block, int turn)
        {
            if (block == null || block.span <= 1) return cell;
            Vector3Int home = Snap(cell);
            foreach (Vector3Int off in block.Cells(turn & 3)) return home + off;
            return home;
        }
        /// <summary>The cell a block stands from: a town kit piece its square's middle.</summary>
        static Vector3Int HomeOf(Vector3Int key, BlockType block) => block != null && block.span > 1 ? Snap(key) : key;

        public bool Place(Vector3Int cell, BlockType block, int turn)
        {
            if (block == null) return false;
            Vector3Int home = HomeOf(cell, block), key = KeyOf(cell, block, turn);
            var placed = new Placed { block = block.id, turn = turn & 3, origin = key };
            origins[key] = placed;
            foreach (Vector3Int off in block.Cells(turn & 3))
            {
                cells[home + off] = placed;
                if (home.y + off.y == GroundCell(home.x + off.x, home.z + off.z)) ClearGround(home + off);
            }
            MakeSolid(key, home, block, turn & 3);
            Dirty(key);
            Changed?.Invoke();
            return true;
        }
        /// <summary>Takes a block down (the whole door when either half is chosen). Returns what it was.</summary>
        public BlockType Remove(Vector3Int cell)
        {
            BlockType block = At(cell, out Vector3Int origin, out int turn);
            if (block == null) return null;
            Vector3Int home = HomeOf(origin, block);
            foreach (Vector3Int off in block.Cells(turn)) cells.Remove(home + off);
            origins.Remove(origin);
            if (hasHome && origin == homeCell) { hasHome = false; Changed?.Invoke(); }
            if (solids.TryGetValue(origin, out GameObject solid)) { if (solid) Destroy(solid); solids.Remove(origin); }
            // A bush that gave way comes back once nothing stands on it.
            foreach (Transform plant in new List<Transform>(tucked))
                if (plant && !Covers(plant.position)) { plant.gameObject.SetActive(true); tucked.Remove(plant); }
            Dirty(origin);
            Changed?.Invoke();
            return block;
        }

        /// <summary>Marks a built homestead flag as the player's current settlement. The original village remains part
        /// of the map; this only decides where Return Home places the player.</summary>
        public bool SetHome(Vector3Int cell)
        {
            BlockType block = At(cell, out Vector3Int origin, out _);
            if (block == null || block.id != "homestead_flag") return false;
            hasHome = true;
            homeCell = origin;
            Changed?.Invoke();
            return true;
        }

        public bool IsHome(Vector3Int cell) => hasHome && homeCell == cell;
        /// <summary>Where every homestead flag built stands (its foot), each claiming the land round it (HomesteadClaim).</summary>
        public IEnumerable<Vector3> Flags { get { foreach (var pair in origins) if (pair.Value.block == "homestead_flag") yield return Base(pair.Key); } }

        /// <summary>The clear square directly south of the claimed flag, a little above the meadow.</summary>
        public Vector3 HomeSpawn => Base(homeCell) + new Vector3(0f, .12f, -1.1f);

        /// <summary>Restores the selected homestead after its blocks have been restored from a save.</summary>
        public void RestoreHome(bool savedHasHome, Vector3Int savedCell)
        {
            hasHome = false;
            if (savedHasHome) SetHome(savedCell);
        }
        void Dirty(Vector3Int cell) => dirty.Add(PatchOf(cell));
        // Building on the meadow clears the grass under the block, the way the sickle does, and tucks away a bush.
        void ClearGround(Vector3Int cell)
        {
            Vector3 at = Base(cell);
            if (field) field.ClearUnder(at);
            foreach (Transform plant in undergrowth)
                if (plant && plant.gameObject.activeSelf && Near(plant.position, at)) { plant.gameObject.SetActive(false); tucked.Add(plant); }
        }
        static bool Near(Vector3 plant, Vector3 cell) => Mathf.Abs(plant.x - cell.x) < .9f && Mathf.Abs(plant.z - cell.z) < .9f;
        bool Covers(Vector3 plant)
        {
            foreach (var pair in cells) if (pair.Key.y == GroundCell(pair.Key.x, pair.Key.z) && Near(plant, Base(pair.Key))) return true;
            return false;
        }
        static Vector3Int PatchOf(Vector3Int cell) => new Vector3Int(Mathf.FloorToInt(cell.x / (float)Chunk), cell.y, Mathf.FloorToInt(cell.z / (float)Chunk));

        // Each block's collider: a box for walls and floors, its own boxes for the lighter pieces, its own convex shape for
        // slopes and steps, the frame and a swinging leaf for a door or a gate; and a light for a lamp or a fire.
        void MakeSolid(Vector3Int cell, Vector3Int home, BlockType block, int turn)
        {
            var go = new GameObject("Built " + block.id);
            go.transform.SetParent(root, false);
            go.transform.SetPositionAndRotation(Base(home), Quaternion.Euler(0, 90f * turn, 0));
            go.AddComponent<BuiltBlock>().cell = cell;
            void Box(Vector3 centre, Vector3 size) { var box = go.AddComponent<BoxCollider>(); box.center = centre; box.size = size; }
            // The leaf hangs on a hinge at the left of the opening, and {Use} swings it.
            void Leaf(Vector3 centre, Vector3 size, float reach)
            {
                if (!block.collider) return;
                var hinge = new GameObject("Door hinge"); hinge.transform.SetParent(go.transform, false); hinge.transform.localPosition = new Vector3(-.4f, 0, 0);
                var leaf = new GameObject("Door leaf", typeof(MeshFilter), typeof(MeshRenderer)); leaf.transform.SetParent(hinge.transform, false);
                leaf.GetComponent<MeshFilter>().sharedMesh = block.collider; leaf.GetComponent<MeshRenderer>().sharedMaterial = material;
                var leafBox = leaf.AddComponent<BoxCollider>(); leafBox.center = centre; leafBox.size = size;
                var near = go.AddComponent<SphereCollider>(); near.isTrigger = true; near.radius = 1.2f; near.center = new Vector3(0, reach, 0);
                var door = go.AddComponent<HingedDoor>(); door.leaf = hinge.transform; door.openAngle = -100f;
            }
            if (block.span > 1) KitSolid(go, block);
            else switch (block.shape)
            {
                case BlockShape.Cube: Box(new Vector3(0, .5f, 0), Vector3.one); break;
                case BlockShape.Slab: Box(new Vector3(0, SlabTop * .5f, 0), new Vector3(1f, SlabTop, 1f)); break;
                case BlockShape.Fence: Box(new Vector3(0, .45f, 0), new Vector3(1f, .9f, .16f)); break;
                case BlockShape.Post: Box(new Vector3(0, .5f, 0), new Vector3(.24f, 1f, .24f)); break;
                case BlockShape.Lantern: Box(new Vector3(0, .6f, 0), new Vector3(.24f, 1.2f, .24f)); break;
                case BlockShape.Door:
                    Box(new Vector3(-.45f, 1f, 0), new Vector3(.1f, 2f, 1f)); Box(new Vector3(.45f, 1f, 0), new Vector3(.1f, 2f, 1f)); Box(new Vector3(0, 1.93f, 0), new Vector3(1f, .14f, 1f));
                    Leaf(new Vector3(.4f, .95f, 0), new Vector3(.8f, 1.9f, .08f), 1f);
                    break;
                case BlockShape.Gate:
                    Box(new Vector3(-.46f, .5f, 0), new Vector3(.1f, 1f, .16f)); Box(new Vector3(.46f, .5f, 0), new Vector3(.1f, 1f, .16f));
                    Leaf(new Vector3(.4f, .47f, 0), new Vector3(.8f, .8f, .08f), .5f);
                    break;
                case BlockShape.Boxes:
                    foreach (Bounds box in block.boxes) Box(box.center, box.size);
                    if (block.boxes.Length == 0) Box(new Vector3(0, .5f, 0), Vector3.one);
                    break;
                default:
                    if (block.collider) { var mesh = go.AddComponent<MeshCollider>(); mesh.sharedMesh = block.collider; mesh.convex = true; }
                    else Box(new Vector3(0, .5f, 0), Vector3.one);
                    break;
            }
            // A built well or pond can be drunk from, like the village's own.
            if (block.design == "well") go.AddComponent<DrinkingWater>().place = "water.well";
            else if (block.material == "water") go.AddComponent<DrinkingWater>().place = "water.pond";
            // A lamp or a fire lights up after dark (a lantern from before the designs had its light at the top).
            Vector3 glow = block.glow != Vector3.zero ? block.glow : block.shape == BlockShape.Lantern ? new Vector3(0, 1.05f, 0) : Vector3.zero;
            if (glow != Vector3.zero)
            {
                var lamp = new GameObject("Lantern light", typeof(Light)); lamp.transform.SetParent(go.transform, false); lamp.transform.localPosition = glow;
                Light light = lamp.GetComponent<Light>(); light.type = LightType.Point; light.color = new Color(1f, .82f, .54f); light.range = 5f; light.shadows = LightShadows.None;
                lanterns.Add(light);
            }
            // A chimney with a mouth smokes, as a home's does.
            Vector3? mouth = ChimneySmoke.TopOf(block);
            if (smoke && mouth.HasValue)
                ChimneySmoke.Make(go.transform, go.transform.TransformPoint(mouth.Value), smoke, ChimneySmoke.Fire.Home, Mathf.Repeat(cell.x * .37f + cell.z * .61f, 1f));
            solids[cell] = go;
            if (block.id == "homestead_flag")
            {
                var marker = go.AddComponent<SettlementMarker>();
                marker.world = this;
                marker.cell = cell;
            }
        }

        // A town kit piece is as solid as its model (a doorway stays open, a thin wall is thin), steps as a ramp; a door's
        // leaf swings on its hinge with {Use}.
        void KitSolid(GameObject go, BlockType block)
        {
            var solid = go.AddComponent<MeshCollider>();
            solid.sharedMesh = block.mesh;
            solid.convex = block.shape == BlockShape.Stairs;
            if (block.shape != BlockShape.Door || !block.collider) return;
            var hinge = new GameObject("Door hinge"); hinge.transform.SetParent(go.transform, false); hinge.transform.localPosition = block.hinge;
            var leaf = new GameObject("Door leaf", typeof(MeshFilter), typeof(MeshRenderer)); leaf.transform.SetParent(hinge.transform, false);
            leaf.transform.localPosition = -block.hinge;
            leaf.GetComponent<MeshFilter>().sharedMesh = block.collider; leaf.GetComponent<MeshRenderer>().sharedMaterial = material;
            Bounds b = block.collider.bounds;
            var leafBox = leaf.AddComponent<BoxCollider>(); leafBox.center = b.center; leafBox.size = b.size;
            var near = go.AddComponent<SphereCollider>(); near.isTrigger = true; near.radius = 2f; near.center = new Vector3(b.center.x, 1.2f, b.center.z);
            var door = go.AddComponent<HingedDoor>(); door.leaf = hinge.transform; door.openAngle = -100f;
        }

        void LateUpdate()
        {
            foreach (Vector3Int patch in dirty) Rebuild(patch);
            dirty.Clear();
            ShowInside();
            float night = VillageClock.Active ? VillageClock.Active.Night : 0f;
            for (int i = lanterns.Count - 1; i >= 0; i--)
            {
                if (!lanterns[i]) { lanterns.RemoveAt(i); continue; }
                lanterns[i].intensity = Mathf.Lerp(.15f, 1.4f, night);
            }
        }
        void Rebuild(Vector3Int patch)
        {
            var parts = new List<CombineInstance>();
            foreach (var pair in origins)
            {
                if (PatchOf(pair.Key) != patch) continue;
                BlockType block = catalog ? catalog.Find(pair.Value.block) : null;
                if (block == null || !block.mesh) continue;
                parts.Add(new CombineInstance { mesh = block.mesh, transform = Matrix4x4.TRS(Base(HomeOf(pair.Key, block)), Quaternion.Euler(0, 90f * pair.Value.turn, 0), Vector3.one) });
            }
            patches.TryGetValue(patch, out MeshRenderer renderer);
            if (parts.Count == 0)
            {
                if (litPatches.TryGetValue(patch, out MeshRenderer glass) && glass) Destroy(glass.GetComponent<MeshFilter>().sharedMesh);
                if (edgePatches.TryGetValue(patch, out MeshFilter edge) && edge) Destroy(edge.sharedMesh);
                if (renderer) { Destroy(renderer.GetComponent<MeshFilter>().sharedMesh); Destroy(renderer.gameObject); }
                patches.Remove(patch); litPatches.Remove(patch); edgePatches.Remove(patch);
                return;
            }
            if (!renderer)
            {
                var go = new GameObject("Built patch " + patch, typeof(MeshFilter), typeof(MeshRenderer));
                go.transform.SetParent(root, false);
                renderer = go.GetComponent<MeshRenderer>(); renderer.sharedMaterial = material; renderer.shadowCastingMode = ShadowCastingMode.On;
                patches[patch] = renderer;
            }
            var filter = renderer.GetComponent<MeshFilter>();
            Mesh mesh = filter.sharedMesh;
            if (!mesh) { mesh = new Mesh { name = "Built " + patch, indexFormat = IndexFormat.UInt32 }; filter.sharedMesh = mesh; }
            mesh.Clear();
            mesh.CombineMeshes(parts.ToArray(), true, true);
            // Bent a little, as if built by hand, its walls' feet grown over, and its windows lit of an evening.
            Handmade.Bend(mesh, renderer.transform.localToWorldMatrix);
            if (patch.y == 0) GrowEdges(patch, renderer);
            if (!windowLight) return;
            if (!litPatches.TryGetValue(patch, out MeshRenderer lit) || !lit)
            {
                var go = new GameObject("Lit windows", typeof(MeshFilter), typeof(MeshRenderer));
                go.transform.SetParent(renderer.transform, false);
                lit = go.GetComponent<MeshRenderer>(); lit.sharedMaterial = windowLight; lit.shadowCastingMode = ShadowCastingMode.Off; lit.receiveShadows = false;
                go.GetComponent<MeshFilter>().sharedMesh = new Mesh { name = "Lit windows " + patch };
                litPatches[patch] = lit;
            }
            lit.gameObject.SetActive(Handmade.WindowLight(mesh, renderer.transform.localToWorldMatrix, lit.GetComponent<MeshFilter>().sharedMesh));
        }
        // Tall grass and a flower or two along the outside of each wall standing on the ground: not in a doorway, not
        // indoors (under something built), not on a tilled plot. Chosen from the cell, so it grows back the same.
        void GrowEdges(Vector3Int patch, MeshRenderer renderer)
        {
            if (!edgeGrass || edgeTufts.Length == 0) return;
            var parts = new List<CombineInstance>();
            foreach (var pair in origins)
            {
                if (PatchOf(pair.Key) != patch) continue;
                BlockType block = catalog ? catalog.Find(pair.Value.block) : null;
                Vector3Int cell = HomeOf(pair.Key, block);
                if (cell.y != 0) continue;
                if (block == null || block.shape == BlockShape.Door || block.shape == BlockShape.Gate
                    || block.category != BuildCategory.Walls && block.category != BuildCategory.Openings) continue;
                var rng = new System.Random(cell.x * 73856093 ^ cell.z * 19349663);
                bool kit = block.span > 1;
                foreach (Vector3Int side in new[]{ Vector3Int.forward, Vector3Int.back, Vector3Int.left, Vector3Int.right })
                {
                    // A town kit wall stands along an edge of its square: grow outside the edges it fills.
                    if (kit)
                    {
                        bool edge = false;
                        foreach (Vector3Int off in block.Cells(pair.Value.turn)) edge |= off.y == 0 && off.x == side.x && off.z == side.z;
                        if (!edge) continue;
                    }
                    Vector3Int next = cell + side * (kit ? 2 : 1);
                    if (cells.ContainsKey(next) || Roofed(next)) continue;
                    Vector3 across = new Vector3(side.z, 0f, side.x);
                    for (int i = 0; i < (kit ? 6 : 2); i++)
                    {
                        Vector3 at = kit ? Base(cell) + (Vector3)side * (1.6f + (float)rng.NextDouble() * .2f) + across * ((float)rng.NextDouble() - .5f) * 2.8f
                            : Base(cell) + (Vector3)side * (.56f + (float)rng.NextDouble() * .18f) + across * ((float)rng.NextDouble() - .5f) * .9f;
                        if (field && field.PlotAt(at)) continue;
                        bool flower = edgeFlowers.Length > 0 && rng.NextDouble() < .25;
                        Mesh mesh = flower ? edgeFlowers[rng.Next(edgeFlowers.Length)] : edgeTufts[rng.Next(edgeTufts.Length)];
                        if (!mesh) continue;
                        parts.Add(new CombineInstance { mesh = mesh, transform = root.worldToLocalMatrix * Matrix4x4.TRS(at, Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f), Vector3.one * (.6f + (float)rng.NextDouble() * .45f)) });
                    }
                }
            }
            if (!edgePatches.TryGetValue(patch, out MeshFilter edges) || !edges)
            {
                var go = new GameObject("Edge greenery", typeof(MeshFilter), typeof(MeshRenderer));
                go.transform.SetParent(root, false);
                go.transform.SetParent(renderer.transform, true);
                var look = go.GetComponent<MeshRenderer>(); look.sharedMaterial = edgeGrass; look.shadowCastingMode = ShadowCastingMode.Off;
                edges = go.GetComponent<MeshFilter>(); edges.sharedMesh = new Mesh { name = "Edge greenery " + patch, indexFormat = IndexFormat.UInt32 };
                edgePatches[patch] = edges;
            }
            edges.sharedMesh.Clear();
            if (parts.Count > 0) edges.sharedMesh.CombineMeshes(parts.ToArray(), true, true);
            edges.gameObject.SetActive(parts.Count > 0);
        }
        bool Roofed(Vector3Int cell)
        {
            for (int level = cell.y + 1; level <= MaxLevel; level++) if (cells.ContainsKey(new Vector3Int(cell.x, level, cell.z))) return true;
            return false;
        }

        // Standing under a roof, the floors above the wanderer's feet are hidden so the camera can see in.
        void ShowInside()
        {
            if (!player) player = FindAnyObjectByType<VillagePlayer>();
            if (!player) return;
            Vector3Int at = CellOf(player.transform.position + Vector3.up * .1f);
            bool roofed = false;
            for (int level = at.y + 2; level <= MaxLevel && !roofed; level++) roofed = cells.ContainsKey(new Vector3Int(at.x, level, at.z));
            // The storey the wanderer stands in stays; what is above head height goes.
            int shown = at.y + 1;
            Inside = roofed;
            foreach (var pair in patches)
            {
                if (!pair.Value) continue;
                Vector3 centre = new Vector3((pair.Key.x + .5f) * Chunk, 0, (pair.Key.z + .5f) * Chunk);
                bool near = Vector3.Distance(new Vector3(player.transform.position.x, 0, player.transform.position.z), centre) < 14f;
                bool show = !roofed || !near || pair.Key.y <= shown;
                if (pair.Value.enabled != show) pair.Value.enabled = show;
                if (litPatches.TryGetValue(pair.Key, out MeshRenderer lit) && lit && lit.enabled != show) lit.enabled = show;
            }
            foreach (var pair in solids)
            {
                if (!pair.Value || pair.Key.y <= shown) continue;
                foreach (Renderer part in pair.Value.GetComponentsInChildren<Renderer>()) part.enabled = !roofed;
            }
        }

        // ---- Saving.
        public List<SavedBlock> Saved()
        {
            var list = new List<SavedBlock>();
            foreach (var pair in origins) list.Add(new SavedBlock { at = pair.Key, block = pair.Value.block, turn = pair.Value.turn });
            return list;
        }
        public void Restore(List<SavedBlock> saved)
        {
            if (saved == null) return;
            foreach (SavedBlock block in saved) { BlockType type = catalog ? catalog.Find(block.block) : null; if (type != null) Place(block.at, type, block.turn); }
        }
    }
    [Serializable]
    public sealed class SavedBlock { public Vector3Int at; public string block; public int turn; }
}
