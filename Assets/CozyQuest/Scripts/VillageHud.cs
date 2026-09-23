using UnityEngine;
using UnityEngine.UI;

namespace CozyQuest
{
    public sealed class VillageHud : MonoBehaviour
    {
        public Transform player;
        public Text places;
        public Text location;
        public Text interaction;
        public Text satchel;
        public Text tools;
        public PlayerBag bag;
        public Transform[] landmarks;
        readonly string[] names = { "Timber cottage", "Kitchen garden", "Old forest mine" };
        bool[] visited;
        void Awake() { visited = new bool[landmarks.Length]; }
        void OnEnable() { if (bag) bag.Changed += ShowSatchel; ShowSatchel(); }
        void OnDisable() { if (bag) bag.Changed -= ShowSatchel; }
        void ShowSatchel()
        {
            if (!satchel) return;
            if (!bag || bag.Total == 0) { satchel.text = "Satchel is empty\nSow a bed in the kitchen garden with E"; return; }
            satchel.text = "Satchel  ·  " + bag.Total + " / " + bag.capacity;
            foreach (string kind in bag.Kinds) satchel.text += "\n•  " + kind + "  ×  " + bag.Count(kind);
        }
        void Update()
        {
            if (!player || !places || !location) return;
            string nearby = "WILLOWMERE  /  VILLAGE GREEN";
            int count = 0;
            for (int i = 0; i < landmarks.Length; i++)
            {
                if (Vector3.Distance(player.position, landmarks[i].position) < 3.8f)
                {
                    visited[i] = true;
                    nearby = names[i].ToUpperInvariant();
                    if (i == 2) nearby += "  /  COMBAT COMING LATER";
                }
                if (visited[i]) count++;
            }
            location.text = nearby;
            places.text = count == landmarks.Length ? "A lovely first walk. Welcome home!" : "Take a little walk  ·  " + count + " / 3 places found";
            for (int i = 0; i < landmarks.Length; i++) places.text += "\n" + (visited[i] ? "•  " : "–  ") + names[i];
        }
        public void SetInteraction(string prompt)
        {
            if (!interaction) return;
            interaction.text = prompt;
            interaction.gameObject.SetActive(!string.IsNullOrEmpty(prompt));
        }
    }
}
