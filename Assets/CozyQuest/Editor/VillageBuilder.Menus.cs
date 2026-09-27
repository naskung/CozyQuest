using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace CozyQuest.Editor
{
    // The windows over the game — bag, wardrobe, settings and help — the two round buttons at the top right that open
    // settings and help, and the hidden models copied when something is dropped on the ground.
    public static partial class VillageBuilder
    {
        static void BuildWindows(VillageHud hud, VillagePlayer player)
        {
            BuildInventory(hud, player);
            BuildCharacterWindow(hud, player);
            BuildSettingsWindow(hud, player);
            BuildInfoWindow(hud, player);
            BuildSeedWindow(hud, player);
            InstallFonts(hud);
            LocalizeBaked(hud);
        }
        // The (i) and the gear, top right, above the cards.
        static void BuildCornerButtons(VillageHud hud)
        {
            RectTransform RoundButton(string name, float x, string icon)
            {
                RectTransform button = Panel(name, hud.transform, Vector2.one, new Vector2(.5f, .5f), new Vector2(x, -38), new Vector2(50, 50));
                Image image = button.GetComponent<Image>();
                image.sprite = Ui("Round button"); image.type = Image.Type.Simple; image.color = Color.white; image.raycastTarget = true;
                Picture("Icon", button, new Vector2(.5f, .5f), new Vector2(0, 1), new Vector2(28, 28)).sprite = Ui(icon);
                return button;
            }
            RoundButton("Info button", -90, "Info");
            RoundButton("Settings button", -38, "Gear");
        }
        // The farming-pattern button beside the rows switch, and the picker it opens above the hotbar.
        static void BuildPatternControls(VillageHud hud, Vector2 at, float pickerBottom)
        {
            var sprites = new Sprite[PlayerToolbelt.Patterns.Length];
            for (int i = 0; i < sprites.Length; i++) sprites[i] = Ui("Pattern " + PlayerToolbelt.Patterns[i].x + "x" + PlayerToolbelt.Patterns[i].y);
            RectTransform button = Panel("Pattern button", hud.transform, new Vector2(.5f, 0), new Vector2(.5f, .5f), at, new Vector2(52, 52));
            Image face = button.GetComponent<Image>(); face.sprite = Ui("Round button"); face.type = Image.Type.Simple; face.color = Color.white; face.raycastTarget = true;
            Image icon = Picture("Icon", button, new Vector2(.5f, .5f), new Vector2(0, 1), new Vector2(36, 36)); icon.sprite = sprites[0];
            KeyBadge(button, VillageKeys.Readable(VillageKeys.Default(Control.Pattern)));
            Text count = Label("Count", button, "1", Vector2.zero, new Vector2(24, 16), 12, FontStyle.Bold);
            count.rectTransform.anchorMin = count.rectTransform.anchorMax = count.rectTransform.pivot = new Vector2(1, 0);
            count.rectTransform.anchoredPosition = new Vector2(2, -2); count.alignment = TextAnchor.LowerRight; count.color = Ink; Halo(count);
            button.gameObject.SetActive(false);

            const float card = 70f, cardGap = 8f, padding = 18f;
            int columns = 6, rows = (PlayerToolbelt.Patterns.Length + columns - 1) / columns;
            float width = columns * card + (columns - 1) * cardGap + padding * 2f, height = rows * (card + 14f) + (rows - 1) * cardGap + padding * 2f + 24f;
            RectTransform picker = Panel("Pattern picker", hud.transform, new Vector2(.5f, 0), new Vector2(.5f, 0), new Vector2(0, pickerBottom), new Vector2(width, height));
            Skin(picker, "Panel", 2.2f).raycastTarget = true;
            Label("Title", picker, Lang.English("ui.pattern_title"), new Vector2(padding + 2, -padding + 4), new Vector2(width - padding * 2f, 18), 12, FontStyle.Bold).color = InkMuted;
            var cards = new RectTransform[PlayerToolbelt.Patterns.Length];
            for (int i = 0; i < cards.Length; i++)
            {
                Vector2Int size = PlayerToolbelt.Patterns[i];
                RectTransform c = Panel("Pattern " + size.x + "x" + size.y, picker, new Vector2(0, 1), new Vector2(0, 1),
                    new Vector2(padding + i % columns * (card + cardGap), -padding - 22f - i / columns * (card + 14f + cardGap)), new Vector2(card, card + 14f));
                Skin(c, "Card", 2.6f).raycastTarget = true;
                Picture("Icon", c, new Vector2(.5f, 1), new Vector2(0, -32), new Vector2(50, 50)).sprite = sprites[i];
                Text label = Label("Label", c, size.x * size.y == 1 ? "1" : size.x + " × " + size.y, new Vector2(0, -62), new Vector2(card, 18), 12, FontStyle.Bold);
                label.alignment = TextAnchor.UpperCenter; label.color = Ink;
                cards[i] = c;
            }
            picker.gameObject.SetActive(false);
            hud.patternButton = button; hud.patternIcon = icon; hud.patternCount = count; hud.patternKey = button.Find("Key/Digit")?.GetComponent<Text>();
            hud.patternSprites = sprites; hud.patternPicker = picker; hud.patternCards = cards; hud.cardSprite = Ui("Card"); hud.cardChosen = Ui("Card worn");
        }
        static void Replace(VillageHud hud, string name)
        {
            var stale = new List<GameObject>();
            foreach (Transform child in hud.transform) if (child.name == name) stale.Add(child.gameObject);
            foreach (GameObject go in stale) Object.DestroyImmediate(go);
        }
        static Text Centred(Transform parent, string value, int size, bool bold, Color color)
        {
            Text text = Label("Label", parent, value, Vector2.zero, Vector2.zero, size, bold ? FontStyle.Bold : FontStyle.Normal);
            Stretch(text.rectTransform, 0f); text.alignment = TextAnchor.MiddleCenter; text.color = color;
            return text;
        }

        // ---- Settings: a key for every control, three volumes, the language, and the saves.
        static void BuildSettingsWindow(VillageHud hud, VillagePlayer player)
        {
            if (!hud || !player) return;
            Replace(hud, "Settings panel");
            var window = hud.GetComponent<SettingsWindow>();
            if (!window) window = hud.gameObject.AddComponent<SettingsWindow>();
            const float width = 760f, height = 520f, left = 40f;
            RectTransform panel = Panel("Settings panel", hud.transform, new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(0, 16), new Vector2(width, height));
            Skin(panel, "Panel", 1.5f).raycastTarget = true;
            Ribbon(panel, Lang.English("ui.settings"), out _);
            Label("Close hint", panel, Lang.English("ui.esc_close"), new Vector2(left, -40), new Vector2(200, 18), 12, FontStyle.Normal).color = InkMuted;
            RectTransform Tab(string name, string key, float x)
            {
                RectTransform tab = Panel(name, panel, new Vector2(0, 1), new Vector2(0, 1), new Vector2(x, -66), new Vector2(128, 36));
                Skin(tab, "Card", 2.4f).raycastTarget = true;
                Text title = Centred(tab, Lang.English(key), 13, true, Ink);
                title.resizeTextForBestFit = true; title.resizeTextMinSize = 9; title.resizeTextMaxSize = 13;
                return tab;
            }
            RectTransform controlsTab = Tab("Controls tab", "ui.tab_controls", left), soundTab = Tab("Sound tab", "ui.tab_sound", left + 136);
            RectTransform languageTab = Tab("Language tab", "ui.tab_language", left + 272), savesTab = Tab("Saves tab", "ui.tab_saves", left + 408);
            RectTransform displayTab = Tab("Display tab", "ui.tab_display", left + 544);
            RectTransform Page(string name)
            {
                var go = new GameObject(name, typeof(RectTransform)); go.transform.SetParent(panel, false);
                var rect = (RectTransform)go.transform; Stretch(rect, 0f);
                return rect;
            }
            RectTransform Button(string name, Transform parent, string key, Vector2 at, Vector2 size)
            {
                RectTransform button = Panel(name, parent, new Vector2(0, 1), new Vector2(0, 1), at, size);
                Skin(button, "Card", 2.4f).raycastTarget = true;
                Text label = Centred(button, Lang.English(key), 13, true, Ink);
                label.resizeTextForBestFit = true; label.resizeTextMinSize = 9; label.resizeTextMaxSize = 13;
                return button;
            }

            RectTransform controls = Page("Controls page");
            Control[][] columns =
            {
                new[]{ Control.Forward, Control.Back, Control.Left, Control.Right, Control.Run, Control.Jump, Control.Home, Control.Remove, Control.Quests },
                new[]{ Control.Use, Control.Tool, Control.Drop, Control.EmptyHands, Control.Rows, Control.Pattern, Control.Bag, Control.Wardrobe, Control.Map },
            };
            string[] headings = { "ui.getting_about", "ui.hands_and_bag" };
            var rows = new List<Control>(); var keys = new List<RectTransform>(); var labels = new List<Text>();
            for (int c = 0; c < columns.Length; c++)
            {
                float x = left + c * 352f;
                Label("Heading", controls, Lang.English(headings[c]), new Vector2(x, -120), new Vector2(300, 16), 11, FontStyle.Bold).color = InkMuted;
                for (int r = 0; r < columns[c].Length; r++)
                {
                    Control control = columns[c][r];
                    float y = -142 - r * 34f;
                    Text title = Label(control + " title", controls, Lang.English("control." + control), new Vector2(x, y - 6), new Vector2(190, 20), 13, FontStyle.Normal);
                    title.color = Ink; title.resizeTextForBestFit = true; title.resizeTextMinSize = 9; title.resizeTextMaxSize = 13;
                    RectTransform key = Panel("Key " + control, controls, new Vector2(0, 1), new Vector2(0, 1), new Vector2(x + 192, y), new Vector2(128, 30));
                    Skin(key, "Key", 2f).raycastTarget = true;
                    Text label = Centred(key, VillageKeys.Readable(VillageKeys.Default(control)), 13, true, Ink);
                    label.rectTransform.offsetMin = new Vector2(4, 4);
                    rows.Add(control); keys.Add(key); labels.Add(label);
                }
            }
            Text note = Label("Note", controls, "", new Vector2(left, -470), new Vector2(470, 36), 12, FontStyle.Normal);
            note.color = InkMuted; note.horizontalOverflow = HorizontalWrapMode.Wrap;
            RectTransform reset = Button("Reset keys", controls, "ui.reset_keys", new Vector2(width - left - 170, -462), new Vector2(170, 38));

            RectTransform sound = Page("Sound page");
            string[] titles = { "ui.master", "ui.effects", "ui.ambience" };
            var tracks = new RectTransform[3]; var fills = new RectTransform[3]; var knobs = new RectTransform[3]; var values = new Text[3];
            for (int i = 0; i < 3; i++)
            {
                float y = -150 - i * 64f;
                Label(SettingsWindow.VolumeNames[i] + " title", sound, Lang.English(titles[i]), new Vector2(left, y - 2), new Vector2(200, 22), 14, FontStyle.Bold).color = Ink;
                RectTransform track = Panel(SettingsWindow.VolumeNames[i] + " track", sound, new Vector2(0, 1), new Vector2(0, 1), new Vector2(left + 210, y - 4), new Vector2(380, 18));
                Skin(track, "Slider track", 1.6f).raycastTarget = true;
                var fillGo = new GameObject("Fill", typeof(RectTransform), typeof(Image)); fillGo.transform.SetParent(track, false);
                var fill = (RectTransform)fillGo.transform; fill.anchorMin = Vector2.zero; fill.anchorMax = new Vector2(.8f, 1f); fill.offsetMin = fill.offsetMax = Vector2.zero;
                Skin(fill, "Slider fill", 1.6f).raycastTarget = false;
                Image knob = Picture("Knob", track, new Vector2(.8f, .5f), Vector2.zero, new Vector2(30, 30)); knob.sprite = Ui("Slider knob");
                Text value = Label(SettingsWindow.VolumeNames[i] + " value", sound, "", new Vector2(left + 610, y - 2), new Vector2(70, 22), 14, FontStyle.Bold);
                value.color = InkMuted; value.alignment = TextAnchor.UpperRight;
                tracks[i] = track; fills[i] = fill; knobs[i] = knob.rectTransform; values[i] = value;
            }
            Label("Sound note", sound, Lang.English("ui.sound_note"), new Vector2(left, -470), new Vector2(560, 20), 12, FontStyle.Normal).color = InkMuted;
            sound.gameObject.SetActive(false);

            // Each language is written in itself, in its own face, whatever language the game is in.
            RectTransform language = Page("Language page");
            Label("Heading", language, Lang.English("ui.choose_language"), new Vector2(left, -120), new Vector2(560, 16), 11, FontStyle.Bold).color = InkMuted;
            var cards = new RectTransform[Lang.Codes.Length];
            Font[] faces = LanguageFaces(false);
            for (int i = 0; i < cards.Length; i++)
            {
                RectTransform card = Panel("Language " + Lang.Codes[i], language, new Vector2(0, 1), new Vector2(0, 1), new Vector2(left + i % 4 * 172f, -146 - i / 4 * 70f), new Vector2(160, 58));
                Skin(card, "Card", 2.4f).raycastTarget = true;
                Text name = Centred(card, Lang.Names[i], 17, true, Ink);
                if (faces != null && i < faces.Length && faces[i]) name.font = faces[i];
                name.gameObject.AddComponent<KeepFont>();
                cards[i] = card;
            }
            Text languageNote = Label("Language note", language, Lang.English("ui.language_note"), new Vector2(left, -310), new Vector2(620, 40), 12, FontStyle.Normal);
            languageNote.color = InkMuted; languageNote.horizontalOverflow = HorizontalWrapMode.Wrap;
            language.gameObject.SetActive(false);

            RectTransform saves = Page("Saves page");
            string[] slotKeys = { "ui.slot_auto", "ui.slot_1", "ui.slot_2", "ui.slot_3" };
            var saveButtons = new RectTransform[SaveGame.Slots]; var loadButtons = new RectTransform[SaveGame.Slots]; var summaries = new Text[SaveGame.Slots];
            for (int i = 0; i < SaveGame.Slots; i++)
            {
                float y = -118 - i * 66f;
                RectTransform row = Panel("Slot " + i, saves, new Vector2(0, 1), new Vector2(0, 1), new Vector2(left, y), new Vector2(width - left * 2f, 58));
                Skin(row, "Card", 2.2f);
                Text title = Label("Title", row, Lang.English(slotKeys[i]), new Vector2(16, -9), new Vector2(360, 18), 13, FontStyle.Bold); title.color = Ink;
                Text summary = Label("Summary", row, "", new Vector2(16, -31), new Vector2(400, 18), 12, FontStyle.Normal); summary.color = InkMuted;
                if (i != SaveGame.AutoSlot) saveButtons[i] = Button("Save " + i, row, "ui.save", new Vector2(width - left * 2f - 232, -10), new Vector2(104, 38));
                loadButtons[i] = Button("Load " + i, row, "ui.load", new Vector2(width - left * 2f - 118, -10), new Vector2(104, 38));
                summaries[i] = summary;
            }
            Text savesNote = Label("Saves note", saves, "", new Vector2(left, -390), new Vector2(460, 20), 12, FontStyle.Normal); savesNote.color = Ink;
            Label("Saves hint", saves, Lang.English("ui.saves_note"), new Vector2(left, -470), new Vector2(460, 36), 12, FontStyle.Normal).color = InkMuted;
            RectTransform newGame = Button("New game", saves, "ui.new_game", new Vector2(width - left - 170, -462), new Vector2(170, 38));
            saves.gameObject.SetActive(false);

            // The screen: which bottom corner the minimap sits in.
            RectTransform display = Page("Display page");
            Label("Minimap heading", display, Lang.English("ui.minimap_side"), new Vector2(left, -120), new Vector2(560, 16), 11, FontStyle.Bold).color = InkMuted;
            RectTransform minimapLeft = Button("Minimap left", display, "ui.side_left", new Vector2(left, -142), new Vector2(170, 44));
            RectTransform minimapRight = Button("Minimap right", display, "ui.side_right", new Vector2(left + 182, -142), new Vector2(170, 44));
            Label("Display note", display, Lang.English("ui.minimap_note"), new Vector2(left, -200), new Vector2(620, 36), 12, FontStyle.Normal).color = InkMuted;
            // How big the interface is drawn, for small and large screens alike (HudLayout).
            Label("Size heading", display, Lang.English("ui.interface_size"), new Vector2(left, -254), new Vector2(560, 16), 11, FontStyle.Bold).color = InkMuted;
            var sizes = new RectTransform[HudLayout.Sizes.Length];
            for (int i = 0; i < sizes.Length; i++)
            {
                sizes[i] = Panel("Interface size " + i, display, new Vector2(0, 1), new Vector2(0, 1), new Vector2(left + i * 112f, -276), new Vector2(100, 40));
                Skin(sizes[i], "Card", 2.4f).raycastTarget = true;
                Text percent = Centred(sizes[i], Mathf.RoundToInt(HudLayout.Sizes[i] * 100f) + "%", 14, true, Ink);
                percent.gameObject.AddComponent<KeepFont>();
            }
            Label("Size note", display, Lang.English("ui.interface_size_note"), new Vector2(left, -328), new Vector2(620, 36), 12, FontStyle.Normal).color = InkMuted;
            display.gameObject.SetActive(false);

            window.panel = panel; window.player = player; window.button = hud.transform.Find("Settings button") as RectTransform;
            window.controlsTab = controlsTab; window.soundTab = soundTab; window.controlsPage = controls; window.soundPage = sound;
            window.languageTab = languageTab; window.savesTab = savesTab; window.languagePage = language; window.savesPage = saves;
            window.displayTab = displayTab; window.displayPage = display; window.minimapLeft = minimapLeft; window.minimapRight = minimapRight;
            window.interfaceSizes = sizes;
            window.rows = rows.ToArray(); window.keys = keys.ToArray(); window.keyLabels = labels.ToArray(); window.resetButton = reset; window.note = note;
            window.tracks = tracks; window.fills = fills; window.knobs = knobs; window.values = values;
            window.languages = cards;
            window.saveButtons = saveButtons; window.loadButtons = loadButtons; window.slotSummaries = summaries; window.newGameButton = newGame; window.savesNote = savesNote;
            window.keySprite = Ui("Key"); window.keyWaiting = Ui("Key waiting"); window.tabSprite = Ui("Card"); window.tabActive = Ui("Card worn");
            panel.gameObject.SetActive(false);
            EditorUtility.SetDirty(window);
        }

        // ---- How to play: every key as it is set now, grouped by what it is for, and a few tips.
        static void BuildInfoWindow(VillageHud hud, VillagePlayer player)
        {
            if (!hud || !player) return;
            Replace(hud, "Info panel");
            var window = hud.GetComponent<InfoWindow>();
            if (!window) window = hud.gameObject.AddComponent<InfoWindow>();
            const float width = 760f, height = 520f, left = 40f, second = 404f;
            RectTransform panel = Panel("Info panel", hud.transform, new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(0, 16), new Vector2(width, height));
            Skin(panel, "Panel", 1.5f).raycastTarget = true;
            Ribbon(panel, Lang.English("ui.how_to_play"), out _);
            Label("Close hint", panel, Lang.English("ui.info_close"), new Vector2(left, -40), new Vector2(420, 18), 12, FontStyle.Normal).color = InkMuted;
            var specs = new List<string>(); var labels = new List<Text>();
            float Section(string title, float x, float y, (string keys, string what)[] rows)
            {
                Label(title, panel, Lang.English(title), new Vector2(x, y), new Vector2(300, 16), 11, FontStyle.Bold).color = InkMuted;
                y -= 24;
                foreach (var (keysSpec, what) in rows)
                {
                    // A key cap that grows to fit its label, then what the key does.
                    var cap = new GameObject("Key cap", typeof(RectTransform), typeof(Image), typeof(HorizontalLayoutGroup), typeof(ContentSizeFitter));
                    cap.transform.SetParent(panel, false);
                    var rect = (RectTransform)cap.transform; rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
                    rect.anchoredPosition = new Vector2(x, y); rect.sizeDelta = new Vector2(44, 32);
                    Image image = cap.GetComponent<Image>(); image.sprite = Ui("Key"); image.type = Image.Type.Sliced; image.pixelsPerUnitMultiplier = 2f; image.raycastTarget = false;
                    var layout = cap.GetComponent<HorizontalLayoutGroup>(); layout.padding = new RectOffset(12, 12, 5, 9);
                    layout.childControlWidth = layout.childControlHeight = true; layout.childForceExpandWidth = layout.childForceExpandHeight = false;
                    var fitter = cap.GetComponent<ContentSizeFitter>(); fitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
                    Text key = Label("Key", cap.transform, InfoWindow.Keys(keysSpec), Vector2.zero, new Vector2(20, 18), 13, FontStyle.Bold);
                    key.color = Ink; key.alignment = TextAnchor.MiddleCenter;
                    Text doing = Label("What", panel, Lang.English(what), new Vector2(x + 118, y - 7), new Vector2(236, 20), 13, FontStyle.Normal);
                    doing.color = Ink; doing.resizeTextForBestFit = true; doing.resizeTextMinSize = 9; doing.resizeTextMaxSize = 13;
                    specs.Add(keysSpec); labels.Add(key);
                    y -= 38;
                }
                return y - 14;
            }
            float y1 = Section("ui.getting_about", left, -74, new[]
            {
                ("Forward,Left,Back,Right", "ui.info_walk"), ("Run", "ui.info_run"),
                ("Jump", "ui.info_jump"), ("Home", "ui.info_home"),
            });
            Section("ui.bag_and_wardrobe", left, y1, new[]
            {
                ("Bag", "ui.info_bag"), ("Wardrobe", "ui.info_wardrobe"), ("Map", "ui.info_map"), ("Quests", "ui.info_quests"), ("=Esc", "ui.info_close_window"),
            });
            float y2 = Section("ui.hands_and_tools", second, -74, new[]
            {
                ("=1 – 0", "ui.info_slots"), ("Tool", "ui.info_tool"),
                ("EmptyHands", "ui.info_empty"), ("Drop", "ui.info_drop"),
                ("Use", "ui.info_use"), ("Rows", "ui.info_rows"), ("Pattern", "ui.info_pattern"),
            });
            Label("Tips heading", panel, Lang.English("ui.good_to_know"), new Vector2(second, y2), new Vector2(300, 16), 11, FontStyle.Bold).color = InkMuted;
            Text tips = Label("Tips", panel, "", new Vector2(second, y2 - 22), new Vector2(width - second - left, 110), 12, FontStyle.Normal);
            tips.color = Ink; tips.horizontalOverflow = HorizontalWrapMode.Wrap; tips.lineSpacing = 1.1f;
            window.tipsText = Lang.English("info.tips");
            tips.text = VillageKeys.Say(window.tipsText);
            window.panel = panel; window.player = player; window.button = hud.transform.Find("Info button") as RectTransform;
            window.keySpecs = specs.ToArray(); window.keyLabels = labels.ToArray(); window.tips = tips;
            panel.gameObject.SetActive(false);
            EditorUtility.SetDirty(window);
        }

        // ---- Hidden models of everything that can be dropped, copied by GroundItems when it is.
        static void BuildGroundItems()
        {
            Transform stale = parent.Find("Ground items");
            if (stale) Object.DestroyImmediate(stale.gameObject);
            Transform root = Group("Ground items");
            var items = root.gameObject.AddComponent<GroundItems>();
            GameObject Template(string name, Quaternion lie)
            {
                var go = new GameObject("Dropped " + name.ToLowerInvariant() + " template"); go.transform.SetParent(root, false);
                Transform model = Node("Model", Vector3.zero, go.transform);
                Transform shape = Node("Shape", Vector3.zero, model); shape.localRotation = lie;
                var made = new List<Mesh>();
                BuildIconModel(name, shape, made);
                int n = 0;
                foreach (MeshFilter filter in shape.GetComponentsInChildren<MeshFilter>())
                {
                    filter.sharedMesh = SaveMesh("Ground " + name.ToLowerInvariant() + " " + n++, filter.sharedMesh);
                    filter.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                }
                // Rest it on the ground, centred on the spot it was dropped.
                Vector3 min = Vector3.one * float.MaxValue, max = -min;
                foreach (MeshFilter filter in shape.GetComponentsInChildren<MeshFilter>())
                    foreach (Vector3 vertex in filter.sharedMesh.vertices)
                    {
                        Vector3 p = go.transform.InverseTransformPoint(filter.transform.TransformPoint(vertex));
                        min = Vector3.Min(min, p); max = Vector3.Max(max, p);
                    }
                shape.localPosition = new Vector3(-(min.x + max.x) * .5f, -min.y, -(min.z + max.z) * .5f);
                var reach = go.AddComponent<SphereCollider>(); reach.isTrigger = true; reach.radius = .55f; reach.center = Vector3.up * .3f;
                go.AddComponent<GroundItem>().model = model;
                go.SetActive(false);
                return go;
            }
            // Tools lie on their side with the blade flat or on its edge; produce and the pouch sit upright.
            items.hoe = Template("Hoe", Quaternion.Euler(0, 0, 90));
            items.axe = Template("Axe", Quaternion.Euler(90, 0, 0));
            items.seeds = Template("Seeds", Quaternion.identity);
            items.turnip = Template("Turnip", Quaternion.Euler(0, 0, 70));
            items.cabbage = Template("Cabbage", Quaternion.identity);
            items.beet = Template("Beet", Quaternion.Euler(0, 0, 70));
            items.wood = Template("Wood", Quaternion.identity);
            items.sack = Template("Item", Quaternion.identity);
            items.sickle = Template("Sickle", Quaternion.Euler(0, 0, 90));
            items.fibre = Template("Fibre", Quaternion.Euler(0, 0, 80));
            items.can = Template("WateringCan", Quaternion.identity);
            items.growthFertiliser = Template("FertiliserGrowth", Quaternion.identity);
            items.qualityFertiliser = Template("FertiliserQuality", Quaternion.identity);
            items.hammer = Template("Hammer", Quaternion.Euler(0, 0, 90));
            items.rod = Template("FishingRod", Quaternion.Euler(0, 0, 90));
            items.stone = Template("Stone", Quaternion.identity);
            items.pickaxe = Template("Pickaxe", Quaternion.Euler(0, 0, 90));
            items.shovel = Template("Shovel", Quaternion.Euler(0, 0, 90));
            items.bugNet = Template("BugNet", Quaternion.Euler(0, 0, 90));
            items.lantern = Template("Lantern", Quaternion.identity);
            // Any crop from the catalogue: its own model is put in when it is dropped.
            var produce = new GameObject("Dropped produce template"); produce.transform.SetParent(root, false);
            Transform model = Node("Model", Vector3.zero, produce.transform);
            Transform shape = Node("Shape", Vector3.zero, model);
            MeshObject("Produce", null, Vector3.zero, Vector3.one, CraftMat, shape);
            var near = produce.AddComponent<SphereCollider>(); near.isTrigger = true; near.radius = .55f; near.center = Vector3.up * .3f;
            produce.AddComponent<GroundItem>().model = model;
            produce.SetActive(false);
            items.produce = produce;
            items.crops = AssetDatabase.LoadAssetAtPath<CropCatalog>(CatalogPath);
        }
    }
}
