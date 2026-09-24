using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.UI;

namespace CozyQuest
{
    /// <summary>Settings, behind the gear at the top right: a key for every control, and three volumes. Keys and volumes
    /// are kept for next time. Clicks are read from the mouse directly, like the other windows.</summary>
    public sealed class SettingsWindow : MonoBehaviour, IVillageWindow
    {
        public RectTransform panel;
        [Tooltip("The gear on the HUD.")] public RectTransform button;
        public VillagePlayer player;
        [Header("Tabs")]
        public RectTransform controlsTab;
        public RectTransform soundTab, controlsPage, soundPage;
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
        public Sprite keySprite, keyWaiting, tabSprite, tabActive;
        public bool IsOpen { get; private set; }
        public bool ShowingSound { get; private set; }
        /// <summary>The control waiting for a new key, if any.</summary>
        public Control? Waiting { get; private set; }

        public static readonly string[] VolumeNames = { "Master", "Effects", "Ambience" };
        static readonly float[] Defaults = { 1f, .9f, 1f };
        readonly float[] volume = (float[])Defaults.Clone();
        const string Hint = "Click a key, then press the new one. Arrow keys, 1–0, I and Esc always keep their jobs.";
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
        void OnEnable() { close?.Enable(); VillageKeys.Changed += Refresh; }
        void OnDisable() { close?.Disable(); VillageKeys.Changed -= Refresh; }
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
            if (note) note.text = Hint;
            Refresh();
        }
        public void ShowSound(bool sound) { ShowingSound = sound; StopWaiting(null); Refresh(); }

        /// <summary>Waits for the next key press to set this control.</summary>
        public void Listen(Control control)
        {
            Waiting = control;
            VillageKeys.Listening = true;
            if (note) note.text = "Press the new key for " + VillageKeys.Title(control).ToLowerInvariant() + ".   Esc keeps the old one.";
            Refresh();
        }
        void StopWaiting(string message)
        {
            Waiting = null;
            VillageKeys.Listening = false;
            if (message != null && note) note.text = message;
        }
        /// <summary>Takes a key press while a control is waiting. Returns true if it was used.</summary>
        public bool Capture(KeyControl key)
        {
            if (!Waiting.HasValue || key == null) return false;
            if (key.keyCode == Key.Escape) { StopWaiting("Nothing changed."); Refresh(); return true; }
            if (key.keyCode >= Key.Digit1 && key.keyCode <= Key.Digit0)
            {
                if (note) note.text = "1 to 0 choose the quick slots. Pick another key.";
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
            StopWaiting("Every key is back to how it started.");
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
            if (Inside(controlsTab, position)) { ShowSound(false); return; }
            if (Inside(soundTab, position)) { ShowSound(true); return; }
            if (ShowingSound) return;
            if (Inside(resetButton, position)) { ResetKeys(); return; }
            for (int i = 0; i < keys.Length && i < rows.Length; i++)
                if (Inside(keys[i], position)) { Listen(rows[i]); return; }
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
            if (controlsPage) controlsPage.gameObject.SetActive(!ShowingSound);
            if (soundPage) soundPage.gameObject.SetActive(ShowingSound);
            Paint(controlsTab, ShowingSound ? tabSprite : tabActive);
            Paint(soundTab, ShowingSound ? tabActive : tabSprite);
            for (int i = 0; i < rows.Length && i < keyLabels.Length; i++)
            {
                bool waiting = Waiting == rows[i];
                if (keyLabels[i]) keyLabels[i].text = waiting ? "press a key…" : VillageKeys.Label(rows[i]);
                if (i < keys.Length) Paint(keys[i], waiting ? keyWaiting : keySprite);
            }
            for (int i = 0; i < volume.Length; i++)
            {
                if (i < fills.Length && fills[i]) fills[i].anchorMax = new Vector2(Mathf.Max(.001f, volume[i]), 1f);
                if (i < knobs.Length && knobs[i]) { knobs[i].anchorMin = knobs[i].anchorMax = new Vector2(volume[i], .5f); knobs[i].anchoredPosition = Vector2.zero; }
                if (i < values.Length && values[i]) values[i].text = Mathf.RoundToInt(volume[i] * 100f) + "%";
            }
        }
        static void Paint(RectTransform rect, Sprite sprite)
        {
            var image = rect ? rect.GetComponent<Image>() : null;
            if (image && sprite) image.sprite = sprite;
        }
    }
}
