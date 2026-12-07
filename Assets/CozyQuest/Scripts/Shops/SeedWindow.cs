using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace CozyQuest
{
    /// <summary>The seed stall: a tab for each kind of crop and one for supplies, and a card for each thing on it.
    /// A card shows which seasons the crop grows well in (four dots, lit for its seasons). Clicking a card buys a
    /// handful of seeds, bait, or fertiliser with coins earned from market orders. Clicks are read from the mouse
    /// directly, like the other windows.</summary>
    public sealed class SeedWindow : MonoBehaviour, IVillageWindow
    {
        public const int Handful = 5;
        public RectTransform panel;
        public VillagePlayer player;
        public CropCatalog catalog;
        public ItemIcons icons;
        public RectTransform[] tabs = new RectTransform[0];
        public RectTransform[] cards = new RectTransform[0];
        public RectTransform closeButton;
        public Text detail;
        public Sprite tabSprite, tabActive, cardSprite, cardHover;
        /// <summary>The tabs: the eight kinds of crop, then supplies.</summary>
        public static readonly string[] GroupKeys = { "group.roots", "group.leafy", "group.brassicas", "group.fruiting", "group.gourds", "group.legumes", "group.grains", "group.herbs", "group.supplies" };
        public const int Supplies = 8;
        /// <summary>Spring green, summer gold, autumn orange, winter blue; dimmed for a season the crop does not like.</summary>
        public static readonly Color[] SeasonColors = { new Color(.45f, .72f, .35f), new Color(.95f, .76f, .25f), new Color(.86f, .45f, .2f), new Color(.45f, .62f, .86f) };
        public bool IsOpen { get; private set; }
        public int Tab { get; private set; }
        public CropGroup Group => (CropGroup)Mathf.Min(Tab, (int)CropGroup.Herbs);
        InputAction close;
        PlayerToolbelt belt;
        CropType[] shown = new CropType[0];
        static readonly FertiliserMix[] Mixes = { FertiliserMix.Growth, FertiliserMix.Quality };
        /// <summary>The baits the stall keeps, after the fertilisers: the others are dug, caught or crafted.</summary>
        public static readonly string[] Baits = { "worm", "cricket" };
        static int SupplyCount => Mixes.Length + Baits.Length;
        string note;
        float noteUntil;

        void Awake()
        {
            close = new InputAction("Close seed stall", InputActionType.Button, "<Keyboard>/escape");
            close.performed += _ => { if (!VillageKeys.Listening) SetOpen(false); };
            VillageWindows.Register(this);
            if (panel) panel.gameObject.SetActive(false);
        }
        void OnEnable() { close?.Enable(); Lang.Changed += Refresh; }
        void OnDisable() { close?.Disable(); Lang.Changed -= Refresh; }
        void OnDestroy() { close?.Dispose(); VillageWindows.Unregister(this); }
        void Refresh() { if (IsOpen) ShowTab(Tab); }

        public void SetOpen(bool open)
        {
            if (open) VillageWindows.Opening(this);
            if (open != IsOpen) VillageSounds.Play(Sfx.BagOpen, .5f, 1.1f);
            bool wasOpen = IsOpen;
            IsOpen = open;
            if (panel) panel.gameObject.SetActive(open);
            if (open || wasOpen) player?.SetInputLocked(open);
            Cursor.visible = open; Cursor.lockState = CursorLockMode.None;
            note = null;
            if (open) ShowTab(Tab);
        }
        public void ShowGroup(CropGroup group) => ShowTab((int)group);
        public void ShowTab(int tab)
        {
            Tab = Mathf.Clamp(tab, 0, Supplies);
            shown = Tab == Supplies || !catalog ? new CropType[0] : catalog.Group((CropGroup)Tab).ToArray();
            int count = Tab == Supplies ? SupplyCount : shown.Length;
            for (int i = 0; i < tabs.Length; i++)
            {
                if (!tabs[i]) continue;
                var image = tabs[i].GetComponent<Image>();
                if (image) image.sprite = i == Tab ? tabActive : tabSprite;
            }
            for (int i = 0; i < cards.Length; i++)
            {
                RectTransform card = cards[i];
                if (!card) continue;
                card.gameObject.SetActive(i < count);
                if (i >= count) continue;
                var icon = card.Find("Icon")?.GetComponent<Image>();
                var title = card.Find("Title")?.GetComponent<Text>();
                if (Tab == Supplies && i >= Mixes.Length)
                {
                    string bait = Items.Bait(Baits[i - Mixes.Length]);
                    if (icon) icon.sprite = icons ? icons.Material(bait) : null;
                    Lang.Show(title, Items.Name(bait, null));
                    ShowSeasons(card, Seasons.All, false);
                }
                else if (Tab == Supplies)
                {
                    if (icon) icon.sprite = icons ? icons.For("Fertiliser" + Mixes[i]) : null;
                    Lang.Show(title, Items.MixName(Mixes[i]));
                    ShowSeasons(card, Seasons.All, false);
                }
                else
                {
                    CropType crop = shown[i];
                    if (icon) icon.sprite = crop.icon;
                    Lang.Show(title, Items.CropName(crop.id, catalog));
                    ShowSeasons(card, crop.seasons, true);
                }
                ShowCount(card, i);
            }
            ShowDetail(-1);
        }
        static void ShowSeasons(RectTransform card, Seasons seasons, bool visible)
        {
            for (int s = 0; s < 4; s++)
            {
                var dot = card.Find("Season " + s)?.GetComponent<Image>();
                if (!dot) continue;
                dot.gameObject.SetActive(visible);
                bool grows = (seasons & VillageClock.Flag((Season)s)) != 0;
                Color c = SeasonColors[s];
                dot.color = grows ? c : new Color(c.r, c.g, c.b, .18f);
            }
        }
        void ShowCount(RectTransform card, int index)
        {
            var carried = card.Find("Carried")?.GetComponent<Text>();
            if (!carried || !Belt) return;
            int count = Tab != Supplies ? Belt.CountSeeds(shown[index].id) : index < Mixes.Length ? Belt.CountFertiliser(Mixes[index])
                : player.Bag ? player.Bag.Count(Items.Bait(Baits[index - Mixes.Length])) : 0;
            int price = Tab != Supplies ? SeedPrice(shown[index]) : index < Mixes.Length ? FertiliserPrice(Mixes[index]) : BaitPrice(Baits[index - Mixes.Length]);
            carried.text = (count > 0 ? "×" + count + "  " : "") + Lang.F("wallet.price", price);
        }
        PlayerToolbelt Belt => belt ? belt : belt = player ? player.GetComponent<PlayerToolbelt>() : null;
        PlayerWallet Wallet => player ? player.GetComponent<PlayerWallet>() : null;
        int SeedPrice(CropType crop) => Mathf.Clamp(3 + Mathf.CeilToInt((crop != null ? crop.growDays : 2f) * 1.5f), 5, 12);
        int FertiliserPrice(FertiliserMix mix) => mix == FertiliserMix.Quality ? 14 : 10;
        int BaitPrice(string id) => id == "cricket" ? 4 : 3;

        /// <summary>Buys a handful of this crop's seeds. A failed inventory insertion refunds the coins immediately.</summary>
        public bool Take(CropType crop)
        {
            if (crop == null || !Belt) return false;
            int price = DevMode.Cost(SeedPrice(crop));
            if (!Wallet || !Wallet.Spend(price)) { Taken(false, Lang.F("wallet.not_enough", price)); return false; }
            bool taken = Belt.GiveSeeds(crop.id, Handful);
            if (!taken) Wallet.Earn(price);
            Taken(taken, taken ? Lang.F("stall.took_seeds_paid", Handful, Items.CropName(crop.id, catalog), Belt.CountSeeds(crop.id), price) : null);
            return taken;
        }
        /// <summary>Buys a bag of fertiliser: five handfuls.</summary>
        public bool TakeFertiliser(FertiliserMix mix)
        {
            if (!Belt) return false;
            int price = DevMode.Cost(FertiliserPrice(mix));
            if (!Wallet || !Wallet.Spend(price)) { Taken(false, Lang.F("wallet.not_enough", price)); return false; }
            bool taken = Belt.GiveFertiliser(mix, Handful);
            if (!taken) Wallet.Earn(price);
            Taken(taken, taken ? Lang.F("stall.took_fertiliser_paid", Handful, Items.MixName(mix), Belt.CountFertiliser(mix), price) : null);
            return taken;
        }
        /// <summary>Buys a tub of bait into the bag.</summary>
        public bool TakeBait(string id)
        {
            if (!player || !player.Bag) return false;
            int price = DevMode.Cost(BaitPrice(id));
            if (!Wallet || !Wallet.Spend(price)) { Taken(false, Lang.F("wallet.not_enough", price)); return false; }
            string key = Items.Bait(id);
            int kept = player.Bag.Add(key, Handful);
            if (kept == 0) Wallet.Earn(price);
            note = kept > 0 ? Lang.F("stall.took_bait_paid", kept, Items.Name(key, null), player.Bag.Count(key), price) : Lang.T("bag.full");
            Taken(kept > 0, note);
            return kept > 0;
        }
        void Taken(bool taken, string message)
        {
            note = taken ? message : message ?? Lang.T("stall.no_slot");
            noteUntil = Time.unscaledTime + 3f;
            VillageSounds.Play(taken ? Sfx.Coins : Sfx.Bump, taken ? .7f : .3f);
            int count = Tab == Supplies ? SupplyCount : shown.Length;
            for (int i = 0; i < cards.Length && i < count; i++) if (cards[i]) ShowCount(cards[i], i);
        }
        void ShowDetail(int index)
        {
            if (!detail) return;
            if (note != null && Time.unscaledTime < noteUntil) { Lang.Show(detail, note); return; }
            if (index < 0) { Lang.Show(detail, Lang.F(Tab == Supplies ? "stall.hint_supplies" : "stall.hint", Handful)); return; }
            if (Tab == Supplies && index >= Mixes.Length) { Lang.Show(detail, Lang.T("stall." + Baits[index - Mixes.Length] + "_detail")); return; }
            if (Tab == Supplies) { Lang.Show(detail, Lang.T(Mixes[index] == FertiliserMix.Quality ? "stall.quality_detail" : "stall.growth_detail")); return; }
            CropType crop = shown[index];
            string seasons = "";
            for (int s = 0; s < 4; s++)
                if ((crop.seasons & VillageClock.Flag((Season)s)) != 0) seasons += (seasons.Length > 0 ? ", " : "") + VillageHud.SeasonName((Season)s);
            Lang.Show(detail, Lang.F("stall.crop_detail", Items.CropName(crop.id, catalog), crop.growDays.ToString("0.#"), crop.harvest, seasons));
        }
        void Update()
        {
            if (!IsOpen) return;
            Mouse mouse = Mouse.current;
            if (mouse == null) return;
            Vector2 at = mouse.position.ReadValue();
            bool click = mouse.leftButton.wasPressedThisFrame;
            bool Over(RectTransform rect) => rect && rect.gameObject.activeInHierarchy && RectTransformUtility.RectangleContainsScreenPoint(rect, at, null);
            if (click && Over(closeButton)) { SetOpen(false); return; }
            for (int i = 0; i < tabs.Length; i++)
                if (click && Over(tabs[i]) && i != Tab) { ShowTab(i); VillageSounds.Play(Sfx.Click, .45f); return; }
            int hovered = -1, count = Tab == Supplies ? SupplyCount : shown.Length;
            for (int i = 0; i < cards.Length && i < count; i++)
            {
                bool over = Over(cards[i]);
                var image = cards[i] ? cards[i].GetComponent<Image>() : null;
                if (image) image.sprite = over ? cardHover : cardSprite;
                if (!over) continue;
                hovered = i;
                if (click) { if (Tab != Supplies) Take(shown[i]); else if (i < Mixes.Length) TakeFertiliser(Mixes[i]); else TakeBait(Baits[i - Mixes.Length]); }
            }
            ShowDetail(hovered);
        }
    }
}
