using System;
using UnityEngine;

namespace CozyQuest
{
    /// <summary>Coins carried by this player. The wallet is intentionally separate from the item bag: coins do not
    /// consume a backpack slot and every shop, order board, or future trader can use the same small API.</summary>
    [DisallowMultipleComponent]
    public sealed class PlayerWallet : MonoBehaviour
    {
        public const int StartingCoins = 40;
        [SerializeField] int coins = StartingCoins;
        public int Coins => coins;
        public event Action Changed;

        public void Set(int amount)
        {
            amount = Mathf.Max(0, amount);
            if (coins == amount) return;
            coins = amount;
            Changed?.Invoke();
        }

        public void Earn(int amount)
        {
            if (amount <= 0) return;
            coins += amount;
            Changed?.Invoke();
            Earned?.Invoke(amount);
        }
        /// <summary>Coins came in (a sale, a reward): the pickup feed.</summary>
        public event Action<int> Earned;

        public bool Spend(int amount)
        {
            if (amount < 0 || coins < amount) return false;
            if (amount == 0) return true;
            coins -= amount;
            Changed?.Invoke();
            return true;
        }
    }
}
