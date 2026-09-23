using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace CozyQuest
{
    public enum InventorySection { Equipment, Backpack }

    // One local, session-only backpack for the playable prototype. The upper grid is the bag; the
    // lower quick slots are what the wanderer can actually hold and use in the world.
    public sealed class InventoryWindow : MonoBehaviour
    {
        const int BackpackSlotCount = 12;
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
        public Button[] equipmentSlots;
        public Button[] backpackSlots;
        public Text[] equipmentLabels;
        public Text[] backpackLabels;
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
            toggle = new InputAction("Inventory", InputActionType.Button);
            toggle.AddBinding("<Keyboard>/tab");
            toggle.AddBinding("<Keyboard>/i");
            toggle.performed += _ => SetOpen(!IsOpen);
            close = new InputAction("Close inventory", InputActionType.Button, "<Keyboard>/escape");
            close.performed += _ => SetOpen(false);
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
        void OnDestroy() { toggle?.Dispose(); close?.Dispose(); }

        public void SetOpen(bool open)
        {
            IsOpen = open;
            movingSlot = -1;
            ClearDrag();
            pressedSlot = -1;
            if (panel) panel.gameObject.SetActive(open);
            player?.SetInputLocked(open);
            Cursor.visible = open;
            Cursor.lockState = CursorLockMode.None;
            Refresh();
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
            ghostRect.sizeDelta = new Vector2(84f, 70f);
            ghostRect.position = screenPosition;
            var ghostGroup = dragGhost.GetComponent<CanvasGroup>(); if (!ghostGroup) ghostGroup = dragGhost.AddComponent<CanvasGroup>();
            ghostGroup.alpha = .92f; ghostGroup.blocksRaycasts = false; ghostGroup.interactable = false;
            dragGhost.transform.SetAsLastSibling();
            return true;
        }
        public void MoveDrag(Vector2 screenPosition)
        {
            if (dragGhost) dragGhost.GetComponent<RectTransform>().position = screenPosition;
            if (SlotAt(screenPosition, out InventorySection section, out int slot)) SetHover(ButtonAt(section, slot));
            else SetHover(null);
        }
        public bool Drop(InventorySection section, int slot)
        {
            if (dragSlot < 0 || !HasSlot(section, slot)) return false;
            movingSection = dragSection;
            movingSlot = dragSlot;
            bool moved = FinishMove(section, slot);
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
                else EndDrag();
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
                : backpackSlots != null && slot < backpackSlots.Length);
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
            if (hoveredSlot)
            {
                Image image = hoveredSlot.GetComponent<Image>();
                if (image) image.color = new Color(.16f, .30f, .28f, .96f);
            }
            hoveredSlot = slot;
            if (hoveredSlot)
            {
                Image image = hoveredSlot.GetComponent<Image>();
                if (image) image.color = new Color(.72f, .54f, .22f, .98f);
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
            if (summary && bag) summary.text = "SATCHEL  " + bag.Total + " / " + bag.capacity;
            for (int i = 0; equipmentSlots != null && i < equipmentSlots.Length; i++)
            {
                ToolStack stack = toolbelt ? toolbelt.StackAt(i) : null;
                string shortcut = i == 9 ? "0" : (i + 1).ToString();
                string name = stack == null ? shortcut : shortcut + "  " + ToolLabel(stack);
                Show(equipmentSlots[i], equipmentLabels, i, name, stack == null ? null : stack.kind.ToString(),
                    toolbelt && toolbelt.SelectedSlot == i, movingSlot == i && movingSection == InventorySection.Equipment);
            }
            for (int i = 0; backpackSlots != null && i < backpackSlots.Length; i++)
            {
                BackpackEntry entry = backpackView[i];
                string name = entry.IsTool ? ToolLabel(entry.tool) : entry.IsMaterial ? entry.material + "  x" + bag.Count(entry.material) : "";
                string icon = entry.IsTool ? entry.tool.kind.ToString() : entry.IsMaterial ? MaterialIcon(entry.material) : null;
                Show(backpackSlots[i], backpackLabels, i, name, icon, false, movingSlot == i && movingSection == InventorySection.Backpack);
            }
        }

        void BuildBackpackView()
        {
            for (int i = 0; i < backpackView.Length; i++) backpackView[i] = default;
            IReadOnlyList<string> kinds = bag ? bag.Kinds : null;
            int material = 0;
            for (int slot = 0; slot < backpackView.Length; slot++)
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
        static string ToolLabel(ToolStack stack)
        {
            if (stack.kind == ToolKind.Seeds) return "SEEDS  x" + stack.amount;
            return stack.kind.ToString().ToUpperInvariant();
        }
        static string MaterialIcon(string material)
        {
            string lower = material.ToLowerInvariant();
            if (lower.Contains("turnip")) return "Turnip";
            if (lower.Contains("wood") || lower.Contains("log")) return "Wood";
            return "Item";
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
        static void Show(Button button, Text[] labels, int index, string value, string icon, bool equipped, bool moving)
        {
            if (labels != null && index < labels.Length && labels[index]) labels[index].text = value;
            if (!button) return;
            Image image = button.GetComponent<Image>();
            if (image) image.color = moving ? new Color(.75f, .53f, .22f, .98f)
                : equipped ? new Color(.28f, .55f, .48f, .98f) : new Color(.16f, .30f, .28f, .96f);
            Transform root = button.transform.Find("Icon");
            if (!root) return;
            root.gameObject.SetActive(!string.IsNullOrEmpty(icon));
            foreach (Transform variant in root) variant.gameObject.SetActive(variant.name == icon);
        }
    }
}
