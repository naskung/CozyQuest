using UnityEngine;
using Act = CozyQuest.AnimatedWanderer.Act;

namespace CozyQuest
{
    /// <summary>What a move lets fly: nothing (a blow in reach), an arrow, a crossbow bolt, a bolt of magic, or the hand
    /// axe itself, thrown.</summary>
    public enum Shot { None, Arrow, Bolt, Magic, Axe }

    /// <summary>One move of a weapon's combo (Manas, 2026-10-02: "basic attacks by left click only; each weapon's moves
    /// varied, 20 moves"): the wanderer's clip for it, how long it takes, when its blows land, how hard, how far and how wide
    /// they reach, a blow all round where it lands (a slam, a nova), a step in, and what it lets fly.</summary>
    public sealed class WeaponMove
    {
        public Act act;
        /// <summary>Seconds the move takes, and the moments into it its blows land or it lets fly.</summary>
        public float time;
        public float[] hits;
        /// <summary>× the weapon's damage, a blow.</summary>
        public float power = 1f;
        /// <summary>Metres and degrees before the wanderer (360: all round).</summary>
        public float reach, arc;
        /// <summary>A blow all round a point: the slam's (that far ahead, this wide) or, at no reach, the wanderer's own.</summary>
        public float blast;
        /// <summary>Metres stepped in with the blow.</summary>
        public float lunge;
        /// <summary>How hard it knocks back (1: the usual shove).</summary>
        public float knock = 1f;
        public Shot shot;
    }

    /// <summary>A weapon (Manas, 2026-10-02: "ten kinds of weapon, from any free asset that fits"): its moves, how hard it
    /// hits, what it costs and where it is sold, what it shoots, and which model it is — a KayKit adventurer's weapon (a
    /// part of that character) or one of Quaternius's Modular Weapons (laid in the hand by its length and grip).</summary>
    public sealed class WeaponType
    {
        public string id;
        public float damage;
        public int price;
        /// <summary>The shop that sells it (Shops), or none.</summary>
        public string shop;
        /// <summary>What it shoots, a bag key taken one a shot (arrows, bolts), or none.</summary>
        public string ammo;
        /// <summary>"Rogue", "Knight", "Barbarian", "Mage": the KayKit character and its part; "Quaternius": the Modular
        /// Weapons model of that name.</summary>
        public string from, part;
        /// <summary>The wanderer's own part shown in the left hand while it is held (the second of the twin daggers).</summary>
        public string offhand;
        /// <summary>A Quaternius weapon's length in the hand (metres) and where along it the hand grips (0 the butt, 1 the tip).</summary>
        public float length, grip;
        public WeaponMove[] moves;
        /// <summary>Its sounds: the swing (or the shot, for a bow, a crossbow or a staff) and the blow landing; pitched for its
        /// weight (a dagger's higher, a great sword's lower).</summary>
        public Sfx swing = Sfx.Swing, hit = Sfx.HitBlade;
        public float pitch = 1f;
        public bool Ranged => moves.Length > 0 && moves[0].shot != Shot.None;
        public bool Heavy => moves.Length > 0 && moves[0].time >= .8f;
    }

    /// <summary>The weapons. One in the tool belt is a ToolStack of kind Weapon whose <c>crop</c> names it (so it is saved,
    /// dropped and moved like any tool). The left mouse button (or {Tool}) plays its next move (PlayerCombat): the combo
    /// runs on while each click comes before the last move has long finished. Bare hands fight with the fists.</summary>
    public static class Weapons
    {
        public const string Prefix = "weapon.";
        public const string FistsId = "fists";
        static WeaponMove M(Act act, float time, float hit, float reach, float arc, float power = 1f) =>
            new WeaponMove { act = act, time = time, hits = new[]{ hit }, reach = reach, arc = arc, power = power };
        static WeaponMove Lunge(this WeaponMove m, float metres) { m.lunge = metres; return m; }
        static WeaponMove Knock(this WeaponMove m, float k) { m.knock = k; return m; }
        static WeaponMove Blast(this WeaponMove m, float radius) { m.blast = radius; return m; }
        static WeaponMove Hits(this WeaponMove m, params float[] at) { m.hits = at; return m; }
        static WeaponMove Shoots(this WeaponMove m, Shot shot) { m.shot = shot; return m; }
        static WeaponType W(string id, float damage, int price, string shop, string from, string part, params WeaponMove[] moves) =>
            new WeaponType { id = id, damage = damage, price = price, shop = shop, from = from, part = part, moves = moves };
        static WeaponType Q(this WeaponType w, float length, float grip) { w.length = length; w.grip = grip; return w; }
        static WeaponType Off(this WeaponType w, string part) { w.offhand = part; return w; }
        static WeaponType Ammo(this WeaponType w, string key) { w.ammo = key; return w; }
        static WeaponType Sounds(this WeaponType w, Sfx swing, Sfx hit, float pitch = 1f) { w.swing = swing; w.hit = hit; w.pitch = pitch; return w; }

        // Twenty-two moves among the ten weapons and the fists, every one its own clip from the KayKit adventurers.
        static readonly WeaponType fists = W(FistsId, 3f, 0, null, null, null,
            M(Act.PunchA, .42f, .17f, 1.2f, 70f), M(Act.PunchB, .42f, .17f, 1.2f, 70f), M(Act.Kick, .62f, .3f, 1.4f, 80f, 1.6f).Knock(2f)).Sounds(Sfx.Swing, Sfx.Punch, 1.3f);
        static readonly WeaponType[] all =
        {
            // The smith's.
            W("twin_daggers", 5f, 70, "smith", "Rogue", "Knife",
                M(Act.DualSlash, .45f, .2f, 1.5f, 110f), M(Act.DualStab, .42f, .18f, 1.7f, 50f, 1.2f).Lunge(.4f), M(Act.DualChop, .6f, .3f, 1.5f, 90f, 1.9f)).Off("Knife_Offhand").Sounds(Sfx.SwingBlade, Sfx.HitBlade, 1.25f),
            W("sword", 9f, 120, "smith", "Knight", "1H_Sword",
                M(Act.Slash, .55f, .25f, 1.8f, 110f), M(Act.SliceAcross, .55f, .25f, 1.8f, 140f), M(Act.Stab, .62f, .28f, 2.2f, 40f, 1.7f).Lunge(.6f)).Sounds(Sfx.SwingBlade, Sfx.HitBlade, 1.05f),
            W("hand_axe", 10f, 110, "smith", "Barbarian", "1H_Axe",
                M(Act.Hack, .6f, .3f, 1.7f, 90f, 1.1f), M(Act.Bash, .55f, .22f, 1.4f, 80f, .7f).Knock(3f), M(Act.Hurl, .8f, .38f, 10f, 0f, 1.5f).Shoots(Shot.Axe)).Sounds(Sfx.SwingBlade, Sfx.HitBlade, .95f),
            W("great_sword", 15f, 320, "smith", "Knight", "2H_Sword",
                M(Act.Cleave, .85f, .4f, 2.2f, 150f), M(Act.Heavy, .9f, .45f, 2.2f, 70f, 1.4f).Lunge(.4f), M(Act.Spin, 1f, .5f, 2.3f, 360f, 1.3f).Knock(2f)).Sounds(Sfx.SwingBlade, Sfx.HitBlade, .8f),
            W("war_axe", 18f, 420, "smith", "Barbarian", "2H_Axe",
                M(Act.Heavy, .95f, .48f, 2.1f, 80f, 1.2f), M(Act.Whirl, 1.4f, .35f, 2.1f, 360f, .7f).Hits(.35f, .7f, 1.05f)).Sounds(Sfx.SwingBlade, Sfx.HitBlade, .78f),
            W("war_hammer", 20f, 380, "smith", "Quaternius", "Hammer_Double",
                M(Act.Cleave, .9f, .45f, 2f, 130f), M(Act.Heavy, 1.05f, .52f, 1.6f, 60f, 1.5f).Blast(2.2f).Knock(2.5f)).Q(1.25f, .1f).Sounds(Sfx.Swing, Sfx.HitBlunt, .75f),
            W("spear", 11f, 150, "smith", "Quaternius", "Spear",
                M(Act.Thrust, .6f, .3f, 2.9f, 35f).Lunge(.3f), M(Act.Thrust, .6f, .3f, 2.9f, 35f), M(Act.Cleave, .8f, .4f, 2.6f, 160f, 1.3f)).Q(2.1f, .32f).Sounds(Sfx.Swing, Sfx.HitBlade, 1.15f),
            // The bowyer's.
            W("bow", 10f, 140, "bowyer", "Quaternius", "Bow_Wooden", M(Act.Loose, .75f, .5f, 20f, 0f).Shoots(Shot.Arrow)).Q(1.15f, .5f).Ammo(Goods.Item("arrow")).Sounds(Sfx.BowShot, Sfx.ArrowHit),
            W("crossbow", 15f, 220, "bowyer", "Rogue", "1H_Crossbow", M(Act.Shoot, .8f, .38f, 22f, 0f).Shoots(Shot.Bolt)).Ammo(Goods.Item("bolt")).Sounds(Sfx.CrossbowShot, Sfx.ArrowHit),
            // The herbalist's: a staff that throws light.
            W("staff", 9f, 200, "apothecary", "Mage", "2H_Staff",
                M(Act.Bolt, .7f, .4f, 14f, 0f).Shoots(Shot.Magic), M(Act.Blast, 1.1f, .75f, 16f, 0f, 2.2f).Shoots(Shot.Magic), M(Act.Nova, 1f, .55f, 0f, 360f, 1.2f).Blast(3.5f).Knock(2.5f)).Sounds(Sfx.MagicCast, Sfx.MagicHit),
        };
        public static WeaponType[] All => all;
        /// <summary>Bare hands: what the wanderer fights with holding nothing.</summary>
        public static WeaponType Fists => fists;
        public static WeaponType Find(string id) => id == FistsId ? fists : System.Array.Find(all, w => w.id == id);
        public static string Item(string id) => Prefix + id;
        public static bool Is(string key, out string id)
        {
            id = key != null && key.StartsWith(Prefix, System.StringComparison.Ordinal) ? key.Substring(Prefix.Length) : null;
            return id != null;
        }
        public static string Name(string id) => Lang.T(Prefix + id, id);
        /// <summary>What it does, for the shop's card: damage, its moves, its reach, what it shoots.</summary>
        public static string Describe(string id)
        {
            WeaponType w = Find(id);
            if (w == null) return "";
            float reach = 0f; foreach (WeaponMove m in w.moves) reach = Mathf.Max(reach, m.reach);
            string about = Lang.F("weapon.stats", w.damage.ToString("0"), w.moves.Length, reach.ToString("0.#"));
            return w.ammo != null ? about + "  ·  " + Lang.F("weapon.ammo", Items.Name(w.ammo, null)) : about;
        }
        /// <summary>Into the wanderer's tool belt (a free quick slot, else the backpack); false when there is no room.</summary>
        public static bool Give(VillagePlayer player, string id)
        {
            var belt = player ? player.GetComponent<PlayerToolbelt>() : null;
            return belt && Find(id) != null && id != FistsId && belt.GiveWeapon(id);
        }
    }
}
