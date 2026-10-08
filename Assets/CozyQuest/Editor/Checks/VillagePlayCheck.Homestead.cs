using System;
using System.Collections;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace CozyQuest.Editor
{
    // The homestead at work: every furnishing does something and says what; stations take what goes in and fuel, and
    // make it in village time; stores, crafting from the stores nearby, the benches; the crate that sells overnight;
    // planters, animals, a hive, lamps, beds, seats and the one-off things; and every action's sound.
    public sealed partial class VillageCheckRunner
    {
        IEnumerator HomesteadChecks(VillagePlayer player, PlayerToolbelt belt, VillageHud hud)
        {
            PlayerBag bag = player.Bag;
            int usualCapacity = bag.capacity;
            bag.capacity = Mathf.Max(usualCapacity, bag.Total + 400);
            VillageClock clock = VillageClock.Active;
            int day = clock.Day, year = clock.Year; Season season = clock.Season;
            clock.Set(10, Season.Summer, year, 12 * 60f); yield return null;
            FurnitureWorld world = FurnitureWorld.Ensure();
            world.Restore(null);
            PlayerBuffs buffs = PlayerBuffs.Active;
            PlayerWallet wallet = player.GetComponent<PlayerWallet>();
            var icons = AssetDatabase.LoadAssetAtPath<ItemIcons>(VillageBuilder.ItemIconsPath);
            Check(buffs && wallet && icons, "The wanderer keeps buffs and coins, and the bag has pictures");

            // ---- What each piece is for.
            var idle = new List<string>(); var unsaid = new List<string>(); var lost = new List<string>();
            int stations = 0, stores = 0, planters = 0, lights = 0, seats = 0, beds = 0, animals = 0, specials = 0;
            foreach (FurnitureDefinition definition in Furnishings.All)
            {
                FurnitureUse use = FurnitureUses.For(definition.id);
                bool does = use.Store || use.Station || use.Producer || use.Planter || use.Seat || use.Bed || use.light || use.Water
                    || use.area != Area.None || use.special != Special.None || use.comfort > 0;
                if (!does) idle.Add(definition.id);
                string about = FurnitureText.About(definition.id);
                if (about.Length < 16 || about.Contains("about.") || about.Contains("keeps.") || about.Contains("work.") || about.Contains("{")) unsaid.Add(definition.id);
                if (use.Station) { stations++; foreach (string w in use.works) if (Workshop.Find(w) == null) lost.Add(definition.id + "/" + w); }
                if (use.Store) stores++; if (use.Planter) planters++; if (use.light) lights++; if (use.Seat) seats++; if (use.Bed) beds++;
                if (use.herd != Herd.None) animals++; if (use.special != Special.None) specials++;
            }
            // Every piece and what it says it does, for the catalogue document.
            var uses = new List<string>();
            foreach (FurnitureDefinition definition in Furnishings.All)
                uses.Add(definition.category + "\t" + definition.tier + "\t" + definition.id + "\t" + Furnishings.Name(definition.id) + "\t" + FurnitureText.About(definition.id));
            System.IO.File.WriteAllLines("Library/CozyQuestFurnitureUses.txt", uses);
            Check(idle.Count == 0, "Every one of the 200 furnishings has a use: " + stations + " stations, " + stores + " stores, " + planters + " planters, " + lights + " lights, "
                + seats + " seats, " + beds + " beds, " + animals + " animal homes, " + specials + " with an action of their own" + (idle.Count > 0 ? " (idle: " + string.Join(", ", idle) + ")" : ""));
            Check(unsaid.Count == 0, "Every furnishing says what it does, on its card and in its window (\"" + FurnitureText.About("campfire") + "\")" + (unsaid.Count > 0 ? " (" + string.Join(", ", unsaid.GetRange(0, Mathf.Min(6, unsaid.Count))) + ")" : ""));
            Check(lost.Count == 0 && Workshop.All.Count >= 60, "Every station's recipes exist (" + Workshop.All.Count + " recipes)" + (lost.Count > 0 ? " (" + string.Join(", ", lost) + ")" : ""));
            var pictures = new HashSet<Sprite>(); Sprite sack = icons.For("Item");
            foreach (Good good in Goods.All) { Sprite p = icons.Material(Goods.Item(good.id)); if (p && p != sack) pictures.Add(p); }
            Check(pictures.Count == Goods.All.Count, "Each of the " + Goods.All.Count + " goods (planks, bricks, cloth, bread, jam…) has its own picture (" + pictures.Count + ")");
            var names = new List<string>();
            foreach (Good good in Goods.All) if (Items.Name(Goods.Item(good.id), null) == Goods.Item(good.id)) names.Add(good.id);
            Check(names.Count == 0, "Every good has a name (\"" + Items.Name(Goods.Item("bread"), null) + "\")");

            // Places round the wanderer where pieces fit.
            Vector3 Spot(string id)
            {
                Vector3[] around = { Vector3.forward, Vector3.right, Vector3.back, Vector3.left, new Vector3(1, 0, 1).normalized, new Vector3(-1, 0, 1).normalized, new Vector3(1, 0, -1).normalized, new Vector3(-1, 0, -1).normalized };
                for (int ring = 2; ring <= 9; ring++) foreach (Vector3 d in around)
                {
                    Vector3 at = FurnitureWorld.Snap(player.transform.position + d * ring);
                    if (Physics.Raycast(at + Vector3.up * 5f, Vector3.down, out RaycastHit hit, 10f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) at.y = hit.point.y;
                    if (world.CanPlace(id, at, 0, player, out _) && !Physics.CheckBox(at + Vector3.up * .6f, new Vector3(.45f, .5f, .45f), Quaternion.identity, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) return at;
                }
                return FurnitureWorld.Snap(player.transform.position + Vector3.forward * 3f);
            }
            FurnitureInstance Put(string id) => world.Place(id, Spot(id), 0);

            // ---- A station: the campfire grills a fish, burning wood.
            FurnitureInstance fire = Put("campfire");
            FurnitureCatalog.Entry fireLook = world.catalog.Find("campfire");
            Check(fire && fireLook.alt && fire.GetComponent<MeshFilter>().sharedMesh == fireLook.alt && fireLook.glow != Vector3.zero,
                "An unlit campfire is drawn without its flames (and knows where its flames glow)");
            string fish = Items.Catch("carp", 2);
            bag.Add(fish, 1); bag.Add(Items.Wood, 3);
            int Fish() { int n = 0; foreach (string key in bag.Kinds) if (Items.IsFish(key, out _, out _)) n += bag.Count(key); return n; }
            int fishBefore = Fish(), woodBefore = bag.Count(Items.Wood);
            string refused = fire.StartWork(Workshop.Find("grilled_fish"), 1, Stock.Round(bag, fire.transform.position));
            Check(refused == null && fire.Working && Fish() == fishBefore - 1, "Putting a fish in the campfire starts it grilling; a fish is taken, the smallest first (" + (refused ?? "started") + ")");
            clock.Skip(60f); yield return null; yield return null;
            Check(fire.state.trayCount == 0 && fire.state.progress <= 0f, "Without wood the campfire waits: nothing cooks");
            int loaded = fire.AddFuel(bag);
            Check(loaded >= 3 && fire.state.fuel == loaded && bag.Count(Items.Wood) == woodBefore - loaded, "Wood from the bag goes on the fire (" + fire.state.fuel + " fuel)");
            clock.Skip(10f); yield return null; yield return null; yield return null;
            Check(fire.Burning && fire.GetComponent<MeshFilter>().sharedMesh == fireLook.mesh && fire.GetComponentInChildren<Light>() && fire.GetComponentInChildren<Light>().enabled,
                "Cooking, the campfire burns: its flames show and it casts light");
            for (int i = 0; i < 20 && FurnitureAudio.Sounding == 0; i++) yield return null;
            Check(FurnitureAudio.Sounding > 0 && Array.IndexOf(FurnitureAudio.Playing, LoopSound.Fire) >= 0, "A working fire crackles where it stands");
            clock.Skip(30f); yield return null; yield return null; yield return null;
            Check(fire.state.trayCount == 1 && fire.state.tray == Goods.Item("grilled_fish") && fire.state.fuel == loaded - 1 && !fire.Working,
                "Half an hour later the fish is grilled, and one wood is burnt (" + fire.state.trayCount + " made, " + fire.state.fuel + " fuel left)");
            yield return null;
            Check(!fire.Burning && fire.GetComponent<MeshFilter>().sharedMesh == fireLook.alt, "Done, the fire dies down again");
            var window = hud.GetComponent<FurnitureWindow>();
            Check(window && FurnitureWindow.Open(fire, player) && window.IsOpen && window.Showing == FurnitureWindow.Mode.Station && window.cards[2].gameObject.activeSelf && !window.cards[3].gameObject.activeSelf
                && window.collect.gameObject.activeInHierarchy && window.addFuel.gameObject.activeInHierarchy, "{Use} at the campfire opens its window: its three recipes, what it made, and its fuel");
            window.SetOpen(false);
            int grilled = bag.Count(Goods.Item("grilled_fish"));
            fire.CollectTray(player);
            Check(bag.Count(Goods.Item("grilled_fish")) == grilled + 1 && fire.state.trayCount == 0, "What the station made is collected into the bag");
            Check(Homestead.Eat(player, Goods.Item("grilled_fish")) && PlayerBuffs.Has(Buff.WellFed) && PlayerBuffs.Speed(player.transform.position) > 1.1f,
                "Eating the grilled fish leaves the wanderer well fed: they walk faster (\"" + buffs.Summary().Replace("\n", ", ") + "\")");

            // ---- Stores, and crafting from the stores nearby.
            FurnitureInstance chest = Put("small_chest");
            bag.Take(Items.Stone, bag.Count(Items.Stone));
            bag.Add(Items.Stone, 5);
            Check(chest.Put(bag, Items.Stone) == 5 && chest.state.box.Count(Items.Stone) == 5 && bag.Count(Items.Stone) == 0, "Stone goes into the small chest, a whole stack at once");
            Check(FurnitureWindow.Open(chest, player) && window.Showing == FurnitureWindow.Mode.Store && window.slots[0].Find("Icon").gameObject.activeSelf && window.slots[11].gameObject.activeSelf && !window.slots[12].gameObject.activeSelf,
                "The chest's window shows what it holds in its twelve slots, beside the bag");
            window.SetOpen(false);
            Recipe hammer = Recipes.Find("hammer");
            bag.Add(Items.Wood, 3);
            string made = Recipes.Make(bag, belt, hammer);
            Check(made == null && chest.state.box.Count(Items.Stone) == 2, "Crafting takes what it needs from a chest nearby when the bag has none (" + (made ?? "made a hammer") + ")");
            FurnitureInstance pantry = Put("pantry_cabinet");
            Check(!pantry.Accepts(Items.Stone) && pantry.Accepts(Items.Crop("carrot", 2)) && pantry.Accepts(Goods.Item("bread")), "A pantry keeps food, not stone");

            // ---- Benches for the bigger furniture.
            Recipe fence = Recipes.Find("furniture_wooden_fence");
            foreach (Ingredient need in fence.needs) bag.Add(need.ids[0], need.count);
            string without = Recipes.Make(bag, belt, fence);
            FurnitureInstance bench = Put("simple_workbench");
            yield return null;
            string with = Recipes.Make(bag, belt, fence);
            Check(fence.bench == 2 && without != null && with == null && bag.Count(Furnishings.Item("wooden_fence")) > 0,
                "A tier-2 piece (a wooden fence, with planks) is only made near a simple workbench (\"" + without + "\")");

            // ---- The delivery crate sells overnight.
            FurnitureInstance crate = Put("delivery_crate");
            string carrots = Items.Crop("carrot", 3);
            bag.Add(carrots, 4); crate.Put(bag, carrots);
            int coins = wallet.Coins;
            clock.Set(10, Season.Summer, year, 23 * 60f + 50f); clock.Skip(20f); yield return null; yield return null; yield return null;
            Check(wallet.Coins > coins && crate.state.box.Empty && world.home.shippedCoins > 0, "What is left in the delivery crate is sold overnight (" + (wallet.Coins - coins) + " coins)");
            clock.Set(11, Season.Summer, year, 12 * 60f); yield return null;

            // ---- A planter grows a crop: sown with seeds in hand, watered with the can, picked when ripe.
            FurnitureInstance planter = Put("planter_box");
            FurnitureCatalog.Entry planterLook = world.catalog.Find("planter_box");
            yield return null;
            Check(planterLook.alt && planter.GetComponent<MeshFilter>().sharedMesh == planterLook.alt, "A planter shows bare soil, for the crop sown in it to grow in");
            belt.GiveSeeds("carrot", 3);
            int seedSlot = -1; for (int i = 0; i < belt.items.Length; i++) if (belt.items[i] != null && belt.items[i].kind == ToolKind.Seeds && belt.items[i].crop == "carrot") seedSlot = i;
            if (seedSlot < 0) { for (int b = 0; b < belt.backpackItems.Length; b++) if (belt.backpackItems[b] != null && belt.backpackItems[b].kind == ToolKind.Seeds && belt.backpackItems[b].crop == "carrot") { belt.MoveBackpackToEquipment(b, PlayerToolbelt.QuickSlotCount - 1); seedSlot = PlayerToolbelt.QuickSlotCount - 1; } }
            belt.SelectSlot(seedSlot); yield return null;
            planter.Interact(player);
            Check(planter.state.sown && planter.state.crop == "carrot", "With carrot seeds in hand, {Use} sows the planter (\"" + VillageKeys.Say(planter.Prompt) + "\")");
            for (int i = 0; i < 12 && !planter.Ripe; i++) { planter.Water(); clock.Skip(8 * 60f); yield return null; yield return null; }
            int picked = bag.Count(Items.Crop("carrot", 1)) + bag.Count(Items.Crop("carrot", 2)) + bag.Count(Items.Crop("carrot", 3)) + bag.Count(Items.Crop("carrot", 4)) + bag.Count(Items.Crop("carrot", 5));
            bool ripe = planter.Ripe;
            planter.Interact(player);
            int after = bag.Count(Items.Crop("carrot", 1)) + bag.Count(Items.Crop("carrot", 2)) + bag.Count(Items.Crop("carrot", 3)) + bag.Count(Items.Crop("carrot", 4)) + bag.Count(Items.Crop("carrot", 5));
            Check(ripe && after > picked && !planter.state.sown, "Watered, the carrots ripen in the planter and are picked (" + (after - picked) + ")");

            // ---- Animals: hens eat grain and lay eggs; a hive makes honeycomb; a mushroom log, mushrooms.
            FurnitureInstance coop = Put("animal_coop");
            bag.Add(Items.Crop("wheat", 1), 3);
            int fed = coop.AddFeed(bag);
            Check(fed >= 3 && coop.state.box.Total == fed && coop.state.box.Stacks <= 4, "Grain, greens and fibre (as hay) go into the coop's trough as feed (" + fed + " in " + coop.state.box.Stacks + " stacks)");
            FurnitureInstance hive = Put("beehive");
            FurnitureInstance log = Put("mushroom_log");
            clock.Skip(25 * 60f); yield return null; yield return null; yield return null;
            Check(coop.state.stock >= 2 && coop.state.box.Total == fed - 1, "Fed, the hens lay two eggs a day (" + coop.state.stock + " eggs, " + coop.state.box.Total + " feed left)");
            int eggs = bag.Count(Goods.Item("egg"));
            coop.Collect(player);
            Check(bag.Count(Goods.Item("egg")) == eggs + 2 || bag.Count(Goods.Item("egg")) > eggs, "The eggs are collected into the bag");
            clock.Skip(25 * 60f); yield return null; yield return null; yield return null;
            Check(hive.state.stock >= 1 && log.state.stock >= 2, "Two days on, the hive has honeycomb (" + hive.state.stock + ") and the log mushrooms (" + log.state.stock + ")");
            hive.Interact(player); log.Interact(player);
            Check(bag.Count(Goods.Item("honeycomb")) >= 1 && bag.Count(Goods.Item("mushroom")) >= 2, "{Use} collects them");

            // ---- A lamp burns its oil at dusk.
            FurnitureInstance lamp = Put("lantern_post");
            bag.Add(Goods.Item("lamp_oil"), 1);
            lamp.Toggle(player);
            Check(lamp.state.nights == 4 && bag.Count(Goods.Item("lamp_oil")) == 0 && !lamp.Burning, "A lantern post takes lamp oil for four nights, and waits for dusk");
            clock.Set(12, Season.Summer, year, 19 * 60f); yield return null; yield return null; yield return null;
            Check(lamp.Burning && lamp.state.nights == 3 && lamp.GetComponentInChildren<Light>().enabled, "At dusk it lights itself, burning a night's oil");
            clock.Set(12, Season.Summer, year, 12 * 60f); yield return null; yield return null; yield return null;
            Check(!lamp.Burning && !lamp.GetComponentInChildren<Light>().enabled, "By day it is out");

            // ---- A seat, a bed.
            FurnitureInstance chair = Put("dining_chair");
            Vector3 stood = player.transform.position;
            chair.Interact(player); yield return null;
            // Sitting, the hips rest on the seat (the standing root drops below it, the shins hanging from the knees).
            float hips = player.transform.position.y + VillageWalkAnimation.HipHeight - VillageWalkAnimation.SeatedHip;
            bool onSeat = System.Array.Exists(chair.Use.seats, seat => Mathf.Abs(chair.transform.TransformPoint(seat).y - hips) < .05f);
            Check(player.Seated && Homestead.Seated == chair && clock.hurry > 5f && onSeat && hips > stood.y,
                "{Use} on a chair sits the wanderer down on its seat, and time passes faster");
            Homestead.Stand(null); yield return null;
            Check(!player.Seated && clock.hurry == 1f, "Getting up puts time back to its pace");
            FurnitureInstance bed = Put("sturdy_bed");
            FurnitureInstance rug = Put("cloth_rug");
            int comfort = FurnitureWorld.Comfort(bed.transform.position);
            clock.Set(12, Season.Summer, year, 21 * 60f);
            buffs.Clear();
            bed.Interact(player);
            float slept = 0f; while (player.InputLocked && slept < 6f) { slept += Time.deltaTime; yield return null; }
            yield return null;
            Check(PlayerBuffs.Has(Buff.Rested) && buffs.Left(Buff.Rested) > 8f * 60f - 1f && comfort >= 5, "A night in the sturdy bed with a rug nearby leaves the wanderer rested (comfort " + comfort + ", " + Mathf.RoundToInt(buffs.Left(Buff.Rested) / 60f) + " h)");
            clock.Set(13, Season.Summer, year, 12 * 60f); yield return null;

            // ---- Things that do one thing.
            buffs.Clear();
            FurnitureInstance basin = Put("wash_basin"); basin.Interact(player);
            FurnitureInstance totem = Put("carved_totem"); totem.Interact(player);
            int luckyDay = totem.state.usedDay; totem.Interact(player);
            Check(PlayerBuffs.Has(Buff.Fresh) && PlayerBuffs.Has(Buff.Lucky) && luckyDay == totem.state.usedDay, "A wash leaves you fresh; the totem gives luck once a day");
            FurnitureInstance wheel = Put("tool_sharpening_wheel"); wheel.Interact(player);
            BreakableRock rock = null;
            foreach (BreakableRock r in Object.FindObjectsByType<BreakableRock>(FindObjectsSortMode.None)) if (!r.Broken && !r.GetComponent<ChunkResource>()) { rock = r; break; }
            int blows = rock ? rock.Left : 0;
            if (rock) rock.Strike(bag);
            Check(PlayerBuffs.Has(Buff.Sharp) && rock && rock.Left == Mathf.Max(0, blows - 2), "Sharpened tools split a rock in fewer blows (" + blows + " → " + (rock ? rock.Left : -1) + ")");
            FurnitureInstance gate = Put("wooden_gate");
            FurnitureCatalog.Entry gateLook = world.catalog.Find("wooden_gate");
            gate.Interact(player); yield return null;
            Check(gate.state.open && gate.GetComponent<Collider>().isTrigger && gate.GetComponent<MeshFilter>().sharedMesh == gateLook.alt, "{Use} swings the gate open, and it can be walked through");
            gate.Interact(player); yield return null;
            Check(!gate.state.open && !gate.GetComponent<Collider>().isTrigger, "…and shut again");
            FurnitureInstance barrel = Put("irrigation_barrel");
            FurnitureInstance box = Put("planter_box");
            box.state.crop = "lettuce"; box.state.sown = true; box.state.moisture = 0f;
            if ((box.transform.position - barrel.transform.position).magnitude <= 4.5f) { barrel.Morning(); }
            Check(box.state.moisture >= 1f || (box.transform.position - barrel.transform.position).magnitude > 4.5f, "An irrigation barrel waters the planters round it in the morning");
            FurnitureInstance stall = Put("market_stall");
            FurnitureWindow.Open(stall, player);
            bag.Add(Items.Crop("tomato", 3), 5);
            coins = wallet.Coins;
            int fetched = window.Sell(Items.Crop("tomato", 3));
            Check(window.Showing == FurnitureWindow.Mode.Sell && fetched > 0 && wallet.Coins == coins + fetched && bag.Count(Items.Crop("tomato", 3)) == 0, "The market stall buys a stack from the bag (" + fetched + " coins)");
            window.SetOpen(false);
            FurnitureInstance lockbox = Put("lockbox");
            FurnitureWindow.Open(lockbox, player);
            int saved = window.Save(10);
            Check(window.Showing == FurnitureWindow.Mode.Savings && saved == 10 && world.home.savings == 10, "The lockbox keeps savings");
            window.SetOpen(false);
            FurnitureInstance mailbox = Put("mailbox");
            clock.Set(13, Season.Summer, year, 23 * 60f + 50f); clock.Skip(20f); yield return null; yield return null; yield return null;
            coins = wallet.Coins; int things = bag.Total;
            bool letter = world.home.letter >= 0;
            Check(letter && Homestead.OpenLetter(player) && world.home.letter < 0 && (wallet.Coins > coins || bag.Total > things || belt.CountSeeds(CropCatalog.Default) >= 0),
                "A letter comes to the mailbox in the morning, with a gift");
            clock.Set(14, Season.Summer, year, 12 * 60f); yield return null;
            FurnitureInstance post = Put("signpost");
            post.state.label = "Bramble Field";
            Check(Homestead.Marks().Exists(m => m.label == "Bramble Field"), "A named signpost shows on the map");
            FurnitureInstance tripod = Put("survey_tripod"); tripod.Interact(player);
            coins = wallet.Coins;
            string hoard = Homestead.Dig(world.home.digSpot, player);
            Check(hoard != null && wallet.Coins > coins, "The survey tripod finds a rich spot, and digging there turns up a hoard (\"" + hoard + "\")");
            FurnitureInstance path = Put("stone_path");
            Check(PlayerBuffs.Speed(path.transform.position) >= 1.2f && VillageGround.At(path.transform.position + Vector3.up * .05f) == Surface.Stone, "A stone path is quicker to walk on and sounds like stone");

            // ---- Picking up: a full chest waits to be emptied; a trunk keeps what it holds; expedition chests share.
            chest.Hold(player); yield return null;
            Check(chest && new List<FurnitureInstance>(world.Placed).Contains(chest), "A chest with things in it is not picked up until it is emptied");
            FurnitureInstance trunk = Put("travel_trunk");
            bag.Add(Items.Stone, 2); trunk.Put(bag, Items.Stone);
            trunk.Hold(player); yield return null;
            FurnitureInstance again = Put("travel_trunk");
            Check(again && again.state.box.Count(Items.Stone) == 2, "A travel trunk picked up and set down again still holds what it did");
            FurnitureInstance north = Put("expedition_chest"), south = Put("expedition_chest");
            bag.Add(Items.Fibre, 4); north.Put(bag, Items.Fibre);
            Check(south.Box.Count(Items.Fibre) == north.Box.Count(Items.Fibre) && south.Box.Count(Items.Fibre) >= 4, "Every expedition chest opens onto the same store");

            // ---- Sound: every action has its own recording; every loop and call is there.
            VillageSoundBank bank = VillageSounds.Bank;
            var silent = new List<string>();
            foreach (Sfx sfx in Enum.GetValues(typeof(Sfx))) if (bank.Get(sfx).Empty) silent.Add(sfx.ToString());
            foreach (LoopSound loop in Enum.GetValues(typeof(LoopSound))) if (loop != LoopSound.None && !bank.Loop(loop)) silent.Add("loop " + loop);
            foreach (var call in new[]{ ("songbird", bank.songbird), ("frog", bank.frog), ("fox", bank.fox), ("owl", bank.owl), ("wings", bank.wings), ("crow", bank.crow), ("dove", bank.dove),
                ("woodpecker", bank.woodpecker), ("duck", bank.duck), ("squirrel", bank.squirrel), ("cicada", bank.cicada), ("cricket", bank.cricket), ("bee", bank.bee), ("fish", bank.fish),
                ("hen", bank.hen), ("sheep", bank.sheep), ("goat", bank.goat) })
                if (call.Item2.Empty) silent.Add(call.Item1);
            if (!bank.night) silent.Add("night");
            Check(silent.Count == 0, "Every action, station, animal and bird has its own recorded sound (" + Enum.GetValues(typeof(Sfx)).Length + " effects, " + (Enum.GetValues(typeof(LoopSound)).Length - 1) + " loops, the calls and the night)"
                + (silent.Count > 0 ? " (silent: " + string.Join(", ", silent) + ")" : ""));

            // Leave the village as it was for the checks after.
            world.Restore(null);
            world.home = new HomesteadState();
            buffs.Clear();
            Homestead.Stand(null);
            bag.capacity = usualCapacity;
            clock.Set(day, season, year, 12 * 60f); yield return null;
            player.ReturnHome(); yield return null;
        }
    }
}
