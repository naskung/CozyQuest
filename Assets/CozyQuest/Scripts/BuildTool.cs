using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CozyQuest
{
    /// <summary>Building with the hammer. With it in hand the pointer shows: it aims at the ground or at the face of a
    /// block, and a ghost of the chosen block (green where it fits, red where it does not) shows where it will go.
    /// {Tool} or a left click builds it, paying from the bag; {Remove} or a right click takes a block down and gives its
    /// cost back. The palette chooses a tab, a design in it and the material it is made of; {Pattern} chooses the next
    /// design, {Rows} turns it. A plan builds a whole house at once. Facing a rock, the hammer breaks it for stone instead.</summary>
    [RequireComponent(typeof(PlayerToolbelt))]
    public sealed class BuildTool : MonoBehaviour
    {
        [Tooltip("See-through look of a block that fits, and of one that does not.")] public Material ghostGood, ghostBad;
        public const float Reach = 8f;
        public bool Plans { get; private set; }
        public int Index { get; private set; }
        public int Turning { get; private set; }
        public Vector3Int Target { get; private set; }
        public bool Aimed { get; private set; }
        public string Reason { get; private set; }
        /// <summary>The block a right click would take down, when the pointer is on one.</summary>
        public Vector3Int? Removable { get; private set; }
        public BreakableRock Rock { get; private set; }
        VillagePlayer player;
        PlayerToolbelt belt;
        InputAction remove, place;
        GameObject ghost;
        MeshFilter ghostFilter;
        MeshRenderer ghostRenderer;
        Vector3Int? forced;
        bool showingPointer;
        readonly Dictionary<int, Mesh> planMeshes = new Dictionary<int, Mesh>();
        // The block last chosen in each tab, and the material last picked, so a tab or a design comes back as it was left.
        readonly Dictionary<BuildCategory, int> lastInTab = new Dictionary<BuildCategory, int>();
        string lastMaterial;
        public RectTransform[] ignoreAreas = new RectTransform[0];
        /// <summary>For the checks: aim only by where the wanderer faces, never by the pointer.</summary>
        public bool IgnorePointer { get; set; }

        BuildWorld World => BuildWorld.Active;
        BlockCatalog Catalog => World ? World.catalog : null;
        public BlockType Block => !Plans && Catalog && Index < Catalog.blocks.Length ? Catalog.blocks[Index] : null;
        public Blueprint Plan => Plans && Catalog && Index < Catalog.blueprints.Length ? Catalog.blueprints[Index] : null;
        bool Holding => belt && belt.Holding(ToolKind.Hammer) && player.InHand == ToolKind.Hammer;

        void Awake()
        {
            player = GetComponent<VillagePlayer>(); belt = GetComponent<PlayerToolbelt>();
            remove = VillageKeys.Button("Remove block", Control.Remove, "<Mouse>/rightButton");
            remove.performed += _ => { if (Ready && !OverUi()) Remove(); };
            // A left click builds where the pointer is, the same as {Tool}, unless it is on the palette.
            place = new InputAction("Place block", InputActionType.Button, "<Mouse>/leftButton");
            place.performed += _ => { if (Ready && !OverUi()) belt.UseSelected(); };
        }
        void OnEnable() { remove.Enable(); place.Enable(); }
        void OnDisable() { remove.Disable(); place.Disable(); if (ghost) ghost.SetActive(false); }
        void OnDestroy() { remove.Dispose(); place.Dispose(); foreach (Mesh mesh in planMeshes.Values) if (mesh) Destroy(mesh); }
        bool Ready => Holding && !player.InputLocked && !VillageKeys.Listening && !VillageWindows.AnyOpen;
        bool OverUi()
        {
            Mouse mouse = Mouse.current;
            if (mouse == null) return false;
            Vector2 at = mouse.position.ReadValue();
            foreach (RectTransform area in ignoreAreas) if (area && area.gameObject.activeInHierarchy && RectTransformUtility.RectangleContainsScreenPoint(area, at, null)) return true;
            return false;
        }
        /// <summary>What the chosen block or plan costs, item by item.</summary>
        public Dictionary<string, int> Cost() => Plans ? (Plan != null ? Catalog.Cost(Plan) : new Dictionary<string, int>()) : Block != null ? BlockCatalog.Cost(Block) : new Dictionary<string, int>();

        public void Select(bool plans, int index)
        {
            Plans = plans;
            int count = Catalog ? (plans ? Catalog.blueprints.Length : Catalog.blocks.Length) : 0;
            Index = count > 0 ? (index % count + count) % count : 0;
            if (Block != null) lastInTab[Block.category] = Index;
            VillageSounds.Play(Sfx.BagRustle, .3f, 1.3f);
        }
        /// <summary>A tab of the palette: the block last chosen there, else its first design.</summary>
        public void SelectCategory(BuildCategory category)
        {
            if (!Catalog) return;
            if (lastInTab.TryGetValue(category, out int index) && index < Catalog.blocks.Length && Catalog.blocks[index].category == category) { Select(false, index); return; }
            BlockType first = Catalog.First(category);
            if (first != null) SelectDesign(first.design);
        }
        /// <summary>The plans tab, at the plan last chosen.</summary>
        public void SelectPlans() => Select(true, Plans ? Index : 0);
        /// <summary>A design, in the material in hand when it comes in it, else the one last picked, else its first.</summary>
        public void SelectDesign(string design)
        {
            if (!Catalog) return;
            BlockType block = (Block != null ? Catalog.Variant(design, Block.material) : null) ?? Catalog.Variant(design, lastMaterial) ?? Catalog.Variant(design, null);
            if (block != null) Select(false, Catalog.IndexOf(block));
        }
        /// <summary>The design in hand, made of something else.</summary>
        public void SelectMaterial(string material)
        {
            if (!Catalog || Block == null) return;
            BlockType block = Catalog.Variant(Block.design, material);
            if (block == null) return;
            lastMaterial = material;
            Select(false, Catalog.IndexOf(block));
        }
        /// <summary>{Pattern}: the next design, tab after tab, then the plans, and round again.</summary>
        public void Next()
        {
            if (!Catalog) return;
            var designs = new List<string>();
            foreach (BuildCategory tab in (BuildCategory[])System.Enum.GetValues(typeof(BuildCategory))) designs.AddRange(Catalog.Designs(tab));
            int at = Plans || Block == null ? -1 : designs.IndexOf(Block.design);
            if (Plans && Index + 1 < Catalog.blueprints.Length) Select(true, Index + 1);
            else if (!Plans && at + 1 >= designs.Count && Catalog.blueprints.Length > 0) Select(true, 0);
            else if (designs.Count > 0) SelectDesign(designs[Plans ? 0 : (at + 1) % designs.Count]);
            belt.Say(Name());
        }
        public void Turn() { Turning = (Turning + 1) & 3; VillageSounds.Play(Sfx.Equip, .35f, 1.3f); }
        /// <summary>For the checks: aim at this cell for the next build or removal, whatever the pointer says.</summary>
        public void AimAt(Vector3Int cell) { forced = cell; Aim(); }
        public string Name() => Plans ? Lang.T("plan." + Plan?.id) : Catalog ? Catalog.Name(Block) : "";
        string CostText(Dictionary<string, int> cost)
        {
            string text = "";
            foreach (var pair in cost) text += (text.Length > 0 ? ", " : "") + Items.Name(pair.Key, null) + " ×" + pair.Value;
            return text;
        }
        bool Affordable(Dictionary<string, int> cost, out string missing)
        {
            missing = null;
            foreach (var pair in cost)
                if (player.Bag.Count(pair.Key) < pair.Value) { missing = Lang.F("build.needs", Items.Name(pair.Key, null), pair.Value, player.Bag.Count(pair.Key)); return false; }
            return true;
        }
        public string Hint
        {
            get
            {
                if (Rock) return Lang.T("build.need_pickaxe");
                string what = Name() + " (" + CostText(Cost()) + ")";
                if (Reason != null) return what + "   ·   " + Reason;
                return Lang.F(Plans ? "hint.build_plan" : "hint.build", what);
            }
        }

        /// <summary>{Tool}: break the rock in front, or build here. Says why not.</summary>
        public bool Use(out string said)
        {
            said = null;
            Aim();
            // Rocks are broken with the pickaxe, not the hammer.
            if (Rock) { said = Lang.T("build.need_pickaxe"); return false; }
            if (!World || !Aimed) { said = Reason ?? Lang.T("build.aim"); return false; }
            if (Reason != null) { said = Reason; return false; }
            Dictionary<string, int> cost = Cost();
            if (!Affordable(cost, out string missing)) { said = missing; return false; }
            foreach (var pair in cost) player.Bag.Take(pair.Key, pair.Value);
            if (Plans)
                foreach (BlueprintCell cell in Plan.cells) World.Place(Target + BlockCatalog.Turned(cell.at, Turning), Catalog.Find(cell.block), cell.turn + Turning);
            else World.Place(Target, Block, Turning);
            VillageSounds.PlayLater(Sfx.Build, .32f, .75f);
            said = Lang.F("build.built", Name());
            belt.Say(said);
            forced = null;
            return true;
        }
        /// <summary>Takes down the block aimed at and gives back what it cost.</summary>
        public bool Remove()
        {
            Aim();
            if (!World) return false;
            Vector3Int? cell = Removable;
            if (!cell.HasValue) { belt.Refuse(Lang.T("build.nothing_to_remove")); return false; }
            BlockType block = World.Remove(cell.Value);
            forced = null;
            if (block == null) return false;
            int lost = 0;
            foreach (var pair in BlockCatalog.Cost(block)) lost += pair.Value - player.Bag.Add(pair.Key, pair.Value);
            belt.Say(lost > 0 ? Lang.F("build.removed_full", Catalog.Name(block)) : Lang.F("build.removed", Catalog.Name(block)));
            VillageSounds.Play(Sfx.Logs, .5f, 1.2f);
            return true;
        }

        // Where the build goes: the pointer's cell when it points at the world within reach, else the cell in front,
        // on top of whatever already stands there.
        void Aim()
        {
            Aimed = false; Reason = null; Removable = null; Rock = null;
            if (!World || !Catalog) { Reason = Lang.T("build.nothing"); return; }
            Vector3 feet = transform.position;
            if (forced.HasValue)
            {
                Target = forced.Value; Aimed = true;
                if (World.Has(forced.Value) || World.Stands(forced.Value)) Removable = forced.Value;
            }
            else if (IgnorePointer || !PointerAim(feet))
            {
                Vector3 facing = player.model ? Vector3.ProjectOnPlane(player.model.forward, Vector3.up).normalized : transform.forward;
                // A rock right in front comes first.
                foreach (Collider hit in Physics.OverlapSphere(feet + facing * 1.2f + Vector3.up * .5f, .9f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                {
                    var rock = hit.GetComponentInParent<BreakableRock>();
                    if (rock && !rock.Broken) { Rock = rock; return; }
                }
                Vector3Int front = World.CellOf(feet + facing * 1.4f);
                Target = World.Top(front.x, front.z); Aimed = true;
                if (Target.y > BuildWorld.GroundCell(Target.x, Target.z)) Removable = Target + Vector3Int.down;
            }
            if (!Aimed) return;
            // The town kit's pieces, and plans made of them, go on its three-metre lattice.
            if (Plans ? Catalog.OnLattice(Plan) : Block != null && Block.span > 1) Target = BuildWorld.Snap(Target);
            Vector3 centre = World.Centre(Target);
            if (Vector3.ProjectOnPlane(centre - feet, Vector3.up).magnitude > Reach) { Reason = Lang.T("cut.far"); return; }
            if (Plans)
            {
                Blueprint plan = Plan;
                if (plan == null) { Reason = Lang.T("build.nothing"); return; }
                foreach (BlueprintCell cell in plan.cells)
                {
                    string reason = World.Blocked(Target + BlockCatalog.Turned(cell.at, Turning), Catalog.Find(cell.block), player, false, cell.turn + Turning);
                    if (reason != null) { Reason = reason; return; }
                }
            }
            else Reason = World.Blocked(Target, Block, player, true, Turning);
            if (Reason == null && !Affordable(Cost(), out string missing)) Reason = missing;
        }
        bool PointerAim(Vector3 feet)
        {
            Mouse mouse = Mouse.current;
            Camera view = player.view ? player.view.GetComponent<Camera>() : Camera.main;
            if (mouse == null || !view) return false;
            Vector2 at = mouse.position.ReadValue();
            if (at.x < 0 || at.y < 0 || at.x > Screen.width || at.y > Screen.height) return false;
            if (OverUi()) return false;
            RaycastHit[] hits = Physics.RaycastAll(view.ScreenPointToRay(at), 80f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
            foreach (RaycastHit hit in hits)
            {
                if (hit.collider.GetComponentInParent<VillagePlayer>()) continue;
                if (Vector3.ProjectOnPlane(hit.point - feet, Vector3.up).magnitude > Reach + 2f) return false;
                var rock = hit.collider.GetComponentInParent<BreakableRock>();
                if (rock && !rock.Broken) { Rock = rock; return true; }
                var built = hit.collider.GetComponentInParent<BuiltBlock>();
                if (built)
                {
                    Removable = built.cell;
                    Target = World.CellOf(hit.point + hit.normal * .5f);
                }
                else
                {
                    Vector3Int cell = World.CellOf(hit.point + Vector3.up * .05f);
                    // On the wide lands' ground the cell stands on it as the ground's own cell (a hill's height).
                    if (World.field && World.field.IsGround(hit.collider)) cell.y = BuildWorld.GroundCell(cell.x, cell.z);
                    Target = cell;
                }
                Aimed = true;
                return true;
            }
            return false;
        }

        void LateUpdate()
        {
            bool holding = Holding && !VillageWindows.AnyOpen;
            // The pointer shows while building, and hides again when the hammer is put away.
            if (holding != showingPointer)
            {
                showingPointer = holding;
                if (holding || !VillageWindows.AnyOpen) { Cursor.visible = holding; Cursor.lockState = CursorLockMode.None; }
            }
            if (!holding) { if (ghost) ghost.SetActive(false); return; }
            Aim();
            ShowGhost();
        }
        void ShowGhost()
        {
            if (!ghost)
            {
                ghost = new GameObject("Build ghost", typeof(MeshFilter), typeof(MeshRenderer)) { hideFlags = HideFlags.DontSave };
                ghostFilter = ghost.GetComponent<MeshFilter>(); ghostRenderer = ghost.GetComponent<MeshRenderer>();
                ghostRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; ghostRenderer.receiveShadows = false;
            }
            bool show = Aimed && !Rock && World;
            ghost.SetActive(show);
            if (!show) return;
            ghostRenderer.sharedMaterial = Reason == null ? ghostGood : ghostBad;
            if (Plans)
            {
                ghostFilter.sharedMesh = PlanMesh(Index, Turning);
                ghost.transform.SetPositionAndRotation(World.Base(Target), Quaternion.identity);
            }
            else if (Block != null)
            {
                ghostFilter.sharedMesh = Block.mesh;
                ghost.transform.SetPositionAndRotation(World.Base(Target), Quaternion.Euler(0, 90f * Turning, 0));
            }
        }
        // A whole plan as one see-through mesh, made once for each plan and each way it can face.
        Mesh PlanMesh(int index, int turn)
        {
            int key = index * 4 + turn;
            if (planMeshes.TryGetValue(key, out Mesh mesh) && mesh) return mesh;
            var parts = new List<CombineInstance>();
            foreach (BlueprintCell cell in Catalog.blueprints[index].cells)
            {
                BlockType block = Catalog.Find(cell.block);
                if (block == null || !block.mesh) continue;
                Vector3Int at = BlockCatalog.Turned(cell.at, turn);
                parts.Add(new CombineInstance { mesh = block.mesh, transform = Matrix4x4.TRS(new Vector3(at.x, at.y, at.z), Quaternion.Euler(0, 90f * (cell.turn + turn), 0), Vector3.one) });
            }
            mesh = new Mesh { name = "Plan ghost", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            mesh.CombineMeshes(parts.ToArray(), true, true);
            planMeshes[key] = mesh;
            return mesh;
        }
    }
}
