using System;
using System.Collections.Generic;
using UnityEngine;

namespace CozyQuest
{
    /// <summary>How the seed stall sorts its crops.</summary>
    public enum CropGroup { Roots, Leafy, Brassicas, Fruiting, Gourds, Legumes, Grains, Herbs }

    /// <summary>One crop that can be sown on a meadow plot: how long it takes, what it gives, and what it looks like.</summary>
    [Serializable]
    public sealed class CropType
    {
        public string id;
        public string title;
        public string plural;
        public CropGroup group;
        [Tooltip("Days of village time, with wet soil, from sowing to ripe.")] public float growDays = 2f;
        [Tooltip("The seasons it grows well in. Out of season it grows at half speed, and a star lower.")] public Seasons seasons = Seasons.Spring | Seasons.Summer | Seasons.Autumn;
        [Tooltip("How many a ripe plot gives.")] public int harvest = 4;
        [Tooltip("The plants on one plot from sprout to ripe: three to five stages, the last one ripe.")] public Mesh[] stages = Array.Empty<Mesh>();
        [Tooltip("What is picked, on one plot, swelling as the crop ripens.")] public Mesh produce;
        [Tooltip("One of it on its own: its icon, and how it looks dropped on the ground.")] public Mesh single;
        public Sprite icon;
        public bool InSeason(Season season) => (seasons & VillageClock.Flag(season)) != 0;
    }

    /// <summary>Every crop the seed stall sells and a meadow plot can grow.</summary>
    [CreateAssetMenu(menuName = "CozyQuest/Crop catalogue")]
    public sealed class CropCatalog : ScriptableObject
    {
        public const string Default = "turnip";
        public CropType[] crops = Array.Empty<CropType>();
        Dictionary<string, CropType> byId, byTitle;
        void Index()
        {
            if (byId != null && byId.Count == crops.Length) return;
            byId = new Dictionary<string, CropType>(); byTitle = new Dictionary<string, CropType>(StringComparer.OrdinalIgnoreCase);
            foreach (CropType crop in crops)
            {
                if (crop == null || string.IsNullOrEmpty(crop.id)) continue;
                byId[crop.id] = crop; byTitle[crop.title] = crop;
            }
        }
        public CropType Find(string id)
        {
            Index();
            return !string.IsNullOrEmpty(id) && byId.TryGetValue(id, out CropType crop) ? crop : byId.TryGetValue(Default, out crop) ? crop : null;
        }
        /// <summary>Whether this is a crop's id (Find falls back to turnips for an old or unknown one; this does not).</summary>
        public bool Has(string id) { Index(); return !string.IsNullOrEmpty(id) && byId.ContainsKey(id); }
        /// <summary>The crop a harvested thing in the bag is, by its name.</summary>
        public CropType ByTitle(string title)
        {
            Index();
            return !string.IsNullOrEmpty(title) && byTitle.TryGetValue(title, out CropType crop) ? crop : null;
        }
        public List<CropType> Group(CropGroup group)
        {
            var found = new List<CropType>();
            foreach (CropType crop in crops) if (crop.group == group) found.Add(crop);
            return found;
        }
    }
}
