using System;
using System.Collections.Generic;
using UnityEngine;

namespace CozyQuest
{
    public enum FurnitureCategory { Storage, Workshop, Cooking, Farming, Home, Outdoor, Lighting, Decor, Utility, Advanced }

    [Serializable]
    public sealed class FurnitureDefinition
    {
        public string id, title;
        public FurnitureCategory category;
        public int tier;
        public Vector2Int footprint;
        public Ingredient[] needs;
    }

    /// <summary>The first 200 craftable settlement items. They share placement, removal and persistence; what each one
    /// does is its line in <see cref="FurnitureUses"/>. Each has its own model and picture in the
    /// <see cref="FurnitureCatalog"/>; its name is `furniture.{id}` in the language files (the English title here is
    /// only the fallback and the scene object's name). From tier 2 each is made at a bench.</summary>
    public static class Furnishings
    {
        const string Prefix = "furniture.";
        static FurnitureDefinition[] all;
        static Recipe[] recipes;
        static readonly string[][] names =
        {
            new[]{ "Delivery Crate", "Small Chest", "Large Chest", "Reinforced Chest", "Materials Chest", "Seed Chest", "Pantry Cabinet", "Fishing Tackle Box", "Wardrobe", "Lockbox" },
            new[]{ "Simple Workbench", "Carpenter Bench", "Sawbench", "Stonecutter", "Repair Bench", "Loom", "Spinning Wheel", "Dye Table", "Kiln", "Small Forge" },
            new[]{ "Campfire", "Cooking Hearth", "Clay Oven", "Iron Range", "Cooking Pot", "Grill Rack", "Prep Table", "Drying Rack", "Smokehouse", "Preserving Station" },
            new[]{ "Rain Barrel", "Compost Bin", "Fertiliser Mixer", "Planting Bench", "Seed Maker", "Scarecrow", "Beehive", "Mushroom Log", "Herb Dryer", "Flower Press" },
            new[]{ "Bedroll", "Sturdy Bed", "Bedside Table", "Dining Table", "Dining Chair", "Long Bench", "Sofa", "Bookshelf", "Display Shelf", "Wall Cabinet" },
            new[]{ "Wooden Fence", "Stone Fence", "Wooden Gate", "Garden Arch", "Pergola", "Porch Deck", "Wooden Path", "Stone Path", "Footbridge Kit", "Signpost" },
            new[]{ "Woodpile", "Firewood Rack", "Indoor Fireplace", "Stone Brazier", "Lantern Post", "Hanging Lantern", "Candle Chandelier", "Paper Lamp", "Outdoor Torch", "Wind Chime" },
            new[]{ "Planter Box", "Flower Pot", "Hanging Basket", "Birdhouse", "Birdbath", "Garden Statue", "Fountain", "Cloth Rug", "Wall Tapestry", "Framed Map" },
            new[]{ "Tool Rack", "Tool Cabinet", "Coat Stand", "Wash Basin", "Clothesline", "Wheelbarrow", "Supply Cart", "Market Stall", "Notice Board", "Mailbox" },
            new[]{ "Greenhouse Frame", "Root Cellar Shelf", "Icebox", "Water Trough", "Feed Trough", "Small Animal Shelter", "Apiary Shed", "Outdoor Kitchen", "Map Table", "Settlement Beacon" },
            new[]{ "Stone Strongbox", "Travel Trunk", "Apothecary Cabinet", "Curio Case", "Wall Locker", "Linen Press", "Spice Rack", "Scroll Cabinet", "Treasure Chest", "Parcel Shelf" },
            new[]{ "Joiner's Table", "Wood Lathe", "Plank Dryer", "Carving Station", "Leather Bench", "Tanner's Rack", "Mason's Table", "Glassblower Table", "Metal Anvil", "Tool Sharpening Wheel" },
            new[]{ "Bread Oven", "Soup Kettle", "Tea Station", "Fermentation Barrel", "Cheese Press", "Flour Mill", "Butter Churn", "Pickling Crock", "Jam Pot", "Cold Pantry" },
            new[]{ "Potting Table", "Irrigation Barrel", "Garden Trellis", "Orchard Ladder", "Seedling Tray", "Worm Farm", "Pollinator House", "Garden Shed", "Tool Wash Stand", "Harvest Basket" },
            new[]{ "Canopy Bed", "Dresser", "Writing Desk", "Reading Chair", "Window Seat", "Round Table", "Tea Table", "Kitchen Cupboard", "Wall Mirror", "Laundry Hamper" },
            new[]{ "Stone Steps", "Hedge Border", "Raised Planter", "Garden Pavilion", "Water Channel", "Wooden Swing", "Picnic Table", "Stone Seat", "Clothes Pole", "Trail Marker" },
            new[]{ "Oil Lamp", "Wall Sconce", "Garden Glow Jar", "Hearth Screen", "Fire Poker Stand", "Rain Canopy", "Sun Awning", "Weather Vane", "Wind Spinner", "Moon Lantern" },
            new[]{ "Painted Planter", "Mosaic Fountain", "Carved Totem", "Flower Cart", "Woven Screen", "Ceramic Vase", "Wall Banner", "Garden Clock", "Music Box", "Story Stone" },
            new[]{ "Trade Counter", "Quest Board", "Guest Bed", "Camp Kitchen", "First Aid Cabinet", "Packing Table", "Survey Tripod", "Wayfinding Post", "Supply Depot", "Community Bell" },
            new[]{ "Glass Greenhouse", "Animal Coop", "Animal Pen", "Stable Shelter", "Honey House", "Workshop Pavilion", "Bathhouse Tub", "Observatory Table", "Expedition Chest", "Grand Hearth" }
        };

        public static IReadOnlyList<FurnitureDefinition> All { get { Ensure(); return all; } }
        public static IReadOnlyList<Recipe> Recipes { get { Ensure(); return recipes; } }
        public static string Item(string id) => Prefix + id;
        public static bool IsItem(string item, out string id)
        {
            id = item != null && item.StartsWith(Prefix, StringComparison.Ordinal) ? item.Substring(Prefix.Length) : null;
            return id != null && Find(id) != null;
        }
        public static FurnitureDefinition Find(string id)
        {
            Ensure();
            foreach (FurnitureDefinition definition in all) if (definition.id == id) return definition;
            return null;
        }
        public static string Name(string id) => Lang.T(Prefix + id, Find(id)?.title ?? id);
        /// <summary>What it is for: what it keeps, makes, burns, grows or does (<see cref="FurnitureText"/>).</summary>
        public static string Description(string id) => Find(id) == null ? "" : FurnitureText.About(id);
        static void Ensure()
        {
            if (all != null) return;
            var definitions = new List<FurnitureDefinition>(200);
            for (int group = 0; group < names.Length; group++)
            {
                FurnitureCategory category = (FurnitureCategory)(group % 10);
                int tier = group / 5 + 1;
                foreach (string title in names[group])
                {
                    string id = Id(title);
                    definitions.Add(new FurnitureDefinition { id = id, title = title, category = category, tier = tier,
                        footprint = Footprint(title), needs = Cost(category, tier) });
                }
            }
            all = definitions.ToArray();
            recipes = new Recipe[all.Length];
            for (int i = 0; i < all.Length; i++)
            {
                FurnitureDefinition definition = all[i];
                recipes[i] = new Recipe { id = "furniture_" + definition.id, group = RecipeGroup.Furniture,
                    furniture = definition.id, item = Item(definition.id), needs = definition.needs, bench = definition.tier >= 2 ? definition.tier : 0 };
            }
        }
        static string Id(string title)
        {
            var chars = new List<char>(title.Length);
            bool underscore = false;
            foreach (char raw in title.ToLowerInvariant())
            {
                if (raw >= 'a' && raw <= 'z') { chars.Add(raw); underscore = false; }
                else if (!underscore) { chars.Add('_'); underscore = true; }
            }
            if (chars.Count > 0 && chars[chars.Count - 1] == '_') chars.RemoveAt(chars.Count - 1);
            return new string(chars.ToArray());
        }
        // Metres of ground each takes (x across its front, z front to back); anything not listed takes one square.
        static readonly Dictionary<string, Vector2Int> sizes = Sizes();
        static Dictionary<string, Vector2Int> Sizes()
        {
            var wide = new Vector2Int(2, 1); var deep = new Vector2Int(1, 2); var big = new Vector2Int(2, 2);
            var table = new Dictionary<string, Vector2Int>();
            foreach (string id in new[]{ "simple_workbench", "carpenter_bench", "repair_bench", "dye_table", "prep_table", "planting_bench", "dining_table", "long_bench",
                "sofa", "wooden_fence", "stone_fence", "wooden_gate", "garden_arch", "wooden_path", "stone_path", "footbridge_kit", "cooking_hearth", "indoor_fireplace",
                "clothesline", "supply_cart", "market_stall", "joiner_s_table", "leather_bench", "mason_s_table", "potting_table", "window_seat", "hedge_border",
                "water_channel", "wooden_swing", "picnic_table", "rain_canopy", "sun_awning", "flower_cart", "trade_counter", "packing_table", "grand_hearth", "feed_trough", "water_trough" })
                table[id] = wide;
            foreach (string id in new[]{ "bedroll", "sturdy_bed", "canopy_bed", "guest_bed", "wheelbarrow" }) table[id] = deep;
            foreach (string id in new[]{ "pergola", "porch_deck", "greenhouse_frame", "small_animal_shelter", "apiary_shed", "outdoor_kitchen", "garden_shed", "garden_pavilion",
                "camp_kitchen", "glass_greenhouse", "animal_coop", "animal_pen", "stable_shelter", "honey_house", "workshop_pavilion", "bathhouse_tub" })
                table[id] = big;
            return table;
        }
        static Vector2Int Footprint(string title) => sizes.TryGetValue(Id(title), out Vector2Int size) ? size : Vector2Int.one;
        // Wood, stone and fibre for the first tier; the later tiers also take what the workshop makes: planks, then
        // their category's own material (nails for storage, bricks for cooking, glass for lamps…), then a finer one.
        static Ingredient[] Cost(FurnitureCategory category, int tier)
        {
            int wood = 4 + tier * 2, stone = Mathf.Max(1, tier - 1);
            var needs = new List<Ingredient>();
            if (category == FurnitureCategory.Lighting || category == FurnitureCategory.Decor) { needs.Add(new Ingredient(wood, Items.Wood)); needs.Add(new Ingredient(2 + tier, Items.Fibre)); }
            else if (category == FurnitureCategory.Farming) { needs.Add(new Ingredient(wood, Items.Wood)); needs.Add(new Ingredient(2 + tier, Items.Fibre)); needs.Add(new Ingredient(stone, Items.Stone)); }
            else if (category == FurnitureCategory.Cooking || category == FurnitureCategory.Workshop || category == FurnitureCategory.Advanced)
            { needs.Add(new Ingredient(wood, Items.Wood)); needs.Add(new Ingredient(stone + 2, Items.Stone)); needs.Add(new Ingredient(1 + tier, Items.Fibre)); }
            else { needs.Add(new Ingredient(wood, Items.Wood)); needs.Add(new Ingredient(stone + 1, Items.Stone)); }
            if (tier >= 2) needs.Add(new Ingredient(2 + tier, Goods.Item("plank")));
            if (tier >= 3) needs.Add(new Ingredient(2, Goods.Item(First(category))));
            if (tier >= 4) needs.Add(new Ingredient(2, Goods.Item(Second(category))));
            return needs.ToArray();
        }
        static string First(FurnitureCategory category) => category switch
        {
            FurnitureCategory.Storage => "nails", FurnitureCategory.Workshop => "iron", FurnitureCategory.Cooking => "brick", FurnitureCategory.Farming => "rope",
            FurnitureCategory.Home => "cloth", FurnitureCategory.Outdoor => "cut_stone", FurnitureCategory.Lighting => "glass", FurnitureCategory.Decor => "dye",
            FurnitureCategory.Utility => "rope", _ => "glass",
        };
        static string Second(FurnitureCategory category) => category switch
        {
            FurnitureCategory.Outdoor => "tile", FurnitureCategory.Lighting => "iron", FurnitureCategory.Decor => "dyed_cloth", FurnitureCategory.Utility => "nails", _ => "iron",
        };
    }
}
