using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace CozyQuest
{
    /// <summary>The typeface for each language: Nunito for English and Russian, Mitr for Thai, Noto Sans for Chinese,
    /// Japanese, Korean and Arabic. Every label is drawn in one of two weights; when the language changes, each label
    /// is moved to that language's face in the same weight. Each face falls back on the others for anything it lacks.</summary>
    public sealed class UiFonts : MonoBehaviour
    {
        [Tooltip("The face for body text, one per language, in Lang.Codes order.")] public Font[] regular = new Font[0];
        [Tooltip("The heavier face for titles, one per language, in Lang.Codes order.")] public Font[] heavy = new Font[0];
        [Tooltip("Line spacing for each language: taller scripts need a little more room.")] public float[] spacing = new float[0];
        // Which weight each label was built in, noted while it still shows it: some languages have one face for both.
        static readonly Dictionary<Text, bool> weights = new Dictionary<Text, bool>();
        bool Weight(Text label, out bool isHeavy)
        {
            if (weights.TryGetValue(label, out isHeavy)) return true;
            bool inHeavy = Array.IndexOf(heavy, label.font) >= 0, inRegular = Array.IndexOf(regular, label.font) >= 0;
            if (!inHeavy && !inRegular) return false;
            isHeavy = inHeavy && !inRegular;
            if (inHeavy != inRegular) weights[label] = isHeavy;
            return true;
        }
        void OnEnable() { Lang.Changed += Apply; Apply(); }
        void OnDisable() => Lang.Changed -= Apply;
        public void Apply()
        {
            int language = Lang.Index;
            if (language >= regular.Length || language >= heavy.Length) return;
            foreach (Text label in FindObjectsByType<Text>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (!label || !label.font || label.GetComponent<KeepFont>()) continue;
                if (!Weight(label, out bool isHeavy)) continue;
                // Thai and Arabic faces stand taller than Nunito: a line that does not quite fit its box must still show.
                label.verticalOverflow = VerticalWrapMode.Overflow;
                Font face = isHeavy ? heavy[language] : regular[language];
                if (face && label.font != face) label.font = face;
            }
            ArabicText.RestoreAll();
            Lang.Invalidate();
        }
    }
}
