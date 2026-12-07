using System.Collections.Generic;
using UnityEngine;

namespace CozyQuest
{
    /// <summary>What there is to make things with: the bag, and every store within reach (six metres, or a supply
    /// depot's or kitchen cupboard's own reach). Crafting and stations take from the bag first, then the stores, and
    /// the lowest quality first.</summary>
    public sealed class Stock
    {
        readonly PlayerBag bag;
        readonly List<StoreBox> boxes = new List<StoreBox>();
        Stock(PlayerBag bag) { this.bag = bag; }
        public static Stock Round(PlayerBag bag, Vector3 at)
        {
            var stock = new Stock(bag);
            foreach (FurnitureInstance store in FurnitureWorld.StoresNear(at)) stock.boxes.Add(store.state.box);
            return stock;
        }
        public static Stock Bag(PlayerBag bag) => new Stock(bag);
        public bool FromStores => boxes.Count > 0;
        IEnumerable<string> Keys()
        {
            if (bag) foreach (string key in bag.Kinds) yield return key;
            foreach (StoreBox box in boxes) foreach (string key in box.keys) yield return key;
        }
        public int Count(string key)
        {
            int total = bag ? bag.Count(key) : 0;
            foreach (StoreBox box in boxes) total += box.Count(key);
            return total;
        }
        public int Have(Ingredient need)
        {
            int total = 0;
            var seen = new HashSet<string>();
            foreach (string key in Keys()) if (seen.Add(key) && need.Takes(key)) total += Count(key);
            return total;
        }
        public bool Has(Ingredient[] needs, int times = 1)
        {
            foreach (Ingredient need in needs) if (Have(need) < need.count * times) return false;
            return true;
        }
        /// <summary>Takes so many of what a need asks for; returns the keys taken, one per item.</summary>
        public List<string> Take(Ingredient need, int times = 1)
        {
            var taken = new List<string>();
            var keys = new List<string>();
            foreach (string key in Keys()) if (need.Takes(key) && !keys.Contains(key)) keys.Add(key);
            keys.Sort((a, b) => Items.Stars(a).CompareTo(Items.Stars(b)));
            int left = need.count * times;
            foreach (string key in keys)
            {
                if (left <= 0) break;
                int fromBag = bag ? Mathf.Min(left, bag.Count(key)) : 0;
                if (fromBag > 0 && bag.Take(key, fromBag)) { left -= fromBag; for (int i = 0; i < fromBag; i++) taken.Add(key); }
                foreach (StoreBox box in boxes)
                {
                    if (left <= 0) break;
                    int fromBox = Mathf.Min(left, box.Count(key));
                    if (fromBox > 0 && box.Take(key, fromBox)) { left -= fromBox; for (int i = 0; i < fromBox; i++) taken.Add(key); }
                }
            }
            return taken;
        }
        public List<string> TakeAll(Ingredient[] needs, int times = 1)
        {
            var taken = new List<string>();
            foreach (Ingredient need in needs) taken.AddRange(Take(need, times));
            return taken;
        }
    }
}
