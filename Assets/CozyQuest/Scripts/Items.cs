using UnityEngine;

namespace CozyQuest
{
    /// <summary>What a fertiliser does for a plot: grow faster, or grow better, or (rich, from the mixer) both.</summary>
    public enum FertiliserMix { None, Growth, Quality, Rich }

    /// <summary>Names for things in the bag. The bag keeps each by a key that never changes with the language: a crop
    /// by its id and its quality in stars (<c>carrot@3</c>), a fish the same way (<c>fish.carp@4</c>), bait by its kind
    /// (<c>bait.worm</c>), and wood, fibre and stone by their own words. What the player reads is made from the key when
    /// it is shown.</summary>
    public static class Items
    {
        public const string Wood = "wood", Fibre = "fibre", Stone = "stone";
        public const string FishPrefix = "fish.", BaitPrefix = "bait.", BugPrefix = "bug.", FurniturePrefix = "furniture.";
        /// <summary>The wild creatures, for the names and pictures of bugs caught in the net.</summary>
        public static CreatureCatalog Creatures { get; set; }
        public static string Bug(string id) => BugPrefix + id;
        public static bool IsBug(string key, out string id)
        {
            id = key != null && key.StartsWith(BugPrefix) ? key.Substring(BugPrefix.Length) : null;
            return id != null;
        }
        /// <summary>A creature's name: a fish by its fish name, the rest as "creature.id".</summary>
        public static string CreatureName(string id)
        {
            if (Fish && Fish.Find(id) != null) return FishName(id);
            CreatureType type = Creatures ? Creatures.Find(id) : null;
            return Lang.T("creature." + id, type != null ? type.title : id);
        }
        public const int MaxStars = 5;
        /// <summary>The crop and fish catalogues, set once the village wakes, so any name can be found.</summary>
        public static CropCatalog Crops { get; set; }
        public static FishCatalog Fish { get; set; }
        public static string Crop(string id, int stars) => id + "@" + Mathf.Clamp(stars, 1, MaxStars);
        public static string Catch(string fish, int stars) => FishPrefix + fish + "@" + Mathf.Clamp(stars, 1, MaxStars);
        public static string Bait(string kind) => BaitPrefix + kind;
        /// <summary>Splits a key with stars into its id (a fish keeps its "fish." prefix) and its stars.</summary>
        public static bool Graded(string key, out string id, out int stars)
        {
            id = key; stars = 0;
            if (string.IsNullOrEmpty(key)) return false;
            int at = key.IndexOf('@');
            if (at < 0) return false;
            id = key.Substring(0, at);
            int.TryParse(key.Substring(at + 1), out stars);
            stars = Mathf.Clamp(stars, 1, MaxStars);
            return true;
        }
        /// <summary>Whether a key is a crop, and which, and how good.</summary>
        public static bool IsCrop(string key, out string id, out int stars) => Graded(key, out id, out stars) && !id.StartsWith(FishPrefix) && !id.StartsWith(Goods.Prefix);
        public static bool IsFish(string key, out string id, out int stars)
        {
            bool graded = Graded(key, out id, out stars) && id.StartsWith(FishPrefix);
            if (graded) id = id.Substring(FishPrefix.Length);
            return graded;
        }
        public static bool IsBait(string key, out string kind)
        {
            kind = key != null && key.StartsWith(BaitPrefix) ? key.Substring(BaitPrefix.Length) : null;
            return kind != null;
        }
        public static bool IsFurniture(string key, out string id) => Furnishings.IsItem(key, out id);
        /// <summary>The key without its stars: what a recipe asks for.</summary>
        public static string Plain(string key) => Graded(key, out string id, out _) ? id : key;
        public static int Stars(string key) => Graded(key, out _, out int stars) ? stars : 0;
        public static string StarText(int stars) => stars <= 0 ? "" : new string('★', stars) + new string('☆', MaxStars - stars);
        /// <summary>The thing's name, in the language being played, without its quality.</summary>
        public static string Name(string key, CropCatalog crops)
        {
            if (IsFish(key, out string fish, out _)) return FishName(fish);
            if (IsCrop(key, out string id, out _)) return CropName(id, crops ? crops : Crops);
            if (IsBait(key, out string bait)) return Lang.T("bait." + bait);
            if (IsBug(key, out string bug)) return CreatureName(bug);
            if (IsFurniture(key, out string furniture)) return Furnishings.Name(furniture);
            if (Goods.Is(key, out Good good)) return Goods.Name(good.id);
            if (key == Wood) return Lang.T("item.wood");
            if (key == Fibre) return Lang.T("item.fibre");
            if (key == Stone) return Lang.T("item.stone");
            return key;
        }
        public static string CropName(string id, CropCatalog crops)
        {
            CropType crop = crops ? crops.Find(id) : null;
            return Lang.T("crop." + id, crop != null ? crop.title : id);
        }
        public static string FishName(string id)
        {
            FishType fish = Fish ? Fish.Find(id) : null;
            return Lang.T("fish." + id, fish != null ? fish.title : id);
        }
        /// <summary>The name and, for a crop or a fish, its stars.</summary>
        public static string Label(string key, CropCatalog crops)
        {
            int stars = Stars(key);
            return stars > 0 ? Name(key, crops) + " " + StarText(stars) : Name(key, crops);
        }
        public static string MixName(FertiliserMix mix) => Lang.T(mix == FertiliserMix.Quality ? "item.fertiliser_quality" : mix == FertiliserMix.Rich ? "item.fertiliser_rich" : "item.fertiliser_growth");
    }
}
