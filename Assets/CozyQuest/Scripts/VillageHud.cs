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
        public Sprite slotSprite, slotSelected;
        [Header("Tidy rows")]
        [Tooltip("The round button beside the hotbar, shown while the hoe is in hand.")] public RectTransform rowsButton;
        public Sprite rowsOn, rowsOff;
        public Text rowsKey;
        readonly string[] names = { "Timber cottage", "Kitchen garden", "Old forest mine" };
        bool[] visited;
        PlayerToolbelt belt;
        Wardrobe wardrobe;
        void Awake()
        {
            visited = new bool[landmarks.Length];
            wardrobe = player ? player.GetComponent<Wardrobe>() : null;
        }
        // The card follows the bag as well as what is in it: a new bag changes its name and how much it holds.
        void OnEnable()
        {
            if (bag) bag.Changed += ShowSatchel;
            if (wardrobe) wardrobe.Changed += ShowSatchel;
            ShowSatchel();
        }
        void OnDisable()
        {
            if (bag) bag.Changed -= ShowSatchel;
            if (wardrobe) wardrobe.Changed -= ShowSatchel;
        }
        void ShowSatchel()
        {
            if (!satchel) return;
            bool empty = !bag || bag.Total == 0;
            Card(satchel).SetActive(!empty);
            string title = wardrobe && wardrobe.Bag != null ? wardrobe.Bag.title : "Satchel";
            if (empty) { satchel.text = title + " is empty"; return; }
            satchel.text = "<b>" + title.ToUpperInvariant() + "</b>   <color=#8A6A4A>" + bag.Total + " / " + bag.capacity + "</color>";
            foreach (string kind in bag.Kinds) satchel.text += "\n" + kind + "  <color=#B5543C>×" + bag.Count(kind) + "</color>";
        }
        void Update()
        {
            ShowHotbar();
            ShowRows();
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
            places.text = count == landmarks.Length ? "<b>Welcome home!</b>" : "<b>EXPLORE</b>   <color=#8A6A4A>" + count + " / 3</color>";
            for (int i = 0; i < landmarks.Length; i++)
                places.text += visited[i] ? "\n<color=#5E9A4A>•</color>  " + names[i] : "\n<color=#4A312077>•  " + names[i] + "</color>";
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
                bool selected = belt && belt.SelectedSlot == i;
                Image frame = slot.GetComponent<Image>();
                if (slotSprite) { frame.sprite = selected ? slotSelected : slotSprite; frame.color = Color.white; }
                else frame.color = selected ? SlotSelected : SlotColor;
                // The slot in hand stands a little proud of the others.
                slot.localScale = Vector3.one * (selected ? 1.1f : 1f);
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
        // The tidy-rows switch sits beside the hotbar while the hoe is out: gold when on. A click flips it, like its key.
        void ShowRows()
        {
            if (!rowsButton) return;
            if (!belt && player) belt = player.GetComponent<PlayerToolbelt>();
            bool show = belt && belt.Held == ToolKind.Hoe;
            if (rowsButton.gameObject.activeSelf != show) rowsButton.gameObject.SetActive(show);
            if (!show) return;
            var face = rowsButton.GetComponent<Image>();
            if (face) face.sprite = belt.SnapRows ? rowsOn : rowsOff;
            if (rowsKey) rowsKey.text = VillageKeys.Label(Control.Rows);
            var mouse = UnityEngine.InputSystem.Mouse.current;
            if (mouse == null) return;
            Vector2 position = mouse.position.ReadValue();
            bool over = RectTransformUtility.RectangleContainsScreenPoint(rowsButton, position, null);
            rowsButton.localScale = Vector3.one * (over ? 1.08f : 1f);
            if (over && mouse.leftButton.wasReleasedThisFrame && !VillageWindows.AnyOpen) belt.ToggleRows();
        }
        public void SetInteraction(string prompt)
        {
            if (!interaction) return;
            bool show = !string.IsNullOrEmpty(prompt);
            interaction.text = VillageKeys.Say(prompt);
            interaction.gameObject.SetActive(show);
            Card(interaction).SetActive(show);
        }
        GameObject Card(Text text) => text.transform.parent == transform ? text.gameObject : text.transform.parent.gameObject;
    }
}
