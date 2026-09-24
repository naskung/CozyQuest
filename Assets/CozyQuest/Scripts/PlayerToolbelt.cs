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
        /// <summary>Where the hand takes each tool when fetching it from the body or putting it back, in the tool's own
        /// space: the hoe high on the handle behind the right shoulder, the axe just under its head at the belt.</summary>
        public static readonly Vector3 HoeGrab = new Vector3(0, .55f, 0), AxeGrab = new Vector3(0, .5f, 0);
        /// <summary>The top of the seed pouch, in body space, where the hand goes for a handful.</summary>
        public static readonly Vector3 PouchGrab = new Vector3(.2f, .72f, .2f);
        public ToolKind Selected { get; private set; }
        public int SelectedSlot { get; private set; }
        public Vector3 TargetPoint { get; private set; }
        public string Message { get; private set; } = "Face a clear patch of meadow, then use your hoe.";
        public float Swing { get; private set; }
        public event System.Action Changed;
        VillagePlayer player;
        VillageHud hud;
        InputAction use;
        InputAction empty;
        InputAction drop;
        InputAction rows;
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
        /// <summary>Tidy rows: tilling snaps to the grid of the plots nearby, so new soil lines up with the old and
        /// plots side by side join into one bed. Kept for next time.</summary>
        public bool SnapRows { get; private set; } = true;
        public void SetSnapRows(bool on, bool save = true)
        {
            SnapRows = on;
            if (save) { PlayerPrefs.SetInt("CozyQuest.SnapRows", on ? 1 : 0); PlayerPrefs.Save(); }
            Changed?.Invoke();
        }
        public void ToggleRows()
        {
            SetSnapRows(!SnapRows);
            Say(SnapRows ? "Tidy rows on: new soil lines up with the plots beside it." : "Tidy rows off: till anywhere.");
            VillageSounds.Play(Sfx.Equip, .45f, SnapRows ? 1.25f : 1.05f);
        }
        /// <summary>The tool that belongs in the hand for the selected slot; seeds and an empty slot leave it empty.</summary>
        public ToolKind? Held { get { ToolStack stack = StackAt(SelectedSlot); return stack != null && stack.kind != ToolKind.Seeds ? stack.kind : (ToolKind?)null; } }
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
        /// <summary>Shows a short message on the tool line.</summary>
        public void Say(string message) { Message = message; messageUntil = Time.time + 3f; }

        /// <summary>Takes a tool or the seed pouch back from the ground: seeds join the seeds already carried, anything
        /// else goes in the first free quick slot, then the first free backpack slot.</summary>
        public bool Receive(ToolStack stack) => Receive(stack, out _);
        /// <summary>The same; <paramref name="onBody"/> says whether it went to a quick slot (so it rides on the body)
        /// rather than into the backpack.</summary>
        public bool Receive(ToolStack stack, out bool onBody)
        {
            onBody = false;
            if (stack == null) return false;
            EnsureQuickSlots(); EnsureBackpackSlots();
            if (stack.kind == ToolKind.Seeds)
                foreach (ToolStack item in items) if (item != null && item.kind == ToolKind.Seeds) { item.amount += stack.amount; onBody = true; Changed?.Invoke(); return true; }
            for (int i = 0; i < items.Length; i++) if (items[i] == null) { items[i] = stack; onBody = true; Changed?.Invoke(); return true; }
            for (int i = 0; i < BackpackSlots; i++) if (backpackItems[i] == null) { backpackItems[i] = stack; Changed?.Invoke(); return true; }
            return false;
        }
        /// <summary>Where a tool rides on the body and the point on it a hand takes; for seeds, the pouch at the hip.</summary>
        public Transform StashFor(ToolKind kind, out Vector3 grab)
        {
            grab = kind == ToolKind.Seeds ? PouchGrab : Grab(kind);
            return kind == ToolKind.Seeds ? (seedHolster ? seedHolster.transform : null) : Stash(kind);
        }
        /// <summary>Drops what is in hand in front of the wanderer (the key set for Drop, G at first).</summary>
        public bool DropSelected()
        {
            if (StackAt(SelectedSlot) == null) { Say("Nothing in hand to drop."); return false; }
            return DropQuick(SelectedSlot);
        }
        /// <summary>Drops a quick slot's tool or seeds on the ground.</summary>
        public bool DropQuick(int slot)
        {
            ToolStack stack = StackAt(slot);
            if (stack == null || !GroundItems.Active) return false;
            items[slot] = null;
            if (slot == SelectedSlot) SelectedSlot = -1;
            SyncHand();
            Changed?.Invoke();
            GroundItems.Active.DropTool(stack, player);
            Say("Dropped the " + (stack.kind == ToolKind.Seeds ? "seeds" : stack.kind.ToString().ToLowerInvariant()) + ". {Use} picks it up again.");
            VillageSounds.Play(Sfx.BagRustle, .5f, .9f);
            return true;
        }
        /// <summary>Drops a tool kept in the backpack on the ground.</summary>
        public bool DropStored(int slot)
        {
            ToolStack stack = BackpackAt(slot);
            if (stack == null || !GroundItems.Active) return false;
            backpackItems[slot] = null;
            Changed?.Invoke();
            GroundItems.Active.DropTool(stack, player);
            Say("Dropped the " + stack.kind.ToString().ToLowerInvariant() + ". {Use} picks it up again.");
            VillageSounds.Play(Sfx.BagRustle, .5f, .9f);
            return true;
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
            SyncHand();
            Changed?.Invoke();
            return true;
        }
        /// <summary>Empties the hands. With <paramref name="animate"/> the tool is put back where it rides on the body.</summary>
        public void Stow(bool animate = false)
        {
            if (SelectedSlot < 0) return;
            if (player) player.FinishSwitch();
            ToolKind? from = player ? player.InHand : null;
            SelectedSlot = -1;
            if (animate) Animate(from, null); else SyncHand();
            Changed?.Invoke();
        }
        // A number key takes that slot's tool out, putting away the one in hand; the same key again empties the hands.
        public void PressSlot(int slot)
        {
            if (slot == SelectedSlot)
            {
                if (Held.HasValue) VillageSounds.Play(Sfx.Equip, .55f, .9f);
                Stow(true);
                return;
            }
            if (player) { player.FinishSwitch(); player.FinishPickup(); }
            ToolKind? from = player ? player.InHand : null;
            if (!SelectSlot(slot)) return;
            Animate(from, Held);
            VillageSounds.Play(Selected == ToolKind.Seeds ? Sfx.BagRustle : Sfx.Equip, .8f);
        }
        void Animate(ToolKind? from, ToolKind? to)
        {
            if (!player) return;
            // Seeds are not held; the hand dips into the pouch at the hip instead.
            bool pouch = !to.HasValue && SelectedSlot >= 0 && Selected == ToolKind.Seeds && seedHolster;
            Transform toAt = pouch ? seedHolster.transform : Stash(to);
            player.SwitchTool(from, Stash(from), Grab(from), to, toAt, pouch ? PouchGrab : Grab(to));
        }
        Transform Stash(ToolKind? kind) => kind == ToolKind.Hoe && hoeHolster ? hoeHolster.transform : kind == ToolKind.Axe && axeHolster ? axeHolster.transform : null;
        static Vector3 Grab(ToolKind? kind) => kind == ToolKind.Axe ? AxeGrab : HoeGrab;
        // Shows the selected tool in the hand at once, cutting short any change in progress. Only a key press plays
        // the change; the bag, the wardrobe and the game itself select straight away.
        void SyncHand()
        {
            if (!player) return;
            player.FinishSwitch();
            player.SetInHand(Held);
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
            SyncHand();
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
                    SyncHand();
                    return;
                }
            SelectedSlot = -1;
            Selected = ToolKind.Hoe;
            SyncHand();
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
            use = VillageKeys.Button("Use tool", Control.Tool);
            use.performed += OnUse;
            drop = VillageKeys.Button("Drop", Control.Drop);
            drop.performed += _ => { if (!player.InputLocked && !VillageKeys.Listening) DropSelected(); };
            select = new InputAction[items.Length];
            for (int i = 0; i < items.Length; i++)
            {
                int slot = i;
                string key = i == 9 ? "0" : (i + 1).ToString();
                select[i] = new InputAction("Select tool slot " + (i + 1), InputActionType.Button, "<Keyboard>/" + key);
                select[i].performed += _ => { if (!VillageKeys.Listening) PressSlot(slot); };
            }
            SnapRows = PlayerPrefs.GetInt("CozyQuest.SnapRows", 1) == 1;
            rows = VillageKeys.Button("Tidy rows", Control.Rows);
            rows.performed += _ => { if (!player.InputLocked && !VillageKeys.Listening) ToggleRows(); };
            empty = VillageKeys.Button("Empty hands", Control.EmptyHands);
            empty.performed += _ =>
            {
                if (VillageKeys.Listening) return;
                if (Held.HasValue) VillageSounds.Play(Sfx.Equip, .55f, .9f);
                Stow(true);
            };
        }
        void OnEnable() { use.Enable(); empty.Enable(); drop.Enable(); rows.Enable(); foreach (var action in select) action.Enable(); }
        void OnDisable() { use.Disable(); empty.Disable(); drop.Disable(); rows.Disable(); foreach (var action in select) action.Disable(); if (marker) marker.gameObject.SetActive(false); }
        void OnDestroy() { use.Dispose(); empty.Dispose(); drop.Dispose(); rows.Dispose(); foreach (var action in select) action.Dispose(); }
        void OnUse(InputAction.CallbackContext _) { if (!player.InputLocked && !VillageKeys.Listening) UseSelected(); }
        Vector3 Aim()
        {
            Vector3 facing = player.model ? Vector3.ProjectOnPlane(player.model.forward, Vector3.up).normalized : transform.forward;
            Vector3 at = transform.position + facing * 1.35f;
            at.y = field && field.meadow ? field.meadow.bounds.max.y : 0f;
            // With the hoe and tidy rows on, the square jumps onto the grid of the plots nearby.
            ToolStack held = StackAt(SelectedSlot);
            if (SnapRows && field && held != null && held.kind == ToolKind.Hoe) at = field.Snap(at, transform.position, facing);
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
            // Using a tool mid-change finishes the change first; bent down picking something up, the tool waits.
            if (player.PickingUp) return false;
            if (player.Switching) { player.FinishSwitch(); SyncHand(); }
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
                else { success = plot.Sow(); Give(ToolKind.Seeds, -1); Message = "Turnips planted. {Use} to harvest when ripe."; }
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
            ToolKind? hand = player ? player.InHand : Held;
            if (hoeHead) hoeHead.SetActive(hand == ToolKind.Hoe);
            if (axeHead) axeHead.SetActive(hand == ToolKind.Axe);
            if (!tool || !hand.HasValue) return;
            // The grip point slides along the handle while a tool is drawn or put away, and a tool that rides smaller on
            // the body grows back to full size.
            float scale = player ? player.ToolScale : 1f;
            tool.localScale = Vector3.one * scale;
            tool.SetLocalPositionAndRotation(toolAnchor - (player ? player.GripOnTool : VillageWalkAnimation.ToolGripPoint) * scale, Quaternion.identity);
        }
        void LateUpdate()
        {
            TargetPoint = Aim();
            Swing = Mathf.MoveTowards(Swing, 0f, Time.deltaTime / VillageWalkAnimation.ToolTime);
            ToolStack selected = StackAt(SelectedSlot);
            // What shows in the hand follows the hand, which may be part-way through changing tools.
            if (!player.Switching && player.InHand != Held) player.SetInHand(Held);
            ToolKind? hand = player.InHand;
            bool holding = hand.HasValue;
            player.Carrying = holding;
            if (holding) player.CarriedTool = hand.Value;
            if (tool) tool.gameObject.SetActive(holding);
            // Tools in the quick bar but not in hand ride on the body: long ones across the back, short ones at the belt.
            // A tool being carried up from the ground appears where it rides only once the hand has put it there.
            ToolKind? arriving = player.PickupKind;
            if (hoeHolster) hoeHolster.SetActive(InQuickSlots(ToolKind.Hoe) && hand != ToolKind.Hoe && arriving != ToolKind.Hoe);
            if (axeHolster) axeHolster.SetActive(InQuickSlots(ToolKind.Axe) && hand != ToolKind.Axe && arriving != ToolKind.Axe);
            if (seedHolster) seedHolster.SetActive(InQuickSlots(ToolKind.Seeds));
            PoseTool();
            if (selected == null)
            {
                if (marker) marker.gameObject.SetActive(false);
                if (hud && hud.tools) hud.tools.text = Time.time < messageUntil ? VillageKeys.Say(Message) : "Empty hands   ·   1–0 take out a tool";
                return;
            }
            string hint = ""; bool valid = false;
            if (field && selected.kind == ToolKind.Hoe)
            {
                valid = field.CanTill(player, TargetPoint, out hint);
                hint += SnapRows ? "   ·   rows on ({Rows})" : "   ·   rows off ({Rows})";
            }
            else if (selected.kind == ToolKind.Seeds)
            {
                var plot = field ? field.PlotAt(TargetPoint) : null;
                valid = plot && !plot.Sown && selected.amount > 0 && MeadowFarming.ClearReach(player, TargetPoint, null);
                hint = valid ? "{Tool} · Plant turnips" : "Face bare tilled soil. {Use} harvests ripe crops.";
            }
            else { var tree = FindTree(); valid = tree && !tree.IsStump; hint = valid ? "{Tool} · Chop tree" : "Face a nearby tree."; }
            if (marker)
            {
                marker.gameObject.SetActive(selected.kind != ToolKind.Axe);
                marker.transform.position = TargetPoint + Vector3.up * .10f;
                marker.sharedMaterial = valid ? readyMaterial : blockedMaterial;
            }
            if (hud && hud.tools) hud.tools.text = VillageKeys.Say("<b>" + ToolName(selected) + "</b>   " + (Time.time < messageUntil ? Message : hint));
        }
        static string ToolName(ToolStack stack) => stack.kind == ToolKind.Seeds ? "Seeds ×" + stack.amount : stack.kind.ToString();
    }
}
