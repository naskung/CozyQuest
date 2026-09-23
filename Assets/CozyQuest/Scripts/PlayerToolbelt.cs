using UnityEngine;
using UnityEngine.InputSystem;

namespace CozyQuest
{
    public enum ToolKind { Hoe, Axe, Seeds }
    [System.Serializable]
    public sealed class ToolStack
    {
        public ToolKind kind;
        public int amount = 1;
    }
    [RequireComponent(typeof(VillagePlayer))]
    public sealed class PlayerToolbelt : MonoBehaviour
    {
        public const int QuickSlotCount = 10;
        /// <summary>The most backpack slots any bag gives. How many are open depends on the bag worn.</summary>
        public const int MaxBackpack = 24;
        public ToolStack[] items = { new ToolStack { kind = ToolKind.Hoe }, new ToolStack { kind = ToolKind.Axe }, new ToolStack { kind = ToolKind.Seeds, amount = 24 } };
        // Stored tools are owned, but cannot be used until moved into a quick slot at the bottom of the bag UI.
        public ToolStack[] backpackItems = new ToolStack[MaxBackpack];
        [SerializeField] int backpackSchemaVersion;
        public MeadowFarming field;
        public Transform tool;
        public GameObject hoeHead;
        public GameObject axeHead;
        public Renderer marker;
        public Material readyMaterial;
        public Material blockedMaterial;
        [Header("Carried on the body while not in hand")]
        [Tooltip("A long tool, slung across the back.")] public GameObject hoeHolster;
        [Tooltip("A short tool, tucked in the belt at the hip.")] public GameObject axeHolster;
        [Tooltip("The seed pouch on its shoulder strap.")] public GameObject seedHolster;
        public ToolKind Selected { get; private set; }
        public int SelectedSlot { get; private set; }
        public Vector3 TargetPoint { get; private set; }
        public string Message { get; private set; } = "Face a clear patch of meadow, then use your hoe.";
        public float Swing { get; private set; }
        public event System.Action Changed;
        VillagePlayer player;
        VillageHud hud;
        InputAction use;
        InputAction[] select;
        float nextUse;
        float messageUntil;
        Vector3 toolAnchor;
        VillageToolAudio toolAudio;
        Wardrobe wardrobe;
        public VillageToolAudio ToolAudio => toolAudio;

        public int Count(ToolKind kind)
        {
            int total = 0;
            foreach (var item in items) if (item != null && item.kind == kind) total += item.amount;
            return total;
        }
        public ToolStack StackAt(int slot) => slot >= 0 && slot < items.Length ? items[slot] : null;
        public ToolStack BackpackAt(int slot)
        {
            EnsureBackpackSlots();
            return slot >= 0 && slot < backpackItems.Length ? backpackItems[slot] : null;
        }
        public bool HasSelectedTool => StackAt(SelectedSlot) != null;
        /// <summary>Backpack slots the worn bag opens.</summary>
        public int BackpackSlots => wardrobe ? Mathf.Min(MaxBackpack, wardrobe.BagSlots) : Wardrobe.DefaultSlots;
        public int StoredTools { get { int count = 0; foreach (ToolStack item in backpackItems) if (item != null) count++; return count; } }
        /// <summary>Whether a tool is stored in a slot a bag with this many slots would not have.</summary>
        public bool StoredBeyond(int slots)
        {
            for (int i = slots; i < backpackItems.Length; i++) if (backpackItems[i] != null) return true;
            return false;
        }
        bool InQuickSlots(ToolKind kind)
        {
            foreach (ToolStack item in items) if (item != null && item.kind == kind) return true;
            return false;
        }
        public void Give(ToolKind kind, int amount)
        {
            foreach (var item in items) if (item != null && item.kind == kind)
            {
                item.amount = Mathf.Max(0, item.amount + amount);
                Changed?.Invoke();
                return;
            }
        }
        public bool Select(ToolKind kind)
        {
            for (int i = 0; i < items.Length; i++) if (items[i] != null && items[i].kind == kind) return SelectSlot(i);
            return false;
        }
        public bool SelectSlot(int slot)
        {
            ToolStack stack = StackAt(slot);
            if (stack == null || (stack.amount <= 0 && stack.kind != ToolKind.Seeds)) return false;
            SelectedSlot = slot;
            Selected = stack.kind;
            Changed?.Invoke();
            return true;
        }
        public bool SwapSlots(int first, int second)
        {
            if (first < 0 || second < 0 || first >= items.Length || second >= items.Length || first == second) return false;
            ToolStack selected = StackAt(SelectedSlot);
            ToolStack swap = items[first];
            items[first] = items[second];
            items[second] = swap;
            RestoreSelectedTool(selected);
            Changed?.Invoke();
            return true;
        }
        public bool MoveEquipmentToBackpack(int equipmentSlot, int backpackSlot)
        {
            EnsureBackpackSlots();
            if (StackAt(equipmentSlot) == null || backpackSlot < 0 || backpackSlot >= BackpackSlots) return false;
            ToolStack selected = StackAt(SelectedSlot);
            ToolStack swap = backpackItems[backpackSlot];
            backpackItems[backpackSlot] = items[equipmentSlot];
            items[equipmentSlot] = swap;
            RestoreSelectedTool(selected);
            Changed?.Invoke();
            return true;
        }
        public bool MoveBackpackToEquipment(int backpackSlot, int equipmentSlot)
        {
            EnsureBackpackSlots();
            if (BackpackAt(backpackSlot) == null || backpackSlot >= BackpackSlots || equipmentSlot < 0 || equipmentSlot >= items.Length) return false;
            ToolStack swap = items[equipmentSlot];
            items[equipmentSlot] = backpackItems[backpackSlot];
            backpackItems[backpackSlot] = swap;
            SelectedSlot = equipmentSlot;
            Selected = items[equipmentSlot].kind;
            Changed?.Invoke();
            return true;
        }
        public bool MoveBackpackSlots(int first, int second)
        {
            EnsureBackpackSlots();
            if (first < 0 || second < 0 || first >= BackpackSlots || second >= BackpackSlots || backpackItems[first] == null || first == second) return false;
            ToolStack swap = backpackItems[first];
            backpackItems[first] = backpackItems[second];
            backpackItems[second] = swap;
            Changed?.Invoke();
            return true;
        }
        void RestoreSelectedTool(ToolStack selected)
        {
            if (selected != null)
                for (int i = 0; i < items.Length; i++) if (items[i] == selected)
                {
                    SelectedSlot = i;
                    Selected = selected.kind;
                    return;
                }
            SelectedSlot = -1;
            Selected = ToolKind.Hoe;
        }
        void EnsureBackpackSlots()
        {
            if (backpackItems == null) backpackItems = new ToolStack[MaxBackpack];
            else if (backpackItems.Length != MaxBackpack) System.Array.Resize(ref backpackItems, MaxBackpack);
        }
        void EnsureQuickSlots()
        {
            if (items == null) items = new ToolStack[QuickSlotCount];
            else if (items.Length != QuickSlotCount) System.Array.Resize(ref items, QuickSlotCount);
        }
        void MigrateBackpackSlots()
        {
            // Unity serializes a newly introduced ToolStack[] into old scenes as default Hoe entries.
            // This first-run migration makes those placeholders empty, rather than cloning starter hoes.
            if (backpackSchemaVersion < 1)
            {
                backpackItems = new ToolStack[MaxBackpack];
                backpackSchemaVersion = 1;
            }
            else EnsureBackpackSlots();
        }
        void Awake()
        {
            player = GetComponent<VillagePlayer>(); hud = FindAnyObjectByType<VillageHud>(); wardrobe = GetComponent<Wardrobe>();
            toolAudio = GetComponent<VillageToolAudio>();
            if (!toolAudio) toolAudio = gameObject.AddComponent<VillageToolAudio>();
            MigrateBackpackSlots();
            // Old scenes started with three tools. Preserve those exact items, then add seven empty
            // quick slots so a player can organize their whole working set instead of just three tools.
            EnsureQuickSlots();
            if (items.Length > 0 && items[0] != null) { SelectedSlot = 0; Selected = items[0].kind; }
            if (tool && tool.parent && tool.parent.name != VillageWalkAnimation.GripName) toolAnchor = tool.localPosition;
            use = new InputAction("Use tool", InputActionType.Button, "<Keyboard>/f");
            use.performed += OnUse;
            select = new InputAction[items.Length];
            for (int i = 0; i < items.Length; i++)
            {
                int slot = i;
                string key = i == 9 ? "0" : (i + 1).ToString();
                select[i] = new InputAction("Select tool slot " + (i + 1), InputActionType.Button, "<Keyboard>/" + key);
                select[i].performed += _ => { if (slot != SelectedSlot && SelectSlot(slot)) VillageSounds.Play(Selected == ToolKind.Seeds ? Sfx.BagRustle : Sfx.Equip, .8f); };
            }
        }
        void OnEnable() { use.Enable(); foreach (var action in select) action.Enable(); }
        void OnDisable() { use.Disable(); foreach (var action in select) action.Disable(); if (marker) marker.gameObject.SetActive(false); }
        void OnDestroy() { use.Dispose(); foreach (var action in select) action.Dispose(); }
        void OnUse(InputAction.CallbackContext _) => UseSelected();
        Vector3 Aim()
        {
            Vector3 facing = player.model ? Vector3.ProjectOnPlane(player.model.forward, Vector3.up).normalized : transform.forward;
            Vector3 at = transform.position + facing * 1.35f;
            at.y = field && field.meadow ? field.meadow.bounds.max.y : 0f;
            return at;
        }
        ChoppableTree FindTree()
        {
            ChoppableTree nearest = null; float distance = 2.1f;
            foreach (var hit in Physics.OverlapSphere(transform.position + Vector3.up * .7f, 2.1f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                var tree = hit.GetComponent<ChoppableTree>(); if (!tree) continue;
                Vector3 delta = Vector3.ProjectOnPlane(tree.transform.position-transform.position, Vector3.up);
                if (delta.magnitude >= distance || Vector3.Dot(delta.normalized, Vector3.ProjectOnPlane(player.model.forward, Vector3.up).normalized) < .55f) continue;
                Vector3 basePoint = tree.transform.position; basePoint.y = transform.position.y;
                if (!MeadowFarming.ClearReach(player, basePoint, hit)) continue;
                nearest = tree; distance = delta.magnitude;
            }
            return nearest;
        }
        public bool UseSelected()
        {
            ToolStack selected = StackAt(SelectedSlot);
            if (selected == null || Time.time < nextUse || !field || GetComponent<InventoryWindow>()?.IsOpen == true) return false;
            nextUse = Time.time + VillageWalkAnimation.ToolTime; TargetPoint = Aim();
            bool success = false;
            if (selected.kind == ToolKind.Hoe && selected.amount > 0)
            {
                success = field.Till(player, TargetPoint, out string result); Message = result;
            }
            else if (selected.kind == ToolKind.Seeds)
            {
                FarmPlot plot = field.PlotAt(TargetPoint);
                if (!plot) Message = "Till this meadow with a Hoe first.";
                else if (!MeadowFarming.ClearReach(player, TargetPoint, null)) Message = "Move closer to the soil with a clear view.";
                else if (plot.Sown) Message = "This plot is already growing.";
                else if (selected.amount == 0) Message = "No seeds left. Harvest a meadow crop to get one back.";
                else { success = plot.Sow(); Give(ToolKind.Seeds, -1); Message = "Turnips planted. E to harvest when ripe."; }
            }
            else if (selected.kind == ToolKind.Axe && selected.amount > 0)
            {
                var tree = FindTree();
                if (!tree) Message = "Face a nearby tree to chop it.";
                else { int before = tree.hits; Message = tree.Chop(player.Bag); success = tree.hits < before; }
            }
            if (success)
            {
                Swing = 1f;
                player.PlayToolAction(selected.kind);
                toolAudio?.PlaySwing(selected.kind);
                StartCoroutine(PlayImpactAtContact(selected.kind));
            }
            messageUntil = Time.time + 3f; return success;
        }
        System.Collections.IEnumerator PlayImpactAtContact(ToolKind kind)
        {
            // The sound lands on the frame the head meets the soil or the trunk.
            yield return new WaitForSeconds(VillageWalkAnimation.ToolTime * VillageWalkAnimation.StrikeAt);
            toolAudio?.PlayImpact(kind);
        }
        // The hand grip carries the tool's whole orientation; the rig turns it for walking and for every
        // point of a swing. Here the tool only sits in the fist and shows the right head.
        public void PoseTool()
        {
            ToolStack selected = StackAt(SelectedSlot);
            if (hoeHead) hoeHead.SetActive(selected != null && selected.kind == ToolKind.Hoe);
            if (axeHead) axeHead.SetActive(selected != null && selected.kind == ToolKind.Axe);
            if (!tool || selected == null) return;
            tool.SetLocalPositionAndRotation(toolAnchor + VillageWalkAnimation.ToolHold(Quaternion.identity), Quaternion.identity);
        }
        void LateUpdate()
        {
            TargetPoint = Aim();
            Swing = Mathf.MoveTowards(Swing, 0f, Time.deltaTime / VillageWalkAnimation.ToolTime);
            ToolStack selected = StackAt(SelectedSlot);
            bool holding = selected != null && selected.kind != ToolKind.Seeds;
            player.Carrying = holding;
            if (holding) player.CarriedTool = selected.kind;
            if (tool) tool.gameObject.SetActive(holding);
            // Tools in the quick bar but not in hand ride on the body: long ones across the back, short ones at the belt.
            if (hoeHolster) hoeHolster.SetActive(InQuickSlots(ToolKind.Hoe) && !(holding && selected.kind == ToolKind.Hoe));
            if (axeHolster) axeHolster.SetActive(InQuickSlots(ToolKind.Axe) && !(holding && selected.kind == ToolKind.Axe));
            if (seedHolster) seedHolster.SetActive(InQuickSlots(ToolKind.Seeds));
            PoseTool();
            if (selected == null)
            {
                if (marker) marker.gameObject.SetActive(false);
                if (hud && hud.tools) hud.tools.text = "Empty hand  ·  Tab opens your bag";
                return;
            }
            string hint = ""; bool valid = false;
            if (field && selected.kind == ToolKind.Hoe) valid = field.CanTill(player, TargetPoint, out hint);
            else if (selected.kind == ToolKind.Seeds)
            {
                var plot = field ? field.PlotAt(TargetPoint) : null;
                valid = plot && !plot.Sown && selected.amount > 0 && MeadowFarming.ClearReach(player, TargetPoint, null);
                hint = valid ? "F · Plant turnips" : "Face bare tilled soil. E harvests ripe crops.";
            }
            else { var tree = FindTree(); valid = tree && !tree.IsStump; hint = valid ? "F · Chop tree" : "Face a nearby tree."; }
            if (marker)
            {
                marker.gameObject.SetActive(selected.kind != ToolKind.Axe);
                marker.transform.position = TargetPoint + Vector3.up * .10f;
                marker.sharedMaterial = valid ? readyMaterial : blockedMaterial;
            }
            if (hud && hud.tools) hud.tools.text = "<b>" + ToolName(selected) + "</b>   " + (Time.time < messageUntil ? Message : hint);
        }
        static string ToolName(ToolStack stack) => stack.kind == ToolKind.Seeds ? "Seeds ×" + stack.amount : stack.kind.ToString();
    }
}
