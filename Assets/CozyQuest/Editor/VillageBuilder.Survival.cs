using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using static CozyQuest.Editor.Sculpt;
using Object = UnityEngine.Object;

namespace CozyQuest.Editor
{
    // The wanderer's day to day (PlayerVitals): the card at the top left of the HUD with a face for how they are and
    // bars for health, food, water and rest; the faces and the bar pictures, drawn here like the rest of the HUD; the ten
    // wild berry bushes of the chunk kit, laden and bare; the logs and lumps of stone trees and rocks break into; and the
    // places along the brook, round the spring and at the pond where the wanderer can drink.
    public static partial class VillageBuilder
    {
        const float StatusWidth = 276f, StatusHeight = 142f;
        static readonly string[] VitalIcons = { "Icon health", "Icon food", "Icon water", "Icon rest" };
        static string FaceSprite(Mood mood) => "Face " + mood.ToString().ToLowerInvariant();

        /// <summary>Installs only the wanderer's vitals, the HUD card, the berry bushes, the logs and stone, and the
        /// drinking places, without rebuilding anything else (Library/CozyQuestSurvival.request).</summary>
        [MenuItem("CozyQuest/Install vitals, berries and logs")]
        public static void InstallSurvivalMenu()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            Scene scene = SceneManager.GetActiveScene();
            if (scene.path != "Assets/Scenes/SampleScene.unity") scene = EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity");
            parent = GameObject.Find("Willowmere Village")?.transform;
            var player = Object.FindAnyObjectByType<VillagePlayer>();
            var hud = Object.FindAnyObjectByType<VillageHud>();
            if (!parent || !player || !hud) { Debug.LogError("CozyQuest: no village to install the vitals in; build it first."); return; }
            LoadPalette();
            InstallSurvival(player, hud);
            // The berry bushes in the chunk kit (a whole rebuild makes them with the rest of the kit, in InstallWorld).
            var streamer = parent.GetComponentInChildren<WorldStreamer>(true);
            ChunkKit kit = streamer && streamer.kit ? streamer.kit : AssetDatabase.LoadAssetAtPath<ChunkKit>(WorldFolder + "/Chunk kit.asset");
            if (kit) { BuildBerryKit(kit); EditorUtility.SetDirty(kit); }
            EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene); AssetDatabase.SaveAssets();
            File.WriteAllText("Library/CozyQuestSurvival.result", "PASS: Vitals, berry bushes, logs and drinking water installed.\n");
            Debug.Log("CozyQuest: vitals, berry bushes, logs and drinking water installed.");
        }

        /// <summary>The install step (after the homestead is built, just before InstallWorld, which bakes the berry bushes
        /// into the chunk kit): the vitals on the wanderer and their card on the HUD, the berry goods' pictures, the log
        /// and stone pieces, and the drinking places along the brook and round the pond.</summary>
        static void InstallSurvival(VillagePlayer player, VillageHud hud)
        {
            if (!parent || !player || !hud) return;
            if (!player.GetComponent<PlayerVitals>()) player.gameObject.AddComponent<PlayerVitals>();
            BakeSurvivalSprites();
            BuildStatusCard(hud);
            RebindBuffCard(hud);
            // The berries' pictures in the bag (and the goods' after them).
            ItemIcons icons = BuildItemIcons();
            if (icons) { hud.icons = icons; EditorUtility.SetDirty(hud); }
            BuildGroundPieces();
            BuildDrinkingWater();
            // The HUD round the card: quests, the pickup feed, refusals, the layout; and the windows with the J key and
            // the interface size in them.
            BuildHudExtras(hud, player);
            BuildSettingsWindow(hud, player);
            BuildInfoWindow(hud, player);
            InstallFonts(hud);
            LocalizeBaked(hud);
            EditorUtility.SetDirty(hud);
        }

        // ---- The card: the face and the bars beside the place and the date.
        static void BuildStatusCard(VillageHud hud)
        {
            if (!Ui(FaceSprite(Mood.Faint))) BakeSurvivalSprites();
            Replace(hud, "Place"); Replace(hud, "Clock"); Replace(hud, "Status");
            RectTransform card = Panel("Status", hud.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(8, -8), new Vector2(StatusWidth, StatusHeight));
            Skin(card, "Panel", 2.4f);
            card.SetAsFirstSibling();
            var vitals = card.gameObject.AddComponent<VitalsCard>();
            // The face, in a round parchment frame, and how the wanderer is under it.
            RectTransform frame = Panel("Face frame", card, new Vector2(0, 1), new Vector2(.5f, .5f), new Vector2(54, -52), new Vector2(80, 80));
            Image ring = frame.GetComponent<Image>(); ring.sprite = Ui("Round button"); ring.type = Image.Type.Simple; ring.color = Color.white;
            Image face = Picture("Face", frame, new Vector2(.5f, .5f), new Vector2(0, 1.5f), new Vector2(66, 66));
            face.sprite = Ui(FaceSprite(Mood.Happy));
            Text mood = Label("Mood", card, "", new Vector2(10, -93), new Vector2(88, 17), 11, FontStyle.Bold);
            mood.alignment = TextAnchor.UpperCenter; mood.color = VitalsCard.MoodColor(Mood.Happy);
            mood.resizeTextForBestFit = true; mood.resizeTextMinSize = 8; mood.resizeTextMaxSize = 11; mood.verticalOverflow = VerticalWrapMode.Truncate;
            // The coins, by a gold coin, under the face.
            var purse = new GameObject("Coins", typeof(RectTransform)).GetComponent<RectTransform>();
            purse.SetParent(card, false); purse.anchorMin = purse.anchorMax = purse.pivot = new Vector2(0, 1);
            purse.anchoredPosition = new Vector2(16, -111); purse.sizeDelta = new Vector2(80, 18);
            Picture("Coin", purse, new Vector2(0, .5f), new Vector2(18, 0), new Vector2(16, 16)).sprite = Ui("Coin");
            hud.coins = Label("Amount", purse, "0", new Vector2(30, -1), new Vector2(50, 18), 12, FontStyle.Bold);
            hud.coins.color = new Color32(0x8A, 0x5A, 0x16, 0xFF); hud.coins.gameObject.AddComponent<KeepFont>();
            // Where the wanderer is and when.
            const float right = 104f, column = StatusWidth - right - 18f;
            Label("Title", card, Lang.English("ui.village"), new Vector2(right, -15), new Vector2(column - 48f, 18), 14, FontStyle.Bold).color = Ink;
            hud.time = Label("Time", card, "", new Vector2(right + column - 52f, -15), new Vector2(52, 18), 14, FontStyle.Bold);
            hud.time.color = Ink; hud.time.alignment = TextAnchor.UpperRight;
            hud.location = Label("Location", card, "Village green", new Vector2(right, -32), new Vector2(column, 15), 11, FontStyle.Normal);
            hud.location.color = InkMuted;
            hud.clock = Label("Clock", card, "", new Vector2(right, -47), new Vector2(column, 15), 11, FontStyle.Bold);
            // A long date (Thai, Russian) shrinks to stay on its line.
            hud.clock.color = Ink; hud.clock.horizontalOverflow = HorizontalWrapMode.Wrap; hud.clock.verticalOverflow = VerticalWrapMode.Truncate;
            hud.clock.resizeTextForBestFit = true; hud.clock.resizeTextMinSize = 7; hud.clock.resizeTextMaxSize = 11;
            // Health, food, water and rest: an icon, a bar in its groove, and the number.
            var fills = new Image[4]; var values = new Text[4];
            for (int i = 0; i < 4; i++)
            {
                float y = -66f - i * 15.5f;
                Picture(VitalIcons[i], card, new Vector2(0, 1), new Vector2(right + 7f, y - 7f), new Vector2(16, 16)).sprite = Ui(VitalIcons[i]);
                RectTransform track = Panel(((Vital)i) + " bar", card, new Vector2(0, 1), new Vector2(0, 1), new Vector2(right + 18f, y - 1f), new Vector2(110, 14));
                Image groove = track.GetComponent<Image>(); groove.sprite = Ui("Bar track"); groove.type = Image.Type.Simple; groove.color = Color.white;
                var fillGo = new GameObject("Fill", typeof(RectTransform), typeof(Image)); fillGo.transform.SetParent(track, false);
                Stretch((RectTransform)fillGo.transform, 2f);
                Image fill = fillGo.GetComponent<Image>(); fill.sprite = Ui("Bar fill"); fill.type = Image.Type.Filled;
                fill.fillMethod = Image.FillMethod.Horizontal; fill.fillOrigin = (int)Image.OriginHorizontal.Left; fill.fillAmount = 1f;
                fill.color = VitalsCard.BarColors[i]; fill.raycastTarget = false;
                fills[i] = fill;
                Text value = Label("Value", track, "100", Vector2.zero, new Vector2(30, 14), 10, FontStyle.Bold);
                value.rectTransform.anchorMin = value.rectTransform.anchorMax = value.rectTransform.pivot = new Vector2(1, .5f);
                value.rectTransform.anchoredPosition = new Vector2(31, 0); value.alignment = TextAnchor.MiddleRight; value.color = InkMuted;
                values[i] = value;
            }
            var faces = new Sprite[Enum.GetValues(typeof(Mood)).Length];
            for (int i = 0; i < faces.Length; i++) faces[i] = Ui(FaceSprite((Mood)i));
            vitals.face = face; vitals.faces = faces; vitals.fills = fills; vitals.values = values; vitals.mood = mood;
            EditorUtility.SetDirty(vitals);
        }
        // The good turns card sits under the wanderer's card.
        static void RebindBuffCard(VillageHud hud)
        {
            Transform buffs = hud.transform.Find("Buffs");
            if (buffs is RectTransform rect) rect.anchoredPosition = new Vector2(8, -8 - StatusHeight - 4f);
        }

        // ---- The pictures: a face for each mood, the bars, and the four icons.
        [MenuItem("CozyQuest/Redraw vitals faces and bars")]
        public static void BakeSurvivalSprites()
        {
            Directory.CreateDirectory(UiFolder);
            foreach (Mood mood in Enum.GetValues(typeof(Mood))) Draw(FaceSprite(mood), 128, 128, Vector4.zero, p => FacePixel(p, mood));
            Color C(string hex) => ColorHex(hex);
            // A sunken groove, and the fill that runs along it (white: the bar tints it).
            Draw("Bar track", 220, 28, Vector4.zero, p =>
            {
                float d = RoundBox(p, 220, 28, 1f, 13f);
                if (d > 0f) return Color.clear;
                if (d > -2.2f) return C("7A5A3C");
                Color c = Color.Lerp(C("B59A70"), C("D2BD94"), p.y / 28f);
                if (p.y > 18f) c = Color.Lerp(c, C("8E7250"), Mathf.Clamp01((p.y - 18f) / 6f) * .5f);
                return c;
            });
            Draw("Bar fill", 216, 20, Vector4.zero, p =>
            {
                float d = RoundBox(p, 216, 20, .5f, 9.5f);
                if (d > 0f) return Color.clear;
                float v = Mathf.Lerp(.74f, 1f, p.y / 20f);
                if (p.y > 12f && p.y < 15.5f && d < -3f) v = 1f;
                Color c = new Color(v, v, v, 1f);
                if (d > -1.4f) c = new Color(.62f, .62f, .62f, 1f);
                return c;
            });
            // A heart, a drumstick, a drop of water and a crescent moon.
            Draw("Icon health", 48, 48, Vector4.zero, p =>
            {
                bool heart = Vector2.Distance(p, new Vector2(17f, 30f)) < 9f || Vector2.Distance(p, new Vector2(31f, 30f)) < 9f
                    || p.y <= 31f && p.y > 7f && Mathf.Abs(p.x - 24f) < (p.y - 7f) * .66f;
                if (!heart) return Color.clear;
                bool edge = Vector2.Distance(p, new Vector2(17f, 30f)) > 7f && Vector2.Distance(p, new Vector2(31f, 30f)) > 7f && !(p.y <= 30f && p.y > 9.5f && Mathf.Abs(p.x - 24f) < (p.y - 9.5f) * .62f);
                if (edge) return C("8E2A22");
                if (Vector2.Distance(p, new Vector2(16f, 32f)) < 3.2f) return C("F8B0A4");
                return Color.Lerp(C("C23A30"), C("E8604E"), p.y / 40f);
            });
            Draw("Icon food", 48, 48, Vector4.zero, p =>
            {
                Vector2 q = p - new Vector2(28f, 28f);
                Vector2 r = new Vector2(q.x * .707f + q.y * .707f, -q.x * .707f + q.y * .707f);
                float meat = new Vector2(r.x / 15f, r.y / 11f).magnitude;
                float bone = Segment(p, new Vector2(17f, 17f), new Vector2(9f, 9f));
                bool knob = Vector2.Distance(p, new Vector2(7f, 11f)) < 4f || Vector2.Distance(p, new Vector2(11f, 7f)) < 4f;
                if (meat < 1f)
                {
                    if (meat > .86f) return C("7A3E1C");
                    return Vector2.Distance(p, new Vector2(31f, 34f)) < 5f ? C("F0B070") : Color.Lerp(C("B8622C"), C("E0904A"), (p.y - 14f) / 28f);
                }
                if (bone < 3.6f || knob) return bone < 2.4f || Vector2.Distance(p, new Vector2(7f, 11f)) < 2.8f || Vector2.Distance(p, new Vector2(11f, 7f)) < 2.8f ? C("FBF1DA") : C("B89C74");
                return Color.clear;
            });
            Draw("Icon water", 48, 48, Vector4.zero, p =>
            {
                float drop = Drop(p, new Vector2(24f, 18f), 12f, 26f);
                if (drop > 0f) return Color.clear;
                if (drop > -2f) return C("235E92");
                if (Vector2.Distance(p, new Vector2(19f, 18f)) < 3.4f) return C("DDF2FF");
                return Color.Lerp(C("3A86C8"), C("7CC2EE"), p.y / 44f);
            });
            Draw("Icon rest", 48, 48, Vector4.zero, p =>
            {
                float outer = Vector2.Distance(p, new Vector2(22f, 24f)) - 16f, bite = Vector2.Distance(p, new Vector2(30f, 30f)) - 13.5f;
                if (Star(p, new Vector2(38f, 38f), 5.5f, 2.2f)) return C("F4E4A0");
                if (outer > 0f || bite < 0f) return Color.clear;
                if (outer > -2f || bite < 2f) return C("8A6420");
                return Color.Lerp(C("E8B83A"), C("F8DC7A"), (p.y - 8f) / 32f);
            });
            // A gold coin with a raised rim and a star, for the coins.
            Draw("Coin", 48, 48, Vector4.zero, p =>
            {
                float r = Vector2.Distance(p, new Vector2(24f, 24f));
                if (r > 21f) return Color.clear;
                if (r > 19f) return C("8A5A16");
                if (Star(p, new Vector2(24f, 23.5f), 9f, 4f)) return Color.Lerp(C("C98A2B"), C("E8B03A"), (p.y - 14f) / 20f);
                if (r > 15f) return Color.Lerp(C("E0A52E"), C("FFE08A"), (p.y - 4f) / 40f);
                return Color.Lerp(C("F0BE45"), C("FFE9A0"), (p.y - 8f) / 34f);
            });
            // A chevron that points down (open) and turns to point sideways (folded), and a cross, for the quest card.
            Draw("Chevron", 32, 32, Vector4.zero, p =>
                Mathf.Min(Segment(p, new Vector2(8f, 20f), new Vector2(16f, 11f)), Segment(p, new Vector2(16f, 11f), new Vector2(24f, 20f))) < 2.6f ? C("6A4A30") : Color.clear);
            Draw("Cross", 32, 32, Vector4.zero, p =>
                Mathf.Min(Segment(p, new Vector2(9f, 9f), new Vector2(23f, 23f)), Segment(p, new Vector2(9f, 23f), new Vector2(23f, 9f))) < 2.4f ? C("6A4A30") : Color.clear);
            // A rolled scroll, for the quest page's button.
            Draw("Scroll", 64, 64, Vector4.zero, p =>
            {
                float sheet = BoxDistance(p, new Vector2(32f, 32f), new Vector2(15f, 19f), 2f);
                bool rollTop = Ellipse(p, new Vector2(32f, 51f), new Vector2(19f, 5f)) < 0f, rollBottom = Ellipse(p, new Vector2(32f, 13f), new Vector2(19f, 5f)) < 0f;
                if (rollTop || rollBottom) return Ellipse(p, new Vector2(32f, rollTop ? 51f : 13f), new Vector2(19f, 5f)) > -1.6f ? C("7A5232") : C("C9A06A");
                if (sheet > 0f) return Color.clear;
                if (sheet > -1.6f) return C("8A6A4A");
                foreach (float y in new[]{ 40f, 34f, 28f, 22f })
                    if (Mathf.Abs(p.y - y) < 1.1f && p.x > 23f && p.x < (y == 22f ? 34f : 41f)) return C("8A6A4A");
                return Color.Lerp(C("EAD4A6"), C("F8EDD1"), p.y / 64f);
            });
        }

        // ---- A face. The wanderer's round face with a fringe of hair, and eyes, brows, mouth and extras for each mood.
        static Color FacePixel(Vector2 p, Mood mood)
        {
            Color C(string hex) => ColorHex(hex);
            Vector2 centre = new Vector2(64f, 58f);
            const float R = 47f;
            Color ink = C("3B2618"), outline = C("6B3F25");
            float head = Vector2.Distance(p, centre) - R;
            Color col = Color.clear;
            // Paints over what is there already, like layers of paper.
            void Over(Color top, bool inside)
            {
                if (!inside) return;
                float a = top.a + col.a * (1f - top.a);
                col = a <= 0f ? Color.clear : new Color((top.r * top.a + col.r * col.a * (1f - top.a)) / a, (top.g * top.a + col.g * col.a * (1f - top.a)) / a, (top.b * top.a + col.b * col.a * (1f - top.a)) / a, a);
            }

            // The face: warm skin, paler when faint, flushed when parched, a little wan when starving.
            Color skinTop = C("F8D2AA"), skinLow = C("EBB086");
            float wan = mood == Mood.Faint ? .5f : mood == Mood.Starving || mood == Mood.Exhausted ? .18f : 0f;
            if (wan > 0f) { skinTop = Color.Lerp(skinTop, C("D8DCC4"), wan); skinLow = Color.Lerp(skinLow, C("B8C2A6"), wan); }
            if (mood == Mood.Parched) { skinTop = Color.Lerp(skinTop, C("F6A67C"), .3f); skinLow = Color.Lerp(skinLow, C("E07E5A"), .3f); }
            Over(outline, head < 0f);
            Over(Color.Lerp(skinLow, skinTop, Mathf.Clamp01((p.y - 20f) / 70f)), head < -3.2f);
            // Ears.
            foreach (float side in new[]{ -1f, 1f })
            {
                float ear = Ellipse(p, new Vector2(64f + side * 47f, 56f), new Vector2(7f, 9f));
                if (head > -1f) { Over(outline, ear < 0f); Over(skinLow, ear < -3f); }
            }
            // The fringe: hair over the top of the head, parted in little waves, and a tuft.
            float line = 80f + 5f * Mathf.Sin((p.x - 30f) * .21f) + Mathf.Max(0f, Mathf.Abs(p.x - 64f) - 30f) * -.85f;
            bool hair = Vector2.Distance(p, centre) < R + 2.5f && p.y > line;
            bool tuft = Ellipse(p, new Vector2(70f, 107f), new Vector2(9f, 4.5f)) < 0f || Ellipse(p, new Vector2(60f, 108f), new Vector2(6f, 3.5f)) < 0f;
            if (hair || tuft)
            {
                float rim = Mathf.Min(R + 2.5f - Vector2.Distance(p, centre), p.y - line);
                Color h = Color.Lerp(C("6A4024"), C("8A5632"), Mathf.Clamp01((p.y - 80f) / 30f));
                if (Ring(p, new Vector2(56f, 84f), 20f, 60f, 115f) < 2.2f) h = C("A8703E");
                Over(rim < 2.4f && hair ? C("4A2A16") : h, true);
            }
            // Rosy cheeks for the well and the merely peckish.
            if (mood is Mood.Happy or Mood.Fine or Mood.Hungry or Mood.Sleepy or Mood.Thirsty or Mood.Parched)
                foreach (float side in new[]{ -1f, 1f }) Over(new Color(.95f, .5f, .45f, .45f), Ellipse(p, new Vector2(64f + side * 28f, 46f), new Vector2(7.5f, 4.5f)) < 0f);
            // Tired bags under the eyes.
            if (mood is Mood.Exhausted or Mood.Starving or Mood.Faint)
                foreach (float side in new[]{ -1f, 1f }) Over(new Color(.55f, .42f, .5f, .35f), Ellipse(p, new Vector2(64f + side * 18f, 55f), new Vector2(7f, 3f)) < 0f);

            // ---- Eyes.
            foreach (float side in new[]{ -1f, 1f })
            {
                Vector2 eye = new Vector2(64f + side * 18f, 64f);
                switch (mood)
                {
                    case Mood.Happy:
                        Over(ink, Ring(p, eye + new Vector2(0f, -3.5f), 6.5f, 25f, 155f) < 2f);
                        break;
                    case Mood.Sleepy:
                        Over(ink, Ring(p, eye + new Vector2(0f, 7f), 8f, 235f, 305f) < 1.8f);
                        Over(ink, Segment(p, eye + new Vector2(side * 5.5f, -2.2f), eye + new Vector2(side * 8f, -4.2f)) < 1.1f);
                        break;
                    case Mood.Hurt:
                        Vector2 inner = eye + new Vector2(-side * 5f, 0f), outer = eye + new Vector2(side * 5f, 0f);
                        Over(ink, Segment(p, outer + new Vector2(0f, 5f), inner) < 1.9f || Segment(p, inner, outer + new Vector2(0f, -5f)) < 1.9f);
                        break;
                    case Mood.Faint:
                        Over(ink, Ring(p, eye, 7f, 20f, 360f) < 1.4f || Ring(p, eye, 3f, 200f, 540f) < 1.3f);
                        break;
                    default:
                        // Round eyes; hungry ones look up at a meal that isn't there; tired and dry ones droop.
                        Vector2 look = mood == Mood.Hungry ? new Vector2(0f, 2.5f) : Vector2.zero;
                        float lid = mood is Mood.Thirsty or Mood.Parched ? 1.5f : mood is Mood.Starving or Mood.Exhausted ? -1f : 99f;
                        bool white = mood == Mood.Hungry && Ellipse(p, eye, new Vector2(7f, 8.5f)) < 0f;
                        Over(C("FFFBF2"), white);
                        Over(ink, white && Ellipse(p, eye, new Vector2(7f, 8.5f)) > -1.3f);
                        bool pupil = Ellipse(p, eye + look, mood == Mood.Hungry ? new Vector2(4.2f, 5f) : new Vector2(5f, 6.5f)) < 0f;
                        if (pupil && p.y - eye.y < lid) { Over(ink, true); Over(Color.white, Vector2.Distance(p, eye + look + new Vector2(1.8f, 2.4f)) < 1.9f); }
                        // The heavy lid over a drooping eye.
                        if (lid < 90f && p.y - eye.y >= lid && Ellipse(p, eye, new Vector2(6.5f, 8f)) < 0f) Over(Color.Lerp(skinLow, ink, .12f), true);
                        if (lid < 90f) Over(ink, Mathf.Abs(p.y - eye.y - lid) < 1.1f && Mathf.Abs(p.x - eye.x) < 6.5f);
                        break;
                }
                // Brows: raised and worried, knitted in pain, soft when all is well.
                switch (mood)
                {
                    case Mood.Hungry: case Mood.Thirsty: case Mood.Starving: case Mood.Parched: case Mood.Hurt:
                        Over(ink, Segment(p, eye + new Vector2(side * 8f, 11f), eye + new Vector2(-side * 5f, mood == Mood.Hurt ? 17f : 15f)) < 1.5f);
                        break;
                    case Mood.Happy: case Mood.Fine:
                        Over(ink, Ring(p, eye + new Vector2(0f, 8f), 8f, 60f, 120f) < 1.3f);
                        break;
                }
            }

            // ---- Mouth.
            Vector2 m = new Vector2(64f, 40f);
            switch (mood)
            {
                case Mood.Happy:
                {
                    bool open = Vector2.Distance(p, m + new Vector2(0f, 5f)) < 11f && p.y < m.y + 5f;
                    Over(C("7A2E24"), open);
                    Over(C("E8706A"), open && Vector2.Distance(p, m + new Vector2(0f, -4f)) < 6.5f);
                    Over(ink, open && (Vector2.Distance(p, m + new Vector2(0f, 5f)) > 9.5f || p.y > m.y + 3.6f));
                    break;
                }
                case Mood.Fine:
                    Over(ink, Ring(p, m + new Vector2(0f, 9f), 9f, 230f, 310f) < 1.8f);
                    break;
                case Mood.Hungry:
                {
                    bool open = Ellipse(p, m, new Vector2(6.5f, 7.5f)) < 0f;
                    Over(C("7A2E24"), open);
                    Over(C("E8706A"), open && Ellipse(p, m + new Vector2(0f, -4f), new Vector2(4.5f, 3f)) < 0f);
                    Over(ink, open && Ellipse(p, m, new Vector2(6.5f, 7.5f)) > -1.3f);
                    Over(C("9FD6F4"), Drop(p, m + new Vector2(7f, -12f), 2.6f, 6f) < 0f);
                    break;
                }
                case Mood.Thirsty: case Mood.Parched:
                {
                    bool open = Ellipse(p, m + new Vector2(0f, 2f), new Vector2(9f, 4.5f)) < 0f;
                    Over(C("7A2E24"), open);
                    Over(ink, open && Ellipse(p, m + new Vector2(0f, 2f), new Vector2(9f, 4.5f)) > -1.3f);
                    float tongue = Ellipse(p, m + new Vector2(2f, mood == Mood.Parched ? -7f : -4f), new Vector2(5.5f, mood == Mood.Parched ? 9f : 6f));
                    if (tongue < 0f && p.y < m.y + 1f) { Over(tongue > -1.2f ? C("A83A3A") : C("EC7470"), true); Over(C("C04E4E"), Mathf.Abs(p.x - m.x - 2f) < .7f && p.y < m.y - 1f); }
                    break;
                }
                case Mood.Sleepy:
                    Over(C("7A2E24"), Ellipse(p, m + new Vector2(0f, 1f), new Vector2(4.5f, 5.5f)) < 0f);
                    Over(ink, Mathf.Abs(Ellipse(p, m + new Vector2(0f, 1f), new Vector2(4.5f, 5.5f))) < .9f);
                    break;
                case Mood.Hurt:
                {
                    float box = BoxDistance(p, m, new Vector2(12f, 5.5f), 4f);
                    Over(C("FFF8EE"), box < 0f);
                    Over(ink, box > -1.6f && box < 0f || box < 0f && (Mathf.Abs(p.y - m.y) < .8f || Mathf.Abs(p.x - m.x) < .8f || Mathf.Abs(Mathf.Abs(p.x - m.x) - 6f) < .8f));
                    break;
                }
                case Mood.Starving: case Mood.Faint:
                    Over(ink, Mathf.Abs(p.x - m.x) < (mood == Mood.Faint ? 9f : 12f) && Mathf.Abs(p.y - (m.y + 2.5f * Mathf.Sin((p.x - m.x) * .6f))) < 1.7f);
                    break;
                case Mood.Exhausted:
                    Over(ink, Segment(p, m + new Vector2(-8f, 1f), m + new Vector2(8f, 1f)) < 1.7f);
                    break;
            }

            // ---- What goes round the face.
            switch (mood)
            {
                case Mood.Sleepy: case Mood.Exhausted:
                    Over(C("6A58A8"), Zed(p, new Vector2(98f, 100f), 11f) < 2.2f || Zed(p, new Vector2(113f, 115f), 7f) < 1.7f || mood == Mood.Exhausted && Zed(p, new Vector2(84f, 116f), 6f) < 1.5f);
                    break;
                case Mood.Thirsty: case Mood.Parched:
                {
                    float sweat = Drop(p, new Vector2(104f, 66f), 6.5f, 14f);
                    Over(C("2E74B0"), sweat < 0f); Over(C("8CCBF2"), sweat < -1.6f); Over(Color.white, Vector2.Distance(p, new Vector2(102f, 66f)) < 1.8f);
                    if (mood == Mood.Parched)
                    {
                        float second = Drop(p, new Vector2(22f, 76f), 5f, 11f);
                        Over(C("2E74B0"), second < 0f); Over(C("8CCBF2"), second < -1.4f);
                        for (int i = 0; i < 3; i++)
                        {
                            float x = 44f + i * 20f;
                            Over(C("E0622E"), p.y > 112f && p.y < 126f && Mathf.Abs(p.x - (x + 2.5f * Mathf.Sin(p.y * .55f))) < 1.4f);
                        }
                    }
                    break;
                }
                case Mood.Hurt: case Mood.Faint:
                {
                    // A sticking plaster on the forehead.
                    Vector2 q = p - new Vector2(82f, 79f);
                    float a = 28f * Mathf.Deg2Rad;
                    Vector2 r = new Vector2(q.x * Mathf.Cos(a) + q.y * Mathf.Sin(a), -q.x * Mathf.Sin(a) + q.y * Mathf.Cos(a));
                    float band = BoxDistance(r, Vector2.zero, new Vector2(13f, 4.5f), 3.5f);
                    Over(C("A8844E"), band < 0f); Over(C("F2D8A8"), band < -1.3f);
                    Over(C("E8C088"), band < 0f && Mathf.Abs(r.x) < 4f);
                    if (mood == Mood.Faint)
                        foreach (Vector2 at in new[]{ new Vector2(26f, 110f), new Vector2(64f, 121f), new Vector2(102f, 110f) })
                        { Over(C("A8781E"), Star(p, at, 8f, 3.4f)); Over(C("F8D64E"), Star(p, at, 6.2f, 2.5f)); }
                    break;
                }
            }
            return col;
        }
        // Distance to a rounded box of half size `half` round `c` (negative inside).
        static float BoxDistance(Vector2 p, Vector2 c, Vector2 half, float radius)
        {
            Vector2 q = new Vector2(Mathf.Abs(p.x - c.x), Mathf.Abs(p.y - c.y)) - half + new Vector2(radius, radius);
            return new Vector2(Mathf.Max(q.x, 0f), Mathf.Max(q.y, 0f)).magnitude + Mathf.Min(Mathf.Max(q.x, q.y), 0f) - radius;
        }
        static float Ellipse(Vector2 p, Vector2 c, Vector2 r) => (new Vector2((p.x - c.x) / r.x, (p.y - c.y) / r.y).magnitude - 1f) * Mathf.Min(r.x, r.y);
        // Distance to an arc of a circle, from one angle to another (degrees, anticlockwise from +x).
        static float Ring(Vector2 p, Vector2 c, float r, float from, float to)
        {
            Vector2 d = p - c;
            float a = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg, mid = (from + to) * .5f, half = (to - from) * .5f;
            if (Mathf.Abs(Mathf.DeltaAngle(a, mid)) <= half || half >= 180f) return Mathf.Abs(d.magnitude - r);
            Vector2 e1 = c + new Vector2(Mathf.Cos(from * Mathf.Deg2Rad), Mathf.Sin(from * Mathf.Deg2Rad)) * r;
            Vector2 e2 = c + new Vector2(Mathf.Cos(to * Mathf.Deg2Rad), Mathf.Sin(to * Mathf.Deg2Rad)) * r;
            return Mathf.Min(Vector2.Distance(p, e1), Vector2.Distance(p, e2));
        }
        // A drop of water, round at the bottom and coming to a point at the top (negative inside).
        static float Drop(Vector2 p, Vector2 c, float r, float height)
        {
            float round = Vector2.Distance(p, c) - r;
            if (p.y < c.y) return round;
            float t = (p.y - c.y) / height;
            float cone = t > 1f ? Vector2.Distance(p, c + Vector2.up * height) : Mathf.Abs(p.x - c.x) - r * (1f - t) * (1f - t * .15f);
            return Mathf.Min(round, cone);
        }
        // A five-pointed star with a point upwards.
        static bool Star(Vector2 p, Vector2 c, float outer, float inner)
        {
            Vector2 d = p - c;
            float a = Mathf.Atan2(d.x, d.y), t = Mathf.Abs(Mathf.Cos(2.5f * a));
            return d.magnitude < Mathf.Lerp(inner, outer, t * t * t);
        }
        // The letter z, `size` across, its bottom left at `at`.
        static float Zed(Vector2 p, Vector2 at, float size)
        {
            Vector2 a = at + new Vector2(0f, size), b = at + new Vector2(size, size), c = at, d = at + new Vector2(size, 0f);
            return Mathf.Min(Segment(p, a, b), Mathf.Min(Segment(p, b, c), Segment(p, c, d)));
        }

        // ---- The wild berry bushes: how each kind looks, in Berries.All's order.
        enum BerryShape { Round, Cone, Aggregate, Oval, Strings, Umbels }
        sealed class BerryLook
        {
            public string dark, leaf, tip, skin, shine, flower;
            public float height, width, size;
            public int lobes, count;
            public BerryShape shape;
            public bool stems;
        }
        static BerryLook L(string dark, string leaf, string tip, float height, float width, int lobes, string skin, string shine, float size, BerryShape shape, int count,
            bool stems = false, string flower = null) =>
            new BerryLook { dark = dark, leaf = leaf, tip = tip, height = height, width = width, lobes = lobes, skin = skin, shine = shine, size = size, shape = shape, count = count, stems = stems, flower = flower };
        static readonly BerryLook[] BerryLooks =
        {
            // Wild strawberry: a low, wide patch of leaves, red cones and a few white flowers.
            L("2F6A32", "4E8E3E", "8CC060", .34f, 1.05f, 7, "D9303A", "F46A5A", .1f, BerryShape.Cone, 10, false, "FFF8EC"),
            // Bilberry: a knee-high shrub of fine leaves, dusky blue berries.
            L("2E5A3A", "4A7E46", "7FAE56", .55f, .8f, 6, "34426E", "7484C0", .075f, BerryShape.Round, 24),
            // Blackberry: an arching bramble, glossy black clusters and a few still red.
            L("28502E", "3F7A3C", "6E9E4A", .85f, 1.15f, 7, "1E1A2A", "5A4A70", .1f, BerryShape.Aggregate, 18, true),
            // Gooseberry: a prickly shrub with big pale green berries.
            L("2A5230", "42723C", "6A9A4C", .7f, .85f, 6, "C8E07A", "F4FCC8", .11f, BerryShape.Round, 14, true),
            // Redcurrant: strings of shining scarlet beads.
            L("2F6436", "4E8E44", "86B85A", .75f, .9f, 6, "D22A2E", "FF7A70", .056f, BerryShape.Strings, 14, true),
            // Sea buckthorn: a tall silver-green thicket packed with orange.
            L("3E5E46", "5E805E", "86A27C", 1.2f, .9f, 6, "EE8A1E", "FFC24A", .065f, BerryShape.Oval, 18, true),
            // Elderberry: the tallest, with flat heads of tiny dark purple berries.
            L("2C5634", "466F3C", "769E50", 1.45f, 1.2f, 7, "2A1A38", "6A4A80", .05f, BerryShape.Umbels, 12, true),
            // Lingonberry: an ankle-high evergreen mat with small red berries.
            L("1F4A2E", "2F6A3A", "5A8E4A", .32f, .9f, 6, "B81E2A", "EE5A62", .065f, BerryShape.Round, 16),
            // Cloudberry: low, broad-leaved, a few amber berries.
            L("3E6A34", "5E9444", "9AC06A", .36f, .95f, 5, "F2A63A", "FFDA80", .11f, BerryShape.Aggregate, 7),
            // Wild rose: rosehips among pink flowers.
            L("2F5E30", "4A8238", "7AAE50", 1.1f, 1f, 7, "D8401E", "F47C44", .09f, BerryShape.Oval, 16, true, "F4A0B8"),
        };

        static void BuildBerryKit(ChunkKit kit)
        {
            int kinds = Berries.All.Length;
            kit.berryBushes = new Mesh[kinds]; kit.berryBare = new Mesh[kinds];
            for (int i = 0; i < kinds; i++)
            {
                kit.berryBushes[i] = SaveMesh("Berry bush " + Berries.All[i].id, BerryBushMesh(i, true));
                kit.berryBare[i] = SaveMesh("Berry bush " + Berries.All[i].id + " bare", BerryBushMesh(i, false));
            }
        }
        // One bush: woody stems for the tall ones, leafy lobes, and (laden) its berries on the outside of the leaves. The
        // leaves are the same laden or bare: the berries come from a random of their own.
        /// <summary>Leaves the leafy lobes out (their places still set where the berries go): the streamed world's berry bushes
        /// take the nature kit's leaves (VillageBuilder.WildKit.cs).</summary>
        static bool berryKitLeaves;
        static Mesh BerryBushMesh(int kind, bool laden)
        {
            BerryLook look = BerryLooks[kind];
            var s = Crafted(3100 + kind); var rng = new System.Random(3301 + kind * 37);
            Color dark = Hex(look.dark), body = Hex(look.leaf), tip = Hex(look.tip), bark = Hex("6E4B34"), barkLight = Hex("8A6444");
            float h = look.height, w = look.width;
            if (look.stems)
                for (int i = 0; i < 4; i++)
                {
                    float a = i * Mathf.PI * .5f + Range(rng, 0f, 1f);
                    var lean = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * w * .25f;
                    s.Tube(new[]{ Vector3.zero, lean * .4f + Vector3.up * h * .35f, lean + Vector3.up * h * .6f }, t => Mathf.Lerp(.035f, .015f, t) * Mathf.Max(1f, h), 5, t => Mix(bark, barkLight, t));
                }
            var lobes = new List<(Vector3 centre, Vector3 size)>();
            for (int i = 0; i < look.lobes; i++)
            {
                float around = i * Mathf.PI * 2f / look.lobes + Range(rng, 0f, 1f), reach = Range(rng, .15f, .42f) * w;
                var centre = new Vector3(Mathf.Cos(around) * reach, Range(rng, .5f, .78f) * h, Mathf.Sin(around) * reach);
                var size = new Vector3(.4f * w, .42f * h, .4f * w) * Range(rng, .8f, 1.12f);
                lobes.Add((centre, size));
                if (!berryKitLeaves) s.Blob(centre, size, 10, 6, rng, d => Mix(dark, Mix(body, tip, Mathf.Clamp01(d.y)), Mathf.Clamp01(d.y * .7f + .6f)), .12f);
            }
            // A bramble's canes arch out over its leaves.
            if (kind == 2)
                for (int i = 0; i < 3; i++)
                {
                    float a = i * Mathf.PI * 2f / 3f + .4f;
                    var out1 = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                    s.Tube(new[]{ out1 * w * .2f + Vector3.up * h * .5f, out1 * w * .4f + Vector3.up * h * 1.05f, out1 * w * .62f + Vector3.up * h * .85f, out1 * w * .68f + Vector3.up * h * .55f },
                        t => Mathf.Lerp(.045f, .025f, t), 5, t => Mix(Hex("5A2A30"), Hex("7E3A40"), t));
                }
            if (!laden) return s.Build("Berry bush bare");
            var berries = new System.Random(911 + kind * 13);
            Color skin = Hex(look.skin, .45f), shine = Hex(look.shine, .5f);
            Color flower = look.flower != null ? Hex(look.flower, .1f) : Color.clear;
            // On the outside of a lobe: over its top and round its sides, rarely underneath.
            Vector3 OnLobe()
            {
                var (centre, size) = lobes[berries.Next(lobes.Count)];
                var dir = new Vector3(Range(berries, -1f, 1f), Range(berries, -.1f, 1f), Range(berries, -1f, 1f)).normalized;
                return centre + Vector3.Scale(dir, size) * 1.01f;
            }
            void Berry(Vector3 at, float r, Color c) => s.Blob(at, Vector3.one * r, 6, 4, berries, d => Mix(c, shine, Mathf.Clamp01(d.y * .8f + d.x * .3f)), 0f);
            for (int i = 0; i < look.count; i++)
            {
                Vector3 at = OnLobe();
                float r = look.size * Range(berries, .85f, 1.15f);
                switch (look.shape)
                {
                    case BerryShape.Round: Berry(at, r, skin); break;
                    case BerryShape.Cone:
                        s.Blob(at, new Vector3(r, r * 1.3f, r), 6, 5, berries, d => Mix(skin, shine, Mathf.Clamp01(d.y * .6f + .3f)), 0f);
                        s.Blob(at + Vector3.up * r * 1.1f, new Vector3(r * .9f, r * .25f, r * .9f), 6, 3, berries, d => Hex("3E7A2E"), 0f);
                        break;
                    case BerryShape.Aggregate:
                        // A cluster of little drupelets; a blackberry's unripe ones are red.
                        Color ripe = kind == 2 && i % 4 == 3 ? Hex("C83A4A", .4f) : skin;
                        for (int k = 0; k < 6; k++)
                        {
                            var d = new Vector3(Range(berries, -1f, 1f), Range(berries, -1f, 1f), Range(berries, -1f, 1f)).normalized;
                            Berry(at + d * r * .55f, r * .5f, ripe);
                        }
                        break;
                    case BerryShape.Oval:
                        for (int k = 0; k < (kind == 5 ? 3 : 1); k++)
                        {
                            Vector3 o = at + new Vector3(Range(berries, -1f, 1f), Range(berries, -.5f, .5f), Range(berries, -1f, 1f)) * r * (kind == 5 ? 1.4f : 0f);
                            s.Blob(o, new Vector3(r * .8f, r * 1.25f, r * .8f), 6, 4, berries, d => Mix(skin, shine, Mathf.Clamp01(d.y * .7f + .3f)), 0f);
                        }
                        break;
                    case BerryShape.Strings:
                        for (int k = 0; k < 4; k++) Berry(at + new Vector3(Mathf.Sin(k * 1.3f) * r * .5f, -k * r * 1.5f, Mathf.Cos(k * 1.3f) * r * .5f), r * (1f - k * .08f), skin);
                        break;
                    case BerryShape.Umbels:
                        for (int k = 0; k < 9; k++)
                        {
                            float a = k * 2.4f, reach = r * 3.2f * Mathf.Sqrt(k / 9f);
                            Berry(at + new Vector3(Mathf.Cos(a) * reach, -reach * .15f, Mathf.Sin(a) * reach), r, skin);
                        }
                        break;
                }
            }
            if (look.flower != null)
                for (int i = 0; i < 6; i++)
                {
                    Vector3 at = OnLobe();
                    float r = look.size * 1.1f;
                    for (int k = 0; k < 5; k++)
                    {
                        float a = k * Mathf.PI * .4f;
                        s.Blob(at + new Vector3(Mathf.Cos(a), .15f, Mathf.Sin(a)) * r, new Vector3(r * .75f, r * .3f, r * .75f), 6, 3, berries, d => flower, 0f);
                    }
                    s.Blob(at + Vector3.up * r * .25f, Vector3.one * r * .4f, 6, 3, berries, d => Hex("F2C43C", .2f), 0f);
                }
            return s.Build("Berry bush");
        }

        /// <summary>The berries as goods, for their pictures in the bag: a handful on a leaf, in the bush's own colours.</summary>
        static bool DrawBerries(string id)
        {
            int kind = Array.FindIndex(Berries.All, k => k.id == id);
            if (kind < 0) return false;
            BerryLook look = BerryLooks[kind];
            Color skin = Hex(look.skin, .45f), shine = Hex(look.shine, .5f);
            FBlob(new Vector3(0f, .012f, 0f), new Vector3(.2f, .012f, .13f), Hex(look.leaf, .1f), 12, 3, .02f);
            FBlob(new Vector3(.08f, .02f, .02f), new Vector3(.08f, .01f, .04f), Hex(look.tip, .1f), 8, 3, .02f);
            float r = Mathf.Clamp(look.size * .6f, .035f, .06f);
            var at = new List<Vector3>();
            for (int ring = 0, n = 0; n < 7; ring++)
                for (int k = 0; k < (ring == 0 ? 1 : 6) && n < 7; k++, n++)
                {
                    float a = k * Mathf.PI / 3f + ring * .5f;
                    at.Add(new Vector3(Mathf.Cos(a) * r * 1.8f * ring, .02f + r, Mathf.Sin(a) * r * 1.6f * ring));
                }
            at.Add(new Vector3(r * .9f, .02f + r * 2.5f, 0f)); at.Add(new Vector3(-r * .9f, .02f + r * 2.5f, r * .3f));
            foreach (Vector3 p in at)
            {
                switch (look.shape)
                {
                    case BerryShape.Cone:
                        FBlob(p, new Vector3(r, r * 1.3f, r), skin, 8, 6, .01f);
                        FBlob(p + Vector3.up * r * 1.1f, new Vector3(r * .8f, r * .25f, r * .8f), Hex("3E7A2E", .1f), 6, 3, .01f);
                        break;
                    case BerryShape.Aggregate:
                        for (int k = 0; k < 7; k++)
                        {
                            float a = k * .9f, up = k == 6 ? 1f : .2f;
                            FBlob(p + new Vector3(Mathf.Cos(a) * r * .5f * (1f - up), up * r * .45f, Mathf.Sin(a) * r * .5f * (1f - up)), Vector3.one * r * .55f, k % 2 == 0 ? skin : shine, 6, 4, 0f);
                        }
                        break;
                    case BerryShape.Oval: FBlob(p, new Vector3(r * .8f, r * 1.2f, r * .8f), skin, 8, 6, .01f); break;
                    default: FBlob(p, Vector3.one * r, skin, 8, 6, .01f); FBlob(p + new Vector3(r * .35f, r * .45f, -r * .3f), Vector3.one * r * .3f, shine, 6, 4, 0f); break;
                }
            }
            return true;
        }

        /// <summary>The ten berry bushes laden (front) and bare (back), with a log and a lump of stone and a 1.8 m post
        /// for scale, photographed to Library/CozyQuestBerries.png without touching the scene (Library/CozyQuestBerryPreview.request).</summary>
        [MenuItem("CozyQuest/Preview berry bushes")]
        static void BerryLineup()
        {
            LoadPalette();
            if (!palette.ContainsKey(CraftMat)) CraftMaterials();
            var made = new List<Mesh>();
            Material flora = AssetDatabase.LoadAssetAtPath<Material>(Root + "/Materials/Wild foliage.mat") ?? palette[CraftMat];
            var root = new GameObject("Berry lineup") { hideFlags = HideFlags.HideAndDontSave }.transform;
            root.position = IconStudio + Vector3.right * 120f;
            void Put(Mesh mesh, Vector3 at, Material material, Quaternion turn)
            {
                made.Add(mesh);
                var go = new GameObject(mesh.name, typeof(MeshFilter), typeof(MeshRenderer)); go.hideFlags = HideFlags.HideAndDontSave;
                go.transform.SetParent(root, false); go.transform.localPosition = at; go.transform.localRotation = turn;
                go.GetComponent<MeshFilter>().sharedMesh = mesh; go.GetComponent<MeshRenderer>().sharedMaterial = material;
            }
            for (int i = 0; i < Berries.All.Length; i++)
            {
                Put(BerryBushMesh(i, true), new Vector3(i * 1.9f, 0f, 0f), flora, Quaternion.identity);
                Put(BerryBushMesh(i, false), new Vector3(i * 1.9f, 0f, 2.4f), flora, Quaternion.identity);
            }
            Put(LogMesh(), new Vector3(-2.2f, 0f, 0f), palette[CraftMat], Quaternion.Euler(0f, 60f, 0f));
            Put(LogMesh(), new Vector3(-2.2f, 0f, .7f), palette[CraftMat], Quaternion.Euler(0f, 75f, 0f));
            Put(RubbleMesh(), new Vector3(-2.2f, 0f, 1.6f), palette[CraftMat], Quaternion.identity);
            var post = new Sculpt(); post.Block(new Vector3(0f, .9f, 0f), new Vector3(.08f, 1.8f, .08f), Hex("C9B08A"));
            Put(post.Build("Scale post"), new Vector3(-3.2f, 0f, 1f), palette[CraftMat], Quaternion.identity);
            var camera = new GameObject("Lineup camera") { hideFlags = HideFlags.HideAndDontSave }.AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = new Color(.62f, .74f, .45f);
            camera.nearClipPlane = .1f; camera.farClipPlane = 200f; camera.fieldOfView = 30f;
            var data = camera.gameObject.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>(); data.renderPostProcessing = false;
            const int width = 2400, height = 1000;
            camera.aspect = width / (float)height;
            var bounds = new Bounds(root.position, Vector3.zero);
            foreach (Renderer r in root.GetComponentsInChildren<Renderer>()) { r.shadowCastingMode = ShadowCastingMode.Off; bounds.Encapsulate(r.bounds); }
            // From the south, looking down as the game's camera does.
            Quaternion view = Quaternion.LookRotation(new Vector3(0f, -.62f, 1f), Vector3.up);
            camera.transform.rotation = view;
            camera.transform.position = bounds.center - view * Vector3.forward * (bounds.size.x * .5f / Mathf.Tan(camera.fieldOfView * .5f * Mathf.Deg2Rad) / camera.aspect * 1.05f + 2f);
            var target = new RenderTexture(width, height, 24);
            camera.targetTexture = target; camera.Render(); camera.targetTexture = null;
            RenderTexture.active = target;
            var shot = new Texture2D(width, height, TextureFormat.RGB24, false); shot.ReadPixels(new Rect(0, 0, width, height), 0, 0); shot.Apply();
            RenderTexture.active = null; target.Release(); Object.DestroyImmediate(target);
            File.WriteAllBytes("Library/CozyQuestBerries.png", shot.EncodeToPNG());
            Object.DestroyImmediate(shot); Object.DestroyImmediate(camera.gameObject); Object.DestroyImmediate(root.gameObject);
            foreach (Mesh m in made) Object.DestroyImmediate(m);
            File.WriteAllText("Library/CozyQuestBerryPreview.result", "PASS: berry bushes rendered.\n");
        }

        // ---- What trees and rocks break into: a length of log and a lump of stone, lying on the ground.
        static void BuildGroundPieces()
        {
            var items = parent.GetComponentInChildren<GroundItems>(true);
            if (!items) return;
            foreach (string stale in new[]{ "Dropped log template", "Dropped rubble template" })
            {
                Transform old = items.transform.Find(stale);
                if (old) Object.DestroyImmediate(old.gameObject);
            }
            items.log = GroundPiece(items.transform, "log", SaveMesh("Ground log", LogMesh()));
            items.rubble = GroundPiece(items.transform, "rubble", SaveMesh("Ground rubble", RubbleMesh()));
            EditorUtility.SetDirty(items);
        }
        static GameObject GroundPiece(Transform root, string name, Mesh mesh)
        {
            var go = new GameObject("Dropped " + name + " template"); go.transform.SetParent(root, false);
            Transform model = Node("Model", Vector3.zero, go.transform);
            Transform shape = Node("Shape", Vector3.zero, model);
            GameObject part = MeshObject(name == "log" ? "Log" : "Stone", mesh, Vector3.zero, Vector3.one, CraftMat, shape);
            part.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.On;
            Bounds b = mesh.bounds;
            shape.localPosition = new Vector3(-b.center.x, -b.min.y, -b.center.z);
            var reach = go.AddComponent<SphereCollider>(); reach.isTrigger = true; reach.radius = name == "log" ? .6f : .45f; reach.center = Vector3.up * .25f;
            go.AddComponent<GroundItem>().model = model;
            go.SetActive(false);
            return go;
        }
        // A length of trunk lying along z: bark round it, pale cut ends with their rings, and a stub of a branch.
        static Mesh LogMesh()
        {
            var s = Crafted(4410);
            Color bark = Hex("6E4B34"), barkLight = Hex("8A6444"), heart = Hex("D9B380"), ring = Hex("B88A55");
            const float r = .22f, length = 1.05f;
            s.At(new Vector3(0f, r, -length * .5f), Quaternion.Euler(90f, 0f, 0f));
            s.Lathe(new[]{ V(0f, 0f), V(r * .6f, 0f), V(r * .95f, .005f), V(r, .04f), V(r * 1.03f, length * .5f), V(r, length - .04f), V(r * .95f, length - .005f), V(r * .6f, length), V(0f, length) }, 9,
                (t, a) => t < .3f || t > .7f ? (t < .07f || t > .93f ? heart : t < .2f || t > .8f ? ring : heart) : Mix(bark, barkLight, .5f + .5f * Mathf.Sin(a * 4f + t * 9f)));
            s.At(new Vector3(r * .7f, r * 1.25f, .12f), Quaternion.Euler(0f, 0f, -55f));
            s.Lathe(new[]{ V(0f, 0f), V(.05f, 0f), V(.04f, .14f), V(0f, .15f) }, 6, (t, a) => t > .8f ? heart : bark);
            return s.Build("Ground log");
        }
        // Two or three chunks of grey stone.
        static Mesh RubbleMesh()
        {
            var s = Crafted(4420); var rng = new System.Random(4421);
            Color grey = Hex("75736E", .14f), light = Hex("8E8B84", .14f), dark = Hex("55534E", .08f);
            s.Pillow(new Vector3(0f, .15f, 0f), new Vector3(.25f, .16f, .2f), 2.4f, 10, 7, d => d.y > .5f ? light : d.y < -.1f ? dark : grey);
            s.Pillow(new Vector3(.2f, .09f, .1f), new Vector3(.13f, .09f, .11f), 2.4f, 8, 6, d => d.y > .5f ? light : grey);
            return s.Build("Ground rubble");
        }

        // ---- Where the wanderer can drink: along the brook, round the spring, and at the pond's edge.
        static void BuildDrinkingWater()
        {
            Transform stale = parent.Find("Drinking water");
            if (stale) Object.DestroyImmediate(stale.gameObject);
            Transform root = Group("Drinking water");
            // On the meadow's level, where the water runs; the wanderer reaches it from the bank.
            void Spot(Vector2 at, string place, float radius)
            {
                var go = new GameObject(place == "water.pond" ? "Pond edge" : place == "water.spring" ? "Spring" : "Brook", typeof(SphereCollider), typeof(DrinkingWater));
                go.transform.SetParent(root, false); go.transform.position = new Vector3(at.x, 0f, at.y);
                var reach = go.GetComponent<SphereCollider>(); reach.isTrigger = true; reach.radius = radius; reach.center = Vector3.up * .3f;
                go.GetComponent<DrinkingWater>().place = place;
            }
            List<Vector2> line = BrookLine;
            // Every couple of metres down the brook, from below the spring to where it meets the pond.
            for (int i = Mathf.RoundToInt(2.4f / .3f); i < line.Count; i += 8) Spot(line[i], "water.brook", 1.1f);
            Spot(SpringAt, "water.spring", SpringRadius + .9f);
            FishingWater pond = parent.GetComponentInChildren<FishingWater>(true);
            if (pond && pond.outline.Length > 2)
            {
                float walked = 0f, step = 3f;
                for (int i = 0; i < pond.outline.Length; i++)
                {
                    Vector2 a = pond.outline[i], b = pond.outline[(i + 1) % pond.outline.Length];
                    float span = Vector2.Distance(a, b);
                    for (; walked < span; walked += step) Spot(Vector2.Lerp(a, b, walked / span), "water.pond", 1.2f);
                    walked -= span;
                }
            }
        }
    }
}
