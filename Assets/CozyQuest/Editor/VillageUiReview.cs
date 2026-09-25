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
                if (state != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool("CozyQuest.Ui", false)) return;
                SessionState.SetBool("CozyQuest.Ui", false);
                new GameObject("Temporary UI review").AddComponent<VillageUiReviewRunner>();
            };
            EditorApplication.update += Watch;
        }
        static void Watch()
        {
            if (EditorApplication.timeSinceStartup < nextWatch) return;
            nextWatch = EditorApplication.timeSinceStartup + 1d;
            if (EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (!File.Exists("Library/CozyQuestUi.request")) return;
            foreach (string pending in new[]{ "Build", "Cottage", "Garden", "Tools", "Inventory", "Art", "Hud", "Look", "Audio", "Wanderer", "Check" })
                if (File.Exists("Library/CozyQuest" + pending + ".request")) return;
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
            for (float x = 3f; x < 14f && !found; x += t) for (float z = -12f; z < 6f && !found; z += t)
            {
                bool clear = true;
                for (int i = 0; i < 6 && clear; i++) for (int j = 0; j < 4 && clear; j++)
                {
                    var at = new Vector3(x + i * t, 0, z + j * t);
                    player.TeleportTo(at - Vector3.forward * 1.35f + Vector3.up * .06f);
                    clear = field.CanTill(player, at, out _, MeadowFarming.Reach, false);
                }
                if (clear) { corner = new Vector3(x, 0, z); found = true; }
            }
            if (!found) yield break;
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
        static IEnumerator Capture(string name)
        {
            yield return new WaitForEndOfFrame();
            Texture2D shot = ScreenCapture.CaptureScreenshotAsTexture();
            File.WriteAllBytes(Folder + "/" + name + ".png", shot.EncodeToPNG());
            Destroy(shot);
        }
    }
}
