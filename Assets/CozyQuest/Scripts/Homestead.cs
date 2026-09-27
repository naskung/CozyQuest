using System.Collections.Generic;
using UnityEngine;

namespace CozyQuest
{
    /// <summary>The one-off things furnishings do: benches open the CRAFT page, wardrobes the wardrobe, maps the map;
    /// beds sleep and seats sit; the notice board takes market orders and the quest board wants a creature; a mailbox
    /// brings a letter each morning, a lockbox keeps savings; a totem, the stars and a sharpening wheel give the day a
    /// good turn; a survey tripod finds a rich spot to dig; a writing desk keeps a journal (saves the game)…</summary>
    public static class Homestead
    {
        public const int Letters = 8, Tips = 10, Stories = 6;
        public static FurnitureInstance Seated { get; private set; }
        static float seatedMinutes;
        static int Today => VillageClock.Active ? VillageClock.Active.DayNumber : 0;
        static HomesteadState Home => FurnitureWorld.Active ? FurnitureWorld.Active.home : null;

        public static string Prompt(FurnitureInstance piece)
        {
            FurnitureUse use = piece.Use;
            HomesteadState home = Home;
            switch (use.special)
            {
                case Special.Bench: return Lang.F("use.bench", use.bench);
                case Special.Dismantle: return Lang.T("use.dismantle");
                case Special.Sharpen: return Lang.T("use.sharpen");
                case Special.Wardrobe: return Lang.T("use.wardrobe");
                case Special.Map: return Lang.T("use.map");
                case Special.Orders: return MarketOrders.Active ? MarketOrders.Active.Prompt : Lang.T("use.orders");
                case Special.Bounty: return home != null && !string.IsNullOrEmpty(home.bounty) ? Lang.F("use.bounty", Items.Name(home.bounty, Items.Crops), home.bountyReward) : Lang.T("use.bounty_none");
                case Special.Sell: return Lang.T("use.sell");
                case Special.Savings: return Lang.F("use.savings", home != null ? home.savings : 0);
                case Special.Mail: return home != null && home.letter >= 0 ? Lang.T("use.mail") : Lang.T("use.mail_none");
                case Special.Read: return Lang.T("use.read");
                case Special.Mark: return piece.id == "wayfinding_post" ? Lang.T("use.wayfinding") : string.IsNullOrEmpty(piece.state.label) ? Lang.T("use.name_it") : Lang.F("use.named", piece.state.label);
                case Special.Gate: return Lang.T(piece.state.open ? "use.gate_close" : "use.gate_open");
                case Special.Bell: return Lang.T("use.bell");
                case Special.Chime: return Lang.T("use.chime");
                case Special.Music: return Lang.T(piece.state.open ? "use.music_stop" : "use.music_play");
                case Special.Clock: return Lang.F("use.clock", VillageClock.Active ? VillageClock.Active.Clock : "");
                case Special.Wash: return piece.id == "tool_wash_stand" ? Lang.F("use.wash_tools", piece.state.fills) : Lang.T("use.wash");
                case Special.Bath: return Lang.T("use.bath");
                case Special.Luck: return piece.state.usedDay == Today ? Lang.T("use.done_today") : Lang.T("use.luck");
                case Special.Stars: return FurnitureInstance.Night ? Lang.T("use.stars") : Lang.T("use.stars_day");
                case Special.Survey: return Lang.T("use.survey");
                case Special.Weather: return Lang.T("use.weather");
                case Special.Journal: return Lang.T("use.journal");
                case Special.Table: return Lang.T("use.table");
                case Special.Remedy: return piece.state.usedDay == Today ? Lang.T("use.done_today") : Lang.T("use.remedy");
                case Special.Path: return Lang.F("use.path", Mathf.RoundToInt((use.pathSpeed - 1f) * 100f));
                case Special.Barrier: return Lang.T("use.barrier");
            }
            return null;
        }

        public static void Act(FurnitureInstance piece, VillagePlayer player)
        {
            FurnitureUse use = piece.Use;
            HomesteadState home = Home;
            PlayerBuffs buffs = PlayerBuffs.Active;
            Vector3 at = piece.transform.position;
            void Say(string text) => FurnitureInstance.Say(player, text);
            bool Once() { if (piece.state.usedDay == Today) { Say(Lang.T("use.done_today")); VillageSounds.Play(Sfx.Bump, .3f); return false; } piece.state.usedDay = Today; return true; }
            switch (use.special)
            {
                case Special.Bench:
                {
                    var bag = Object.FindAnyObjectByType<InventoryWindow>();
                    if (bag) { bag.SetOpen(true); bag.ShowCraft(true); }
                    return;
                }
                case Special.Wardrobe: Object.FindAnyObjectByType<CharacterWindow>()?.SetOpen(true); return;
                case Special.Map: VillageSounds.Play(Sfx.Map, .6f); Object.FindAnyObjectByType<WorldMap>()?.SetOpen(true); return;
                case Special.Orders: if (MarketOrders.Active) MarketOrders.Active.Interact(player); return;
                case Special.Bounty: HandIn(player); return;
                case Special.Dismantle: case Special.Sell: case Special.Savings: case Special.Mail: case Special.Read:
                    FurnitureWindow.Open(piece, player); return;
                case Special.Mark:
                    if (piece.id == "wayfinding_post") { Say(Directions(at)); VillageSounds.Play(Sfx.Map, .5f); return; }
                    FurnitureWindow.Open(piece, player); return;
                case Special.Gate:
                    piece.state.open = !piece.state.open;
                    VillageSounds.PlayAt(piece.state.open ? Sfx.DoorOpen : Sfx.DoorClose, at, .7f, 1.1f);
                    return;
                case Special.Bell:
                {
                    VillageSounds.PlayAt(Sfx.Bell, at, 1f);
                    int gathered = 0;
                    foreach (FurnitureInstance other in FurnitureWorld.Within(at, 20f, p => p.Use.Producer && p.state.stock > 0 && p.Use.herd != Herd.None))
                        gathered += other.Collect(player);
                    Say(gathered > 0 ? Lang.F("use.bell_gathered", gathered) : Lang.T("use.bell_rang"));
                    return;
                }
                case Special.Chime: VillageSounds.PlayAt(Sfx.Chime, at, .8f); return;
                case Special.Music:
                    piece.state.open = !piece.state.open;
                    VillageSounds.PlayAt(Sfx.Latch, at, .5f);
                    Say(Lang.T(piece.state.open ? "use.music_on" : "use.music_off"));
                    return;
                case Special.Clock: Say(Lang.F("use.clock_says", VillageClock.Active ? VillageClock.Active.Clock : "")); VillageSounds.PlayAt(Sfx.ClockChime, at, .6f); return;
                case Special.Wash:
                    if (piece.id == "tool_wash_stand")
                    {
                        if (piece.state.fills <= 0) { Say(Lang.F("use.no_water", 2)); return; }
                        piece.state.fills--;
                        buffs?.Give(Buff.Sharp, 4f);
                        player.GetComponent<PlayerToolbelt>()?.FillCan();
                        VillageSounds.Play(Sfx.Bath, .5f, 1.2f);
                        Say(Lang.F("use.buffed", PlayerBuffs.Name(Buff.Sharp), 4));
                        return;
                    }
                    buffs?.Give(Buff.Fresh, 3f);
                    VillageSounds.Play(Sfx.Bath, .6f, 1.15f);
                    Say(Lang.F("use.buffed", PlayerBuffs.Name(Buff.Fresh), 3));
                    return;
                case Special.Bath:
                {
                    if (piece.state.usedDay == Today) { Say(Lang.T("use.done_today")); return; }
                    Stock stock = Stock.Round(player.Bag, at);
                    var wood = new Ingredient(2, Items.Wood);
                    if (stock.Have(wood) < 2) { Say(Lang.T("use.bath_wood")); VillageSounds.Play(Sfx.Bump, .3f); return; }
                    stock.Take(wood);
                    piece.state.usedDay = Today;
                    buffs?.Give(Buff.Fresh, 8f); buffs?.Give(Buff.Rested, 4f);
                    VillageSounds.PlayAt(Sfx.Bath, at, 1f);
                    Say(Lang.T("use.bathed"));
                    return;
                }
                case Special.Luck:
                    if (!Once()) return;
                    buffs?.Give(Buff.Lucky, 6f); VillageSounds.PlayAt(Sfx.Sparkle, at, .7f);
                    Say(Lang.F("use.buffed", PlayerBuffs.Name(Buff.Lucky), 6));
                    return;
                case Special.Stars:
                    if (!FurnitureInstance.Night) { Say(Lang.T("use.stars_day")); return; }
                    if (!Once()) return;
                    buffs?.Give(Buff.Lucky, 12f); VillageSounds.PlayAt(Sfx.Sparkle, at, .6f, .8f);
                    Say(Lang.T("use.stars_seen"));
                    return;
                case Special.Sharpen:
                    if (!Once()) return;
                    buffs?.Give(Buff.Sharp, 12f); VillageSounds.PlayAt(Sfx.Chisel, at, .8f, 1.4f);
                    Say(Lang.F("use.buffed", PlayerBuffs.Name(Buff.Sharp), 12));
                    return;
                case Special.Remedy:
                    if (!Once()) return;
                    buffs?.Give(Buff.Rested, 3f); VillageSounds.PlayAt(Sfx.Drink, at, .6f);
                    Say(Lang.F("use.buffed", PlayerBuffs.Name(Buff.Rested), 3));
                    return;
                case Special.Survey:
                {
                    if (home == null) return;
                    if (home.digDay != Today) { home.digSpot = DigSpot(at); home.digDay = Today; }
                    VillageSounds.Play(Sfx.Map, .6f);
                    Vector3 to = home.digSpot - player.transform.position;
                    Say(Lang.F("use.survey_found", Mathf.RoundToInt(new Vector2(to.x, to.z).magnitude), Compass(to)));
                    return;
                }
                case Special.Weather:
                {
                    VillageWind wind = VillageWind.Active;
                    float strength = wind ? wind.strength * (.55f + .75f * wind.Gust) : .5f;
                    Vector3 from = wind ? -wind.Heading : Vector3.forward;
                    string breeze = Lang.T(strength < .45f ? "wind.calm" : strength < .9f ? "wind.breeze" : "wind.gusty");
                    Say(Lang.F("use.weather_says", Compass(from), breeze));
                    return;
                }
                case Special.Journal:
                    VillageSounds.Play(Sfx.Write, .7f);
                    Say(SaveGame.Save(SaveGame.AutoSlot) ? Lang.T("use.journal_saved") : Lang.T("craft.cannot"));
                    return;
                case Special.Table:
                {
                    string meal = BestMeal(player.Bag, piece.id == "tea_table");
                    if (meal == null) { Say(Lang.T("use.table_empty")); return; }
                    Eat(player, meal, use.rate);
                    return;
                }
                case Special.Path: case Special.Barrier: Say(Prompt(piece)); return;
            }
        }

        // ---- Eating and drinking.
        /// <summary>The best thing in the bag to eat (or, at a tea table, to drink first): the longest-lasting.</summary>
        public static string BestMeal(PlayerBag bag, bool drinkFirst)
        {
            string best = null; float score = 0f;
            if (bag) foreach (string key in bag.Kinds)
            {
                if (!Goods.Edible(key, out Good good)) continue;
                float s = good.hours + (drinkFirst && good.kind == GoodKind.Drink ? 100f : 0f);
                if (s > score) { score = s; best = key; }
            }
            return best;
        }
        /// <summary>Eats or drinks one: it fills the food and water bars by what it is (PlayerVitals), and a good gives its
        /// buff for its hours (longer, and more filling, at a table). A crop is eaten raw.</summary>
        public static bool Eat(VillagePlayer player, string key, float rate = 1f)
        {
            if (!player || !player.Bag || !Goods.Nourishes(key, out Nutrition meal) || !player.Bag.Take(key, 1)) return false;
            PlayerBuffs buffs = PlayerBuffs.Active;
            float hours = meal.hours * rate;
            bool good = Goods.Is(key, out Good made);
            if (good && made.id == "feast") foreach (Buff buff in new[]{ Buff.WellFed, Buff.Rested, Buff.Lucky, Buff.Fresh }) buffs?.Give(buff, hours);
            else if (hours > 0f) buffs?.Give(meal.buff, hours);
            PlayerVitals.Active?.Nourish(meal, rate);
            VillageSounds.Play(good && made.kind == GoodKind.Drink ? Sfx.Drink : Sfx.Eat, .8f);
            string gives = PlayerVitals.Describe(meal, rate);
            if (hours > 0f) gives += (gives.Length > 0 ? "  ·  " : "") + Lang.F("bag.food_buff", PlayerBuffs.Name(meal.buff), hours.ToString("0.#"));
            FurnitureInstance.Say(player, Lang.F("use.ate", Items.Name(key, null), gives));
            return true;
        }

        // ---- Beds and seats.
        public static void Sleep(FurnitureInstance bed, VillagePlayer player)
        {
            int comfort = FurnitureWorld.Comfort(bed.transform.position);
            float hours = bed.Use.restHours * (1f + comfort / 30f);
            if (!CottageBed.SleepAnywhere(player, hours)) FurnitureInstance.Say(player, Lang.T("craft.cannot"));
        }
        public static void Sit(FurnitureInstance piece, VillagePlayer player)
        {
            if (Seated) { Stand(null); return; }
            FurnitureUse use = piece.Use;
            int best = 0; float nearest = float.MaxValue;
            for (int i = 0; i < use.seats.Length; i++)
            {
                float d = (piece.transform.TransformPoint(use.seats[i]) - player.transform.position).sqrMagnitude;
                if (d < nearest) { nearest = d; best = i; }
            }
            Vector3 seat = piece.transform.TransformPoint(use.seats[best]);
            float yaw = piece.transform.eulerAngles.y + 180f + (use.facing != null && best < use.facing.Length ? use.facing[best] : 0f);
            player.Sit(seat, Quaternion.Euler(0f, yaw, 0f));
            Seated = piece; seatedMinutes = 0f;
            VillageSounds.PlayAt(Sfx.Creak, seat, .5f);
            if (VillageClock.Active) VillageClock.Active.hurry = 6f;
            FurnitureInstance.Say(player, Lang.T("use.seated"));
        }
        /// <summary>Gets up (from this piece, or from any seat when it is null).</summary>
        public static void Stand(FurnitureInstance piece)
        {
            if (!Seated || piece && piece != Seated) return;
            Seated = null;
            if (VillageClock.Active) VillageClock.Active.hurry = 1f;
            Object.FindAnyObjectByType<VillagePlayer>()?.Stand();
        }
        /// <summary>Called by the furniture layer every step: an hour in a comfortable seat rests you, in the reading chair it brings luck.</summary>
        public static void Tick(float minutes)
        {
            if (!Seated) return;
            float before = seatedMinutes;
            seatedMinutes += minutes;
            if (before < 60f && seatedMinutes >= 60f)
            {
                PlayerBuffs buffs = PlayerBuffs.Active;
                if (Seated.Use.readsSeated) buffs?.Give(Buff.Lucky, 3f);
                else if (Seated.Use.comfort >= 3) buffs?.Give(Buff.Rested, 2f);
            }
        }

        // ---- The quest board: a creature the village would like to see.
        public static void NewBounty(HomesteadState home)
        {
            var wanted = new List<string>();
            if (Items.Creatures) foreach (CreatureType type in Items.Creatures.creatures) if (type.group == CreatureGroup.Insect) wanted.Add(Items.Bug(type.id));
            if (Items.Fish) foreach (FishType fish in Items.Fish.fish) wanted.Add(Items.FishPrefix + fish.id);
            if (wanted.Count == 0) return;
            home.bounty = wanted[(home.bountiesDone * 37 + Today * 11) % wanted.Count];
            home.bountyReward = 30 + (home.bountiesDone % 5) * 8;
        }
        static void HandIn(VillagePlayer player)
        {
            HomesteadState home = Home;
            if (home == null) return;
            if (string.IsNullOrEmpty(home.bounty)) NewBounty(home);
            string wanted = home.bounty;
            foreach (string key in new List<string>(player.Bag.Kinds))
            {
                if (Items.Plain(key) != wanted) continue;
                player.Bag.Take(key, 1);
                player.GetComponent<PlayerWallet>()?.Earn(home.bountyReward);
                VillageSounds.Play(Sfx.Coins, .8f);
                FurnitureInstance.Say(player, Lang.F("use.bounty_done", Items.Name(key, Items.Crops), home.bountyReward));
                home.bountiesDone++; home.bounty = null; NewBounty(home);
                return;
            }
            FurnitureInstance.Say(player, Lang.F("use.bounty", Items.Name(wanted, Items.Crops), home.bountyReward));
        }

        // ---- The mailbox.
        public static void PostLetter(HomesteadState home)
        {
            home.letter = home.lettersRead % Letters;
            home.letterDay = Today;
            int roll = (home.lettersRead * 7 + 3) % 6;
            CropType crop = null;
            if (Items.Crops) { var season = new List<CropType>(); foreach (CropType c in Items.Crops.crops) if (c.InSeason(VillageClock.CurrentSeason)) season.Add(c); if (season.Count > 0) crop = season[(home.lettersRead * 13) % season.Count]; }
            switch (roll)
            {
                case 0: home.gift = crop != null ? "seeds." + crop.id : "coins"; home.giftAmount = crop != null ? 5 : 20; break;
                case 1: home.gift = "coins"; home.giftAmount = 15 + home.lettersRead % 4 * 5; break;
                case 2: home.gift = Goods.Item("tea"); home.giftAmount = 2; break;
                case 3: home.gift = Items.Bait("worm"); home.giftAmount = 6; break;
                case 4: home.gift = Goods.Item("candle"); home.giftAmount = 3; break;
                default: home.gift = Goods.Item("apple"); home.giftAmount = 4; break;
            }
        }
        public static string GiftName(HomesteadState home) => home.gift == "coins" ? Lang.F("wallet.price", home.giftAmount)
            : home.gift != null && home.gift.StartsWith("seeds.") ? Lang.F("work.seeds_of", Items.CropName(home.gift.Substring(6), Items.Crops)) + " ×" + home.giftAmount
            : Items.Name(home.gift, Items.Crops) + " ×" + home.giftAmount;
        /// <summary>Reads today's letter and takes what came with it. False when the gift would not fit.</summary>
        public static bool OpenLetter(VillagePlayer player)
        {
            HomesteadState home = Home;
            if (home == null || home.letter < 0) return false;
            bool taken = home.gift == "coins" ? player.GetComponent<PlayerWallet>() != null
                : home.gift.StartsWith("seeds.") ? player.GetComponent<PlayerToolbelt>()?.GiveSeeds(home.gift.Substring(6), home.giftAmount) == true
                : player.Bag.Add(home.gift, home.giftAmount) == home.giftAmount;
            if (!taken) return false;
            if (home.gift == "coins") { player.GetComponent<PlayerWallet>().Earn(home.giftAmount); VillageSounds.Play(Sfx.Coins, .7f); }
            home.letter = -1; home.lettersRead++; home.gift = null;
            return true;
        }

        // ---- Digging where the tripod says.
        static Vector3 DigSpot(Vector3 from)
        {
            MeadowFarming field = Object.FindAnyObjectByType<MeadowFarming>();
            var random = new System.Random(Today * 97 + Mathf.RoundToInt(from.x * 3f + from.z * 7f));
            for (int tries = 0; tries < 40; tries++)
            {
                float angle = (float)random.NextDouble() * Mathf.PI * 2f, distance = 10f + (float)random.NextDouble() * 12f;
                Vector3 spot = from + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * distance;
                if (Physics.Raycast(spot + Vector3.up * 20f, Vector3.down, out RaycastHit hit, 40f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                    && field && field.IsGround(hit.collider)) return hit.point;
            }
            return from + Vector3.forward * 10f;
        }
        /// <summary>A shovel dig: clay and sand turn up in the soil, and the tripod's rich spot gives a buried hoard.</summary>
        public static string Dig(Vector3 at, VillagePlayer player)
        {
            HomesteadState home = Home;
            var found = new List<string>();
            if (home != null && home.digDay == Today && (at - home.digSpot).sqrMagnitude < 2.2f * 2.2f)
            {
                home.digDay = -1;
                int coins = Random.Range(30, 61);
                player.GetComponent<PlayerWallet>()?.Earn(coins);
                player.Bag.Add(Goods.Item("ore"), 2); player.Bag.Add(Goods.Item("clay"), 2);
                VillageSounds.Play(Sfx.Coins, .9f);
                return Lang.F("dig.hoard", coins);
            }
            float roll = Random.value;
            bool nearWater = FishingWater.Distance(at) < 6f;
            if (roll < (nearWater ? .5f : .18f)) { if (player.Bag.Add(Goods.Item("sand"), 2) > 0) found.Add(Items.Name(Goods.Item("sand"), null) + " ×2"); }
            else if (roll < .55f) { if (player.Bag.Add(Goods.Item("clay"), 1) > 0) found.Add(Items.Name(Goods.Item("clay"), null)); }
            return found.Count > 0 ? Lang.F("dig.also", string.Join(", ", found)) : null;
        }
        /// <summary>A rock broken with the pickaxe sometimes holds ore.</summary>
        public static string Ore(PlayerBag bag)
        {
            if (!bag || Random.value > .35f || bag.Add(Goods.Item("ore"), 1) == 0) return null;
            return Lang.T("rock.ore");
        }

        // ---- Finding the way.
        public static string Compass(Vector3 to)
        {
            float angle = Mathf.Repeat(Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg, 360f);
            string[] points = { "n", "ne", "e", "se", "s", "sw", "w", "nw" };
            return Lang.T("dir." + points[Mathf.RoundToInt(angle / 45f) % 8]);
        }
        static string Directions(Vector3 from)
        {
            Vector3 village = Vector3.zero - from;
            string text = Lang.F("use.way_village", Mathf.RoundToInt(new Vector2(village.x, village.z).magnitude), Compass(village));
            BuildWorld world = BuildWorld.Active;
            if (world && world.HasHome)
            {
                Vector3 home = world.HomeSpawn - from;
                text += "   " + Lang.F("use.way_home", Mathf.RoundToInt(new Vector2(home.x, home.z).magnitude), Compass(home));
            }
            return text;
        }
        /// <summary>The named signposts, trail markers and beacons, and the day's digging spot, for the map.</summary>
        public static List<(Vector3 at, string label)> Marks()
        {
            var marks = new List<(Vector3, string)>();
            if (!FurnitureWorld.Active) return marks;
            foreach (FurnitureInstance piece in FurnitureWorld.Active.Placed)
                if (piece && piece.Use.special == CozyQuest.Special.Mark && piece.id != "wayfinding_post")
                    marks.Add((piece.transform.position, string.IsNullOrEmpty(piece.state.label) ? piece.Name : piece.state.label));
            HomesteadState home = Home;
            if (home != null && home.digDay == Today) marks.Add((home.digSpot, Lang.T("map.dig_spot")));
            return marks;
        }

        // ---- What is round a piece.
        public static bool TreeNear(Vector3 at)
        {
            foreach (Collider hit in Physics.OverlapSphere(at, 4f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                if (hit.GetComponentInParent<IChoppable>() is IChoppable tree && !tree.IsStump) return true;
            }
            return false;
        }
        public static bool FlowersNear(Vector3 at)
        {
            foreach (FurnitureInstance planter in FurnitureWorld.Within(at, 8f, p => p.Use.Planter && p.state.sown))
                if (Goods.IsFlower(planter.state.crop)) return true;
            MeadowFarming field = Object.FindAnyObjectByType<MeadowFarming>();
            if (field) foreach (FarmPlot plot in field.plots)
                if (plot && plot.Sown && plot.gameObject.activeInHierarchy && Goods.IsFlower(plot.CropId) && Vector3.Distance(plot.transform.position, at) < 8f) return true;
            return false;
        }
    }
}
