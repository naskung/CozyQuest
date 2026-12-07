using System;
using System.Collections.Generic;
using UnityEngine;

namespace CozyQuest
{
    /// <summary>Where a piece of clothing is worn.</summary>
    public enum Garment { Hat, Face, Shirt, Pants, Shoes, Gloves, Bag }
    /// <summary>What a face item covers. Glasses and a mouth cover can be worn together; a mask covers both.</summary>
    public enum FaceCover { None, Eyes, Mouth, Whole }

    [Serializable]
    public sealed class WardrobeItem
    {
        public string id;
        public string title;
        public Garment garment;
        public FaceCover face;
        public Sprite icon;
        [Tooltip("One mesh for each body part this item dresses. A part left empty keeps what it has.")]
        public Mesh torso, sleeve, forearm, hand, hips, leg, shin, shoe, head, bag, strap;
        [Header("On the imported adventurer (AnimatedWanderer)")]
        [Tooltip("Parts of the adventurer this item shows, by name (a hood, a helmet, a knight's body…). The other parts of the "
            + "same kind hide; with none named, the adventurer's own part shows.")] public string[] puppetParts = new string[0];
        [Tooltip("Swatches of the adventurer's own atlas this item repaints (0 skin, 1 hair, 8 and 9 tunic and trim, 15 trousers, "
            + "19 boots, 21 gloves), and the colour of each.")] public int[] puppetCells = new int[0];
        public Color[] puppetColours = new Color[0];
        [Tooltip("Shown on the adventurer only: the hand-made wanderer keeps what it had.")] public bool puppetOnly;
        [Header("Bags")]
        [Tooltip("Backpack slots this bag gives.")] public int slots;
        [Tooltip("How many things it holds altogether.")] public int capacity;
        [Tooltip("How far the bag stands off the back, so a tool slung over it sits on top.")] public float depth;
    }

    /// <summary>Every piece of clothing, hat, face item and bag the wanderer can put on.</summary>
    [CreateAssetMenu(menuName = "CozyQuest/Wardrobe")]
    public sealed class WardrobeCatalog : ScriptableObject
    {
        public WardrobeItem[] items = Array.Empty<WardrobeItem>();
        [Tooltip("The hand when no gloves are worn.")] public Mesh bareHand;
        public WardrobeItem Find(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            foreach (WardrobeItem item in items) if (item.id == id) return item;
            return null;
        }
        public List<WardrobeItem> For(Garment garment)
        {
            var found = new List<WardrobeItem>();
            foreach (WardrobeItem item in items) if (item.garment == garment) found.Add(item);
            return found;
        }
    }
}
