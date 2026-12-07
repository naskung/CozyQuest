using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace CozyQuest
{
    /// <summary>A market shop's window (Shops, VillageShop): what it sells on one tab and what of the wanderer's it would buy
    /// on the other, a card for each with its picture, name and price, a page at a time. Clicking a card buys one (with Shift,
    /// five) or sells one (with Shift, all of them). The coins carried are shown, and what each thing is when it is hovered.
    /// Clicks are read from the mouse directly, like the other windows.</summary>
    public sealed class ShopWindow : MonoBehaviour, IVillageWindow
    {
        public RectTransform panel;
        public VillagePlayer player;
        public ItemIcons icons;
        public Text title, coins, detail, pageLabel;
        public RectTransform[] tabs = new RectTransform[0];
        public RectTransform[] cards = new RectTransform[0];
        public RectTransform closeButton, previous, next;
        public Sprite tabSprite, tabActive, cardSprite, cardHover;
        public bool IsOpen { get; private set; }
        public ShopType Shop { get; private set; }
        /// <summary>0: buying from the shop; 1: selling to it.</summary>
        public int Tab { get; private set; }
        public int Page { get; private set; }
        InputAction close;
        readonly List<string> keys = new List<string>();
        readonly List<int> prices = new List<int>();
        string note; float noteUntil;

        void Awake()
        {
            close = new InputAction("Close shop", InputActionType.Button, "<Keyboard>/escape");
            close.performed += _ => { if (!VillageKeys.Listening) SetOpen(false); };
            VillageWindows.Register(this);
            if (panel) panel.gameObject.SetActive(false);
        }
        void OnEnable() { close?.Enable(); Lang.Changed += Refresh; }
        void OnDisable() { close?.Disable(); Lang.Changed -= Refresh; }
        void OnDestroy() { close?.Dispose(); VillageWindows.Unregister(this); }
        void Refresh() { if (IsOpen) Show(); }
        PlayerWallet Wallet => player ? player.GetComponent<PlayerWallet>() : null;

        public void Open(ShopType shop)
        {
            Shop = shop; Tab = 0; Page = 0;
            SetOpen(true);
        }
        public void SetOpen(bool open)
        {
            if (open && Shop == null) return;
            if (open) VillageWindows.Opening(this);
            if (open != IsOpen) VillageSounds.Play(Sfx.BagOpen, .5f, 1.1f);
            bool was = IsOpen;
            IsOpen = open;
            if (panel) panel.gameObject.SetActive(open);
            if (open || was) player?.SetInputLocked(open);
            Cursor.visible = open; Cursor.lockState = CursorLockMode.None;
            note = null;
            if (open) Show();
        }
        public void ShowTab(int tab) { Tab = Mathf.Clamp(tab, 0, 1); Page = 0; Show(); }

        /// <summary>The page of cards: the shop's goods, or what in the bag it buys.</summary>
        void Show()
        {
            if (Shop == null) return;
            keys.Clear(); prices.Clear();
            if (Tab == 0) foreach (ShopLine line in Shop.sells) { keys.Add(line.key); prices.Add(line.price); }
            else if (player && player.Bag)
                foreach (string key in player.Bag.Kinds) { int offer = Shops.Offer(Shop, key); if (offer > 0) { keys.Add(key); prices.Add(offer); } }
            int per = cards.Length, pages = Mathf.Max(1, Mathf.CeilToInt(keys.Count / (float)Mathf.Max(1, per)));
            Page = Mathf.Clamp(Page, 0, pages - 1);
            if (title) Lang.Show(title, Shop.Name);
            if (coins) Lang.Show(coins, Lang.F("wallet.coins", Wallet ? Wallet.Coins : 0));
            if (pageLabel) pageLabel.text = pages > 1 ? (Page + 1) + " / " + pages : "";
            if (previous) previous.gameObject.SetActive(Page > 0);
            if (next) next.gameObject.SetActive(Page < pages - 1);
            for (int i = 0; i < tabs.Length; i++) { var image = tabs[i] ? tabs[i].GetComponent<Image>() : null; if (image) image.sprite = i == Tab ? tabActive : tabSprite; }
            for (int i = 0; i < cards.Length; i++)
            {
                RectTransform card = cards[i];
                if (!card) continue;
                int at = Page * per + i;
                card.gameObject.SetActive(at < keys.Count);
                if (at >= keys.Count) continue;
                string key = keys[at];
                var icon = card.Find("Icon")?.GetComponent<Image>();
                if (icon) { icon.sprite = Picture(key); icon.enabled = icon.sprite; }
                Lang.Show(card.Find("Title")?.GetComponent<Text>(), Shops.Name(key));
                var price = card.Find("Price")?.GetComponent<Text>();
                if (price) Lang.Show(price, Lang.F("wallet.price", prices[at]));
                var carried = card.Find("Carried")?.GetComponent<Text>();
                if (carried) { int have = Have(key); carried.text = have > 0 ? "×" + have : ""; }
            }
            ShowDetail(-1);
        }
        Sprite Picture(string key) => !icons ? null : Weapons.Is(key, out _) ? icons.For(key) : Shops.IsTool(key, out ToolKind tool) ? icons.For(tool.ToString()) : icons.Material(key);
        int Have(string key)
        {
            bool isWeapon = Weapons.Is(key, out string weapon), isTool = Shops.IsTool(key, out ToolKind tool);
            if (isWeapon || isTool)
            {
                var belt = player ? player.GetComponent<PlayerToolbelt>() : null;
                bool Same(ToolStack s) => s != null && (isWeapon ? s.kind == ToolKind.Weapon && s.crop == weapon : s.kind == tool);
                int n = 0;
                if (belt) { foreach (ToolStack s in belt.items) if (Same(s)) n++; foreach (ToolStack s in belt.backpackItems) if (Same(s)) n++; }
                return n;
            }
            return player && player.Bag ? player.Bag.Count(key) : 0;
        }
        void Act(int index, bool many)
        {
            int at = Page * cards.Length + index;
            if (at >= keys.Count) return;
            string key = keys[at];
            if (Tab == 0)
            {
                ShopLine line = System.Array.Find(Shop.sells, l => l.key == key);
                int bought = Shops.Buy(player, line, many && !Weapons.Is(key, out _) && !Shops.IsTool(key, out _) ? 5 : 1, out string why);
                Said(bought > 0, bought > 0 ? Lang.F("shop.bought", bought, Shops.Name(key), bought * DevMode.Cost(line.price)) : why);
            }
            else
            {
                int paid = Shops.Sell(player, Shop, key, many ? 999 : 1);
                Said(paid > 0, paid > 0 ? Lang.F("shop.sold", Shops.Name(key), paid) : Lang.T("shop.cannot_sell"));
            }
            Show();
        }
        void Said(bool done, string words)
        {
            note = words; noteUntil = Time.unscaledTime + 3f;
            VillageSounds.Play(done ? Sfx.Coins : Sfx.Bump, done ? .7f : .3f);
        }
        void ShowDetail(int index)
        {
            if (!detail) return;
            if (note != null && Time.unscaledTime < noteUntil) { Lang.Show(detail, note); return; }
            int at = index < 0 ? -1 : Page * cards.Length + index;
            if (at < 0 || at >= keys.Count) { Lang.Show(detail, Lang.T(Tab == 0 ? "shop.hint_buy" : keys.Count == 0 ? "shop.nothing_to_sell" : "shop.hint_sell")); return; }
            string key = keys[at], about = Weapons.Is(key, out string weapon) ? Weapons.Describe(weapon)
                : Goods.Is(key, out Good good) && good.health > 0f && good.kind == GoodKind.Drink ? Lang.F("shop.mends", good.health.ToString("0")) : "";
            Lang.Show(detail, Shops.Name(key) + "  ·  " + Lang.F("wallet.price", prices[at]) + (about.Length > 0 ? "  ·  " + about : ""));
        }
        void Update()
        {
            if (!IsOpen) return;
            Mouse mouse = Mouse.current;
            if (mouse == null) return;
            Vector2 at = mouse.position.ReadValue();
            bool click = mouse.leftButton.wasPressedThisFrame;
            bool many = Keyboard.current != null && Keyboard.current.shiftKey.isPressed;
            bool Over(RectTransform rect) => rect && rect.gameObject.activeInHierarchy && RectTransformUtility.RectangleContainsScreenPoint(rect, at, null);
            if (click && Over(closeButton)) { SetOpen(false); return; }
            for (int i = 0; i < tabs.Length; i++) if (click && Over(tabs[i]) && i != Tab) { ShowTab(i); VillageSounds.Play(Sfx.Click, .45f); return; }
            if (click && Over(previous)) { Page--; Show(); VillageSounds.Play(Sfx.Page, .4f); return; }
            if (click && Over(next)) { Page++; Show(); VillageSounds.Play(Sfx.Page, .4f); return; }
            int hovered = -1;
            for (int i = 0; i < cards.Length; i++)
            {
                bool over = Over(cards[i]);
                var image = cards[i] ? cards[i].GetComponent<Image>() : null;
                if (image) image.sprite = over ? cardHover : cardSprite;
                if (!over) continue;
                hovered = i;
                if (click) Act(i, many);
            }
            ShowDetail(hovered);
        }
    }
}
