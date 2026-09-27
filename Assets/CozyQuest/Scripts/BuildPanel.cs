using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace CozyQuest
{
    /// <summary>The hammer's palette, down the left of the screen while the hammer is in hand. Along the top a tab for each
    /// kind of block (floors, walls, windows and doors, roofs, frame, stairs, fences, lights and more) and one for the
    /// plans; under them a card for each design in the chosen tab; under those a swatch for each material the chosen
    /// design comes in. The chosen one is lit, those the bag cannot pay for are dimmed, and the pointer over any of them
    /// names it. At the foot, the chosen block's name and what it costs. Clicking chooses; {Pattern} steps through the
    /// designs one at a time.</summary>
    public sealed class BuildPanel : MonoBehaviour
    {
        public RectTransform panel;
        [Tooltip("A tab for each kind of block, in the order of BuildCategory, then one for the plans.")] public RectTransform[] tabs = new RectTransform[0];
        [Tooltip("The designs in the chosen tab, or the plans.")] public RectTransform[] cards = new RectTransform[0];
        [Tooltip("The materials the chosen design comes in.")] public RectTransform[] swatches = new RectTransform[0];
        public Text heading, materialName, chosenName, chosenCost, keys;
        public Sprite cardSprite, cardChosen;
        public VillagePlayer player;
        BuildTool build;
        PlayerToolbelt belt;
        BuildTool Build => build ? build : build = player ? player.GetComponent<BuildTool>() : null;
        PlayerToolbelt Belt => belt ? belt : belt = player ? player.GetComponent<PlayerToolbelt>() : null;
        public bool Showing => panel && panel.gameObject.activeSelf;
        static readonly BuildCategory[] categories = (BuildCategory[])System.Enum.GetValues(typeof(BuildCategory));
        public static string CategoryName(BuildCategory category) => Lang.T("build.cat." + category.ToString().ToLowerInvariant());

        void LateUpdate()
        {
            BuildWorld world = BuildWorld.Active;
            bool show = world && world.catalog && Build && Belt && Belt.Holding(ToolKind.Hammer) && player.InHand == ToolKind.Hammer && !VillageWindows.AnyOpen;
            if (panel && panel.gameObject.activeSelf != show) panel.gameObject.SetActive(show);
            if (!show) return;
            BlockCatalog catalog = world.catalog;
            PlayerBag bag = player.Bag;
            bool plans = Build.Plans;
            BlockType chosen = Build.Block;
            Mouse mouse = Mouse.current;
            Vector2 pointer = mouse != null ? mouse.position.ReadValue() : new Vector2(-1f, -1f);
            bool Over(RectTransform rect) => rect && rect.gameObject.activeInHierarchy && RectTransformUtility.RectangleContainsScreenPoint(rect, pointer, null);
            string hover = null;
            bool click = mouse != null && mouse.leftButton.wasPressedThisFrame && !player.InputLocked;
            System.Action act = null;

            for (int i = 0; i < tabs.Length; i++)
            {
                bool isPlans = i == categories.Length, used = i <= categories.Length;
                BlockType face = used && !isPlans ? catalog.First(categories[i]) : null;
                Sprite icon = isPlans ? (catalog.blueprints.Length > 0 ? catalog.blueprints[0].icon : null) : face?.icon;
                used &= isPlans ? catalog.blueprints.Length > 0 : face != null;
                bool on = isPlans ? plans : !plans && chosen != null && chosen.category == categories[i];
                Paint(tabs[i], icon, used, on, true);
                if (!used || !Over(tabs[i])) continue;
                hover = isPlans ? Lang.T("ui.plans") : CategoryName(categories[i]);
                BuildCategory tab = isPlans ? default : categories[i];
                act = isPlans ? (System.Action)(() => Build.SelectPlans()) : () => Build.SelectCategory(tab);
            }

            List<string> designs = plans || chosen == null ? null : catalog.Designs(chosen.category);
            for (int i = 0; i < cards.Length; i++)
            {
                if (plans)
                {
                    bool used = i < catalog.blueprints.Length;
                    Paint(cards[i], used ? catalog.blueprints[i].icon : null, used, Build.Index == i, used && Affords(bag, catalog.Cost(catalog.blueprints[i])));
                    if (!used || !Over(cards[i])) continue;
                    hover = Lang.T("plan." + catalog.blueprints[i].id);
                    int index = i;
                    act = () => Build.Select(true, index);
                }
                else
                {
                    bool used = designs != null && i < designs.Count;
                    // Each design shown in the material in hand when it comes in it.
                    BlockType shown = used ? catalog.Variant(designs[i], chosen.material) ?? catalog.Variant(designs[i], null) : null;
                    used &= shown != null;
                    Paint(cards[i], shown?.icon, used, used && shown.design == chosen.design, used && Affords(bag, BlockCatalog.Cost(shown)));
                    if (!used || !Over(cards[i])) continue;
                    hover = catalog.Name(shown);
                    string design = shown.design;
                    act = () => Build.SelectDesign(design);
                }
            }

            List<BlockType> variants = plans || chosen == null ? null : catalog.Variants(chosen.design);
            for (int i = 0; i < swatches.Length; i++)
            {
                bool used = variants != null && i < variants.Count;
                BlockType variant = used ? variants[i] : null;
                Paint(swatches[i], variant?.icon, used, used && variant == chosen, used && Affords(bag, BlockCatalog.Cost(variant)));
                if (!used || !Over(swatches[i])) continue;
                hover = Lang.T("material." + variant.material);
                string made = variant.material;
                act = () => Build.SelectMaterial(made);
            }

            Lang.Show(heading, hover ?? (plans ? Lang.T("ui.plans") : chosen != null ? CategoryName(chosen.category) : ""));
            Lang.Show(materialName, plans || chosen == null || string.IsNullOrEmpty(chosen.material) ? "" : Lang.F("build.material", Lang.T("material." + chosen.material)));
            Lang.Show(chosenName, Build.Name());
            string cost = "";
            foreach (var pair in Build.Cost())
            {
                int have = bag ? bag.Count(pair.Key) : 0;
                cost += (cost.Length > 0 ? "\n" : "") + (have >= pair.Value ? "<color=#5E9A4A>" : "<color=#B5543C>") + Items.Name(pair.Key, null) + "  " + have + " / " + pair.Value + "</color>";
            }
            Lang.Show(chosenCost, cost);
            Lang.Show(keys, Lang.T("build.keys"));
            if (click && act != null) act();
        }
        static bool Affords(PlayerBag bag, Dictionary<string, int> cost)
        {
            if (!bag) return false;
            foreach (var pair in cost) if (bag.Count(pair.Key) < pair.Value) return false;
            return true;
        }
        void Paint(RectTransform card, Sprite icon, bool used, bool chosen, bool affordable)
        {
            if (!card) return;
            if (card.gameObject.activeSelf != used) card.gameObject.SetActive(used);
            if (!used) return;
            var face = card.GetComponent<Image>();
            if (face) face.sprite = chosen ? cardChosen : cardSprite;
            var picture = card.Find("Icon")?.GetComponent<Image>();
            if (picture) { picture.sprite = icon; picture.color = affordable ? Color.white : new Color(1f, 1f, 1f, .55f); }
        }
    }
}
