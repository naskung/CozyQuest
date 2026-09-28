using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace CozyQuest
{
    /// <summary>Streams the world round the wanderer. The 3 × 3 chunks round the one they stand in are loaded whole:
    /// ground, grass, trees, rocks, all of it farmable and buildable. The ring round those, out to 5 × 5, is drawn
    /// cheaply from afar (ground and simple trees, the whole ring in one renderer) so the land never ends at the edge
    /// of what is loaded. A chunk left behind stays a few seconds, in case the wanderer steps back, then goes back to the pool.
    /// At most one chunk is built each frame; a teleport (<see cref="Prepare"/>) builds what it needs at once.
    ///
    /// The chunks' contents come from their seeds (<see cref="ChunkLayout"/>); the only thing kept is what the player
    /// changed: the day each tree was felled or rock broken, by id, until it has grown back. The village meadow, and
    /// everything else the player makes (plots, buildings, the homestead flag, things left on the ground), are kept by
    /// their own systems in world space, and stay where they are whatever is loaded.</summary>
    public sealed class WorldStreamer : MonoBehaviour
    {
        public ChunkKit kit;
        public VillagePlayer player;
        public MeadowFarming field;
        [Tooltip("The leaves thrown up by a falling tree: the village's.")] public ParticleSystem leafBurst;
        [Tooltip("The chips thrown up by a rock: the village's.")] public ParticleSystem rockChips;
        [Tooltip("What the village already has past its meadow, which chunk (0, 0) grows nothing on.")] public Bounds[] keepOut = Array.Empty<Bounds>();
        [Tooltip("The town's paved square and streets (VillageBuilder.Town): no wild grass pokes up through them.")] public Bounds[] paved = Array.Empty<Bounds>();
        [Tooltip("Seconds a chunk the wanderer has left stays loaded, in case they step back.")] public float unloadDelay = 3f;
        /// <summary>Chunks each way loaded whole, and drawn from afar.</summary>
        public const int NearReach = 1, FarReach = 2;
        /// <summary>Bumped whenever <see cref="ChunkLayout"/> grows chunks differently, so an old save's changes (which
        /// name trees and rocks by their place in the old layout) are let go rather than put on the wrong things.</summary>
        public const int LayoutVersion = 1;
        public static WorldStreamer Active { get; private set; }
        public static int Today => VillageClock.Active ? VillageClock.Active.DayNumber : 0;

        readonly Dictionary<Vector2Int, WorldChunk> near = new Dictionary<Vector2Int, WorldChunk>();
        readonly Dictionary<Vector2Int, float> leaving = new Dictionary<Vector2Int, float>();
        readonly Dictionary<Vector2Int, Far> far = new Dictionary<Vector2Int, Far>();
        readonly Dictionary<Vector2Int, ChunkLayout> layouts = new Dictionary<Vector2Int, ChunkLayout>();
        readonly Stack<WorldChunk> spareNear = new Stack<WorldChunk>();
        readonly Stack<Far> spareFar = new Stack<Far>();
        readonly Stack<ChunkTree> spareTrees = new Stack<ChunkTree>();
        readonly Stack<BreakableRock> spareRocks = new Stack<BreakableRock>();
        readonly Stack<BerryBush> spareBerries = new Stack<BerryBush>();
        readonly Dictionary<string, int> changes = new Dictionary<string, int>();
        readonly Dictionary<Mesh, Color[]> leafColours = new Dictionary<Mesh, Color[]>();
        readonly List<Vector2Int> wanted = new List<Vector2Int>(), scratch = new List<Vector2Int>(), released = new List<Vector2Int>();
        Transform treeRoot, rockRoot, berryRoot, farRoot;
        Vector2Int centre;
        bool started, settled;
        int lastDay = int.MinValue;
        float nextTend;

        /// <summary>The chunk the wanderer is in (as of the last stream).</summary>
        public Vector2Int Centre => centre;
        /// <summary>Chunks built and let go since the start; for the checks.</summary>
        public int Loads { get; private set; }
        public int Unloads { get; private set; }
        public int NearCount => near.Count;
        public int FarCount => far.Count;
        public bool IsLoaded(Vector2Int chunk) => near.ContainsKey(chunk);
        public bool IsDrawnFar(Vector2Int chunk) => far.ContainsKey(chunk);
        public IEnumerable<Vector2Int> Loaded => near.Keys;
        public WorldChunk ChunkAt(Vector3 world) => near.TryGetValue(WorldGrid.ChunkOf(world), out WorldChunk chunk) ? chunk : null;
        /// <summary>The player's changes: resource id → the day it was felled or broken.</summary>
        public IReadOnlyDictionary<string, int> Changes => changes;

        // A chunk seen from afar: its ground and simple trees, round its own middle. The ring draws them all as one.
        sealed class Far
        {
            public Mesh ground, trees;
        }
        MeshRenderer ring;
        Mesh ringMesh, ringGround, ringTrees;
        bool ringDirty;

        void OnEnable() { Active = this; }
        void OnDisable() { if (Active == this) Active = null; Shader.SetGlobalVector(FocusId, Vector4.zero); }
        void OnDestroy() => WorldMap.Unmapped.RemoveWhere(part => !part || part.transform.IsChildOf(transform));
        void Awake()
        {
            treeRoot = Group("Tree colliders"); rockRoot = Group("Rocks"); berryRoot = Group("Berry bushes"); farRoot = Group("Afar");
            MakeEdge();
            var afar = new GameObject("Afar ring", typeof(MeshFilter), typeof(MeshRenderer));
            afar.transform.SetParent(farRoot, false);
            ringMesh = new Mesh { name = "Afar ring", indexFormat = IndexFormat.UInt32 };
            ringGround = new Mesh { name = "Afar ground", indexFormat = IndexFormat.UInt32 };
            ringTrees = new Mesh { name = "Afar trees", indexFormat = IndexFormat.UInt32 };
            afar.GetComponent<MeshFilter>().sharedMesh = ringMesh;
            ring = afar.GetComponent<MeshRenderer>();
            ring.shadowCastingMode = ShadowCastingMode.Off; ring.receiveShadows = false;
            ring.lightProbeUsage = LightProbeUsage.BlendProbes; ring.reflectionProbeUsage = ReflectionProbeUsage.Off;
        }
        Transform Group(string name) { var node = new GameObject(name).transform; node.SetParent(transform, false); return node; }
        void Start()
        {
            if (!player) player = FindAnyObjectByType<VillagePlayer>();
            if (!started && player) Prepare(player.transform.position);
        }
        void Update()
        {
            if (!kit || !player) return;
            // Nothing to do while the wanderer stays in a chunk with everything round it in place.
            Vector2Int at = WorldGrid.ChunkOf(player.transform.position);
            if (!settled || at != centre) Stream(at, false);
            Tend();
        }
        void LateUpdate()
        {
            // Where the wanderer is, for the flora shader: it thins out anything between them and the camera.
            if (player) { Vector3 p = player.transform.position; Shader.SetGlobalVector(FocusId, new Vector4(p.x, p.y + 1f, p.z, 1.7f)); }
        }
        static readonly int FocusId = Shader.PropertyToID("_CozyFocus");

        /// <summary>Loads the chunks round a point at once: before the wanderer is put there, and at the start.</summary>
        public void Prepare(Vector3 position)
        {
            if (!kit) return;
            started = true;
            Stream(WorldGrid.ChunkOf(position), true);
        }

        void Stream(Vector2Int at, bool now)
        {
            if (!WorldGrid.Exists(at)) at = new Vector2Int(Mathf.Clamp(at.x, WorldGrid.Min, WorldGrid.Max), Mathf.Clamp(at.y, WorldGrid.Min, WorldGrid.Max));
            centre = at;
            wanted.Clear();
            for (int dz = -NearReach; dz <= NearReach; dz++) for (int dx = -NearReach; dx <= NearReach; dx++)
            {
                var chunk = new Vector2Int(at.x + dx, at.y + dz);
                if (WorldGrid.Exists(chunk)) wanted.Add(chunk);
            }
            // Chunks left behind wait a little, then go.
            released.Clear();
            scratch.Clear(); scratch.AddRange(near.Keys);
            foreach (Vector2Int chunk in scratch)
            {
                if (wanted.Contains(chunk)) { leaving.Remove(chunk); continue; }
                if (!leaving.TryGetValue(chunk, out float since)) leaving[chunk] = since = Time.time;
                if (now || Time.time - since >= unloadDelay) { ReleaseNear(chunk); released.Add(chunk); }
            }
            // The chunk underfoot first, then the rest; one a frame unless this is a teleport.
            wanted.Sort((a, b) => WorldGrid.Distance(a, at).CompareTo(WorldGrid.Distance(b, at)));
            int budget = now ? int.MaxValue : 1;
            foreach (Vector2Int chunk in wanted)
            {
                if (near.ContainsKey(chunk)) continue;
                if (budget-- <= 0) break;
                LoadNear(chunk);
            }
            // The ring seen from afar: never where a chunk is loaded whole.
            scratch.Clear(); scratch.AddRange(far.Keys);
            foreach (Vector2Int chunk in scratch)
                if (near.ContainsKey(chunk) || WorldGrid.Distance(chunk, at) > FarReach) ReleaseFar(chunk);
            int farBudget = now ? 32 : 2;
            for (int dz = -FarReach; dz <= FarReach; dz++) for (int dx = -FarReach; dx <= FarReach; dx++)
            {
                var chunk = new Vector2Int(at.x + dx, at.y + dz);
                if (!WorldGrid.Exists(chunk) || near.ContainsKey(chunk) || far.ContainsKey(chunk)) continue;
                // One just let go is drawn from afar at once, so there is never a gap.
                if (!released.Contains(chunk) && farBudget-- <= 0) continue;
                LoadFar(chunk);
            }
            if (ringDirty) BuildRing();
            settled = leaving.Count == 0 && Complete(at);
        }
        // Whether every chunk round this one is loaded or drawn from afar as it should be.
        bool Complete(Vector2Int at)
        {
            for (int dz = -FarReach; dz <= FarReach; dz++) for (int dx = -FarReach; dx <= FarReach; dx++)
            {
                var chunk = new Vector2Int(at.x + dx, at.y + dz);
                if (!WorldGrid.Exists(chunk)) continue;
                bool isNear = Mathf.Abs(dx) <= NearReach && Mathf.Abs(dz) <= NearReach;
                if (isNear ? !near.ContainsKey(chunk) : !far.ContainsKey(chunk) && !near.ContainsKey(chunk)) return false;
            }
            return true;
        }

        public ChunkLayout LayoutOf(Vector2Int chunk)
        {
            if (!layouts.TryGetValue(chunk, out ChunkLayout layout))
                layouts[chunk] = layout = ChunkLayout.Grow(chunk, kit.trees.Length, kit.bushes.Length, kit.rocks.Length, kit.flowers.Length, kit.grassTiles.Length, keepOut,
                    kit.tufts.Length, kit.pebbles.Length, Mathf.Min(kit.berryBushes.Length, Berries.All.Length));
            return layout;
        }
        void LoadNear(Vector2Int chunk)
        {
            WorldChunk loaded = spareNear.Count > 0 ? spareNear.Pop() : NewChunk();
            loaded.Load(chunk, LayoutOf(chunk));
            near[chunk] = loaded;
            leaving.Remove(chunk);
            if (field) field.AddCarpet(loaded.Grass);
            ReleaseFar(chunk);
            Loads++;
        }
        WorldChunk NewChunk()
        {
            var go = new GameObject("Chunk");
            go.transform.SetParent(transform, false);
            var chunk = go.AddComponent<WorldChunk>();
            chunk.Setup(this);
            WorldMap.Unmapped.Add(chunk.Grass.GetComponent<Renderer>());
            return chunk;
        }
        void ReleaseNear(Vector2Int chunk)
        {
            if (!near.TryGetValue(chunk, out WorldChunk loaded)) return;
            if (field) field.RemoveCarpet(loaded.Grass);
            loaded.Unload();
            near.Remove(chunk); leaving.Remove(chunk);
            spareNear.Push(loaded);
            Unloads++;
        }
        /// <summary>Lets every chunk go, near and far; the next stream builds them again (after a save is loaded).</summary>
        public void Reload()
        {
            settled = false;
            scratch.Clear(); scratch.AddRange(near.Keys);
            foreach (Vector2Int chunk in scratch) ReleaseNear(chunk);
            scratch.Clear(); scratch.AddRange(far.Keys);
            foreach (Vector2Int chunk in scratch) ReleaseFar(chunk);
            if (ringDirty) BuildRing();
        }

        // ---- Chunks seen from afar: the ground every four metres and the simple trees, the whole ring in one renderer.
        void LoadFar(Vector2Int chunk)
        {
            Far view = spareFar.Count > 0 ? spareFar.Pop() : new Far
            {
                ground = new Mesh { name = "Afar ground", indexFormat = IndexFormat.UInt32 },
                trees = new Mesh { name = "Afar trees", indexFormat = IndexFormat.UInt32 },
            };
            ChunkLayout layout = LayoutOf(chunk);
            Vector3 origin = WorldGrid.Centre(chunk);
            Rect area = layout.area;
            bool village = chunk == WorldGrid.Village;
            const float step = 4f;
            int nx = Mathf.RoundToInt(area.width / step), nz = Mathf.RoundToInt(area.height / step);
            var points = new List<Vector3>((nx + 1) * (nz + 1)); var tints = new List<Color>(points.Capacity); var corners = new List<int>(nx * nz * 6);
            for (int j = 0; j <= nz; j++) for (int i = 0; i <= nx; i++)
            {
                float x = area.xMin + i * step, z = area.yMin + j * step;
                points.Add(new Vector3(x, ChunkLayout.Height(x, z) - .02f, z) - origin);
                tints.Add(WorldChunk.Tone(x, z));
            }
            for (int j = 0; j < nz; j++) for (int i = 0; i < nx; i++)
            {
                if (village && Mathf.Abs(area.xMin + (i + .5f) * step) < ChunkLayout.VillageHalf && Mathf.Abs(area.yMin + (j + .5f) * step) < ChunkLayout.VillageHalf) continue;
                int a = j * (nx + 1) + i;
                corners.Add(a); corners.Add(a + nx + 1); corners.Add(a + nx + 2);
                corners.Add(a); corners.Add(a + nx + 2); corners.Add(a + 1);
            }
            view.ground.Clear(); view.ground.SetVertices(points); view.ground.SetColors(tints); view.ground.SetTriangles(corners, 0); view.ground.RecalculateNormals();
            var parts = new List<CombineInstance>(layout.trees.Count + layout.wildwood.Count);
            int today = Today;
            foreach (ChunkLayout.Plant plant in layout.trees)
            {
                int felled = ChangedOn(WorldGrid.ResourceId(chunk, "tree", plant.cell));
                bool stump = felled >= 0 && today < felled + ChunkTree.RegrowDays;
                if (!stump && plant.variant < kit.farTrees.Length) parts.Add(Part(kit.farTrees[plant.variant], plant, origin));
            }
            foreach (ChunkLayout.Plant plant in layout.wildwood) if (plant.variant < kit.farTrees.Length) parts.Add(Part(kit.farTrees[plant.variant], plant, origin));
            view.trees.Clear();
            if (parts.Count > 0) view.trees.CombineMeshes(parts.ToArray(), true, true);
            far[chunk] = view;
            ringDirty = true;
        }
        // Every chunk seen from afar, in one mesh: the ground in one submesh, the trees in the other.
        void BuildRing()
        {
            ringDirty = false;
            var grounds = new List<CombineInstance>(far.Count); var woods = new List<CombineInstance>(far.Count);
            foreach (KeyValuePair<Vector2Int, Far> pair in far)
            {
                Matrix4x4 at = Matrix4x4.Translate(WorldGrid.Centre(pair.Key));
                if (pair.Value.ground.vertexCount > 0) grounds.Add(new CombineInstance { mesh = pair.Value.ground, transform = at });
                if (pair.Value.trees.vertexCount > 0) woods.Add(new CombineInstance { mesh = pair.Value.trees, transform = at });
            }
            ringGround.Clear(); ringTrees.Clear(); ringMesh.Clear();
            if (grounds.Count > 0) ringGround.CombineMeshes(grounds.ToArray(), true, true);
            if (woods.Count > 0) ringTrees.CombineMeshes(woods.ToArray(), true, true);
            bool land = ringGround.vertexCount > 0, trees = ringTrees.vertexCount > 0;
            if (land && trees) ringMesh.CombineMeshes(new[]{ new CombineInstance { mesh = ringGround }, new CombineInstance { mesh = ringTrees } }, false, false);
            else if (land || trees) ringMesh.CombineMeshes(new[]{ new CombineInstance { mesh = land ? ringGround : ringTrees } }, true, false);
            ring.sharedMaterials = land && trees ? new[]{ kit.ground, kit.flora } : new[]{ land ? kit.ground : kit.flora };
            ringMesh.RecalculateBounds();
            ring.gameObject.SetActive(land || trees);
        }
        static CombineInstance Part(Mesh mesh, ChunkLayout.Plant plant, Vector3 origin) =>
            new CombineInstance { mesh = mesh, transform = Matrix4x4.TRS(plant.at - origin, Quaternion.Euler(0f, plant.yaw, 0f), Vector3.one * plant.scale) };
        void ReleaseFar(Vector2Int chunk)
        {
            if (!far.TryGetValue(chunk, out Far view)) return;
            far.Remove(chunk);
            spareFar.Push(view);
            ringDirty = true;
        }

        // ---- Pools.
        internal ChunkTree TakeTree()
        {
            ChunkTree tree = spareTrees.Count > 0 ? spareTrees.Pop() : new GameObject("Wild tree", typeof(CapsuleCollider), typeof(ChunkTree)).GetComponent<ChunkTree>();
            tree.transform.SetParent(treeRoot, false);
            tree.gameObject.SetActive(true);
            return tree;
        }
        internal void GiveBack(ChunkTree tree) { tree.Clear(); tree.gameObject.SetActive(false); spareTrees.Push(tree); }
        internal BreakableRock TakeRock(ChunkLayout.Plant plant, string id)
        {
            BreakableRock rock = spareRocks.Count > 0 ? spareRocks.Pop() : NewRock();
            rock.transform.SetPositionAndRotation(plant.at, Quaternion.Euler(0f, plant.yaw, 0f));
            rock.transform.localScale = Vector3.one * plant.scale;
            rock.GetComponentInChildren<MeshFilter>(true).sharedMesh = kit.rocks[Mathf.Clamp(plant.variant, 0, kit.rocks.Length - 1)];
            rock.GetComponent<ChunkResource>().Id = id;
            rock.gameObject.SetActive(true);
            rock.Respawn();
            return rock;
        }
        BreakableRock NewRock()
        {
            var go = new GameObject("Wild rock");
            go.transform.SetParent(rockRoot, false);
            // Drawn in its chunk's flora mesh; this model shows only while the rock is struck.
            var model = new GameObject("Rock", typeof(MeshFilter), typeof(MeshRenderer));
            model.transform.SetParent(go.transform, false);
            model.GetComponent<MeshRenderer>().sharedMaterial = kit.stone;
            model.SetActive(false);
            var solid = go.AddComponent<SphereCollider>(); solid.center = new Vector3(0f, .35f, 0f); solid.radius = .72f;
            var rock = go.AddComponent<BreakableRock>(); rock.chips = rockChips;
            go.AddComponent<ChunkResource>();
            return rock;
        }
        internal BerryBush TakeBerry()
        {
            BerryBush bush = spareBerries.Count > 0 ? spareBerries.Pop() : new GameObject("Berry bush", typeof(SphereCollider), typeof(BerryBush)).GetComponent<BerryBush>();
            bush.transform.SetParent(berryRoot, false);
            bush.gameObject.SetActive(true);
            return bush;
        }
        internal void GiveBack(BerryBush bush) { bush.Clear(); bush.gameObject.SetActive(false); spareBerries.Push(bush); }
        internal void GiveBack(BreakableRock rock) { Sync(rock); ShowRock(rock, false); rock.gameObject.SetActive(false); spareRocks.Push(rock); }
        /// <summary>Shows a rock's own model (while it is struck) or leaves it to the flora mesh.</summary>
        internal void ShowRock(BreakableRock rock, bool show)
        {
            Transform model = rock.transform.GetChild(0);
            model.gameObject.SetActive(show);
            // A rock broken while it was put away is still hidden; one whole again shows.
            model.GetComponent<Renderer>().enabled = !rock.Broken;
        }

        // ---- What the player changed.
        public int ChangedOn(string id) => id != null && changes.TryGetValue(id, out int day) ? day : -1;
        internal void Record(string id, int day) { if (!string.IsNullOrEmpty(id)) changes[id] = day; }
        internal void Forget(string id) { if (id != null) changes.Remove(id); }
        void Sync(BreakableRock rock)
        {
            string id = rock.GetComponent<ChunkResource>().Id;
            if (rock.Broken) { if (ChangedOn(id) != rock.BrokenOn) Record(id, rock.BrokenOn); }
            else Forget(id);
        }
        /// <summary>Every change still standing (a stump not yet grown back, a rock not yet returned), for a save.</summary>
        public void Saved(List<string> ids, List<int> days)
        {
            foreach (WorldChunk chunk in near.Values) foreach (BreakableRock rock in chunk.Rocks) Sync(rock);
            int today = Today;
            foreach (KeyValuePair<string, int> change in changes)
            {
                int lasts = change.Key.Contains("/rock_") ? 2 : change.Key.Contains("/berry_") ? Berries.LongestRegrow : ChunkTree.RegrowDays;
                if (today >= change.Value + lasts) continue;
                ids.Add(change.Key); days.Add(change.Value);
            }
        }
        /// <summary>Puts a save's changes back, dropping them if the chunks grew differently then, and rebuilds.</summary>
        public void Restore(IList<string> ids, IList<int> days, int layoutVersion)
        {
            // The chunks grown before the save came back go first: letting a rock go notes its state, which would
            // otherwise write over the save's.
            Reload();
            changes.Clear();
            if (ids != null && days != null && layoutVersion == LayoutVersion)
                for (int i = 0; i < ids.Count && i < days.Count; i++) Record(ids[i], days[i]);
        }
        // Twice a second: rocks broken or grown back are noted, and at a new day stumps grow back.
        void Tend()
        {
            if (Time.time < nextTend) return;
            nextTend = Time.time + .5f;
            foreach (WorldChunk chunk in near.Values) { foreach (BreakableRock rock in chunk.Rocks) Sync(rock); chunk.TendRocks(); }
            int today = Today;
            if (today == lastDay) return;
            lastDay = today;
            foreach (WorldChunk chunk in near.Values) chunk.Regrow(today);
        }

        // ---- For the chunks and the systems that ask about the ground.
        public Mesh TreeMesh(WorldChunk chunk, int index)
        {
            int variant = chunk && chunk.Layout != null && index < chunk.Layout.trees.Count ? chunk.Layout.trees[index].variant : 0;
            return kit.trees[Mathf.Clamp(variant, 0, kit.trees.Length - 1)];
        }
        public float TreeHeight(int variant) => variant >= 0 && variant < kit.treeHeights.Length ? kit.treeHeights[variant] : 4.5f;
        public bool KeptOut(Vector3 at, float margin)
        {
            foreach (Bounds b in keepOut)
                if (at.x > b.min.x - margin && at.x < b.max.x + margin && at.z > b.min.z - margin && at.z < b.max.z + margin) return true;
            return false;
        }
        /// <summary>The paved areas that reach into <paramref name="area"/>, into <paramref name="into"/> (cleared first).</summary>
        public void PavedIn(Bounds area, List<Bounds> into)
        {
            into.Clear();
            foreach (Bounds b in paved)
                if (b.max.x > area.min.x && b.min.x < area.max.x && b.max.z > area.min.z && b.min.z < area.max.z) into.Add(b);
        }
        /// <summary>Whether this point is loaded ground inside the world (or the village meadow), at least
        /// <paramref name="margin"/> metres from the world's edge: where creatures may go and blocks may stand.</summary>
        public bool Roams(Vector3 at, float margin = 0f)
        {
            if (!WorldGrid.Inside(at, margin)) return false;
            if (Mathf.Abs(at.x) < ChunkLayout.VillageHalf && Mathf.Abs(at.z) < ChunkLayout.VillageHalf) return true;
            return near.ContainsKey(WorldGrid.ChunkOf(at));
        }
        /// <summary>The berry bushes of the loaded chunks, for the checks.</summary>
        public IEnumerable<BerryBush> BerryBushes { get { foreach (WorldChunk chunk in near.Values) foreach (BerryBush bush in chunk.BerryBushes) yield return bush; } }
        /// <summary>Whether a bush of a loaded chunk grows on the square round <paramref name="at"/>.</summary>
        public bool Undergrowth(Vector3 at, float half)
        {
            WorldChunk chunk = ChunkAt(at);
            if (chunk && chunk.Undergrowth(at, half)) return true;
            // A bush just over the border of the next chunk.
            foreach (Vector3 side in new[]{ Vector3.right, Vector3.left, Vector3.forward, Vector3.back })
            {
                WorldChunk next = ChunkAt(at + side * (half + 1f));
                if (next && next != chunk && next.Undergrowth(at, half)) return true;
            }
            return false;
        }
        /// <summary>Leaves thrown up from a tree's crown, in its own colours.</summary>
        public void Leaves(Bounds bounds, Mesh mesh, int count, float speed)
        {
            if (!leafBurst) return;
            if (mesh && !leafColours.TryGetValue(mesh, out _)) leafColours[mesh] = mesh.isReadable ? mesh.colors : null;
            Color[] colours = mesh ? leafColours[mesh] : null;
            for (int i = 0; i < count; i++)
            {
                Vector3 at = bounds.center + Vector3.Scale(UnityEngine.Random.insideUnitSphere, bounds.extents * .8f);
                at.y = Mathf.Max(at.y, .2f);
                Color leaf = colours != null && colours.Length > 0 ? colours[UnityEngine.Random.Range(colours.Length / 3, colours.Length)].gamma : new Color(.45f, .62f, .3f);
                leaf.a = .15f;
                var emit = new ParticleSystem.EmitParams { position = at, velocity = (UnityEngine.Random.insideUnitSphere + Vector3.up * 1.1f) * speed, startColor = leaf, applyShapeToPosition = false };
                leafBurst.Emit(emit, 1);
            }
        }
        // The edge of the world: a wall the wanderer cannot pass, hidden in the wildwood.
        void MakeEdge()
        {
            Transform edge = Group("World edge");
            float low = WorldGrid.Low, high = WorldGrid.High, middle = (low + high) * .5f, span = high - low + 2f;
            void Wall(Vector3 at, Vector3 size) { var wall = new GameObject("Edge wall").AddComponent<BoxCollider>(); wall.transform.SetParent(edge, false); wall.transform.position = at; wall.size = size; }
            Wall(new Vector3(low - .25f, 3f, middle), new Vector3(.5f, 6f, span));
            Wall(new Vector3(high + .25f, 3f, middle), new Vector3(.5f, 6f, span));
            Wall(new Vector3(middle, 3f, low - .25f), new Vector3(span, 6f, .5f));
            Wall(new Vector3(middle, 3f, high + .25f), new Vector3(span, 6f, .5f));
        }
    }
}
