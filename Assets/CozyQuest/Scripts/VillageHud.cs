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
        public Text places;
        public Text location;
        public Text interaction;
        public Text satchel;
        public Text tools;
        [Tooltip("The date, in the wanderer's card under the place (and the time after it when there is no time label).")] public Text clock;
        [Tooltip("The time of day, on the right of the place's name in the wanderer's card.")] public Text time;
        [Tooltip("Under the clock: the good turns the wanderer has taken and how long each has left.")] public Text buffs;
        [Header("Economy")]
        [Tooltip("The player's coin purse and the current delivery order, shown in the right-hand card column.")] public Text coins, order;
        public PlayerBag bag;
        /// <summary>Kinds the satchel card lists before it says how many more there are.</summary>
        public const int SatchelLines = 5;
        public Transform[] landmarks;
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
        Wardrobe wardrobe;
        PlayerWallet wallet;
        MarketOrders market;
        void Awake()
        {
            visited = new bool[landmarks.Length];
            if (icons) { Items.Crops = icons.crops; Items.Fish = icons.fish; Items.Creatures = icons.creatures; }
            wardrobe = player ? player.GetComponent<Wardrobe>() : null;
            wallet = player ? player.GetComponent<PlayerWallet>() : null;
            market = FindAnyObjectByType<MarketOrders>();
        }
        // The card follows the bag as well as what is in it: a new bag changes its name and how much it holds.
        void OnEnable()
        {
            if (bag) bag.Changed += ShowSatchel;
            if (wardrobe) wardrobe.Changed += ShowSatchel;
            Lang.Changed += ShowSatchel;
            ShowSatchel();
        }
        void OnDisable()
        {
            if (bag) bag.Changed -= ShowSatchel;
            if (wardrobe) wardrobe.Changed -= ShowSatchel;
            Lang.Changed -= ShowSatchel;
        }
        void ShowSatchel()
        {
            if (!satchel) return;
            bool empty = !bag || bag.Total == 0;
            Card(satchel).SetActive(!empty);
            string title = wardrobe && wardrobe.Bag != null ? Lang.T("wear." + wardrobe.Bag.id, wardrobe.Bag.title) : Lang.T("wear.satchel");
            if (empty) { Lang.Show(satchel, Lang.F("hud.bag_empty", title)); return; }
            string text = "<b>" + title.ToUpper() + "</b>   <color=#8A6A4A>" + bag.Total + " / " + bag.capacity + "</color>";
            CropCatalog crops = icons ? icons.crops : null;
            // The newest few kinds, so the card never runs past the ones under it; the bag ({Bag}) has the rest.
            int shown = Mathf.Min(bag.Kinds.Count, SatchelLines), from = bag.Kinds.Count - shown;
            for (int i = from; i < bag.Kinds.Count; i++) text += "\n" + Items.Label(bag.Kinds[i], crops) + "  <color=#B5543C>×" + bag.Count(bag.Kinds[i]) + "</color>";
            if (from > 0) text += "\n<color=#8A6A4A>" + Lang.F("hud.bag_more", from) + "</color>";
            Lang.Show(satchel, text);
        }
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
            ShowEconomy();
            if (!player || !places || !location) return;
            string nearby = Lang.T("place.green");
            int count = 0;
            for (int i = 0; i < landmarks.Length; i++)
            {
                if (Vector3.Distance(player.position, landmarks[i].position) < 3.8f)
                {
                    visited[i] = true;
                    nearby = Lang.T(names[i]);
                }
                if (visited[i]) count++;
            }
            Lang.Show(location, nearby);
            string explored = count == landmarks.Length ? "<b>" + Lang.T("hud.welcome") + "</b>" : "<b>" + Lang.T("hud.explore") + "</b>   <color=#8A6A4A>" + count + " / 3</color>";
            for (int i = 0; i < landmarks.Length; i++)
                explored += visited[i] ? "\n<color=#5E9A4A>•</color>  " + Lang.T(names[i]) : "\n<color=#4A312077>•  " + Lang.T(names[i]) + "</color>";
            Lang.Show(places, explored);
        }

        void ShowEconomy()
        {
            if (!wallet && player) wallet = player.GetComponent<PlayerWallet>();
            if (!market) market = FindAnyObjectByType<MarketOrders>();
            if (coins)
            {
                bool show = wallet != null;
                Card(coins).SetActive(show);
                if (show) Lang.Show(coins, Lang.F("wallet.coins", wallet.Coins));
            }
            if (order)
            {
                bool show = market != null;
                Card(order).SetActive(show);
                if (show) Lang.Show(order, market.Summary);
            }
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
