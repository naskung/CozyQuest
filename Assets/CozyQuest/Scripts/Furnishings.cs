using System;
using System.Collections.Generic;
using UnityEngine;

namespace CozyQuest
{
    public enum FurnitureCategory { Storage, Workshop, Cooking, Farming, Home, Outdoor, Lighting, Decor, Utility, Advanced }
    public enum FurnitureForm { Crate, Chest, Bench, Fire, Bed, Rack, Barrel, Bin, Scarecrow, Stool, Table, Lantern }

    [Serializable]
    public sealed class FurnitureDefinition
    {
        public string id, title;
        public FurnitureCategory category;
        public FurnitureForm form;
        public int tier;
        public Vector2Int footprint;
        public Ingredient[] needs;
    }

    /// <summary>The first 200 craftable settlement items. They share placement, removal, and persistence instead of
    /// receiving one bespoke script each; detailed interactions are layered onto their categories later.</summary>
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
        public static string Name(string id) => Find(id)?.title ?? id;
        public static string Description(string id)
        {
            FurnitureDefinition definition = Find(id);
            if (definition == null) return "";
            return definition.category switch
            {
                FurnitureCategory.Storage => "Stores and organises settlement supplies.",
                FurnitureCategory.Workshop => "A station for crafting and material work.",
                FurnitureCategory.Cooking => "A station for preparing food.",
                FurnitureCategory.Farming => "Supports a working garden and future harvest systems.",
                FurnitureCategory.Home => "Makes a settlement feel lived in.",
                FurnitureCategory.Outdoor => "Shapes paths, borders, and gathering places.",
                FurnitureCategory.Lighting => "Adds warmth and visibility after dark.",
                FurnitureCategory.Decor => "Adds personality to the place you build.",
                FurnitureCategory.Utility => "Supports the practical life of a settlement.",
                _ => "An advanced homestead project."
            };
        }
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
                        form = Form(category, title), footprint = Footprint(title), needs = Cost(category, tier) });
                }
            }
            all = definitions.ToArray();
            recipes = new Recipe[all.Length];
            for (int i = 0; i < all.Length; i++)
            {
                FurnitureDefinition definition = all[i];
                recipes[i] = new Recipe { id = "furniture_" + definition.id, group = RecipeGroup.Furniture,
                    furniture = definition.id, item = Item(definition.id), needs = definition.needs };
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
        static FurnitureForm Form(FurnitureCategory category, string title)
        {
            if (title.Contains("Chest") || title.Contains("Crate") || title.Contains("Trunk") || title.Contains("Strongbox")) return FurnitureForm.Chest;
            if (title.Contains("Bed")) return FurnitureForm.Bed;
            if (title.Contains("Fire") || title.Contains("Hearth") || title.Contains("Brazier") || title.Contains("Oven")) return FurnitureForm.Fire;
            if (title.Contains("Lantern") || title.Contains("Lamp") || title.Contains("Sconce") || title.Contains("Torch")) return FurnitureForm.Lantern;
            if (title.Contains("Scarecrow")) return FurnitureForm.Scarecrow;
            if (title.Contains("Barrel") || title.Contains("Pot") || title.Contains("Crock") || title.Contains("Vase")) return FurnitureForm.Barrel;
            if (title.Contains("Rack") || title.Contains("Shelf") || title.Contains("Cabinet") || title.Contains("Wardrobe") || title.Contains("Locker")) return FurnitureForm.Rack;
            if (title.Contains("Chair") || title.Contains("Stool") || title.Contains("Seat") || title.Contains("Sofa") || title.Contains("Bench")) return FurnitureForm.Stool;
            if (category == FurnitureCategory.Workshop || title.Contains("Table") || title.Contains("Desk") || title.Contains("Counter")) return FurnitureForm.Table;
            if (category == FurnitureCategory.Farming || title.Contains("Planter") || title.Contains("Trough")) return FurnitureForm.Bin;
            return category == FurnitureCategory.Decor ? FurnitureForm.Crate : FurnitureForm.Bench;
        }
        static Vector2Int Footprint(string title)
        {
            if (title.Contains("Greenhouse") || title.Contains("Shelter") || title.Contains("Pavilion") || title.Contains("Bathhouse") || title.Contains("Kitchen")) return new Vector2Int(2, 2);
            if (title.Contains("Table") || title.Contains("Bench") || title.Contains("Sofa") || title.Contains("Stall") || title.Contains("Cart") || title.Contains("Fence") || title.Contains("Path")) return new Vector2Int(2, 1);
            return Vector2Int.one;
        }
        static Ingredient[] Cost(FurnitureCategory category, int tier)
        {
            int wood = 4 + tier * 2, stone = Mathf.Max(1, tier - 1);
            if (category == FurnitureCategory.Lighting || category == FurnitureCategory.Decor) return new[]{ new Ingredient(wood, Items.Wood), new Ingredient(2 + tier, Items.Fibre) };
            if (category == FurnitureCategory.Farming) return new[]{ new Ingredient(wood, Items.Wood), new Ingredient(2 + tier, Items.Fibre), new Ingredient(stone, Items.Stone) };
            if (category == FurnitureCategory.Cooking || category == FurnitureCategory.Workshop || category == FurnitureCategory.Advanced)
                return new[]{ new Ingredient(wood, Items.Wood), new Ingredient(stone + 2, Items.Stone), new Ingredient(1 + tier, Items.Fibre) };
            return new[]{ new Ingredient(wood, Items.Wood), new Ingredient(stone + 1, Items.Stone) };
        }
    }
}
