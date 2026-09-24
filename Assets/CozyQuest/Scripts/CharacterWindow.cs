using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace CozyQuest
{
    /// <summary>The wardrobe: the wanderer in a portrait that turns when dragged, a slot for everything worn, and the
    /// choices for the slot picked. C opens and closes it; Esc closes it. Clicks are read from the mouse directly,
    /// for the same reason as the inventory: the UI input module misses Game-view clicks in some editor sessions.</summary>
    public sealed class CharacterWindow : MonoBehaviour, IVillageWindow
    {
        /// <summary>The wanderer's model is drawn on this layer, so the portrait camera sees nothing else.</summary>
        public const int PortraitLayer = 8;
        public static readonly Garment[] Slots = { Garment.Hat, Garment.Face, Garment.Shirt, Garment.Pants, Garment.Shoes, Garment.Gloves, Garment.Bag };
        public RectTransform panel;
        public VillagePlayer player;
        public Wardrobe wardrobe;
        public InventoryWindow inventory;
        [Header("Portrait")]
        public RawImage portrait;
        public Camera portraitCamera;
        public Light portraitLight;
        [Header("Slots and choices")]
        [Tooltip("One per garment, in the order of Slots.")] public RectTransform[] garmentSlots = new RectTransform[0];
        public RectTransform[] choices = new RectTransform[0];
        public Text choicesTitle, detail, bagLine;
        public Sprite slotSprite, slotSelected, cardSprite, cardWorn;
        public bool IsOpen { get; private set; }
        public Garment Showing { get; private set; } = Garment.Hat;
        /// <summary>What each choice card offers, in order. A null entry is the "nothing" card.</summary>
        public IReadOnlyList<WardrobeItem> Listed => listed;
        public float Turn => turn;

        static readonly Color Ink = new Color(.27f, .18f, .11f), Faded = new Color(.27f, .18f, .11f, .55f), Refused = new Color(.66f, .2f, .13f);
        readonly List<WardrobeItem> listed = new List<WardrobeItem>();
        InputAction toggle, close;
        RenderTexture target;
        float turn, noteUntil;
        bool dragging;
        Vector2 lastPointer;
        string note;
        bool noteRefused;

        void Awake()
        {
            toggle = VillageKeys.Button("Wardrobe", Control.Wardrobe);
            toggle.performed += _ => { if (!VillageKeys.Listening) SetOpen(!IsOpen); };
            close = new InputAction("Close wardrobe", InputActionType.Button, "<Keyboard>/escape");
            close.performed += _ => { if (!VillageKeys.Listening) SetOpen(false); };
            VillageWindows.Register(this);
            if (panel) panel.gameObject.SetActive(false);
            Portrait(false);
        }
        void OnEnable() { toggle?.Enable(); close?.Enable(); }
        void OnDisable() { toggle?.Disable(); close?.Disable(); }
        void OnDestroy()
        {
            toggle?.Dispose(); close?.Dispose();
            VillageWindows.Unregister(this);
            if (target) { target.Release(); Destroy(target); }
        }

        public void SetOpen(bool open)
        {
            if (open) VillageWindows.Opening(this);
            if (open != IsOpen) VillageSounds.Play(Sfx.BagRustle, open ? .9f : .7f, open ? 1.05f : .95f);
            bool wasOpen = IsOpen;
            IsOpen = open;
            dragging = false;
            note = null;
            if (panel) panel.gameObject.SetActive(open);
            if (open || wasOpen) player?.SetInputLocked(open);
            Cursor.visible = open;
            Cursor.lockState = CursorLockMode.None;
            if (open) turn = 0f;
            Portrait(open);
            Refresh();
        }

        /// <summary>Lists the choices for one garment slot.</summary>
        public void Show(Garment garment)
        {
            Showing = garment;
            Refresh();
        }
        /// <summary>Picks a choice card: puts the item on, takes it off, or says why not.</summary>
        public string Choose(int index)
        {
            if (!wardrobe || index < 0 || index >= listed.Count) return null;
            WardrobeItem item = listed[index];
            string refused = null;
            if (item == null)
            {
                wardrobe.TakeOff(Showing);
                Say("Nothing worn there now.", false);
            }
            else if (wardrobe.IsWorn(item) && !Wardrobe.CanGoWithout(item.garment))
                Say("Already wearing the " + item.title.ToLowerInvariant() + ".", false);
            else
            {
                bool wasWorn = wardrobe.IsWorn(item);
                refused = wardrobe.Wear(item);
                if (refused != null) Say(refused, true);
                else Say(wasWorn ? "Took off the " + item.title.ToLowerInvariant() + "." : Worn(item), false);
            }
            if (refused == null) VillageSounds.Play(item != null && item.garment == Garment.Bag ? Sfx.BagOpen : Sfx.Equip, .8f);
            Refresh();
            return refused;
        }
        static string Worn(WardrobeItem item) => item.garment == Garment.Bag
            ? item.title + " on: " + item.slots + " slots, holds " + item.capacity + "."
            : "Put on the " + item.title.ToLowerInvariant() + ".";
        void Say(string text, bool refused) { note = text; noteRefused = refused; noteUntil = Time.unscaledTime + 3f; }

        void Update()
        {
            if (!IsOpen) return;
            HandlePointer();
            if (note != null && Time.unscaledTime > noteUntil) { note = null; Describe(null); }
        }
        void LateUpdate()
        {
            if (!IsOpen || !portraitCamera || !player || !player.model) return;
            // Seen from the front at eye level, a little from above; dragging walks the camera round the wanderer.
            Vector3 focus = player.model.position + Vector3.up * 1.03f;
            Quaternion look = Quaternion.Euler(5f, player.model.eulerAngles.y + 180f + turn, 0f);
            portraitCamera.transform.SetPositionAndRotation(focus - look * Vector3.forward * 5.4f, look);
            if (portraitLight) portraitLight.transform.position = focus + look * new Vector3(-1.2f, 1.4f, -2.2f);
        }

        void HandlePointer()
        {
            Mouse mouse = Mouse.current;
            if (mouse == null) return;
            Vector2 position = mouse.position.ReadValue();
            if (mouse.leftButton.wasPressedThisFrame && portrait && Inside(portrait.rectTransform, position)) { dragging = true; lastPointer = position; }
            if (dragging)
            {
                if (mouse.leftButton.isPressed) { turn += (position.x - lastPointer.x) * .6f; lastPointer = position; }
                else dragging = false;
                return;
            }
            int hovered = At(choices, position);
            if (note == null) Describe(hovered >= 0 && hovered < listed.Count ? listed[hovered] : null, hovered >= 0 && hovered < listed.Count);
            if (!mouse.leftButton.wasReleasedThisFrame) return;
            int slot = At(garmentSlots, position);
            if (slot >= 0 && slot < Slots.Length) { Show(Slots[slot]); VillageSounds.Play(Sfx.BagRustle, .35f, 1.2f); return; }
            if (hovered >= 0) Choose(hovered);
        }
        static bool Inside(RectTransform rect, Vector2 position) => rect && rect.gameObject.activeInHierarchy && RectTransformUtility.RectangleContainsScreenPoint(rect, position, null);
        static int At(RectTransform[] rects, Vector2 position)
        {
            for (int i = 0; rects != null && i < rects.Length; i++) if (Inside(rects[i], position)) return i;
            return -1;
        }

        public void Refresh()
        {
            if (!panel || !panel.gameObject.activeInHierarchy || !wardrobe) return;
            for (int i = 0; i < garmentSlots.Length && i < Slots.Length; i++)
            {
                RectTransform slot = garmentSlots[i];
                if (!slot) continue;
                Garment garment = Slots[i];
                WardrobeItem first = null, second = null;
                if (garment == Garment.Face)
                {
                    first = wardrobe.Item(wardrobe.mask) ?? wardrobe.Item(wardrobe.eyes) ?? wardrobe.Item(wardrobe.mouth);
                    if (first != null && first.face == FaceCover.Eyes) second = wardrobe.Item(wardrobe.mouth);
                }
                else first = wardrobe.Item(WornId(garment));
                Paint(slot.GetComponent<Image>(), garment == Showing ? slotSelected : slotSprite);
                SetIcon(slot.Find("Icon"), first?.icon);
                SetIcon(slot.Find("Second icon"), second?.icon);
                SetText(slot.Find("Worn"), first == null ? "nothing" : second != null ? first.title + " + " + second.title : first.title);
            }
            listed.Clear();
            if (Wardrobe.CanGoWithout(Showing)) listed.Add(null);
            if (wardrobe.catalog) listed.AddRange(wardrobe.catalog.For(Showing));
            for (int i = 0; i < choices.Length; i++)
            {
                RectTransform card = choices[i];
                if (!card) continue;
                bool used = i < listed.Count;
                card.gameObject.SetActive(used);
                if (!used) continue;
                WardrobeItem item = listed[i];
                bool worn = item == null ? Nothing(Showing) : wardrobe.IsWorn(item);
                Paint(card.GetComponent<Image>(), worn ? cardWorn : cardSprite);
                SetIcon(card.Find("Icon"), item?.icon);
                Transform none = card.Find("None"); if (none) none.gameObject.SetActive(item == null);
                SetText(card.Find("Title"), item == null ? "Nothing" : item.title);
                SetText(card.Find("Info"), Info(item));
                Transform badge = card.Find("Worn"); if (badge) badge.gameObject.SetActive(worn);
            }
            if (choicesTitle) choicesTitle.text = Title(Showing);
            if (bagLine)
            {
                WardrobeItem bag = wardrobe.Bag;
                bagLine.text = (bag != null ? bag.title : "Satchel") + "   ·   " + wardrobe.BagSlots + " slots   ·   holds " + wardrobe.BagCapacity;
            }
            Describe(null);
        }
        string WornId(Garment garment) => garment switch
        {
            Garment.Hat => wardrobe.hat, Garment.Shirt => wardrobe.shirt, Garment.Pants => wardrobe.pants, Garment.Shoes => wardrobe.shoes,
            Garment.Gloves => wardrobe.gloves, Garment.Bag => wardrobe.bag, _ => wardrobe.mask,
        };
        bool Nothing(Garment garment) => garment == Garment.Face
            ? string.IsNullOrEmpty(wardrobe.eyes) && string.IsNullOrEmpty(wardrobe.mouth) && string.IsNullOrEmpty(wardrobe.mask)
            : string.IsNullOrEmpty(WornId(garment));
        static string Title(Garment garment) => garment switch
        {
            Garment.Hat => "HATS", Garment.Face => "GLASSES  ·  MASKS", Garment.Shirt => "SHIRTS", Garment.Pants => "TROUSERS",
            Garment.Shoes => "SHOES", Garment.Gloves => "GLOVES", _ => "BAGS",
        };
        static string Info(WardrobeItem item)
        {
            if (item == null) return "";
            if (item.garment == Garment.Bag) return item.slots + " slots";
            if (item.garment != Garment.Face) return "";
            return item.face == FaceCover.Eyes ? "eyes" : item.face == FaceCover.Mouth ? "mouth" : "whole face";
        }
        void Describe(WardrobeItem item, bool hovering = false)
        {
            if (!detail) return;
            if (note != null) { detail.text = note; detail.color = noteRefused ? Refused : Ink; return; }
            detail.color = Faded;
            if (!hovering) { detail.text = Hint(Showing); return; }
            if (item == null) { detail.text = "Take it off and go without."; return; }
            detail.text = item.garment switch
            {
                Garment.Bag => item.title + ": " + item.slots + " backpack slots, holds " + item.capacity + " things.",
                Garment.Face => item.face == FaceCover.Eyes ? item.title + ": can be worn with a mouth cover."
                    : item.face == FaceCover.Mouth ? item.title + ": can be worn with glasses."
                    : item.title + ": covers the whole face, so nothing else goes with it.",
                _ => item.title,
            };
        }
        static string Hint(Garment garment) => garment switch
        {
            Garment.Face => "Glasses and a mouth cover go together. A mask is worn on its own.",
            Garment.Bag => "A bigger bag opens more backpack slots.",
            _ => "Click to put it on. Drag the portrait to turn round.",
        };

        void Portrait(bool on)
        {
            if (on && portraitCamera && !target)
            {
                // Twice the size it is shown at, and mipmapped, so the downscale is clean.
                Vector2 size = portrait ? portrait.rectTransform.rect.size * 2f : new Vector2(488, 720);
                target = new RenderTexture(Mathf.Max(64, (int)size.x), Mathf.Max(64, (int)size.y), 24, RenderTextureFormat.ARGB32) { name = "Wardrobe portrait", useMipMap = true, autoGenerateMips = true };
                portraitCamera.targetTexture = target;
                if (portrait) portrait.texture = target;
            }
            if (on && player && player.model)
                foreach (Transform part in player.model.GetComponentsInChildren<Transform>(true)) part.gameObject.layer = PortraitLayer;
            if (portraitCamera) portraitCamera.enabled = on;
            if (portraitLight) portraitLight.enabled = on;
            if (on) LateUpdate();
        }
        void Paint(Image image, Sprite sprite)
        {
            if (!image) return;
            if (sprite) image.sprite = sprite;
        }
        static void SetIcon(Transform node, Sprite sprite)
        {
            if (!node) return;
            node.gameObject.SetActive(sprite);
            var image = node.GetComponent<Image>();
            if (image) image.sprite = sprite;
        }
        static void SetText(Transform node, string value)
        {
            var text = node ? node.GetComponent<Text>() : null;
            if (text) text.text = value;
        }
    }
}
