using UnityEngine;

namespace CozyQuest
{
    /// <summary>A shop's counter (Shops): {Use} at it opens its window (ShopWindow) while it keeps its hours; out of them the
    /// prompt says when it opens.</summary>
    public sealed class VillageShop : MonoBehaviour, IInteractable
    {
        [Tooltip("Which shop (Shops.All): smith, general, bakery, inn, apothecary, carpenter, tackle, florist, tailor, grocer.")]
        public string shop = "general";
        public ShopWindow window;
        ShopType Type => Shops.Find(shop);
        public string Prompt
        {
            get
            {
                ShopType type = Type;
                if (type == null) return "";
                return Shops.Open(type) ? Lang.F("shop.prompt", type.Name) : Lang.F("shop.closed", type.Name, type.opens);
            }
        }
        public bool CanInteract(VillagePlayer player) => player && window && !window.IsOpen && Type != null;
        public void Interact(VillagePlayer player)
        {
            ShopType type = Type;
            if (type == null || !window) return;
            if (!Shops.Open(type)) { VillageSounds.Play(Sfx.Bump, .3f); return; }
            window.player = player;
            window.Open(type);
        }
    }
}
