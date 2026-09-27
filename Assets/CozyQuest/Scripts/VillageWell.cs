using UnityEngine;

namespace CozyQuest
{
    /// <summary>The village well: {Use} beside it takes a long drink from the bucket when the wanderer is thirsty, and
    /// fills the watering can when it is not full. So does using the can itself while standing at the well.</summary>
    public sealed class VillageWell : MonoBehaviour, IInteractable
    {
        PlayerToolbelt belt;
        static bool Thirsty => PlayerVitals.Active && PlayerVitals.Active.Water < PlayerVitals.Max - 10f;
        public string Prompt
        {
            get
            {
                ToolStack can = belt ? belt.Can : null;
                bool fill = can != null && can.amount < PlayerToolbelt.CanCapacity;
                if (Thirsty) return fill ? Lang.F("well.drink_fill", can.amount, PlayerToolbelt.CanCapacity) : Lang.T("well.drink");
                if (can == null) return Lang.T("well.no_can");
                if (!fill) return Lang.F("well.full", can.amount, PlayerToolbelt.CanCapacity);
                return Lang.F("well.fill", can.amount, PlayerToolbelt.CanCapacity);
            }
        }
        public bool CanInteract(VillagePlayer player)
        {
            belt = player ? player.GetComponent<PlayerToolbelt>() : null;
            return belt;
        }
        public void Interact(VillagePlayer player)
        {
            if (!belt) belt = player ? player.GetComponent<PlayerToolbelt>() : null;
            ToolStack can = belt ? belt.Can : null;
            bool drank = Thirsty && DrinkingWater.Sip(player, "water.well", 50f);
            if (drank && (can == null || can.amount >= PlayerToolbelt.CanCapacity)) return;
            if (can == null) { belt?.Refuse(Lang.T("well.need_can")); return; }
            if (can.amount >= PlayerToolbelt.CanCapacity) { belt.Refuse(Lang.T("well.already_full")); return; }
            belt.FillCan();
        }
    }
}
