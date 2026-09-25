using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace CozyQuest
{
    /// <summary>How to play, behind the (i) at the top right: every key, as it is set now, and a few tips.</summary>
    public sealed class InfoWindow : MonoBehaviour, IVillageWindow
    {
        public RectTransform panel;
        [Tooltip("The (i) on the HUD.")] public RectTransform button;
        public VillagePlayer player;
        [Tooltip("The text on each key cap.")] public Text[] keyLabels = new Text[0];
        [Tooltip("For each key cap: control names joined with commas, or =text for a fixed key.")] public string[] keySpecs = new string[0];
        public Text tips;
        [TextArea] public string tipsText;
        public bool IsOpen { get; private set; }
        InputAction close;

        void Awake()
        {
            close = new InputAction("Close help", InputActionType.Button, "<Keyboard>/escape");
            close.performed += _ => { if (!VillageKeys.Listening) SetOpen(false); };
            VillageWindows.Register(this);
            if (panel) panel.gameObject.SetActive(false);
        }
        void OnEnable() { close?.Enable(); VillageKeys.Changed += Refresh; Lang.Changed += Refresh; }
        void OnDisable() { close?.Disable(); VillageKeys.Changed -= Refresh; Lang.Changed -= Refresh; }
        void OnDestroy() { close?.Dispose(); VillageWindows.Unregister(this); }

        public void SetOpen(bool open)
        {
            if (open) VillageWindows.Opening(this);
            if (open != IsOpen) VillageSounds.Play(Sfx.BagRustle, .45f, 1.15f);
            bool wasOpen = IsOpen;
            IsOpen = open;
            if (panel) panel.gameObject.SetActive(open);
            if (open || wasOpen) player?.SetInputLocked(open);
            Cursor.visible = open; Cursor.lockState = CursorLockMode.None;
            Refresh();
        }
        void Update()
        {
            Mouse mouse = Mouse.current;
            if (mouse == null || !button) return;
            Vector2 position = mouse.position.ReadValue();
            bool over = button.gameObject.activeInHierarchy && RectTransformUtility.RectangleContainsScreenPoint(button, position, null);
            button.localScale = Vector3.one * (over ? 1.08f : 1f);
            if (over && mouse.leftButton.wasReleasedThisFrame) SetOpen(!IsOpen);
        }
        public void Refresh()
        {
            for (int i = 0; i < keyLabels.Length && i < keySpecs.Length; i++)
                if (keyLabels[i]) keyLabels[i].text = Keys(keySpecs[i]);
            if (tips) Lang.Show(tips, Lang.T("info.tips", tipsText));
        }
        /// <summary>The key cap text for a spec: "=Esc" is fixed, "Forward,Left,Back,Right" lists those controls' keys.</summary>
        public static string Keys(string spec)
        {
            if (string.IsNullOrEmpty(spec)) return "";
            if (spec[0] == '=') return spec.Substring(1);
            string text = "";
            foreach (string name in spec.Split(','))
                if (Enum.TryParse(name.Trim(), out Control control)) text += (text.Length > 0 ? " " : "") + VillageKeys.Label(control);
            return text;
        }
    }
}
