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
                if (can == null) return "The village well  ·  bring a watering can to fill";
                if (can.amount >= PlayerToolbelt.CanCapacity) return "The watering can is full  ·  " + can.amount + "/" + PlayerToolbelt.CanCapacity;
                return "Press {Use} to fill the watering can  ·  " + can.amount + "/" + PlayerToolbelt.CanCapacity;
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
            if (can == null) { belt?.Say("You need a watering can to carry water."); return; }
            if (can.amount >= PlayerToolbelt.CanCapacity) { belt.Say("The watering can is already full."); return; }
            belt.FillCan();
        }
    }
}
