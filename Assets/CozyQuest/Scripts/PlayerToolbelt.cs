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
        public ToolStack[] items = { new ToolStack { kind = ToolKind.Hoe }, new ToolStack { kind = ToolKind.Axe }, new ToolStack { kind = ToolKind.Seeds, amount = 24 } };
        // Stored tools are owned, but cannot be used until moved into a quick slot at the bottom of the bag UI.
        public ToolStack[] backpackItems = new ToolStack[12];
        [SerializeField] int backpackSchemaVersion;
        public MeadowFarming field;
        public Transform tool;
        public GameObject hoeHead;
        public GameObject axeHead;
        public Renderer marker;
        public Material readyMaterial;
        public Material blockedMaterial;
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
            if (StackAt(equipmentSlot) == null || backpackSlot < 0 || backpackSlot >= backpackItems.Length) return false;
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
            if (BackpackAt(backpackSlot) == null || equipmentSlot < 0 || equipmentSlot >= items.Length) return false;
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
            if (first < 0 || second < 0 || first >= backpackItems.Length || second >= backpackItems.Length || backpackItems[first] == null || first == second) return false;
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
            if (backpackItems == null) backpackItems = new ToolStack[12];
            else if (backpackItems.Length != 12) System.Array.Resize(ref backpackItems, 12);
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
                backpackItems = new ToolStack[12];
                backpackSchemaVersion = 1;
            }
            else EnsureBackpackSlots();
        }
        void Awake()
        {
            player = GetComponent<VillagePlayer>(); hud = FindAnyObjectByType<VillageHud>();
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
                select[i].performed += _ => SelectSlot(slot);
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
            nextUse = Time.time + .55f; TargetPoint = Aim();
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
            // The pose peaks on the downward strike at about 62% of its 0.55-second animation.
            yield return new WaitForSeconds(.34f);
            toolAudio?.PlayImpact(kind);
        }
        public void PoseTool(float progress)
        {
            ToolStack selected = StackAt(SelectedSlot);
            if (hoeHead) hoeHead.SetActive(selected != null && selected.kind == ToolKind.Hoe);
            if (axeHead) axeHead.SetActive(selected != null && selected.kind == ToolKind.Axe);
            if (!tool || selected == null) return;
            float pose = VillageWalkAnimation.ToolPoseAt(Mathf.Clamp01(progress));
            Quaternion tilt = VillageWalkAnimation.ToolCarryTilt
                * Quaternion.Euler(VillageWalkAnimation.ToolWristAt(pose), 0f, selected.kind == ToolKind.Axe ? -pose * 10f : 0f);
            tool.SetLocalPositionAndRotation(toolAnchor + VillageWalkAnimation.ToolHold(tilt), tilt);
        }
        void LateUpdate()
        {
            TargetPoint = Aim();
            Swing = Mathf.MoveTowards(Swing, 0f, Time.deltaTime / .5f);
            ToolStack selected = StackAt(SelectedSlot);
            bool holding = selected != null && selected.kind != ToolKind.Seeds;
            player.Carrying = holding;
            if (tool) tool.gameObject.SetActive(holding);
            PoseTool(1f - Swing);
            if (selected == null)
            {
                if (marker) marker.gameObject.SetActive(false);
                if (hud && hud.tools) hud.tools.text = HotbarText() + "\nChoose a tool from your bag.";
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
            if (hud && hud.tools) hud.tools.text = HotbarText() + "\nF Use tool  ·  E Interact / Harvest  ·  Tab / I Inventory\n" + (Time.time < messageUntil ? Message : hint);
        }
        string HotbarText()
        {
            string text = "";
            for (int i = 0; i < items.Length; i++)
            {
                ToolStack stack = items[i];
                string name = stack == null ? "Empty" : stack.kind.ToString() + (stack.kind == ToolKind.Seeds ? " ×" + stack.amount : "");
                text += (i == 0 ? "" : "   ") + (SelectedSlot == i ? "[" + (i + 1) + " " + name + "]" : (i + 1) + " " + name);
            }
            return text;
        }
    }
}
