using System.Collections.Generic;
using UnityEngine;

namespace CozyQuest
{
    /// <summary>A furnishing's one-off action, when it has one.</summary>
    public enum Special { None, Bench, Dismantle, Sharpen, Wardrobe, Map, Orders, Bounty, Sell, Savings, Mail, Read, Mark, Gate, Bell, Chime, Music,
        Clock, Wash, Bath, Luck, Stars, Survey, Weather, Journal, Table, Remedy, Path, Barrier, Water }
    /// <summary>What a fire or a lamp burns: wood (or charcoal, worth three), lamp oil, candles, or fireflies in a jar.</summary>
    public enum FuelKind { None, Wood, Oil, Candle, Firefly }
    /// <summary>What a piece does for things round it.</summary>
    public enum Area { None, Guard, Pollinate, Shade, Kitchen, Stoke, Saver, Hives, Herd, FeedsFires, FeedsAnimals, Sprinkle, Birds, Insects, Stock }
    /// <summary>The sound a working station or a running feature makes, looped while you are near.</summary>
    public enum LoopSound { None, Fire, Sizzle, Boil, Saw, Chisel, Anvil, Loom, Spinning, Mill, Churn, Chop, Bees, Fountain, MusicBox, Clock, Swing, Waterfall }
    /// <summary>The animals an animal home keeps.</summary>
    public enum Herd { None, Hens, Sheep, Goats, Rabbits }
    /// <summary>What a planter grows: anything, flowers and herbs, climbers, or small leafy things and herbs.</summary>
    public enum Grows { Any, Flowers, Climbers, Small }
    public enum ReadKind { Tips, Stories, Letters }

    /// <summary>What one furnishing is for, beyond standing there: its store, the station recipes it makes, the fuel it
    /// burns, its light, what it produces, what it grows, where to sit or sleep, what it does for things round it, and
    /// how much comfort it adds to beds nearby. Every piece has its own line in <see cref="FurnitureUses.For"/>.</summary>
    public sealed class FurnitureUse
    {
        public string id;
        public Special special;
        public int comfort;
        // A store: so many stacks, of what it keeps; sold at dawn at this rate; shared by all of its kind; kept when picked up.
        public int slots; public Keeps keeps; public float ships; public bool shared, carries;
        // A station: its recipes, fuel, speed and batch (how many of each it makes at once); some only work by day.
        public string[] works; public FuelKind fuel; public float speed = 1f; public int batch = 1; public bool daylight;
        // A crafting bench: the tier of furniture it lets be made nearby.
        public int bench;
        // A light: what it burns (None burns nothing), how far it reaches, how many nights one fuel lasts, lit at dusk by itself.
        public bool light; public FuelKind lightFuel; public float range = 5f; public int nights = 1; public Color colour = new Color(1f, .78f, .48f);
        // A producer: what, every so many days, how many, how many it holds; an animal home's herd eats feed.
        public string produce; public float days = 1f; public int amount = 1; public int cap; public Herd herd;
        // A planter: where the plants stand, what it grows, and how.
        public Vector3[] spots; public Grows grows; public bool anySeason; public float dry = 1f, growth = 1f, scale = 1f; public int extra;
        // Seats (with the way each faces, turned from the piece's front) and a bed's night.
        public Vector3[] seats; public float[] facing; public float restHours; public bool readsSeated;
        // Water for the can: how many fills it holds, and how many hours it takes to gather one.
        public int fills; public float refillHours;
        public Area area; public float radius;
        public Keeps sells; public float rate = 1f;
        public ReadKind reads;
        public float pathSpeed = 1f; public Surface surface;
        public LoopSound loop;

        public bool Store => slots > 0;
        public bool Station => works != null && works.Length > 0;
        public bool Producer => produce != null;
        public bool Planter => spots != null && spots.Length > 0 && seats == null;
        public bool Seat => seats != null && seats.Length > 0;
        public bool Bed => restHours > 0f;
        public bool Water => fills > 0;
        public bool Burns => fuel == FuelKind.Wood || light && lightFuel == FuelKind.Wood;
    }

    public static class FurnitureUses
    {
        static readonly Dictionary<string, FurnitureUse> table = new Dictionary<string, FurnitureUse>();
        /// <summary>The use of a furnishing by id (an empty one for an unknown id).</summary>
        public static FurnitureUse For(string id)
        {
            if (id == null) return new FurnitureUse();
            if (table.TryGetValue(id, out FurnitureUse use)) return use;
            use = Build(id);
            use.id = id;
            table[id] = use;
            return use;
        }
        static Vector3 P(float x, float y, float z) => new Vector3(x, y, z);
        static FurnitureUse Store(int slots, Keeps keeps = Keeps.Anything, int comfort = 0) => new FurnitureUse { slots = slots, keeps = keeps, comfort = comfort };
        static FurnitureUse Make(params string[] works) => new FurnitureUse { works = works };
        static FurnitureUse Do(Special special, int comfort = 0) => new FurnitureUse { special = special, comfort = comfort };
        static FurnitureUse Fire(this FurnitureUse u, float range = 0f, LoopSound loop = LoopSound.Fire)
        { u.fuel = FuelKind.Wood; u.loop = loop; if (range > 0f) { u.light = true; u.lightFuel = FuelKind.Wood; u.range = range; } return u; }
        static FurnitureUse Lamp(FuelKind fuel, float range, int nights = 1, int comfort = 0)
            => new FurnitureUse { light = true, lightFuel = fuel, range = range, nights = nights, comfort = comfort };
        static FurnitureUse Sits(int comfort, params Vector3[] seats) => new FurnitureUse { seats = seats, comfort = comfort };
        static FurnitureUse Grow(Grows grows, float scale, params Vector3[] spots) => new FurnitureUse { spots = spots, grows = grows, scale = scale };
        static FurnitureUse Makes(string produce, float days, int amount, int cap) => new FurnitureUse { produce = produce, days = days, amount = amount, cap = cap };
        static FurnitureUse Keep(Herd herd, string produce, float days, int amount, int cap) => new FurnitureUse { herd = herd, produce = produce, days = days, amount = amount, cap = cap, slots = 1, keeps = Keeps.Feed };
        static FurnitureUse Near(Area area, float radius, int comfort = 0) => new FurnitureUse { area = area, radius = radius, comfort = comfort };
        static FurnitureUse Path(Surface surface, float speed, int comfort = 0) => new FurnitureUse { special = Special.Path, surface = surface, pathSpeed = speed, comfort = comfort };
        static FurnitureUse Sell(Keeps sells, float rate) => new FurnitureUse { special = Special.Sell, sells = sells, rate = rate };
        static FurnitureUse Water(int fills, float refillHours, int comfort = 0) => new FurnitureUse { special = Special.Water, fills = fills, refillHours = refillHours, comfort = comfort };
        static FurnitureUse Loop(this FurnitureUse u, LoopSound loop) { u.loop = loop; return u; }
        static FurnitureUse Comfort(this FurnitureUse u, int comfort) { u.comfort = comfort; return u; }
        static FurnitureUse With(this FurnitureUse u, System.Action<FurnitureUse> change) { change(u); return u; }

        static FurnitureUse Build(string id)
        {
            switch (id)
            {
                // ---- Storage
                case "delivery_crate": return Store(12).With(u => u.ships = 1f);
                case "small_chest": return Store(12);
                case "large_chest": return Store(24);
                case "reinforced_chest": return Store(36);
                case "materials_chest": return Store(30, Keeps.Materials);
                case "seed_chest": return Store(30, Keeps.Seeds);
                case "pantry_cabinet": return Store(24, Keeps.Food, 1);
                case "fishing_tackle_box": return Store(20, Keeps.Fishing);
                case "wardrobe": return Do(Special.Wardrobe, 1);
                case "lockbox": return Do(Special.Savings);
                // ---- Workshop
                case "simple_workbench": return Do(Special.Bench).With(u => u.bench = 2);
                case "carpenter_bench": return Do(Special.Bench).With(u => u.bench = 3);
                case "sawbench": return Make("plank").Loop(LoopSound.Saw);
                case "stonecutter": return Make("cut_stone").Loop(LoopSound.Chisel);
                case "repair_bench": return Do(Special.Dismantle);
                case "loom": return Make("cloth").Loop(LoopSound.Loom);
                case "spinning_wheel": return Make("thread", "yarn", "rope").Loop(LoopSound.Spinning);
                case "dye_table": return Make("dye", "dyed_cloth");
                case "kiln": return Make("brick", "clay_pot", "charcoal", "glass_kiln", "jar").Fire(4f);
                case "small_forge": return Make("iron").Fire(4f).With(u => u.colour = new Color(1f, .55f, .3f));
                // ---- Cooking
                case "campfire": return Make("grilled_fish", "baked_potato", "popcorn").Fire(7f).Comfort(2);
                case "cooking_hearth": return Make("soup", "stew", "porridge").Fire(5f, LoopSound.Boil).Comfort(2);
                case "clay_oven": return Make("bread", "pie", "roast_vegetables").Fire(3f);
                case "iron_range": return Make("omelette", "pancakes", "fish_pie", "stew").Fire(0f, LoopSound.Sizzle).With(u => u.speed = 1.5f);
                case "cooking_pot": return Make("soup", "tea", "porridge", "candle").Fire(0f, LoopSound.Boil);
                case "grill_rack": return Make("grilled_fish", "skewers", "baked_potato").Fire(0f, LoopSound.Sizzle);
                case "prep_table": return Make("salad", "sushi", "sandwich", "flour").Loop(LoopSound.Chop);
                case "drying_rack": return Make("dried_fruit", "dried_mushrooms", "dried_herbs");
                case "smokehouse": return Make("smoked_fish").Fire();
                case "preserving_station": return Make("preserves", "jam", "honey").Fire(0f, LoopSound.Boil);
                // ---- Farming
                case "rain_barrel": return Water(2, 12f);
                case "compost_bin": return Make("compost");
                case "fertiliser_mixer": return Make("rich_fertiliser", "quality_fertiliser").Loop(LoopSound.Churn);
                case "planting_bench": return Grow(Grows.Any, .36f, P(-.5f, .87f, -.05f), P(-.2f, .87f, .05f), P(.1f, .87f, -.05f), P(.4f, .87f, .05f)).With(u => u.anySeason = true);
                case "seed_maker": return Make("seeds").Loop(LoopSound.Mill);
                case "scarecrow": return Near(Area.Guard, 6f);
                case "beehive": return Makes(Goods.Item("honeycomb"), 2f, 1, 4).Loop(LoopSound.Bees).With(u => { u.area = Area.Insects; u.radius = 8f; });
                case "mushroom_log": return Makes(Goods.Item("mushroom"), 2f, 2, 6);
                case "herb_dryer": return Make("dried_herbs", "tea");
                case "flower_press": return Make("pressed_flowers", "dye", "lamp_oil");
                // ---- Home
                case "bedroll": return new FurnitureUse { restHours = 4f };
                case "sturdy_bed": return new FurnitureUse { restHours = 8f, comfort = 2 };
                case "bedside_table": return Store(6, Keeps.Anything, 1);
                case "dining_table": return Do(Special.Table, 2).With(u => u.rate = 1.5f);
                case "dining_chair": return Sits(1, P(0f, .5f, 0f));
                case "long_bench": return Sits(1, P(-.4f, .47f, 0f), P(.4f, .47f, 0f));
                case "sofa": return Sits(3, P(-.37f, .48f, -.06f), P(.37f, .48f, -.06f));
                case "bookshelf": return Do(Special.Read, 3).With(u => u.reads = ReadKind.Tips);
                case "display_shelf": return Store(6, Keeps.Collectibles, 2);
                case "wall_cabinet": return Store(10);
                // ---- Outdoor
                case "wooden_fence": return Do(Special.Barrier);
                case "stone_fence": return Do(Special.Barrier);
                case "wooden_gate": return Do(Special.Gate);
                case "garden_arch": return Grow(Grows.Climbers, .8f, P(-.6f, 0f, -.32f), P(.6f, 0f, -.32f)).Comfort(3);
                case "pergola": return Grow(Grows.Climbers, 1f, P(-.55f, 0f, .55f), P(.55f, 0f, .55f)).Comfort(2);
                case "porch_deck": return Path(Surface.Wood, 1.1f, 2);
                case "wooden_path": return Path(Surface.Wood, 1.2f);
                case "stone_path": return Path(Surface.Stone, 1.25f);
                case "footbridge_kit": return Path(Surface.Wood, 1.2f);
                case "signpost": return Do(Special.Mark);
                // ---- Lighting
                case "woodpile": return Store(40, Keeps.Wood).With(u => { u.area = Area.FeedsFires; u.radius = 6f; });
                case "firewood_rack": return Store(24, Keeps.Wood, 1).With(u => { u.area = Area.FeedsFires; u.radius = 6f; });
                case "indoor_fireplace": return Lamp(FuelKind.Wood, 7f, 1, 5).Loop(LoopSound.Fire);
                case "stone_brazier": return Lamp(FuelKind.Wood, 8f, 1, 1).Loop(LoopSound.Fire).With(u => { u.area = Area.Insects; u.radius = 8f; });
                case "lantern_post": return Lamp(FuelKind.Oil, 8f, 4);
                case "hanging_lantern": return Lamp(FuelKind.Oil, 6f, 3, 1);
                case "candle_chandelier": return Lamp(FuelKind.Candle, 7f, 2, 3);
                case "paper_lamp": return Lamp(FuelKind.Candle, 5f, 2, 2);
                case "outdoor_torch": return Lamp(FuelKind.Wood, 5f, 1).Loop(LoopSound.Fire);
                case "wind_chime": return Do(Special.Chime, 2);
                // ---- Decor
                case "planter_box": return Grow(Grows.Any, .85f, P(-.2f, .37f, 0f), P(.2f, .37f, 0f));
                case "flower_pot": return Grow(Grows.Flowers, .55f, P(0f, .3f, 0f)).Comfort(1);
                case "hanging_basket": return Grow(Grows.Small, .45f, P(0f, 1.21f, -.3f)).Comfort(1);
                case "birdhouse": return Makes(Goods.Item("feather"), 2f, 1, 3).With(u => { u.area = Area.Birds; u.radius = 12f; u.comfort = 1; });
                case "birdbath": return Water(1, 24f, 2).With(u => { u.area = Area.Birds; u.radius = 12f; });
                case "garden_statue": return Near(Area.Birds, 8f, 4);
                case "fountain": return Water(9, 1f, 4).Loop(LoopSound.Fountain);
                case "cloth_rug": return Do(Special.None, 3);
                case "wall_tapestry": return Do(Special.None, 3);
                case "framed_map": return Do(Special.Map, 2);
                // ---- Utility
                case "tool_rack": return Store(6, Keeps.Tools);
                case "tool_cabinet": return Store(12, Keeps.Tools);
                case "coat_stand": return Do(Special.Wardrobe, 1);
                case "wash_basin": return Do(Special.Wash, 1);
                case "clothesline": return Make("dried_fruit", "dried_herbs", "dried_mushrooms").With(u => { u.daylight = true; u.speed = 2f; });
                case "wheelbarrow": return Store(16);
                case "supply_cart": return Store(40, Keeps.Materials);
                case "market_stall": return Sell(Keeps.Anything, 1f);
                case "notice_board": return Do(Special.Orders);
                case "mailbox": return Do(Special.Mail);
                // ---- Advanced
                case "greenhouse_frame": return Grow(Grows.Any, .38f, P(-.45f, .79f, .4f), P(-.15f, .79f, .4f), P(.15f, .79f, .4f), P(.45f, .79f, .4f)).With(u => u.anySeason = true);
                case "root_cellar_shelf": return Store(40, Keeps.Crops);
                case "icebox": return Store(20, Keeps.Food);
                case "water_trough": return Water(4, 6f).With(u => { u.area = Area.Herd; u.radius = 10f; });
                case "feed_trough": return Store(30, Keeps.Feed).With(u => { u.area = Area.FeedsAnimals; u.radius = 10f; });
                case "small_animal_shelter": return Keep(Herd.Rabbits, Workshop.Fertiliser + "growth", 1f, 3, 15);
                case "apiary_shed": return Makes(Goods.Item("honeycomb"), 2f, 2, 8).Loop(LoopSound.Bees).With(u => { u.area = Area.Hives; u.radius = 10f; });
                case "outdoor_kitchen": return Make("grilled_fish", "baked_potato", "skewers", "soup", "salad", "sushi", "sandwich", "tea").Fire(4f, LoopSound.Sizzle).Comfort(1);
                case "map_table": return Do(Special.Map, 1);
                case "settlement_beacon": return Lamp(FuelKind.None, 12f).With(u => { u.special = Special.Mark; u.colour = new Color(1f, .86f, .55f); });
                // ---- Storage, tier 3
                case "stone_strongbox": return Store(30);
                case "travel_trunk": return Store(20).With(u => u.carries = true);
                case "apothecary_cabinet": return Make("tonic", "dried_herbs");
                case "curio_case": return Store(12, Keeps.Collectibles, 3);
                case "wall_locker": return Store(12, Keeps.Tools);
                case "linen_press": return Store(20, Keeps.Cloth);
                case "spice_rack": return Store(12, Keeps.Herbs).With(u => { u.area = Area.Kitchen; u.radius = 6f; });
                case "scroll_cabinet": return Do(Special.Read, 2).With(u => u.reads = ReadKind.Letters);
                case "treasure_chest": return Store(48, Keeps.Anything, 1);
                case "parcel_shelf": return Store(20).With(u => u.ships = 1.15f);
                // ---- Workshop, tier 3
                case "joiner_s_table": return Do(Special.Bench).With(u => u.bench = 4);
                case "wood_lathe": return Make("bowl").Loop(LoopSound.Spinning);
                case "plank_dryer": return Make("seasoned_plank");
                case "carving_station": return Make("carving").Loop(LoopSound.Chisel);
                case "leather_bench": return Make("strap");
                case "tanner_s_rack": return Make("leather", "felt");
                case "mason_s_table": return Make("tile", "cut_stone").Loop(LoopSound.Chisel).With(u => u.speed = 1.5f);
                case "glassblower_table": return Make("glass", "jar").Fire(3f);
                case "metal_anvil": return Make("nails").Fire(0f, LoopSound.Anvil);
                case "tool_sharpening_wheel": return Do(Special.Sharpen);
                // ---- Cooking, tier 3
                case "bread_oven": return Make("bread", "pie").Fire(3f).With(u => u.batch = 2);
                case "soup_kettle": return Make("soup", "stew").Fire(0f, LoopSound.Boil).With(u => u.batch = 2);
                case "tea_station": return Make("tea").Fire(0f, LoopSound.Boil).With(u => u.batch = 2);
                case "fermentation_barrel": return Make("sauerkraut", "kimchi");
                case "cheese_press": return Make("cheese");
                case "flour_mill": return Make("flour", "lamp_oil").Loop(LoopSound.Mill);
                case "butter_churn": return Make("butter").Loop(LoopSound.Churn);
                case "pickling_crock": return Make("pickles");
                case "jam_pot": return Make("jam").Fire(0f, LoopSound.Boil);
                case "cold_pantry": return Store(48, Keeps.Food);
                // ---- Farming, tier 3
                case "potting_table": return Make("herb_seeds");
                case "irrigation_barrel": return Near(Area.Sprinkle, 4.5f);
                case "garden_trellis": return Grow(Grows.Climbers, .8f, P(-.2f, .2f, -.03f), P(.2f, .2f, -.03f)).With(u => u.extra = 1);
                case "orchard_ladder": return Makes(Goods.Item("apple"), 1f, 3, 9);
                case "seedling_tray": return Grow(Grows.Small, .38f, P(-.26f, .78f, 0f), P(0f, .78f, 0f), P(.26f, .78f, 0f)).With(u => u.growth = 1.5f);
                case "worm_farm": return Make("worms");
                case "pollinator_house": return Near(Area.Pollinate, 6f, 1);
                case "garden_shed": return Store(24, Keeps.Tools);
                case "tool_wash_stand": return Water(2, 12f).With(u => u.special = Special.Wash);
                case "harvest_basket": return Store(20, Keeps.Crops);
                // ---- Home, tier 3
                case "canopy_bed": return new FurnitureUse { restHours = 12f, comfort = 4 };
                case "dresser": return Do(Special.Wardrobe, 2);
                case "writing_desk": return Do(Special.Journal, 2);
                case "reading_chair": return Sits(3, P(0f, .55f, -.04f)).With(u => u.readsSeated = true);
                case "window_seat": return Sits(3, P(-.35f, .52f, 0f), P(.35f, .52f, 0f));
                case "round_table": return Do(Special.Table, 2).With(u => u.rate = 1.5f);
                case "tea_table": return Do(Special.Table, 2).With(u => u.rate = 2f);
                case "kitchen_cupboard": return Store(20, Keeps.Food, 1).With(u => { u.area = Area.Stock; u.radius = 6f; });
                case "wall_mirror": return Do(Special.Wardrobe, 1);
                case "laundry_hamper": return Store(12, Keeps.Cloth);
                // ---- Outdoor, tier 4
                case "stone_steps": return Path(Surface.Stone, 1.15f);
                case "hedge_border": return Near(Area.Birds, 8f, 2).With(u => u.special = Special.Barrier);
                case "raised_planter": return Grow(Grows.Any, .65f, P(-.21f, .49f, 0f), P(0f, .49f, 0f), P(.21f, .49f, 0f)).With(u => u.dry = .5f);
                case "garden_pavilion": return Sits(5, P(-.3f, .52f, .5f), P(.3f, .52f, .5f)).With(u => { u.light = true; u.lightFuel = FuelKind.None; u.range = 5f; });
                case "water_channel": return Near(Area.Sprinkle, 3f);
                case "wooden_swing": return Sits(3, P(0f, .54f, 0f)).Loop(LoopSound.Swing);
                case "picnic_table": return Sits(2, P(-.4f, .44f, -.34f), P(.4f, .44f, .34f)).With(u => { u.facing = new[]{ 180f, 0f }; u.special = Special.Table; u.rate = 1.5f; });
                case "stone_seat": return Sits(1, P(-.2f, .5f, 0f), P(.2f, .5f, 0f));
                case "clothes_pole": return Do(Special.Wardrobe);
                case "trail_marker": return Do(Special.Mark);
                // ---- Lighting, tier 4
                case "oil_lamp": return Lamp(FuelKind.Oil, 5f, 3, 1);
                case "wall_sconce": return Lamp(FuelKind.Candle, 5f, 2, 1);
                case "garden_glow_jar": return Lamp(FuelKind.Firefly, 4f, 3, 2).With(u => u.colour = new Color(.8f, 1f, .55f));
                case "hearth_screen": return Near(Area.Saver, 3f, 2);
                case "fire_poker_stand": return Near(Area.Stoke, 3f, 1);
                case "rain_canopy": return Water(3, 8f, 1);
                case "sun_awning": return Near(Area.Shade, 4f, 1);
                case "weather_vane": return Do(Special.Weather);
                case "wind_spinner": return Near(Area.Guard, 4f, 1);
                case "moon_lantern": return Lamp(FuelKind.None, 6f, 1, 2).With(u => u.colour = new Color(.7f, .8f, 1f));
                // ---- Decor, tier 4
                case "painted_planter": return Grow(Grows.Flowers, .6f, P(0f, .41f, 0f)).Comfort(2);
                case "mosaic_fountain": return Water(12, 1f, 6).Loop(LoopSound.Fountain);
                case "carved_totem": return Do(Special.Luck, 2);
                case "flower_cart": return Sell(Keeps.Flowers, 1.25f).Comfort(2);
                case "woven_screen": return Do(Special.Barrier, 2);
                case "ceramic_vase": return Store(1, Keeps.Flowers, 1);
                case "wall_banner": return Do(Special.None, 3);
                case "garden_clock": return Do(Special.Clock, 2).Loop(LoopSound.Clock);
                case "music_box": return Do(Special.Music, 3).Loop(LoopSound.MusicBox);
                case "story_stone": return Do(Special.Read, 1).With(u => u.reads = ReadKind.Stories);
                // ---- Utility, tier 4
                case "trade_counter": return Sell(Keeps.Anything, 1.1f).With(u => u.comfort = 1);
                case "quest_board": return Do(Special.Bounty);
                case "guest_bed": return new FurnitureUse { restHours = 8f, comfort = 2 };
                case "camp_kitchen": return Make("grilled_fish", "baked_potato", "popcorn", "soup", "tea", "porridge").Fire(4f);
                case "first_aid_cabinet": return Do(Special.Remedy, 1);
                case "packing_table": return Make("produce_crate");
                case "survey_tripod": return Do(Special.Survey);
                case "wayfinding_post": return Do(Special.Mark);
                case "supply_depot": return Store(60, Keeps.Materials).With(u => { u.area = Area.Stock; u.radius = 10f; });
                case "community_bell": return Do(Special.Bell);
                // ---- Advanced, tier 4
                case "glass_greenhouse": return Grow(Grows.Any, .5f, P(-.6f, .43f, -.3f), P(0f, .43f, -.3f), P(.6f, .43f, -.3f), P(-.6f, .43f, .3f), P(0f, .43f, .3f), P(.6f, .43f, .3f))
                    .With(u => { u.anySeason = true; u.dry = .5f; });
                case "animal_coop": return Keep(Herd.Hens, Goods.Item("egg"), 1f, 2, 12);
                case "animal_pen": return Keep(Herd.Sheep, Goods.Item("wool"), 2f, 2, 8);
                case "stable_shelter": return Keep(Herd.Goats, Goods.Item("milk"), 1f, 2, 8);
                case "honey_house": return Make("honey", "candle").With(u => { u.area = Area.Hives; u.radius = 12f; });
                case "workshop_pavilion": return Do(Special.Bench, 2).With(u => u.bench = 4);
                case "bathhouse_tub": return Do(Special.Bath, 3);
                case "observatory_table": return Do(Special.Stars, 1);
                case "expedition_chest": return Store(30).With(u => u.shared = true);
                case "grand_hearth": return Make("feast", "stew", "roast_vegetables", "bread").Fire(9f).Comfort(6);
            }
            return new FurnitureUse();
        }
    }
}
