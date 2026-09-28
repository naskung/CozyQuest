using UnityEngine;
using UnityEngine.UI;

namespace CozyQuest
{
    /// <summary>What a townsfolk says, in a small card over their head: their name, and the line. One at a time; it
    /// follows them, fades after a few seconds, and goes when they go indoors or a window opens.</summary>
    public sealed class TownBubble : MonoBehaviour
    {
        public RectTransform card;
        public Text text;
        public CanvasGroup fade;
        public static TownBubble Active { get; private set; }
        Townsfolk speaker;
        float shownAt = -99f, life;

        /// <summary>Whether someone is speaking now.</summary>
        public static bool Busy => Active && Active.card && Active.card.gameObject.activeSelf;
        /// <summary>What is being said now, for the checks.</summary>
        public static string Showing => Busy ? Active.text.text : null;
        public static Townsfolk Speaker => Busy ? Active.speaker : null;

        void OnEnable() => Active = this;
        void OnDisable() { if (Active == this) Active = null; }

        public static void Show(Townsfolk who, string line, float seconds = 4.5f)
        {
            TownBubble bubble = Active;
            if (!bubble || !bubble.card || !bubble.text || !who) return;
            bubble.speaker = who; bubble.shownAt = Time.unscaledTime; bubble.life = seconds;
            Lang.Show(bubble.text, "<b>" + who.Name + "</b>\n" + line);
            bubble.card.gameObject.SetActive(true);
            // The card fits its words: the line wraps at the card's width and the card grows to hold it.
            bubble.card.sizeDelta = new Vector2(bubble.card.sizeDelta.x, Mathf.Ceil(bubble.text.preferredHeight) + 22f);
            bubble.Follow(0f);
        }
        void LateUpdate()
        {
            if (!card || !card.gameObject.activeSelf) return;
            float age = Time.unscaledTime - shownAt;
            if (age > life || !speaker || speaker.Indoors || VillageWindows.AnyOpen) { card.gameObject.SetActive(false); speaker = null; return; }
            Follow(age);
        }
        void Follow(float age)
        {
            Camera view = Camera.main;
            if (!view || !speaker) return;
            Vector3 screen = view.WorldToScreenPoint(speaker.transform.position + Vector3.up * (speaker.height + .35f));
            if (fade) fade.alpha = screen.z < 0f ? 0f : age < .15f ? age / .15f : age > life - .6f ? Mathf.Clamp01((life - age) / .6f) : 1f;
            if (screen.z < 0f) return;
            var canvas = (RectTransform)card.parent;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(canvas, screen, null, out Vector2 local);
            card.anchoredPosition = local + Vector2.up * (card.sizeDelta.y * .5f);
        }
    }
}
