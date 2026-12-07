using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace CozyQuest.Editor
{
    // The HUD round the wanderer's card (2026-09-27): the quests in a card under it (fold and close, J for the quest page,
    // a scroll button top right), what is picked up in lines with no card above the minimap that fade, a small red line
    // by the wanderer when something cannot be done, and the layout that sizes the interface and stacks the left column so
    // it fits any screen. Built after the map and the hammer's palette, which it arranges (InstallSurvival).
    public static partial class VillageBuilder
    {
        static void BuildHudExtras(VillageHud hud, VillagePlayer player)
        {
            if (!hud || !player) return;
            if (!Ui("Coin") || !Ui("Scroll")) BakeSurvivalSprites();
            // The old right-hand column (explore, satchel, coins, order) is gone: its parts moved to the left and the feed.
            foreach (string stale in new[]{ "Right column", "Quests", "Quest panel", "Quest button", "Pickup feed", "Refusal" }) Replace(hud, stale);

            // ---- The quests, in a card under the wanderer's.
            RectTransform card = Panel("Quests", hud.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(8, -160), new Vector2(StatusWidth, 60));
            Skin(card, "Panel", 2.4f);
            Text title = Label("Title", card, "", new Vector2(18, -10), new Vector2(StatusWidth - 80, 18), 12, FontStyle.Bold);
            title.color = Ink; title.raycastTarget = true;
            RectTransform fold = Panel("Fold", card, new Vector2(1, 1), new Vector2(.5f, .5f), new Vector2(-36, -19), new Vector2(18, 18));
            Image foldImage = fold.GetComponent<Image>(); foldImage.sprite = Ui("Chevron"); foldImage.type = Image.Type.Simple; foldImage.color = Color.white; foldImage.raycastTarget = true;
            RectTransform close = Panel("Close", card, new Vector2(1, 1), new Vector2(.5f, .5f), new Vector2(-16, -19), new Vector2(16, 16));
            Image closeImage = close.GetComponent<Image>(); closeImage.sprite = Ui("Cross"); closeImage.type = Image.Type.Simple; closeImage.color = Color.white; closeImage.raycastTarget = true;
            Text body = Label("Body", card, "", new Vector2(18, -32), new Vector2(StatusWidth - 36, 40), 12, FontStyle.Normal);
            body.color = Ink; body.horizontalOverflow = HorizontalWrapMode.Wrap; body.lineSpacing = 1.05f;
            var tracker = hud.GetComponent<QuestTracker>() ?? hud.gameObject.AddComponent<QuestTracker>();
            tracker.hud = hud; tracker.card = card; tracker.title = title; tracker.body = body; tracker.key = null;
            tracker.foldButton = fold; tracker.closeButton = close; tracker.palette = hud.GetComponent<BuildPanel>();
            EditorUtility.SetDirty(tracker);

            // ---- The quest page (J) and its scroll button, left of the (i).
            RectTransform button = Panel("Quest button", hud.transform, Vector2.one, new Vector2(.5f, .5f), new Vector2(-142, -38), new Vector2(50, 50));
            Image face = button.GetComponent<Image>(); face.sprite = Ui("Round button"); face.type = Image.Type.Simple; face.color = Color.white; face.raycastTarget = true;
            Picture("Icon", button, new Vector2(.5f, .5f), new Vector2(0, 1), new Vector2(28, 28)).sprite = Ui("Scroll");
            KeyBadge(button, VillageKeys.Readable(VillageKeys.Default(Control.Quests)));
            const float width = 560f, height = 470f, left = 40f;
            RectTransform panel = Panel("Quest panel", hud.transform, new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(0, 16), new Vector2(width, height));
            Skin(panel, "Panel", 1.5f).raycastTarget = true;
            Ribbon(panel, Lang.English("ui.quests"), out _);
            Text closeHint = Label("Close hint", panel, "", new Vector2(left, -40), new Vector2(360, 18), 12, FontStyle.Normal);
            closeHint.color = InkMuted;
            Text list = Label("List", panel, "", new Vector2(left, -70), new Vector2(width - left * 2f, height - 140), 13, FontStyle.Normal);
            list.color = Ink; list.horizontalOverflow = HorizontalWrapMode.Wrap; list.verticalOverflow = VerticalWrapMode.Truncate; list.lineSpacing = 1.08f;
            RectTransform track = Panel("Show on screen", panel, new Vector2(0, 1), new Vector2(0, 1), new Vector2(width - left - 210, -height + 60), new Vector2(210, 38));
            Skin(track, "Card", 2.4f).raycastTarget = true;
            Text trackLabel = Centred(track, "", 12, true, Ink);
            trackLabel.resizeTextForBestFit = true; trackLabel.resizeTextMinSize = 8; trackLabel.resizeTextMaxSize = 12;
            var window = hud.GetComponent<QuestWindow>() ?? hud.gameObject.AddComponent<QuestWindow>();
            window.panel = panel; window.button = button; window.player = player; window.hud = hud; window.list = list; window.closeHint = closeHint;
            window.trackButton = track; window.trackLabel = trackLabel; window.cardSprite = Ui("Card"); window.cardChosen = Ui("Card worn");
            panel.gameObject.SetActive(false);
            EditorUtility.SetDirty(window);

            // ---- What is picked up: lines with no card just above the minimap, newest at the bottom, fading.
            RectTransform minimap = hud.transform.Find("Minimap") as RectTransform;
            var area = new GameObject("Pickup feed", typeof(RectTransform)).GetComponent<RectTransform>();
            area.SetParent(hud.transform, false);
            area.anchorMin = area.anchorMax = area.pivot = Vector2.zero; area.anchoredPosition = new Vector2(16, 190); area.sizeDelta = new Vector2(320, 150);
            var rows = new RectTransform[6];
            for (int i = 0; i < rows.Length; i++)
            {
                var row = new GameObject("Line " + (i + 1), typeof(RectTransform)).GetComponent<RectTransform>();
                row.SetParent(area, false);
                row.anchorMin = row.anchorMax = row.pivot = Vector2.zero; row.anchoredPosition = new Vector2(0, i * 24f); row.sizeDelta = new Vector2(320, 24);
                Image icon = Picture("Icon", row, new Vector2(0, .5f), new Vector2(11, 0), new Vector2(22, 22));
                Text line = Label("Text", row, "", Vector2.zero, Vector2.zero, 13, FontStyle.Bold);
                Stretch(line.rectTransform, 0f); line.alignment = TextAnchor.MiddleLeft; line.color = new Color(1f, .97f, .9f);
                line.horizontalOverflow = HorizontalWrapMode.Overflow;
                var outline = line.gameObject.AddComponent<Outline>(); outline.effectColor = new Color(.22f, .14f, .07f, .85f); outline.effectDistance = new Vector2(1f, -1f);
                Soften(line);
                row.gameObject.SetActive(false);
                rows[i] = row;
            }
            var feed = hud.GetComponent<PickupFeed>() ?? hud.gameObject.AddComponent<PickupFeed>();
            feed.hud = hud; feed.area = area; feed.rows = rows; feed.coin = Ui("Coin"); feed.minimap = minimap;
            EditorUtility.SetDirty(feed);

            // ---- Why something cannot be done: a small red line rising from over the wanderer's head.
            Text refusal = Label("Refusal", hud.transform, "", Vector2.zero, new Vector2(420, 22), 13, FontStyle.Bold);
            refusal.rectTransform.anchorMin = refusal.rectTransform.anchorMax = refusal.rectTransform.pivot = new Vector2(.5f, .5f);
            refusal.alignment = TextAnchor.MiddleCenter; refusal.color = new Color32(0xE8, 0x55, 0x40, 0xFF);
            refusal.horizontalOverflow = HorizontalWrapMode.Wrap;
            var edge = refusal.gameObject.AddComponent<Outline>(); edge.effectColor = new Color(.18f, .06f, .03f, .9f); edge.effectDistance = new Vector2(1f, -1f);
            refusal.gameObject.SetActive(false);
            var refused = hud.GetComponent<RefusalText>() ?? hud.gameObject.AddComponent<RefusalText>();
            refused.hud = hud; refused.label = refusal;
            EditorUtility.SetDirty(refused);

            // ---- A smaller prompt for what {Use} would do.
            Transform prompt = hud.transform.Find("Interaction prompt");
            if (prompt)
            {
                var layout = prompt.GetComponent<HorizontalLayoutGroup>();
                if (layout) layout.padding = new RectOffset(16, 16, 6, 8);
                if (hud.interaction) hud.interaction.fontSize = 12;
                ((RectTransform)prompt).anchoredPosition = new Vector2(0, 112);
            }

            // Under every window: the quest card, the feed and the refusal come just after the hotbar in drawing order.
            Transform hotbar = hud.transform.Find("Hotbar");
            if (hotbar)
                foreach (Transform piece in new[]{ refusal.transform, area, card })
                    piece.SetSiblingIndex(hotbar.GetSiblingIndex() + 1);

            // ---- The layout: the interface's size, and the left column stacked to fit above the minimap.
            var fit = hud.GetComponent<HudLayout>() ?? hud.gameObject.AddComponent<HudLayout>();
            var column = new List<RectTransform>();
            foreach (string name in new[]{ "Status", "Buffs", "Build palette", "Quests" })
                if (hud.transform.Find(name) is RectTransform item) column.Add(item);
            fit.column = column.ToArray(); fit.minimap = minimap;
            EditorUtility.SetDirty(fit);
            EditorUtility.SetDirty(hud);
        }
    }
}
