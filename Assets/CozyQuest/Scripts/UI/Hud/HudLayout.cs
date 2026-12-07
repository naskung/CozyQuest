using System;
using UnityEngine;
using UnityEngine.UI;

namespace CozyQuest
{
    /// <summary>Keeps the HUD fitting whatever the screen: the interface size the player chose (Settings → Display) sets
    /// the canvas's reference size, and the cards down the left (the wanderer's card, the good turns, the hammer's palette,
    /// the quests) are stacked from the top, one under the next, each shrunk as needed so it never runs into the minimap
    /// below them.</summary>
    [RequireComponent(typeof(CanvasScaler))]
    public sealed class HudLayout : MonoBehaviour
    {
        /// <summary>The interface sizes Settings offers.</summary>
        public static readonly float[] Sizes = { .8f, .9f, 1f, 1.1f, 1.25f };
        public const float DefaultSize = .9f;
        const string SizeKey = "CozyQuest.UiScale";
        public static event Action Resized;
        /// <summary>How big the interface is drawn: 1 is the size it was designed at (1280 × 720).</summary>
        public static float Size
        {
            get => Mathf.Clamp(PlayerPrefs.GetFloat(SizeKey, DefaultSize), .6f, 1.6f);
            set { PlayerPrefs.SetFloat(SizeKey, Mathf.Clamp(value, .6f, 1.6f)); PlayerPrefs.Save(); Resized?.Invoke(); }
        }

        public Vector2 designed = new Vector2(1280f, 720f);
        [Tooltip("Down the left, top first: the wanderer's card, the good turns, the hammer's palette, the quests.")]
        public RectTransform[] column = new RectTransform[0];
        public float left = 8f, top = 8f, gap = 6f;
        [Tooltip("Kept clear when it is in the bottom-left corner.")] public RectTransform minimap;
        CanvasScaler scaler;

        void OnEnable() { scaler = GetComponent<CanvasScaler>(); Resized += Apply; Apply(); }
        void OnDisable() => Resized -= Apply;
        void Apply() { if (scaler) scaler.referenceResolution = designed / Size; }
        void LateUpdate()
        {
            var canvas = (RectTransform)transform;
            float height = canvas.rect.height;
            bool mapBelow = minimap && minimap.gameObject.activeInHierarchy && WorldMap.MinimapLeft;
            float floor = mapBelow ? minimap.anchoredPosition.y + minimap.rect.height + 12f : 12f;
            float y = top;
            foreach (RectTransform card in column)
            {
                if (!card || !card.gameObject.activeSelf) continue;
                card.anchorMin = card.anchorMax = card.pivot = new Vector2(0f, 1f);
                float tall = card.rect.height, room = height - y - floor;
                float scale = tall > room && room > 40f ? Mathf.Max(.6f, room / tall) : 1f;
                if (!Mathf.Approximately(card.localScale.x, scale)) card.localScale = new Vector3(scale, scale, 1f);
                card.anchoredPosition = new Vector2(left, -y);
                y += tall * scale + gap;
            }
        }
    }
}
