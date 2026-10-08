using System.Collections.Generic;
using UnityEngine;

namespace CozyQuest
{
    // What the wanderer is carrying home. One running count per kind, in the order they were first picked.
    public sealed class PlayerBag : MonoBehaviour
    {
        public int capacity = 99;
        readonly List<string> order = new List<string>();
        readonly Dictionary<string, int> held = new Dictionary<string, int>();
        public event System.Action Changed;
        /// <summary>Something came into the bag, and how many (not while a save is being put back): the pickup feed.</summary>
        public event System.Action<string, int> Added;
        /// <summary>While true (loading a save), what comes in is not announced.</summary>
        public bool Quiet { get; set; }
        public int Total { get; private set; }
        public int Space => Mathf.Max(0, capacity - Total);
        public IReadOnlyList<string> Kinds => order;
        public int Count(string item) => held.TryGetValue(item, out int amount) ? amount : 0;

        // Backpack stacks stay in a deliberate player-controlled order for the inventory screen.
        public bool SwapRows(int first, int second)
        {
            if (first < 0 || second < 0 || first >= order.Count || second >= order.Count || first == second) return false;
            string item = order[first];
            order[first] = order[second];
            order[second] = item;
            Changed?.Invoke();
            return true;
        }

        // Returns how many actually fitted, which is nothing at all once the satchel is full.
        public int Add(string item, int amount)
        {
            amount = Mathf.Min(amount, Space);
            if (string.IsNullOrEmpty(item) || amount <= 0) return 0;
            if (!held.ContainsKey(item)) order.Add(item);
            held[item] = Count(item) + amount;
            Total += amount;
            Changed?.Invoke();
            if (!Quiet) Added?.Invoke(item, amount);
            return amount;
        }
        /// <summary>Empties the bag, for loading a save.</summary>
        public void Clear() { order.Clear(); held.Clear(); Total = 0; Changed?.Invoke(); }
        public bool Take(string item, int amount)
        {
            if (amount <= 0 || Count(item) < amount) return false;
            held[item] -= amount;
            Total -= amount;
            if (held[item] == 0) { held.Remove(item); order.Remove(item); }
            Changed?.Invoke();
            return true;
        }
    }
}
