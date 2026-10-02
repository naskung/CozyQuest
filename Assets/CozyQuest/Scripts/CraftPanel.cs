using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace CozyQuest
{
    /// <summary>The CRAFT tab of the bag. A row of category tabs along the top (tools, fishing, farming, then the
    /// furniture by what it is for); under it, a card for every recipe in the chosen category, lit when the bag holds
    /// what it needs, a page at a time. Click a card to see what it takes, then Craft to make it. Clicks are read from
    /// the mouse directly, like the rest of the bag.</summary>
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
        [Tooltip("One tab for each CraftCategory, in order; its icon is set by the builder.")] public RectTransform[] tabs = new RectTransform[0];
        [Tooltip("The chosen category's name and how many recipes it has.")] public Text categoryTitle;
        public Sprite tabSprite, tabActive;
        public CraftCategory Category { get; private set; }
        /// <summary>The recipes of the chosen category, as indices into Recipes.All.</summary>
        public IReadOnlyList<int> Shown => Show;
        List<int> shown;
        List<int> Show => shown ??= Recipes.In(Category);
        int Pages => Mathf.Max(1, Mathf.CeilToInt(Show.Count / (float)Mathf.Max(1, cards.Length)));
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
            if (recipe.weapon != null) return icons.For(Weapons.Item(recipe.weapon));
            if (recipe.tool.HasValue) return icons.For(recipe.tool.Value.ToString());
            if (recipe.mix != FertiliserMix.None) return icons.For("Fertiliser" + recipe.mix);
            return icons.Material(recipe.item);
        }
        /// <summary>Chooses a recipe (an index into Recipes.All), showing its category and the page it is on.</summary>
        public void Choose(int index)
        {
            Chosen = Mathf.Clamp(index, 0, Recipes.All.Length - 1);
            Category = Recipes.CategoryOf(Recipes.All[Chosen]); shown = null;
            Page = Mathf.Max(0, Show.IndexOf(Chosen)) / Mathf.Max(1, cards.Length);
            Refresh();
        }
        /// <summary>Shows a category from its first recipe.</summary>
        public void ShowCategory(CraftCategory category)
        {
            Category = category; shown = null; Page = 0;
            if (Show.Count > 0) Chosen = Show[0];
            Refresh();
        }
        public void TurnPage(int amount)
        {
            Page = Mathf.Clamp(Page + amount, 0, Pages - 1);
            int first = Page * cards.Length;
            if (first < Show.Count && Show.IndexOf(Chosen) / Mathf.Max(1, cards.Length) != Page) Chosen = Show[first];
            VillageSounds.Play(Sfx.BagRustle, .3f, 1.15f);
            Refresh();
        }
        string Name(Recipe recipe) => recipe.furniture != null ? Furnishings.Name(recipe.furniture) : Lang.T(recipe.NameKey);
        string About(Recipe recipe) => recipe.furniture != null ? Furnishings.Description(recipe.furniture) : recipe.weapon != null ? Weapons.Describe(recipe.weapon) : Lang.T(recipe.NameKey + ".about");
        /// <summary>Makes the chosen recipe. The reason it could not, or null.</summary>
        public string Craft()
        {
            Recipe recipe = Recipes.All[Chosen];
            string refused = Recipes.Make(Bag, Belt, recipe);
            Say(refused ?? Lang.F("craft.made", Name(recipe), recipe.amount));
            VillageSounds.Play(refused == null ? Sfx.Ding : Sfx.Bump, refused == null ? .55f : .3f);
            Refresh();
            return refused;
        }
        // What an ingredient is called: any fish, a fish, a crop, or a plain material.
        static string NeedName(string id)
        {
            if (id == "fish.*") return Lang.T("craft.any_fish");
            if (id.StartsWith(Items.FishPrefix)) return Items.FishName(id.Substring(Items.FishPrefix.Length));
            if (id == Items.Wood || id == Items.Fibre || id == Items.Stone || id.StartsWith(Items.BaitPrefix) || Goods.Is(id, out _)) return Items.Name(id, null);
            return Items.CropName(id, null);
        }
        void Say(string text) { if (note) Lang.Show(note, text); noteUntil = Time.unscaledTime + 3f; }
        public void Refresh()
        {
            if (!page || !page.gameObject.activeInHierarchy) return;
            for (int i = 0; i < tabs.Length; i++)
            {
                var tabFace = tabs[i] ? tabs[i].GetComponent<Image>() : null;
                if (tabFace) tabFace.sprite = i == (int)Category ? tabActive : tabSprite;
                if (tabs[i]) Lang.Show(tabs[i].Find("Title")?.GetComponent<Text>(), Recipes.CategoryName((CraftCategory)i));
            }
            Lang.Show(categoryTitle, Recipes.CategoryName(Category) + "  ·  " + Show.Count);
            for (int i = 0; i < cards.Length; i++)
            {
                RectTransform card = cards[i];
                if (!card) continue;
                int slot = Page * cards.Length + i;
                bool used = slot < Show.Count;
                card.gameObject.SetActive(used);
                if (!used) continue;
                int index = Show[slot];
                Recipe recipe = Recipes.All[index];
                bool can = Recipes.CanMake(Bag, recipe);
                var face = card.GetComponent<Image>();
                if (face) face.sprite = index == Chosen ? cardChosen : cardSprite;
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
            if (chosen.bench > 0)
                list += (list.Length > 0 ? "\n" : "") + (Recipes.HasBench(Bag, chosen) ? "<color=#5E9A4A>" : "<color=#B5543C>") + Lang.F("craft.bench_line", Recipes.BenchName(chosen.bench)) + "</color>";
            Lang.Show(needs, list);
            var button = craftButton ? craftButton.GetComponent<Image>() : null;
            if (button) button.color = Recipes.CanMake(Bag, chosen) ? Color.white : new Color(1f, 1f, 1f, .45f);
            if (pageLabel) pageLabel.text = Pages > 1 ? (Page + 1) + " / " + Pages : "";
            if (previousPage) previousPage.gameObject.SetActive(Page > 0);
            if (nextPage) nextPage.gameObject.SetActive(Page + 1 < Pages);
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
            for (int i = 0; i < tabs.Length; i++)
                if (Over(tabs[i])) { if (i != (int)Category) { ShowCategory((CraftCategory)i); VillageSounds.Play(Sfx.Click, .45f); } return; }
            for (int i = 0; i < cards.Length; i++)
            {
                int slot = Page * cards.Length + i;
                if (slot < Show.Count && Over(cards[i])) { int index = Show[slot]; if (index == Chosen) Craft(); else { Choose(index); VillageSounds.Play(Sfx.BagRustle, .3f, 1.3f); } return; }
            }
        }
    }
}
