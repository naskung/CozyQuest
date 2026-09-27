using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.UI;

namespace CozyQuest
{
    /// <summary>Settings, behind the gear at the top right, in five tabs: a key for every control, three volumes, the
    /// language, saving and loading, and the screen (which side the minimap is on). Keys, volumes, the language and the
    /// screen are kept for next time. Clicks are read from the
    /// mouse directly, like the other windows.</summary>
    public sealed class SettingsWindow : MonoBehaviour, IVillageWindow
    {
        public enum Page { Controls, Sound, Language, Saves, Display }
        public RectTransform panel;
        [Tooltip("The gear on the HUD.")] public RectTransform button;
        public VillagePlayer player;
        [Header("Tabs")]
        public RectTransform controlsTab;
        public RectTransform soundTab, controlsPage, soundPage;
        public RectTransform languageTab, savesTab, languagePage, savesPage;
        public RectTransform displayTab, displayPage;
        [Header("Display")]
        [Tooltip("The two choices for the minimap: left, right.")] public RectTransform minimapLeft, minimapRight;
        [Tooltip("One button for each interface size (HudLayout.Sizes), smallest first.")] public RectTransform[] interfaceSizes = new RectTransform[0];
        [Header("Keys")]
        public Control[] rows = new Control[0];
        public RectTransform[] keys = new RectTransform[0];
        public Text[] keyLabels = new Text[0];
        public RectTransform resetButton;
        public Text note;
        [Header("Sound")]
        public RectTransform[] tracks = new RectTransform[0];
        public RectTransform[] fills = new RectTransform[0];
        public RectTransform[] knobs = new RectTransform[0];
        public Text[] values = new Text[0];
        [Header("Language")]
        [Tooltip("One card per language, in Lang.Codes order.")] public RectTransform[] languages = new RectTransform[0];
        [Header("Saves")]
        [Tooltip("Per slot (auto, 1, 2, 3): Save (none for auto), Load, and what is in it.")] public RectTransform[] saveButtons = new RectTransform[0];
        public RectTransform[] loadButtons = new RectTransform[0];
        public Text[] slotSummaries = new Text[0];
        public RectTransform newGameButton;
        public Text savesNote;
        public Sprite keySprite, keyWaiting, tabSprite, tabActive;
        public bool IsOpen { get; private set; }
        public Page Showing { get; private set; }
        public bool ShowingSound => Showing == Page.Sound;
        /// <summary>The control waiting for a new key, if any.</summary>
        public Control? Waiting { get; private set; }

        public static readonly string[] VolumeNames = { "Master", "Effects", "Ambience" };
        static readonly float[] Defaults = { 1f, .9f, 1f };
        readonly float[] volume = (float[])Defaults.Clone();
        InputAction close;
        int sliding = -1;

        void Awake()
        {
            close = new InputAction("Close settings", InputActionType.Button, "<Keyboard>/escape");
            close.performed += _ => { if (!VillageKeys.Listening) SetOpen(false); };
            VillageWindows.Register(this);
            if (panel) panel.gameObject.SetActive(false);
            for (int i = 0; i < volume.Length; i++) volume[i] = PlayerPrefs.GetFloat("CozyQuest.Volume." + VolumeNames[i], Defaults[i]);
        }
        void Start() => ApplyVolumes();
        void OnEnable() { close?.Enable(); VillageKeys.Changed += Refresh; Lang.Changed += Refresh; }
        void OnDisable() { close?.Disable(); VillageKeys.Changed -= Refresh; Lang.Changed -= Refresh; }
        void OnDestroy() { close?.Dispose(); VillageWindows.Unregister(this); }

        public void SetOpen(bool open)
        {
            if (open) VillageWindows.Opening(this);
            if (open != IsOpen) VillageSounds.Play(Sfx.BagRustle, .45f, 1.15f);
            bool wasOpen = IsOpen;
            IsOpen = open;
            StopWaiting(null);
            if (panel) panel.gameObject.SetActive(open);
            if (open || wasOpen) player?.SetInputLocked(open);
            Cursor.visible = open; Cursor.lockState = CursorLockMode.None;
            Say(note, Lang.T("settings.hint"));
            Say(savesNote, "");
            Refresh();
        }
        public void ShowSound(bool sound) => Show(sound ? Page.Sound : Page.Controls);
        public void Show(Page page) { Showing = page; StopWaiting(null); Refresh(); }
        static void Say(Text label, string text) { if (label) Lang.Show(label, text); }

        /// <summary>Waits for the next key press to set this control.</summary>
        public void Listen(Control control)
        {
            Waiting = control;
            VillageKeys.Listening = true;
            Say(note, Lang.F("settings.press_new", VillageKeys.Title(control)));
            Refresh();
        }
        void StopWaiting(string message)
        {
            Waiting = null;
            VillageKeys.Listening = false;
            if (message != null) Say(note, message);
        }
        /// <summary>Takes a key press while a control is waiting. Returns true if it was used.</summary>
        public bool Capture(KeyControl key)
        {
            if (!Waiting.HasValue || key == null) return false;
            if (key.keyCode == Key.Escape) { StopWaiting(Lang.T("settings.unchanged")); Refresh(); return true; }
            if (key.keyCode >= Key.Digit1 && key.keyCode <= Key.Digit0)
            {
                Say(note, Lang.T("settings.digits"));
                return true;
            }
            string message = VillageKeys.Bind(Waiting.Value, "<Keyboard>/" + key.name);
            StopWaiting(message);
            VillageSounds.Play(Sfx.Equip, .5f, 1.2f);
            Refresh();
            return true;
        }
        public void ResetKeys()
        {
            VillageKeys.ResetAll();
            StopWaiting(Lang.T("settings.reset_done"));
            Refresh();
        }
        /// <summary>Default keys and volumes for this session only, leaving what the player saved alone. For play checks.</summary>
        public void UseDefaultsForNow()
        {
            VillageKeys.UseDefaultsForNow();
            for (int i = 0; i < volume.Length; i++) volume[i] = Defaults[i];
            ApplyVolumes();
        }
        public float Volume(int index) => volume[index];
        public void SetVolume(int index, float value, bool save = true)
        {
            volume[index] = Mathf.Clamp01(value);
            if (save) { PlayerPrefs.SetFloat("CozyQuest.Volume." + VolumeNames[index], volume[index]); PlayerPrefs.Save(); }
            ApplyVolumes();
            Refresh();
        }
        void ApplyVolumes()
        {
            AudioListener.volume = volume[0];
            if (VillageSounds.Active) { VillageSounds.Active.effectsVolume = volume[1]; VillageSounds.Active.ambienceVolume = volume[2]; }
        }
        /// <summary>Changes the language of the whole game at once, and keeps it.</summary>
        public void ChooseLanguage(int index)
        {
            if (index < 0 || index >= Lang.Codes.Length) return;
            Lang.Set(Lang.Codes[index]);
            VillageSounds.Play(Sfx.Equip, .45f, 1.2f);
            Refresh();
        }
        public bool SaveTo(int slot)
        {
            bool saved = slot != SaveGame.AutoSlot && SaveGame.Save(slot);
            Say(savesNote, saved ? Lang.F("save.done", slot) : Lang.T("save.failed"));
            if (saved) VillageSounds.Play(Sfx.BagRustle, .6f, 1.1f);
            Refresh();
            return saved;
        }
        public bool LoadFrom(int slot)
        {
            if (!SaveGame.Has(slot)) { Say(savesNote, Lang.T("save.nothing")); return false; }
            SetOpen(false);
            return SaveGame.Load(slot);
        }

        void Update()
        {
            Mouse mouse = Mouse.current;
            if (mouse == null) return;
            Vector2 position = mouse.position.ReadValue();
            if (button) button.localScale = Vector3.one * (Inside(button, position) ? 1.08f : 1f);
            if (mouse.leftButton.wasReleasedThisFrame && Inside(button, position) && sliding < 0) { SetOpen(!IsOpen); return; }
            if (!IsOpen) return;
            if (Waiting.HasValue && Keyboard.current != null)
                foreach (KeyControl key in Keyboard.current.allKeys)
                    if (key != null && key.wasPressedThisFrame) { Capture(key); break; }
            if (ShowingSound) Slide(mouse, position);
            if (!mouse.leftButton.wasReleasedThisFrame) return;
            if (Inside(controlsTab, position)) { Show(Page.Controls); return; }
            if (Inside(soundTab, position)) { Show(Page.Sound); return; }
            if (Inside(languageTab, position)) { Show(Page.Language); return; }
            if (Inside(savesTab, position)) { Show(Page.Saves); return; }
            if (Inside(displayTab, position)) { Show(Page.Display); return; }
            switch (Showing)
            {
                case Page.Controls:
                    if (Inside(resetButton, position)) { ResetKeys(); return; }
                    for (int i = 0; i < keys.Length && i < rows.Length; i++)
                        if (Inside(keys[i], position)) { Listen(rows[i]); return; }
                    break;
                case Page.Language:
                    for (int i = 0; i < languages.Length; i++) if (Inside(languages[i], position)) { ChooseLanguage(i); return; }
                    break;
                case Page.Saves:
                    for (int i = 0; i < saveButtons.Length; i++) if (Inside(saveButtons[i], position)) { SaveTo(i); return; }
                    for (int i = 0; i < loadButtons.Length; i++) if (Inside(loadButtons[i], position)) { LoadFrom(i); return; }
                    if (Inside(newGameButton, position)) { SetOpen(false); SaveGame.NewGame(); }
                    break;
                case Page.Display:
                    if (Inside(minimapLeft, position)) { WorldMap.MinimapLeft = true; VillageSounds.Play(Sfx.BagRustle, .35f, 1.2f); Refresh(); return; }
                    if (Inside(minimapRight, position)) { WorldMap.MinimapLeft = false; VillageSounds.Play(Sfx.BagRustle, .35f, 1.2f); Refresh(); return; }
                    for (int i = 0; i < interfaceSizes.Length && i < HudLayout.Sizes.Length; i++)
                        if (Inside(interfaceSizes[i], position)) { HudLayout.Size = HudLayout.Sizes[i]; VillageSounds.Play(Sfx.BagRustle, .35f, 1.2f); Refresh(); return; }
                    break;
            }
        }
        // Pressing on a track takes hold of its knob; the volume follows the pointer until the button is let go.
        void Slide(Mouse mouse, Vector2 position)
        {
            if (mouse.leftButton.wasPressedThisFrame)
                for (int i = 0; i < tracks.Length; i++)
                    if (Inside(tracks[i], position, 10f)) sliding = i;
            if (sliding < 0) return;
            if (!mouse.leftButton.isPressed) { SetVolume(sliding, volume[sliding]); sliding = -1; return; }
            RectTransform track = tracks[sliding];
            RectTransformUtility.ScreenPointToLocalPointInRectangle(track, position, null, out Vector2 local);
            Rect rect = track.rect;
            SetVolume(sliding, Mathf.InverseLerp(rect.xMin, rect.xMax, local.x), false);
        }
        static bool Inside(RectTransform rect, Vector2 position, float margin = 0f)
        {
            if (!rect || !rect.gameObject.activeInHierarchy) return false;
            if (margin <= 0f) return RectTransformUtility.RectangleContainsScreenPoint(rect, position, null);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(rect, position, null, out Vector2 local);
            Rect r = rect.rect;
            return local.x >= r.xMin - margin && local.x <= r.xMax + margin && local.y >= r.yMin - margin && local.y <= r.yMax + margin;
        }

        public void Refresh()
        {
            if (!panel || !panel.gameObject.activeInHierarchy) return;
            RectTransform[] pages = { controlsPage, soundPage, languagePage, savesPage, displayPage }, tabs = { controlsTab, soundTab, languageTab, savesTab, displayTab };
            for (int i = 0; i < pages.Length; i++)
            {
                if (pages[i]) pages[i].gameObject.SetActive(i == (int)Showing);
                Paint(tabs[i], i == (int)Showing ? tabActive : tabSprite);
            }
            for (int i = 0; i < rows.Length && i < keyLabels.Length; i++)
            {
                bool waiting = Waiting == rows[i];
                if (keyLabels[i]) Lang.Show(keyLabels[i], waiting ? Lang.T("settings.waiting") : VillageKeys.Label(rows[i]));
                if (i < keys.Length) Paint(keys[i], waiting ? keyWaiting : keySprite);
            }
            for (int i = 0; i < volume.Length; i++)
            {
                if (i < fills.Length && fills[i]) fills[i].anchorMax = new Vector2(Mathf.Max(.001f, volume[i]), 1f);
                if (i < knobs.Length && knobs[i]) { knobs[i].anchorMin = knobs[i].anchorMax = new Vector2(volume[i], .5f); knobs[i].anchoredPosition = Vector2.zero; }
                if (i < values.Length && values[i]) values[i].text = Mathf.RoundToInt(volume[i] * 100f) + "%";
            }
            for (int i = 0; i < languages.Length; i++) Paint(languages[i], i == Lang.Index ? tabActive : tabSprite);
            Paint(minimapLeft, WorldMap.MinimapLeft ? tabActive : tabSprite); Paint(minimapRight, WorldMap.MinimapLeft ? tabSprite : tabActive);
            for (int i = 0; i < interfaceSizes.Length && i < HudLayout.Sizes.Length; i++)
                Paint(interfaceSizes[i], Mathf.Approximately(HudLayout.Size, HudLayout.Sizes[i]) ? tabActive : tabSprite);
            for (int i = 0; i < slotSummaries.Length; i++) if (slotSummaries[i]) Lang.Show(slotSummaries[i], SaveGame.Summary(i));
            for (int i = 0; i < loadButtons.Length; i++) if (loadButtons[i]) loadButtons[i].GetComponent<Image>().color = SaveGame.Has(i) ? Color.white : new Color(1f, 1f, 1f, .45f);
        }
        static void Paint(RectTransform rect, Sprite sprite)
        {
            var image = rect ? rect.GetComponent<Image>() : null;
            if (image && sprite) image.sprite = sprite;
        }
    }
}
