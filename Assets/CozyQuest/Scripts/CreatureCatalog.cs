using System;
using UnityEngine;

namespace CozyQuest
{
    /// <summary>What kind of creature it is.</summary>
    public enum CreatureGroup { Fish, Bird, Insect, Animal }
    /// <summary>The simple survival drive a creature uses when something disturbs the world around it.</summary>
    public enum CreatureInstinct { Ambient, Skittish, Forager, Prey, Predator }
    /// <summary>How it gets about, which is also where it lives.</summary>
    public enum CreatureMove
    {
        /// <summary>Under the pond's surface.</summary>
        Swim,
        /// <summary>Wanders from flower to flower, wings beating (butterflies, moths).</summary>
        Flutter,
        /// <summary>Hovers and darts between flowers (bees, hoverflies, the hummingbird).</summary>
        Hover,
        /// <summary>Dashes and hangs over the pond (dragonflies, the mayfly) or through the dusk (the bat).</summary>
        Dart,
        /// <summary>Hops on the grass, perches in the trees, flies between them, and flies off when you come close.</summary>
        Songbird,
        /// <summary>Circles high, or swoops low over the meadow.</summary>
        Soar,
        /// <summary>Floats on the pond.</summary>
        Paddle,
        /// <summary>Stands in the shallows at the pond's edge.</summary>
        Wade,
        /// <summary>Hops over the grass (rabbits, frogs, grasshoppers).</summary>
        Hop,
        /// <summary>Runs, stops and looks about (squirrels, mice, the fox).</summary>
        Scurry,
        /// <summary>Crawls slowly through the grass (snails, beetles).</summary>
        Crawl,
        /// <summary>Skates on the pond's surface.</summary>
        Skate,
        /// <summary>Drifts over the grass at night, glowing.</summary>
        Glow,
    }

    /// <summary>One kind of creature: when and where it is about, how big and quick it is, and its model, a few frames
    /// of it (the first is at rest; the others are played in turn while it flies, hops or runs).</summary>
    [Serializable]
    public sealed class CreatureType
    {
        public string id, title;
        public CreatureGroup group;
        public CreatureMove move;
        [Tooltip("How this creature responds to danger and other creatures.")] public CreatureInstinct instinct;
        public FishTime time = FishTime.Any;
        public Seasons seasons = Seasons.All;
        [Tooltip("How often it turns up, against the others that could.")] public float weight = 1f;
        public float scale = 1f, speed = 1f;
        public Mesh[] frames = Array.Empty<Mesh>();
        public Sprite icon;
        public bool About(float hour, Season season)
        {
            if ((seasons & VillageClock.Flag(season)) == 0) return false;
            bool night = hour < 6f || hour >= 20f, twilight = hour >= 5f && hour < 8f || hour >= 17f && hour < 21f;
            return time switch { FishTime.Day => !night, FishTime.Night => night, FishTime.Twilight => twilight, _ => true };
        }
    }

    /// <summary>Every creature of the village: the pond's fish, the birds, the insects and the small animals.</summary>
    [CreateAssetMenu(menuName = "CozyQuest/Creature catalogue")]
    public sealed class CreatureCatalog : ScriptableObject
    {
        public CreatureType[] creatures = Array.Empty<CreatureType>();
        [Tooltip("A soft round glow, for fireflies.")] public Mesh glow;
        public CreatureType Find(string id) { foreach (CreatureType c in creatures) if (c.id == id) return c; return null; }
        public int Count(CreatureGroup group) { int n = 0; foreach (CreatureType c in creatures) if (c.group == group) n++; return n; }
    }
}
