using UnityEngine;
using UnityEngine.UI;

namespace CozyQuest
{
    /// <summary>On the HUD while fishing: the reeling bar (the fish, the catch zone and the catch meter), and the card
    /// that shows what was caught, its stars and its size.</summary>
    public sealed class ReelPanel : MonoBehaviour
    {
        public RectTransform bar, zone, fish, meter;
        public Image fishIcon;
        public RectTransform card;
        public Image cardIcon;
        public Text cardTitle, cardInfo;
        float cardUntil;
        void Awake() { if (bar) bar.gameObject.SetActive(false); if (card) card.gameObject.SetActive(false); }
        public void Begin(Sprite icon) { if (bar) bar.gameObject.SetActive(true); if (fishIcon) fishIcon.sprite = icon; }
        public void Show(ReelGame game)
        {
            if (!bar || game == null) return;
            // Positions are along the track the zone and the fish move in.
            float height = zone.parent is RectTransform track ? track.rect.height : bar.rect.height;
            zone.anchoredPosition = new Vector2(zone.anchoredPosition.x, game.Zone * height);
            zone.sizeDelta = new Vector2(zone.sizeDelta.x, game.Size * height);
            fish.anchoredPosition = new Vector2(fish.anchoredPosition.x, game.Fish * height);
            meter.anchorMax = new Vector2(1f, Mathf.Max(.001f, game.Progress));
            var tint = zone.GetComponent<Image>();
            if (tint) tint.color = game.Covers ? new Color(.55f, .82f, .45f, .85f) : new Color(.85f, .72f, .45f, .7f);
        }
        public void End() { if (bar) bar.gameObject.SetActive(false); }
        public void ShowCatch(Sprite icon, string title, string info)
        {
            if (!card) return;
            card.gameObject.SetActive(true);
            if (cardIcon) cardIcon.sprite = icon;
            Lang.Show(cardTitle, title); Lang.Show(cardInfo, info);
            cardUntil = Time.time + 3f;
        }
        void Update() { if (card && card.gameObject.activeSelf && Time.time > cardUntil) card.gameObject.SetActive(false); }
    }
}
