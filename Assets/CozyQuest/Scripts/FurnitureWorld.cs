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

        public string Prompt => "E  Pick up " + Furnishings.Name(id);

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
            player.GetComponent<PlayerToolbelt>()?.Say(Furnishings.Name(id) + " returned to the backpack.");
        }
    }

    /// <summary>Owns every crafted furnishing in the loaded world. Furniture can be placed in any loaded streamed
    /// chunk; it is deliberately independent of BuildWorld, which only owns hammer-built blocks.</summary>
    public sealed class FurnitureWorld : MonoBehaviour
    {
        public static FurnitureWorld Active { get; private set; }
        readonly List<FurnitureInstance> placed = new List<FurnitureInstance>();
        static Material wood, woodDark, stone, fabric, metal, warm, foliage;

        void Awake()
        {
            Active = this;
            EnsureMaterials();
        }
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
            if (definition == null) { reason = "That furnishing does not exist."; return false; }
            if (WorldStreamer.Active && !WorldStreamer.Active.Roams(position, .25f))
            {
                reason = "That ground has not loaded yet.";
                return false;
            }
            Vector2Int size = Rotated(definition.footprint, turn);
            Rect bounds = Footprint(position, size);
            if (player && bounds.Contains(new Vector2(player.transform.position.x, player.transform.position.z)))
            {
                reason = "Step aside before placing it.";
                return false;
            }
            foreach (FurnitureInstance instance in placed)
            {
                if (!instance) continue;
                FurnitureDefinition other = Furnishings.Find(instance.id);
                if (other == null) continue;
                if (bounds.Overlaps(Footprint(instance.transform.position, Rotated(other.footprint, instance.turn))))
                {
                    reason = "There is already furniture there.";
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
            BuildVisual(definition, root.transform, false);
            Vector2Int footprint = Rotated(definition.footprint, turn);
            var collider = root.AddComponent<BoxCollider>();
            collider.size = new Vector3(footprint.x * .88f, VisualHeight(definition.form), footprint.y * .88f);
            collider.center = new Vector3(0f, collider.size.y * .5f, 0f);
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
        static float VisualHeight(FurnitureForm form) => form switch
        {
            FurnitureForm.Bed or FurnitureForm.Rack or FurnitureForm.Scarecrow => 1.55f,
            FurnitureForm.Lantern => 2.1f,
            FurnitureForm.Fire => .75f,
            _ => 1.15f,
        };

        internal static void BuildVisual(FurnitureDefinition definition, Transform parent, bool preview)
        {
            EnsureMaterials();
            float wide = definition.footprint.x > 1 ? 1.65f : 1f;
            float deep = definition.footprint.y > 1 ? 1.65f : 1f;
            switch (definition.form)
            {
                case FurnitureForm.Chest:
                    Part(parent, "Chest body", PrimitiveType.Cube, new Vector3(0f, .34f, 0f), new Vector3(.86f * wide, .6f, .68f * deep), WoodFor(definition));
                    Part(parent, "Chest lid", PrimitiveType.Cube, new Vector3(0f, .67f, 0f), new Vector3(.9f * wide, .14f, .72f * deep), woodDark);
                    Part(parent, "Chest lock", PrimitiveType.Cube, new Vector3(0f, .49f, -.36f * deep), new Vector3(.12f, .17f, .06f), metal);
                    break;
                case FurnitureForm.Crate:
                    Part(parent, "Crate", PrimitiveType.Cube, new Vector3(0f, .3f, 0f), new Vector3(.8f * wide, .6f, .72f * deep), WoodFor(definition));
                    for (int i = -1; i <= 1; i++) Part(parent, "Crate slat", PrimitiveType.Cube, new Vector3(i * .24f * wide, .61f, 0f), new Vector3(.08f, .05f, .76f * deep), woodDark);
                    break;
                case FurnitureForm.Bench:
                    Part(parent, "Bench top", PrimitiveType.Cube, new Vector3(0f, .58f, 0f), new Vector3(.9f * wide, .13f, .46f * deep), WoodFor(definition));
                    Legs(parent, wide, deep, .5f, woodDark);
                    break;
                case FurnitureForm.Table:
                    Part(parent, "Table top", PrimitiveType.Cube, new Vector3(0f, .75f, 0f), new Vector3(.9f * wide, .13f, .78f * deep), WoodFor(definition));
                    Legs(parent, wide, deep, .7f, woodDark);
                    break;
                case FurnitureForm.Stool:
                    Part(parent, "Seat", PrimitiveType.Cylinder, new Vector3(0f, .57f, 0f), new Vector3(.32f, .1f, .32f), WoodFor(definition));
                    Legs(parent, .7f, .7f, .52f, woodDark);
                    break;
                case FurnitureForm.Bed:
                    Part(parent, "Bed frame", PrimitiveType.Cube, new Vector3(0f, .33f, 0f), new Vector3(.94f * wide, .25f, .78f * deep), woodDark);
                    Part(parent, "Bed quilt", PrimitiveType.Cube, new Vector3(0f, .5f, -.07f), new Vector3(.86f * wide, .16f, .68f * deep), fabric);
                    Part(parent, "Pillow", PrimitiveType.Cube, new Vector3(0f, .61f, .26f * deep), new Vector3(.66f * wide, .12f, .22f), warm);
                    break;
                case FurnitureForm.Rack:
                    Part(parent, "Rack back", PrimitiveType.Cube, new Vector3(0f, .8f, .27f * deep), new Vector3(.9f * wide, 1.45f, .09f), WoodFor(definition));
                    for (int i = 0; i < 3; i++) Part(parent, "Shelf", PrimitiveType.Cube, new Vector3(0f, .28f + i * .48f, 0f), new Vector3(.96f * wide, .09f, .57f * deep), woodDark);
                    break;
                case FurnitureForm.Barrel:
                    Part(parent, "Barrel", PrimitiveType.Cylinder, new Vector3(0f, .48f, 0f), new Vector3(.44f * wide, .9f, .44f * deep), WoodFor(definition));
                    for (int i = 0; i < 2; i++) Part(parent, "Barrel hoop", PrimitiveType.Cylinder, new Vector3(0f, .33f + i * .32f, 0f), new Vector3(.465f * wide, .045f, .465f * deep), metal);
                    break;
                case FurnitureForm.Bin:
                    Part(parent, "Planter", PrimitiveType.Cube, new Vector3(0f, .28f, 0f), new Vector3(.9f * wide, .48f, .78f * deep), WoodFor(definition));
                    Part(parent, "Soil", PrimitiveType.Cube, new Vector3(0f, .55f, 0f), new Vector3(.75f * wide, .08f, .62f * deep), stone);
                    for (int i = -1; i <= 1; i++) Part(parent, "Sprout", PrimitiveType.Sphere, new Vector3(i * .2f * wide, .7f, 0f), new Vector3(.17f, .32f, .17f), foliage);
                    break;
                case FurnitureForm.Scarecrow:
                    Part(parent, "Post", PrimitiveType.Cylinder, new Vector3(0f, .72f, 0f), new Vector3(.1f, 1.42f, .1f), WoodFor(definition));
                    Part(parent, "Arms", PrimitiveType.Cube, new Vector3(0f, 1.08f, 0f), new Vector3(.95f * wide, .1f, .1f), woodDark);
                    Part(parent, "Head", PrimitiveType.Sphere, new Vector3(0f, 1.45f, 0f), new Vector3(.34f, .34f, .34f), warm);
                    Part(parent, "Hat", PrimitiveType.Cylinder, new Vector3(0f, 1.66f, 0f), new Vector3(.34f, .1f, .34f), foliage);
                    break;
                case FurnitureForm.Fire:
                    Part(parent, "Stone ring", PrimitiveType.Cylinder, new Vector3(0f, .09f, 0f), new Vector3(.72f * wide, .18f, .72f * deep), stone);
                    Part(parent, "Firewood", PrimitiveType.Cylinder, new Vector3(0f, .23f, 0f), new Vector3(.12f, .62f, .12f), woodDark, new Vector3(0f, 0f, 90f));
                    Part(parent, "Flame", PrimitiveType.Sphere, new Vector3(0f, .42f, 0f), new Vector3(.34f, .55f, .34f), warm);
                    break;
                case FurnitureForm.Lantern:
                    Part(parent, "Lantern post", PrimitiveType.Cylinder, new Vector3(0f, .92f, 0f), new Vector3(.11f, 1.8f, .11f), woodDark);
                    Part(parent, "Lantern housing", PrimitiveType.Cube, new Vector3(0f, 1.52f, 0f), new Vector3(.33f, .43f, .33f), metal);
                    Part(parent, "Lantern glow", PrimitiveType.Sphere, new Vector3(0f, 1.52f, 0f), new Vector3(.21f, .29f, .21f), warm);
                    break;
            }
            if (preview) foreach (Collider collider in parent.GetComponentsInChildren<Collider>()) collider.enabled = false;
        }

        static void Legs(Transform parent, float wide, float deep, float height, Material material)
        {
            foreach (float x in new[] { -.34f * wide, .34f * wide })
                foreach (float z in new[] { -.23f * deep, .23f * deep })
                    Part(parent, "Leg", PrimitiveType.Cube, new Vector3(x, height * .5f, z), new Vector3(.1f, height, .1f), material);
        }
        static void Part(Transform parent, string name, PrimitiveType shape, Vector3 position, Vector3 scale, Material material, Vector3 angles = default)
        {
            GameObject part = GameObject.CreatePrimitive(shape);
            part.name = name;
            part.transform.SetParent(parent, false);
            part.transform.localPosition = position;
            part.transform.localRotation = Quaternion.Euler(angles);
            part.transform.localScale = scale;
            Renderer renderer = part.GetComponent<Renderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            Collider collider = part.GetComponent<Collider>(); if (collider) collider.enabled = false;
        }
        static Material WoodFor(FurnitureDefinition definition) => definition.category == FurnitureCategory.Cooking ? woodDark : wood;
        static void EnsureMaterials()
        {
            if (wood) return;
            Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            Material Make(string name, Color color, float metallic = 0f) { var material = new Material(shader) { name = name, color = color }; material.SetColor("_BaseColor", color); material.SetFloat("_Metallic", metallic); material.SetFloat("_Smoothness", .25f); return material; }
            wood = Make("Furniture warm wood", new Color(.45f, .22f, .10f));
            woodDark = Make("Furniture dark wood", new Color(.22f, .10f, .05f));
            stone = Make("Furniture stone", new Color(.35f, .34f, .28f));
            fabric = Make("Furniture cloth", new Color(.32f, .55f, .42f));
            metal = Make("Furniture iron", new Color(.18f, .23f, .27f), .45f);
            warm = Make("Furniture warm light", new Color(1f, .56f, .15f));
            foliage = Make("Furniture foliage", new Color(.23f, .42f, .16f));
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
            return player.GetComponent<FurniturePlacement>() ?? player.gameObject.AddComponent<FurniturePlacement>();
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
            belt?.Say("Selected " + Furnishings.Name(id) + ". Click ground to place; Q rotates; right click cancels.");
            VillageSounds.Play(Sfx.BagRustle, .5f, 1.12f);
            return true;
        }
        public void Cancel()
        {
            selected = null;
            HidePreview();
            belt?.Say("Furniture placement cancelled.");
            VillageSounds.Play(Sfx.BagRustle, .35f, .9f);
        }
        void TryPlace()
        {
            Aim();
            FurnitureWorld world = FurnitureWorld.Ensure();
            string reason = null;
            if (!aimed || !world.CanPlace(selected, point, turning, player, out reason)) { belt?.Say(reason ?? "Aim at clear ground to place it."); return; }
            string item = Furnishings.Item(selected);
            if (!bag.Take(item, 1)) { Cancel(); return; }
            world.Place(selected, point, turning);
            VillageSounds.Play(Sfx.Logs, .45f, 1.06f);
            if (bag.Count(item) <= 0) { string name = Furnishings.Name(selected); selected = null; HidePreview(); belt?.Say(name + " placed."); }
            else belt?.Say(Furnishings.Name(selected) + " placed. Click to place another.");
        }
        void Update()
        {
            if (selected == null) return;
            Aim();
            if (!preview) BuildPreview();
            if (!preview) return;
            preview.SetActive(aimed);
            if (aimed) preview.transform.SetPositionAndRotation(point, Quaternion.Euler(0f, 90f * turning, 0f));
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
            FurnitureWorld.BuildVisual(definition, preview.transform, true);
            foreach (Renderer renderer in preview.GetComponentsInChildren<Renderer>()) renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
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
