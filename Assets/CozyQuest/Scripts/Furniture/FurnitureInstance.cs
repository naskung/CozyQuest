using System.Collections.Generic;
using UnityEngine;

namespace CozyQuest
{
    /// <summary>Something that does one thing when {Use} is pressed and another when it is held: a placed furnishing is
    /// used with a press and picked up with a hold.</summary>
    public interface IHoldable
    {
        bool CanHold(VillagePlayer player);
        void Hold(VillagePlayer player);
    }

    /// <summary>One placed furnishing, and what it does. {Use} uses it (opens its store or station, sits, sleeps,
    /// lights it, sows or picks its planter, collects what it has made…); holding {Use} picks it up again. Its state is
    /// ticked by <see cref="FurnitureWorld"/> in village minutes and saved with the game.</summary>
    public sealed class FurnitureInstance : MonoBehaviour, IInteractable, IHoldable
    {
        public string id;
        public int turn;
        public FurnitureState state = new FurnitureState();
        FurnitureUse use;
        FurnitureCatalog.Entry look;
        MeshFilter filter;
        Light glow;
        bool shownLit, shownOpen;
        int lastHour = -1;
        float nextCall;
        public FurnitureUse Use => use ??= FurnitureUses.For(id);
        public string Name => Furnishings.Name(id);
        public const float Daybreak = 6f, Dusk = 18.5f;

        public void Begin(FurnitureUse given, FurnitureState saved)
        {
            use = given; state = saved ?? new FurnitureState();
            FurnitureCatalog catalog = FurnitureWorld.Active ? FurnitureWorld.Active.catalog : null;
            look = catalog ? catalog.Find(id) : null;
            filter = GetComponent<MeshFilter>();
            if (Use.light)
            {
                var node = new GameObject("Glow");
                node.transform.SetParent(transform, false);
                node.transform.localPosition = look != null && look.glow != Vector3.zero ? look.glow : Vector3.up * (filter && filter.sharedMesh ? filter.sharedMesh.bounds.max.y * .8f : 1f);
                glow = node.AddComponent<Light>();
                glow.type = LightType.Point; glow.range = Use.range; glow.color = Use.colour; glow.intensity = 1.6f; glow.shadows = LightShadows.None;
                glow.enabled = false;
            }
            if (Use.Water && state.fills == 0 && state.timer == 0f) state.fills = Mathf.Max(1, Use.fills / 2);
            shownLit = !Burning; shownOpen = !state.open;
            Show();
        }

        // ---- What it is doing.
        public Work Job => state.queued > 0 ? Workshop.Find(state.work) : null;
        public bool Working => Job != null;
        public bool Burning => state.burning || Working && Use.fuel == FuelKind.Wood;
        static float Hour => VillageClock.Active ? VillageClock.Active.Hour : 12f;
        public static bool Night { get { float h = Hour; return h >= Dusk || h < Daybreak; } }
        public int ComfortGiven
        {
            get
            {
                int comfort = Use.comfort;
                if (Use.keeps is Keeps.Collectibles or Keeps.Flowers && Use.Store) comfort += Mathf.Min(4, state.box.keys.Count);
                if (Burning && Use.light && Use.lightFuel == FuelKind.Wood) comfort += 2;
                return comfort;
            }
        }
        public CropType Crop => Items.Crops && !string.IsNullOrEmpty(state.crop) ? Items.Crops.Find(state.crop) : null;
        public bool Ripe => state.sown && state.growth >= 1f;

        // ---- {Use} and holding {Use}.
        public string Prompt
        {
            get
            {
                string action = Action();
                string hold = Lang.T("use.hold_pickup");
                return string.IsNullOrEmpty(action) ? hold : action + "   ·   " + hold;
            }
        }
        string Action()
        {
            FurnitureUse u = Use;
            if (u.Station)
            {
                if (state.trayCount > 0) return Lang.F("use.collect", TrayName(state.tray), state.trayCount);
                Work job = Job;
                if (job != null) return Lang.F("use.working", job.Name, Mathf.RoundToInt(state.progress / Mathf.Max(1f, job.minutes) * 100f), state.queued);
                return Lang.F("use.open", Name);
            }
            if (u.herd != Herd.None) return state.stock > 0 ? Lang.F("use.collect", Items.Name(u.produce, null), state.stock) : Lang.F("use.herd", Name, state.box.Total);
            if (u.Producer)
            {
                if (state.stock > 0) return Lang.F("use.collect", Items.Name(u.produce, null), state.stock);
                if (id == "orchard_ladder" && !Homestead.TreeNear(transform.position)) return Lang.T("use.ladder_tree");
                return Lang.F("use.producing", Items.Name(u.produce, null), Mathf.CeilToInt((u.days * 1440f - state.timer) / 60f));
            }
            if (u.Planter) return PlanterPrompt();
            if (u.Store) return Lang.F("use.open", Name);
            if (u.Bed) return Lang.F("use.sleep", FurnitureWorld.Comfort(transform.position));
            if (u.Seat) return Lang.T("use.sit");
            if (u.special == Special.Water || u.Water) return Lang.F(u.special == Special.Wash ? "use.wash_fill" : "use.fill", state.fills);
            if (u.special != Special.None) return Homestead.Prompt(this);
            if (u.light)
            {
                string fuel = u.lightFuel == FuelKind.None ? "" : "  ·  " + Lang.F("use.nights", LightNights);
                return (state.off ? Lang.T("use.light_on") : Lang.T("use.light_off")) + fuel;
            }
            if (u.area != Area.None) return Lang.T("use.area." + u.area.ToString().ToLowerInvariant());
            return u.comfort > 0 ? Lang.F("use.comfort", u.comfort) : null;
        }
        public bool CanInteract(VillagePlayer player) => player && FurnitureWorld.Active && Furnishings.Find(id) != null;
        public void Interact(VillagePlayer player)
        {
            if (!CanInteract(player)) return;
            FurnitureUse u = Use;
            if (u.Station || u.Store || u.herd != Herd.None) { FurnitureWindow.Open(this, player); return; }
            if (u.Producer) { Collect(player); return; }
            if (u.Planter) { UsePlanter(player); return; }
            if (u.Bed) { Homestead.Sleep(this, player); return; }
            if (u.Seat) { Homestead.Sit(this, player); return; }
            if (u.special == Special.Water || u.special == Special.Wash || u.Water) { if (u.special == Special.Wash) Homestead.Act(this, player); else FillCan(player); return; }
            if (u.special != Special.None) { Homestead.Act(this, player); return; }
            if (u.light) { Toggle(player); return; }
            Say(player, Action());
        }
        public bool CanHold(VillagePlayer player) => player && player.Bag && player.Bag.Space > 0 && FurnitureWorld.Active && Furnishings.Find(id) != null;
        /// <summary>Picks it up into the bag, with anything it had made; a store must be empty first (but a travel
        /// trunk packs its contents, and an expedition chest's are shared), a station idle, a planter bare.</summary>
        public void Hold(VillagePlayer player)
        {
            if (!CanHold(player)) return;
            FurnitureUse u = Use;
            string refuse = !state.box.Empty && !u.carries && !u.shared && u.herd == Herd.None ? Lang.F("use.empty_first", state.box.Total)
                : Working ? Lang.T("use.still_working") : state.sown ? Lang.T("use.still_growing") : null;
            if (refuse != null) { Say(player, refuse); VillageSounds.Play(Sfx.Bump, .3f); return; }
            if (state.trayCount > 0) CollectTray(player);
            if (state.stock > 0) Collect(player);
            if (u.herd != Herd.None && !state.box.Empty) foreach (string key in state.box.keys.ToArray()) { int n = state.box.Count(key); player.Bag.Add(key, n); state.box.Take(key, n); }
            string item = Furnishings.Item(id);
            if (player.Bag.Add(item, 1) != 1) return;
            if (u.carries && !state.box.Empty) FurnitureWorld.Active.home.packed.Add(state.box.Copy());
            Homestead.Stand(this);
            FurnitureWorld.Active.Remove(this);
            VillageSounds.Play(Sfx.BagRustle, .5f, 1.02f);
            Say(player, Lang.F("furniture.picked_up", Furnishings.Name(id)));
        }
        /// <summary>What a furnishing (or a meal) did, shown for a moment above the minimap.</summary>
        public static void Say(VillagePlayer player, string text) { if (player && !string.IsNullOrEmpty(text)) player.GetComponent<PlayerToolbelt>()?.Notify(text); }

        // ---- A store.
        /// <summary>The store this piece shows: its own, or the one all expedition chests share.</summary>
        public StoreBox Box => Use.shared && FurnitureWorld.Active ? FurnitureWorld.Active.home.shared : state.box;
        public bool Accepts(string key) => Use.Store && Goods.Takes(Use.keeps, key) && !Goods.KeepsTools(Use.keeps) && !Items.IsFurniture(key, out _);
        /// <summary>Moves a whole stack from the bag in (as much as fits). How many went in.</summary>
        public int Put(PlayerBag bag, string key)
        {
            if (!bag || !Accepts(key)) return 0;
            int moved = Box.Add(key, bag.Count(key), Use.slots);
            if (moved > 0) bag.Take(key, moved);
            return moved;
        }
        /// <summary>Takes a stack out into the bag (as much as fits).</summary>
        public int TakeOut(PlayerBag bag, string key)
        {
            if (!bag) return 0;
            int moved = bag.Add(key, Mathf.Min(Box.Count(key), bag.Space));
            if (moved > 0) Box.Take(key, moved);
            return moved;
        }
        /// <summary>Puts a tool from a quick slot (or, with `stored`, a backpack slot) in a tool store.</summary>
        public bool PutTool(PlayerToolbelt belt, int slot, bool stored)
        {
            ToolStack stack = !belt ? null : stored ? belt.BackpackAt(slot) : belt.StackAt(slot);
            if (stack == null || !Goods.TakesTool(Use.keeps, stack) || Box.tools.Count >= Use.slots) return false;
            Box.tools.Add(SavedStack.From(stored ? belt.TakeStored(slot) : belt.TakeQuick(slot)));
            return true;
        }
        public bool TakeTool(PlayerToolbelt belt, int index)
        {
            if (!belt || index < 0 || index >= Box.tools.Count) return false;
            ToolStack stack = Box.tools[index].ToStack();
            if (stack == null || !belt.Receive(stack)) return false;
            Box.tools.RemoveAt(index);
            return true;
        }

        // ---- A station: jobs, fuel and what it has made.
        public string TrayName(string key) => key != null && key.StartsWith("seeds.") ? Lang.F("work.seeds_of", Items.CropName(key.Substring(6), Items.Crops))
            : Workshop.IsFertiliser(key, out FertiliserMix mix) ? Items.MixName(mix) : Items.Name(key, Items.Crops);
        /// <summary>Why this cannot be started now, or null.</summary>
        public string CannotStart(Work work, int times, Stock stock)
        {
            if (work == null) return Lang.T("craft.cannot");
            if (Working && state.work != work.id) return Lang.T("work.busy");
            if (state.trayCount > 0 && state.tray != OutputKey(work, null)) return Lang.T("work.collect_first");
            if (!stock.Has(work.needs, times)) return Lang.T("craft.missing");
            return null;
        }
        static string OutputKey(Work work, string seedCrop) => work.special == WorkSpecial.Seeds ? (seedCrop != null ? "seeds." + seedCrop : null) : work.output;
        /// <summary>Puts in what `times` of this take and starts (or adds to) the job.</summary>
        public string StartWork(Work work, int times, Stock stock)
        {
            string refused = CannotStart(work, times, stock);
            if (refused != null) return refused;
            List<string> taken = stock.TakeAll(work.needs, times);
            if (work.special == WorkSpecial.Seeds && taken.Count > 0) state.seedCrop = Items.Plain(taken[0]);
            state.work = work.id;
            state.queued += times;
            return null;
        }
        public int FuelValue(string key) => key == Items.Wood ? 1 : key == Goods.Item("charcoal") ? 3 : 0;
        /// <summary>Puts wood (or charcoal) from the bag on the fire, up to twenty.</summary>
        public int AddFuel(PlayerBag bag)
        {
            int added = 0;
            foreach (string key in new[]{ Goods.Item("charcoal"), Items.Wood })
                while (bag && state.fuel < 20 && bag.Count(key) > 0 && bag.Take(key, 1)) { state.fuel += FuelValue(key); added++; }
            return added;
        }
        /// <summary>Burns so much fuel, fetching wood from a woodpile or rack nearby if the fire has too little.</summary>
        bool Burn(int units)
        {
            if (units <= 0) return true;
            if (FurnitureWorld.Near(Area.Saver, transform.position)) units = Mathf.Max(1, units / 2);
            if (state.fuel < units)
                foreach (FurnitureInstance pile in FurnitureWorld.Within(transform.position, 8f, p => p.Use.area == Area.FeedsFires))
                    foreach (string key in new[]{ Goods.Item("charcoal"), Items.Wood })
                        while (state.fuel < units + 4 && pile.state.box.Take(key, 1)) state.fuel += FuelValue(key);
            if (state.fuel < units) return false;
            state.fuel -= units;
            return true;
        }
        void TickWork(float minutes)
        {
            Work job = Job;
            if (job == null) return;
            if (Use.daylight && Night) return;
            string output = OutputKey(job, state.seedCrop);
            if (state.trayCount > 0 && state.tray != output) return;
            if (state.progress <= 0f)
            {
                if (!Burn(job.fuel)) return;
                state.progress = .001f;
            }
            float speed = Use.speed;
            if (FurnitureWorld.Near(Area.Kitchen, transform.position) && Recipes.Cooking(job)) speed *= 1.25f;
            if (Use.fuel == FuelKind.Wood && FurnitureWorld.Near(Area.Stoke, transform.position)) speed *= 1.3f;
            state.progress += minutes * speed;
            if (state.progress < job.minutes) return;
            state.progress = 0f;
            state.queued--;
            state.tray = output; state.trayCount += job.amount * Use.batch;
            if (job.also != null) { state.trayAlso = job.also; state.trayAlsoCount += job.alsoAmount * Use.batch; }
            if (state.queued <= 0) { state.queued = 0; VillageSounds.PlayAt(Sfx.Ding, transform.position, .5f); }
        }
        /// <summary>Everything the station has made, into the bag (fertiliser and seeds to the tool slots).</summary>
        public int CollectTray(VillagePlayer player)
        {
            if (state.trayCount <= 0 || !player) return 0;
            PlayerToolbelt belt = player.GetComponent<PlayerToolbelt>();
            int given = 0;
            if (Workshop.IsFertiliser(state.tray, out FertiliserMix mix)) { if (belt && belt.GiveFertiliser(mix, state.trayCount)) given = state.trayCount; }
            else if (state.tray.StartsWith("seeds.")) { if (belt && belt.GiveSeeds(state.tray.Substring(6), state.trayCount)) given = state.trayCount; }
            else given = player.Bag.Add(state.tray, state.trayCount);
            state.trayCount -= given;
            if (state.trayAlsoCount > 0) { int also = player.Bag.Add(state.trayAlso, state.trayAlsoCount); state.trayAlsoCount -= also; }
            if (given > 0) VillageSounds.Play(Sfx.BagRustle, .6f, 1.1f);
            if (state.trayCount <= 0) { state.trayCount = 0; if (!Working) state.tray = null; }
            return given;
        }

        // ---- What it makes by itself, and animals.
        void TickProduce(float minutes)
        {
            FurnitureUse u = Use;
            float period = Mathf.Max(60f, u.days * 1440f);
            if (u.herd == Herd.None)
            {
                if (state.stock >= u.cap) return;
                float speed = 1f;
                if (id == "beehive") speed += .5f * Mathf.Min(2, FurnitureWorld.Count(Area.Hives, transform.position)) + (Homestead.FlowersNear(transform.position) ? .25f : 0f);
                if (id == "orchard_ladder" && (!Homestead.TreeNear(transform.position) || VillageClock.CurrentSeason is Season.Winter or Season.Spring)) return;
                state.timer += minutes * speed;
                while (state.timer >= period) { state.timer -= period; state.stock = Mathf.Min(u.cap, state.stock + u.amount); }
                return;
            }
            state.timer += minutes;
            while (state.timer >= period)
            {
                state.timer -= period;
                if (!Eat()) continue;
                state.stock = Mathf.Min(u.cap, state.stock + u.amount + (FurnitureWorld.Near(Area.Herd, transform.position) ? 1 : 0));
            }
        }
        /// <summary>The herd eats a day's feed: from its own trough, or a feed trough nearby.</summary>
        bool Eat()
        {
            if (state.box.keys.Count > 0) return state.box.Take(state.box.keys[0], 1);
            foreach (FurnitureInstance trough in FurnitureWorld.Within(transform.position, 12f, p => p.Use.area == Area.FeedsAnimals))
                if (trough.state.box.keys.Count > 0) return trough.state.box.Take(trough.state.box.keys[0], 1);
            return false;
        }
        public int AddFeed(PlayerBag bag)
        {
            int added = 0;
            if (!bag) return 0;
            foreach (string key in new List<string>(bag.Kinds))
            {
                if (!Goods.IsFeed(key)) continue;
                int moved = state.box.Add(key, bag.Count(key), 4);
                if (moved > 0) { bag.Take(key, moved); added += moved; }
            }
            return added;
        }
        public int Collect(VillagePlayer player)
        {
            if (state.stock <= 0 || !player) return 0;
            int given;
            if (Workshop.IsFertiliser(Use.produce, out FertiliserMix mix)) given = player.GetComponent<PlayerToolbelt>()?.GiveFertiliser(mix, state.stock) == true ? state.stock : 0;
            else given = player.Bag.Add(Use.produce, state.stock);
            state.stock -= given;
            if (given > 0) { VillageSounds.Play(Sfx.Harvest, .7f, 1.1f); Say(player, Lang.F("use.collected", Items.Name(Use.produce, null) , given)); }
            else Say(player, Lang.T("bag.full"));
            return given;
        }

        // ---- A lamp or a fire.
        public int LightNights => Use.lightFuel == FuelKind.Wood ? state.fuel : state.nights;
        string FuelKey => Use.lightFuel switch { FuelKind.Oil => Goods.Item("lamp_oil"), FuelKind.Candle => Goods.Item("candle"), FuelKind.Firefly => Items.Bug("firefly"), _ => Items.Wood };
        bool PayNight()
        {
            switch (Use.lightFuel)
            {
                case FuelKind.None: return true;
                case FuelKind.Wood: return Burn(1);
                default: if (state.nights > 0) { state.nights--; return true; } return false;
            }
        }
        /// <summary>Lights it or puts it out. Lighting it loads fuel from the bag first.</summary>
        public void Toggle(VillagePlayer player)
        {
            if (!state.off && state.burning) { state.off = true; state.burning = false; VillageSounds.PlayAt(Sfx.Snuff, transform.position, .6f); Say(player, Lang.F("use.put_out", Name)); return; }
            state.off = false;
            int loaded = 0;
            if (Use.lightFuel == FuelKind.Wood) loaded = AddFuel(player.Bag);
            else if (Use.lightFuel != FuelKind.None)
                while (state.nights < 8 && player.Bag.Count(FuelKey) > 0 && player.Bag.Take(FuelKey, 1)) { state.nights += Use.nights; loaded++; }
            if (Night && !state.burning) state.burning = PayNight();
            if (!state.burning && Use.lightFuel != FuelKind.None && LightNights <= 0) { Say(player, Lang.F("use.needs_fuel", Items.Name(FuelKey, null))); VillageSounds.Play(Sfx.Bump, .3f); return; }
            VillageSounds.PlayAt(Use.lightFuel == FuelKind.Wood ? Sfx.Ignite : Sfx.Lamp, transform.position, .7f);
            Say(player, state.burning ? Lang.F("use.lit", Name) : Lang.F("use.lights_at_dusk", Name, LightNights));
        }
        void TickLight()
        {
            bool night = Night;
            if (night && !state.burning && !state.off && (!Use.Station || Use.lightFuel == FuelKind.Wood)) state.burning = PayNight();
            else if (!night && state.burning) state.burning = false;
        }

        // ---- A planter.
        string PlanterPrompt()
        {
            PlayerToolbelt belt = FindAnyObjectByType<PlayerToolbelt>();
            ToolStack held = belt ? belt.StackAt(belt.SelectedSlot) : null;
            CropType crop = Crop;
            string name = crop != null ? Items.CropName(crop.id, Items.Crops) : "";
            if (!state.sown)
            {
                if (held != null && held.kind == ToolKind.Seeds) return Allows(held.crop) ? Lang.F("use.sow", Items.CropName(held.crop ?? CropCatalog.Default, Items.Crops)) : Lang.T("use.cannot_grow_here");
                return Lang.T("use.planter_" + Use.grows.ToString().ToLowerInvariant());
            }
            if (Ripe) return Lang.F("use.pick", name, Yield());
            string wet = state.moisture <= 0f ? Lang.T("plot.dry") : Lang.F("plot.moisture", Mathf.RoundToInt(state.moisture * 100f));
            if (held != null && held.kind == ToolKind.WateringCan && state.moisture < FarmPlot.WellWatered) return Lang.F("use.water", name, wet);
            return Lang.F("plot.growing", name, Mathf.RoundToInt(state.growth * 100f)) + "  ·  " + wet;
        }
        public bool Allows(string cropId)
        {
            if (string.IsNullOrEmpty(cropId)) cropId = CropCatalog.Default;
            CropGroup? group = Goods.Group(cropId);
            return Use.grows switch
            {
                Grows.Flowers => Goods.IsFlower(cropId) || cropId == "strawberry",
                Grows.Climbers => group == CropGroup.Legumes || cropId is "cucumber" or "tomato" or "cherrytomato" or "goldtomato" or "zucchini" or "pattypan" or "bottlegourd" or "tomatillo",
                Grows.Small => group == CropGroup.Leafy || group == CropGroup.Herbs || cropId is "strawberry" or "radish" or "chili",
                _ => true,
            };
        }
        public int Yield()
        {
            CropType crop = Crop;
            int each = crop != null ? Mathf.Max(1, Mathf.RoundToInt(crop.harvest * .35f)) : 1;
            return each * Use.spots.Length + Use.extra + (FurnitureWorld.Near(Area.Pollinate, transform.position) ? 1 : 0);
        }
        void UsePlanter(VillagePlayer player)
        {
            PlayerToolbelt belt = player.GetComponent<PlayerToolbelt>();
            ToolStack held = belt ? belt.StackAt(belt.SelectedSlot) : null;
            if (!state.sown)
            {
                if (held == null || held.kind != ToolKind.Seeds || held.amount <= 0) { Say(player, Lang.T("use.planter_" + Use.grows.ToString().ToLowerInvariant())); return; }
                string crop = string.IsNullOrEmpty(held.crop) ? CropCatalog.Default : held.crop;
                if (!Allows(crop)) { Say(player, Lang.T("use.cannot_grow_here")); VillageSounds.Play(Sfx.Bump, .3f); return; }
                held.amount--;
                belt.Touch();
                state.crop = crop; state.sown = true; state.growth = 0f; state.dry = 0f;
                VillageSounds.Play(Sfx.Sow);
                Say(player, Lang.F("use.sown", Items.CropName(crop, Items.Crops)));
                return;
            }
            if (Ripe)
            {
                int count = Yield(), stars = Quality();
                string key = Items.Crop(state.crop, stars);
                if (player.Bag.Space < count) { Say(player, Lang.F("plot.bag_full", Items.CropName(state.crop, Items.Crops))); return; }
                player.Bag.Add(key, count);
                VillageSounds.Play(Sfx.Harvest); VillageSounds.PlayLater(Sfx.BagRustle, .25f, .5f);
                Say(player, Lang.F("plot.picked", Items.CropName(state.crop, Items.Crops), count, Items.StarText(stars)));
                state.sown = false; state.growth = 0f; state.moisture = 0f; state.dry = 0f;
                return;
            }
            if (held != null && held.kind == ToolKind.WateringCan)
            {
                if (held.amount <= 0) { Say(player, Lang.T("can.empty")); return; }
                if (state.moisture >= FarmPlot.WellWatered) { Say(player, Lang.T("use.wet_enough")); return; }
                Water();
                held.amount--; belt.Touch();
                VillageSounds.Play(Sfx.Pour, .8f);
                return;
            }
            Say(player, PlanterPrompt());
        }
        public bool Water() { if (!state.sown || Ripe) return false; state.moisture = 1f; return true; }
        int Quality()
        {
            CropType crop = Crop;
            float growTime = crop != null ? crop.growDays * VillageClock.DayLength : 1440f;
            float care = Mathf.Clamp01(1f - state.dry / Mathf.Max(1f, growTime * .5f));
            float score = 1f + 2f * care + (crop != null && (Use.anySeason || crop.InSeason(VillageClock.CurrentSeason)) ? .5f : -1f);
            if (FurnitureWorld.Near(Area.Guard, transform.position)) score += .75f;
            score += Random.Range(-.6f, .6f);
            return Mathf.Clamp(Mathf.RoundToInt(score) + PlayerBuffs.HarvestStars, 1, Items.MaxStars);
        }
        void TickPlants(float minutes)
        {
            if (!state.sown || Ripe) return;
            CropType crop = Crop;
            float growTime = (crop != null ? crop.growDays : 2f) * VillageClock.DayLength / Use.growth;
            if (state.moisture > 0f)
            {
                float season = crop == null || crop.InSeason(VillageClock.CurrentSeason) ? 1f
                    : Use.anySeason ? (VillageClock.CurrentSeason == Season.Winter && Use.dry >= 1f ? .5f : 1f) : VillageClock.CurrentSeason == Season.Winter ? .25f : .5f;
                state.growth = Mathf.Min(1f, state.growth + minutes / Mathf.Max(1f, growTime) * season);
            }
            else state.dry += minutes;
            float dryRate = Use.dry * (FurnitureWorld.Near(Area.Shade, transform.position) ? .6f : 1f);
            state.moisture = Mathf.Max(0f, state.moisture - minutes * dryRate / (60f * VillageClock.CurrentDryHours));
        }

        // ---- Water for the can.
        public void FillCan(VillagePlayer player)
        {
            PlayerToolbelt belt = player.GetComponent<PlayerToolbelt>();
            if (belt == null || belt.Can == null) { Say(player, Lang.T("use.no_can")); return; }
            if (state.fills <= 0) { Say(player, Lang.F("use.no_water", Mathf.RoundToInt(24f / Mathf.Max(1f, Use.refillHours)))); VillageSounds.Play(Sfx.Bump, .3f); return; }
            if (belt.Can.amount >= PlayerToolbelt.CanCapacity) { Say(player, Lang.F("can.full", PlayerToolbelt.CanCapacity)); return; }
            state.fills--;
            belt.FillCan();
        }

        // ---- Time passing.
        public void Tick(float minutes)
        {
            FurnitureUse u = Use;
            if (u.Station) TickWork(minutes);
            if (u.Producer) TickProduce(minutes);
            if (u.Planter) TickPlants(minutes);
            if (u.Water && u.refillHours > 0f && state.fills < u.fills)
            {
                state.timer += minutes;
                while (state.timer >= u.refillHours * 60f) { state.timer -= u.refillHours * 60f; state.fills = Mathf.Min(u.fills, state.fills + 1); }
            }
            if (u.light) TickLight();
        }
        /// <summary>At midnight: sprinklers water what is round them.</summary>
        public void Morning()
        {
            if (Use.area != Area.Sprinkle) return;
            Vector3 at = transform.position;
            MeadowFarming field = FindAnyObjectByType<MeadowFarming>();
            if (field) foreach (FarmPlot plot in field.plots)
                if (plot && plot.gameObject.activeInHierarchy && Vector3.Distance(plot.transform.position, at) <= Use.radius) plot.Water();
            foreach (FurnitureInstance planter in FurnitureWorld.Within(at, Use.radius, p => p.Use.Planter)) planter.Water();
        }

        // ---- How it looks and sounds, every frame.
        public void Show()
        {
            FurnitureUse u = Use;
            if (look != null && filter)
            {
                bool lit = Burning;
                if (u.light || u.Burns)
                {
                    if (lit != shownLit) { shownLit = lit; filter.sharedMesh = lit || !look.alt ? look.mesh : look.alt; if (glow) glow.enabled = lit; }
                }
                else if (u.special == Special.Gate)
                {
                    if (state.open != shownOpen) { shownOpen = state.open; filter.sharedMesh = state.open && look.alt ? look.alt : look.mesh; GetComponent<Collider>().isTrigger = state.open; }
                }
                else if (u.Planter && look.alt && filter.sharedMesh != look.alt) filter.sharedMesh = look.alt;
            }
            if (u.Planter && state.sown) DrawPlants();
            Vector3 at = transform.position;
            bool near = FurnitureAudio.Listener && (FurnitureAudio.Listener.position - at).sqrMagnitude < 18f * 18f;
            if (!near) return;
            bool looping = u.loop switch
            {
                LoopSound.Fire => Burning,
                LoopSound.Bees or LoopSound.Fountain or LoopSound.Clock => true,
                LoopSound.MusicBox => !state.off && state.open,
                LoopSound.Swing => Homestead.Seated == this,
                LoopSound.None => false,
                _ => Working && (!u.daylight || !Night),
            };
            if (looping) FurnitureAudio.Want(at + Vector3.up * .5f, u.loop);
            Sounds(at);
        }
        void Sounds(Vector3 at)
        {
            FurnitureUse u = Use;
            int hour = Mathf.FloorToInt(Hour);
            if (u.special == Special.Clock && lastHour >= 0 && hour != lastHour) VillageSounds.PlayAt(Sfx.ClockChime, at, .7f);
            if (u.herd == Herd.Hens && lastHour >= 0 && hour == 6 && lastHour == 5) VillageSounds.PlayAt(Sfx.Rooster, at, .7f);
            lastHour = hour;
            if (Time.time < nextCall) return;
            nextCall = Time.time + Random.Range(9f, 24f);
            if (u.herd == Herd.Hens && !Night) VillageSounds.PlayAt(Sfx.Hen, at, .55f);
            else if (u.herd == Herd.Sheep && !Night) VillageSounds.PlayAt(Sfx.Sheep, at, .5f);
            else if (u.herd == Herd.Goats && !Night) VillageSounds.PlayAt(Sfx.Goat, at, .5f);
            else if (u.special == Special.Chime && VillageWind.Active && VillageWind.Active.Gust > .45f) VillageSounds.PlayAt(Sfx.Chime, at, .45f);
        }
        static readonly List<Matrix4x4> plantMatrices = new List<Matrix4x4>();
        void DrawPlants()
        {
            CropType crop = Crop;
            FurnitureCatalog catalog = FurnitureWorld.Active ? FurnitureWorld.Active.catalog : null;
            if (crop == null || !catalog || crop.stages == null || crop.stages.Length == 0) return;
            Mesh stage = crop.stages[FarmPlot.StageFor(state.growth, crop.stages.Length)];
            float size = Mathf.Lerp(.22f, 1f, Mathf.SmoothStep(0f, 1f, state.growth)) * Use.scale;
            float swell = Mathf.InverseLerp(.62f, 1f, state.growth);
            var leaves = new RenderParams(catalog.leaves ? catalog.leaves : catalog.material);
            var fruit = new RenderParams(catalog.material);
            for (int i = 0; i < Use.spots.Length; i++)
            {
                Matrix4x4 place = transform.localToWorldMatrix * Matrix4x4.TRS(Use.spots[i], Quaternion.Euler(0f, i * 67f, 0f), Vector3.one * size);
                if (stage) Graphics.RenderMesh(leaves, stage, 0, place);
                if (crop.produce && swell > 0f) Graphics.RenderMesh(fruit, crop.produce, 0, place * Matrix4x4.Scale(Vector3.one * Mathf.Lerp(.3f, 1f, swell)));
            }
        }
    }
}
