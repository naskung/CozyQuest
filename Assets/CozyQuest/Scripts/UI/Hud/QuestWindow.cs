using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace CozyQuest
{
    /// <summary>The quest page, opened with {Quests} (J) or the scroll button at the top right: every quest, what to do,
    /// its steps, what it pays, and those already done; and a button that shows or hides the quest card on screen.</summary>
    public sealed class QuestWindow : MonoBehaviour, IVillageWindow
    {
        public RectTransform panel;
        [Tooltip("The round scroll button on the HUD, top right.")] public RectTransform button;
        public VillagePlayer player;
        public VillageHud hud;
        public Text list, closeHint;
        [Tooltip("Shows or hides the quest card on screen.")] public RectTransform trackButton;
        public Text trackLabel;
        public Sprite cardSprite, cardChosen;
        public bool IsOpen { get; private set; }
        InputAction toggle, close;

        void Awake()
        {
            toggle = VillageKeys.Button("Quests", Control.Quests);
            toggle.performed += _ =>
            {
                if (VillageKeys.Listening) return;
                // Not while asleep or seated in a cut scene; any other window gives way to it.
                if (!IsOpen && player && player.InputLocked && !VillageWindows.AnyOpen) return;
                SetOpen(!IsOpen);
            };
            close = new InputAction("Close quests", InputActionType.Button, "<Keyboard>/escape");
            close.performed += _ => { if (!VillageKeys.Listening && IsOpen) SetOpen(false); };
            VillageWindows.Register(this);
            if (panel) panel.gameObject.SetActive(false);
        }
        void OnEnable() { toggle?.Enable(); close?.Enable(); Lang.Changed += Refresh; VillageKeys.Changed += Refresh; }
        void OnDisable() { toggle?.Disable(); close?.Disable(); Lang.Changed -= Refresh; VillageKeys.Changed -= Refresh; }
        void OnDestroy() { toggle?.Dispose(); close?.Dispose(); VillageWindows.Unregister(this); }

        public void SetOpen(bool open)
        {
            if (open) VillageWindows.Opening(this);
            if (open != IsOpen) VillageSounds.Play(Sfx.Page, .5f, 1f);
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
            if (mouse == null) return;
            Vector2 at = mouse.position.ReadValue();
            bool Over(RectTransform rect) => rect && rect.gameObject.activeInHierarchy && RectTransformUtility.RectangleContainsScreenPoint(rect, at, null);
            if (button) button.localScale = Vector3.one * (Over(button) ? 1.08f : 1f);
            if (!mouse.leftButton.wasReleasedThisFrame) return;
            if (Over(button)) { SetOpen(!IsOpen); return; }
            if (IsOpen && Over(trackButton)) { QuestTracker.Hidden = !QuestTracker.Hidden; VillageSounds.Play(Sfx.Click, .5f); Refresh(); }
        }
        public void Refresh()
        {
            if (closeHint) Lang.Show(closeHint, Lang.F("quest.close_hint", VillageKeys.Label(Control.Quests)));
            if (trackLabel) Lang.Show(trackLabel, Lang.T(QuestTracker.Hidden ? "quest.show_card" : "quest.hide_card"));
            if (trackButton && cardSprite)
            {
                var face = trackButton.GetComponent<Image>();
                if (face) face.sprite = QuestTracker.Hidden ? cardSprite : cardChosen;
            }
            if (list) Lang.Show(list, Page(Quests.All(hud)));
        }
        /// <summary>Every quest in full: those under way, then those done.</summary>
        public static string Page(List<Quest> quests)
        {
            var text = new StringBuilder();
            void Write(Quest quest)
            {
                if (text.Length > 0) text.Append("\n\n");
                text.Append(quest.done ? "<color=#5E9A4A>✓</color> " : "").Append("<b>").Append(quest.title).Append("</b>   <color=#B5543C>").Append(quest.progress).Append("</color>\n");
                text.Append("<color=#6A5236>").Append(quest.goal).Append("</color>");
                if (quest.steps.Count > 0)
                {
                    text.Append('\n');
                    foreach (var (step, done) in quest.steps)
                        text.Append(done ? "   <color=#5E9A4A>✓ " + step + "</color>" : "   <color=#8A6A4A>• " + step + "</color>");
                }
                if (!string.IsNullOrEmpty(quest.reward)) text.Append("\n<color=#8A6A4A>").Append(Lang.F("quest.reward", quest.reward)).Append("</color>");
            }
            List<Quest> open = quests.FindAll(q => !q.done), done = quests.FindAll(q => q.done);
            if (open.Count == 0) text.Append("<color=#8A6A4A>").Append(Lang.T("quest.none")).Append("</color>");
            foreach (Quest quest in open) Write(quest);
            if (done.Count > 0)
            {
                text.Append("\n\n<size=12><color=#8A6A4A><b>").Append(Lang.T("quest.done_heading")).Append("</b></color></size>");
                foreach (Quest quest in done) Write(quest);
            }
            return text.ToString();
        }
    }
}
