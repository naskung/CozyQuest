using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CozyQuest
{
    /// <summary>A saved piece of furniture. The item id is stable even when its name is translated later.</summary>
    [Serializable]
    public sealed class SavedFurniture
    {
        public string id;
        public Vector3 position;
        public int turn;
        [Tooltip("Version 5: what it holds and what it is doing (null in older saves).")] public FurnitureState state;
    }

    /// <summary>A store's contents: stacks of things from the bag, by key, and tools.</summary>
    [Serializable]
    public sealed class StoreBox
    {
        public List<string> keys = new List<string>();
        public List<int> counts = new List<int>();
        public List<SavedStack> tools = new List<SavedStack>();
        public int Stacks => keys.Count + tools.Count;
        public bool Empty => keys.Count == 0 && tools.Count == 0;
        public int Count(string key) { int i = keys.IndexOf(key); return i < 0 ? 0 : counts[i]; }
        public int Total { get { int n = 0; foreach (int c in counts) n += c; return n + tools.Count; } }
        /// <summary>Adds to a stack already there, or starts one if there is a free slot. How many went in.</summary>
        public int Add(string key, int amount, int slots)
        {
            if (string.IsNullOrEmpty(key) || amount <= 0) return 0;
            int i = keys.IndexOf(key);
            if (i >= 0) { counts[i] += amount; return amount; }
            if (Stacks >= slots) return 0;
            keys.Add(key); counts.Add(amount);
            return amount;
        }
        public bool Take(string key, int amount)
        {
            int i = keys.IndexOf(key);
            if (i < 0 || amount <= 0 || counts[i] < amount) return false;
            counts[i] -= amount;
            if (counts[i] == 0) { keys.RemoveAt(i); counts.RemoveAt(i); }
            return true;
        }
        public void Clear() { keys.Clear(); counts.Clear(); tools.Clear(); }
        public StoreBox Copy() => new StoreBox { keys = new List<string>(keys), counts = new List<int>(counts), tools = new List<SavedStack>(tools) };
    }

    /// <summary>Everything a placed piece remembers: its store, the job on its station, its fuel, what it has made and
    /// what it holds for you to collect, its lamp, its planter, its water, and a name or a day it was last used.</summary>
    [Serializable]
    public sealed class FurnitureState
    {
        public StoreBox box = new StoreBox();
        public string work, seedCrop, tray, trayAlso;
        public int queued, fuel, trayCount, trayAlsoCount;
        public float progress;
        public float timer;
        public int stock, feed;
        public bool off, burning, open;
        public int nights;
        public string crop;
        public bool sown;
        public float growth, moisture, dry;
        public int fills;
        public string label;
        public int usedDay = -1;
        public int read;
    }

    /// <summary>The homestead's shared state: coins saved in the lockboxes, what the expedition chests hold between
    /// them, trunks packed with their contents, the letter waiting in the mailbox, the quest board's request, the
    /// day's rich digging spot, and what the delivery crates earned overnight.</summary>
    [Serializable]
    public sealed class HomesteadState
    {
        public int savings;
        public StoreBox shared = new StoreBox();
        public List<StoreBox> packed = new List<StoreBox>();
        public int letter = -1, letterDay = -1;
        public string gift;
        public int giftAmount;
        public int lettersRead;
        public string bounty;
        public int bountyReward, bountiesDone;
        public Vector3 digSpot;
        public int digDay = -1;
        public int shippedCoins, shippedCount;
    }

    /// <summary>Owns every crafted furnishing in the loaded world. Furniture can be placed in any loaded streamed
    /// chunk; it is deliberately independent of BuildWorld, which only owns hammer-built blocks. Each piece is one
    /// object: its model from the catalogue and a box round it (only a trigger, for picking up, when it is walked
    /// through or over, like an arch or a rug). It also runs them: every piece's store, station, lamp, planter, animals
    /// and water are ticked here in village minutes, so sleeping and loading catch them up.</summary>
    public sealed class FurnitureWorld : MonoBehaviour
    {
        public static FurnitureWorld Active { get; private set; }
        [Tooltip("Every piece's model and picture.")] public FurnitureCatalog catalog;
        readonly List<FurnitureInstance> placed = new List<FurnitureInstance>();
        readonly List<FurnitureInstance> paths = new List<FurnitureInstance>();
        public HomesteadState home = new HomesteadState();
        public event Action<string> Morning;
        VillageClock clock;

        void Awake() { Active = this; }
        void OnDestroy() { if (Active == this) Active = null; }
        void OnEnable() { Hook(); }
        void OnDisable() { if (clock) clock.DayStarted -= Dawn; clock = null; }
        void Hook()
        {
            if (clock || !VillageClock.Active) return;
            clock = VillageClock.Active;
            clock.DayStarted += Dawn;
        }

        public static FurnitureWorld Ensure()
        {
            if (Active) return Active;
            var root = new GameObject("Placed furnishings");
            return root.AddComponent<FurnitureWorld>();
        }

        public IReadOnlyList<FurnitureInstance> Placed => placed;

        public bool CanPlace(string id, Vector3 position, int turn, VillagePlayer player, out string reason)
        {
            FurnitureDefinition definition = Furnishings.Find(id);
            if (definition == null) { reason = Lang.T("craft.cannot"); return false; }
            if (WorldStreamer.Active && !WorldStreamer.Active.Roams(position, .25f))
            {
                reason = Lang.T("furniture.not_here");
                return false;
            }
            Vector2Int size = Rotated(definition.footprint, turn);
            Rect bounds = Footprint(position, size);
            if (player && bounds.Contains(new Vector2(player.transform.position.x, player.transform.position.z)))
            {
                reason = Lang.T("build.step_aside");
                return false;
            }
            foreach (FurnitureInstance instance in placed)
            {
                if (!instance) continue;
                FurnitureDefinition other = Furnishings.Find(instance.id);
                if (other == null) continue;
                if (bounds.Overlaps(Footprint(instance.transform.position, Rotated(other.footprint, instance.turn))))
                {
                    reason = Lang.T("furniture.taken");
                    return false;
                }
            }
            reason = null;
            return true;
        }

        public FurnitureInstance Place(string id, Vector3 position, int turn, FurnitureState state = null)
        {
            FurnitureDefinition definition = Furnishings.Find(id);
            if (definition == null) return null;
            turn &= 3;
            position = Snap(position);
            var root = new GameObject(definition.title);
            root.transform.SetParent(transform, false);
            root.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, 90f * turn, 0f));
            var instance = root.AddComponent<FurnitureInstance>();
            instance.id = id; instance.turn = turn;
            var collider = root.AddComponent<BoxCollider>();
            FurnitureCatalog.Entry look = catalog ? catalog.Find(id) : null;
            if (Dress(root, id))
            {
                Bounds shape = look.mesh.bounds;
                collider.center = shape.center; collider.size = Vector3.Max(shape.size, new Vector3(.1f, .1f, .1f));
                collider.isTrigger = look.open;
                if (look.open && !WalkedOn.Contains(id)) Posts(root, look.mesh);
            }
            else
            {
                // No model baked for it: a plain box of its footprint keeps it placeable and pickable.
                collider.size = new Vector3(definition.footprint.x * .88f, 1f, definition.footprint.y * .88f);
                collider.center = new Vector3(0f, .5f, 0f);
            }
            FurnitureUse use = FurnitureUses.For(id);
            if (state == null)
            {
                state = new FurnitureState();
                // A trunk comes out with what it held when it was packed.
                if (use.carries && home.packed.Count > 0) { state.box = home.packed[home.packed.Count - 1]; home.packed.RemoveAt(home.packed.Count - 1); }
            }
            instance.Begin(use, state);
            placed.Add(instance);
            if (use.special == Special.Path) paths.Add(instance);
            return instance;
        }

        public void Remove(FurnitureInstance instance)
        {
            if (!instance) return;
            placed.Remove(instance);
            paths.Remove(instance);
            Destroy(instance.gameObject);
        }

        public List<SavedFurniture> Saved()
        {
            var saved = new List<SavedFurniture>(placed.Count);
            foreach (FurnitureInstance instance in placed)
                if (instance && Furnishings.Find(instance.id) != null)
                    saved.Add(new SavedFurniture { id = instance.id, position = instance.transform.position, turn = instance.turn, state = instance.state });
            return saved;
        }

        public void Restore(IEnumerable<SavedFurniture> saved)
        {
            foreach (FurnitureInstance instance in placed.ToArray()) if (instance) Destroy(instance.gameObject);
            placed.Clear(); paths.Clear();
            if (saved == null) return;
            foreach (SavedFurniture item in saved)
                if (item != null && Furnishings.Find(item.id) != null) Place(item.id, item.position, item.turn, item.state);
        }

        void Update()
        {
            Hook();
            float minutes = VillageClock.Minutes(Time.deltaTime);
            if (minutes <= 0f) return;
            // A long stretch (a night asleep) is taken in steps, so fuel burns and jobs finish in the right order.
            while (minutes > 0f)
            {
                float step = Mathf.Min(minutes, 20f);
                for (int i = 0; i < placed.Count; i++) if (placed[i]) placed[i].Tick(step);
                Homestead.Tick(step);
                minutes -= step;
            }
        }
        void LateUpdate() { foreach (FurnitureInstance instance in placed) if (instance) instance.Show(); }

        // ---- What pieces do for each other and for the ground round them.
        /// <summary>Pieces within reach of a point that do something for things round them.</summary>
        public static int Count(Area area, Vector3 at)
        {
            if (!Active) return 0;
            int found = 0;
            foreach (FurnitureInstance instance in Active.placed)
            {
                if (!instance) continue;
                FurnitureUse use = instance.Use;
                if (use.area == area && Flat(instance.transform.position - at) <= use.radius) found++;
            }
            return found;
        }
        public static bool Near(Area area, Vector3 at) => Count(area, at) > 0;
        static float Flat(Vector3 v) => new Vector2(v.x, v.z).magnitude;
        /// <summary>Every placed piece within a radius that passes a test, nearest first.</summary>
        public static List<FurnitureInstance> Within(Vector3 at, float radius, Func<FurnitureInstance, bool> which)
        {
            var found = new List<FurnitureInstance>();
            if (!Active) return found;
            foreach (FurnitureInstance instance in Active.placed)
                if (instance && Flat(instance.transform.position - at) <= radius && which(instance)) found.Add(instance);
            found.Sort((a, b) => Flat(a.transform.position - at).CompareTo(Flat(b.transform.position - at)));
            return found;
        }
        /// <summary>The stores whose contents crafting and stations can use from here: within 6 m, or within their own
        /// reach for a supply depot or a kitchen cupboard.</summary>
        public static List<FurnitureInstance> StoresNear(Vector3 at) => Within(at, 10f, p => p.Use.Store && !Goods.KeepsTools(p.Use.keeps) && !p.Use.shared
            && Flat(p.transform.position - at) <= (p.Use.area == Area.Stock ? p.Use.radius : 6f));
        /// <summary>How fast the wanderer walks here: faster on a wooden or stone path.</summary>
        public static float PathSpeed(Vector3 at) => OnPath(at, out FurnitureInstance path) ? path.Use.pathSpeed : 1f;
        public static bool OnPath(Vector3 at, out FurnitureInstance path)
        {
            path = null;
            if (!Active) return false;
            foreach (FurnitureInstance instance in Active.paths)
            {
                if (!instance || Mathf.Abs(at.y - instance.transform.position.y) > .6f) continue;
                FurnitureDefinition definition = Furnishings.Find(instance.id);
                Rect rect = Footprint(instance.transform.position, Rotated(definition.footprint, instance.turn));
                if (rect.Contains(new Vector2(at.x, at.z))) { path = instance; return true; }
            }
            return false;
        }
        /// <summary>Comfort round a bed: what the pieces within 8 m add, up to 30.</summary>
        public static int Comfort(Vector3 at)
        {
            int total = 0;
            foreach (FurnitureInstance instance in Within(at, 8f, p => true)) total += instance.ComfortGiven;
            return Mathf.Min(30, total);
        }

        // ---- Morning: what happens overnight at the homestead.
        void Dawn()
        {
            var news = new List<string>();
            PlayerWallet wallet = FindAnyObjectByType<PlayerWallet>();
            int coins = 0, sold = 0;
            foreach (FurnitureInstance instance in placed)
            {
                if (!instance) continue;
                if (instance.Use.ships > 0f && !instance.state.box.Empty)
                {
                    StoreBox box = instance.state.box;
                    for (int i = 0; i < box.keys.Count; i++) { coins += Mathf.RoundToInt(Goods.Price(box.keys[i]) * box.counts[i] * instance.Use.ships); sold += box.counts[i]; }
                    box.keys.Clear(); box.counts.Clear();
                }
                instance.Morning();
            }
            if (coins > 0 && wallet) { wallet.Earn(coins); home.shippedCoins = coins; home.shippedCount = sold; news.Add(Lang.F("furniture.shipped", sold, coins)); }
            if (home.savings > 0)
            {
                int interest = Mathf.Max(home.savings >= 50 ? 1 : 0, home.savings / 100);
                home.savings += interest;
            }
            if (Any(Special.Mail) && home.letter < 0) { Homestead.PostLetter(home); news.Add(Lang.T("mail.arrived")); }
            if (string.IsNullOrEmpty(home.bounty)) Homestead.NewBounty(home);
            foreach (string line in news) Morning?.Invoke(line);
            if (news.Count > 0) FindAnyObjectByType<PlayerToolbelt>()?.Notify(string.Join("   ", news));
        }
        public bool Any(Special special) { foreach (FurnitureInstance p in placed) if (p && p.Use.special == special) return true; return false; }
        public bool Any(string id) { foreach (FurnitureInstance p in placed) if (p && p.id == id) return true; return false; }

        public static Vector3 Snap(Vector3 at)
        {
            at.x = Mathf.Round(at.x * 2f) * .5f;
            at.z = Mathf.Round(at.z * 2f) * .5f;
            return at;
        }

        static Vector2Int Rotated(Vector2Int footprint, int turn) => (turn & 1) == 0 ? footprint : new Vector2Int(footprint.y, footprint.x);
        static Rect Footprint(Vector3 centre, Vector2Int size) => new Rect(centre.x - size.x * .44f, centre.z - size.y * .44f, size.x * .88f, size.y * .88f);

        /// <summary>The piece's model on an object: its one mesh, in the craft material (or a see-through ghost).</summary>
        // Open pieces walked on rather than under or between: nothing of them stands in the way.
        static readonly HashSet<string> WalkedOn = new HashSet<string>{ "porch_deck", "wooden_path", "stone_path", "footbridge_kit", "cloth_rug", "stone_steps", "water_channel" };
        /// <summary>An open piece is walked under or between its posts (an arch, a pavilion, a washing line), but what it
        /// draws at body height, its posts, rails and seats, stands in the way all the same (<see cref="Solidity"/>).</summary>
        static void Posts(GameObject root, Mesh mesh)
        {
            List<Bounds> boxes = Solidity.Boxes(mesh, Matrix4x4.identity, null);
            if (boxes.Count == 0) return;
            var solid = new GameObject("Solid");
            solid.transform.SetParent(root.transform, false);
            foreach (Bounds b in boxes) { var box = solid.AddComponent<BoxCollider>(); box.center = b.center; box.size = b.size; }
        }
        internal static bool Dress(GameObject target, string id, Material ghost = null)
        {
            FurnitureCatalog catalog = Active ? Active.catalog : null;
            FurnitureCatalog.Entry look = catalog ? catalog.Find(id) : null;
            if (look == null || !look.mesh) return false;
            // Not `??`: a missing component is a Unity null, which `??` does not see.
            if (!target.TryGetComponent(out MeshFilter filter)) filter = target.AddComponent<MeshFilter>();
            if (!target.TryGetComponent(out MeshRenderer renderer)) renderer = target.AddComponent<MeshRenderer>();
            filter.sharedMesh = look.mesh;
            renderer.sharedMaterial = ghost ? ghost : catalog.material;
            renderer.shadowCastingMode = ghost ? UnityEngine.Rendering.ShadowCastingMode.Off : UnityEngine.Rendering.ShadowCastingMode.On;
            return true;
        }
    }

    /// <summary>Selects a crafted furnishing from the backpack, previews it on the ground, and consumes it only after
    /// a valid click. Hammer building is left intact: choosing furniture puts the held tool away first.</summary>
    [RequireComponent(typeof(VillagePlayer))]
    public sealed class FurniturePlacement : MonoBehaviour
    {
        public static FurniturePlacement Active { get; private set; }
        public const float Reach = 7f;
        VillagePlayer player;
        PlayerBag bag;
        PlayerToolbelt belt;
        InputAction place, cancel, turn;
        string selected;
        int turning;
        GameObject preview;
        Vector3 point;
        bool aimed;

        public string Selected => selected;
        public int Turning => turning;
        public static FurniturePlacement Ensure(VillagePlayer player)
        {
            if (!player) return null;
            return player.TryGetComponent(out FurniturePlacement placement) ? placement : player.gameObject.AddComponent<FurniturePlacement>();
        }

        void Awake()
        {
            Active = this;
            player = GetComponent<VillagePlayer>();
            bag = player ? player.Bag : null;
            belt = GetComponent<PlayerToolbelt>();
            place = new InputAction("Place furniture", InputActionType.Button, "<Mouse>/leftButton");
            cancel = new InputAction("Cancel furniture", InputActionType.Button, "<Mouse>/rightButton");
            turn = new InputAction("Turn furniture", InputActionType.Button, "<Keyboard>/q");
            place.performed += _ => { if (Ready && !OverUi()) TryPlace(); };
            cancel.performed += _ => { if (selected != null) Cancel(); };
            turn.performed += _ => { if (selected != null) { turning = (turning + 1) & 3; VillageSounds.Play(Sfx.Equip, .35f, 1.12f); } };
        }
        void OnEnable() { place.Enable(); cancel.Enable(); turn.Enable(); }
        void OnDisable() { place.Disable(); cancel.Disable(); turn.Disable(); HidePreview(); }
        void OnDestroy()
        {
            place?.Dispose(); cancel?.Dispose(); turn?.Dispose();
            if (Active == this) Active = null;
        }
        bool Ready => selected != null && player && !player.InputLocked && !VillageWindows.AnyOpen && !VillageKeys.Listening;

        public bool Select(string item)
        {
            // The wanderer finds its bag in its own Awake, which may run after this one's.
            if (!bag && player) bag = player.Bag;
            if (!Items.IsFurniture(item, out string id) || !bag || bag.Count(item) <= 0) return false;
            selected = id; turning = 0;
            belt?.Stow(true);
            BuildPreview();
            belt?.Say(Lang.F("furniture.selected", Furnishings.Name(id)));
            VillageSounds.Play(Sfx.BagRustle, .5f, 1.12f);
            return true;
        }
        public void Cancel()
        {
            selected = null;
            HidePreview();
            belt?.Say(Lang.T("furniture.cancelled"));
            VillageSounds.Play(Sfx.BagRustle, .35f, .9f);
        }
        void TryPlace()
        {
            Aim();
            FurnitureWorld world = FurnitureWorld.Ensure();
            string reason = null;
            if (!aimed || !world.CanPlace(selected, point, turning, player, out reason)) { belt?.Refuse(reason ?? Lang.T("furniture.aim")); VillageSounds.Play(Sfx.Bump, .3f); return; }
            string item = Furnishings.Item(selected);
            if (!bag.Take(item, 1)) { Cancel(); return; }
            world.Place(selected, point, turning);
            VillageSounds.Play(Sfx.PlaceFurniture, .8f);
            if (bag.Count(item) <= 0) { string name = Furnishings.Name(selected); selected = null; HidePreview(); belt?.Say(Lang.F("furniture.placed", name)); }
            else belt?.Say(Lang.F("furniture.placed_more", Furnishings.Name(selected)));
        }
        void Update()
        {
            if (selected == null) return;
            Aim();
            if (!preview) BuildPreview();
            if (!preview) return;
            preview.SetActive(aimed);
            if (!aimed) return;
            preview.transform.SetPositionAndRotation(point, Quaternion.Euler(0f, 90f * turning, 0f));
            FurnitureWorld world = FurnitureWorld.Active;
            FurnitureCatalog catalog = world ? world.catalog : null;
            var renderer = preview.GetComponent<MeshRenderer>();
            if (renderer && catalog) renderer.sharedMaterial = world.CanPlace(selected, point, turning, player, out _) ? catalog.ghostGood : catalog.ghostBad;
        }
        void Aim()
        {
            aimed = false;
            if (!player) return;
            Camera camera = player.view ? player.view.GetComponent<Camera>() : Camera.main;
            Mouse mouse = Mouse.current;
            if (camera && mouse != null)
            {
                RaycastHit[] hits = Physics.RaycastAll(camera.ScreenPointToRay(mouse.position.ReadValue()), Reach + 6f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
                Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
                foreach (RaycastHit hit in hits)
                {
                    if (hit.collider.GetComponentInParent<VillagePlayer>() || hit.collider.GetComponentInParent<FurnitureInstance>()) continue;
                    if (Vector3.ProjectOnPlane(hit.point - player.transform.position, Vector3.up).magnitude > Reach) break;
                    point = FurnitureWorld.Snap(hit.point + Vector3.up * .015f);
                    aimed = true;
                    return;
                }
            }
            Vector3 forward = player.model ? player.model.forward : transform.forward;
            point = FurnitureWorld.Snap(player.transform.position + Vector3.ProjectOnPlane(forward, Vector3.up).normalized * 2f);
            point.y = 0f;
            aimed = true;
        }
        void BuildPreview()
        {
            HidePreview();
            FurnitureDefinition definition = Furnishings.Find(selected);
            if (definition == null) return;
            preview = new GameObject("Furniture placement preview") { hideFlags = HideFlags.DontSave };
            FurnitureCatalog catalog = FurnitureWorld.Active ? FurnitureWorld.Active.catalog : null;
            FurnitureWorld.Dress(preview, selected, catalog ? catalog.ghostGood : null);
        }
        void HidePreview()
        {
            if (preview) Destroy(preview);
            preview = null;
        }
        static bool OverUi()
        {
            InventoryWindow inventory = UnityEngine.Object.FindAnyObjectByType<InventoryWindow>();
            return inventory && inventory.IsOpen;
        }
    }
}
