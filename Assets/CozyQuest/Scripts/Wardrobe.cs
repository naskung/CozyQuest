using System;
using UnityEngine;

namespace CozyQuest
{
    /// <summary>What the wanderer is wearing, and dressing the model to match. A bigger bag gives more backpack
    /// slots; glasses and a mouth cover can be worn together, while a mask covers the whole face.</summary>
    [RequireComponent(typeof(VillagePlayer))]
    public sealed class Wardrobe : MonoBehaviour
    {
        public WardrobeCatalog catalog;
        [Header("Worn (item ids; empty is nothing)")]
        public string hat = "straw-hat";
        public string eyes, mouth, mask;
        public string shirt = "work-shirt", pants = "brown-trousers", shoes = "work-boots", gloves;
        public string bag = "satchel";
        public const int DefaultSlots = 12, DefaultCapacity = 99;
        /// <summary>Where a tool slung across the back sits, before the bag pushes it further out.</summary>
        public const float BackHolsterZ = -.15f;
        public event Action Changed;

        public WardrobeItem Item(string id) => catalog ? catalog.Find(id) : null;
        public WardrobeItem Bag => Item(bag);
        public int BagSlots => Bag != null && Bag.slots > 0 ? Bag.slots : DefaultSlots;
        public int BagCapacity => Bag != null && Bag.capacity > 0 ? Bag.capacity : DefaultCapacity;

        public bool IsWorn(WardrobeItem item) => item != null && Worn(item.garment, item.face) == item.id;
        string Worn(Garment garment, FaceCover face) => garment switch
        {
            Garment.Hat => hat, Garment.Shirt => shirt, Garment.Pants => pants, Garment.Shoes => shoes,
            Garment.Gloves => gloves, Garment.Bag => bag,
            _ => face == FaceCover.Eyes ? eyes : face == FaceCover.Mouth ? mouth : mask,
        };
        /// <summary>Hats, gloves and face items can come off; clothes, shoes and a bag are always worn.</summary>
        public static bool CanGoWithout(Garment garment) => garment == Garment.Hat || garment == Garment.Gloves || garment == Garment.Face;

        /// <summary>Puts an item on, or takes it off if it is already on and may come off. Returns why not, or null.</summary>
        public string Wear(WardrobeItem item)
        {
            if (item == null) return Lang.T("wear.nothing_to_wear");
            bool worn = IsWorn(item);
            switch (item.garment)
            {
                case Garment.Hat: hat = worn ? "" : item.id; break;
                case Garment.Gloves: gloves = worn ? "" : item.id; break;
                case Garment.Face:
                    // A mask covers the whole face, so it replaces glasses and a mouth cover, and either of them replaces a mask.
                    if (item.face == FaceCover.Whole) { mask = worn ? "" : item.id; if (!worn) eyes = mouth = ""; }
                    else if (item.face == FaceCover.Eyes) { eyes = worn ? "" : item.id; if (!worn) mask = ""; }
                    else { mouth = worn ? "" : item.id; if (!worn) mask = ""; }
                    break;
                case Garment.Shirt: shirt = item.id; break;
                case Garment.Pants: pants = item.id; break;
                case Garment.Shoes: shoes = item.id; break;
                case Garment.Bag:
                    if (worn) return null;
                    string refused = Fits(item);
                    if (refused != null) return refused;
                    bag = item.id;
                    break;
            }
            Apply();
            Changed?.Invoke();
            return null;
        }
        /// <summary>Takes off whatever is worn in a slot that may be left empty.</summary>
        public void TakeOff(Garment garment)
        {
            if (!CanGoWithout(garment)) return;
            if (garment == Garment.Hat) hat = "";
            else if (garment == Garment.Gloves) gloves = "";
            else eyes = mouth = mask = "";
            Apply();
            Changed?.Invoke();
        }
        // A smaller bag is refused while what is carried would not fit in it.
        string Fits(WardrobeItem next)
        {
            var belt = GetComponent<PlayerToolbelt>();
            var satchel = GetComponent<PlayerBag>();
            int slots = next.slots > 0 ? next.slots : DefaultSlots;
            int stacks = satchel ? satchel.Kinds.Count : 0;
            if (belt && (belt.StoredBeyond(slots) || belt.StoredTools + stacks > slots))
                return Lang.F("wear.no_fit", CharacterWindow.Name(next));
            if (satchel && satchel.Total > next.capacity)
                return Lang.F("wear.too_much", CharacterWindow.Name(next));
            return null;
        }

        void Awake() => Apply();
        /// <summary>Dresses the model: each body part takes the mesh of whatever is worn over it. The shirt and the
        /// trousers are skinned, one mesh each on the Tunic and the Hips, bending with the arm and leg bones.</summary>
        public void Apply()
        {
            var player = GetComponent<VillagePlayer>();
            if (!catalog || !player || !player.model) return;
            WardrobeItem top = Item(shirt), legs = Item(pants), feet = Item(shoes), hands = Item(gloves), carried = Bag;
            foreach (Transform part in player.model.GetComponentsInChildren<Transform>(true))
            {
                switch (part.name)
                {
                    case "Tunic": Dress(part, top?.torso); break;
                    case "Sleeve": Dress(part, top?.sleeve); break;
                    case "Forearm": Dress(part, top?.forearm); break;
                    case "Hand": Dress(part, hands != null ? hands.hand : catalog.bareHand); break;
                    case "Hips": Dress(part, legs?.hips); break;
                    case "Boot": Dress(part, legs?.leg); break;
                    case "Shin": Dress(part, legs?.shin); break;
                    case "Shoe": Dress(part, feet?.shoe); break;
                    case "Head hat": Show(part, Item(hat)?.head); break;
                    case "Head glasses": Show(part, Item(eyes)?.head); break;
                    case "Head mouth": Show(part, Item(mouth)?.head); break;
                    case "Head mask": Show(part, Item(mask)?.head); break;
                    case "Satchel": Dress(part, carried?.bag); break;
                    case "Bag strap": Show(part, carried?.strap); break;
                    case "Holster back":
                        Vector3 at = part.localPosition; at.z = BackHolsterZ - (carried != null ? carried.depth : .12f);
                        part.localPosition = at; break;
                }
            }
            var bagHold = GetComponent<PlayerBag>();
            if (bagHold) bagHold.capacity = BagCapacity;
            // The imported adventurer, when it is what shows, is dressed from the same choices.
            var animated = GetComponent<AnimatedWanderer>();
            if (animated) animated.Dress(this);
        }
        static void Dress(Transform part, Mesh mesh)
        {
            if (!mesh) return;
            var filter = part.GetComponent<MeshFilter>();
            if (filter) filter.sharedMesh = mesh;
            var skin = part.GetComponent<SkinnedMeshRenderer>();
            if (skin) skin.sharedMesh = mesh;
        }
        /// <summary>The mesh a part is drawn with, rigid or skinned.</summary>
        public static Mesh Drawn(Transform part)
        {
            if (!part) return null;
            var skin = part.GetComponent<SkinnedMeshRenderer>();
            if (skin) return skin.sharedMesh;
            var filter = part.GetComponent<MeshFilter>();
            return filter ? filter.sharedMesh : null;
        }
        // Put away entirely when nothing is worn there, so an empty slot costs no draw call.
        static void Show(Transform part, Mesh mesh)
        {
            var filter = part.GetComponent<MeshFilter>();
            if (filter && mesh) filter.sharedMesh = mesh;
            part.gameObject.SetActive(mesh);
        }
    }
}
