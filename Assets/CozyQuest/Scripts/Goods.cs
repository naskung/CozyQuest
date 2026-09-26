using System;
using System.Collections.Generic;
using UnityEngine;

namespace CozyQuest
{
    /// <summary>What a made thing is: a material for building, something grown or gathered, a meal, or a drink.</summary>
    public enum GoodKind { Material, Produce, Food, Drink }
    /// <summary>The good turns a day can take: eating well, a night in a good bed, a wash, a lucky charm, sharp tools.</summary>
    public enum Buff { WellFed, Rested, Fresh, Lucky, Sharp }
    /// <summary>What a store keeps. Tool stores keep tools, seeds and fertiliser; the rest keep things in the bag.</summary>
    public enum Keeps { Anything, Materials, Food, Crops, Fishing, Seeds, Tools, Wood, Feed, Cloth, Herbs, Collectibles, Flowers }

    [Serializable]
    public sealed class Good
    {
        public string id;
        public GoodKind kind;
        public int price;
        public Buff buff;
        [Tooltip("Village hours the buff lasts when it is eaten or drunk; 0 for things that are not.")] public float hours;
        public bool Edible => hours > 0f;
    }

    /// <summary>Everything made at the homestead's stations, and gathered beyond the fields: planks and bricks, cloth and
    /// glass, eggs, honey and milk, bread, soups, jams and teas. Kept in the bag as "goods.{id}"; named `goods.{id}` in
    /// the language files. Also the price of anything in the bag, for the stalls and the delivery crate.</summary>
    public static class Goods
    {
        public const string Prefix = "goods.";
        static Good M(string id, int price) => new Good { id = id, kind = GoodKind.Material, price = price };
        static Good P(string id, int price, float hours = 0f) => new Good { id = id, kind = GoodKind.Produce, price = price, buff = Buff.WellFed, hours = hours };
        static Good F(string id, int price, float hours) => new Good { id = id, kind = GoodKind.Food, price = price, buff = Buff.WellFed, hours = hours };
        static Good D(string id, int price, Buff buff, float hours) => new Good { id = id, kind = GoodKind.Drink, price = price, buff = buff, hours = hours };
        static readonly Good[] all =
        {
            // Materials: sawn, cut, spun, woven, fired, smelted and blown.
            M("plank", 5), M("seasoned_plank", 9), M("cut_stone", 5), M("tile", 4), M("rope", 4), M("thread", 3), M("yarn", 4), M("cloth", 12),
            M("dye", 6), M("dyed_cloth", 20), M("clay", 2), M("sand", 1), M("brick", 4), M("clay_pot", 8), M("charcoal", 4), M("ore", 5),
            M("iron", 14), M("nails", 2), M("glass", 8), M("jar", 5), M("leather", 12), M("strap", 9), M("felt", 14), M("wool", 6),
            M("wax", 6), M("candle", 4), M("lamp_oil", 8), M("feather", 3), M("bowl", 14), M("carving", 32), M("pressed_flowers", 14),
            M("produce_crate", 96),
            // Grown, laid, gathered.
            P("egg", 5), P("honeycomb", 14, 1f), P("honey", 12, 1f), P("mushroom", 5), P("apple", 4, .5f), P("flour", 6), P("butter", 16),
            D("milk", 7, Buff.WellFed, .5f),
            // Meals: the longer they took, the longer they keep you going.
            F("bread", 14, 2f), F("cheese", 30, 1.5f), F("jam", 26, 1.5f), F("pickles", 20, 1.5f), F("preserves", 24, 2f), F("sauerkraut", 20, 1.5f),
            F("kimchi", 24, 1.5f), M("dried_herbs", 10), F("dried_fruit", 16, 1f), F("dried_mushrooms", 14, 1f), F("smoked_fish", 30, 2.5f),
            F("grilled_fish", 22, 2f), F("baked_potato", 12, 1.5f), F("popcorn", 8, .75f), F("roast_vegetables", 26, 2.5f), F("soup", 22, 3f),
            F("stew", 38, 4f), F("pie", 42, 4f), F("salad", 18, 2f), F("sushi", 34, 3f), F("sandwich", 30, 3f), F("omelette", 24, 2.5f),
            F("pancakes", 32, 3f), F("porridge", 14, 2.5f), F("fish_pie", 58, 5f), F("skewers", 20, 2f), F("feast", 150, 8f),
            // Drinks for luck and for a fresh start.
            D("tea", 12, Buff.Lucky, 3f), D("tonic", 24, Buff.Fresh, 4f),
        };
        static Dictionary<string, Good> lookup;
        public static IReadOnlyList<Good> All => all;
        public static string Item(string id) => Prefix + id;
        public static Good Find(string id)
        {
            if (lookup == null) { lookup = new Dictionary<string, Good>(); foreach (Good good in all) lookup[good.id] = good; }
            return id != null && lookup.TryGetValue(id, out Good found) ? found : null;
        }
        public static bool Is(string key, out Good good)
        {
            good = key != null && key.StartsWith(Prefix, StringComparison.Ordinal) ? Find(key.Substring(Prefix.Length)) : null;
            return good != null;
        }
        public static string Name(string id) => Lang.T(Prefix + id, id);
        /// <summary>Something that can be eaten or drunk from the bag.</summary>
        public static bool Edible(string key, out Good good) => Is(key, out good) && good.Edible;

        /// <summary>What a stall pays for one of this: goods by their table, crops by how long they took and how good
        /// they are, fish by how hard they fight, furniture for a little over half its materials.</summary>
        public static int Price(string key)
        {
            if (Is(key, out Good good)) return good.price;
            if (Items.IsFish(key, out string fish, out int fishStars))
            {
                FishType type = Items.Fish ? Items.Fish.Find(fish) : null;
                return Mathf.Max(3, Mathf.RoundToInt((6 + (type != null ? type.difficulty : 2) * 4) * (.7f + .15f * fishStars)));
            }
            if (Items.IsCrop(key, out string crop, out int stars))
            {
                CropType type = Items.Crops ? Items.Crops.Find(crop) : null;
                return Mathf.Max(1, Mathf.RoundToInt((2f + (type != null ? type.growDays : 2f) * 1.3f) * (.7f + .15f * stars)));
            }
            if (Items.IsBug(key, out _)) return 12;
            if (Items.IsBait(key, out _)) return 1;
            if (Items.IsFurniture(key, out string piece))
            {
                int total = 0;
                FurnitureDefinition definition = Furnishings.Find(piece);
                if (definition != null) foreach (Ingredient need in definition.needs) total += need.count * Price(need.ids[0]);
                return Mathf.Max(1, total * 6 / 10);
            }
            return key == Items.Wood || key == Items.Stone ? 2 : key == Items.Fibre ? 1 : 0;
        }

        /// <summary>Whether a store that keeps this takes something from the bag.</summary>
        public static bool Takes(Keeps keeps, string key)
        {
            if (string.IsNullOrEmpty(key)) return false;
            bool good = Is(key, out Good made), crop = Items.IsCrop(key, out string cropId, out _);
            switch (keeps)
            {
                case Keeps.Anything: return true;
                case Keeps.Materials: return key == Items.Wood || key == Items.Fibre || key == Items.Stone || good && made.kind == GoodKind.Material;
                case Keeps.Food: return crop || Items.IsFish(key, out _, out _) || good && made.kind != GoodKind.Material;
                case Keeps.Crops: return crop;
                case Keeps.Fishing: return Items.IsBait(key, out _) || Items.IsFish(key, out _, out _);
                case Keeps.Wood: return key == Items.Wood || key == Item("charcoal");
                case Keeps.Feed: return IsFeed(key);
                case Keeps.Cloth: return good && (made.id is "thread" or "yarn" or "cloth" or "dyed_cloth" or "wool" or "felt" or "rope" or "leather" or "strap") || key == Items.Fibre;
                case Keeps.Herbs: return crop && Group(cropId) == CropGroup.Herbs || good && (made.id is "dried_herbs" or "tea" or "tonic");
                case Keeps.Collectibles: return Items.IsBug(key, out _) || good && (made.id is "pressed_flowers" or "carving" or "bowl" or "feather" or "clay_pot");
                case Keeps.Flowers: return crop && IsFlower(cropId) || good && made.id == "pressed_flowers";
            }
            return false;
        }
        /// <summary>A tool store's rule: the seed chest keeps seeds and fertiliser; the others any tool.</summary>
        public static bool TakesTool(Keeps keeps, ToolStack stack) => stack != null && (keeps == Keeps.Tools || keeps == Keeps.Seeds && stack.Pouch);
        public static bool KeepsTools(Keeps keeps) => keeps == Keeps.Tools || keeps == Keeps.Seeds;

        /// <summary>What animals eat: grain, greens and fibre (hay).</summary>
        public static bool IsFeed(string key)
        {
            if (key == Items.Fibre) return true;
            if (!Items.IsCrop(key, out string id, out _)) return false;
            CropGroup? group = Group(id);
            return group == CropGroup.Grains || group == CropGroup.Leafy || group == CropGroup.Brassicas || id is "corn" or "paintedcorn" or "carrot";
        }
        public static CropGroup? Group(string crop)
        {
            CropType type = Items.Crops && Items.Crops.Has(crop) ? Items.Crops.Find(crop) : null;
            return type != null ? type.group : (CropGroup?)null;
        }
        public static readonly string[] Flowers = { "sunflower", "lavender" };
        public static bool IsFlower(string crop) => Array.IndexOf(Flowers, crop) >= 0 || Group(crop) == CropGroup.Herbs;
    }
}
