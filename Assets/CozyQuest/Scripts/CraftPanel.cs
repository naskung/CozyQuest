using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace CozyQuest
{
    /// <summary>The CRAFT tab of the bag: a card for every recipe (tools, fishing and farming), lit when the bag holds
    /// what it needs. Click a card to see what it takes, then Craft to make it. Clicks are read from the mouse directly,
    /// like the rest of the bag.</summary>
    public sealed class CraftPanel : MonoBehaviour
    {
        public RectTransform page;
        public RectTransform[] cards = new RectTransform[0];
        public Image resultIcon;
        public Text title, description, needs, note;
        public RectTransform craftButton;
        public ItemIcons icons;
        public Sprite cardSprite, cardChosen;
        public VillagePlayer player;
        public int Chosen { get; private set; }
        public int Page { get; private set; }
        public RectTransform previousPage, nextPage;
        public Text pageLabel;
        float noteUntil;
        PlayerBag Bag => player ? player.Bag : null;
        PlayerToolbelt Belt => player ? player.GetComponent<PlayerToolbelt>() : null;
        public bool Showing => page && page.gameObject.activeInHierarchy;

        void OnEnable() { Lang.Changed += Refresh; }
        void OnDisable() { Lang.Changed -= Refresh; }
        /// <summary>What a recipe makes, as a picture.</summary>
        public Sprite Picture(Recipe recipe)
        {
            if (!icons) return null;
            if (recipe.tool.HasValue) return icons.For(recipe.tool.Value.ToString());
            if (recipe.mix != FertiliserMix.None) return icons.For("Fertiliser" + recipe.mix);
            return icons.Material(recipe.item);
        }
        public void Choose(int index) { Chosen = Mathf.Clamp(index, 0, Recipes.All.Length - 1); Page = Chosen / Mathf.Max(1, cards.Length); Refresh(); }
        public void TurnPage(int amount)
        {
            int pages = Mathf.Max(1, Mathf.CeilToInt(Recipes.All.Length / (float)Mathf.Max(1, cards.Length)));
            Page = Mathf.Clamp(Page + amount, 0, pages - 1);
            if (Chosen / Mathf.Max(1, cards.Length) != Page) Chosen = Page * cards.Length;
            VillageSounds.Play(Sfx.BagRustle, .3f, 1.15f);
            Refresh();
        }
        string Name(Recipe recipe) => recipe.furniture != null ? Furnishings.Name(recipe.furniture) : Lang.T(recipe.NameKey);
        string About(Recipe recipe) => recipe.furniture != null ? Furnishings.Description(recipe.furniture) : Lang.T(recipe.NameKey + ".about");
        /// <summary>Makes the chosen recipe. The reason it could not, or null.</summary>
        public string Craft()
        {
            Recipe recipe = Recipes.All[Chosen];
            string refused = Recipes.Make(Bag, Belt, recipe);
            Say(refused ?? Lang.F("craft.made", Name(recipe), recipe.amount));
            VillageSounds.Play(refused == null ? Sfx.Logs : Sfx.Bump, refused == null ? .55f : .3f, refused == null ? 1.25f : 1f);
            Refresh();
            return refused;
        }
        // What an ingredient is called: any fish, a fish, a crop, or a plain material.
        static string NeedName(string id)
        {
            if (id == "fish.*") return Lang.T("craft.any_fish");
            if (id.StartsWith(Items.FishPrefix)) return Items.FishName(id.Substring(Items.FishPrefix.Length));
            if (id == Items.Wood || id == Items.Fibre || id == Items.Stone || id.StartsWith(Items.BaitPrefix)) return Items.Name(id, null);
            return Items.CropName(id, null);
        }
        void Say(string text) { if (note) Lang.Show(note, text); noteUntil = Time.unscaledTime + 3f; }
        public void Refresh()
        {
            if (!page || !page.gameObject.activeInHierarchy) return;
            for (int i = 0; i < cards.Length; i++)
            {
                RectTransform card = cards[i];
                if (!card) continue;
                int index = Page * cards.Length + i;
                bool used = index < Recipes.All.Length;
                card.gameObject.SetActive(used);
                if (!used) continue;
                Recipe recipe = Recipes.All[index];
                bool can = Recipes.CanMake(Bag, recipe);
                var face = card.GetComponent<Image>();
                if (face) face.sprite = i == Chosen ? cardChosen : cardSprite;
                var icon = card.Find("Icon")?.GetComponent<Image>();
                if (icon) { icon.sprite = Picture(recipe); icon.color = can ? Color.white : new Color(1f, 1f, 1f, .45f); }
                Lang.Show(card.Find("Title")?.GetComponent<Text>(), Name(recipe));
                var count = card.Find("Count")?.GetComponent<Text>();
                if (count) count.text = recipe.amount > 1 ? "×" + recipe.amount : "";
            }
            Recipe chosen = Recipes.All[Chosen];
            if (resultIcon) resultIcon.sprite = Picture(chosen);
            Lang.Show(title, Name(chosen) + (chosen.amount > 1 ? "  ×" + chosen.amount : ""));
            Lang.Show(description, About(chosen));
            string list = "";
            foreach (Ingredient need in chosen.needs)
            {
                int have = Recipes.Have(Bag, need);
                string name = NeedName(need.ids[0]);
                if (need.ids.Length > 1) name += " " + Lang.T("craft.or_like");
                list += (list.Length > 0 ? "\n" : "") + (have >= need.count ? "<color=#5E9A4A>" : "<color=#B5543C>") + name + "   " + have + " / " + need.count + "</color>";
            }
            Lang.Show(needs, list);
            var button = craftButton ? craftButton.GetComponent<Image>() : null;
            if (button) button.color = Recipes.CanMake(Bag, chosen) ? Color.white : new Color(1f, 1f, 1f, .45f);
            int pages = Mathf.Max(1, Mathf.CeilToInt(Recipes.All.Length / (float)Mathf.Max(1, cards.Length)));
            if (pageLabel) pageLabel.text = (Page + 1) + " / " + pages;
            if (previousPage) previousPage.gameObject.SetActive(Page > 0);
            if (nextPage) nextPage.gameObject.SetActive(Page + 1 < pages);
            if (note && Time.unscaledTime > noteUntil) Lang.Show(note, "");
        }
        void Update()
        {
            if (!Showing) return;
            Mouse mouse = Mouse.current;
            if (note && Time.unscaledTime > noteUntil && note.text.Length > 0) note.text = "";
            if (mouse == null || !mouse.leftButton.wasPressedThisFrame) return;
            Vector2 at = mouse.position.ReadValue();
            bool Over(RectTransform rect) => rect && rect.gameObject.activeInHierarchy && RectTransformUtility.RectangleContainsScreenPoint(rect, at, null);
            if (Over(craftButton)) { Craft(); return; }
            if (Over(previousPage)) { TurnPage(-1); return; }
            if (Over(nextPage)) { TurnPage(1); return; }
            for (int i = 0; i < cards.Length; i++)
            {
                int index = Page * cards.Length + i;
                if (index < Recipes.All.Length && Over(cards[i])) { if (index == Chosen) Craft(); else { Choose(index); VillageSounds.Play(Sfx.BagRustle, .3f, 1.3f); } return; }
            }
        }
    }
}
