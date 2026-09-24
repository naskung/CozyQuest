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
            player.Bag.Add("Golden turnip", 6); player.Bag.Add("Wood", 12); player.Bag.Add("Purple beet", 3);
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
            File.WriteAllText("Library/CozyQuestUi.result", "PASS: UI review saved to " + Folder + " (" + Screen.width + "x" + Screen.height + ")\n");
            EditorApplication.isPlaying = false;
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
