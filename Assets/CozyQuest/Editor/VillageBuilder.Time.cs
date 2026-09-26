using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;
using static CozyQuest.Editor.Sculpt;
using Object = UnityEngine.Object;

namespace CozyQuest.Editor
{
    // Days, seasons and the light over them; the cottage bed that ends a day; and the languages: a typeface for each,
    // and every label the builder bakes matched to its key in the language files.
    public static partial class VillageBuilder
    {
        const string FontFolder = Root + "/Imported/Fonts";

        // ---- The clock, the light that follows it, and sleeping.
        static void InstallTime(VillagePlayer player, VillageHud hud)
        {
            if (!parent) return;
            Transform node = parent.Find("Village clock") ?? Group("Village clock");
            var clock = node.GetComponent<VillageClock>() ?? node.gameObject.AddComponent<VillageClock>();
            var daylight = node.GetComponent<VillageDaylight>() ?? node.gameObject.AddComponent<VillageDaylight>();
            daylight.sun = GameObject.Find("Directional Light")?.GetComponent<Light>();
            daylight.view = Camera.main;
            var lamps = new List<Light>();
            foreach (Light light in parent.GetComponentsInChildren<Light>(true)) if (light.type == LightType.Point) lamps.Add(light);
            daylight.lamps = lamps.ToArray();
            daylight.sunbeams = null;
            foreach (Renderer renderer in parent.GetComponentsInChildren<Renderer>(true)) if (renderer.name == "Sunbeams") daylight.sunbeams = renderer;
            EditorUtility.SetDirty(clock); EditorUtility.SetDirty(daylight);
            // The grass and the meadow take the whole season's colour; leaves and bushes some of it.
            foreach (var (name, amount) in new[]{ ("Meadow weave", 1f), ("Meadow", 1f), ("Grass", 1f), ("Grass light", 1f), ("Grass dry", 1f), ("Moss", 1f),
                ("Orchard foliage", .5f), ("Bush", .6f), ("Leaves", .6f), ("Leaves light", .6f) })
            {
                var material = AssetDatabase.LoadAssetAtPath<Material>(Root + "/Materials/" + name + ".mat");
                if (material && material.HasProperty("_Seasonal")) { material.SetFloat("_Seasonal", amount); EditorUtility.SetDirty(material); }
            }
            BuildCottageBed(hud);
            // The door says its prompts through the language files.
            foreach (HingedDoor door in parent.GetComponentsInChildren<HingedDoor>(true)) { door.openPrompt = "door.open"; door.shutPrompt = "door.close"; EditorUtility.SetDirty(door); }
        }
        // The date and time, under the place card at the top left, and a black cover for falling asleep.
        static void BuildClockCard(VillageHud hud)
        {
            RectTransform card = Panel("Clock", hud.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(8, -84), new Vector2(214, 68));
            Skin(card, "Panel", 2.4f);
            Text clock = Label("Clock", card, "", new Vector2(22, -12), new Vector2(172, 44), 13, FontStyle.Bold);
            clock.color = Ink; clock.lineSpacing = 1.05f;
            hud.clock = clock;
            Replace(hud, "Buffs");
            RectTransform buffCard = Panel("Buffs", hud.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(8, -156), new Vector2(214, 35));
            Skin(buffCard, "Panel", 2.4f);
            Text buffs = Label("Buffs", buffCard, "", new Vector2(22, -9), new Vector2(172, 90), 12, FontStyle.Bold);
            buffs.color = new Color(.33f, .52f, .3f); buffs.lineSpacing = 1.05f; buffs.verticalOverflow = VerticalWrapMode.Overflow;
            hud.buffs = buffs;
            buffCard.gameObject.SetActive(false);
            var fade = new GameObject("Sleep fade", typeof(RectTransform), typeof(Image)); fade.transform.SetParent(hud.transform, false);
            Stretch((RectTransform)fade.transform, 0f);
            var black = fade.GetComponent<Image>(); black.color = new Color(0, 0, 0, 0); black.raycastTarget = false;
            fade.SetActive(false);
        }
        // A wooden bed against the back wall of the cottage, with a quilt and a pillow.
        static void BuildCottageBed(VillageHud hud)
        {
            Transform room = parent.Find("Timber cottage");
            if (!room) return;
            Transform stale = room.Find("Cottage bed");
            if (stale) Object.DestroyImmediate(stale.gameObject);
            // The bench moves to the front of the table to make room.
            Transform bench = null;
            foreach (Transform part in room.GetComponentsInChildren<Transform>(true))
                if (part.name == "Bench" && Mathf.Abs(part.position.z - 6.1f) < .05f) bench = part;
            if (bench)
            {
                foreach (Transform part in room.GetComponentsInChildren<Transform>(true))
                    if (part.name == "Bench leg" && Mathf.Abs(part.position.z - 6.1f) < .05f) part.position = new Vector3(part.position.x, part.position.y, 3.95f);
                bench.position = new Vector3(bench.position.x, bench.position.y, 3.95f);
            }
            var s = new Sculpt(); var rng = new System.Random(17);
            Color frame = Hex("8E5F37", .12f), dark = Hex("6F4A30", .1f), sheet = Hex("F4EAD2", .08f), quilt = Hex("B9544A", .12f), quiltLight = Hex("D9876A", .12f), pillow = Hex("FBF4E2", .06f);
            // Bed along x, head against the right wall's corner: 1.9 long, 1 wide, on the floor at y 0.56.
            s.Block(new Vector3(0, .3f, 0), new Vector3(1.9f, .16f, 1f), frame);
            foreach (float x in new[]{ -.92f, .92f }) foreach (float z in new[]{ -.46f, .46f }) s.Block(new Vector3(x, .15f, z), new Vector3(.1f, .3f, .1f), dark);
            s.Block(new Vector3(.97f, .55f, 0), new Vector3(.08f, .7f, 1.04f), dark);
            s.Block(new Vector3(-.97f, .42f, 0), new Vector3(.08f, .42f, 1.04f), dark);
            s.Pillow(new Vector3(0, .44f, 0), new Vector3(.9f, .08f, .48f), 4f, 12, 6, d => sheet);
            s.Pillow(new Vector3(-.2f, .5f, 0), new Vector3(.68f, .06f, .5f), 4f, 12, 6, d => (Mathf.FloorToInt((d.x + 1f) * 4f) + Mathf.FloorToInt((d.z + 1f) * 3f)) % 2 == 0 ? quilt : quiltLight);
            s.Pillow(new Vector3(.66f, .54f, 0), new Vector3(.2f, .07f, .34f), 3f, 10, 6, d => pillow);
            var bed = MeshObject("Cottage bed", SaveMesh("Cottage bed", s.Build("Cottage bed")), new Vector3(-6.35f, .56f, 6.62f), Vector3.one, CraftMat, room);
            var solid = bed.AddComponent<BoxCollider>(); solid.center = new Vector3(0, .3f, 0); solid.size = new Vector3(1.9f, .6f, 1f);
            var reach = new GameObject("Bed reach", typeof(SphereCollider)); reach.transform.SetParent(bed.transform, false);
            var sphere = reach.GetComponent<SphereCollider>(); sphere.isTrigger = true; sphere.radius = 1.1f; sphere.center = new Vector3(0, .6f, -.3f);
            var sleep = bed.AddComponent<CottageBed>();
            sleep.fade = hud ? hud.transform.Find("Sleep fade")?.GetComponent<Image>() : null;
            EditorUtility.SetDirty(sleep);
            // The bench has moved: lay the furnishings again where the pieces now stand.
            FurnishCottage(room);
        }

        // ---- Typefaces. Nunito for English and Russian, Mitr for Thai, Noto Sans (cut down to the characters the
        // languages use) for Chinese, Japanese, Korean and Arabic, and a few symbols (★) every face falls back on.
        static Font FontAt(string file) => AssetDatabase.LoadAssetAtPath<Font>(FontFolder + "/" + file);
        /// <summary>The face for each language (Lang.Codes order), regular or heavy.</summary>
        static Font[] LanguageFaces(bool heavy)
        {
            Font nunito = UiFont(heavy);
            return new[]
            {
                nunito, FontAt(heavy ? "Mitr-SemiBold.ttf" : "Mitr-Medium.ttf"), FontAt("NotoSansSC-Bold.ttf"), FontAt("NotoSansJP-Bold.ttf"),
                FontAt("NotoSansKR-Bold.ttf"), nunito, FontAt("NotoSansArabic-Bold.ttf"),
            };
        }
        static void InstallFonts(VillageHud hud)
        {
            if (!hud) return;
            // Every face falls back on the symbols, then on the others, so a crop name in another script still shows.
            string[] files = { "Nunito-Bold.ttf", "Nunito-ExtraBold.ttf", "Mitr-Medium.ttf", "Mitr-SemiBold.ttf", "NotoSansSC-Bold.ttf", "NotoSansJP-Bold.ttf", "NotoSansKR-Bold.ttf", "NotoSansArabic-Bold.ttf" };
            Font symbols = FontAt("CozySymbols.ttf");
            foreach (string file in files)
            {
                var importer = AssetImporter.GetAtPath(FontFolder + "/" + file) as TrueTypeFontImporter;
                if (!importer) continue;
                var fallbacks = new List<Font>();
                if (symbols) fallbacks.Add(symbols);
                foreach (string other in new[]{ "Mitr-Medium.ttf", "NotoSansJP-Bold.ttf", "NotoSansKR-Bold.ttf", "NotoSansSC-Bold.ttf", "NotoSansArabic-Bold.ttf" })
                    if (other != file && FontAt(other)) fallbacks.Add(FontAt(other));
                importer.includeFontData = true;
                importer.fontReferences = fallbacks.ToArray();
                importer.SaveAndReimport();
            }
            var fonts = hud.GetComponent<UiFonts>() ?? hud.gameObject.AddComponent<UiFonts>();
            fonts.regular = LanguageFaces(false); fonts.heavy = LanguageFaces(true);
            EditorUtility.SetDirty(fonts);
        }

        // ---- Every fixed label the builder bakes (in English) gets the key it came from, so it follows the language.
        static void LocalizeBaked(VillageHud hud)
        {
            if (!hud) return;
            var keys = new Dictionary<string, string>();
            foreach (var pair in Lang.EnglishTable)
                if ((pair.Key.StartsWith("ui.") || pair.Key.StartsWith("control.") || pair.Key.StartsWith("group.")) && !keys.ContainsKey(pair.Value)) keys[pair.Value] = pair.Key;
            foreach (Text label in hud.GetComponentsInChildren<Text>(true))
            {
                if (label.GetComponent<KeepFont>() || string.IsNullOrEmpty(label.text)) continue;
                var localized = label.GetComponent<LocalizedText>();
                if (!keys.TryGetValue(label.text, out string key)) { if (localized) Object.DestroyImmediate(localized); continue; }
                if (!localized) localized = label.gameObject.AddComponent<LocalizedText>();
                localized.key = key;
                EditorUtility.SetDirty(localized);
            }
        }
    }
}
