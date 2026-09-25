using System.Collections.Generic;
using UnityEngine;

namespace CozyQuest
{
    /// <summary>The village order board gives crops and gathered materials a purpose. One order is active at a time:
    /// bring the requested stack to the market, receive coins, and a new order is posted. It deliberately has a short
    /// loop before shops and NPCs are added, so the existing farming and gathering systems become useful now.</summary>
    public sealed class MarketOrders : MonoBehaviour, IInteractable
    {
        public static MarketOrders Active { get; private set; }
        [SerializeField] int completed;
        [SerializeField] string requiredItem;
        [SerializeField] bool requiresCrop;
        [SerializeField] int amount;
        [SerializeField] int reward;

        public int Completed => completed;
        public string RequiredItem => requiredItem;
        public bool RequiresCrop => requiresCrop;
        public int Amount => amount;
        public int Reward => reward;
        public string ItemName => requiresCrop ? Items.CropName(requiredItem, Items.Crops) : Items.Name(requiredItem, Items.Crops);
        public string Summary => Lang.F("market.order", ItemName, amount, reward);
        public string Prompt => Lang.F("market.prompt", ItemName, Delivered, amount, reward);

        public int Delivered
        {
            get
            {
                PlayerBag bag = FindAnyObjectByType<VillagePlayer>()?.Bag;
                return CountMatching(bag);
            }
        }

        void Awake()
        {
            Active = this;
        }

        void Start()
        {
            EnsureOrder();
        }

        void OnDisable()
        {
            if (Active == this) Active = null;
        }

        public bool CanInteract(VillagePlayer player) => player != null && !string.IsNullOrEmpty(requiredItem);

        public void Interact(VillagePlayer player)
        {
            if (!player) return;
            EnsureOrder();
            PlayerBag bag = player.Bag;
            PlayerWallet wallet = player.GetComponent<PlayerWallet>();
            if (!bag || !wallet) return;
            int delivered = CountMatching(bag);
            if (delivered < amount)
            {
                player.GetComponent<PlayerToolbelt>()?.Say(Lang.F("market.need", ItemName, amount - delivered));
                VillageSounds.Play(Sfx.Bump, .35f);
                return;
            }

            TakeMatching(bag, amount);
            wallet.Earn(reward);
            player.GetComponent<PlayerToolbelt>()?.Say(Lang.F("market.done", ItemName, reward));
            VillageSounds.Play(Sfx.BagRustle, .75f, 1.15f);
            completed++;
            CreateOrder();
        }

        public void Restore(int savedCompleted, string item, bool crop, int requiredAmount, int savedReward)
        {
            completed = Mathf.Max(0, savedCompleted);
            requiredItem = item;
            requiresCrop = crop;
            amount = requiredAmount;
            reward = savedReward;
            EnsureOrder();
        }

        void EnsureOrder()
        {
            if (string.IsNullOrEmpty(requiredItem) || amount <= 0 || reward <= 0) CreateOrder();
        }

        void CreateOrder()
        {
            // Every fourth order uses a basic building material. The others cycle through the crop catalogue so all
            // kinds of seed can eventually be useful without a hard-coded list of a hundred crop names.
            if (completed % 4 == 3)
            {
                requiresCrop = false;
                requiredItem = (completed / 4) % 2 == 0 ? Items.Wood : Items.Fibre;
                amount = 5 + Mathf.Min(completed / 4, 3) * 2;
                reward = amount * 4;
                return;
            }

            CropCatalog crops = Items.Crops;
            CropType crop = null;
            if (crops != null && crops.crops != null && crops.crops.Length > 0)
            {
                int index = completed == 0 ? 0 : Mathf.Abs(completed * 17 + 11) % crops.crops.Length;
                crop = crops.crops[index];
            }
            requiresCrop = true;
            requiredItem = crop != null ? crop.id : CropCatalog.Default;
            amount = completed == 0 ? 4 : 4 + Mathf.Min(completed / 3, 3);
            reward = amount * 6 + Mathf.RoundToInt((crop != null ? crop.growDays : 2f) * 2f);
        }

        int CountMatching(PlayerBag bag)
        {
            if (!bag) return 0;
            int total = 0;
            foreach (string key in bag.Kinds)
            {
                if (requiresCrop)
                {
                    if (Items.IsCrop(key, out string crop, out _) && crop == requiredItem) total += bag.Count(key);
                }
                else if (key == requiredItem) total += bag.Count(key);
            }
            return total;
        }

        void TakeMatching(PlayerBag bag, int count)
        {
            // Graded crop stacks are separate bag keys. Taking them in bag order preserves the player's stack order and
            // leaves partial stacks intact when an order is smaller than what they carry.
            var keys = new List<string>(bag.Kinds);
            foreach (string key in keys)
            {
                bool match = requiresCrop ? Items.IsCrop(key, out string crop, out _) && crop == requiredItem : key == requiredItem;
                if (!match || count <= 0) continue;
                int take = Mathf.Min(count, bag.Count(key));
                if (bag.Take(key, take)) count -= take;
            }
        }
    }
}
