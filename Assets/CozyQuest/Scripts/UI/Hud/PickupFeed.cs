using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace CozyQuest
{
    /// <summary>What just came into the bag ("+3 Wood", "+4 Cloudberry"), coins earned, and the odd thing worth telling
    /// (a warning of hunger, a fish on the line), as a few lines with no card behind them just above the minimap. Each
    /// shows for a few seconds and fades; more of the same while it shows adds to its line instead of a new one.</summary>
    public sealed class PickupFeed : MonoBehaviour
    {
        public VillageHud hud;
        [Tooltip("The lines' corner: above the minimap, on the minimap's side of the screen.")] public RectTransform area;
        [Tooltip("The rows, bottom first: each an Image \"Icon\" and a Text \"Text\".")] public RectTransform[] rows = new RectTransform[0];
        public Sprite coin;
        [Tooltip("The minimap, to sit just above it.")] public RectTransform minimap;
        public const float Life = 3.2f, Fade = .8f;

        sealed class Line { public string key, text; public int amount; public Sprite icon; public float at; public bool notice; }
        readonly List<Line> lines = new List<Line>();
        PlayerBag bag;
        PlayerWallet wallet;
        PlayerToolbelt belt;

        /// <summary>The lines on show now, newest last (for the checks).</summary>
        public IEnumerable<string> Shown { get { foreach (Line line in lines) yield return Text(line); } }

        void OnEnable() { Hook(); }
        void OnDisable()
        {
            if (bag) bag.Added -= Added;
            if (wallet) wallet.Earned -= Earned;
            if (belt) belt.Notified -= Noticed;
            bag = null; wallet = null; belt = null;
        }
        void Hook()
        {
            Transform player = hud ? hud.player : null;
            if (!player || bag) return;
            bag = player.GetComponent<PlayerBag>(); wallet = player.GetComponent<PlayerWallet>(); belt = player.GetComponent<PlayerToolbelt>();
            if (bag) bag.Added += Added;
            if (wallet) wallet.Earned += Earned;
            if (belt) belt.Notified += Noticed;
        }
        void Added(string item, int amount) => Push(item, amount, hud && hud.icons ? hud.icons.Material(item) : null, false);
        void Earned(int amount) => Push("coins", amount, coin, false);
        void Noticed(string text) => Push(null, 0, null, true, text);
        void Push(string key, int amount, Sprite icon, bool notice, string text = null)
        {
            if (!notice)
                foreach (Line line in lines)
                    if (!line.notice && line.key == key && Time.unscaledTime - line.at < Life) { line.amount += amount; line.at = Time.unscaledTime; return; }
            lines.Add(new Line { key = key, amount = amount, icon = icon, notice = notice, text = text, at = Time.unscaledTime });
            while (lines.Count > rows.Length) lines.RemoveAt(0);
        }
        static string Text(Line line)
        {
            if (line.notice) return line.text;
            if (line.key == "coins") return "+" + line.amount + " " + Lang.T("quest.coin_word");
            return "+" + line.amount + " " + Items.Label(line.key, Items.Crops);
        }

        void LateUpdate()
        {
            if (!bag) Hook();
            lines.RemoveAll(line => Time.unscaledTime - line.at > Life + Fade);
            Place();
            for (int i = 0; i < rows.Length; i++)
            {
                RectTransform row = rows[i];
                if (!row) continue;
                // Newest at the bottom, next to the minimap.
                int index = lines.Count - 1 - i;
                bool show = index >= 0;
                if (row.gameObject.activeSelf != show) row.gameObject.SetActive(show);
                if (!show) continue;
                Line line = lines[index];
                float age = Time.unscaledTime - line.at;
                float alpha = age < .15f ? age / .15f : age > Life ? 1f - (age - Life) / Fade : 1f;
                var label = row.Find("Text")?.GetComponent<Text>();
                var picture = row.Find("Icon")?.GetComponent<Image>();
                if (label)
                {
                    string said = Text(line);
                    if (label.text != said) Lang.Show(label, said);
                    Color c = line.notice ? new Color(1f, .9f, .62f) : new Color(1f, .97f, .9f);
                    c.a = Mathf.Clamp01(alpha);
                    label.color = c;
                    label.rectTransform.offsetMin = new Vector2(line.icon ? 26f : 0f, label.rectTransform.offsetMin.y);
                }
                if (picture)
                {
                    picture.gameObject.SetActive(line.icon);
                    picture.sprite = line.icon;
                    picture.color = new Color(1f, 1f, 1f, Mathf.Clamp01(alpha));
                }
                // A new line slides in from the side.
                float slide = age < .2f ? (1f - age / .2f) * -18f : 0f;
                row.anchoredPosition = new Vector2(Left ? slide : -slide, i * row.rect.height);
            }
        }
        static bool Left => WorldMap.MinimapLeft;
        // Just above the minimap, on its side of the screen.
        void Place()
        {
            if (!area) return;
            Vector2 corner = Left ? Vector2.zero : new Vector2(1f, 0f);
            area.anchorMin = area.anchorMax = area.pivot = corner;
            float above = minimap && minimap.gameObject.activeInHierarchy ? minimap.anchoredPosition.y + minimap.rect.height + 10f : 16f;
            area.anchoredPosition = new Vector2(Left ? 16f : -16f, above);
            foreach (RectTransform row in rows)
            {
                if (!row) continue;
                row.anchorMin = row.anchorMax = row.pivot = corner;
                var label = row.Find("Text")?.GetComponent<Text>();
                if (label) label.alignment = Left ? TextAnchor.MiddleLeft : TextAnchor.MiddleRight;
            }
        }
    }
}
