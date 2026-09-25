using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace CozyQuest
{
    /// <summary>The hammer's palette, down the left of the screen while the hammer is in hand: a card for every block and
    /// every plan, the chosen one lit, those the bag cannot pay for dimmed. Below them, the chosen one's name and what it
    /// costs. Clicking a card chooses it; {Pattern} does the same one at a time.</summary>
    public sealed class BuildPanel : MonoBehaviour
    {
        public RectTransform panel;
        public RectTransform[] blockCards = new RectTransform[0], planCards = new RectTransform[0];
        public Text chosenName, chosenCost, keys;
        public Sprite cardSprite, cardChosen;
        public VillagePlayer player;
        BuildTool build;
        PlayerToolbelt belt;
        BuildTool Build => build ? build : build = player ? player.GetComponent<BuildTool>() : null;
        PlayerToolbelt Belt => belt ? belt : belt = player ? player.GetComponent<PlayerToolbelt>() : null;
        public bool Showing => panel && panel.gameObject.activeSelf;

        void LateUpdate()
        {
            BuildWorld world = BuildWorld.Active;
            bool show = world && world.catalog && Build && Belt && Belt.Holding(ToolKind.Hammer) && player.InHand == ToolKind.Hammer && !VillageWindows.AnyOpen;
            if (panel && panel.gameObject.activeSelf != show) panel.gameObject.SetActive(show);
            if (!show) return;
            BlockCatalog catalog = world.catalog;
            PlayerBag bag = player.Bag;
            for (int i = 0; i < blockCards.Length; i++)
                Paint(blockCards[i], i < catalog.blocks.Length ? catalog.blocks[i].icon : null, i < catalog.blocks.Length,
                    !Build.Plans && Build.Index == i, i < catalog.blocks.Length && Affords(bag, BlockCatalog.Cost(catalog.blocks[i])));
            for (int i = 0; i < planCards.Length; i++)
                Paint(planCards[i], i < catalog.blueprints.Length ? catalog.blueprints[i].icon : null, i < catalog.blueprints.Length,
                    Build.Plans && Build.Index == i, i < catalog.blueprints.Length && Affords(bag, catalog.Cost(catalog.blueprints[i])));
            Lang.Show(chosenName, Build.Name());
            string cost = "";
            foreach (var pair in Build.Cost())
            {
                int have = bag ? bag.Count(pair.Key) : 0;
                cost += (cost.Length > 0 ? "\n" : "") + (have >= pair.Value ? "<color=#5E9A4A>" : "<color=#B5543C>") + Items.Name(pair.Key, null) + "  " + have + " / " + pair.Value + "</color>";
            }
            Lang.Show(chosenCost, cost);
            Lang.Show(keys, Lang.T("build.keys"));
            Click();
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
            if (picture) { picture.sprite = icon; picture.color = affordable ? Color.white : new Color(1f, 1f, 1f, .4f); }
        }
        void Click()
        {
            Mouse mouse = Mouse.current;
            if (mouse == null || !mouse.leftButton.wasPressedThisFrame || player.InputLocked) return;
            Vector2 at = mouse.position.ReadValue();
            bool Over(RectTransform rect) => rect && rect.gameObject.activeInHierarchy && RectTransformUtility.RectangleContainsScreenPoint(rect, at, null);
            for (int i = 0; i < blockCards.Length; i++) if (Over(blockCards[i])) { Build.Select(false, i); return; }
            for (int i = 0; i < planCards.Length; i++) if (Over(planCards[i])) { Build.Select(true, i); return; }
        }
    }
}
