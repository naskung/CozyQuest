using UnityEngine;
using UnityEngine.UI;

namespace CozyQuest
{
    /// <summary>A fixed label (a title, a tab, a hint) that shows its words in the language being played, and follows
    /// a change of language or of a key in Settings at once. Labels whose words change as you play are set in code.</summary>
    [RequireComponent(typeof(Text))]
    public sealed class LocalizedText : MonoBehaviour
    {
        [Tooltip("The key in the language files, e.g. stall.title.")] public string key;
        [Tooltip("Shown in capitals, as on a title ribbon.")] public bool upper;
        Text label;
        void OnEnable()
        {
            label = GetComponent<Text>();
            Lang.Changed += Refresh; VillageKeys.Changed += Refresh;
            Refresh();
        }
        void OnDisable() { Lang.Changed -= Refresh; VillageKeys.Changed -= Refresh; }
        public void Refresh()
        {
            if (!label || string.IsNullOrEmpty(key)) return;
            string text = Lang.T(key);
            Lang.Show(label, upper ? text.ToUpper() : text);
        }
    }
}
