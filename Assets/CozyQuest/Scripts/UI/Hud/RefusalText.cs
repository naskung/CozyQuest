using UnityEngine;
using UnityEngine.UI;

namespace CozyQuest
{
    /// <summary>When something the wanderer tries cannot be done — the axe swung at open ground, seeds on untilled grass,
    /// a full bag — a small red line saying why rises from over their head and fades.</summary>
    public sealed class RefusalText : MonoBehaviour
    {
        public VillageHud hud;
        public Text label;
        public const float Life = 1.8f;
        static readonly Color Red = new Color32(0xE8, 0x55, 0x40, 0xFF);
        PlayerToolbelt belt;
        Transform player;
        float shownAt = -99f;

        /// <summary>What it says now, while it shows (for the checks).</summary>
        public string Showing => label && label.gameObject.activeSelf ? label.text : null;

        void OnEnable() => Hook();
        void OnDisable() { if (belt) belt.Refused -= Show; belt = null; }
        void Hook()
        {
            player = hud ? hud.player : null;
            if (!player || belt) return;
            belt = player.GetComponent<PlayerToolbelt>();
            if (belt) belt.Refused += Show;
        }
        public void Show(string text)
        {
            if (!label) return;
            Lang.Show(label, text);
            shownAt = Time.unscaledTime;
            label.gameObject.SetActive(true);
            Follow(0f);
        }
        void LateUpdate()
        {
            if (!belt) Hook();
            if (!label || !label.gameObject.activeSelf) return;
            float age = Time.unscaledTime - shownAt;
            // Gone when it has had its moment, or when a window opens over the game.
            if (age > Life || VillageWindows.AnyOpen) { label.gameObject.SetActive(false); return; }
            Follow(age);
        }
        void Follow(float age)
        {
            Camera view = Camera.main;
            if (!view || !player) return;
            Vector3 screen = view.WorldToScreenPoint(player.position + Vector3.up * 2.3f);
            if (screen.z < 0f) return;
            var canvas = (RectTransform)label.canvas.transform;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(canvas, screen, null, out Vector2 local);
            label.rectTransform.anchoredPosition = local + Vector2.up * (age * 18f);
            Color c = Red;
            c.a = age < .12f ? age / .12f : age > Life - .5f ? (Life - age) / .5f : 1f;
            label.color = c;
        }
    }
}
