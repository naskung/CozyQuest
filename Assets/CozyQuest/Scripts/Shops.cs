using System;
using UnityEngine;

namespace CozyQuest
{
    /// <summary>One thing a shop sells: a bag key (goods, furniture, bait), a weapon (<see cref="Weapons"/>) or a tool
    /// ("tool.{kind}"), and its price in coins.</summary>
    public sealed class ShopLine
    {
        public string key;
        public int price;
    }

    /// <summary>A shop of the village (Manas, 2026-10-02: "more market, like an MMO: a blacksmith selling weapons and
    /// tools"; then "the smith in his smithy, the archer in a cabin, each trade selling its own materials, and what they sell
    /// must be something to craft with or use"): what it sells, what of the wanderer's it buys back, and its hours.</summary>
    public sealed class ShopType
    {
        public string id;
        /// <summary>What it buys from the bag (Goods.Takes), at what it is worth (Goods.Price).</summary>
        public Keeps buys;
        public ShopLine[] sells = Array.Empty<ShopLine>();
        public int opens = 7, closes = 19;
        public string Name => Lang.T("shop." + id);
    }

    /// <summary>The village's shops and the buying and selling at them. Each trade sells at its own place — the smith at
    /// the smithy, the bowyer at his cabin, the carpenter, the tailor and the herbalist at their workshops, the baker, the
    /// innkeeper, the florist and the shopkeeper at theirs, the fishmonger, the grocer and the travelling merchant at the
    /// market — what its trade makes: things to craft with (every one an ingredient of a recipe or a station's work) or to
    /// use (to eat or drink, to place, to hold, to fish with, to shoot). It sells goods at twice what they are worth (a stall
    /// pays their worth: Goods.Price), furniture likewise, weapons, tools and potions at their own prices, and buys back what
    /// it deals in at its worth. Bought goods go into the bag; weapons and tools onto the tool belt.</summary>
    public static class Shops
    {
        public const string ToolPrefix = "tool.";
        static ShopLine G(string id) => new ShopLine { key = Goods.Item(id), price = Mathf.Max(2, Goods.Price(Goods.Item(id)) * 2) };
        static ShopLine F(string id) => new ShopLine { key = Items.FurniturePrefix + id, price = Mathf.Max(8, Goods.Price(Items.FurniturePrefix + id) * 2) };
        static ShopLine B(string id, int price) => new ShopLine { key = Items.Bait(id), price = price };
        static ShopLine W(string id) => new ShopLine { key = Weapons.Item(id), price = Weapons.Find(id)?.price ?? 50 };
        static ShopLine T(ToolKind kind, int price) => new ShopLine { key = ToolPrefix + kind, price = price };
        static ShopType S(string id, Keeps buys, params ShopLine[] sells) => new ShopType { id = id, buys = buys, sells = sells };

        static ShopType Late(ShopType shop) { shop.closes = 23; return shop; }
        static ShopType[] all;
        public static ShopType[] All => all ??= new[]
        {
            // The smith, at the smithy: the blades and the heavy weapons, the tools, the iron and what the forge burns, and a
            // forge of one's own to smelt ore.
            S("smith", Keeps.Materials, W("twin_daggers"), W("sword"), W("hand_axe"), W("spear"), W("great_sword"), W("war_axe"), W("war_hammer"),
                T(ToolKind.Axe, 30), T(ToolKind.Pickaxe, 30), T(ToolKind.Hoe, 25), T(ToolKind.Sickle, 20), T(ToolKind.Shovel, 25), T(ToolKind.Hammer, 30), T(ToolKind.WateringCan, 35),
                G("iron"), G("ore"), G("nails"), G("charcoal"), F("small_forge")),
            // The bowyer, at his cabin: bows, crossbows and what they shoot, and what a bowyer makes them from.
            S("bowyer", Keeps.Wood, W("bow"), W("crossbow"), G("arrow"), G("bolt"), G("feather"), G("seasoned_plank"), G("plank"), G("thread"), G("rope"), G("strap")),
            // The herbalist, at the apothecary: potions for the woods' bites, teas and tonics, what they are made of, a staff
            // that throws light, and a rack to dry herbs on.
            S("apothecary", Keeps.Herbs, G("potion_small"), G("potion_big"), G("tonic"), G("tea"), G("dried_herbs"), G("honey"), G("wax"), G("jar"), W("staff"), F("drying_rack")),
            // The carpenter, at the carpentry: timber and nails, and the benches the other things are made at.
            S("carpenter", Keeps.Wood, G("plank"), G("seasoned_plank"), G("nails"), G("rope"), F("simple_workbench"), F("carpenter_bench"), F("sawbench"), F("small_chest"),
                F("dining_table"), F("dining_chair"), F("long_bench")),
            // The tailor, at her shop: thread and cloth, leather and straps, and the loom and wheel to make them.
            S("tailor", Keeps.Cloth, G("thread"), G("yarn"), G("wool"), G("cloth"), G("dye"), G("dyed_cloth"), G("leather"), G("strap"), F("spinning_wheel"), F("loom")),
            // The shopkeeper, at the shop: a little of everything a homestead runs short of.
            S("general", Keeps.Anything, G("rope"), G("glass"), G("jar"), G("clay"), G("sand"), G("nails"), G("wax"), G("charcoal"), B("worm", 4), F("small_chest")),
            S("bakery", Keeps.Food, G("bread"), G("pie"), G("pancakes"), G("flour"), G("butter"), G("cheese"), G("jam"), G("preserves")),
            // The inn keeps late hours.
            Late(S("inn", Keeps.Food, G("stew"), G("soup"), G("roast_vegetables"), G("grilled_fish"), G("baked_potato"), G("milk"), G("tea"), G("honey"))),
            // The fishmonger's booth: bait, a box for it, a rod, and fish to eat.
            S("tackle", Keeps.Fishing, B("worm", 4), B("cricket", 5), T(ToolKind.FishingRod, 30), F("fishing_tackle_box"), G("smoked_fish"), G("grilled_fish")),
            S("florist", Keeps.Flowers, F("flower_pot"), F("planter_box"), F("hanging_basket"), F("painted_planter"), F("garden_arch"), F("potting_table")),
            // The grocer's booth: fruit, eggs, milk and what the kitchen needs.
            S("grocer", Keeps.Crops, G("apple"), G("mushroom"), G("egg"), G("milk"), G("butter"), G("honey"), G("dried_fruit")),
        };
        public static ShopType Find(string id) => Array.Find(All, s => s.id == id);

        /// <summary>Whether it is open now (village time; at any hour while DevMode says so).</summary>
        public static bool Open(ShopType shop)
        {
            if (DevMode.ShopsAlwaysOpen) return true;
            float hour = VillageClock.Active ? VillageClock.Active.Hour : 12f;
            return hour >= shop.opens && hour < shop.closes;
        }
        /// <summary>What the shop pays for one of this, or 0 when it does not deal in it.</summary>
        public static int Offer(ShopType shop, string key) => shop != null && Goods.Takes(shop.buys, key) ? Goods.Price(key) : 0;
        public static bool IsTool(string key, out ToolKind kind)
        {
            kind = default;
            return key != null && key.StartsWith(ToolPrefix, StringComparison.Ordinal) && Enum.TryParse(key.Substring(ToolPrefix.Length), out kind);
        }

        /// <summary>Buys so many of a line: the coins out of the wallet, the things into the bag (a weapon or a tool onto the
        /// tool belt); none if there is not the money or the room. Returns how many were bought and why not, if none.</summary>
        public static int Buy(VillagePlayer player, ShopLine line, int count, out string why)
        {
            why = null;
            var wallet = player ? player.GetComponent<PlayerWallet>() : null;
            var belt = player ? player.GetComponent<PlayerToolbelt>() : null;
            if (!wallet || line == null || count <= 0) return 0;
            bool onBelt = Weapons.Is(line.key, out string weapon) | IsTool(line.key, out ToolKind tool);
            int bought = 0, pay = DevMode.Cost(line.price);
            for (int i = 0; i < count; i++)
            {
                if (wallet.Coins < pay) { why = bought == 0 ? Lang.F("wallet.not_enough", pay) : null; break; }
                bool given = weapon != null ? Weapons.Give(player, weapon)
                    : onBelt ? belt && belt.Receive(new ToolStack { kind = tool, amount = tool == ToolKind.WateringCan ? PlayerToolbelt.CanCapacity : 1 })
                    : player.Bag && player.Bag.Add(line.key, 1) == 1;
                if (!given) { why = bought == 0 ? Lang.T(onBelt ? "shop.belt_full" : "bag.full") : null; break; }
                wallet.Spend(pay);
                bought++;
            }
            return bought;
        }
        /// <summary>Sells so many of a bag item to the shop at its worth. Returns the coins paid.</summary>
        public static int Sell(VillagePlayer player, ShopType shop, string key, int count)
        {
            var wallet = player ? player.GetComponent<PlayerWallet>() : null;
            int each = Offer(shop, key);
            if (!wallet || !player.Bag || each <= 0) return 0;
            count = Mathf.Min(count, player.Bag.Count(key));
            if (count <= 0 || !player.Bag.Take(key, count)) return 0;
            wallet.Earn(each * count);
            return each * count;
        }
        /// <summary>A line's name, for its card.</summary>
        public static string Name(string key) => Weapons.Is(key, out string weapon) ? Weapons.Name(weapon)
            : IsTool(key, out ToolKind tool) ? Lang.T(tool == ToolKind.WateringCan ? "tool.can" : "tool." + tool.ToString().ToLowerInvariant()) : Items.Name(key, null);

        /// <summary>What a thing sold is for (Manas: "what they sell must be something to craft with or use"): held (a
        /// weapon, a tool), shot (arrows, bolts), placed (furniture), fished with (bait), eaten or drunk, or an ingredient of a
        /// recipe or a station's work. Null when it is none of these.</summary>
        public static string Use(string key)
        {
            if (Weapons.Is(key, out _)) return "held";
            if (IsTool(key, out _)) return "tool";
            if (Items.IsFurniture(key, out _)) return "placed";
            if (Items.IsBait(key, out _)) return "bait";
            foreach (WeaponType w in Weapons.All) if (w.ammo == key) return "shot";
            if (Goods.Is(key, out Good good) && (good.kind == GoodKind.Food || good.kind == GoodKind.Drink)) return "eaten";
            foreach (Recipe recipe in Recipes.All) foreach (Ingredient need in recipe.needs) if (need.Takes(key)) return "crafted";
            foreach (Work work in Workshop.All) if (work.needs != null) foreach (Ingredient need in work.needs) if (need.Takes(key)) return "worked";
            if (Goods.Is(key, out good) && good.kind == GoodKind.Produce && (good.food > 0f || good.water > 0f)) return "eaten";
            return null;
        }
    }
}
