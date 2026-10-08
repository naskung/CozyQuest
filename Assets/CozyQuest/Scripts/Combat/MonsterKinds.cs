using System.Collections.Generic;
using UnityEngine;

namespace CozyQuest
{
    /// <summary>When a creature of the wild is about.</summary>
    public enum MonsterHours { Any, Day, Night }

    /// <summary>One of the wild's creature bodies: a model of Quaternius's Ultimate Monsters (CC0;
    /// Imported/Quaternius/UltimateMonsters), how tall it stands, where it lives, when it is about, what it leaves, and the
    /// three forms it comes in.</summary>
    public sealed class MonsterBody
    {
        public string id, model, group;
        public float tall;
        public Biome[] lands;
        public MonsterHours hours;
        /// <summary>It haunts the abandoned houses (by night) as well as its lands.</summary>
        public bool ruins;
        public int level;
        public string loot;
        public string[] forms;
        /// <summary>Rare: few of them about.</summary>
        public bool rare;
        public bool Flies => group == "Flying";
    }

    /// <summary>One kind of the wild's creatures (Manas, 2026-10-05: "about 150 more kinds of monster"): a body in a form —
    /// its colour, size, strength and what it leaves — named "monster.form.{form}" round "monster.{body}" in every language.</summary>
    public sealed class MonsterKind
    {
        public string id, form;
        public MonsterBody body;
        public int level;
        public float scale;
        public Color tint;
        public float health, damage, walk, run, sight, reach;
        public int coins;
        public string loot;
        public float lootChance;
        public string Name => Lang.F("monster.form." + form, Lang.T("monster." + body.id));
    }

    /// <summary>The 150 kinds of the wide lands' creatures: 50 bodies, three forms each. Kinds keep their ids (saves and the
    /// checks know them by id): append, never reorder or remove.</summary>
    public static class MonsterKinds
    {
        static MonsterBody B(string id, string model, float tall, Biome[] lands, MonsterHours hours, int level, string loot, string f1, string f2, bool ruins = false, bool rare = false) =>
            new MonsterBody { id = id, model = model, group = model.Substring(0, model.IndexOf('/')), tall = tall, lands = lands, hours = hours, level = level, loot = loot,
                forms = new[]{ "plain", f1, f2 }, ruins = ruins, rare = rare };
        const MonsterHours Any = MonsterHours.Any, Day = MonsterHours.Day, Night = MonsterHours.Night;
        static Biome[] L(params Biome[] b) => b;
        const Biome Meadow = Biome.Meadow, Forest = Biome.Forest, Pine = Biome.Pine, Autumn = Biome.Autumn, Shore = Biome.Lakeshore, Marsh = Biome.Marsh,
            Steppe = Biome.Steppe, Rock = Biome.Rock, Snow = Biome.Snow, Hills = Biome.Hills;

        public static readonly MonsterBody[] Bodies =
        {
            // The big ones: on two legs, a punch for a blow.
            B("big_alien", "Big/Alien", 1.7f, L(Rock, Snow, Steppe), Night, 3, "glass", "frost", "shadow"),
            B("big_birb", "Big/Birb", 1.6f, L(Meadow, Hills), Day, 1, "feather", "moss", "golden"),
            B("big_bluedemon", "Big/BlueDemon", 1.8f, L(Rock, Pine), Night, 3, "charcoal", "frost", "shadow", ruins: true),
            B("big_bunny", "Big/Bunny", 1.6f, L(Meadow, Hills, Forest), Day, 1, "leather", "moss", "golden"),
            B("big_cactoro", "Big/Cactoro", 1.8f, L(Steppe), Any, 2, "sand", "ember", "golden"),
            B("big_demon", "Big/Demon", 1.8f, L(Steppe, Rock), Night, 3, "charcoal", "ember", "shadow", ruins: true),
            B("big_dino", "Big/Dino", 1.9f, L(Forest, Marsh), Any, 2, "bone", "moss", "ember"),
            B("big_fish", "Big/Fish", 1.7f, L(Shore, Marsh), Any, 2, "slime_gel", "moss", "dusk"),
            B("big_frog", "Big/Frog", 1.5f, L(Marsh, Shore), Any, 1, "slime_gel", "moss", "golden"),
            B("big_monkroose", "Big/Monkroose", 1.7f, L(Forest, Autumn), Day, 2, "leather", "ember", "dusk"),
            B("big_mushroomking", "Big/MushroomKing", 2.3f, L(Forest, Autumn), Any, 4, "mushroom", "moss", "golden", rare: true),
            B("big_ninja", "Big/Ninja", 1.7f, L(Pine, Autumn), Night, 3, "cloth", "shadow", "frost"),
            B("big_orc", "Big/Orc", 1.9f, L(Hills, Steppe), Any, 2, "leather", "stone", "ember"),
            B("big_orc_skull", "Big/Orc_Skull", 1.9f, L(Rock, Steppe), Night, 3, "bone", "shadow", "frost", ruins: true),
            B("big_tribal", "Big/Tribal", 1.8f, L(Steppe, Hills), Day, 2, "feather", "ember", "golden"),
            B("big_yeti", "Big/Yeti", 2.2f, L(Snow, Rock, Pine), Any, 4, "wool", "frost", "stone"),
            // The blobs: round and low, a bite for a blow.
            B("blob_alien", "Blob/Alien", .9f, L(Rock, Snow), Night, 2, "glass", "frost", "dusk"),
            B("blob_birb", "Blob/Birb", .8f, L(Meadow, Hills), Day, 1, "feather", "golden", "moss"),
            B("blob_cactoro", "Blob/Cactoro", .9f, L(Steppe), Any, 1, "sand", "ember", "golden"),
            B("blob_cat", "Blob/Cat", .8f, L(Meadow, Hills, Autumn), Day, 1, "leather", "dusk", "golden"),
            B("blob_chicken", "Blob/Chicken", .8f, L(Meadow, Hills), Day, 1, "egg", "golden", "ember"),
            B("blob_dog", "Blob/Dog", .8f, L(Meadow, Forest), Day, 1, "leather", "moss", "dusk"),
            B("blob_fish", "Blob/Fish", .8f, L(Shore, Marsh), Any, 1, "slime_gel", "frost", "moss"),
            B("blob_green", "Blob/GreenBlob", .8f, L(Forest, Marsh, Meadow), Any, 1, "slime_gel", "moss", "golden"),
            B("blob_spiky", "Blob/GreenSpikyBlob", .9f, L(Marsh, Forest), Any, 2, "slime_gel", "ember", "shadow"),
            B("blob_mushnub", "Blob/Mushnub", .8f, L(Forest, Autumn), Any, 1, "mushroom", "moss", "dusk"),
            B("blob_mushnub_elder", "Blob/Mushnub_Evolved", 1f, L(Forest, Autumn, Marsh), Night, 3, "dried_mushrooms", "shadow", "golden"),
            B("blob_ninja", "Blob/Ninja", .85f, L(Pine, Autumn), Night, 2, "cloth", "shadow", "frost"),
            B("blob_orc", "Blob/Orc", .9f, L(Hills, Steppe), Any, 2, "leather", "stone", "ember"),
            B("blob_pigeon", "Blob/Pigeon", .75f, L(Meadow, Hills, Shore), Day, 1, "feather", "dusk", "golden"),
            B("blob_pink", "Blob/PinkBlob", .8f, L(Meadow, Hills), Any, 1, "slime_gel", "golden", "frost"),
            B("blob_wizard", "Blob/Wizard", .95f, L(Pine, Rock), Night, 3, "dried_herbs", "shadow", "ember", ruins: true),
            B("blob_yeti", "Blob/Yeti", .95f, L(Snow, Rock), Any, 2, "wool", "frost", "stone"),
            // The fliers: on the wing, a headbutt for a blow.
            B("fly_alpaking", "Flying/Alpaking", 1.1f, L(Hills, Steppe), Day, 2, "wool", "golden", "ember"),
            B("fly_alpaking_lord", "Flying/Alpaking_Evolved", 1.4f, L(Rock, Steppe), Day, 3, "wool", "stone", "frost"),
            B("fly_armabee", "Flying/Armabee", .9f, L(Meadow, Autumn), Day, 1, "honeycomb", "golden", "ember"),
            B("fly_armabee_queen", "Flying/Armabee_Evolved", 1.2f, L(Autumn, Forest), Day, 3, "wax", "golden", "shadow"),
            B("fly_demon", "Flying/Demon", 1.1f, L(Rock, Steppe), Night, 3, "bat_wing", "ember", "shadow", ruins: true),
            B("fly_dragon", "Flying/Dragon", 1.2f, L(Rock, Steppe), Any, 3, "ore", "ember", "frost"),
            B("fly_dragon_elder", "Flying/Dragon_Evolved", 1.7f, L(Snow, Rock), Any, 5, "iron", "ember", "golden", rare: true),
            B("fly_ghost", "Flying/Ghost", 1.1f, L(Marsh, Pine), Night, 2, "wax", "frost", "shadow", ruins: true),
            B("fly_ghost_skull", "Flying/Ghost_Skull", 1.2f, L(Rock, Marsh), Night, 3, "bone", "shadow", "ember", ruins: true),
            B("fly_glub", "Flying/Glub", .9f, L(Marsh, Shore), Any, 1, "slime_gel", "moss", "dusk"),
            B("fly_glub_elder", "Flying/Glub_Evolved", 1.2f, L(Marsh), Night, 3, "slime_gel", "shadow", "golden"),
            B("fly_goleling", "Flying/Goleling", 1f, L(Rock, Hills), Any, 2, "ore", "stone", "ember"),
            B("fly_goleling_giant", "Flying/Goleling_Evolved", 1.4f, L(Rock, Snow), Any, 4, "cut_stone", "frost", "golden"),
            B("fly_hywirl", "Flying/Hywirl", 1f, L(Hills, Meadow, Steppe), Day, 1, "feather", "frost", "dusk"),
            B("fly_pigeon", "Flying/Pigeon", .9f, L(Meadow, Forest), Day, 1, "feather", "golden", "dusk"),
            B("fly_squidle", "Flying/Squidle", 1f, L(Shore, Marsh), Any, 2, "slime_gel", "frost", "shadow"),
            B("fly_tribal", "Flying/Tribal", 1.1f, L(Steppe, Hills), Night, 2, "feather", "ember", "shadow"),
        };

        /// <summary>What each form does to its body: a colour laid over it, a size, how much stronger it is.</summary>
        public static (Color tint, float scale, int levels) Form(string form) => form switch
        {
            "moss" => (new Color(.72f, 1f, .62f), 1f, 0),
            "frost" => (new Color(.7f, .9f, 1.08f), 1.04f, 1),
            "ember" => (new Color(1.08f, .66f, .46f), 1.04f, 1),
            "shadow" => (new Color(.56f, .48f, .74f), 1.12f, 2),
            "stone" => (new Color(.78f, .76f, .72f), 1.08f, 1),
            "dusk" => (new Color(.86f, .66f, .9f), 1f, 1),
            "golden" => (new Color(1.12f, .9f, .42f), 1.06f, 2),
            _ => (Color.white, 1f, 0),
        };

        static MonsterKind[] all;
        public static MonsterKind[] All => all ??= Make();
        static MonsterKind[] Make()
        {
            var list = new List<MonsterKind>();
            foreach (MonsterBody b in Bodies)
                foreach (string form in b.forms)
                {
                    var (tint, scale, levels) = Form(form);
                    int level = b.level + levels;
                    float strength = 1f + .4f * (level - 1), bite = 1f + .2f * (level - 1);
                    var k = new MonsterKind { id = b.id + "." + form, form = form, body = b, level = level, scale = scale, tint = tint };
                    // By the body's build: the big ones hit hard and take a beating, blobs are soft, fliers quick.
                    switch (b.group)
                    {
                        case "Big": k.health = 40f * strength; k.damage = 7f * bite; k.walk = .9f; k.run = 2.5f; k.sight = 8f; k.reach = 1.45f; break;
                        case "Blob": k.health = 20f * strength; k.damage = 4.5f * bite; k.walk = .7f; k.run = 2.1f; k.sight = 6.5f; k.reach = 1.1f; break;
                        default: k.health = 26f * strength; k.damage = 5.5f * bite; k.walk = 1.3f; k.run = 3.1f; k.sight = 9f; k.reach = 1.25f; break;
                    }
                    k.coins = 2 + level * 2 + (form == "golden" ? 10 : 0);
                    k.loot = b.loot; k.lootChance = form == "golden" ? 1f : .55f;
                    list.Add(k);
                }
            return list.ToArray();
        }
        public static MonsterKind Find(string id) { foreach (MonsterKind k in All) if (k.id == id) return k; return null; }
        public static int BodyIndex(MonsterBody b) => System.Array.IndexOf(Bodies, b);

        /// <summary>How dangerous the land is at a point: 1 near the vale, rising to 5 at the map's far reaches; higher on the
        /// heights and the snow.</summary>
        public static int Danger(Vector3 at)
        {
            float d = new Vector2(at.x, at.z).magnitude;
            int danger = d < 140f ? 1 : d < 230f ? 2 : d < 320f ? 3 : d < 420f ? 4 : 5;
            if (WideLands.Loaded && WideLands.BiomeAt(at.x, at.z) is Biome.Rock or Biome.Snow) danger++;
            return danger;
        }
    }
}
