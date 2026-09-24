using UnityEngine;
using UnityEngine.EventSystems;

namespace CozyQuest
{
    // Thin input adapter: inventory ownership and all move rules remain in InventoryWindow.
    public sealed class InventoryDragSlot : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler, IDropHandler
    {
        public InventoryWindow inventory;
        public InventorySection section;
        public int slot;
        bool dragging;

        public void OnBeginDrag(PointerEventData eventData)
        {
            dragging = inventory && inventory.BeginDrag(section, slot, eventData.position);
        }
        public void OnDrag(PointerEventData eventData)
        {
            if (dragging) inventory?.MoveDrag(eventData.position);
        }
        public void OnEndDrag(PointerEventData eventData)
        {
            if (dragging) inventory?.EndDrag(eventData.position);
            dragging = false;
        }
        public void OnDrop(PointerEventData eventData)
        {
            if (inventory && inventory.Drop(section, slot)) dragging = false;
        }
    }
}
