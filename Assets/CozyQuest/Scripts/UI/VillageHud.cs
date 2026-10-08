using UnityEngine;
using UnityEngine.UI;

namespace CozyQuest
{
    public sealed class VillageHud : MonoBehaviour
    {
        public static readonly Color SlotColor = new Color(.13f, .22f, .21f, .88f);
        public static readonly Color SlotSelected = new Color(.36f, .58f, .50f, .96f);
        public static readonly Color SlotTarget = new Color(.82f, .62f, .30f, .98f);
        public Transform player;
        public Text location;
        public Text interaction;
        [Tooltip("The tool's name over the hotbar, shown for a moment when a tool is taken in hand (PlayerToolbelt).")] public Text tools;
        [Tooltip("The date, in the wanderer's card under the place (and the time after it when there is no time label).")] public Text clock;
        [Tooltip("The time of day, on the right of the place's name in the wanderer's card.")] public Text time;
        [Tooltip("Under the clock: the good turns the wanderer has taken and how long each has left.")] public Text buffs;
        [Tooltip("The coins, beside a gold coin in the wanderer's card.")] public Text coins;
        [Tooltip("The three places the explore quest sends the wanderer to (Quests).")] public Transform[] landmarks;
        public RectTransform hotbar;
        public Sprite slotSprite, slotSelected;
        [Tooltip("Every item's picture, and the crop badge on a seed pouch.")] public ItemIcons icons;
        [Header("Tidy rows")]
        [Tooltip("The round button beside the hotbar, shown while the hoe is in hand.")] public RectTransform rowsButton;
        public Sprite rowsOn, rowsOff;
        public Text rowsKey;
        [Header("Farming pattern")]
        [Tooltip("Beside the rows switch: shows the current pattern; a click opens the picker.")] public RectTransform patternButton;
        public Image patternIcon;
        public Text patternKey, patternCount;
        [Tooltip("One per PlayerToolbelt.Patterns entry.")] public Sprite[] patternSprites = new Sprite[0];
        public RectTransform patternPicker;
        public RectTransform[] patternCards = new RectTransform[0];
        public Sprite cardSprite, cardChosen;
        public bool PickerOpen { get; private set; }
        static readonly string[] names = { "place.cottage", "place.garden", "place.mine" };
        bool[] visited;
        PlayerToolbelt belt;
        PlayerWallet wallet;
        WorldMap map;
        void Awake()
        {
            visited = new bool[landmarks.Length];
            if (icons) { Items.Crops = icons.crops; Items.Fish = icons.fish; Items.Creatures = icons.creatures; }
            wallet = player ? player.GetComponent<PlayerWallet>() : null;
        }
        /// <summary>The name of one of the three places, in the language being played.</summary>
        public static string PlaceName(int index) => Lang.T(names[Mathf.Clamp(index, 0, names.Length - 1)]);
        /// <summary>Which of the three places have been visited, for the save.</summary>
        public bool[] Visited => visited;
        public void Restore(bool[] seen) { if (visited == null || seen == null) return; for (int i = 0; i < visited.Length && i < seen.Length; i++) visited[i] = seen[i]; }
        public static string SeasonName(Season season) => Lang.T("season." + season.ToString().ToLowerInvariant());
        void ShowClock()
        {
            VillageClock time = VillageClock.Active;
            if (!clock || !time) return;
            // In the wanderer's card: the date under the place, and the time beside its name.
            string date = Lang.F("clock.date", SeasonName(time.Season), time.Day, time.Year);
            if (this.time) { Lang.Show(clock, date); if (this.time.text != time.Clock) this.time.text = time.Clock; }
            else Lang.Show(clock, date + "  ·  " + time.Clock);
            if (!buffs) return;
            string list = PlayerBuffs.Active ? PlayerBuffs.Active.Summary() : "";
            GameObject card = Card(buffs);
            if (card.activeSelf != list.Length > 0) card.SetActive(list.Length > 0);
            if (list.Length == 0) return;
            Lang.Show(buffs, list);
            if (card.transform is RectTransform rect) rect.sizeDelta = new Vector2(rect.sizeDelta.x, 18f + 17f * (list.Split('\n').Length));
        }
        void Update()
        {
            ShowHotbar();
            ShowRows();
            ShowPattern();
            ShowClock();
            ShowCoins();
            if (!player) return;
            // Where the wanderer is, and the places the explore quest wants seen.
            // Out in the wide lands: the hamlet, the abandoned house, the falls, the lake, or the kind of land.
            string land = EnvironmentRules.OnOwnGround(player.position.x, player.position.z) ? null : WideLands.PlaceKey(player.position);
            string nearby = Lang.T(InTown(player.position) ?? land ?? "place.green");
            for (int i = 0; i < landmarks.Length; i++)
                if (landmarks[i] && Vector3.Distance(player.position, landmarks[i].position) < 3.8f) { visited[i] = true; nearby = Lang.T(names[i]); }
            if (location) Lang.Show(location, nearby);
        }

        // In a town (a settlement area of the environment), the name of its nearest place on the map (the square, the inn,
        // the park...); null outside one.
        string InTown(Vector3 at)
        {
            if (!EnvironmentRules.InSettlement(at) || EnvironmentRules.OnOwnGround(at.x, at.z)) return null;
            if (!map) map = GetComponent<WorldMap>();
            if (!map) return null;
            string key = null; float best = float.MaxValue;
            for (int i = 0; i < map.places.Length && i < map.placeKeys.Length; i++)
            {
                Transform place = map.places[i];
                if (!place || !EnvironmentRules.InSettlement(place.position)) continue;
                float d = (place.position - at).sqrMagnitude;
                if (d < best) { best = d; key = map.placeKeys[i]; }
            }
            return key;
        }

        void ShowCoins()
        {
            if (!coins) return;
            if (!wallet && player) wallet = player.GetComponent<PlayerWallet>();
            string purse = wallet ? wallet.Coins.ToString("N0") : "0";
            if (coins.text != purse) coins.text = purse;
        }
        // The hotbar mirrors the ten quick slots. Graphic setters ignore unchanged values, so this is cheap.
        void ShowHotbar()
        {
            if (!hotbar) return;
            if (!belt && player) belt = player.GetComponent<PlayerToolbelt>();
            for (int i = 0; i < hotbar.childCount; i++)
            {
                Transform slot = hotbar.GetChild(i);
                ToolStack stack = belt ? belt.StackAt(i) : null;
                bool selected = belt && belt.SelectedSlot == i;
                Image frame = slot.GetComponent<Image>();
                if (slotSprite) { frame.sprite = selected ? slotSelected : slotSprite; frame.color = Color.white; }
                else frame.color = selected ? SlotSelected : SlotColor;
                // The slot in hand stands a little proud of the others.
                slot.localScale = Vector3.one * (selected ? 1.1f : 1f);
                if (icons) ItemIcons.Show(slot.Find("Icon"), icons.Tool(stack), icons.Badge(stack));
                Transform count = slot.Find("Count");
                if (count) count.GetComponent<Text>().text = stack != null && (stack.kind == ToolKind.Seeds || stack.kind == ToolKind.WateringCan) ? stack.amount.ToString() : "";
            }
        }
        // The tidy-rows switch sits beside the hotbar while the hoe is out: gold when on. A click flips it, like its key.
        void ShowRows()
        {
            if (!rowsButton) return;
            if (!belt && player) belt = player.GetComponent<PlayerToolbelt>();
            bool show = belt && belt.Farming;
            if (rowsButton.gameObject.activeSelf != show) rowsButton.gameObject.SetActive(show);
            if (!show) return;
            var face = rowsButton.GetComponent<Image>();
            if (face) face.sprite = belt.SnapRows ? rowsOn : rowsOff;
            if (rowsKey) rowsKey.text = VillageKeys.Label(Control.Rows);
            var mouse = UnityEngine.InputSystem.Mouse.current;
            if (mouse == null) return;
            Vector2 position = mouse.position.ReadValue();
            bool over = RectTransformUtility.RectangleContainsScreenPoint(rowsButton, position, null);
            rowsButton.localScale = Vector3.one * (over ? 1.08f : 1f);
            if (over && mouse.leftButton.wasReleasedThisFrame && !VillageWindows.AnyOpen) belt.ToggleRows();
        }
        // The pattern button shows how many plots the hoe or the seeds do at once; a click opens a picker of every
        // pattern, drawn as a little block of plots in front of a marker for the wanderer.
        void ShowPattern()
        {
            if (!patternButton) return;
            bool show = belt && belt.Farming && !VillageWindows.AnyOpen;
            if (patternButton.gameObject.activeSelf != show) patternButton.gameObject.SetActive(show);
            if (!show) { SetPickerOpen(false); return; }
            int index = belt.PatternIndex;
            if (patternIcon && index < patternSprites.Length) patternIcon.sprite = patternSprites[index];
            if (patternCount) patternCount.text = (belt.Pattern.x * belt.Pattern.y).ToString();
            if (patternKey) patternKey.text = VillageKeys.Label(Control.Pattern);
            for (int i = 0; i < patternCards.Length; i++)
            {
                var face = patternCards[i] ? patternCards[i].GetComponent<Image>() : null;
                if (face) face.sprite = i == index ? cardChosen : cardSprite;
            }
            var mouse = UnityEngine.InputSystem.Mouse.current;
            if (mouse == null) return;
            Vector2 position = mouse.position.ReadValue();
            bool over = RectTransformUtility.RectangleContainsScreenPoint(patternButton, position, null);
            patternButton.localScale = Vector3.one * (over ? 1.08f : 1f);
            if (!mouse.leftButton.wasReleasedThisFrame) return;
            if (over) { SetPickerOpen(!PickerOpen); return; }
            if (!PickerOpen) return;
            for (int i = 0; i < patternCards.Length; i++)
                if (patternCards[i] && RectTransformUtility.RectangleContainsScreenPoint(patternCards[i], position, null)) { ChoosePattern(i); return; }
            // A click anywhere else puts the picker away.
            SetPickerOpen(false);
        }
        public void SetPickerOpen(bool open)
        {
            PickerOpen = open;
            if (patternPicker && patternPicker.gameObject.activeSelf != open) patternPicker.gameObject.SetActive(open);
        }
        public void ChoosePattern(int index)
        {
            if (!belt && player) belt = player.GetComponent<PlayerToolbelt>();
            if (!belt) return;
            belt.SetPattern(index);
            belt.Say(PlayerToolbelt.PatternName(belt.Pattern));
            VillageSounds.Play(Sfx.BagRustle, .35f, 1.3f);
            SetPickerOpen(false);
        }
        public void SetInteraction(string prompt)
        {
            if (!interaction) return;
            bool show = !string.IsNullOrEmpty(prompt);
            Lang.Show(interaction, prompt);
            interaction.gameObject.SetActive(show);
            Card(interaction).SetActive(show);
        }
        GameObject Card(Text text) => text.transform.parent == transform ? text.gameObject : text.transform.parent.gameObject;
    }
}
