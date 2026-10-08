using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace CozyQuest.Editor
{
    // The window a placed furnishing opens (FurnitureWindow): a store beside the bag, a station's recipes and job, an
    // animal home's feed, a stall, a lockbox, a letter or a book, and a signpost's name, all in one panel whose parts
    // are shown for the piece in hand.
    public static partial class VillageBuilder
    {
        static void BuildFurnitureWindow(VillageHud hud, VillagePlayer player)
        {
            if (!hud || !player) return;
            Replace(hud, "Furniture panel");
            var window = hud.GetComponent<FurnitureWindow>();
            if (!window) window = hud.gameObject.AddComponent<FurnitureWindow>();
            const float width = 920f, height = 580f, left = 36f, right = 484f, top = -108f;
            RectTransform panel = Panel("Furniture panel", hud.transform, new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(0, 16), new Vector2(width, height));
            Skin(panel, "Panel", 1.5f).raycastTarget = true;
            Ribbon(panel, "", out Text title);
            Label("Close hint", panel, Lang.English("ui.esc_close"), new Vector2(left, -40), new Vector2(200, 18), 12, FontStyle.Normal).color = InkMuted;
            RectTransform close = Panel("Close button", panel, Vector2.one, new Vector2(.5f, .5f), new Vector2(-40, -40), new Vector2(40, 40));
            Image face = close.GetComponent<Image>(); face.sprite = Ui("Round button"); face.type = Image.Type.Simple; face.color = Color.white; face.raycastTarget = true;
            Text cross = Centred(close, "×", 22, true, Ink); cross.rectTransform.offsetMin = new Vector2(0, 3);
            Text about = Label("About", panel, "", new Vector2(left, -64), new Vector2(width - left * 2f, 40), 13, FontStyle.Normal);
            about.color = InkMuted; about.horizontalOverflow = HorizontalWrapMode.Wrap;

            RectTransform Group(string name)
            {
                var go = new GameObject(name, typeof(RectTransform)); go.transform.SetParent(panel, false);
                var rect = (RectTransform)go.transform; rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1); rect.anchoredPosition = Vector2.zero; rect.sizeDelta = new Vector2(width, height);
                return rect;
            }
            Text Heading(string name, Transform parent, Vector2 at, float w)
            {
                Text text = Label(name, parent, "", at, new Vector2(w, 18), 12, FontStyle.Bold); text.color = Ink; return text;
            }
            RectTransform Slot(string name, Transform parent, Vector2 at, float size)
            {
                var go = new GameObject(name, typeof(RectTransform), typeof(Image)); go.transform.SetParent(parent, false);
                var rect = (RectTransform)go.transform; rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1); rect.anchoredPosition = at; rect.sizeDelta = new Vector2(size, size);
                var image = go.GetComponent<Image>(); image.raycastTarget = true; image.color = Color.white;
                Skin(go.transform, "Socket", 2.2f);
                BuildInventoryIcon(go.transform, size / 66f * .82f);
                Text count = SlotCorner("Item", go.transform, "", 12, TextAnchor.LowerRight); count.color = Ink; Halo(count);
                return rect;
            }
            RectTransform Button(string name, Transform parent, Vector2 at, Vector2 size, string key)
            {
                RectTransform button = Panel(name, parent, new Vector2(0, 1), new Vector2(0, 1), at, size);
                Skin(button, "Card", 2.4f).raycastTarget = true;
                Text label = Centred(button, Lang.English(key), 13, true, Ink);
                label.resizeTextForBestFit = true; label.resizeTextMinSize = 9; label.resizeTextMaxSize = 13;
                return button;
            }

            // ---- A store beside the bag.
            RectTransform store = Group("Store");
            Text storeTitle = Heading("Store title", store, new Vector2(left, top), 400);
            const float cell = 58f, gap = 8f;
            var slots = new RectTransform[30];
            for (int i = 0; i < slots.Length; i++) slots[i] = Slot("Store slot " + (i + 1), store, new Vector2(left + i % 6 * (cell + gap), top - 22 - i / 6 * (cell + gap)), cell);
            float gridBottom = top - 22 - 5 * (cell + gap);
            RectTransform pagePrev = Button("Previous page", store, new Vector2(left, gridBottom - 4), new Vector2(40, 32), "ui.page_prev");
            Text pageLabel = Label("Page", store, "", new Vector2(left + 48, gridBottom - 10), new Vector2(80, 20), 13, FontStyle.Bold);
            pageLabel.color = Ink; pageLabel.alignment = TextAnchor.UpperCenter;
            RectTransform pageNext = Button("Next page", store, new Vector2(left + 136, gridBottom - 4), new Vector2(40, 32), "ui.page_next");
            RectTransform bag = Group("Bag");
            Text bagTitle = Heading("Bag title", bag, new Vector2(right, top), 400);
            var bagSlots = new RectTransform[24];
            for (int i = 0; i < bagSlots.Length; i++) bagSlots[i] = Slot("Bag slot " + (i + 1), bag, new Vector2(right + i % 6 * (cell + gap), top - 22 - i / 6 * (cell + gap)), cell);
            float bagBottom = top - 22 - 4 * (cell + gap);
            RectTransform putAll = Button("Put all", panel, new Vector2(right, bagBottom - 6), new Vector2(190, 40), "ui.put_all");
            RectTransform takeAll = Button("Take all", panel, new Vector2(right + 200, bagBottom - 6), new Vector2(190, 40), "ui.take_all");

            // ---- A station: its recipes on the left, the chosen one on the right.
            RectTransform station = Group("Station");
            var cards = new RectTransform[8];
            const float cardW = 200f, cardH = 80f;
            for (int i = 0; i < cards.Length; i++)
            {
                RectTransform card = Panel("Recipe " + (i + 1), station, new Vector2(0, 1), new Vector2(0, 1), new Vector2(left + i % 2 * (cardW + gap), top - i / 2 * (cardH + gap)), new Vector2(cardW, cardH));
                Skin(card, "Card", 2.2f).raycastTarget = true;
                Picture("Icon", card, new Vector2(0, .5f), new Vector2(36, 0), new Vector2(54, 54));
                Text name = Label("Title", card, "", new Vector2(70, -10), new Vector2(cardW - 78, 20), 13, FontStyle.Bold);
                name.color = Ink; name.resizeTextForBestFit = true; name.resizeTextMinSize = 9; name.resizeTextMaxSize = 13; name.verticalOverflow = VerticalWrapMode.Truncate;
                Text needs = Label("Needs", card, "", new Vector2(70, -32), new Vector2(cardW - 78, 40), 11, FontStyle.Normal);
                needs.color = InkMuted; needs.horizontalOverflow = HorizontalWrapMode.Wrap; needs.verticalOverflow = VerticalWrapMode.Truncate;
                cards[i] = card;
            }
            Image pickIcon = Picture("Chosen icon", station, new Vector2(0, 1), new Vector2(right + 32, top - 32), new Vector2(64, 64));
            Text pickName = Label("Chosen name", station, "", new Vector2(right + 76, top - 4), new Vector2(312, 22), 16, FontStyle.Bold); pickName.color = Ink;
            Text pickTime = Label("Chosen time", station, "", new Vector2(right + 76, top - 32), new Vector2(312, 36), 12, FontStyle.Normal);
            pickTime.color = InkMuted; pickTime.horizontalOverflow = HorizontalWrapMode.Wrap;
            var needIcons = new Image[4]; var needTexts = new Text[4];
            for (int i = 0; i < 4; i++)
            {
                needIcons[i] = Picture("Need icon " + (i + 1), station, new Vector2(0, 1), new Vector2(right + 18, top - 102 - i * 38), new Vector2(34, 34));
                needTexts[i] = Label("Need " + (i + 1), station, "", new Vector2(right + 42, top - 92 - i * 38), new Vector2(346, 22), 13, FontStyle.Bold);
                needTexts[i].color = Ink; needTexts[i].horizontalOverflow = HorizontalWrapMode.Wrap;
            }
            RectTransform makeOne = Button("Make one", station, new Vector2(right, top - 246), new Vector2(150, 40), "ui.make_one");
            RectTransform makeFive = Button("Make five", station, new Vector2(right + 160, top - 246), new Vector2(150, 40), "ui.make_five");
            Text jobText = Label("Job", station, "", new Vector2(right, top - 300), new Vector2(388, 20), 12, FontStyle.Bold); jobText.color = Ink;
            RectTransform bar = Panel("Job bar", station, new Vector2(0, 1), new Vector2(0, 1), new Vector2(right, top - 324), new Vector2(388, 14));
            bar.GetComponent<Image>().color = new Color(.2f, .16f, .12f, .25f);
            RectTransform fill = Panel("Fill", bar, new Vector2(0, .5f), new Vector2(0, .5f), Vector2.zero, new Vector2(388, 14));
            Image jobFill = fill.GetComponent<Image>(); jobFill.color = new Color(.45f, .68f, .38f); jobFill.type = Image.Type.Filled; jobFill.fillMethod = Image.FillMethod.Horizontal; jobFill.fillAmount = 0f;

            // ---- What it made (or the animals give), and its fuel.
            RectTransform tray = Group("Made");
            Image trayIcon = Picture("Made icon", tray, new Vector2(0, 1), new Vector2(right + 22, -470), new Vector2(44, 44));
            Text trayText = Label("Made text", tray, "", new Vector2(right + 50, -462), new Vector2(230, 36), 13, FontStyle.Bold);
            trayText.color = Ink; trayText.horizontalOverflow = HorizontalWrapMode.Wrap;
            RectTransform collect = Button("Collect", tray, new Vector2(right + 286, -452), new Vector2(104, 38), "ui.collect");
            RectTransform fuel = Group("Fuel");
            Image fuelIcon = Picture("Fuel icon", fuel, new Vector2(0, 1), new Vector2(left + 20, -478), new Vector2(38, 38));
            Text fuelText = Label("Fuel text", fuel, "", new Vector2(left + 46, -470), new Vector2(220, 22), 13, FontStyle.Bold); fuelText.color = Ink;
            RectTransform addFuel = Button("Add wood", fuel, new Vector2(left + 270, -460), new Vector2(138, 38), "ui.add_wood");

            // ---- A lockbox.
            RectTransform savings = Group("Savings");
            Text savingsText = Label("Savings text", savings, "", new Vector2(left, top - 10), new Vector2(420, 120), 16, FontStyle.Bold);
            savingsText.color = Ink; savingsText.horizontalOverflow = HorizontalWrapMode.Wrap;
            RectTransform deposit10 = Button("Deposit ten", savings, new Vector2(right, top - 6), new Vector2(190, 44), "ui.deposit_ten");
            RectTransform depositAll = Button("Deposit all", savings, new Vector2(right + 200, top - 6), new Vector2(190, 44), "ui.deposit_all");
            RectTransform withdraw10 = Button("Withdraw ten", savings, new Vector2(right, top - 60), new Vector2(190, 44), "ui.withdraw_ten");
            RectTransform withdrawAll = Button("Withdraw all", savings, new Vector2(right + 200, top - 60), new Vector2(190, 44), "ui.withdraw_all");

            // ---- A letter, a book, a story; and a stall's or the repair bench's word on the left.
            RectTransform read = Group("Reading");
            Text readText = Label("Reading text", read, "", new Vector2(left, top - 6), new Vector2(width - left * 2f, 360), 15, FontStyle.Normal);
            readText.color = Ink; readText.horizontalOverflow = HorizontalWrapMode.Wrap; readText.lineSpacing = 1.15f;
            RectTransform next = Button("Next", read, new Vector2(width - left - 150, -470), new Vector2(150, 40), "ui.read_next");
            RectTransform take = Button("Take", read, new Vector2(width - left - 150, -470), new Vector2(150, 40), "ui.take_gift");

            // ---- A signpost's name.
            RectTransform naming = Group("Naming");
            Label("Name prompt", naming, Lang.English("ui.name_prompt"), new Vector2(left, top - 6), new Vector2(420, 20), 14, FontStyle.Bold).color = Ink;
            var fieldGo = new GameObject("Name field", typeof(RectTransform), typeof(Image), typeof(InputField)); fieldGo.transform.SetParent(naming, false);
            var fieldRect = (RectTransform)fieldGo.transform; fieldRect.anchorMin = fieldRect.anchorMax = fieldRect.pivot = new Vector2(0, 1);
            fieldRect.anchoredPosition = new Vector2(left, top - 36); fieldRect.sizeDelta = new Vector2(420, 48);
            Skin(fieldGo.transform, "Socket", 2.2f).raycastTarget = true;
            Text typed = Label("Text", fieldGo.transform, "", Vector2.zero, Vector2.zero, 18, FontStyle.Bold);
            Stretch(typed.rectTransform, 0f); typed.rectTransform.offsetMin = new Vector2(14, 6); typed.rectTransform.offsetMax = new Vector2(-14, -6);
            typed.color = Ink; typed.alignment = TextAnchor.MiddleLeft; typed.supportRichText = false; typed.verticalOverflow = VerticalWrapMode.Truncate;
            Text hint = Label("Placeholder", fieldGo.transform, Lang.English("ui.name_placeholder"), Vector2.zero, Vector2.zero, 16, FontStyle.Normal);
            Stretch(hint.rectTransform, 0f); hint.rectTransform.offsetMin = new Vector2(14, 6); hint.rectTransform.offsetMax = new Vector2(-14, -6);
            hint.color = InkMuted; hint.alignment = TextAnchor.MiddleLeft;
            var field = fieldGo.GetComponent<InputField>(); field.textComponent = typed; field.placeholder = hint; field.characterLimit = 24; field.lineType = InputField.LineType.SingleLine;
            RectTransform saveName = Button("Save name", naming, new Vector2(left + 432, top - 38), new Vector2(150, 44), "ui.save_name");

            Text detail = Label("Detail", panel, "", new Vector2(left, -534), new Vector2(width - left * 2f, 22), 13, FontStyle.Normal);
            detail.color = InkMuted; detail.horizontalOverflow = HorizontalWrapMode.Wrap;

            window.panel = panel; window.closeButton = close; window.title = title; window.about = about; window.detail = detail;
            window.icons = AssetDatabase.LoadAssetAtPath<ItemIcons>(ItemIconsPath);
            window.slotSprite = Ui("Socket"); window.slotDim = Ui("Socket locked"); window.cardSprite = Ui("Card"); window.cardHover = Ui("Card worn"); window.cardChosen = Ui("Card worn");
            window.storeGroup = store; window.slots = slots; window.bagGroup = bag; window.bagSlots = bagSlots;
            window.putAll = putAll; window.takeAll = takeAll; window.pagePrev = pagePrev; window.pageNext = pageNext; window.pageLabel = pageLabel; window.storeTitle = storeTitle; window.bagTitle = bagTitle;
            window.stationGroup = station; window.cards = cards; window.pickIcon = pickIcon; window.pickName = pickName; window.pickTime = pickTime;
            window.needIcons = needIcons; window.needTexts = needTexts; window.makeOne = makeOne; window.makeFive = makeFive; window.jobFill = jobFill; window.jobText = jobText;
            window.trayGroup = tray; window.trayIcon = trayIcon; window.trayText = trayText; window.collect = collect;
            window.fuelGroup = fuel; window.fuelIcon = fuelIcon; window.fuelText = fuelText; window.addFuel = addFuel;
            window.savingsGroup = savings; window.savingsText = savingsText; window.deposit10 = deposit10; window.depositAll = depositAll; window.withdraw10 = withdraw10; window.withdrawAll = withdrawAll;
            window.readGroup = read; window.readText = readText; window.next = next; window.take = take;
            window.nameGroup = naming; window.nameField = field; window.saveName = saveName;
            panel.gameObject.SetActive(false);
            EditorUtility.SetDirty(window);
        }
    }
}
