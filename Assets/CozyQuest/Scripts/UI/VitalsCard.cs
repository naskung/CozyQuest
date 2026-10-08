using UnityEngine;
using UnityEngine.UI;

namespace CozyQuest
{
    /// <summary>The wanderer's card at the top left of the HUD: a face that shows how they are (happy, hungry, thirsty,
    /// sleepy, hurt…) with its name under it, and four bars (health, food, water, rest) with their numbers. A bar running
    /// low glows and pulses; health flashes and the face winces when the wanderer is hurt.</summary>
    public sealed class VitalsCard : MonoBehaviour
    {
        [Tooltip("The face, one picture for each Mood in its order.")] public Image face;
        public Sprite[] faces = new Sprite[0];
        [Tooltip("Health, food, water and rest: each bar's fill (a horizontally filled image) and its number.")] public Image[] fills = new Image[4];
        public Text[] values = new Text[4];
        [Tooltip("The mood's name under the face.")] public Text mood;
        public static readonly Color[] BarColors =
        {
            new Color32(0xD2, 0x4B, 0x3F, 0xFF), new Color32(0xE0, 0x93, 0x3A, 0xFF), new Color32(0x4B, 0x9C, 0xD6, 0xFF), new Color32(0x8A, 0x78, 0xC8, 0xFF),
        };
        static readonly Color Pale = new Color(1f, .97f, .9f, 1f);
        PlayerVitals vitals;
        readonly float[] shown = new float[4];
        float flash, shake;
        Mood current = (Mood)(-1);
        Vector2 faceRest;

        void OnEnable()
        {
            if (face) faceRest = face.rectTransform.anchoredPosition;
            Lang.Changed += Rename;
        }
        void OnDisable()
        {
            Lang.Changed -= Rename;
            if (vitals) vitals.Harmed -= Hurt;
            vitals = null;
        }
        void Rename() => current = (Mood)(-1);
        void Hurt(float amount) { flash = 1f; shake = Mathf.Clamp01(.4f + amount / 10f); }

        void Update()
        {
            if (!vitals)
            {
                vitals = PlayerVitals.Active;
                if (!vitals) return;
                vitals.Harmed += Hurt;
                for (int i = 0; i < shown.Length; i++) shown[i] = vitals[(Vital)i];
            }
            float dt = Time.unscaledDeltaTime, pulse = .5f + .5f * Mathf.Sin(Time.unscaledTime * 6f);
            flash = Mathf.MoveTowards(flash, 0f, dt * 2.5f);
            shake = Mathf.MoveTowards(shake, 0f, dt * 2f);
            for (int i = 0; i < fills.Length && i < 4; i++)
            {
                float value = vitals[(Vital)i];
                // The bar slides to its value rather than jumping, so a meal or a scratch is seen happening.
                shown[i] = Mathf.MoveTowards(shown[i], value, dt * Mathf.Max(40f, Mathf.Abs(shown[i] - value) * 4f));
                if (fills[i])
                {
                    fills[i].fillAmount = shown[i] / PlayerVitals.Max;
                    Color c = BarColors[i];
                    if (value < PlayerVitals.Low) c = Color.Lerp(c, Pale, pulse * .35f);
                    if (i == (int)Vital.Health && flash > 0f) c = Color.Lerp(c, Color.white, flash * .8f);
                    fills[i].color = c;
                }
                if (i < values.Length && values[i])
                {
                    string number = Mathf.CeilToInt(value).ToString();
                    if (values[i].text != number) values[i].text = number;
                    values[i].color = value < PlayerVitals.Low ? new Color32(0xB5, 0x3A, 0x2C, 0xFF) : new Color32(0x6A, 0x4A, 0x30, 0xFF);
                }
            }
            Mood now = vitals.Mood;
            if (now != current)
            {
                current = now;
                if (face && (int)now < faces.Length && faces[(int)now]) face.sprite = faces[(int)now];
                if (mood) { Lang.Show(mood, PlayerVitals.MoodName(now)); mood.color = MoodColor(now); }
            }
            if (face)
            {
                // A slow breath, quicker and shakier when hurt; a nod when sleepy.
                float breathe = 1f + Mathf.Sin(Time.unscaledTime * (now == Mood.Sleepy || now == Mood.Exhausted ? 1.2f : 2.2f)) * .025f;
                face.rectTransform.localScale = Vector3.one * breathe;
                Vector2 jolt = shake > 0f ? new Vector2(Mathf.Sin(Time.unscaledTime * 70f), Mathf.Cos(Time.unscaledTime * 53f)) * shake * 4f : Vector2.zero;
                float nod = now == Mood.Sleepy || now == Mood.Exhausted ? Mathf.Sin(Time.unscaledTime * 1.2f) * 2f : 0f;
                face.rectTransform.anchoredPosition = faceRest + jolt + new Vector2(0f, nod);
            }
        }
        public static Color MoodColor(Mood mood) => mood switch
        {
            Mood.Happy => new Color32(0x4E, 0x8A, 0x3E, 0xFF),
            Mood.Fine => new Color32(0x6A, 0x4A, 0x30, 0xFF),
            Mood.Hungry or Mood.Starving => new Color32(0xC0, 0x6A, 0x1E, 0xFF),
            Mood.Thirsty or Mood.Parched => new Color32(0x2E, 0x74, 0xB0, 0xFF),
            Mood.Sleepy or Mood.Exhausted => new Color32(0x6A, 0x58, 0xA8, 0xFF),
            _ => new Color32(0xB5, 0x3A, 0x2C, 0xFF),
        };
    }
}
