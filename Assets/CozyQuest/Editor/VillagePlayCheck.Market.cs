using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace CozyQuest.Editor
{
    // The vale's market (2026-10-02): every shop's counter opens its window by day and is shut by night, buying takes the
    // coins and gives the thing (a weapon onto the belt), selling pays its worth; a weapon rides in the hand and its swing
    // lands on the woods' creatures, which bite back, die, pay out, and never come into the village.
    public sealed partial class VillageCheckRunner
    {
        // The middle of the green's quarter (picture 40, -2: VillageBuilder.ValeGreenU, ValeGreenV) in the world.
        static Vector3 ValeGreen => new Vector3(.7071f * (40f + 2f), 0f, .7071f * (40f - 2f));
        static void MarketShot(string name)
        {
            Directory.CreateDirectory("Library/CozyQuestMarketShots");
            ScreenCapture.CaptureScreenshot("Library/CozyQuestMarketShots/" + name + ".png");
        }
        IEnumerator MarketChecks(VillagePlayer player, PlayerToolbelt belt)
        {
            VillageClock clock = VillageClock.Active;
            var wallet = player.GetComponent<PlayerWallet>();
            var vitals = player.GetComponent<PlayerVitals>();
            var combat = player.GetComponent<PlayerCombat>();
            var hud = Object.FindAnyObjectByType<VillageHud>();
            Check(wallet && vitals && combat && belt && hud && hud.icons, "The wanderer carries a wallet, vitals, a belt and a fighting hand");

            // ---- The shops: every counter a known shop with the window, every shop at a counter, everything sold named and pictured.
            VillageShop[] counters = Object.FindObjectsByType<VillageShop>(FindObjectsSortMode.None);
            var at = new HashSet<string>();
            int windowless = 0;
            foreach (VillageShop counter in counters) { if (!counter.window || Shops.Find(counter.shop) == null) windowless++; else at.Add(counter.shop); }
            var missing = new List<string>();
            foreach (ShopType shop in Shops.All) if (!at.Contains(shop.id)) missing.Add(shop.id);
            Check(counters.Length >= 12 && windowless == 0 && missing.Count == 0,
                counters.Length + " shop counters, each with the window, and every one of the " + Shops.All.Length + " shops has one" + (missing.Count > 0 ? " (missing " + string.Join(", ", missing) + ")" : ""));
            var unpictured = new List<string>();
            int lines = 0;
            foreach (ShopType shop in Shops.All)
                foreach (ShopLine line in shop.sells)
                {
                    lines++;
                    Sprite picture = Weapons.Is(line.key, out _) ? hud.icons.For(line.key) : hud.icons.Material(line.key);
                    string name = Shops.Name(line.key);
                    if (!picture || line.price <= 0 || string.IsNullOrEmpty(name) || name.Contains(".") || name.Contains("_")) unpictured.Add(shop.id + ":" + line.key + "=" + name);
                }
            Check(unpictured.Count == 0, "All " + lines + " things the shops sell have a picture, a name and a price" + (unpictured.Count > 0 ? " (not: " + string.Join(", ", unpictured) + ")" : ""));

            // ---- The smith's window by day; shut at night.
            VillageShop smith = Array.Find(counters, c => c.shop == "smith");
            clock?.Set(clock.Day, clock.Season, clock.Year, 10f * 60f);
            Vector3 stand = smith.transform.position + smith.transform.forward * 1.2f;
            player.TeleportTo(stand + Vector3.up * .1f);
            player.model.rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(smith.transform.position - stand, Vector3.up).normalized);
            yield return new WaitForSeconds(.6f);
            Check(smith.CanInteract(player) && smith.Prompt.Contains(Shops.Find("smith").Name), "The smith's counter offers its window: \"" + smith.Prompt + "\"");
            wallet.Set(1000);
            smith.Interact(player);
            ShopWindow window = smith.window;
            yield return null;
            int cardsShown = 0;
            foreach (RectTransform card in window.cards) if (card && card.gameObject.activeSelf) cardsShown++;
            Check(window.IsOpen && window.Shop.id == "smith" && window.Tab == 0 && cardsShown == Mathf.Min(window.cards.Length, Shops.Find("smith").sells.Length)
                && window.title && window.title.text.Length > 0 && window.coins.text.Contains("1000"),
                "At the smith's, the window opens on what it sells (" + cardsShown + " cards, \"" + window.title.text + "\", " + window.coins.text + ")");
            yield return new WaitForSeconds(.4f);
            MarketShot("1 smith window");
            yield return new WaitForSeconds(.3f);

            // ---- Buying: the coins go, the sword comes onto the belt; too dear is refused.
            ShopLine sword = Array.Find(Shops.Find("smith").sells, l => l.key == Weapons.Item("sword"));
            int bought = Shops.Buy(player, sword, 1, out string why);
            int swordSlot = -1;
            for (int i = 0; i < belt.items.Length; i++) if (belt.items[i] != null && belt.items[i].kind == ToolKind.Weapon && belt.items[i].crop == "sword") swordSlot = i;
            Check(bought == 1 && wallet.Coins == 1000 - sword.price && swordSlot >= 0, "Bought a sword for " + sword.price + " coins: on the belt (slot " + swordSlot + "), " + wallet.Coins + " coins left");
            wallet.Set(30);
            ShopLine great = Array.Find(Shops.Find("smith").sells, l => l.key == Weapons.Item("great_sword"));
            bought = Shops.Buy(player, great, 1, out why);
            Check(bought == 0 && wallet.Coins == 30 && !string.IsNullOrEmpty(why), "A great sword at " + great.price + " with 30 coins is refused: \"" + why + "\"");
            ShopLine potion = Array.Find(Shops.Find("apothecary").sells, l => l.key == Goods.Item("potion_small"));
            wallet.Set(200);
            bought = Shops.Buy(player, potion, 5, out why);
            Check(bought == 5 && player.Bag.Count(potion.key) >= 5 && wallet.Coins == 200 - 5 * potion.price, "Five small potions at the apothecary's for " + 5 * potion.price + " coins, into the bag");
            // ---- Selling: the general store pays the worth of what it takes; a shop that does not deal in a thing does not.
            player.Bag.Add(Goods.Item("slime_gel"), 3);
            int worth = Goods.Price(Goods.Item("slime_gel"));
            int coinsBefore = wallet.Coins;
            int paid = Shops.Sell(player, Shops.Find("general"), Goods.Item("slime_gel"), 3);
            Check(paid == 3 * worth && wallet.Coins == coinsBefore + paid && player.Bag.Count(Goods.Item("slime_gel")) == 0, "Three slime gels sold at the general store for " + paid + " coins");
            player.Bag.Add(Goods.Item("bread"), 1);
            Check(Shops.Sell(player, Shops.Find("smith"), Goods.Item("bread"), 1) == 0 && player.Bag.Count(Goods.Item("bread")) >= 1, "The smith will not buy bread");
            window.ShowTab(1);
            yield return null;
            Check(window.Tab == 1, "The window turns to what the wanderer could sell the smith");
            window.SetOpen(false);
            Check(!window.IsOpen, "The window closes");
            clock?.Set(clock.Day, clock.Season, clock.Year, 22f * 60f);
            Check(!Shops.Open(Shops.Find("smith")) && !smith.window.IsOpen && smith.Prompt.Contains("7") , "By night the smith is shut: \"" + smith.Prompt + "\"");
            smith.Interact(player);
            Check(!window.IsOpen, "and its window does not open");
            VillageShop inn = Array.Find(counters, c => c.shop == "inn");
            Check(inn && Shops.Open(Shops.Find("inn")), "The inn still serves at ten at night");
            clock?.Set(clock.Day, clock.Season, clock.Year, 10f * 60f);

            // ---- The sword in the hand.
            belt.SelectSlot(swordSlot);
            yield return new WaitForSeconds(1.2f);
            Check(belt.SelectedWeapon != null && belt.SelectedWeapon.id == "sword", "The sword is in hand");
            GameObject piece = belt.weaponPiece;
            var pieceFilter = piece ? piece.GetComponent<MeshFilter>() : null;
            var pieceRenderer = piece ? piece.GetComponent<Renderer>() : null;
            Check(piece && piece.activeInHierarchy && pieceFilter && pieceFilter.sharedMesh == belt.weaponLooks.Mesh("sword") && pieceRenderer && pieceRenderer.enabled,
                "The sword's own mesh shows in the hand");
            Transform hand = null;
            foreach (Transform t in player.model.GetComponentsInChildren<Transform>()) if (t.name == "handslot.r") hand = t;
            Bounds blade = pieceRenderer.bounds;
            float length = Mathf.Max(blade.size.x, blade.size.y, blade.size.z);
            float fromHand = hand ? Mathf.Sqrt(blade.SqrDistance(hand.position)) : -1f;
            Check(length > .5f && length < 1.6f && fromHand >= 0f && fromHand < .25f, "It is sword-sized (" + length.ToString("0.00") + " m) and held in the right hand (" + fromHand.ToString("0.00") + " m from it)");

            // ---- Dropped, the sword lies on the ground as itself, and is picked up again.
            var groundItems = GroundItems.Active;
            Check(groundItems && groundItems.weapon && groundItems.weaponLooks, "Dropped weapons have a piece of their own");
            {
                GroundItem lying = groundItems.DropTool(new ToolStack { kind = ToolKind.Weapon, amount = 1, crop = "dagger" }, player);
                yield return new WaitForSeconds(.8f);
                var shapeOf = lying ? lying.model.GetComponentInChildren<MeshFilter>() : null;
                Bounds laid = shapeOf ? shapeOf.GetComponent<Renderer>().bounds : default;
                Check(lying && shapeOf.sharedMesh == groundItems.weaponLooks.Mesh("dagger") && laid.size.y < Mathf.Max(laid.size.x, laid.size.z) * .6f,
                    "A dropped dagger lies on the ground as a dagger, flat (" + laid.size.ToString("0.00") + ")");
                if (lying) Object.Destroy(lying.gameObject);
            }

            // ---- A slime in the east woods: struck, it shows the blow and its health, turns, and dies paying out.
            MonsterSpawner slimes = null;
            foreach (MonsterSpawner s in Object.FindObjectsByType<MonsterSpawner>(FindObjectsSortMode.None)) if (s.name == "Slimes of the east woods") slimes = s;
            Check(slimes && slimes.Kept.Count > 0, "The east woods keep slimes");
            Vector3 field = slimes.transform.position;
            Check(!MonsterSpawner.Safe(field), "The slimes' haunt is outside the village");
            player.TeleportTo(field + Vector3.up * .5f);
            yield return new WaitForSeconds(.5f);
            Monster slime = slimes.Kept[0];
            slime.gameObject.SetActive(true);
            Vector3 forward = Vector3.ProjectOnPlane(player.model.forward, Vector3.up).normalized;
            slime.Revive(player.transform.position + forward * 1.3f);
            yield return null;
            var render = slime.GetComponentInChildren<SkinnedMeshRenderer>();
            float tall = render ? render.bounds.size.y : 0f;
            Check(render && render.enabled && tall > .25f && tall < 1.6f && slime.animator && slime.animator.runtimeAnimatorController, "A slime stands " + tall.ToString("0.00") + " m tall, animated");
            for (int i = 0; i < 8; i++) { Vector3 to = slime.transform.position - player.transform.position; to.y = 0f; player.model.rotation = Quaternion.LookRotation(to.normalized); yield return null; }
            var viewer = Camera.main ? Camera.main.GetComponent<VillageCamera>() : null;
            if (viewer) viewer.ZoomTo(5f);
            yield return new WaitForSeconds(.4f);
            MarketShot("2 slime and sword");
            float full = slime.Health;
            int landed = combat.Landed, purse = wallet.Coins;
            Check(belt.UseSelected(), "The sword swings");
            yield return new WaitForSeconds(.45f);
            MarketShot("3 swing");
            yield return new WaitForSeconds(.3f);
            Check(slime.Health < full && combat.Landed == landed + 1 && slime.Chasing && slime.bar && slime.bar.gameObject.activeSelf,
                "The swing lands: the slime is down to " + slime.Health.ToString("0") + " of " + full.ToString("0") + ", shows its health and turns on the wanderer");
            var barDrawn = slime.bar ? slime.bar.GetComponentsInChildren<MeshRenderer>() : new MeshRenderer[0];
            Check(barDrawn.Length == 2 && Array.TrueForAll(barDrawn, r => r.enabled && r.isVisible && r.sharedMaterial), "Its health bar is drawn (a back and a fill, seen by the camera)");
            CombatText number = Object.FindAnyObjectByType<CombatText>();
            Check(number, "The blow shows as a number over it");
            for (int swing = 0; swing < 12 && slime.Health > 0f; swing++)
            {
                Vector3 to = slime.transform.position - player.transform.position; to.y = 0f;
                if (to.sqrMagnitude > .01f) player.model.rotation = Quaternion.LookRotation(to.normalized);
                if (to.magnitude > 1.5f) slime.transform.position = player.transform.position + to.normalized * 1.2f;
                belt.UseSelected();
                yield return new WaitForSeconds(.75f);
            }
            Check(slime.Health <= 0f && wallet.Coins >= purse + slime.coins, "The slime dies and pays " + (wallet.Coins - purse) + " coins");
            yield return new WaitForSeconds(2.6f);
            Check(!slime.gameObject.activeSelf, "and is gone a moment later");
            if (viewer) viewer.ZoomTo(13f);

            // ---- A slime bites back.
            Monster biter = slimes.Kept.Count > 1 ? slimes.Kept[1] : slime;
            biter.gameObject.SetActive(true);
            biter.Revive(player.transform.position + forward * 1f);
            vitals.Set(100f, vitals.Food, vitals.Water, vitals.Rest);
            float healthy = vitals.Health;
            yield return new WaitForSeconds(3f);
            Check(vitals.Health < healthy, "A slime in reach bites: health " + healthy.ToString("0") + " → " + vitals.Health.ToString("0"));

            // ---- None comes into the village: the wanderer steps over its edge and the slime stops at it.
            {
                // The nearest point of the village to the haunt, found by walking from the haunt toward the green.
                Vector3 green = ValeGreen;
                Vector3 inside = field;
                for (float t = 0f; t <= 1f; t += .01f) { inside = Vector3.Lerp(field, green, t); if (MonsterSpawner.Safe(inside)) break; }
                inside += (green - field).normalized * 2f;
                if (Solidity.Floor(inside + Vector3.up * 4f, 1f, 10f, 4f, out float y)) inside.y = y;
                player.TeleportTo(inside + Vector3.up * .1f);
                biter.Revive(inside - (green - field).normalized * 4f);
            }
            bool entered = false;
            for (float t = 0f; t < 4f; t += .1f) { if (MonsterSpawner.Safe(biter.transform.position)) entered = true; yield return new WaitForSeconds(.1f); }
            Check(!entered && !biter.Chasing, "A slime by the village's edge does not follow the wanderer into it");

            // ---- By night the skeletons and bats come out.
            player.TeleportTo(ValeGreen + Vector3.up * .3f);
            clock?.Set(clock.Day, clock.Season, clock.Year, 23f * 60f);
            yield return new WaitForSeconds(5f);
            int skeletons = 0, bats = 0;
            foreach (Monster m in Monster.All) { if (m.kind == "skeleton") skeletons++; if (m.kind == "bat") bats++; }
            Check(skeletons > 0 && bats > 0, "By night " + skeletons + " skeletons and " + bats + " bats are out in the woods");
            Monster skeleton = Monster.All.Find(m => m.kind == "skeleton");
            Monster bat = Monster.All.Find(m => m.kind == "bat");
            foreach (Monster m in new[]{ skeleton, bat })
            {
                if (!m) continue;
                var r = m.GetComponentInChildren<SkinnedMeshRenderer>();
                float h = r ? r.bounds.size.y : 0f;
                Check(r && h > .3f && h < 2.4f, "A " + m.kind + " stands " + h.ToString("0.00") + " m tall");
            }
            if (skeleton)
            {
                player.TeleportTo(skeleton.transform.position + Vector3.up * .3f - skeleton.transform.forward * 4f);
                yield return new WaitForSeconds(1.2f);
                MarketShot("4 skeleton by night");
            }
            clock?.Set(clock.Day, clock.Season, clock.Year, 10f * 60f);
            player.ReturnHome();
            // ---- The market street by day.
            VillageShop tailor = Array.Find(counters, c => c.shop == "tailor"), tackle = Array.Find(counters, c => c.shop == "tackle");
            if (tailor && tackle)
            {
                Vector3 street = (tailor.transform.position + tackle.transform.position) * .5f;
                if (Solidity.Floor(street + Vector3.up * 4f, 1f, 10f, 4f, out float y)) street.y = y;
                player.TeleportTo(street + Vector3.up * .3f);
                yield return new WaitForSeconds(1.5f);
                MarketShot("5 market street");
            }
            yield return new WaitForSeconds(.5f);
        }
    }
}
