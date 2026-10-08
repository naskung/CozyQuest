using System;
using UnityEngine;

namespace CozyQuest
{
    /// <summary>One kind of wild berry bush: the good its berries are in the bag, the seasons it fruits in, how many a
    /// picking gives, the days it takes to fruit again, and whether it scratches bare hands.</summary>
    [Serializable]
    public sealed class BerryKind
    {
        public string id;
        public Seasons seasons;
        public int least, most, regrowDays;
        public bool thorny;
        /// <summary>Its berries in the bag: "goods.{id}".</summary>
        public string Item => Goods.Item(id);
        public bool InSeason(Season season) => (seasons & VillageClock.Flag(season)) != 0;
    }

    /// <summary>The ten wild berry bushes that grow out in the streamed world, each in its own look (the chunk kit's
    /// <c>berryBushes</c>, in this order) and each fruiting in its own seasons, so something is ripe all year round. The
    /// berries are goods (Goods.cs: what each gives to eat and drink); a bush is named after its berries.</summary>
    public static class Berries
    {
        const Seasons Spring = Seasons.Spring, Summer = Seasons.Summer, Autumn = Seasons.Autumn, Winter = Seasons.Winter;
        static BerryKind K(string id, Seasons seasons, int least, int most, int regrowDays, bool thorny = false) =>
            new BerryKind { id = id, seasons = seasons, least = least, most = most, regrowDays = regrowDays, thorny = thorny };
        static readonly BerryKind[] all =
        {
            K("wild_strawberry", Spring | Summer, 3, 5, 2),
            K("bilberry", Summer | Autumn, 4, 6, 3),
            K("blackberry", Summer | Autumn, 4, 7, 3, true),
            K("gooseberry", Spring | Summer, 3, 5, 3, true),
            K("redcurrant", Spring | Summer, 4, 6, 3),
            K("sea_buckthorn", Autumn | Winter, 4, 6, 4, true),
            K("elderberry", Summer | Autumn, 5, 8, 4),
            K("lingonberry", Autumn | Winter, 3, 6, 3),
            K("cloudberry", Summer, 2, 4, 4),
            K("rosehip", Autumn | Winter, 3, 5, 3, true),
        };
        public static BerryKind[] All => all;
        /// <summary>The most days any bush takes to fruit again: how long a picking is remembered in a save.</summary>
        public const int LongestRegrow = 4;
        /// <summary>Health a thorny bush takes from bare hands; gloves keep it off.</summary>
        public const float Scratch = 3f;
        public static BerryKind Kind(int index) => all[Mathf.Clamp(index, 0, all.Length - 1)];
        public static BerryKind Find(string id) => Array.Find(all, k => k.id == id);
        /// <summary>The bush's name in the language being played: "Blackberry bush".</summary>
        public static string BushName(BerryKind kind) => Lang.F("berry.bush", Goods.Name(kind.id));
    }
}
