using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace CozyQuest
{
    /// <summary>The quests not yet done, in a small card under the wanderer's card at the top left: each quest's name,
    /// how far along it is and what to do. The chevron folds it to its heading, the cross hides it (the quest window, J,
    /// shows it again); both are remembered. It keeps out of the way while the hammer's palette is open.</summary>
    public sealed class QuestTracker : MonoBehaviour
    {
        public VillageHud hud;
        public RectTransform card;
        public Text title, body, key;
        [Tooltip("Folds the card to its heading, and opens it again.")] public RectTransform foldButton;
        [Tooltip("Hides the card; the quest window brings it back.")] public RectTransform closeButton;
        [Tooltip("While the hammer's palette shows, the card steps aside.")] public BuildPanel palette;
        const string FoldedKey = "CozyQuest.QuestsFolded", HiddenKey = "CozyQuest.QuestsHidden";
        const float Heading = 30f;
        float nextRefresh;

        /// <summary>Hidden with its cross (remembered); the quest window shows it again.</summary>
        public static bool Hidden
        {
            get => PlayerPrefs.GetInt(HiddenKey, 0) == 1;
            set { PlayerPrefs.SetInt(HiddenKey, value ? 1 : 0); PlayerPrefs.Save(); }
        }
        public static bool Folded
        {
            get => PlayerPrefs.GetInt(FoldedKey, 0) == 1;
            set { PlayerPrefs.SetInt(FoldedKey, value ? 1 : 0); PlayerPrefs.Save(); }
        }
        /// <summary>On screen now.</summary>
        public bool Showing => card && card.gameObject.activeSelf;

        void OnEnable() => Lang.Changed += Refresh;
        void OnDisable() => Lang.Changed -= Refresh;
        void Update()
        {
            if (!card) return;
            bool show = !Hidden && !(palette && palette.Showing);
            if (card.gameObject.activeSelf != show) { card.gameObject.SetActive(show); if (show) Refresh(); }
            if (!show) return;
            Clicks();
            if (Time.unscaledTime >= nextRefresh) Refresh();
        }
        void Clicks()
        {
            Mouse mouse = Mouse.current;
            if (mouse == null) return;
            Vector2 at = mouse.position.ReadValue();
            bool Over(RectTransform rect) => rect && RectTransformUtility.RectangleContainsScreenPoint(rect, at, null);
            if (foldButton) foldButton.localScale = Vector3.one * (Over(foldButton) ? 1.15f : 1f);
            if (closeButton) closeButton.localScale = Vector3.one * (Over(closeButton) ? 1.15f : 1f);
            if (!mouse.leftButton.wasReleasedThisFrame || VillageWindows.AnyOpen) return;
            if (Over(closeButton)) { Hidden = true; VillageSounds.Play(Sfx.Page, .4f, 1.2f); return; }
            if (Over(foldButton) || Over(title ? title.rectTransform : null)) { Folded = !Folded; VillageSounds.Play(Sfx.Page, .4f, 1.1f); Refresh(); }
        }
        public void Refresh()
        {
            nextRefresh = Time.unscaledTime + .25f;
            if (!card || !body) return;
            List<Quest> open = Quests.All(hud).FindAll(q => !q.done);
            if (title) Lang.Show(title, Lang.T("quest.heading") + (open.Count > 0 ? "  <color=#8A6A4A>" + open.Count + "</color>" : ""));
            if (key) key.text = VillageKeys.Label(Control.Quests);
            bool folded = Folded;
            if (foldButton) foldButton.localEulerAngles = new Vector3(0f, 0f, folded ? 90f : 0f);
            body.gameObject.SetActive(!folded);
            if (!folded) Lang.Show(body, Lines(open));
            float height = Heading + (folded ? 4f : body.preferredHeight + 12f);
            if (!Mathf.Approximately(card.sizeDelta.y, height)) card.sizeDelta = new Vector2(card.sizeDelta.x, height);
        }
        /// <summary>The card's lines: each quest's name and progress, then what to do and what it pays.</summary>
        public static string Lines(List<Quest> quests)
        {
            if (quests.Count == 0) return "<color=#8A6A4A>" + Lang.T("quest.none") + "</color>";
            var text = new StringBuilder();
            foreach (Quest quest in quests)
            {
                if (text.Length > 0) text.Append('\n');
                text.Append("<b>").Append(quest.title).Append("</b>  <color=#B5543C>").Append(quest.progress).Append("</color>\n");
                text.Append("<size=11><color=#7A6248>").Append(quest.goal);
                if (!string.IsNullOrEmpty(quest.reward)) text.Append("  ·  ").Append(quest.reward);
                text.Append("</color></size>");
            }
            return text.ToString();
        }
    }
}
