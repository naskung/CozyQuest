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
    }

    /// <summary>The runtime identity of one placed furnishing. Keeping this on the root lets placement, pickup, and
    /// future storage, cooking, and bed interactions find the whole object rather than one visual part.</summary>
    public sealed class FurnitureInstance : MonoBehaviour, IInteractable
    {
        public string id;
        public int turn;

        public string Prompt => Lang.F("ground.pick_up", Furnishings.Name(id));

        public bool CanInteract(VillagePlayer player)
        {
            return player && player.Bag && player.Bag.Space > 0 && FurnitureWorld.Active && Furnishings.Find(id) != null;
        }

        // Furniture is never locked to Willowmere. Picking it up restores the same stable backpack item,
        // allowing a player to move a settlement rather than having to destroy and re-craft its contents.
        public void Interact(VillagePlayer player)
        {
            if (!CanInteract(player)) return;
            string item = Furnishings.Item(id);
            if (player.Bag.Add(item, 1) != 1) return;
            FurnitureWorld.Active.Remove(this);
            VillageSounds.Play(Sfx.BagRustle, .5f, 1.02f);
            player.GetComponent<PlayerToolbelt>()?.Say(Lang.F("furniture.picked_up", Furnishings.Name(id)));
        }
    }

    /// <summary>Owns every crafted furnishing in the loaded world. Furniture can be placed in any loaded streamed
    /// chunk; it is deliberately independent of BuildWorld, which only owns hammer-built blocks. Each piece is one
    /// object: its model from the catalogue and a box round it (only a trigger, for picking up, when it is walked
    /// through or over, like an arch or a rug).</summary>
    public sealed class FurnitureWorld : MonoBehaviour
    {
        public static FurnitureWorld Active { get; private set; }
        [Tooltip("Every piece's model and picture.")] public FurnitureCatalog catalog;
        readonly List<FurnitureInstance> placed = new List<FurnitureInstance>();

        void Awake() { Active = this; }
        void OnDestroy() { if (Active == this) Active = null; }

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

        public FurnitureInstance Place(string id, Vector3 position, int turn)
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
            }
            else
            {
                // No model baked for it: a plain box of its footprint keeps it placeable and pickable.
                collider.size = new Vector3(definition.footprint.x * .88f, 1f, definition.footprint.y * .88f);
                collider.center = new Vector3(0f, .5f, 0f);
            }
            placed.Add(instance);
            return instance;
        }

        public void Remove(FurnitureInstance instance)
        {
            if (!instance) return;
            placed.Remove(instance);
            Destroy(instance.gameObject);
        }

        public List<SavedFurniture> Saved()
        {
            var saved = new List<SavedFurniture>(placed.Count);
            foreach (FurnitureInstance instance in placed)
                if (instance && Furnishings.Find(instance.id) != null)
                    saved.Add(new SavedFurniture { id = instance.id, position = instance.transform.position, turn = instance.turn });
            return saved;
        }

        public void Restore(IEnumerable<SavedFurniture> saved)
        {
            foreach (FurnitureInstance instance in placed.ToArray()) if (instance) Destroy(instance.gameObject);
            placed.Clear();
            if (saved == null) return;
            foreach (SavedFurniture item in saved)
                if (item != null && Furnishings.Find(item.id) != null) Place(item.id, item.position, item.turn);
        }

        public static Vector3 Snap(Vector3 at)
        {
            at.x = Mathf.Round(at.x * 2f) * .5f;
            at.z = Mathf.Round(at.z * 2f) * .5f;
            return at;
        }

        static Vector2Int Rotated(Vector2Int footprint, int turn) => (turn & 1) == 0 ? footprint : new Vector2Int(footprint.y, footprint.x);
        static Rect Footprint(Vector3 centre, Vector2Int size) => new Rect(centre.x - size.x * .44f, centre.z - size.y * .44f, size.x * .88f, size.y * .88f);

        /// <summary>The piece's model on an object: its one mesh, in the craft material (or a see-through ghost).</summary>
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
            if (!aimed || !world.CanPlace(selected, point, turning, player, out reason)) { belt?.Say(reason ?? Lang.T("furniture.aim")); return; }
            string item = Furnishings.Item(selected);
            if (!bag.Take(item, 1)) { Cancel(); return; }
            world.Place(selected, point, turning);
            VillageSounds.Play(Sfx.Logs, .45f, 1.06f);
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
