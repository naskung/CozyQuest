using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using Object = UnityEngine.Object;

namespace CozyQuest.Editor
{
    // The wanderer's day to day: health, food, water and rest on the HUD with a face for how they are; the bars running
    // down and filling again; what each thing eaten gives; drinking at the water; hard landings, thorns and fainting;
    // and the wild berry bushes out in the world. Also the logs and lumps of stone that trees and rocks break into.
    public sealed partial class VillageCheckRunner
    {
        /// <summary>The logs ("log") or lumps of stone ("rubble") lying at rest near a point.</summary>
        static List<GroundItem> Pieces(string look, Vector3 near, float radius)
        {
            var list = new List<GroundItem>();
            if (!GroundItems.Active) return list;
            foreach (GroundItem thing in GroundItems.Active.GetComponentsInChildren<GroundItem>())
                if (thing.gameObject.activeInHierarchy && thing.look == look && thing.Resting && FlatDistance(thing.transform.position, near) < radius) list.Add(thing);
            return list;
        }
        /// <summary>Puts the wanderer on each piece in turn until it has gone into the bag.</summary>
        IEnumerator WalkOver(List<GroundItem> pieces)
        {
            foreach (GroundItem piece in pieces)
            {
                if (!piece) continue;
                Vector3 at = piece.transform.position;
                player.TeleportTo(new Vector3(at.x + .2f, at.y + .06f, at.z)); Physics.SyncTransforms();
                for (int n = 0; n < 90 && piece; n++) yield return null;
            }
            yield return new WaitForSeconds(.2f);
        }

        IEnumerator HudChecks(VillagePlayer player, PlayerToolbelt belt, VillageHud hud)
        {
            var wallet = player.GetComponent<PlayerWallet>();
            var tracker = hud.GetComponent<QuestTracker>();
            var window = hud.GetComponent<QuestWindow>();
            var feed = hud.GetComponent<PickupFeed>();
            var refusal = hud.GetComponent<RefusalText>();
            var layout = hud.GetComponent<HudLayout>();
            VitalsCard card = hud.GetComponentInChildren<VitalsCard>(true);
            Check(!hud.transform.Find("Right column") && hud.coins && hud.coins.transform.IsChildOf(card.transform) && tracker && tracker.card && window && window.panel && feed && refusal && layout,
                "The right-hand cards are gone: the coins are in the wanderer's card, the quests under it, what is picked up above the minimap");
            yield return null;
            Check(hud.coins.text == wallet.Coins.ToString("N0"), "The card shows the coins (" + hud.coins.text + ")");
            // The quests card: under the wanderer's card, folds and hides; J opens the quest page, which shows it again.
            bool wasHidden = QuestTracker.Hidden, wasFolded = QuestTracker.Folded;
            QuestTracker.Hidden = false; QuestTracker.Folded = false;
            yield return null; yield return null;
            RectTransform status = card.transform as RectTransform;
            float statusBottom = status.anchoredPosition.y - status.rect.height * status.localScale.y;
            Check(tracker.Showing && tracker.card.anchoredPosition.y < statusBottom && tracker.card.anchoredPosition.x == status.anchoredPosition.x && tracker.body.text.Contains(Lang.T("quest.market")),
                "The quest card sits under the wanderer's card and lists the market order (\"" + tracker.body.text.Split('\n')[0] + "\")");
            float open = tracker.card.rect.height;
            QuestTracker.Folded = true; tracker.Refresh(); yield return null;
            Check(tracker.card.rect.height < open && !tracker.body.gameObject.activeSelf, "Its chevron folds it to its heading");
            QuestTracker.Folded = false; QuestTracker.Hidden = true; yield return null; yield return null;
            Check(!tracker.Showing, "Its cross hides it");
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.J)); yield return null;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState()); yield return null;
            Check(window.IsOpen && player.InputLocked && window.list.text.Contains(Lang.T("quest.market")) && window.list.text.Contains(Lang.T("quest.explore")),
                "J opens the quest page with every quest on it");
            QuestTracker.Hidden = false; window.Refresh(); yield return null;
            Check(tracker.Showing, "The page shows the card again");
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.J)); yield return null;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState()); yield return null;
            Check(!window.IsOpen && !player.InputLocked, "J closes it again");
            QuestTracker.Hidden = wasHidden; QuestTracker.Folded = wasFolded;
            // What comes into the bag shows above the minimap for a moment, then fades.
            player.Bag.Add(Items.Wood, 2); player.Bag.Add(Items.Wood, 1);
            yield return null;
            Check(FeedSays(hud, "+3 " + Lang.T("item.wood")), "What comes into the bag shows above the minimap, and more of the same adds up (+3 wood)");
            Check(feed.area.anchoredPosition.y > feed.minimap.anchoredPosition.y + feed.minimap.rect.height - 1f, "…just above the minimap");
            yield return new WaitForSecondsRealtime(PickupFeed.Life + PickupFeed.Fade + .3f);
            Check(!FeedSays(hud, "+3 " + Lang.T("item.wood")), "…and fades a few seconds later");
            // The axe swung at nothing: a small red line by the wanderer says why.
            player.TeleportTo(new Vector3(3f, .06f, -16f)); player.model.rotation = Quaternion.identity;
            Check(Hold(belt, ToolKind.Axe), "The axe goes in hand"); yield return new WaitForSeconds(.8f);
            bool swung = belt.UseSelected(); yield return null;
            Check(!swung && refusal.Showing == Lang.T("axe.face"), "The axe swung at open ground says, in red by the wanderer, that it wants a tree (\"" + refusal.Showing + "\")");
            yield return new WaitForSecondsRealtime(RefusalText.Life + .2f);
            Check(refusal.Showing == null, "…and the line fades");
            // The old hint line only names a tool for a moment when it is taken in hand.
            Check(hud.tools.text.Contains(Lang.T("tool.axe")) && hud.tools.color.a < .05f, "The tool's name over the hotbar has faded by now");
            Hold(belt, ToolKind.Hoe); yield return null; yield return null;
            Check(hud.tools.text.Contains(Lang.T("tool.hoe")) && hud.tools.color.a > .9f, "…and shows for a moment when another tool is taken");
            // The interface size.
            var scaler = hud.GetComponent<CanvasScaler>();
            float size = HudLayout.Size;
            HudLayout.Size = .8f; yield return null;
            bool small = Mathf.Approximately(scaler.referenceResolution.x, 1600f);
            HudLayout.Size = 1.25f; yield return null;
            bool large = Mathf.Approximately(scaler.referenceResolution.x, 1024f);
            HudLayout.Size = size; yield return null;
            Check(small && large, "The interface size in Settings makes the whole HUD smaller or larger (80%: 1600 × 900 reference, 125%: 1024 × 576)");
        }

        IEnumerator SurvivalChecks(VillagePlayer player, PlayerToolbelt belt, VillageHud hud)
        {
            var vitals = player.GetComponent<PlayerVitals>();
            VitalsCard card = hud.GetComponentInChildren<VitalsCard>(true);
            int moods = Enum.GetValues(typeof(Mood)).Length;
            Check(vitals && PlayerVitals.Active == vitals && card && card.face && card.mood && card.faces.Length == moods && Array.TrueForAll(card.faces, f => f)
                && new HashSet<Sprite>(card.faces).Count == moods && card.fills.Length == 4 && Array.TrueForAll(card.fills, f => f && f.type == Image.Type.Filled) && card.values.Length == 4,
                "The wanderer has health, food, water and rest, shown as four bars on the HUD with a face of its own for each of the " + moods + " moods");
            Check(hud.location && hud.clock && hud.time && hud.location.transform.IsChildOf(card.transform) && hud.clock.transform.IsChildOf(card.transform) && hud.time.transform.IsChildOf(card.transform),
                "The face and bars share the top-left card with the place, the date and the time");
            Check(GroundItems.Active && GroundItems.Active.log && GroundItems.Active.rubble, "Felled trees and broken rocks have models to break into: a log and a lump of stone");
            PlayerBuffs.Active?.Clear();
            VillageClock clock = VillageClock.Active;
            PlayerBag bag = player.Bag;
            // Room in the bag for what is eaten and picked here, and few enough kinds that each shows in a slot.
            while ((bag.Space < 30 || bag.Kinds.Count > 4) && bag.Kinds.Count > 0) bag.Take(bag.Kinds[0], bag.Count(bag.Kinds[0]));
            Vector3 home = new Vector3(2f, .06f, -3f);
            player.TeleportTo(home); yield return null;

            // ---- The bars run down awake, and rest fills asleep.
            clock.Set(5, Season.Spring, 1, 9 * 60f);
            vitals.Set(100f, 100f, 100f, 100f);
            PlayerVitals.Steady = false;
            clock.Skip(120f); yield return null; yield return null;
            PlayerVitals.Steady = true;
            Check(Mathf.Abs(vitals.Food - 91f) < 1.5f && Mathf.Abs(vitals.Water - 87f) < 1.5f && Mathf.Abs(vitals.Rest - 89f) < 1.5f && vitals.Health >= 99f,
                "Two village hours awake: food " + vitals.Food.ToString("F1") + ", water " + vitals.Water.ToString("F1") + ", rest " + vitals.Rest.ToString("F1") + " (water goes first)");
            vitals.Set(100f, 80f, 80f, 20f);
            PlayerVitals.Steady = false; vitals.Asleep = true;
            clock.Skip(8 * 60f); yield return null; yield return null;
            vitals.Asleep = false; PlayerVitals.Steady = true;
            Check(vitals.Rest >= 99f && Mathf.Abs(vitals.Food - 68f) < 1.5f && Mathf.Abs(vitals.Water - 64f) < 1.5f,
                "A night asleep: rested again (" + vitals.Rest.ToString("F0") + "), only a little hungrier and thirstier (food " + vitals.Food.ToString("F0") + ", water " + vitals.Water.ToString("F0") + ")");
            vitals.Set(80f, 0f, 60f, 60f);
            PlayerVitals.Steady = false; clock.Skip(120f); yield return null; yield return null; PlayerVitals.Steady = true;
            Check(vitals.Health < 76f && vitals.Health > 70f, "An empty belly wears health away (" + vitals.Health.ToString("F1") + " after two hours)");
            vitals.Set(60f, 90f, 90f, 90f);
            PlayerVitals.Steady = false; clock.Skip(120f); yield return null; yield return null; PlayerVitals.Steady = true;
            Check(vitals.Health > 62f, "Fed and watered, health mends (" + vitals.Health.ToString("F1") + ")");
            clock.Set(5, Season.Summer, 1, 9 * 60f);
            vitals.Set(100f, 100f, 100f, 100f);
            PlayerVitals.Steady = false; clock.Skip(120f); yield return null; yield return null; PlayerVitals.Steady = true;
            Check(vitals.Water < 85f, "The summer sun makes the wanderer thirstier (water " + vitals.Water.ToString("F1") + " after two hours)");

            // ---- A face for how the wanderer is.
            var cases = new (Mood mood, float h, float f, float w, float r)[]
            {
                (Mood.Happy, 100f, 100f, 100f, 100f), (Mood.Fine, 60f, 50f, 50f, 50f), (Mood.Hungry, 100f, 10f, 100f, 100f), (Mood.Thirsty, 100f, 100f, 10f, 100f),
                (Mood.Sleepy, 100f, 100f, 100f, 10f), (Mood.Hurt, 30f, 100f, 100f, 100f), (Mood.Starving, 100f, 0f, 100f, 100f), (Mood.Parched, 100f, 100f, 0f, 100f),
                (Mood.Exhausted, 100f, 100f, 100f, 0f), (Mood.Faint, 10f, 100f, 100f, 100f),
            };
            foreach (var c in cases)
            {
                vitals.Set(c.h, c.f, c.w, c.r); yield return null; yield return null;
                Check(vitals.Mood == c.mood && card.face.sprite == card.faces[(int)c.mood] && card.mood.text == PlayerVitals.MoodName(c.mood),
                    "The face shows " + c.mood.ToString().ToLowerInvariant() + " (\"" + card.mood.text + "\")");
            }
            // The numbers change at once; the bars slide there.
            vitals.Set(100f, 100f, 100f, 100f); yield return null;
            bool numbers = card.values[0].text == "100" && card.values[2].text == "100";
            yield return new WaitForSeconds(.8f);
            Check(numbers && Mathf.Abs(card.fills[0].fillAmount - 1f) < .05f && Mathf.Abs(card.fills[3].fillAmount - 1f) < .05f,
                "The numbers follow the vitals at once, and the bars slide after them (health bar " + card.fills[0].fillAmount.ToString("F2") + ")");
            vitals.Set(100f, 100f, 100f, 0f);
            Check(Mathf.Approximately(PlayerVitals.Pace, .7f) && PlayerBuffs.Speed(home) <= FurnitureWorld.PathSpeed(home) * .71f, "With no rest left the wanderer drags their feet");
            vitals.Set(100f, 100f, 100f, 100f);

            // ---- What each thing eaten gives.
            bool Eats(string key, float food, float water)
            {
                vitals.Set(100f, 40f, 40f, 100f);
                bag.Add(key, 1);
                bool ate = Homestead.Eat(player, key);
                return ate && Mathf.Approximately(vitals.Food, Mathf.Clamp(40f + food, 0f, 100f)) && Mathf.Approximately(vitals.Water, Mathf.Clamp(40f + water, 0f, 100f));
            }
            Check(Eats(Goods.Item("gooseberry"), 3f, 8f) && belt.Message.Contains("Water +8"), "A gooseberry: food +3, water +8 (\"" + belt.Message + "\")");
            Check(Eats(Goods.Item("cloudberry"), 7f, 6f), "A cloudberry: food +7, water +6");
            Check(Eats(Items.Crop("carrot", 3), 8f, 3f), "A raw carrot fills more than it slakes: food +8, water +3");
            Check(Eats(Items.Crop("watermelon", 3), 6f, 22f), "A watermelon is mostly water: food +6, water +22");
            Check(Eats(Goods.Item("smoked_fish"), 30f, -8f), "Smoked fish fills the belly but is salty: food +30, water -8");
            Check(Eats(Goods.Item("soup"), 24f, 28f) && PlayerBuffs.Has(Buff.WellFed), "Soup is food and drink at once (+24, +28), and the wanderer is well fed");
            Check(!Goods.Nourishes(Items.Crop("wheat", 3), out _) && !Goods.Nourishes(Goods.Item("flour"), out _) && !Goods.Nourishes(Items.Stone, out _),
                "Wheat, flour and stone are not eaten");
            var seen = new HashSet<Vector2>();
            foreach (BerryKind kind in Berries.All)
            {
                Good berry = Goods.Find(kind.id);
                if (berry != null && berry.Edible && berry.food > 0f) seen.Add(new Vector2(berry.food, berry.water));
            }
            Check(seen.Count == Berries.All.Length, "Each of the " + Berries.All.Length + " berries fills food and water in its own measure");
            // A right-click in the bag eats a crop; the line under the bag says what it gives.
            var inventory = hud.GetComponent<InventoryWindow>();
            string tomato = Items.Crop("tomato", 2);
            bag.Add(tomato, 2); vitals.Set(100f, 40f, 40f, 100f);
            // The tools stowed in the backpack by the checks before may fill the worn bag's slots: the biggest bag shows it.
            var dresser = player.GetComponent<Wardrobe>();
            WardrobeItem ownBag = dresser ? dresser.Bag : null;
            if (inventory.SlotOf(tomato) < 0 && dresser && dresser.catalog)
            {
                WardrobeItem biggest = null;
                foreach (WardrobeItem item in dresser.catalog.For(Garment.Bag)) if (biggest == null || item.slots > biggest.slots) biggest = item;
                if (biggest != null) dresser.Wear(biggest);
            }
            inventory.SetOpen(true); yield return null;
            int slot = inventory.SlotOf(tomato);
            string line = slot >= 0 ? inventory.DescribeSlot(slot) : "";
            Check(slot >= 0 && line.Contains("Food +") && line.Contains("right-click") && inventory.Eat(InventorySection.Backpack, slot) && bag.Count(tomato) == 1 && vitals.Food > 40f,
                "A right-click on a crop in the bag eats it raw (\"" + line + "\")");
            inventory.SetOpen(false); yield return null;
            bag.Take(tomato, bag.Count(tomato));
            if (dresser && ownBag != null && dresser.Bag != ownBag) dresser.Wear(ownBag);

            // ---- Drinking.
            var springs = Object.FindObjectsByType<DrinkingWater>();
            Check(springs.Length >= 6 && Array.Exists(springs, w => w.place == "water.brook") && Array.Exists(springs, w => w.place == "water.pond") && Array.Exists(springs, w => w.place == "water.spring"),
                "The brook, the spring and the pond can be drunk from (" + springs.Length + " places)");
            DrinkingWater brook = Array.Find(springs, w => w.place == "water.brook");
            vitals.Set(100f, 100f, 30f, 100f);
            Check(brook.CanInteract(player) && brook.Prompt.Contains("drink"), "The brook offers a drink (\"" + brook.Prompt + "\")");
            brook.Interact(player);
            Check(Mathf.Approximately(vitals.Water, 30f + brook.drink), "A drink from the brook: water " + vitals.Water);
            var well = Object.FindAnyObjectByType<VillageWell>();
            vitals.Set(100f, 100f, 20f, 100f);
            Check(well && well.CanInteract(player) && well.Prompt.Contains("drink"), "The well offers a drink to a thirsty wanderer (\"" + (well ? VillageKeys.Say(well.Prompt) : "none") + "\")");
            well.Interact(player);
            Check(vitals.Water > 60f && (belt.Can == null || belt.Can.amount == PlayerToolbelt.CanCapacity), "...drinks, and fills the can too");
            vitals.Set(100f, 100f, 100f, 100f);

            // ---- Getting hurt: a hard landing, and fainting.
            Vector3 open = new Vector3(3f, .06f, -16f);
            player.TeleportTo(open + Vector3.up * 3f);
            for (int n = 0; n < 180 && !(player.Grounded && player.transform.position.y < .5f); n++) yield return null;
            Check(Mathf.Approximately(vitals.Health, 100f), "A drop of three metres, like the plateau's edge, does not hurt");
            player.TeleportTo(open + Vector3.up * 12f);
            yield return null;
            for (int n = 0; n < 240 && !(player.Grounded && player.transform.position.y < .5f); n++) yield return null;
            yield return null;
            Check(vitals.Health < 70f && vitals.Health > 20f && vitals.SinceHurt < 3f && card.face.sprite == card.faces[(int)Mood.Hurt],
                "A twelve-metre fall hurts (health " + vitals.Health.ToString("F0") + "), and the face winces");
            clock.Set(6, Season.Spring, 1, 14 * 60f);
            player.ReturnHome(); yield return null;
            Vector3 bedside = player.transform.position;
            player.TeleportTo(open); yield return null;
            vitals.Set(5f, 50f, 20f, 50f);
            int day = clock.Day;
            vitals.Harm(10f);
            Check(vitals.Fainting && vitals.Health <= 0f, "With no health left the wanderer faints");
            for (int n = 0; n < 600 && vitals.Fainting; n++) yield return null;
            yield return new WaitForSeconds(1.5f);
            Check(!vitals.Fainting && clock.Day == day + 1 && clock.Hour < 7f && vitals.Health >= 35f && vitals.Water >= 30f && !player.InputLocked && FlatDistance(player.transform.position, bedside) < 1.5f,
                "...and wakes at home the next morning, a little mended (" + clock.Clock + ", health " + vitals.Health.ToString("F0") + ", \"" + belt.Message + "\")");
            vitals.Set(100f, 100f, 100f, 100f);

            // ---- Wild berry bushes.
            WorldStreamer streamer = WorldStreamer.Active;
            ChunkKit kit = streamer ? streamer.kit : null;
            Check(kit && kit.berryBushes.Length == Berries.All.Length && kit.berryBare.Length == Berries.All.Length && Array.TrueForAll(kit.berryBushes, m => m) && Array.TrueForAll(kit.berryBare, m => m)
                && new HashSet<Mesh>(kit.berryBushes).Count == Berries.All.Length, "The chunk kit has " + Berries.All.Length + " kinds of berry bush, each laden and bare");
            int pictured = 0, named = 0;
            foreach (BerryKind kind in Berries.All)
            {
                if (hud.icons && hud.icons.Material(kind.Item)) pictured++;
                if (Goods.Name(kind.id) != kind.id && Goods.Name(kind.id) != Goods.Item(kind.id)) named++;
            }
            Check(pictured == Berries.All.Length && named == Berries.All.Length, "Every kind of berry has a picture in the bag and a name");
            foreach (Season season in Enum.GetValues(typeof(Season)))
                Check(Array.FindAll(Berries.All, k => k.InSeason(season)).Length >= 3, "Some berries are ripe in " + season.ToString().ToLowerInvariant());
            clock.Set(10, Season.Summer, 1, 10 * 60f);
            player.TeleportTo(home); yield return null;
            yield return new WaitForSeconds(.7f);
            var bushes = new List<BerryBush>(streamer.BerryBushes);
            var kinds = new HashSet<string>();
            foreach (BerryBush bush in bushes) kinds.Add(bush.Kind.id);
            Check(bushes.Count >= 20 && kinds.Count >= 6, bushes.Count + " berry bushes of " + kinds.Count + " kinds grow in the chunks round the village");
            BerryBush Ripe(bool thorny)
            {
                BerryBush best = null; float nearest = float.MaxValue;
                foreach (BerryBush bush in streamer.BerryBushes)
                {
                    if (!bush.Ripe || bush.Kind.thorny != thorny) continue;
                    float d = FlatDistance(bush.transform.position, home);
                    if (d < nearest) { nearest = d; best = bush; }
                }
                return best;
            }
            BerryBush sweet = Ripe(false);
            Check(sweet, "A ripe berry bush can be found (" + (sweet ? sweet.Name + " at " + sweet.transform.position : "none") + ")");
            if (!sweet) yield break;
            player.TeleportTo(sweet.transform.position - Vector3.forward * 1.1f + Vector3.up * .06f); yield return new WaitForSeconds(.2f);
            int before = bag.Count(sweet.Kind.Item);
            Check(sweet.CanInteract(player) && sweet.Prompt.Contains(Goods.Name(sweet.Kind.id)), "The bush offers its berries (\"" + VillageKeys.Say(sweet.Prompt) + "\")");
            player.Interactor.Use(sweet);
            int got = bag.Count(sweet.Kind.Item) - before;
            Check(got >= sweet.Kind.least && sweet.Picked && !sweet.Ripe && streamer.ChangedOn(sweet.Id) == WorldStreamer.Today && Mathf.Approximately(vitals.Health, 100f),
                "Picking it puts " + got + " " + Goods.Name(sweet.Kind.id) + " in the bag; the bush is bare and its chunk remembers the day (" + sweet.Id + ")");
            Check(sweet.Pick(player) == 0 && sweet.Prompt.Contains("again"), "A picked bush has nothing more (\"" + sweet.Prompt + "\")");
            BerryBush thorns = Ripe(true);
            var wardrobe = player.GetComponent<Wardrobe>();
            if (thorns && wardrobe)
            {
                string gloves = wardrobe.gloves;
                wardrobe.gloves = ""; wardrobe.Apply();
                vitals.Set(100f, 100f, 100f, 100f);
                Check(thorns.Pick(player) > 0 && Mathf.Approximately(vitals.Health, 100f - Berries.Scratch) && belt.Message.Contains("scratch"),
                    "A " + thorns.Name + " scratches bare hands (health " + vitals.Health + ")");
                BerryBush more = null;
                foreach (BerryBush bush in streamer.BerryBushes) if (bush.Ripe && bush.Kind.thorny) { more = bush; break; }
                WardrobeItem pair = wardrobe.catalog ? Array.Find(wardrobe.catalog.items, i => i.garment == Garment.Gloves) : null;
                if (more && pair != null)
                {
                    wardrobe.Wear(pair); vitals.Set(100f, 100f, 100f, 100f);
                    Check(more.Pick(player) > 0 && Mathf.Approximately(vitals.Health, 100f), "...but not through gloves");
                }
                wardrobe.gloves = gloves; wardrobe.Apply();
            }
            int regrow = sweet.Kind.regrowDays;
            clock.Set(10 + regrow, Season.Summer, 1, 10 * 60f);
            yield return new WaitForSeconds(.8f);
            Check(sweet.Ripe && streamer.ChangedOn(sweet.Id) < 0, "It fruits again " + regrow + " days later");
            BerryKind summerOnly = Array.Find(Berries.All, k => !k.InSeason(Season.Winter));
            clock.Set(10, Season.Winter, 1, 10 * 60f);
            yield return new WaitForSeconds(.8f);
            BerryBush dormant = null;
            foreach (BerryBush bush in streamer.BerryBushes) if (bush.Kind == summerOnly || !bush.Kind.InSeason(Season.Winter)) { dormant = bush; break; }
            Check(dormant && !dormant.Ripe && dormant.Prompt.Contains("season"), "Out of its season a bush is bare (\"" + (dormant ? dormant.Prompt : "none") + "\")");
            clock.Set(1, Season.Spring, 1, 9 * 60f);
            vitals.Set(100f, 100f, 100f, 100f);
            PlayerBuffs.Active?.Clear();
            player.TeleportTo(home); yield return null;

            // ---- The HUD round the wanderer's card: coins in it, quests under it, pickups above the minimap, red refusals.
            IEnumerator hudSteps = HudChecks(player, belt, hud);
            while (hudSteps.MoveNext()) yield return hudSteps.Current;

            // ---- The game bridge, which the MCP server (Tools/cozyquest_mcp.py) talks to, asked from another thread.
            GameBridge bridge = GameBridge.Active;
            Check(bridge && bridge.Listening, "The game bridge listens on 127.0.0.1:" + (bridge ? bridge.Port : 0));
            if (!bridge || !bridge.Listening) yield break;
            string Ask(string request)
            {
                using var client = new System.Net.Sockets.TcpClient("127.0.0.1", bridge.Port);
                using var stream = client.GetStream();
                var writer = new System.IO.StreamWriter(stream) { AutoFlush = true, NewLine = "\n" };
                var reader = new System.IO.StreamReader(stream);
                writer.WriteLine(request);
                return reader.ReadLine();
            }
            var asking = System.Threading.Tasks.Task.Run(() => Ask("{\"id\":7,\"cmd\":\"state\"}"));
            for (float waited = 0f; !asking.IsCompleted && waited < 10f; waited += Time.unscaledDeltaTime) yield return null;
            var answer = asking.IsCompleted && !asking.IsFaulted ? BridgeJson.Parse(asking.Result) as Dictionary<string, object> : null;
            var state = answer != null && answer.TryGetValue("result", out object r) ? r as Dictionary<string, object> : null;
            Check(answer != null && answer["ok"] is bool ok && ok && Convert.ToInt32(answer["id"]) == 7 && state != null && state.ContainsKey("vitals") && state.ContainsKey("position"),
                "It answers a request for the wanderer's state from another program (" + (asking.IsCompleted && !asking.IsFaulted ? asking.Result.Substring(0, Mathf.Min(90, asking.Result.Length)) : "no answer") + "…)");
            var refused = System.Threading.Tasks.Task.Run(() => Ask("{\"id\":8,\"cmd\":\"fly\"}"));
            for (float waited = 0f; !refused.IsCompleted && waited < 10f; waited += Time.unscaledDeltaTime) yield return null;
            Check(refused.IsCompleted && !refused.IsFaulted && refused.Result.Contains("\"ok\":false") && refused.Result.Contains("fly"), "…and says so when it cannot do something (" + (refused.IsCompleted && !refused.IsFaulted ? refused.Result : "no answer") + ")");
        }
    }
}
