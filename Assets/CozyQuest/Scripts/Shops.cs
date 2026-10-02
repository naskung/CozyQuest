using System;
using UnityEngine;

namespace CozyQuest
{
    /// <summary>One thing a shop sells: a bag key (goods, furniture, bait) or a weapon (<see cref="Weapons"/>), and its
    /// price in coins.</summary>
    public sealed class ShopLine
    {
        public string key;
        public int price;
    }

    /// <summary>A shop of the village's market (Manas, 2026-10-02: "more market, lots of it, like an MMO: a blacksmith
    /// selling weapons and tools, things to buy"): what it sells, what of the wanderer's it buys back, and its hours.</summary>
    public sealed class ShopType
    {
        public string id;
        /// <summary>What it buys from the bag (Goods.Takes), at what it is worth (Goods.Price).</summary>
        public Keeps buys;
        public ShopLine[] sells = Array.Empty<ShopLine>();
        public int opens = 7, closes = 19;
        public string Name => Lang.T("shop." + id);
    }

    /// <summary>The market's shops and the buying and selling at them. A shop sells goods at twice what they are worth (a
    /// stall pays their worth for them: Goods.Price), furniture likewise, weapons and potions at their own prices; it buys
    /// back what it deals in at its worth. What is bought goes into the bag (a weapon onto the tool belt).</summary>
    public static class Shops
    {
        static ShopLine G(string id) => new ShopLine { key = Goods.Item(id), price = Mathf.Max(2, Goods.Price(Goods.Item(id)) * 2) };
        static ShopLine F(string id) => new ShopLine { key = Items.FurniturePrefix + id, price = Mathf.Max(8, Goods.Price(Items.FurniturePrefix + id) * 2) };
        static ShopLine B(string id, int price) => new ShopLine { key = Items.Bait(id), price = price };
        static ShopLine W(string id) => new ShopLine { key = Weapons.Item(id), price = Weapons.Find(id)?.price ?? 50 };
        static ShopType S(string id, Keeps buys, params ShopLine[] sells) => new ShopType { id = id, buys = buys, sells = sells };

        static ShopType Late(ShopType shop) { shop.closes = 23; return shop; }
        static ShopType[] all;
        public static ShopType[] All => all ??= new[]
        {
            // The smith: weapons, iron and what is made of it.
            S("smith", Keeps.Materials, W("dagger"), W("sword"), W("war_axe"), W("great_sword"), W("staff"), G("iron"), G("nails"), G("charcoal"),
                F("lantern_post"), F("tool_rack"), F("outdoor_torch")),
            // The general store: a little of everything a homestead runs short of.
            S("general", Keeps.Anything, G("rope"), G("thread"), G("candle"), G("lamp_oil"), G("glass"), G("jar"), G("cloth"), G("plank"), G("nails"),
                B("worm", 4), B("cricket", 5), F("small_chest"), F("wall_cabinet")),
            S("bakery", Keeps.Food, G("bread"), G("pie"), G("jam"), G("butter"), G("flour"), G("cheese"), G("preserves"), G("pancakes")),
            // The inn keeps late hours.
            Late(S("inn", Keeps.Food, G("stew"), G("soup"), G("roast_vegetables"), G("grilled_fish"), G("baked_potato"), G("milk"), G("tea"), G("honey"))),
            // The apothecary: potions for the woods' bites, and the herbalist's teas.
            S("apothecary", Keeps.Herbs, G("potion_small"), G("potion_big"), G("tonic"), G("tea"), G("dried_herbs"), G("honey")),
            S("carpenter", Keeps.Wood, G("plank"), G("seasoned_plank"), F("dining_chair"), F("dining_table"), F("round_table"), F("bookshelf"), F("wardrobe"),
                F("sturdy_bed"), F("small_chest"), F("long_bench")),
            S("tackle", Keeps.Fishing, B("worm", 4), B("cricket", 5), F("fishing_tackle_box"), G("smoked_fish"), G("grilled_fish")),
            S("florist", Keeps.Flowers, F("flower_pot"), F("planter_box"), F("hanging_basket"), F("painted_planter"), F("garden_arch"), G("pressed_flowers")),
            S("tailor", Keeps.Cloth, G("thread"), G("yarn"), G("cloth"), G("dyed_cloth"), G("felt"), G("leather"), F("cloth_rug"), F("wall_tapestry"), F("wall_banner")),
            S("grocer", Keeps.Crops, G("apple"), G("mushroom"), G("egg"), G("honey"), G("milk"), G("butter"), G("dried_fruit")),
        };
        public static ShopType Find(string id) => Array.Find(All, s => s.id == id);

        /// <summary>Whether it is open now (village time).</summary>
        public static bool Open(ShopType shop)
        {
            float hour = VillageClock.Active ? VillageClock.Active.Hour : 12f;
            return hour >= shop.opens && hour < shop.closes;
        }
        /// <summary>What the shop pays for one of this, or 0 when it does not deal in it.</summary>
        public static int Offer(ShopType shop, string key) => shop != null && Goods.Takes(shop.buys, key) ? Goods.Price(key) : 0;

        /// <summary>Buys so many of a line: the coins out of the wallet, the things into the bag (a weapon onto the tool belt);
        /// none if there is not the money or the room. Returns how many were bought and why not, if none.</summary>
        public static int Buy(VillagePlayer player, ShopLine line, int count, out string why)
        {
            why = null;
            var wallet = player ? player.GetComponent<PlayerWallet>() : null;
            if (!wallet || line == null || count <= 0) return 0;
            int bought = 0;
            for (int i = 0; i < count; i++)
            {
                if (wallet.Coins < line.price) { why = bought == 0 ? Lang.F("wallet.not_enough", line.price) : null; break; }
                bool given = Weapons.Is(line.key, out string weapon) ? Weapons.Give(player, weapon) : player.Bag && player.Bag.Add(line.key, 1) == 1;
                if (!given) { why = bought == 0 ? Lang.T(Weapons.Is(line.key, out _) ? "shop.belt_full" : "bag.full") : null; break; }
                wallet.Spend(line.price);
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
        public static string Name(string key) => Weapons.Is(key, out string weapon) ? Weapons.Name(weapon) : Items.Name(key, null);
    }
}
