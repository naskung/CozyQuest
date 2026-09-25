using UnityEngine;

namespace CozyQuest
{
    /// <summary>What a fertiliser does for a plot: grow faster, or grow better.</summary>
    public enum FertiliserMix { None, Growth, Quality }

    /// <summary>Names for things in the bag. The bag keeps each by a key that never changes with the language: a crop
    /// by its id and its quality in stars (<c>carrot@3</c>), and wood and fibre by their own words. What the player reads
    /// is made from the key when it is shown.</summary>
    public static class Items
    {
        public const string Wood = "wood", Fibre = "fibre";
        public const int MaxStars = 5;
        public static string Crop(string id, int stars) => id + "@" + Mathf.Clamp(stars, 1, MaxStars);
        /// <summary>Whether a key is a crop, and which, and how good.</summary>
        public static bool IsCrop(string key, out string id, out int stars)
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
        public static int Stars(string key) => IsCrop(key, out _, out int stars) ? stars : 0;
        public static string StarText(int stars) => stars <= 0 ? "" : new string('★', stars) + new string('☆', MaxStars - stars);
        /// <summary>The thing's name, in the language being played, without its quality.</summary>
        public static string Name(string key, CropCatalog crops)
        {
            if (IsCrop(key, out string id, out _)) return CropName(id, crops);
            if (key == Wood) return Lang.T("item.wood");
            if (key == Fibre) return Lang.T("item.fibre");
            return key;
        }
        public static string CropName(string id, CropCatalog crops)
        {
            CropType crop = crops ? crops.Find(id) : null;
            return Lang.T("crop." + id, crop != null ? crop.title : id);
        }
        /// <summary>The name and, for a crop, its stars.</summary>
        public static string Label(string key, CropCatalog crops)
        {
            int stars = Stars(key);
            return stars > 0 ? Name(key, crops) + " " + StarText(stars) : Name(key, crops);
        }
        public static string MixName(FertiliserMix mix) => Lang.T(mix == FertiliserMix.Quality ? "item.fertiliser_quality" : "item.fertiliser_growth");
    }
}
