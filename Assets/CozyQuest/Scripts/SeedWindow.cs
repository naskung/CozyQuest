using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace CozyQuest
{
    /// <summary>The seed stall: a tab for each kind of crop, and a card for each crop in it. Clicking a card takes a
    /// handful of its seeds, which join a pouch of the same crop or take a free slot. Clicks are read from the mouse
    /// directly, like the other windows.</summary>
    public sealed class SeedWindow : MonoBehaviour, IVillageWindow
    {
        public const int Handful = 5;
        public RectTransform panel;
        public VillagePlayer player;
        public CropCatalog catalog;
        public RectTransform[] tabs = new RectTransform[0];
        public RectTransform[] cards = new RectTransform[0];
        public RectTransform closeButton;
        public Text detail;
        public Sprite tabSprite, tabActive, cardSprite, cardHover;
        public static readonly string[] GroupNames = { "Roots", "Leafy greens", "Cabbages", "Fruiting", "Gourds", "Beans & peas", "Grains", "Herbs" };
        public bool IsOpen { get; private set; }
        public CropGroup Group { get; private set; }
        InputAction close;
        PlayerToolbelt belt;
        CropType[] shown = new CropType[0];
        string note;
        float noteUntil;

        void Awake()
        {
            close = new InputAction("Close seed stall", InputActionType.Button, "<Keyboard>/escape");
            close.performed += _ => { if (!VillageKeys.Listening) SetOpen(false); };
            VillageWindows.Register(this);
            if (panel) panel.gameObject.SetActive(false);
        }
        void OnEnable() => close?.Enable();
        void OnDisable() => close?.Disable();
        void OnDestroy() { close?.Dispose(); VillageWindows.Unregister(this); }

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
            if (open) ShowGroup(Group);
        }
        public void ShowGroup(CropGroup group)
        {
            Group = group;
            shown = catalog ? catalog.Group(group).ToArray() : new CropType[0];
            for (int i = 0; i < tabs.Length; i++)
            {
                if (!tabs[i]) continue;
                var image = tabs[i].GetComponent<Image>();
                if (image) image.sprite = i == (int)group ? tabActive : tabSprite;
            }
            for (int i = 0; i < cards.Length; i++)
            {
                RectTransform card = cards[i];
                if (!card) continue;
                CropType crop = i < shown.Length ? shown[i] : null;
                card.gameObject.SetActive(crop != null);
                if (crop == null) continue;
                var icon = card.Find("Icon")?.GetComponent<Image>();
                if (icon) icon.sprite = crop.icon;
                var title = card.Find("Title")?.GetComponent<Text>();
                if (title) title.text = crop.title;
                ShowCount(card, crop);
            }
            ShowDetail(null);
        }
        void ShowCount(RectTransform card, CropType crop)
        {
            var carried = card.Find("Carried")?.GetComponent<Text>();
            if (!carried) return;
            int count = Belt ? Belt.CountSeeds(crop.id) : 0;
            carried.text = count > 0 ? "×" + count : "";
        }
        PlayerToolbelt Belt => belt ? belt : belt = player ? player.GetComponent<PlayerToolbelt>() : null;
        /// <summary>Takes a handful of this crop's seeds. False when there is no free slot for a new pouch.</summary>
        public bool Take(CropType crop)
        {
            if (crop == null || !Belt) return false;
            bool taken = Belt.GiveSeeds(crop.id, Handful);
            note = taken ? "Took " + Handful + " " + crop.title.ToLowerInvariant() + " seeds  ·  you carry " + Belt.CountSeeds(crop.id)
                : "No free slot for a new seed pouch. Empty one in the bag (" + VillageKeys.Label(Control.Bag) + ") first.";
            noteUntil = Time.unscaledTime + 3f;
            VillageSounds.Play(taken ? Sfx.BagRustle : Sfx.Bump, taken ? .7f : .3f, taken ? 1.1f : 1f);
            for (int i = 0; i < cards.Length && i < shown.Length; i++) if (cards[i]) ShowCount(cards[i], shown[i]);
            return taken;
        }
        void ShowDetail(CropType crop)
        {
            if (!detail) return;
            if (note != null && Time.unscaledTime < noteUntil) { detail.text = note; return; }
            detail.text = crop == null ? "Click a crop to take " + Handful + " seeds  ·  sow them with {Tool}, water them, and pick them when ripe".Replace("{Tool}", VillageKeys.Label(Control.Tool))
                : crop.title + "  ·  ripe after " + Mathf.RoundToInt(crop.growTime) + " s of watered growth  ·  gives " + crop.harvest + "  ·  one seed comes back with each harvest";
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
                if (click && Over(tabs[i]) && i != (int)Group) { ShowGroup((CropGroup)i); VillageSounds.Play(Sfx.BagRustle, .35f, 1.25f); return; }
            CropType hovered = null;
            for (int i = 0; i < cards.Length && i < shown.Length; i++)
            {
                bool over = Over(cards[i]);
                var image = cards[i] ? cards[i].GetComponent<Image>() : null;
                if (image) image.sprite = over ? cardHover : cardSprite;
                if (!over) continue;
                hovered = shown[i];
                if (click) Take(shown[i]);
            }
            ShowDetail(hovered);
        }
    }
}
