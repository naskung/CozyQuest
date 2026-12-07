using System;
using System.Collections.Generic;
using UnityEngine;

namespace CozyQuest
{
    /// <summary>Something a station does with what is put in it: a seed maker's seeds are of the crop put in.</summary>
    public enum WorkSpecial { None, Seeds }

    /// <summary>One thing a station makes: what goes in, what comes out, how long it takes in village minutes, and how
    /// much fuel it burns (wood is one, charcoal three).</summary>
    public sealed class Work
    {
        public string id, output;
        public int amount = 1;
        public float minutes;
        public int fuel;
        public Ingredient[] needs;
        [Tooltip("A second thing that comes out with the first (the wax from a honeycomb).")] public string also;
        public int alsoAmount;
        public WorkSpecial special;
        /// <summary>Its name: `work.{id}` for the few that are not simply their output.</summary>
        public string Name => output.StartsWith(Goods.Prefix) ? Items.Name(output, null) : Lang.T("work." + id);
    }

    /// <summary>Every station recipe in the homestead, by id. Which station makes which is in <see cref="FurnitureUses"/>.
    /// Outputs are bag keys, or "fertiliser.{mix}" (a pouch of fertiliser), or seeds of the crop put in.</summary>
    public static class Workshop
    {
        public const string Fertiliser = "fertiliser.";
        // The crops by what they are good for in a kitchen or a workshop.
        static readonly string[] Roots = { "turnip", "carrot", "radish", "beet", "parsnip", "potato", "sweetpotato", "onion", "redonion", "garlic", "shallot", "ginger", "celeriac", "swede", "daikon" };
        static readonly string[] Leafy = { "lettuce", "redlettuce", "romaine", "spinach", "chard", "kale", "arugula", "endive", "radicchio", "bokchoy", "celery", "leek", "fennel" };
        static readonly string[] Brassicas = { "cabbage", "redcabbage", "savoy", "broccoli", "cauliflower", "romanesco", "purplecauli", "brussels", "kohlrabi", "purplekohlrabi", "collards", "mustard" };
        static readonly string[] Fruiting = { "tomato", "cherrytomato", "goldtomato", "bellpepper", "yellowpepper", "chili", "eggplant", "tomatillo", "okra" };
        static readonly string[] Gourds = { "pumpkin", "butternut", "zucchini", "cucumber", "acornsquash", "spaghetti", "bottlegourd", "pattypan", "ghostpumpkin" };
        static readonly string[] Legumes = { "peas", "snowpeas", "greenbeans", "waxbeans", "purplebeans", "broadbeans", "runnerbeans", "chickpeas", "lentils", "edamame", "peanuts", "blackeyedpeas" };
        public static readonly string[] Herbs = { "basil", "mint", "parsley", "coriander", "dill", "chives", "rosemary", "thyme", "sage", "oregano", "lavender" };
        static readonly string[] Veg = Join(Roots, Leafy, Brassicas, Fruiting, Gourds, Legumes);
        static readonly string[] Fruit = Join(new[]{ "strawberry", "blueberry", "raspberry", "watermelon", "cantaloupe", "honeydew", Goods.Item("apple") },
            System.Array.ConvertAll(Berries.All, kind => kind.Item));
        static readonly string[] Grain = { "wheat", "barley", "oats", "rye", "rice", "millet", "sorghum", "buckwheat", "quinoa", "corn", "paintedcorn" };
        static readonly string[] Roast = Join(Roots, new[]{ "pumpkin", "butternut", "acornsquash", "ghostpumpkin" });
        static readonly string[] Dye = { "beet", "redcabbage", "blueberry", "raspberry", "strawberry", "sunflower", "lavender", "chili", "purplebeans" };
        static readonly string[] Tea = { "mint", "basil", "lavender", "thyme", "sage", "rosemary", "coriander", "oregano", Goods.Item("dried_herbs") };
        static readonly string[] Pickle = { "cucumber", "beet", "onion", "redonion", "radish", "carrot", "shallot", "garlic", "okra" };
        static readonly string[] Skewer = { "bellpepper", "yellowpepper", "onion", "redonion", "zucchini", "tomato", "cherrytomato", "eggplant", "pattypan", Goods.Item("mushroom") };
        static readonly string[] SaladTop = { "tomato", "cherrytomato", "goldtomato", "cucumber", "radish", "carrot", "celery", Goods.Item("egg") };
        static readonly string[] Filling = { Goods.Item("cheese"), Goods.Item("egg"), Goods.Item("butter"), "tomato", "lettuce", "cucumber" };
        static readonly string[] PieFruit = Join(Fruit, new[]{ "pumpkin", "butternut" });
        static readonly string[] OmeletteExtra = Join(Herbs, new[]{ "onion", Goods.Item("cheese") });
        static readonly string[] Pressed = Join(Goods.Flowers, Herbs);
        static readonly string[] Pies = { Goods.Item("pie"), Goods.Item("fish_pie") };
        static readonly string[] Mains = { Goods.Item("stew"), Goods.Item("roast_vegetables"), Goods.Item("soup") };
        // What a list of crops is called in a recipe: "3 vegetables" rather than "3 golden turnips or the like".
        static readonly Dictionary<string[], string> named = new Dictionary<string[], string>
        {
            { Veg, "need.vegetables" }, { Fruit, "need.fruit" }, { Grain, "need.grain" }, { Herbs, "need.herbs" }, { Roast, "need.roots" },
            { Dye, "need.dye_plants" }, { Tea, "need.tea" }, { Pickle, "need.pickling" }, { Skewer, "need.skewer" }, { SaladTop, "need.salad" },
            { Filling, "need.filling" }, { Leafy, "need.greens" }, { PieFruit, "need.pie_fruit" }, { OmeletteExtra, "need.omelette" },
            { Pressed, "need.flowers" }, { Pies, "need.pies" }, { Mains, "need.mains" },
        };
        /// <summary>The name of a recipe's list of things, when it has one ("vegetables", "fruit"…).</summary>
        public static string ListName(string[] ids) => ids != null && named.TryGetValue(ids, out string key) ? Lang.T(key) : null;
        static string G(string id) => Goods.Item(id);
        static string[] Join(params string[][] lists) { var all = new List<string>(); foreach (string[] list in lists) all.AddRange(list); return all.ToArray(); }
        static Ingredient N(int count, params string[] ids) => new Ingredient(count, ids);
        static Work W(string id, string output, int amount, float minutes, int fuel, params Ingredient[] needs)
            => new Work { id = id, output = output.Contains(".") ? output : G(output), amount = amount, minutes = minutes, fuel = fuel, needs = needs };

        static readonly Work[] all =
        {
            // The workshop's materials.
            W("plank", "plank", 3, 30, 0, N(2, Items.Wood)),
            W("seasoned_plank", "seasoned_plank", 2, 720, 0, N(2, G("plank"))),
            W("cut_stone", "cut_stone", 1, 20, 0, N(1, Items.Stone)),
            W("tile", "tile", 2, 30, 0, N(1, G("cut_stone"))),
            W("rope", "rope", 1, 20, 0, N(3, Items.Fibre)),
            W("thread", "thread", 1, 30, 0, N(2, Items.Fibre)),
            W("yarn", "yarn", 2, 30, 0, N(1, G("wool"))),
            W("cloth", "cloth", 1, 60, 0, N(3, G("thread"), G("yarn"))),
            W("dye", "dye", 1, 30, 0, N(2, Dye)),
            W("dyed_cloth", "dyed_cloth", 1, 60, 0, N(1, G("cloth")), N(1, G("dye"))),
            W("brick", "brick", 2, 90, 1, N(2, G("clay"))),
            W("clay_pot", "clay_pot", 1, 60, 1, N(2, G("clay"))),
            W("charcoal", "charcoal", 2, 120, 1, N(3, Items.Wood)),
            W("glass_kiln", "glass", 1, 120, 2, N(3, G("sand"))),
            W("glass", "glass", 1, 60, 1, N(2, G("sand"))),
            W("jar", "jar", 2, 30, 1, N(1, G("glass"))),
            W("iron", "iron", 1, 120, 3, N(2, G("ore"))),
            W("nails", "nails", 8, 30, 1, N(1, G("iron"))),
            W("leather", "leather", 1, 720, 0, N(2, "fish.*")),
            W("felt", "felt", 1, 480, 0, N(2, G("wool"))),
            W("strap", "strap", 2, 40, 0, N(1, G("leather")), N(1, G("thread"))),
            W("bowl", "bowl", 1, 45, 0, N(2, Items.Wood)),
            W("carving", "carving", 1, 120, 0, N(3, Items.Wood)),
            W("lamp_oil", "lamp_oil", 1, 60, 0, N(3, "sunflower", "flax", "peanuts")),
            W("flour", "flour", 1, 30, 0, N(2, Grain)),
            new Work { id = "honey", output = G("honey"), amount = 1, minutes = 30, needs = new[]{ N(1, G("honeycomb")) }, also = G("wax"), alsoAmount = 1 },
            W("candle", "candle", 3, 30, 0, N(1, G("wax")), N(1, G("thread"))),
            W("pressed_flowers", "pressed_flowers", 1, 720, 0, N(3, Pressed)),
            // Drying, smoking and preserving.
            W("dried_herbs", "dried_herbs", 1, 360, 0, N(2, Herbs)),
            W("dried_fruit", "dried_fruit", 2, 720, 0, N(3, Fruit)),
            W("dried_mushrooms", "dried_mushrooms", 2, 720, 0, N(3, G("mushroom"))),
            W("smoked_fish", "smoked_fish", 1, 240, 1, N(1, "fish.*")),
            W("jam", "jam", 2, 90, 1, N(3, Fruit), N(1, G("jar"))),
            W("pickles", "pickles", 2, 1440, 0, N(3, Pickle), N(1, G("jar"))),
            W("preserves", "preserves", 2, 90, 1, N(3, Veg), N(1, G("jar"))),
            W("sauerkraut", "sauerkraut", 2, 2880, 0, N(3, "cabbage", "redcabbage", "savoy")),
            W("kimchi", "kimchi", 2, 2880, 0, N(2, "bokchoy", "cabbage", "daikon", "savoy"), N(1, "chili")),
            // Cooking.
            W("grilled_fish", "grilled_fish", 1, 30, 1, N(1, "fish.*")),
            W("baked_potato", "baked_potato", 1, 40, 1, N(1, "potato", "sweetpotato")),
            W("popcorn", "popcorn", 2, 20, 1, N(1, "corn", "paintedcorn")),
            W("skewers", "skewers", 2, 30, 1, N(3, Skewer)),
            W("roast_vegetables", "roast_vegetables", 2, 60, 1, N(3, Roast)),
            W("bread", "bread", 2, 90, 1, N(2, G("flour"))),
            W("pie", "pie", 1, 120, 1, N(1, G("flour")), N(3, PieFruit)),
            W("fish_pie", "fish_pie", 1, 120, 1, N(1, G("flour")), N(1, "fish.*"), N(1, G("milk"))),
            W("soup", "soup", 2, 90, 1, N(3, Veg)),
            W("stew", "stew", 2, 120, 1, N(2, Veg), N(1, "fish.*", G("mushroom"))),
            W("porridge", "porridge", 2, 40, 1, N(2, "oats"), N(1, G("milk"))),
            W("omelette", "omelette", 1, 20, 1, N(2, G("egg")), N(1, OmeletteExtra)),
            W("pancakes", "pancakes", 2, 30, 1, N(1, G("flour")), N(1, G("egg")), N(1, G("milk"))),
            W("salad", "salad", 1, 10, 0, N(2, Leafy), N(1, SaladTop)),
            W("sushi", "sushi", 2, 20, 0, N(1, "rice"), N(1, "fish.*")),
            W("sandwich", "sandwich", 1, 10, 0, N(1, G("bread")), N(1, Filling)),
            W("butter", "butter", 1, 60, 0, N(2, G("milk"))),
            W("cheese", "cheese", 1, 1440, 0, N(3, G("milk"))),
            W("tea", "tea", 2, 20, 1, N(2, Tea)),
            W("tonic", "tonic", 2, 60, 0, N(1, G("dried_herbs")), N(1, G("honey"), G("honeycomb"))),
            W("feast", "feast", 1, 180, 2, N(1, G("bread")), N(1, Pies), N(1, Mains), N(1, G("salad"))),
            // The garden's own.
            W("compost", Fertiliser + "growth", 5, 1440, 0, N(4, "crop.*")),
            W("quality_fertiliser", Fertiliser + "quality", 5, 60, 0, N(1, G("egg")), N(3, Items.Fibre)),
            W("rich_fertiliser", Fertiliser + "rich", 5, 60, 0, N(1, "fish.*"), N(1, G("charcoal")), N(3, Items.Fibre)),
            new Work { id = "seeds", output = "seeds", amount = 3, minutes = 60, needs = new[]{ N(1, "crop.*") }, special = WorkSpecial.Seeds },
            new Work { id = "herb_seeds", output = "seeds", amount = 4, minutes = 30, needs = new[]{ N(1, Herbs) }, special = WorkSpecial.Seeds },
            W("worms", Items.Bait("worm"), 6, 720, 0, N(2, "crop.*")),
            W("produce_crate", "produce_crate", 1, 30, 0, N(8, "crop.*"), N(2, G("plank"))),
        };
        static Dictionary<string, Work> lookup;
        public static IReadOnlyList<Work> All => all;
        public static Work Find(string id)
        {
            if (lookup == null) { lookup = new Dictionary<string, Work>(); foreach (Work work in all) lookup[work.id] = work; }
            return id != null && lookup.TryGetValue(id, out Work found) ? found : null;
        }
        /// <summary>A fertiliser output's mix, if it is one.</summary>
        public static bool IsFertiliser(string output, out FertiliserMix mix)
        {
            mix = FertiliserMix.None;
            if (output == null || !output.StartsWith(Fertiliser, StringComparison.Ordinal)) return false;
            return Enum.TryParse(output.Substring(Fertiliser.Length), true, out mix);
        }
    }
}
