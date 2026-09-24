using System;
using System.Collections.Generic;
using UnityEngine;

namespace CozyQuest
{
    /// <summary>Every item's picture, rendered from its own model: the tools, wood, fibre, and each crop. A slot shows
    /// one picture, plus a small badge for what a seed pouch will grow.</summary>
    [CreateAssetMenu(menuName = "CozyQuest/Item icons")]
    public sealed class ItemIcons : ScriptableObject
    {
        public string[] names = Array.Empty<string>();
        public Sprite[] sprites = Array.Empty<Sprite>();
        public CropCatalog crops;
        Dictionary<string, Sprite> lookup;

        public Sprite For(string name)
        {
            if (lookup == null || lookup.Count != names.Length)
            {
                lookup = new Dictionary<string, Sprite>(StringComparer.OrdinalIgnoreCase);
                for (int i = 0; i < names.Length && i < sprites.Length; i++) lookup[names[i]] = sprites[i];
            }
            return !string.IsNullOrEmpty(name) && lookup.TryGetValue(name, out Sprite sprite) ? sprite : null;
        }
        /// <summary>A tool in a slot; seeds show their pouch.</summary>
        public Sprite Tool(ToolStack stack) => stack == null ? null : For(stack.kind.ToString());
        /// <summary>The crop a seed pouch will grow, for the badge on its corner.</summary>
        public Sprite Badge(ToolStack stack) => stack != null && stack.kind == ToolKind.Seeds && crops ? crops.Find(stack.crop)?.icon : null;
        /// <summary>Something in the bag, by its name: a crop, wood, fibre, or a plain sack for anything else.</summary>
        public Sprite Material(string item)
        {
            CropType crop = crops ? crops.ByTitle(item) : null;
            if (crop != null && crop.icon) return crop.icon;
            string lower = (item ?? "").ToLowerInvariant();
            if (lower.Contains("turnip")) return For("Turnip");
            if (lower.Contains("cabbage")) return For("Cabbage");
            if (lower.Contains("beet")) return For("Beet");
            if (lower.Contains("wood") || lower.Contains("log")) return For("Wood");
            if (lower.Contains("fibre") || lower.Contains("fiber")) return For("Fibre");
            return For("Item");
        }
        /// <summary>Shows a stack or a bag item on a slot's icon: its picture, and the badge when it is seeds.</summary>
        public static void Show(Transform icon, Sprite picture, Sprite badge)
        {
            if (!icon) return;
            icon.gameObject.SetActive(picture);
            var image = icon.Find("Picture")?.GetComponent<UnityEngine.UI.Image>();
            if (image && image.sprite != picture) image.sprite = picture;
            var corner = icon.Find("Badge");
            if (!corner) return;
            corner.gameObject.SetActive(badge);
            var badgeImage = corner.GetComponent<UnityEngine.UI.Image>();
            if (badgeImage && badgeImage.sprite != badge) badgeImage.sprite = badge;
        }
    }
}
