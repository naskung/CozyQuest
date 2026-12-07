using System.Collections.Generic;
using UnityEngine;

namespace CozyQuest
{
    public enum RecipeGroup { Tools, Fishing, Farming, Furniture }
    /// <summary>The tabs of the CRAFT page: the tools, fishing and farming recipes, then the furniture by what it is for
    /// (the furniture for the garden sits under Farming with the fertiliser).</summary>
    public enum CraftCategory { Tools, Fishing, Farming, Storage, Workshop, Cooking, Home, Outdoor, Lighting, Decor, Utility, Advanced }

    /// <summary>What a recipe asks for: so many of any of these (a crop or fish of any quality; "fish.*" is any fish,
    /// "crop.*" any crop).</summary>
    public readonly struct Ingredient
    {
        public readonly string[] ids;
        public readonly int count;
        public Ingredient(int count, params string[] ids) { this.count = count; this.ids = ids; }
        public bool Takes(string key)
        {
            string plain = Items.Plain(key);
            foreach (string id in ids)
                if (plain == id || id == "fish.*" && plain.StartsWith(Items.FishPrefix) || id == "crop.*" && Items.IsCrop(key, out _, out _)) return true;
            return false;
        }
    }

    /// <summary>Something made at the crafting table in the bag: a tool, a bag of fertiliser, or a handful of bait.</summary>
    public sealed class Recipe
    {
        public string id;
        public RecipeGroup group;
        public ToolKind? tool;
        public FertiliserMix mix;
        [Tooltip("A placeable homestead item, or empty for the older tool, bait and fertiliser recipes.")] public string furniture;
        [Tooltip("A weapon (Weapons) made at a bench from what the smith, the carpenter and the bowyer sell.")] public string weapon;
        public string item;
        public int amount = 1;
        public Ingredient[] needs;
        [Tooltip("The tier of bench it must be made near (2 a simple workbench, 3 a carpenter's bench, 4 a joiner's table); 0 anywhere.")]
        public int bench;
        public string NameKey => furniture != null ? "furniture." + furniture : weapon != null ? Weapons.Prefix + weapon : "recipe." + id;
    }

    /// <summary>Every recipe, and making them from what is in the bag.</summary>
    public static class Recipes
    {
        static readonly Recipe[] core =
        {
            new Recipe { id = "rod", group = RecipeGroup.Tools, tool = ToolKind.FishingRod, needs = new[]{ new Ingredient(4, Items.Wood), new Ingredient(6, Items.Fibre) } },
            new Recipe { id = "hammer", group = RecipeGroup.Tools, tool = ToolKind.Hammer, needs = new[]{ new Ingredient(3, Items.Wood), new Ingredient(3, Items.Stone) } },
            new Recipe { id = "hoe", group = RecipeGroup.Tools, tool = ToolKind.Hoe, needs = new[]{ new Ingredient(3, Items.Wood), new Ingredient(2, Items.Stone) } },
            new Recipe { id = "axe", group = RecipeGroup.Tools, tool = ToolKind.Axe, needs = new[]{ new Ingredient(2, Items.Wood), new Ingredient(3, Items.Stone) } },
            new Recipe { id = "sickle", group = RecipeGroup.Tools, tool = ToolKind.Sickle, needs = new[]{ new Ingredient(1, Items.Wood), new Ingredient(2, Items.Stone) } },
            new Recipe { id = "can", group = RecipeGroup.Tools, tool = ToolKind.WateringCan, needs = new[]{ new Ingredient(3, Items.Wood), new Ingredient(4, Items.Stone) } },
            new Recipe { id = "pickaxe", group = RecipeGroup.Tools, tool = ToolKind.Pickaxe, needs = new[]{ new Ingredient(3, Items.Wood), new Ingredient(3, Items.Stone) } },
            new Recipe { id = "shovel", group = RecipeGroup.Tools, tool = ToolKind.Shovel, needs = new[]{ new Ingredient(3, Items.Wood), new Ingredient(2, Items.Stone) } },
            new Recipe { id = "bug_net", group = RecipeGroup.Tools, tool = ToolKind.BugNet, needs = new[]{ new Ingredient(2, Items.Wood), new Ingredient(6, Items.Fibre) } },
            new Recipe { id = "hand_lantern", group = RecipeGroup.Tools, tool = ToolKind.Lantern, needs = new[]{ new Ingredient(1, Items.Wood), new Ingredient(2, Items.Stone), new Ingredient(2, Items.Fibre) } },
            new Recipe { id = "corn_bait", group = RecipeGroup.Fishing, item = Items.Bait("corn"), amount = 5, needs = new[]{ new Ingredient(1, "corn", "paintedcorn") } },
            new Recipe { id = "dough_bait", group = RecipeGroup.Fishing, item = Items.Bait("dough"), amount = 5, needs = new[]{ new Ingredient(2, "wheat", "rye", "barley") } },
            new Recipe { id = "fly_bait", group = RecipeGroup.Fishing, item = Items.Bait("fly"), amount = 5, needs = new[]{ new Ingredient(3, Items.Fibre), new Ingredient(1, Items.Wood) } },
            new Recipe { id = "cut_bait", group = RecipeGroup.Fishing, item = Items.Bait("cut"), amount = 4, needs = new[]{ new Ingredient(1, "fish.minnow", "fish.bleak", "fish.loach") } },
            new Recipe { id = "berry_bait", group = RecipeGroup.Fishing, item = Items.Bait("berry"), amount = 5, needs = new[]{ new Ingredient(2, "strawberry", "blueberry", "raspberry") } },
            new Recipe { id = "glow_bait", group = RecipeGroup.Fishing, item = Items.Bait("glow"), amount = 3, needs = new[]{ new Ingredient(4, Items.Fibre), new Ingredient(1, "sunflower") } },
            // What the bow and the crossbow shoot: arrows fletched with feathers, bolts tipped with iron.
            new Recipe { id = "arrows", group = RecipeGroup.Tools, item = Goods.Item("arrow"), amount = 10, needs = new[]{ new Ingredient(2, Items.Wood), new Ingredient(1, Goods.Item("feather")) } },
            new Recipe { id = "bolts", group = RecipeGroup.Tools, item = Goods.Item("bolt"), amount = 8, bench = 2, needs = new[]{ new Ingredient(1, Goods.Item("plank")), new Ingredient(1, Goods.Item("iron")) } },
            // The weapons (Weapons), at a workbench, from the smith's iron, the carpenter's planks and the tailor's straps.
            Arm("twin_daggers", (2, "iron"), (1, "strap")),
            Arm("sword", (3, "iron"), (1, "plank"), (1, "strap")),
            Arm("hand_axe", (2, "iron"), (2, "plank")),
            Arm("great_sword", (6, "iron"), (1, "seasoned_plank"), (2, "strap")),
            Arm("war_axe", (6, "iron"), (3, "seasoned_plank"), (1, "strap")),
            Arm("war_hammer", (7, "iron"), (3, "seasoned_plank")),
            Arm("spear", (2, "iron"), (4, "plank"), (1, "rope")),
            Arm("bow", (4, "seasoned_plank"), (2, "thread"), (1, "strap")),
            Arm("crossbow", (3, "seasoned_plank"), (2, "iron"), (1, "rope"), (4, "nails")),
            Arm("staff", (4, "seasoned_plank"), (2, "glass"), (2, "dried_herbs")),
            new Recipe { id = "growth", group = RecipeGroup.Farming, mix = FertiliserMix.Growth, amount = 5, needs = new[]{ new Ingredient(8, Items.Fibre) } },
            new Recipe { id = "quality", group = RecipeGroup.Farming, mix = FertiliserMix.Quality, amount = 5, needs = new[]{ new Ingredient(1, "fish.*"), new Ingredient(4, Items.Fibre) } },
        };
        static Recipe Arm(string weapon, params (int count, string good)[] needs) => new Recipe
        {
            id = "weapon_" + weapon, group = RecipeGroup.Tools, weapon = weapon, bench = 2,
            needs = System.Array.ConvertAll(needs, n => new Ingredient(n.count, Goods.Item(n.good))),
        };
        static Recipe[] all;
        /// <summary>The original tools plus the settlement catalogue. The furniture comes through the same recipe
        /// path, but is selected from the bag and placed in the world after it is crafted.</summary>
        public static Recipe[] All
        {
            get
            {
                if (all != null) return all;
                var combined = new List<Recipe>(core.Length + Furnishings.Recipes.Count);
                combined.AddRange(core);
                foreach (Recipe recipe in Furnishings.Recipes) combined.Add(recipe);
                all = combined.ToArray();
                return all;
            }
        }
        public static Recipe Find(string id) { foreach (Recipe r in All) if (r.id == id) return r; return null; }
        /// <summary>Whether a station job is cooking (a spice rack nearby makes it quicker): something to eat or drink.</summary>
        public static bool Cooking(Work work) => work != null && Goods.Is(work.output, out Good good) && good.kind != GoodKind.Material;
        public static CraftCategory CategoryOf(Recipe recipe)
        {
            switch (recipe.group)
            {
                case RecipeGroup.Tools: return CraftCategory.Tools;
                case RecipeGroup.Fishing: return CraftCategory.Fishing;
                case RecipeGroup.Farming: return CraftCategory.Farming;
            }
            FurnitureDefinition furniture = Furnishings.Find(recipe.furniture);
            return furniture == null ? CraftCategory.Advanced : furniture.category switch
            {
                FurnitureCategory.Storage => CraftCategory.Storage, FurnitureCategory.Workshop => CraftCategory.Workshop,
                FurnitureCategory.Cooking => CraftCategory.Cooking, FurnitureCategory.Farming => CraftCategory.Farming,
                FurnitureCategory.Home => CraftCategory.Home, FurnitureCategory.Outdoor => CraftCategory.Outdoor,
                FurnitureCategory.Lighting => CraftCategory.Lighting, FurnitureCategory.Decor => CraftCategory.Decor,
                FurnitureCategory.Utility => CraftCategory.Utility, _ => CraftCategory.Advanced,
            };
        }
        /// <summary>Every recipe in a category, as indices into <see cref="All"/>, in catalogue order.</summary>
        public static List<int> In(CraftCategory category)
        {
            var found = new List<int>();
            for (int i = 0; i < All.Length; i++) if (CategoryOf(All[i]) == category) found.Add(i);
            return found;
        }
        /// <summary>A category's name, from the language files.</summary>
        public static string CategoryName(CraftCategory category) => Lang.T("craft.cat." + category.ToString().ToLowerInvariant());
        /// <summary>What there is to craft with: the bag and the stores within reach of the wanderer.</summary>
        public static Stock StockOf(PlayerBag bag) => bag ? Stock.Round(bag, bag.transform.position) : Stock.Bag(null);
        /// <summary>How many of this the bag and the stores nearby hold, any quality.</summary>
        public static int Have(PlayerBag bag, Ingredient need) => StockOf(bag).Have(need);
        public static bool CanMake(PlayerBag bag, Recipe recipe) => StockOf(bag).Has(recipe.needs) && HasBench(bag, recipe);
        /// <summary>Whether the bench a recipe needs is within six metres.</summary>
        public static bool HasBench(PlayerBag bag, Recipe recipe) => recipe.bench <= 0 || bag && BenchNear(bag.transform.position, recipe.bench);
        public static bool BenchNear(Vector3 at, int tier) => FurnitureWorld.Within(at, 6f, p => p.Use.bench >= tier).Count > 0;
        /// <summary>The bench of a tier, by name.</summary>
        public static string BenchName(int tier) => Furnishings.Name(tier >= 4 ? "joiner_s_table" : tier == 3 ? "carpenter_bench" : "simple_workbench");
        /// <summary>Makes the thing: takes what it needs from the bag (the lowest quality first) and gives it. The reason
        /// it could not, or null.</summary>
        public static string Make(PlayerBag bag, PlayerToolbelt belt, Recipe recipe)
        {
            if (!bag || !belt) return Lang.T("craft.cannot");
            if (!HasBench(bag, recipe)) return Lang.F("craft.needs_bench", BenchName(recipe.bench));
            Stock stock = StockOf(bag);
            if (!stock.Has(recipe.needs)) return Lang.T("craft.missing");
            // A bag item needs room; a tool or fertiliser needs a free slot, unless it piles onto one already carried.
            if (recipe.item != null && bag.Space + Cost(recipe) < recipe.amount) return Lang.T("bag.full");
            if ((recipe.tool.HasValue || recipe.weapon != null) && !belt.HasRoom()) return Lang.T("craft.no_slot");
            stock.TakeAll(recipe.needs);
            if (recipe.weapon != null) belt.GiveWeapon(recipe.weapon);
            else if (recipe.tool.HasValue) belt.Receive(new ToolStack { kind = recipe.tool.Value, amount = recipe.tool == ToolKind.WateringCan ? PlayerToolbelt.CanCapacity : 1 });
            else if (recipe.mix != FertiliserMix.None) belt.GiveFertiliser(recipe.mix, recipe.amount);
            else bag.Add(recipe.item, recipe.amount);
            return null;
        }
        static int Cost(Recipe recipe) { int total = 0; foreach (Ingredient need in recipe.needs) total += need.count; return total; }
    }
}
