using UnityEngine;

namespace CozyQuest
{
    /// <summary>A weapon (Manas, 2026-10-02: "a blacksmith selling weapons ... add simple combat"): how hard it hits, how
    /// often, how far and how wide it reaches, what it costs at the smith's, and which KayKit adventurer's weapon it is.</summary>
    public sealed class WeaponType
    {
        public string id;
        public float damage, cooldown, reach, arc;
        public int price;
        /// <summary>Swung overhead in both hands (the axe's chop) rather than slashed across (the sickle's swipe).</summary>
        public bool heavy;
        /// <summary>The KayKit character it is taken from, and its part there.</summary>
        public string from, part;
    }

    /// <summary>The smith's weapons. One in the tool belt is a ToolStack of kind Weapon whose <c>crop</c> names it (so it is
    /// saved, dropped and moved like any tool); {Tool} swings it at what is in reach before the wanderer (Monster).</summary>
    public static class Weapons
    {
        public const string Prefix = "weapon.";
        static WeaponType W(string id, float damage, float cooldown, float reach, float arc, int price, bool heavy, string from, string part) =>
            new WeaponType { id = id, damage = damage, cooldown = cooldown, reach = reach, arc = arc, price = price, heavy = heavy, from = from, part = part };
        static readonly WeaponType[] all =
        {
            W("dagger", 5f, .45f, 1.5f, 70f, 40, false, "Rogue", "Knife"),
            W("sword", 9f, .6f, 1.8f, 95f, 120, false, "Knight", "1H_Sword"),
            W("staff", 8f, .7f, 2.3f, 75f, 160, false, "Mage", "2H_Staff"),
            W("great_sword", 15f, .85f, 2.1f, 115f, 320, true, "Knight", "2H_Sword"),
            W("war_axe", 19f, 1f, 2f, 100f, 420, true, "Barbarian", "2H_Axe"),
        };
        public static WeaponType[] All => all;
        public static WeaponType Find(string id) => System.Array.Find(all, w => w.id == id);
        public static string Item(string id) => Prefix + id;
        public static bool Is(string key, out string id)
        {
            id = key != null && key.StartsWith(Prefix, System.StringComparison.Ordinal) ? key.Substring(Prefix.Length) : null;
            return id != null;
        }
        public static string Name(string id) => Lang.T(Prefix + id, id);
        /// <summary>What it does, for the shop's card: damage, swings a second, reach.</summary>
        public static string Describe(string id)
        {
            WeaponType w = Find(id);
            return w == null ? "" : Lang.F("weapon.stats", w.damage.ToString("0"), (1f / w.cooldown).ToString("0.0"), w.reach.ToString("0.0"));
        }
        /// <summary>Into the wanderer's tool belt (a free quick slot, else the backpack); false when there is no room.</summary>
        public static bool Give(VillagePlayer player, string id)
        {
            var belt = player ? player.GetComponent<PlayerToolbelt>() : null;
            return belt && Find(id) != null && belt.GiveWeapon(id);
        }
    }
}
