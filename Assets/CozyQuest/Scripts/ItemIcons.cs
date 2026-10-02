using System;
using System.Collections.Generic;
using UnityEngine;

namespace CozyQuest
{
    /// <summary>Every item's picture, rendered from its own model: the tools, wood, fibre, each crop, and every good the
    /// homestead makes (by its bag key, "goods.bread"). A slot shows one picture, plus a small badge for what a seed
    /// pouch will grow.</summary>
    [CreateAssetMenu(menuName = "CozyQuest/Item icons")]
    public sealed class ItemIcons : ScriptableObject
    {
        public string[] names = Array.Empty<string>();
        public Sprite[] sprites = Array.Empty<Sprite>();
        public CropCatalog crops;
        public FishCatalog fish;
        [Tooltip("The wild creatures, for bugs caught in the net.")] public CreatureCatalog creatures;
        [Tooltip("Every furnishing's own picture.")] public FurnitureCatalog furniture;
        // By position in the lists rather than the sprite itself, so a picture imported again is still found.
        Dictionary<string, int> lookup;

        public Sprite For(string name)
        {
            if (lookup == null || lookup.Count != names.Length)
            {
                lookup = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
                for (int i = 0; i < names.Length && i < sprites.Length; i++) lookup[names[i]] = i;
            }
            return !string.IsNullOrEmpty(name) && lookup.TryGetValue(name, out int index) && index < sprites.Length ? sprites[index] : null;
        }
        /// <summary>A tool in a slot; seeds show their pouch.</summary>
        public Sprite Tool(ToolStack stack) => stack == null ? null : stack.kind == ToolKind.Fertiliser ? For("Fertiliser" + stack.mix)
            : stack.kind == ToolKind.Weapon ? For(Weapons.Item(stack.crop)) ?? For("Weapon") : For(stack.kind.ToString());
        /// <summary>The crop a seed pouch will grow, for the badge on its corner.</summary>
        public Sprite Badge(ToolStack stack) => stack != null && stack.kind == ToolKind.Seeds && crops ? crops.Find(stack.crop)?.icon : null;
        /// <summary>Something in the bag, by its key: a crop, wood, fibre, or a plain sack for anything else.</summary>
        public Sprite Material(string key)
        {
            if (Items.IsCrop(key, out string id, out _) && crops)
            {
                CropType crop = crops.Find(id);
                if (crop != null && crop.icon) return crop.icon;
            }
            if (Items.IsFish(key, out string kind, out _) && fish)
            {
                FishType caught = fish.Find(kind);
                if (caught != null && caught.icon) return caught.icon;
            }
            if (Items.IsBait(key, out string bait) && fish)
            {
                BaitType type = fish.Bait(bait);
                if (type != null && type.icon) return type.icon;
            }
            if (Items.IsBug(key, out string bug) && creatures)
            {
                CreatureType type = creatures.Find(bug);
                if (type != null && type.icon) return type.icon;
            }
            if (Items.IsFurniture(key, out string piece) && furniture)
            {
                Sprite picture = furniture.Icon(piece);
                if (picture) return picture;
            }
            if (Weapons.Is(key, out _))
            {
                Sprite weapon = For(key);
                if (weapon) return weapon;
            }
            if (Goods.Is(key, out Good good))
            {
                Sprite made = For(key);
                if (made) return made;
            }
            if (key == Items.Wood) return For("Wood");
            if (key == Items.Fibre) return For("Fibre");
            if (key == Items.Stone) return For("Stone");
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
