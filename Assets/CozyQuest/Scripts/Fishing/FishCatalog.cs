using System;
using System.Collections.Generic;
using UnityEngine;

namespace CozyQuest
{
    /// <summary>The families of fish in the pond; each bait draws some of them.</summary>
    public enum FishFamily { Common, Bottom, Carp, Surface, Predator, Rare }
    /// <summary>When a fish is about.</summary>
    public enum FishTime { Any, Day, Night, Twilight }

    /// <summary>One kind of fish: when and on what it bites, how big it grows, how hard it fights, and its model.</summary>
    [Serializable]
    public sealed class FishType
    {
        public string id, title;
        public FishFamily family;
        public FishTime time;
        public Seasons seasons = Seasons.All;
        [Tooltip("How often it bites, against the others that would take the same bait.")] public float weight = 1f;
        public float minCm = 10f, maxCm = 30f;
        [Tooltip("1 an easy fish, 5 a fighter.")] [Range(1, 5)] public int difficulty = 1;
        public Mesh mesh;
        public Sprite icon;
        public bool About(float hour, Season season)
        {
            if ((seasons & VillageClock.Flag(season)) == 0) return false;
            bool night = hour < 6f || hour >= 20f, twilight = hour >= 5f && hour < 8f || hour >= 17f && hour < 21f;
            return time switch { FishTime.Day => !night, FishTime.Night => night, FishTime.Twilight => twilight, _ => true };
        }
    }

    /// <summary>A bait: what it is called, which families it draws, and where it comes from.</summary>
    [Serializable]
    public sealed class BaitType
    {
        public string id;
        public FishFamily[] draws = Array.Empty<FishFamily>();
        public Sprite icon;
        public bool Draws(FishFamily family) => Array.IndexOf(draws, family) >= 0;
    }

    /// <summary>Every fish in the pond and every bait that catches them.</summary>
    [CreateAssetMenu(menuName = "CozyQuest/Fish catalogue")]
    public sealed class FishCatalog : ScriptableObject
    {
        public FishType[] fish = Array.Empty<FishType>();
        public BaitType[] baits = Array.Empty<BaitType>();
        public FishType Find(string id) { foreach (FishType f in fish) if (f.id == id) return f; return null; }
        public BaitType Bait(string id) { foreach (BaitType b in baits) if (b.id == id) return b; return null; }
        /// <summary>The fish about now that would take this bait.</summary>
        public List<FishType> Takers(string bait, float hour, Season season)
        {
            var found = new List<FishType>();
            BaitType kind = Bait(bait);
            if (kind == null) return found;
            foreach (FishType f in fish) if (kind.Draws(f.family) && f.About(hour, season)) found.Add(f);
            return found;
        }
        /// <summary>Which fish bites, weighted by how common each is; null when nothing takes this bait now.</summary>
        public FishType Pick(string bait, float hour, Season season, float roll)
        {
            List<FishType> takers = Takers(bait, hour, season);
            float total = 0f; foreach (FishType f in takers) total += f.weight;
            if (total <= 0f) return null;
            float at = Mathf.Clamp01(roll) * total;
            foreach (FishType f in takers) { at -= f.weight; if (at <= 0f) return f; }
            return takers[takers.Count - 1];
        }
    }
}
