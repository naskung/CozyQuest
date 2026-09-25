using UnityEngine;

namespace CozyQuest
{
    /// <summary>The village well: {Use} beside it fills the watering can from the bucket. So does using the can itself
    /// while standing at the well.</summary>
    public sealed class VillageWell : MonoBehaviour, IInteractable
    {
        PlayerToolbelt belt;
        public string Prompt
        {
            get
            {
                ToolStack can = belt ? belt.Can : null;
                if (can == null) return Lang.T("well.no_can");
                if (can.amount >= PlayerToolbelt.CanCapacity) return Lang.F("well.full", can.amount, PlayerToolbelt.CanCapacity);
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
            if (can == null) { belt?.Say(Lang.T("well.need_can")); return; }
            if (can.amount >= PlayerToolbelt.CanCapacity) { belt.Say(Lang.T("well.already_full")); return; }
            belt.FillCan();
        }
    }
}
