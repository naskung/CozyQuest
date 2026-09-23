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
