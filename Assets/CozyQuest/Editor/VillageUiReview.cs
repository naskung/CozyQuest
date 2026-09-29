using System.Collections;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace CozyQuest.Editor
{
    // Plays the scene and screenshots the Game view with the HUD, the open bag and the open wardrobe, so the
    // screen-space UI can be judged without anyone playing. Output: Library/CozyQuestUi/*.png.
    [InitializeOnLoad]
    public static class VillageUiReview
    {
        static double nextWatch;
        static VillageUiReview()
        {
            EditorApplication.playModeStateChanged += state =>
            {
                if (state != PlayModeStateChange.EnteredPlayMode) return;
                bool craft = SessionState.GetBool("CozyQuest.UiCraft", false), world = SessionState.GetBool("CozyQuest.UiWorld", false), home = SessionState.GetBool("CozyQuest.UiHomestead", false);
                bool life = SessionState.GetBool("CozyQuest.UiSurvival", false), town = SessionState.GetBool("CozyQuest.UiTown", false);
                if (!SessionState.GetBool("CozyQuest.Ui", false) && !craft && !world && !home && !life && !town) return;
                SessionState.SetBool("CozyQuest.Ui", false); SessionState.SetBool("CozyQuest.UiCraft", false); SessionState.SetBool("CozyQuest.UiWorld", false); SessionState.SetBool("CozyQuest.UiHomestead", false);
                SessionState.SetBool("CozyQuest.UiSurvival", false); SessionState.SetBool("CozyQuest.UiTown", false);
                var runner = new GameObject("Temporary UI review").AddComponent<VillageUiReviewRunner>();
                runner.craftOnly = craft; runner.worldOnly = world; runner.homesteadOnly = home; runner.survivalOnly = life; runner.townOnly = town;
            };
            EditorApplication.update += Watch;
        }
        static void Watch()
        {
            if (EditorApplication.timeSinceStartup < nextWatch) return;
            nextWatch = EditorApplication.timeSinceStartup + 1d;
            if (EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode) return;
            bool craft = File.Exists("Library/CozyQuestUiCraft.request"), world = File.Exists("Library/CozyQuestUiWorld.request"), home = File.Exists("Library/CozyQuestUiHomestead.request");
            bool life = File.Exists("Library/CozyQuestUiSurvival.request"), town = File.Exists("Library/CozyQuestUiTown.request");
            if (!File.Exists("Library/CozyQuestUi.request") && !craft && !world && !home && !life && !town) return;
            foreach (string pending in new[]{ "Build", "Cottage", "Garden", "Tools", "Inventory", "Art", "Hud", "Look", "Audio", "Wanderer", "Check" })
                if (File.Exists("Library/CozyQuest" + pending + ".request")) return;
            if (craft) { File.Delete("Library/CozyQuestUiCraft.request"); SessionState.SetBool("CozyQuest.UiCraft", true); EditorApplication.isPlaying = true; return; }
            if (world) { File.Delete("Library/CozyQuestUiWorld.request"); SessionState.SetBool("CozyQuest.UiWorld", true); EditorApplication.isPlaying = true; return; }
            if (home) { File.Delete("Library/CozyQuestUiHomestead.request"); SessionState.SetBool("CozyQuest.UiHomestead", true); EditorApplication.isPlaying = true; return; }
            if (life) { File.Delete("Library/CozyQuestUiSurvival.request"); SessionState.SetBool("CozyQuest.UiSurvival", true); EditorApplication.isPlaying = true; return; }
            if (town) { File.Delete("Library/CozyQuestUiTown.request"); SessionState.SetBool("CozyQuest.UiTown", true); EditorApplication.isPlaying = true; return; }
            File.Delete("Library/CozyQuestUi.request");
            Run();
        }
        [MenuItem("CozyQuest/Review HUD and windows")]
        public static void Run()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            SessionState.SetBool("CozyQuest.Ui", true);
            EditorApplication.isPlaying = true;
        }
    }
    public sealed class VillageUiReviewRunner : MonoBehaviour
    {
        const string Folder = "Library/CozyQuestUi";
        /// <summary>Only the crafting, building and fishing views (Library/CozyQuestUiCraft.request).</summary>
        public bool craftOnly;
        /// <summary>Only the streamed world past the village (Library/CozyQuestUiWorld.request).</summary>
        public bool worldOnly;
        /// <summary>Only the starter homestead, in play, afternoon and evening (Library/CozyQuestUiHomestead.request).</summary>
        public bool homesteadOnly;
        /// <summary>Only the wanderer's life: a tree breaking into logs, a rock into stone, the berry bushes, the card in
        /// several moods and the bag with berries (Library/CozyQuestUiSurvival.request).</summary>
        public bool survivalOnly;
        /// <summary>Only the town and its townsfolk: the square morning, evening and night, the smithy, the main street,
        /// the park, the farm, someone talking, and three views from above (Library/CozyQuestUiTown.request).</summary>
        public bool townOnly;
        IEnumerator Start()
        {
            Directory.CreateDirectory(Folder);
            yield return new WaitForSeconds(1f);
            var player = FindAnyObjectByType<VillagePlayer>();
            var hud = FindAnyObjectByType<VillageHud>();
            var belt = player ? player.GetComponent<PlayerToolbelt>() : null;
            var inventory = hud ? hud.GetComponent<InventoryWindow>() : null;
            var window = hud ? hud.GetComponent<CharacterWindow>() : null;
            if (!player || !belt || !inventory || !window)
            {
                File.WriteAllText("Library/CozyQuestUi.result", "FAIL: player, toolbelt, inventory or wardrobe missing\n");
                EditorApplication.isPlaying = false; yield break;
            }
            Lang.Set("en", false);
            VillageClock.Active?.Set(1, Season.Spring, 1, 10 * 60f);
            player.Bag.Add(Items.Crop("turnip", 3), 6); player.Bag.Add(Items.Wood, 12); player.Bag.Add(Items.Crop("beet", 5), 3);
            if (townOnly)
            {
                yield return Town(player);
                File.WriteAllText("Library/CozyQuestUiTown.result", "PASS: town review saved to " + Folder + "\n");
                EditorApplication.isPlaying = false; yield break;
            }
            if (survivalOnly)
            {
                yield return Survival(player, belt, hud, inventory);
                File.WriteAllText("Library/CozyQuestUiSurvival.result", "PASS: survival review saved to " + Folder + "\n");
                EditorApplication.isPlaying = false; yield break;
            }
            if (homesteadOnly)
            {
                yield return StarterHomestead(player);
                File.WriteAllText("Library/CozyQuestUiHomestead.result", "PASS: homestead review saved to " + Folder + "\n");
                EditorApplication.isPlaying = false; yield break;
            }
            if (worldOnly)
            {
                yield return World(player, hud);
                File.WriteAllText("Library/CozyQuestUiWorld.result", "PASS: world review saved to " + Folder + "\n");
                EditorApplication.isPlaying = false; yield break;
            }
            if (craftOnly)
            {
                yield return Wild(player, hud);
                yield return Mapping(player, hud);
                yield return Crafting(player, belt, hud);
                File.WriteAllText("Library/CozyQuestUiCraft.result", "PASS: craft review saved to " + Folder + "\n");
                EditorApplication.isPlaying = false; yield break;
            }
            yield return Capture("hud");
            belt.Select(ToolKind.Hoe); belt.SetPattern(6, false); yield return new WaitForSeconds(.2f);
            yield return Capture("hud-pattern");
            hud.SetPickerOpen(true); yield return null;
            yield return Capture("pattern-picker");
            hud.SetPickerOpen(false); belt.SetPattern(0, false);
            belt.SelectSlot(1); yield return new WaitForSeconds(.4f);
            yield return Capture("hud-axe");
            inventory.SetOpen(true); yield return new WaitForSeconds(.2f);
            yield return Capture("inventory");
            window.SetOpen(true); yield return new WaitForSeconds(.4f);
            yield return Capture("wardrobe-hats");
            window.Show(Garment.Face); yield return null;
            yield return Capture("wardrobe-face");
            window.Show(Garment.Bag); yield return null;
            for (int i = 0; i < window.Listed.Count; i++) if (window.Listed[i] != null && window.Listed[i].id == "rucksack") window.Choose(i);
            yield return new WaitForSeconds(.2f);
            yield return Capture("wardrobe-bags");
            window.SetOpen(false); inventory.SetOpen(true); yield return new WaitForSeconds(.2f);
            yield return Capture("inventory-rucksack");
            inventory.SetOpen(false);
            var settings = hud.GetComponent<SettingsWindow>();
            var info = hud.GetComponent<InfoWindow>();
            if (settings)
            {
                settings.SetOpen(true); yield return new WaitForSeconds(.2f);
                yield return Capture("settings");
                settings.Listen(Control.Jump); yield return null;
                yield return Capture("settings-waiting");
                settings.ShowSound(true); yield return null;
                yield return Capture("settings-sound");
                settings.SetOpen(false);
            }
            if (info) { info.SetOpen(true); yield return new WaitForSeconds(.2f); yield return Capture("info"); info.SetOpen(false); }
            belt.Select(ToolKind.Axe); yield return null;
            belt.DropSelected(); yield return new WaitForSeconds(.8f);
            yield return Capture("dropped");
            // Seeds of a few crops in the hotbar, each pouch marked with its crop, and the seed stall.
            var seeds = hud.GetComponent<SeedWindow>();
            if (seeds && seeds.catalog)
            {
                foreach (string id in new[]{ "carrot", "tomato", "pumpkin" }) belt.GiveSeeds(id, 5);
                seeds.SetOpen(true); yield return new WaitForSeconds(.2f);
                yield return Capture("seed-stall");
                seeds.ShowGroup(CropGroup.Fruiting); yield return null;
                yield return Capture("seed-stall-fruiting");
                seeds.SetOpen(false); yield return null;
                yield return Capture("hud-seeds");
                yield return CropField(player, belt, seeds.catalog, hud);
                yield return Languages(player, belt, hud, seeds);
                yield return Times(player, hud);
            }
            yield return Mapping(player, hud);
            yield return Crafting(player, belt, hud);
            File.WriteAllText("Library/CozyQuestUi.result", "PASS: UI review saved to " + Folder + " (" + Screen.width + "x" + Screen.height + ")\n");
            EditorApplication.isPlaying = false;
        }
        // A block of meadow plots, each with a different crop at a different stage, seen from the game camera; then the
        // can watering one of them, and the can at the well.
        static IEnumerator CropField(VillagePlayer player, PlayerToolbelt belt, CropCatalog catalog, VillageHud hud)
        {
            MeadowFarming field = belt.field;
            var canvas = hud.GetComponent<Canvas>();
            float t = MeadowFarming.TileSize;
            Vector3 corner = Vector3.zero; bool found = false;
            // For this shot only, the meadow's bushes give way (the old open spot is the pond now).
            var bushes = new System.Collections.Generic.List<Transform>();
            foreach (Transform node in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None)) if (node.name == "Leafy bush") bushes.Add(node);
            var kept = new System.Collections.Generic.List<Bounds>();
            foreach (Bounds area in field.protectedGround)
            {
                bool bush = false;
                foreach (Transform b in bushes) foreach (Renderer r in b.GetComponentsInChildren<Renderer>())
                    if ((r.bounds.center - area.center).sqrMagnitude < .01f || Mathf.Abs(r.bounds.center.x - area.center.x) < .01f && Mathf.Abs(r.bounds.center.z - area.center.z) < .01f) bush = true;
                if (!bush) kept.Add(area);
            }
            field.protectedGround = kept.ToArray();
            for (float x = 3f; x < 14f && !found; x += t) for (float z = -16f; z < 10f && !found; z += t)
                found = Clear(x, z);
            // The old spot east of the green is the pond now: look over the whole meadow, a half tile at a time.
            for (float x = -17f; x < 14f && !found; x += t * .5f) for (float z = -17f; z < 12f && !found; z += t * .5f)
                found = Clear(x, z);
            bool Clear(float x, float z)
            {
                bool clear = true;
                for (int i = 0; i < 6 && clear; i++) for (int j = 0; j < 4 && clear; j++)
                {
                    var at = new Vector3(x + i * t, 0, z + j * t);
                    player.TeleportTo(at - Vector3.forward * 1.35f + Vector3.up * .06f);
                    clear = field.CanTill(player, at, out _, MeadowFarming.Reach, false);
                }
                if (clear) corner = new Vector3(x, 0, z);
                return clear;
            }
            if (!found) yield break;
            foreach (Transform b in bushes)
                if (b.position.x > corner.x - 1.2f && b.position.x < corner.x + 6 * t + .6f && b.position.z > corner.z - 1.2f && b.position.z < corner.z + 4 * t + .6f) b.gameObject.SetActive(false);
            string[][] rows =
            {
                new[]{ "sweetpotato", "pumpkin", "watermelon", "zucchini", "cantaloupe", "butternut" },
                new[]{ "corn", "sunflower", "tomato", "bellpepper", "eggplant", "runnerbeans" },
                new[]{ "wheat", "lettuce", "cauliflower", "broccoli", "chard", "leek" },
                new[]{ "carrot", "onion", "strawberry", "lavender", "basil", "brussels" },
            };
            // The fruiting row is caught in flower, the stage before the crop.
            float[] stage = { 1f, .8f, .55f, 1f };
            for (int j = 0; j < 4; j++) for (int i = 0; i < 6; i++)
            {
                var at = corner + new Vector3(i * t, 0, (3 - j) * t);
                player.TeleportTo(at - Vector3.forward * 1.35f + Vector3.up * .06f);
                field.Cut(at);
                FarmPlot plot = field.Till(player, at, out _);
                if (!plot) continue;
                plot.Sow(catalog.Find(rows[j][i]));
                plot.GrowTo(j == 3 && i >= 3 ? .2f : stage[j]);
            }
            yield return null;
            player.TeleportTo(corner + new Vector3(2.5f * t, .06f, -2.4f)); player.model.rotation = Quaternion.identity;
            player.view.GetComponent<VillageCamera>().Snap();
            canvas.enabled = false; yield return new WaitForSeconds(.5f);
            yield return Capture("crop-field");
            canvas.enabled = true;
            // Close up, from the front and from the side, to judge the plants themselves.
            Vector3 middle = corner + new Vector3(2.5f * t, .3f, 1.5f * t);
            player.model.gameObject.SetActive(false);
            Shoot(middle, new Vector3(-1.2f, 2.6f, -5.2f), Folder + "/crop-closeup.png");
            Shoot(middle, new Vector3(5.6f, 2.2f, -2.2f), Folder + "/crop-closeup-side.png");
            player.model.gameObject.SetActive(true);
            // Watering: a young plot in the third row, poured on from in front.
            FarmPlot young = field.PlotAt(corner + new Vector3(2 * t, 0, t));
            if (young)
            {
                player.TeleportTo(young.transform.position - Vector3.forward * 1.35f + Vector3.up * .06f); player.model.rotation = Quaternion.identity;
                player.view.GetComponent<VillageCamera>().Snap();
                belt.Select(ToolKind.WateringCan); yield return new WaitForSeconds(.8f);
                belt.UseSelected();
                yield return new WaitForSeconds(VillageWalkAnimation.PourTime * .5f);
                yield return Capture("watering");
                yield return new WaitForSeconds(VillageWalkAnimation.PourTime * .3f);
                yield return Capture("watered");
            }
            if (field.well)
            {
                player.TeleportTo(field.well.position + new Vector3(0, .06f, -1.5f)); player.model.rotation = Quaternion.identity;
                player.view.GetComponent<VillageCamera>().Snap();
                yield return new WaitForSeconds(.5f);
                yield return Capture("well");
            }
        }
        // Wild things: the meadow on a summer morning, the pond, and a summer night.
        static IEnumerator Wild(VillagePlayer player, VillageHud hud)
        {
            Wildlife wild = Wildlife.Active; VillageClock clock = VillageClock.Active;
            if (!wild || !clock) yield break;
            var canvas = hud.GetComponent<Canvas>(); var view = player.view.GetComponent<VillageCamera>();
            (string name, Vector3 at, float hour)[] shots = { ("wild-meadow", new Vector3(-3f, .06f, -13f), 10f), ("wild-pond", new Vector3(8.2f, .06f, -1.8f), 16f), ("wild-night", new Vector3(-3f, .06f, -13f), 22.5f) };
            foreach (var (name, at, hour) in shots)
            {
                clock.Set(clock.Day, Season.Summer, clock.Year, hour * 60f);
                player.TeleportTo(at); view.Snap();
                yield return new WaitForSeconds(6f);
                yield return Capture(name);
            }
            clock.Set(1, Season.Spring, 1, 10 * 60f);
        }
        // The streamed world: the village's edge, open meadow and deep woods far out, the edge of the world, the
        // map out there, and the land from above.
        // The starter homestead as it plays: the green, the workshop and its yard, the bridge, the spring, in the warm
        // afternoon, and the green again at dusk with the lanterns lit.
        static IEnumerator Town(VillagePlayer player)
        {
            VillageClock clock = VillageClock.Active;
            var view = player.view ? player.view.GetComponent<VillageCamera>() : null;
            foreach (var (hour, at, name) in new[]{ (9.5f, new Vector3(-2f, .06f, -49.5f), "town-square-morning"), (18.3f, new Vector3(1f, .06f, -50.5f), "town-square-evening"),
                (22.5f, new Vector3(0f, .06f, -47.5f), "town-square-night"), (10f, new Vector3(-19f, .06f, -51.2f), "town-smithy"), (10.5f, new Vector3(0f, .06f, -31f), "town-main-street"),
                (15f, new Vector3(-20f, .06f, -77.5f), "town-park"), (9f, new Vector3(14f, .06f, -87.2f), "town-farm"),
                (7.1f, new Vector3(-28f, .06f, -52f), "town-breakfast-west-road"), (19.6f, new Vector3(27f, .06f, -52f), "town-dusk-east-road") })
            {
                clock.Set(1, Season.Spring, 1, hour * 60f);
                player.TeleportTo(at); player.model.rotation = Quaternion.identity; if (view) view.Snap();
                yield return new WaitForSeconds(1.5f);
                yield return Capture(name);
            }
            clock.Set(1, Season.Spring, 1, 9f * 60f);
            yield return null; yield return null;
            Townsfolk baker = Townsfolk.All.Find(f => f.id == "greta");
            if (baker)
            {
                player.TeleportTo(baker.transform.position + baker.transform.forward * 1.7f + Vector3.up * .06f);
                player.model.rotation = Quaternion.LookRotation(-baker.transform.forward); if (view) view.Snap();
                yield return new WaitForSeconds(.5f);
                baker.Interact(player);
                yield return new WaitForSeconds(.7f);
                yield return Capture("town-talk");
            }
            player.model.gameObject.SetActive(false);
            Shoot(new Vector3(0f, 1f, -52f), new Vector3(-16f, 20f, -24f), Folder + "/town-overview.png");
            Shoot(new Vector3(0f, 1.5f, -44f), new Vector3(-7f, 6f, -11f), Folder + "/town-inn-and-bakery.png");
            Shoot(new Vector3(-19f, 1f, -47f), new Vector3(-6f, 5f, -9f), Folder + "/town-smithy-closeup.png");
            // Gardens: a log house's and a cottage's, from the road.
            Shoot(new Vector3(-28f, 1f, -48.6f), new Vector3(-5f, 4.2f, -8.5f), Folder + "/town-garden-log-house.png");
            Shoot(new Vector3(28f, 1.2f, -49f), new Vector3(5f, 4.5f, -8.5f), Folder + "/town-garden-cottage.png");
            player.model.gameObject.SetActive(true);
            player.ReturnHome();
        }
        static IEnumerator StarterHomestead(VillagePlayer player)
        {
            VillageClock clock = VillageClock.Active;
            var view = player.view.GetComponent<VillageCamera>();
            (string name, Vector3 at, float hour)[] shots = { ("homestead-green", new Vector3(.4f, .06f, -1.5f), 16f), ("homestead-workshop", new Vector3(-6.2f, .06f, 11.6f), 16f),
                ("homestead-yard", new Vector3(-1f, .06f, 14.5f), 16f), ("homestead-bridge", new Vector3(13.8f, .5f, 6.1f), 16f), ("homestead-spring", new Vector3(15.2f, .06f, 17.2f), 16f),
                ("homestead-dusk", new Vector3(.4f, .06f, 1.5f), 19.4f) };
            foreach (var (name, at, hour) in shots)
            {
                clock.Set(3, Season.Summer, 1, hour * 60f);
                player.TeleportTo(at); view.Snap();
                yield return new WaitForSeconds(2.5f);
                yield return Capture(name);
            }
        }
        static IEnumerator World(VillagePlayer player, VillageHud hud)
        {
            VillageClock clock = VillageClock.Active;
            var view = player.view.GetComponent<VillageCamera>();
            clock.Set(3, Season.Summer, 1, 10.5f * 60f);
            // The deepest wood within reach, and the most open meadow, a few chunks out.
            Vector3 woods = new Vector3(96f, 0f, -96f), meadow = new Vector3(128f, 0f, 64f); float most = 0f, least = 1f;
            for (float x = -200f; x <= 180f; x += 12f) for (float z = -200f; z <= 180f; z += 12f)
            {
                if (Mathf.Max(Mathf.Abs(x), Mathf.Abs(z)) < 70f) continue;
                float wood = ChunkLayout.Wood(x, z);
                if (wood > most) { most = wood; woods = new Vector3(x, 0f, z); }
                if (wood < least) { least = wood; meadow = new Vector3(x, 0f, z); }
            }
            (string name, Vector3 at)[] shots = { ("world-edge-of-village", new Vector3(21f, .06f, -8f)), ("world-meadow", meadow + Vector3.up * .06f),
                ("world-woods", woods + Vector3.up * .06f), ("world-edge", new Vector3(WorldGrid.High - 7f, .06f, 20f)) };
            foreach (var (name, at) in shots)
            {
                player.TeleportTo(at); view.Snap();
                yield return new WaitForSeconds(2.5f);
                yield return Capture(name);
            }
            var map = hud.GetComponent<WorldMap>();
            player.TeleportTo(meadow + Vector3.up * .06f); view.Snap();
            yield return new WaitForSeconds(1.2f);
            if (map) { map.SetOpen(true); yield return new WaitForSeconds(.8f); yield return Capture("world-map"); map.SetOpen(false); yield return null; }
            // Close up: a drift of wildflowers in the grass of the meadow chunk.
            WorldChunk here = WorldStreamer.Active ? WorldStreamer.Active.ChunkAt(meadow) : null;
            if (here && here.Layout.flowers.Count > 0)
            {
                ChunkLayout.Plant flower = here.Layout.flowers[here.Layout.flowers.Count / 2];
                Shoot(flower.at + Vector3.up * .2f, new Vector3(1.4f, 1.1f, -2f), Folder + "/world-flowers-close.png");
                if (here.Layout.tufts.Count > 0) Shoot(here.Layout.tufts[0].at + Vector3.up * .3f, new Vector3(1.6f, 1.2f, -2.4f), Folder + "/world-tuft-close.png");
            }
            player.ReturnHome(); view.Snap(); yield return new WaitForSeconds(1.5f);
            Shoot(new Vector3(20f, 0f, 20f), new Vector3(40f, 55f, -75f), Folder + "/world-from-above.png");
            Shoot(new Vector3(0f, 2f, 40f), new Vector3(0f, 14f, -70f), Folder + "/world-looking-out.png");
            clock.Set(1, Season.Spring, 1, 10 * 60f);
        }
        // The minimap in the corner, and the whole map open, in English and in Thai.
        static IEnumerator Mapping(VillagePlayer player, VillageHud hud)
        {
            var map = hud.GetComponent<WorldMap>();
            if (!map) yield break;
            player.ReturnHome(); player.view.GetComponent<VillageCamera>().Snap();
            yield return new WaitForSeconds(1.1f);
            yield return Capture("map-minimap");
            map.SetOpen(true); yield return new WaitForSeconds(.7f);
            yield return Capture("map-open");
            Lang.Set("th", false); yield return new WaitForSeconds(.3f);
            yield return Capture("map-open-th");
            Lang.Set("en", false);
            map.SetOpen(false); yield return null;
        }
        // The CRAFT tab, the stall's bait, the new well and the pond, a catch from the dock, the hammer's palette and ghost,
        // a cabin built from a plan (outside, inside and close up), and a rock.
        static IEnumerator Crafting(VillagePlayer player, PlayerToolbelt belt, VillageHud hud)
        {
            var canvas = hud.GetComponent<Canvas>();
            var view = player.view.GetComponent<VillageCamera>();
            PlayerBag bag = player.Bag;
            bag.Add(Items.Wood, 30); bag.Add(Items.Fibre, 20); bag.Add(Items.Stone, 10); bag.Add(Items.Crop("corn", 3), 2); bag.Add(Items.Bait("worm"), 8);
            var inventory = hud.GetComponent<InventoryWindow>(); var craft = hud.GetComponent<CraftPanel>();
            if (inventory && craft)
            {
                inventory.SetOpen(true); inventory.ShowCraft(true); craft.Choose(System.Array.FindIndex(Recipes.All, r => r.id == "fly_bait")); yield return new WaitForSeconds(.2f);
                yield return Capture("craft-tab");
                craft.Choose(System.Array.FindIndex(Recipes.All, r => r.id == "hammer")); yield return null;
                yield return Capture("craft-tab-hammer");
                // The furniture, by category: a chest, a campfire, a garden arch; and the home in Thai.
                foreach (string piece in new[]{ "small_chest", "campfire", "garden_arch" })
                { craft.Choose(System.Array.FindIndex(Recipes.All, r => r.furniture == piece)); yield return new WaitForSeconds(.1f); yield return Capture("craft-" + piece); }
                craft.Choose(System.Array.FindIndex(Recipes.All, r => r.furniture == "sofa")); Lang.Set("th", false); yield return new WaitForSeconds(.2f);
                yield return Capture("craft-sofa-th"); Lang.Set("en", false); yield return null;
                craft.Choose(System.Array.FindIndex(Recipes.All, r => r.id == "hammer")); yield return null;
                foreach (string code in new[]{ "th", "ar", "ja" }) { Lang.Set(code, false); yield return new WaitForSeconds(.2f); yield return Capture("craft-tab-" + code); }
                Lang.Set("en", false); yield return null;
                inventory.ShowCraft(false); yield return null;
                yield return Capture("craft-bag-tab");
                inventory.SetOpen(false);
            }
            // The homestead at work: a station's window mid-job, a chest, a stall, the lockbox, a letter, a sign's name,
            // an animal home; then a few pieces out in the evening light, with the buffs on the HUD.
            var window = hud.GetComponent<FurnitureWindow>();
            FurnitureWorld furniture = FurnitureWorld.Ensure();
            if (window)
            {
                Vector3 Free(string id)
                {
                    for (int ring = 2; ring <= 9; ring++) foreach (Vector3 d in new[]{ Vector3.forward, Vector3.right, Vector3.left, Vector3.back })
                    {
                        Vector3 at = FurnitureWorld.Snap(player.transform.position + d * ring);
                        if (furniture.CanPlace(id, at, 0, player, out _)) return at;
                    }
                    return player.transform.position + Vector3.forward * 3f;
                }
                FurnitureInstance fire = furniture.Place("campfire", Free("campfire"), 0);
                bag.Add(Items.Catch("carp", 3), 2); bag.Add(Items.Crop("potato", 2), 3);
                fire.AddFuel(bag); fire.StartWork(Workshop.Find("grilled_fish"), 2, Stock.Round(bag, fire.transform.position));
                VillageClock.Active.Skip(20f); yield return null; yield return null;
                FurnitureWindow.Open(fire, player); yield return new WaitForSeconds(.2f); yield return Capture("home-campfire");
                window.SetOpen(false);
                FurnitureInstance chest = furniture.Place("small_chest", Free("small_chest"), 0);
                chest.Put(bag, Items.Stone); chest.Put(bag, Items.Bait("worm"));
                FurnitureWindow.Open(chest, player); yield return new WaitForSeconds(.2f); yield return Capture("home-chest");
                window.SetOpen(false);
                FurnitureInstance stall = furniture.Place("market_stall", Free("market_stall"), 0);
                FurnitureWindow.Open(stall, player); yield return new WaitForSeconds(.2f); yield return Capture("home-stall");
                window.SetOpen(false);
                FurnitureInstance coop = furniture.Place("animal_coop", Free("animal_coop"), 0);
                bag.Add(Items.Crop("wheat", 1), 4); coop.AddFeed(bag); coop.state.stock = 3;
                FurnitureWindow.Open(coop, player); yield return new WaitForSeconds(.2f); yield return Capture("home-coop");
                window.SetOpen(false);
                FurnitureInstance mailbox = furniture.Place("mailbox", Free("mailbox"), 0);
                Homestead.PostLetter(furniture.home);
                FurnitureWindow.Open(mailbox, player); yield return new WaitForSeconds(.2f); yield return Capture("home-letter");
                Lang.Set("th", false); yield return new WaitForSeconds(.2f); yield return Capture("home-letter-th"); Lang.Set("en", false); yield return null;
                window.SetOpen(false);
                FurnitureInstance oven = furniture.Place("clay_oven", Free("clay_oven"), 0);
                FurnitureWindow.Open(oven, player); Lang.Set("th", false); yield return new WaitForSeconds(.2f); yield return Capture("home-oven-th"); Lang.Set("en", false); yield return null;
                window.SetOpen(false);
                FurnitureInstance post = furniture.Place("signpost", Free("signpost"), 0);
                FurnitureWindow.Open(post, player); yield return new WaitForSeconds(.2f); yield return Capture("home-sign");
                window.SetOpen(false);
                PlayerBuffs.Active?.Give(Buff.WellFed, 2f); PlayerBuffs.Active?.Give(Buff.Lucky, 5f);
                VillageClock.Active.Set(VillageClock.Active.Day, VillageClock.Active.Season, VillageClock.Active.Year, 19.5f * 60f);
                FurnitureInstance lamp = furniture.Place("lantern_post", Free("lantern_post"), 0); bag.Add(Goods.Item("lamp_oil"), 1); lamp.Toggle(player);
                FurnitureInstance planter = furniture.Place("planter_box", Free("planter_box"), 0); planter.state.crop = "carrot"; planter.state.sown = true; planter.state.growth = .8f;
                yield return new WaitForSeconds(.6f); yield return Capture("home-evening");
                player.model.gameObject.SetActive(false);
                Shoot(planter.transform.position + Vector3.up * .35f, new Vector3(-1.1f, 1f, -1.8f), Folder + "/home-planter.png");
                Shoot(lamp.transform.position + Vector3.up * 1f, new Vector3(-1.6f, 1.2f, -2.8f), Folder + "/home-lamp.png");
                Shoot(fire.transform.position + Vector3.up * .3f, new Vector3(-1.2f, 1.1f, -2f), Folder + "/home-fire.png");
                player.model.gameObject.SetActive(true);
                furniture.Restore(null);
                PlayerBuffs.Active?.Clear();
                VillageClock.Active.Set(VillageClock.Active.Day, VillageClock.Active.Season, VillageClock.Active.Year, 12f * 60f);
            }
            var seeds = hud.GetComponent<SeedWindow>();
            if (seeds) { seeds.SetOpen(true); seeds.ShowTab(SeedWindow.Supplies); yield return new WaitForSeconds(.2f); yield return Capture("stall-supplies"); seeds.SetOpen(false); }
            MeadowFarming field = belt.field;
            if (field && field.well)
            {
                player.TeleportTo(field.well.position + new Vector3(-.3f, .06f, -1.9f)); player.model.rotation = Quaternion.identity; view.Snap();
                yield return new WaitForSeconds(.5f); yield return Capture("well-new");
                player.model.gameObject.SetActive(false);
                Shoot(field.well.position + Vector3.up * 1.2f, new Vector3(-2.2f, 1.6f, -4.2f), Folder + "/well-closeup.png");
                player.model.gameObject.SetActive(true);
            }
            // The pond from its bank, and fishing from the dock.
            player.TeleportTo(new Vector3(7.4f, .06f, -1.2f)); player.model.rotation = Quaternion.LookRotation(Vector3.right); view.Snap();
            yield return new WaitForSeconds(.5f); yield return Capture("pond");
            player.model.gameObject.SetActive(false);
            Shoot(new Vector3(12.1f, .2f, .3f), new Vector3(-3.5f, 4.2f, -7.5f), Folder + "/pond-closeup.png");
            player.model.gameObject.SetActive(true);
            var rod = player.GetComponent<FishingRod>();
            if (rod)
            {
                belt.Select(ToolKind.FishingRod); yield return new WaitForSeconds(.7f);
                player.TeleportTo(new Vector3(10.75f, .26f, .3f)); player.model.rotation = Quaternion.LookRotation(Vector3.right); view.Snap();
                yield return new WaitForSeconds(.5f); yield return Capture("fishing-ready");
                rod.QuickBite = 2.2f; rod.Hand = game => game == null || game.Fish > game.Zone + game.Size * .5f;
                belt.UseSelected();
                yield return new WaitForSeconds(1.6f); yield return Capture("fishing-waiting");
                float waited = 0f;
                while (rod.Now != FishingRod.State.Reeling && waited < 6f) { waited += Time.deltaTime; yield return null; }
                yield return new WaitForSeconds(1.2f); yield return Capture("fishing-reeling");
                waited = 0f;
                while (rod.Now != FishingRod.State.Idle && waited < 20f) { waited += Time.deltaTime; yield return null; }
                yield return new WaitForSeconds(.2f); yield return Capture("fishing-caught");
                rod.QuickBite = null; rod.Hand = null;
            }
            // The hammer: its palette and a ghost, then a cabin from a plan.
            var build = player.GetComponent<BuildTool>(); BuildWorld world = BuildWorld.Active;
            if (build && world && world.catalog)
            {
                build.IgnorePointer = true;
                belt.Select(ToolKind.Hammer); yield return new WaitForSeconds(.7f);
                Blueprint cabin = world.catalog.Plan("log_cabin");
                int planIndex = System.Array.FindIndex(world.catalog.blueprints, b => b.id == "log_cabin");
                Vector3Int origin = new Vector3Int(-9, 0, 12); bool found = false;
                // Open meadow south-east of the green first.
                var tries = new System.Collections.Generic.List<Vector3Int>();
                for (int x = -12; x <= 18; x++) for (int z = -16; z <= 14; z++) tries.Add(new Vector3Int(x, 0, z));
                tries.Sort((a, b) => (new Vector2(a.x - 9, a.z + 12)).sqrMagnitude.CompareTo((new Vector2(b.x - 9, b.z + 12)).sqrMagnitude));
                // Where plans already stand for the review: the next keeps well away, so none stands in another's picture.
                var taken = new System.Collections.Generic.List<Vector3Int>();
                // No wild tree between a plan and the camera looking at it from its centre + view.
                bool InView(Vector3 centre, Vector3 view)
                {
                    WorldStreamer streamer = WorldStreamer.Active;
                    if (!streamer) return true;
                    Vector2 a = new Vector2(centre.x, centre.z), ab = new Vector2(view.x, view.z);
                    foreach (Vector2Int chunk in streamer.Loaded)
                    {
                        ChunkLayout layout = streamer.LayoutOf(chunk);
                        if (layout == null) continue;
                        foreach (ChunkLayout.Plant tree in layout.trees)
                        {
                            Vector2 p = new Vector2(tree.at.x, tree.at.z);
                            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
                            if ((a + ab * t - p).sqrMagnitude < 3.2f * 3.2f) return false;
                        }
                    }
                    return true;
                }
                bool Spot(Blueprint plan, out Vector3Int where, Vector3 view = default)
                {
                    foreach (Vector3Int at in tries)
                    {
                        bool ok = !taken.Exists(t => (t - at).sqrMagnitude < 16 * 16) && (view == Vector3.zero || InView(world.Centre(at), view));
                        foreach (BlueprintCell c in plan.cells) if (world.Blocked(at + c.at, world.catalog.Find(c.block), null, false) != null) { ok = false; break; }
                        // Room in front to stand and look.
                        for (int step = 1; ok && step <= 3; step++) ok = world.Blocked(at + new Vector3Int(0, 0, -plan.size.z / 2 - step), world.catalog.blocks[0], null) == null;
                        if (ok) { where = at; return true; }
                    }
                    where = default; return false;
                }
                found = Spot(cabin, out origin);
                if (!found)
                {
                    var why = new System.Text.StringBuilder();
                    foreach (var probe in new[]{ new Vector3Int(9, 0, -12), new Vector3Int(6, 0, -14), new Vector3Int(-10, 0, 10), new Vector3Int(12, 0, 8) })
                        foreach (BlueprintCell c in cabin.cells)
                        {
                            string reason = world.Blocked(probe + c.at, world.catalog.Find(c.block), null, false);
                            if (reason == null) continue;
                            why.Append(probe + " cell " + (probe + c.at) + " " + c.block + ": " + reason);
                            foreach (Collider hit in Physics.OverlapBox(world.Centre(probe + c.at), Vector3.one * .45f, Quaternion.identity, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                                why.Append(" [" + hit.name + "]");
                            why.Append("\n"); break;
                        }
                    File.WriteAllText("Library/CozyQuestUiCraft.why", why.ToString());
                }
                if (found)
                {
                    player.TeleportTo(world.Base(origin) + new Vector3(0, .06f, -5.5f)); player.model.rotation = Quaternion.identity; view.Snap();
                    build.Select(true, planIndex); build.AimAt(origin); yield return new WaitForSeconds(.4f);
                    yield return Capture("build-plan-ghost");
                    build.Select(false, System.Array.FindIndex(world.catalog.blocks, b => b.id == "window")); build.Turn(); build.Turn(); build.AimAt(origin + new Vector3Int(0, 0, -2));
                    yield return new WaitForSeconds(.3f); yield return Capture("build-block-ghost");
                    // The palette: the walls tab in brick, and the roofs tab in slate.
                    build.SelectCategory(BuildCategory.Walls); build.SelectDesign("wall"); build.SelectMaterial("brick");
                    yield return new WaitForSeconds(.3f); yield return Capture("build-palette-walls");
                    build.SelectCategory(BuildCategory.Roofs); build.SelectMaterial("slate");
                    yield return new WaitForSeconds(.3f); yield return Capture("build-palette-roofs");
                    // A tab of more designs than cards, on its second page, and the landscape tab.
                    var walls = world.catalog.Designs(BuildCategory.Walls);
                    build.SelectCategory(BuildCategory.Walls); build.SelectDesign(walls[walls.Count - 1]);
                    yield return new WaitForSeconds(.3f); yield return Capture("build-palette-walls-page2");
                    build.SelectCategory(BuildCategory.Landscape);
                    yield return new WaitForSeconds(.3f); yield return Capture("build-palette-landscape");
                    foreach (BlueprintCell c in cabin.cells) world.Place(origin + c.at, world.catalog.Find(c.block), c.turn);
                    build.Select(false, 0); belt.Select(ToolKind.Hoe); yield return new WaitForSeconds(.5f);
                    view.Snap(); canvas.enabled = false; yield return new WaitForSeconds(.3f);
                    yield return Capture("build-cabin");
                    canvas.enabled = true;
                    player.model.gameObject.SetActive(false);
                    Shoot(world.Centre(origin) + Vector3.up * .8f, new Vector3(-4.5f, 3.2f, -7.5f), Folder + "/build-cabin-closeup.png");
                    Shoot(world.Centre(origin) + Vector3.up * .8f, new Vector3(6.5f, 3.8f, 5.5f), Folder + "/build-cabin-back.png");
                    player.model.gameObject.SetActive(true);
                    player.TeleportTo(world.Base(origin) + new Vector3(0, BuildWorld.SlabTop + .06f, 0)); view.Snap(); yield return new WaitForSeconds(.5f);
                    yield return Capture("build-cabin-inside");
                    // The stone house, the hut and the pen beside it, for a look at every block.
                    // Out of the cabin first, so no roofs are hidden, then a moment for the new blocks to be drawn. The meadow
                    // has no room left for the larger plans, so they go out east into the wild, its ground loaded first.
                    player.ReturnHome(); yield return null;
                    var wild = new Vector3(52f, 0f, 6f);
                    player.TeleportTo(wild + new Vector3(0f, .06f, 0f)); view.Snap(); yield return new WaitForSeconds(1f);
                    tries.Clear();
                    for (int x = -30; x <= 30; x++) for (int z = -30; z <= 30; z++) tries.Add(new Vector3Int(Mathf.RoundToInt(wild.x) + x, 0, Mathf.RoundToInt(wild.z) + z));
                    tries.Sort((a, b) => (new Vector2(a.x - wild.x, a.z - wild.z)).sqrMagnitude.CompareTo((new Vector2(b.x - wild.x, b.z - wild.z)).sqrMagnitude));
                    var missed = new System.Collections.Generic.List<string>();
                    foreach (string id in new[]{ "stone_house", "garden_hut", "fenced_pen", "timber_cottage", "brick_house", "village_cottage", "open_workshop" })
                    {
                        Blueprint plan = world.catalog.Plan(id);
                        if (!Spot(plan, out Vector3Int at, new Vector3(-4.5f, 3.2f, -7.5f))) { missed.Add(id); continue; }
                        taken.Add(at);
                        foreach (BlueprintCell c in plan.cells) world.Place(at + c.at, world.catalog.Find(c.block), c.turn);
                        yield return new WaitForSeconds(.2f);
                        player.model.gameObject.SetActive(false);
                        Shoot(world.Centre(at) + Vector3.up * .8f, new Vector3(-4.5f, 3.2f, -7.5f), Folder + "/build-" + id + ".png");
                        player.model.gameObject.SetActive(true);
                    }
                    // A little garden from the landscape tab: a lane, flowers, water with lilies and brook stones, a bank,
                    // turf rising to a hedge, and young trees.
                    string[,] ground =
                    {
                        { "stone_lane", "stone_lane", "stone_lane", "stone_lane", "stone_lane", "stone_lane" },
                        { "flower_bed", "wildflowers", "lily_pond", "pond_water", "brook_stones", "boulder" },
                        { "grass_slope", "grass_block", "pond_bank", "pond_bank", "reeds", "young_tree" },
                        { "grass_block", "grass_block", "hedge", "hedge", "fir_tree", "topiary" },
                    };
                    var gardenCells = new System.Collections.Generic.List<BlueprintCell>();
                    for (int z = 0; z < 4; z++)
                        for (int x = 0; x < 6; x++)
                        {
                            string id = ground[z, x];
                            gardenCells.Add(new BlueprintCell { at = new Vector3Int(x - 3, 0, z - 2), block = id, turn = id == "pond_bank" || id == "grass_slope" ? 2 : 0 });
                        }
                    gardenCells.Add(new BlueprintCell { at = new Vector3Int(-2, 1, 1), block = "birch_tree" });
                    gardenCells.Add(new BlueprintCell { at = new Vector3Int(-3, 1, 1), block = "ferns" });
                    var garden = new Blueprint { id = "review_garden", size = new Vector3Int(6, 3, 4), cells = gardenCells.ToArray() };
                    if (System.Array.TrueForAll(garden.cells, c => world.catalog.Find(c.block) != null) && Spot(garden, out Vector3Int plot, new Vector3(-3.5f, 5.2f, -8.5f)))
                    {
                        foreach (BlueprintCell c in garden.cells) world.Place(plot + c.at, world.catalog.Find(c.block), c.turn);
                        yield return new WaitForSeconds(.2f);
                        player.model.gameObject.SetActive(false);
                        Shoot(world.Centre(plot) + Vector3.up * .3f, new Vector3(-3.5f, 5.2f, -8.5f), Folder + "/build-landscape-garden.png");
                        player.model.gameObject.SetActive(true);
                    }
                    else missed.Add("review_garden");
                    if (missed.Count > 0) File.WriteAllText("Library/CozyQuestUiCraft.why", "No room for: " + string.Join(", ", missed) + "\n");
                    player.ReturnHome(); yield return null;
                }
                build.IgnorePointer = false;
            }
            var rock = Object.FindAnyObjectByType<BreakableRock>();
            if (rock)
            {
                belt.Select(ToolKind.Hammer); yield return new WaitForSeconds(.5f);
                player.TeleportTo(rock.transform.position + new Vector3(0, .06f, -1.6f)); player.model.rotation = Quaternion.identity; view.Snap();
                yield return new WaitForSeconds(.5f); yield return Capture("rock");
            }
        }
        // The HUD, the seed stall and Settings in each language.
        static IEnumerator Languages(VillagePlayer player, PlayerToolbelt belt, VillageHud hud, SeedWindow seeds)
        {
            var settings = hud.GetComponent<SettingsWindow>();
            player.ReturnHome(); player.view.GetComponent<VillageCamera>().Snap();
            belt.Select(ToolKind.WateringCan);
            foreach (string code in new[]{ "th", "zh", "ja", "ko", "ru", "ar" })
            {
                Lang.Set(code, false); yield return new WaitForSeconds(.3f);
                yield return Capture("lang-" + code + "-hud");
                seeds.SetOpen(true); seeds.ShowGroup(CropGroup.Fruiting); yield return new WaitForSeconds(.2f);
                yield return Capture("lang-" + code + "-stall");
                seeds.SetOpen(false);
                if (settings && (code == "th" || code == "ar"))
                {
                    settings.SetOpen(true); settings.Show(SettingsWindow.Page.Controls); yield return new WaitForSeconds(.2f);
                    yield return Capture("lang-" + code + "-settings");
                    settings.Show(SettingsWindow.Page.Language); yield return null;
                    yield return Capture("lang-" + code + "-languages");
                    settings.SetOpen(false);
                }
            }
            Lang.Set("en", false); yield return null;
            if (settings) { settings.SetOpen(true); settings.Show(SettingsWindow.Page.Saves); yield return new WaitForSeconds(.2f); yield return Capture("settings-saves"); settings.SetOpen(false); }
        }
        // The same view at dusk, at night, and in autumn and winter.
        static IEnumerator Times(VillagePlayer player, VillageHud hud)
        {
            VillageClock clock = VillageClock.Active;
            if (!clock) yield break;
            player.ReturnHome(); player.view.GetComponent<VillageCamera>().Snap();
            (int hour, Season season, string name)[] moments = { (7, Season.Spring, "morning"), (19, Season.Spring, "dusk"), (23, Season.Spring, "night"), (13, Season.Autumn, "autumn"), (13, Season.Winter, "winter") };
            foreach (var (hour, season, name) in moments)
            {
                clock.Set(3, season, 1, hour * 60f); yield return new WaitForSeconds(.3f);
                yield return Capture("time-" + name);
            }
            clock.Set(1, Season.Spring, 1, 10 * 60f);
        }
        static void Shoot(Vector3 focus, Vector3 offset, string path)
        {
            const int width = 1100, height = 640;
            var go = new GameObject("Review camera") { hideFlags = HideFlags.HideAndDontSave };
            var camera = go.AddComponent<Camera>();
            camera.fieldOfView = 40f; camera.nearClipPlane = .05f; camera.farClipPlane = 120f; camera.aspect = width / (float)height;
            var data = go.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>(); data.renderPostProcessing = false;
            go.transform.SetPositionAndRotation(focus + offset, Quaternion.LookRotation(-offset));
            var target = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
            var request = new UnityEngine.Rendering.RenderPipeline.StandardRequest { destination = target };
            if (UnityEngine.Rendering.RenderPipeline.SupportsRenderRequest(camera, request)) UnityEngine.Rendering.RenderPipeline.SubmitRenderRequest(camera, request);
            else { camera.targetTexture = target; camera.Render(); camera.targetTexture = null; }
            var previous = RenderTexture.active; RenderTexture.active = target;
            var image = new Texture2D(width, height, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, width, height), 0, 0); image.Apply();
            RenderTexture.active = previous;
            File.WriteAllBytes(path, image.EncodeToPNG());
            Object.DestroyImmediate(image); target.Release(); Object.DestroyImmediate(target); Object.DestroyImmediate(go);
        }
        // ---- The wanderer's life, in play.
        static IEnumerator Survival(VillagePlayer player, PlayerToolbelt belt, VillageHud hud, InventoryWindow inventory)
        {
            VillageClock clock = VillageClock.Active;
            var view = player.view.GetComponent<VillageCamera>();
            var vitals = player.GetComponent<PlayerVitals>();
            PlayerVitals.Steady = true;
            clock.Set(10, Season.Summer, 1, 10.5f * 60f);
            bool Hold(ToolKind kind)
            {
                if (belt.Select(kind)) return true;
                for (int b = 0; b < belt.backpackItems.Length; b++)
                    if (belt.backpackItems[b] != null && belt.backpackItems[b].kind == kind) return belt.MoveBackpackToEquipment(b, PlayerToolbelt.QuickSlotCount - 1);
                return false;
            }
            // A village tree: falling, then lying as logs along where it fell.
            ChoppableTree tree = null; float best = float.MaxValue;
            foreach (ChoppableTree t in FindObjectsByType<ChoppableTree>())
            {
                if (t.IsStump) continue;
                float d = (t.transform.position - new Vector3(6f, 0f, -11f)).sqrMagnitude;
                if (d < best) { best = d; tree = t; }
            }
            if (tree)
            {
                Vector3 foot = tree.transform.position; foot.y = 0f;
                player.TeleportTo(foot - Vector3.forward * 1.35f + Vector3.up * .06f); player.model.rotation = Quaternion.identity;
                Hold(ToolKind.Axe); view.Snap(); yield return new WaitForSeconds(.9f);
                for (int i = 0; i < 3; i++) { player.model.rotation = Quaternion.identity; belt.UseSelected(); yield return new WaitForSeconds(.65f); }
                yield return new WaitForSeconds(.35f);
                yield return Capture("survival-tree-falling");
                yield return new WaitForSeconds(tree.fallTime + ChoppableTree.SplitDelay + .9f);
                yield return Capture("survival-tree-logs");
            }
            // A rock broken into lumps of stone.
            BreakableRock rock = null; best = float.MaxValue;
            foreach (BreakableRock r in FindObjectsByType<BreakableRock>())
            {
                if (r.Broken || r.GetComponent<ChunkResource>()) continue;
                float d = r.transform.position.sqrMagnitude;
                if (d < best) { best = d; rock = r; }
            }
            if (rock && Hold(ToolKind.Pickaxe))
            {
                Vector3 at = rock.transform.position; at.y = 0f;
                player.TeleportTo(at - Vector3.forward * 1.5f + Vector3.up * .06f); player.model.rotation = Quaternion.identity; view.Snap();
                yield return new WaitForSeconds(.9f);
                for (int i = 0; i < rock.hits; i++) { player.model.rotation = Quaternion.identity; belt.UseSelected(); yield return new WaitForSeconds(.7f); }
                yield return new WaitForSeconds(.4f);
                yield return Capture("survival-rock-stone");
            }
            // Berry bushes round the village, laden in summer; one picked.
            player.TeleportTo(new Vector3(2f, .06f, -3f)); yield return new WaitForSeconds(.8f);
            BerryBush bush = null; best = float.MaxValue;
            if (WorldStreamer.Active)
                foreach (BerryBush b in WorldStreamer.Active.BerryBushes)
                {
                    if (!b.Ripe) continue;
                    float d = b.transform.position.sqrMagnitude;
                    if (d < best) { best = d; bush = b; }
                }
            if (bush)
            {
                player.TeleportTo(bush.transform.position + Vector3.right * 1.5f + Vector3.up * .06f); player.model.rotation = Quaternion.Euler(0f, -90f, 0f); view.Snap();
                yield return new WaitForSeconds(1f);
                yield return Capture("survival-berries");
                player.Interactor.Use(bush); yield return new WaitForSeconds(.6f);
                yield return Capture("survival-berries-picked");
            }
            // The card in several moods, in English and in Thai.
            foreach (var (name, h, f, w, r, hour) in new[]{ ("happy", 100f, 100f, 100f, 100f, 10.5f), ("thirsty", 90f, 60f, 12f, 70f, 14f), ("hungry", 85f, 14f, 60f, 70f, 16f),
                ("sleepy", 90f, 60f, 60f, 10f, 22.5f), ("hurt", 30f, 60f, 60f, 60f, 12f) })
            {
                clock.Set(10, Season.Summer, 1, hour * 60f);
                vitals.Set(h, f, w, r); yield return new WaitForSeconds(.9f);
                yield return Capture("survival-hud-" + name);
            }
            Lang.Set("th", false); vitals.Set(90f, 20f, 15f, 70f); yield return new WaitForSeconds(.9f);
            yield return Capture("survival-hud-th");
            Lang.Set("en", false);
            vitals.Set(100f, 100f, 100f, 100f);
            // The axe swung at open ground: why not, in red by the wanderer.
            player.TeleportTo(new Vector3(3f, .06f, -16f)); player.model.rotation = Quaternion.identity; view.Snap();
            Hold(ToolKind.Axe); yield return new WaitForSeconds(.9f);
            belt.UseSelected(); yield return new WaitForSeconds(.35f);
            yield return Capture("survival-refusal");
            // The quest page (J) and the interface size in Settings.
            var quests = hud.GetComponent<QuestWindow>();
            if (quests) { quests.SetOpen(true); yield return new WaitForSeconds(.3f); yield return Capture("survival-quests"); quests.SetOpen(false); }
            var settings = hud.GetComponent<SettingsWindow>();
            if (settings) { settings.SetOpen(true); settings.Show(SettingsWindow.Page.Display); yield return new WaitForSeconds(.3f); yield return Capture("survival-settings-display"); settings.SetOpen(false); }
            // The same HUD at the smallest and largest interface sizes.
            float size = HudLayout.Size;
            HudLayout.Size = .8f; yield return new WaitForSeconds(.3f); yield return Capture("survival-hud-80");
            HudLayout.Size = 1.25f; yield return new WaitForSeconds(.3f); yield return Capture("survival-hud-125");
            HudLayout.Size = size; yield return null;
            // The bag with berries and a crop in it.
            player.Bag.Add(Goods.Item("bilberry"), 5); player.Bag.Add(Goods.Item("rosehip"), 3); player.Bag.Add(Goods.Item("cloudberry"), 2); player.Bag.Add(Items.Crop("carrot", 3), 2);
            inventory.SetOpen(true); yield return new WaitForSeconds(.3f);
            yield return Capture("survival-bag");
            inventory.SetOpen(false);
        }
        static IEnumerator Capture(string name)
        {
            yield return new WaitForEndOfFrame();
            Texture2D shot = ScreenCapture.CaptureScreenshotAsTexture();
            File.WriteAllBytes(Folder + "/" + name + ".png", shot.EncodeToPNG());
            Destroy(shot);
        }
    }
}
