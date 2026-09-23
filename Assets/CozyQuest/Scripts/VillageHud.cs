using UnityEngine;
using UnityEngine.UI;

namespace CozyQuest
{
    public sealed class VillageHud : MonoBehaviour
    {
        public static readonly Color SlotColor = new Color(.13f, .22f, .21f, .88f);
        public static readonly Color SlotSelected = new Color(.36f, .58f, .50f, .96f);
        public static readonly Color SlotTarget = new Color(.82f, .62f, .30f, .98f);
        public Transform player;
        public Text places;
        public Text location;
        public Text interaction;
        public Text satchel;
        public Text tools;
        public PlayerBag bag;
        public Transform[] landmarks;
        public RectTransform hotbar;
        readonly string[] names = { "Timber cottage", "Kitchen garden", "Old forest mine" };
        bool[] visited;
        PlayerToolbelt belt;
        void Awake() { visited = new bool[landmarks.Length]; }
        void OnEnable() { if (bag) bag.Changed += ShowSatchel; ShowSatchel(); }
        void OnDisable() { if (bag) bag.Changed -= ShowSatchel; }
        void ShowSatchel()
        {
            if (!satchel) return;
            bool empty = !bag || bag.Total == 0;
            Card(satchel).SetActive(!empty);
            if (empty) { satchel.text = "Satchel is empty"; return; }
            satchel.text = "<b>SATCHEL</b>   <color=#FFF0CE99>" + bag.Total + " / " + bag.capacity + "</color>";
            foreach (string kind in bag.Kinds) satchel.text += "\n" + kind + "  <color=#E8C27A>×" + bag.Count(kind) + "</color>";
        }
        void Update()
        {
            ShowHotbar();
            if (!player || !places || !location) return;
            string nearby = "Village green";
            int count = 0;
            for (int i = 0; i < landmarks.Length; i++)
            {
                if (Vector3.Distance(player.position, landmarks[i].position) < 3.8f)
                {
                    visited[i] = true;
                    nearby = names[i];
                }
                if (visited[i]) count++;
            }
            location.text = nearby;
            places.text = count == landmarks.Length ? "<b>Welcome home!</b>" : "<b>EXPLORE</b>   <color=#FFF0CE99>" + count + " / 3</color>";
            for (int i = 0; i < landmarks.Length; i++)
                places.text += visited[i] ? "\n<color=#9FD18B>•</color>  " + names[i] : "\n<color=#FFF0CE66>•  " + names[i] + "</color>";
        }
        // The hotbar mirrors the ten quick slots. Graphic setters ignore unchanged values, so this is cheap.
        void ShowHotbar()
        {
            if (!hotbar) return;
            if (!belt && player) belt = player.GetComponent<PlayerToolbelt>();
            for (int i = 0; i < hotbar.childCount; i++)
            {
                Transform slot = hotbar.GetChild(i);
                ToolStack stack = belt ? belt.StackAt(i) : null;
                slot.GetComponent<Image>().color = belt && belt.SelectedSlot == i ? SlotSelected : SlotColor;
                Transform icon = slot.Find("Icon");
                if (icon)
                {
                    icon.gameObject.SetActive(stack != null);
                    if (stack != null) foreach (Transform variant in icon) variant.gameObject.SetActive(variant.name == stack.kind.ToString());
                }
                Transform count = slot.Find("Count");
                if (count) count.GetComponent<Text>().text = stack != null && stack.kind == ToolKind.Seeds ? stack.amount.ToString() : "";
            }
        }
        public void SetInteraction(string prompt)
        {
            if (!interaction) return;
            bool show = !string.IsNullOrEmpty(prompt);
            interaction.text = prompt;
            interaction.gameObject.SetActive(show);
            Card(interaction).SetActive(show);
        }
        GameObject Card(Text text) => text.transform.parent == transform ? text.gameObject : text.transform.parent.gameObject;
    }
}
