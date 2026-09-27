using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace CozyQuest
{
    public enum InventorySection { Equipment, Backpack }

    // One local, session-only backpack for the playable prototype. The upper grid is the bag; the
    // lower quick slots are what the wanderer can actually hold and use in the world.
    public sealed class InventoryWindow : MonoBehaviour, IVillageWindow
    {
        const int BackpackSlotCount = PlayerToolbelt.MaxBackpack;
        struct BackpackEntry
        {
            public ToolStack tool;
            public string material;
            public int materialIndex;
            public bool IsTool => tool != null;
            public bool IsMaterial => !string.IsNullOrEmpty(material);
        }

        public RectTransform panel;
        public VillagePlayer player;
        public PlayerBag bag;
        public PlayerToolbelt toolbelt;
        public Text summary;
        public Text detail;
        public Button[] equipmentSlots;
        public Button[] backpackSlots;
        public Text[] equipmentLabels;
        public Text[] backpackLabels;
        [Header("Look")]
        public Text bagTitle;
        public Sprite slotSprite, slotSelected, slotTarget, slotLocked;
        [Tooltip("Every item's picture, and the crop badge on a seed pouch.")] public ItemIcons icons;
        [Header("Tabs")]
        [Tooltip("BAG and CRAFT, at the top of the window.")] public RectTransform bagTab, craftTab;
        [Tooltip("Everything of the bag itself: the backpack grid, the hands row and their labels.")] public RectTransform bagPage;
        public CraftPanel craft;
        public Sprite tabSprite, tabActive;
        public bool Crafting { get; private set; }
        /// <summary>Backpack slots the worn bag opens; the rest of the grid shows as locked.</summary>
        public int OpenSlots => toolbelt ? toolbelt.BackpackSlots : Wardrobe.DefaultSlots;
        public bool IsOpen { get; private set; }

        readonly BackpackEntry[] backpackView = new BackpackEntry[BackpackSlotCount];
        InputAction toggle;
        InputAction close;
        InventorySection movingSection;
        int movingSlot = -1;
        bool buttonsWired;
        GameObject dragGhost;
        Button hoveredSlot;
        InventorySection dragSection;
        int dragSlot = -1;
        InventorySection pressedSection;
        int pressedSlot = -1;
        Vector2 pressPosition;

        void Awake()
        {
            FindReferences();
            toggle = VillageKeys.Button("Inventory", Control.Bag, "<Keyboard>/i");
            toggle.performed += _ => { if (!VillageKeys.Listening) SetOpen(!IsOpen); };
            close = new InputAction("Close inventory", InputActionType.Button, "<Keyboard>/escape");
            close.performed += _ => { if (!VillageKeys.Listening) SetOpen(false); };
            VillageWindows.Register(this);
            if (panel) panel.gameObject.SetActive(false);
        }
        void Start()
        {
            FindReferences();
            if (bag) { bag.Changed -= Refresh; bag.Changed += Refresh; }
            if (toolbelt) { toolbelt.Changed -= Refresh; toolbelt.Changed += Refresh; }
            Refresh();
        }
        void Update()
        {
            HandlePointer();
        }
        void OnEnable()
        {
            toggle?.Enable(); close?.Enable();
            if (bag) bag.Changed += Refresh;
            if (toolbelt) toolbelt.Changed += Refresh;
        }
        void OnDisable()
        {
            toggle?.Disable(); close?.Disable();
            if (bag) bag.Changed -= Refresh;
            if (toolbelt) toolbelt.Changed -= Refresh;
        }
        void OnDestroy() { toggle?.Dispose(); close?.Dispose(); VillageWindows.Unregister(this); }

        public void SetOpen(bool open)
        {
            // One window at a time: opening the bag puts any other away.
            if (open) VillageWindows.Opening(this);
            if (open != IsOpen) VillageSounds.Play(open ? Sfx.BagOpen : Sfx.BagRustle, open ? 1f : .8f);
            // Closing a bag that was never open leaves the controls to whichever window holds them.
            bool wasOpen = IsOpen;
            IsOpen = open;
            movingSlot = -1;
            ClearDrag();
            pressedSlot = -1;
            if (panel) panel.gameObject.SetActive(open);
            if (open || wasOpen) player?.SetInputLocked(open);
            Cursor.visible = open;
            Cursor.lockState = CursorLockMode.None;
            ShowCraft(open && Crafting);
        }
        /// <summary>Shows the crafting page, or the bag itself.</summary>
        public void ShowCraft(bool crafting)
        {
            Crafting = crafting;
            ClearDrag(); movingSlot = -1; pressedSlot = -1;
            if (bagPage) bagPage.gameObject.SetActive(!crafting);
            if (craft && craft.page) craft.page.gameObject.SetActive(crafting);
            Paint(bagTab ? bagTab.GetComponent<Image>() : null, crafting ? tabSprite : tabActive, Color.white);
            Paint(craftTab ? craftTab.GetComponent<Image>() : null, crafting ? tabActive : tabSprite, Color.white);
            if (detail) Lang.Show(detail, "");
            Refresh();
            if (crafting && craft) craft.Refresh();
        }

        // First click picks an occupied slot up. The second click is the destination. A tool moved
        // from the quick slots into the backpack is no longer in the character's hand.
        public void Click(InventorySection section, int slot)
        {
            if (dragSlot >= 0) return;
            if (!HasSlot(section, slot)) return;
            if (movingSlot < 0)
            {
                if (!Occupied(section, slot)) return;
                // Furniture stays in the upper backpack, rather than pretending it can be held like an axe. A click
                // selects one for placement; the stack is only reduced after it is set down on valid ground.
                if (section == InventorySection.Backpack)
                {
                    BuildBackpackView();
                    BackpackEntry entry = backpackView[slot];
                    if (entry.IsMaterial && Items.IsFurniture(entry.material, out _) && FurniturePlacement.Ensure(player)?.Select(entry.material) == true)
                    {
                        SetOpen(false);
                        return;
                    }
                    // Something to eat or drink is eaten with a click (drag it to move it).
                    if (entry.IsMaterial && Goods.Edible(entry.material, out _) && Homestead.Eat(player, entry.material)) { Refresh(); return; }
                }
                movingSection = section;
                movingSlot = slot;
                if (section == InventorySection.Equipment) toolbelt?.SelectSlot(slot);
                Refresh();
                return;
            }

            FinishMove(section, slot);
            movingSlot = -1;
            Refresh();
        }

        /// <summary>The backpack slot a thing in the bag shows in, or -1 (for the checks).</summary>
        public int SlotOf(string material)
        {
            BuildBackpackView();
            for (int i = 0; i < backpackView.Length; i++) if (backpackView[i].material == material) return i;
            return -1;
        }
        /// <summary>What the detail line says about a backpack slot (for the checks).</summary>
        public string DescribeSlot(int slot) { BuildBackpackView(); return Describe(InventorySection.Backpack, slot); }
        /// <summary>A right-click on a slot: eats or drinks what is there, a crop raw as well as a meal.</summary>
        public bool Eat(InventorySection section, int slot)
        {
            if (section != InventorySection.Backpack || dragSlot >= 0 || movingSlot >= 0 || !HasSlot(section, slot) || !Occupied(section, slot)) return false;
            BuildBackpackView();
            BackpackEntry entry = backpackView[slot];
            if (!entry.IsMaterial || !Goods.Nourishes(entry.material, out _) || !Homestead.Eat(player, entry.material)) return false;
            Refresh();
            return true;
        }
        public bool MoveEquipment(int first, int second) => toolbelt && toolbelt.SwapSlots(first, second);
        public bool MoveBackpack(int first, int second) => bag && bag.SwapRows(first, second);
        public bool MoveEquipmentToBackpack(int equipmentSlot, int backpackSlot) => toolbelt && toolbelt.MoveEquipmentToBackpack(equipmentSlot, backpackSlot);
        public bool MoveBackpackToEquipment(int backpackSlot, int equipmentSlot) => toolbelt && toolbelt.MoveBackpackToEquipment(backpackSlot, equipmentSlot);
        public bool MoveBackpackTool(int first, int second) => toolbelt && toolbelt.MoveBackpackSlots(first, second);

        public bool BeginDrag(InventorySection section, int slot, Vector2 screenPosition)
        {
            if (!IsOpen || dragSlot >= 0 || !HasSlot(section, slot) || !Occupied(section, slot)) return false;
            Button source = ButtonAt(section, slot);
            if (!source) return false;
            Transform icon = source.transform.Find("Icon");
            if (!icon) return false;
            dragSection = section;
            dragSlot = slot;
            // Only the icon follows the pointer. A cloned slot made the whole dark rectangle look like
            // a second inventory cell was floating beneath the item.
            dragGhost = Instantiate(icon.gameObject, panel.parent);
            dragGhost.name = "Inventory item drag ghost";
            var ghostRect = dragGhost.GetComponent<RectTransform>();
            ghostRect.anchorMin = ghostRect.anchorMax = ghostRect.pivot = new Vector2(.5f, .5f);
            ghostRect.sizeDelta = icon.GetComponent<RectTransform>().sizeDelta;
            ghostRect.position = screenPosition;
            var ghostGroup = dragGhost.GetComponent<CanvasGroup>(); if (!ghostGroup) ghostGroup = dragGhost.AddComponent<CanvasGroup>();
            ghostGroup.alpha = .92f; ghostGroup.blocksRaycasts = false; ghostGroup.interactable = false;
            dragGhost.transform.SetAsLastSibling();
            return true;
        }
        public void MoveDrag(Vector2 screenPosition)
        {
            // Outside the window the item fades a little: letting go there drops it on the ground.
            bool outside = dragSlot >= 0 && Outside(screenPosition);
            if (dragGhost)
            {
                dragGhost.GetComponent<RectTransform>().position = screenPosition;
                var group = dragGhost.GetComponent<CanvasGroup>(); if (group) group.alpha = outside ? .6f : .92f;
            }
            if (outside && detail) Lang.Show(detail, Lang.T("bag.let_go"));
            if (SlotAt(screenPosition, out InventorySection section, out int slot) && HasSlot(section, slot)) SetHover(ButtonAt(section, slot));
            else SetHover(null);
        }
        public bool Drop(InventorySection section, int slot)
        {
            if (dragSlot < 0 || !HasSlot(section, slot)) return false;
            movingSection = dragSection;
            movingSlot = dragSlot;
            bool moved = FinishMove(section, slot);
            if (moved) VillageSounds.Play(Sfx.BagRustle, .6f, 1.1f);
            movingSlot = -1;
            ClearDrag();
            Refresh();
            return moved;
        }
        public void EndDrag()
        {
            ClearDrag();
            Refresh();
        }
        /// <summary>Ends a drag at a screen point: outside the window the item is dropped on the ground.</summary>
        public void EndDrag(Vector2 screenPosition)
        {
            if (dragSlot >= 0 && Outside(screenPosition)) DropOutside();
            else EndDrag();
        }
        bool Outside(Vector2 screenPosition) => panel && !RectTransformUtility.RectangleContainsScreenPoint(panel, screenPosition, null);
        /// <summary>Drops the item being dragged on the ground in front of the wanderer.</summary>
        public bool DropOutside()
        {
            if (dragSlot < 0) return false;
            bool dropped = Throw(dragSection, dragSlot);
            ClearDrag();
            Refresh();
            return dropped;
        }
        /// <summary>Drops a whole slot on the ground: a tool, the seeds, or every one of a crop or of wood.</summary>
        public bool Throw(InventorySection section, int slot)
        {
            if (!HasSlot(section, slot) || !player) return false;
            if (section == InventorySection.Equipment) return toolbelt && toolbelt.DropQuick(slot);
            BuildBackpackView();
            BackpackEntry entry = backpackView[slot];
            if (entry.IsTool) return toolbelt && toolbelt.DropStored(slot);
            if (!entry.IsMaterial || !bag || !GroundItems.Active) return false;
            int count = bag.Count(entry.material);
            if (!bag.Take(entry.material, count)) return false;
            GroundItems.Active.DropMaterial(entry.material, count, player);
            VillageSounds.Play(Sfx.BagRustle, .6f, .9f);
            return true;
        }

        // Unity's InputSystem UI module does not always receive Game-view mouse events in an editor
        // session. Reading the same Input System device here keeps click and drag behavior identical
        // in the editor and in a built game.
        void HandlePointer()
        {
            Mouse mouse = Mouse.current;
            if (!IsOpen || mouse == null)
            {
                pressedSlot = -1;
                return;
            }

            Vector2 position = mouse.position.ReadValue();
            if (mouse.leftButton.wasPressedThisFrame)
            {
                if (bagTab && RectTransformUtility.RectangleContainsScreenPoint(bagTab, position, null) && Crafting) { ShowCraft(false); VillageSounds.Play(Sfx.BagRustle, .4f, 1.2f); return; }
                if (craftTab && RectTransformUtility.RectangleContainsScreenPoint(craftTab, position, null) && !Crafting) { ShowCraft(true); VillageSounds.Play(Sfx.BagRustle, .4f, 1.2f); return; }
            }
            if (Crafting) { pressedSlot = -1; return; }
            if (detail) Lang.Show(detail, SlotAt(position, out InventorySection hovered, out int hoveredIndex) ? Describe(hovered, hoveredIndex) : "");
            if (mouse.leftButton.wasPressedThisFrame)
            {
                if (SlotAt(position, out InventorySection section, out int slot))
                {
                    pressedSection = section;
                    pressedSlot = slot;
                    pressPosition = position;
                }
                else pressedSlot = -1;
            }

            if (pressedSlot >= 0 && mouse.leftButton.isPressed)
            {
                if (dragSlot < 0 && (position - pressPosition).sqrMagnitude >= 100f)
                    BeginDrag(pressedSection, pressedSlot, position);
                if (dragSlot >= 0) MoveDrag(position);
            }

            if (!mouse.leftButton.wasReleasedThisFrame) return;
            if (dragSlot >= 0)
            {
                if (SlotAt(position, out InventorySection section, out int slot)) Drop(section, slot);
                else EndDrag(position);
            }
            else if (pressedSlot >= 0) Click(pressedSection, pressedSlot);
            pressedSlot = -1;
        }

        bool FinishMove(InventorySection destination, int destinationSlot)
        {
            if (movingSection == destination && movingSlot == destinationSlot) return false;
            if (movingSection == InventorySection.Equipment)
            {
                return destination == InventorySection.Equipment
                    ? toolbelt && toolbelt.SwapSlots(movingSlot, destinationSlot)
                    : toolbelt && toolbelt.MoveEquipmentToBackpack(movingSlot, destinationSlot);
            }

            BackpackEntry source = backpackView[movingSlot];
            if (source.IsTool)
            {
                return destination == InventorySection.Equipment
                    ? toolbelt && toolbelt.MoveBackpackToEquipment(movingSlot, destinationSlot)
                    : toolbelt && toolbelt.MoveBackpackSlots(movingSlot, destinationSlot);
            }
            else if (source.IsMaterial && destination == InventorySection.Backpack)
            {
                BackpackEntry target = backpackView[destinationSlot];
                return target.IsMaterial && bag && bag.SwapRows(source.materialIndex, target.materialIndex);
            }
            return false;
        }

        bool HasSlot(InventorySection section, int slot)
        {
            return slot >= 0 && (section == InventorySection.Equipment
                ? equipmentSlots != null && slot < equipmentSlots.Length
                : backpackSlots != null && slot < backpackSlots.Length && slot < OpenSlots);
        }
        bool Occupied(InventorySection section, int slot)
        {
            return section == InventorySection.Equipment ? toolbelt && toolbelt.StackAt(slot) != null
                : backpackView[slot].IsTool || backpackView[slot].IsMaterial;
        }
        Button ButtonAt(InventorySection section, int slot)
        {
            return section == InventorySection.Equipment ? equipmentSlots[slot] : backpackSlots[slot];
        }
        void SetHover(Button slot)
        {
            if (hoveredSlot == slot) return;
            if (hoveredSlot) Refresh();
            hoveredSlot = slot;
            if (hoveredSlot)
            {
                Image image = hoveredSlot.GetComponent<Image>();
                if (image) Paint(image, slotTarget, VillageHud.SlotTarget);
            }
        }
        bool SlotAt(Vector2 screenPosition, out InventorySection section, out int slot)
        {
            for (int i = 0; equipmentSlots != null && i < equipmentSlots.Length; i++)
                if (equipmentSlots[i] && RectTransformUtility.RectangleContainsScreenPoint(
                    equipmentSlots[i].GetComponent<RectTransform>(), screenPosition, null))
                {
                    section = InventorySection.Equipment; slot = i; return true;
                }
            for (int i = 0; backpackSlots != null && i < backpackSlots.Length; i++)
                if (backpackSlots[i] && RectTransformUtility.RectangleContainsScreenPoint(
                    backpackSlots[i].GetComponent<RectTransform>(), screenPosition, null))
                {
                    section = InventorySection.Backpack; slot = i; return true;
                }
            section = InventorySection.Equipment; slot = -1; return false;
        }
        void ClearDrag()
        {
            if (dragGhost) Destroy(dragGhost);
            dragGhost = null;
            SetHover(null);
            dragSlot = -1;
        }

        public void Refresh()
        {
            if (!panel || !panel.gameObject.activeInHierarchy) return;
            FindReferences();
            BuildBackpackView();
            var wardrobe = player ? player.GetComponent<Wardrobe>() : null;
            if (bagTitle) Lang.Show(bagTitle, (wardrobe && wardrobe.Bag != null ? Lang.T("wear." + wardrobe.Bag.id, wardrobe.Bag.title) : Lang.T("wear.satchel")).ToUpper());
            if (summary && bag) Lang.Show(summary, Lang.F("bag.summary", OpenSlots, bag.Total, bag.capacity));
            for (int i = 0; equipmentSlots != null && i < equipmentSlots.Length; i++)
            {
                ToolStack stack = toolbelt ? toolbelt.StackAt(i) : null;
                Show(equipmentSlots[i], equipmentLabels, i, Amount(stack), Picture(stack, null), Badge(stack),
                    toolbelt && toolbelt.SelectedSlot == i, movingSlot == i && movingSection == InventorySection.Equipment, false);
            }
            for (int i = 0; backpackSlots != null && i < backpackSlots.Length; i++)
            {
                BackpackEntry entry = backpackView[i];
                string name = entry.IsTool ? Amount(entry.tool) : entry.IsMaterial ? bag.Count(entry.material).ToString() : "";
                Show(backpackSlots[i], backpackLabels, i, name, Picture(entry.tool, entry.IsMaterial ? entry.material : null), Badge(entry.tool),
                    false, movingSlot == i && movingSection == InventorySection.Backpack, i >= OpenSlots);
            }
        }

        void BuildBackpackView()
        {
            for (int i = 0; i < backpackView.Length; i++) backpackView[i] = default;
            IReadOnlyList<string> kinds = bag ? bag.Kinds : null;
            int material = 0;
            for (int slot = 0; slot < Mathf.Min(OpenSlots, backpackView.Length); slot++)
            {
                ToolStack stowed = toolbelt ? toolbelt.BackpackAt(slot) : null;
                if (stowed != null) { backpackView[slot].tool = stowed; continue; }
                if (kinds != null && material < kinds.Count)
                {
                    backpackView[slot].material = kinds[material];
                    backpackView[slot].materialIndex = material;
                    material++;
                }
            }
        }
        static string Amount(ToolStack stack) => stack != null && (stack.kind == ToolKind.Seeds || stack.kind == ToolKind.WateringCan) ? stack.amount.ToString() : "";
        string ToolLabel(ToolStack stack) => !toolbelt ? stack.kind.ToString() : stack.kind == ToolKind.WateringCan
            ? toolbelt.ToolName(stack) + "  <color=#8A6A4A>" + Lang.T("bag.fill_at_well") + "</color>" : toolbelt.ToolName(stack);
        CropCatalog Crops => icons ? icons.crops : null;
        Sprite Picture(ToolStack stack, string material) => !icons ? null : stack != null ? icons.Tool(stack) : material != null ? icons.Material(material) : null;
        Sprite Badge(ToolStack stack) => icons ? icons.Badge(stack) : null;
        string Describe(InventorySection section, int slot)
        {
            if (section == InventorySection.Equipment)
            {
                ToolStack stack = toolbelt ? toolbelt.StackAt(slot) : null;
                return stack == null ? "" : ToolLabel(stack) + "   <color=#8A6A4A>" + Lang.F("bag.quick_hint", slot == 9 ? 0 : slot + 1) + "</color>";
            }
            if (slot >= OpenSlots) return Lang.T("bag.locked") + "   <color=#8A6A4A>" + Lang.T("bag.locked_hint") + "</color>";
            BackpackEntry entry = backpackView[slot];
            if (!entry.IsMaterial) return entry.IsTool ? ToolLabel(entry.tool) + "   <color=#8A6A4A>" + Lang.T("bag.tool_hint") + "</color>" : "";
            // Something to eat says what it gives: a meal or berries are eaten with a click, a crop with a right-click.
            bool meal = Goods.Edible(entry.material, out Good food), raw = !meal && Goods.Nourishes(entry.material, out _);
            string hint = meal ? "bag.food_hint" : raw ? "bag.raw_hint" : Items.IsFurniture(entry.material, out _) ? "bag.furniture_hint" : "bag.item_hint";
            string gives = meal || raw ? Goods.Nourishes(entry.material, out Nutrition eaten) ? PlayerVitals.Describe(eaten) : "" : "";
            if (food != null && food.hours > 0f) gives += (gives.Length > 0 ? "  ·  " : "") + Lang.F("bag.food_buff", PlayerBuffs.Name(food.buff), food.hours.ToString("0.#"));
            return Items.Label(entry.material, Crops) + "  ×" + bag.Count(entry.material) + "   <color=#8A6A4A>" + Lang.T(hint) + "</color>"
                + (gives.Length > 0 ? "   <color=#5E7A3A>" + gives + "</color>" : "");
        }

        void FindReferences()
        {
            if (!player)
            {
                VillageHud hud = GetComponent<VillageHud>();
                player = hud && hud.player ? hud.player.GetComponent<VillagePlayer>() : FindAnyObjectByType<VillagePlayer>();
            }
            if (player)
            {
                if (!bag) bag = player.Bag ? player.Bag : player.GetComponent<PlayerBag>();
                if (!toolbelt) toolbelt = player.GetComponent<PlayerToolbelt>();
            }
            if (!panel)
            {
                Transform node = transform.Find("Inventory panel");
                panel = node ? node.GetComponent<RectTransform>() : null;
            }
            if (!panel) return;
            if (Missing(equipmentSlots) || equipmentSlots.Length != PlayerToolbelt.QuickSlotCount)
                equipmentSlots = Buttons("Quick slot", PlayerToolbelt.QuickSlotCount);
            if (Missing(backpackSlots) || backpackSlots.Length != BackpackSlotCount)
                backpackSlots = Buttons("Backpack slot", BackpackSlotCount);
            if (equipmentLabels == null || equipmentLabels.Length != equipmentSlots.Length) equipmentLabels = Labels(equipmentSlots);
            if (backpackLabels == null || backpackLabels.Length != backpackSlots.Length) backpackLabels = Labels(backpackSlots);
        }
        static bool Missing(Button[] slots)
        {
            if (slots == null || slots.Length == 0) return true;
            foreach (Button slot in slots) if (!slot) return true;
            return false;
        }
        Button[] Buttons(string prefix, int count)
        {
            var slots = new Button[count];
            for (int i = 0; i < count; i++)
            {
                Transform node = panel.Find(prefix + " " + (i + 1));
                slots[i] = node ? node.GetComponent<Button>() : null;
            }
            return slots;
        }
        static Text[] Labels(Button[] buttons)
        {
            var labels = new Text[buttons.Length];
            for (int i = 0; i < buttons.Length; i++) labels[i] = buttons[i] ? buttons[i].GetComponentInChildren<Text>(true) : null;
            return labels;
        }
        void WireButtons()
        {
            if (buttonsWired || equipmentSlots == null || backpackSlots == null) return;
            for (int i = 0; i < equipmentSlots.Length; i++)
            {
                int slot = i;
                if (equipmentSlots[i]) equipmentSlots[i].onClick.AddListener(() => Click(InventorySection.Equipment, slot));
            }
            for (int i = 0; i < backpackSlots.Length; i++)
            {
                int slot = i;
                if (backpackSlots[i]) backpackSlots[i].onClick.AddListener(() => Click(InventorySection.Backpack, slot));
            }
            buttonsWired = true;
        }
        void WireDragSlots()
        {
            WireDragSlots(equipmentSlots, InventorySection.Equipment);
            WireDragSlots(backpackSlots, InventorySection.Backpack);
        }
        void WireDragSlots(Button[] slots, InventorySection section)
        {
            if (slots == null) return;
            for (int i = 0; i < slots.Length; i++)
            {
                if (!slots[i]) continue;
                var drag = slots[i].GetComponent<InventoryDragSlot>();
                if (!drag) drag = slots[i].gameObject.AddComponent<InventoryDragSlot>();
                drag.inventory = this;
                drag.section = section;
                drag.slot = i;
            }
        }
        void Show(Button button, Text[] labels, int index, string value, Sprite picture, Sprite badge, bool equipped, bool moving, bool locked)
        {
            if (labels != null && index < labels.Length && labels[index]) labels[index].text = value;
            if (!button) return;
            Image image = button.GetComponent<Image>();
            if (image)
            {
                if (locked) Paint(image, slotLocked, VillageHud.SlotColor);
                else if (moving) Paint(image, slotTarget, VillageHud.SlotTarget);
                else if (equipped) Paint(image, slotSelected, VillageHud.SlotSelected);
                else Paint(image, slotSprite, VillageHud.SlotColor);
            }
            ItemIcons.Show(button.transform.Find("Icon"), locked ? null : picture, badge);
            Transform padlock = button.transform.Find("Locked");
            if (padlock) padlock.gameObject.SetActive(locked);
        }
        // Drawn slot sprites when the HUD has them; plain tints on an older scene that does not.
        static void Paint(Image image, Sprite sprite, Color fallback)
        {
            if (!image) return;
            if (sprite) { image.sprite = sprite; image.color = Color.white; }
            else image.color = fallback;
        }
    }
}
