using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CozyQuest
{
    public enum ToolKind { Hoe, Axe, Seeds, Sickle }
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
        public ToolStack[] items = { new ToolStack { kind = ToolKind.Hoe }, new ToolStack { kind = ToolKind.Axe }, new ToolStack { kind = ToolKind.Seeds, amount = 24 }, new ToolStack { kind = ToolKind.Sickle } };
        // Stored tools are owned, but cannot be used until moved into a quick slot at the bottom of the bag UI.
        public ToolStack[] backpackItems = new ToolStack[MaxBackpack];
        [SerializeField] int backpackSchemaVersion;
        public MeadowFarming field;
        public Transform tool;
        public GameObject hoeHead;
        public GameObject axeHead;
        [Tooltip("The long shaft the hoe and the axe share; the sickle has its own short one.")] public GameObject handle;
        public GameObject sickleHead, sickleHandle;
        public Renderer marker;
        public Material readyMaterial;
        public Material blockedMaterial;
        [Header("Carried on the body while not in hand")]
        [Tooltip("A long tool, slung across the back.")] public GameObject hoeHolster;
        [Tooltip("A short tool, tucked in the belt at the hip.")] public GameObject axeHolster;
        [Tooltip("The seed pouch on its shoulder strap.")] public GameObject seedHolster;
        /// <summary>Where the hand takes each tool when fetching it from the body or putting it back, in the tool's own
        /// space: the hoe high on the handle behind the right shoulder, the axe just under its head at the belt.</summary>
        public static readonly Vector3 HoeGrab = new Vector3(0, .55f, 0), AxeGrab = new Vector3(0, .5f, 0), SickleGrab = new Vector3(0, .06f, 0);
        /// <summary>The sickle is too short for the back and would catch a swinging arm at the hip, so it is kept in the
        /// bag: taken out and put away through the top of whichever bag is worn.</summary>
        public const string FibreItem = "Fibre";
        Transform pocket;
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
        InputAction pattern;
        /// <summary>The hoe or the seeds are in hand: the tools the rows switch and the farming patterns apply to.</summary>
        public bool Farming { get { ToolStack stack = StackAt(SelectedSlot); return stack != null && (stack.kind == ToolKind.Hoe || stack.kind == ToolKind.Seeds || stack.kind == ToolKind.Sickle); } }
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
        /// <summary>Farming patterns: how many plots the hoe tills, or the seeds sow, at once — so many across and so
        /// many ahead of the wanderer.</summary>
        public static readonly Vector2Int[] Patterns =
        {
            new Vector2Int(1, 1), new Vector2Int(2, 1), new Vector2Int(1, 2), new Vector2Int(2, 2), new Vector2Int(4, 1), new Vector2Int(1, 4),
            new Vector2Int(4, 2), new Vector2Int(2, 4), new Vector2Int(6, 2), new Vector2Int(2, 6), new Vector2Int(4, 3), new Vector2Int(3, 4),
        };
        public int PatternIndex { get; private set; }
        public Vector2Int Pattern => Patterns[PatternIndex];
        /// <summary>The squares the current pattern covers, the first being the one right in front.</summary>
        public IReadOnlyList<Vector3> Block => block;
        readonly List<Vector3> block = new List<Vector3>();
        readonly List<Renderer> markers = new List<Renderer>();
        public void SetPattern(int index, bool save = true)
        {
            PatternIndex = (index % Patterns.Length + Patterns.Length) % Patterns.Length;
            if (save) { PlayerPrefs.SetInt("CozyQuest.Pattern", PatternIndex); PlayerPrefs.Save(); }
            Changed?.Invoke();
        }
        public void NextPattern()
        {
            SetPattern(PatternIndex + 1);
            Say(PatternName(Pattern) + ".");
            VillageSounds.Play(Sfx.BagRustle, .35f, 1.3f);
        }
        public static string PatternName(Vector2Int pattern)
        {
            int count = pattern.x * pattern.y;
            if (count == 1) return "One plot at a time";
            if (pattern.y == 1) return count + " plots side by side";
            if (pattern.x == 1) return count + " plots in a line ahead";
            return count + " plots: " + pattern.x + " across, " + pattern.y + " ahead";
        }
        // The pattern laid out from the square in front: rows run along whichever grid direction the wanderer faces
        // most, and a pattern wider than one is centred on that square (leaning right when it cannot be).
        void Lay(Vector3 anchor, Vector3 facing)
        {
            block.Clear();
            Vector3 ahead = Mathf.Abs(facing.x) > Mathf.Abs(facing.z) ? new Vector3(Mathf.Sign(facing.x), 0, 0) : new Vector3(0, 0, Mathf.Sign(facing.z));
            Vector3 right = Vector3.Cross(Vector3.up, ahead);
            Vector2Int size = Pattern;
            int left = (size.x - 1) / 2;
            for (int d = 0; d < size.y; d++)
                for (int w = 0; w < size.x; w++)
                    block.Add(anchor + (ahead * d + right * (w - left)) * MeadowFarming.TileSize);
            // The square right in front first, so it is the one that has to be within reach.
            int first = left;
            if (first > 0) { Vector3 swap = block[0]; block[0] = block[first]; block[first] = swap; }
        }
        Renderer Marker(int index)
        {
            while (markers.Count <= index)
            {
                if (markers.Count == 0) { markers.Add(marker); continue; }
                var copy = Instantiate(marker.gameObject, marker.transform.parent);
                copy.name = marker.name + " " + (markers.Count + 1);
                markers.Add(copy.GetComponent<Renderer>());
            }
            return markers[index];
        }
        void ShowMarkers(int count)
        {
            if (!marker) return;
            if (count > 0) Marker(count - 1);
            for (int i = 0; i < markers.Count; i++) if (markers[i]) markers[i].gameObject.SetActive(i < count);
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
        Transform Stash(ToolKind? kind) => kind == ToolKind.Hoe && hoeHolster ? hoeHolster.transform : kind == ToolKind.Axe && axeHolster ? axeHolster.transform
            : kind == ToolKind.Sickle ? Pocket() : null;
        static Vector3 Grab(ToolKind? kind) => kind == ToolKind.Axe ? AxeGrab : kind == ToolKind.Sickle ? SickleGrab : HoeGrab;
        // The top of the worn bag, as a place a tool can go: blade first, shrinking away as it goes in.
        Transform Pocket()
        {
            Transform satchel = null;
            if (player && player.model) foreach (Transform part in player.model.GetComponentsInChildren<Transform>(true)) if (part.name == "Satchel") { satchel = part; break; }
            if (!satchel) return null;
            if (!pocket)
            {
                pocket = new GameObject("Bag pocket").transform;
                pocket.SetParent(satchel.parent, false);
            }
            var filter = satchel.GetComponent<MeshFilter>();
            Bounds b = filter && filter.sharedMesh ? filter.sharedMesh.bounds : new Bounds(Vector3.zero, Vector3.one);
            Vector3 mouth = satchel.TransformPoint(new Vector3(b.center.x + b.extents.x * .4f, b.max.y, b.center.z));
            pocket.SetPositionAndRotation(mouth, satchel.parent.rotation * Quaternion.LookRotation(Vector3.forward, Vector3.down));
            pocket.localScale = Vector3.one * .2f;
            return pocket;
        }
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
            PatternIndex = Mathf.Clamp(PlayerPrefs.GetInt("CozyQuest.Pattern", 0), 0, Patterns.Length - 1);
            pattern = VillageKeys.Button("Next pattern", Control.Pattern);
            pattern.performed += _ => { if (!player.InputLocked && !VillageKeys.Listening && Farming) NextPattern(); };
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
        void OnEnable() { use.Enable(); empty.Enable(); drop.Enable(); rows.Enable(); pattern.Enable(); foreach (var action in select) action.Enable(); }
        void OnDisable() { use.Disable(); empty.Disable(); drop.Disable(); rows.Disable(); pattern.Disable(); foreach (var action in select) action.Disable(); ShowMarkers(0); }
        void OnDestroy() { use.Dispose(); empty.Dispose(); drop.Dispose(); rows.Dispose(); pattern.Dispose(); foreach (var action in select) action.Dispose(); }
        void OnUse(InputAction.CallbackContext _) { if (!player.InputLocked && !VillageKeys.Listening) UseSelected(); }
        Vector3 Aim()
        {
            Vector3 facing = player.model ? Vector3.ProjectOnPlane(player.model.forward, Vector3.up).normalized : transform.forward;
            Vector3 at = transform.position + facing * 1.35f;
            at.y = field && field.meadow ? field.meadow.bounds.max.y : 0f;
            // With the hoe or the seeds and tidy rows on, the square jumps onto the grid of the plots nearby.
            if (SnapRows && field && Farming) at = field.Snap(at, transform.position, facing);
            Lay(at, facing);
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
                success = field.TillBlock(player, block, out string result) > 0; Message = result;
            }
            else if (selected.kind == ToolKind.Seeds)
            {
                // Every bare plot the pattern covers is sown, one seed each, as far as the seeds go.
                int sown = 0; string refused = null;
                for (int i = 0; i < block.Count; i++)
                {
                    FarmPlot plot = field.PlotAt(block[i]);
                    if (!plot) { refused ??= "Till this meadow with a Hoe first."; continue; }
                    if (i == 0 && !MeadowFarming.ClearReach(player, block[i], null)) { refused ??= "Move closer to the soil with a clear view."; continue; }
                    if (plot.Sown) { refused ??= "This plot is already growing."; continue; }
                    if (selected.amount == 0) { refused = "No seeds left. Harvest a meadow crop to get one back."; break; }
                    if (plot.Sow()) { Give(ToolKind.Seeds, -1); sown++; }
                }
                success = sown > 0;
                Message = sown == 0 ? refused ?? "Face bare tilled soil." : sown == 1 ? "Turnips planted. {Use} to harvest when ripe." : sown + " plots of turnips planted. {Use} to harvest when ripe.";
            }
            else if (selected.kind == ToolKind.Sickle)
            {
                // The grass falls when the blade reaches it, not when the stroke begins.
                var squares = new List<Vector3>();
                string refused = null;
                for (int i = 0; i < block.Count; i++)
                    if (field.CanCut(player, block[i], out string reason, i == 0 ? MeadowFarming.Reach : MeadowFarming.BlockReach)) squares.Add(block[i]);
                    else refused ??= reason;
                success = squares.Count > 0;
                if (success) StartCoroutine(CutAtContact(squares));
                else Message = refused ?? "Face grass to cut.";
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
        System.Collections.IEnumerator CutAtContact(List<Vector3> squares)
        {
            yield return new WaitForSeconds(VillageWalkAnimation.ToolTime * VillageWalkAnimation.StrikeAt);
            int fibre = 0;
            foreach (Vector3 square in squares) fibre += field.Cut(square);
            int kept = fibre > 0 && player.Bag ? player.Bag.Add(FibreItem, fibre) : 0;
            Say(squares.Count == 1 ? "Grass cut: " + kept + " fibre. The hoe can till it now." : squares.Count + " squares cut: " + kept + " fibre. The hoe can till them now.");
            if (kept < fibre) Say("Grass cut, but your bag is full: " + (fibre - kept) + " fibre left behind.");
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
            if (handle) handle.SetActive(hand != ToolKind.Sickle);
            if (sickleHead) sickleHead.SetActive(hand == ToolKind.Sickle);
            if (sickleHandle) sickleHandle.SetActive(hand == ToolKind.Sickle);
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
                ShowMarkers(0);
                if (hud && hud.tools) hud.tools.text = Time.time < messageUntil ? VillageKeys.Say(Message) : "Empty hands   ·   1–0 take out a tool";
                return;
            }
            string hint = "";
            if (field && Farming)
            {
                // One outline per square of the pattern: cream where it can be done, terracotta where it cannot.
                bool hoe = selected.kind == ToolKind.Hoe, sickle = selected.kind == ToolKind.Sickle;
                int ready = 0; string first = null;
                ShowMarkers(block.Count);
                for (int i = 0; i < block.Count; i++)
                {
                    bool ok; string reason;
                    float reach = i == 0 ? MeadowFarming.Reach : MeadowFarming.BlockReach;
                    if (hoe) ok = field.CanTill(player, block[i], out reason, reach);
                    else if (sickle) ok = field.CanCut(player, block[i], out reason, reach);
                    else
                    {
                        var plot = field.PlotAt(block[i]);
                        ok = plot && !plot.Sown && selected.amount > ready && (i > 0 || MeadowFarming.ClearReach(player, block[i], null));
                        reason = "Face bare tilled soil. {Use} harvests ripe crops.";
                    }
                    if (ok) ready++; else first ??= reason;
                    Renderer outline = Marker(i);
                    outline.transform.position = block[i] + Vector3.up * .10f;
                    outline.sharedMaterial = ok ? readyMaterial : blockedMaterial;
                }
                string verb = hoe ? "Till" : sickle ? "Cut grass on" : "Plant";
                if (block.Count == 1) hint = ready > 0 ? (hoe ? "{Tool} · Till meadow" : sickle ? "{Tool} · Cut grass" : "{Tool} · Plant turnips") : first;
                else hint = ready == 0 ? first : "{Tool} · " + verb + " " + (ready == block.Count ? block.Count : ready + " of " + block.Count) + (sickle ? " squares" : " plots");
                hint += "   ·   " + Pattern.x + "×" + Pattern.y + " ({Pattern})   ·   rows " + (SnapRows ? "on" : "off") + " ({Rows})";
            }
            else
            {
                ShowMarkers(0);
                if (selected.kind == ToolKind.Axe) { var tree = FindTree(); hint = tree && !tree.IsStump ? "{Tool} · Chop tree" : "Face a nearby tree."; }
            }
            if (hud && hud.tools) hud.tools.text = VillageKeys.Say("<b>" + ToolName(selected) + "</b>   " + (Time.time < messageUntil ? Message : hint));
        }
        static string ToolName(ToolStack stack) => stack.kind == ToolKind.Seeds ? "Seeds ×" + stack.amount : stack.kind.ToString();
    }
}
