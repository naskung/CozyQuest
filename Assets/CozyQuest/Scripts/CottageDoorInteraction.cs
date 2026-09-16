using UnityEngine;

namespace CozyQuest
{
    [RequireComponent(typeof(Collider))]
    public sealed class CottageDoorInteraction : MonoBehaviour, IInteractable
    {
        [TextArea] public string prompt = "Press E to enter the cottage";
        public Vector3 destination;
        public bool entersCottage;
        public CottageDoorInteraction returnDoor;
        public CottageCutaway cutaway;
        public string Prompt => prompt;
        public bool CanInteract(VillagePlayer player) => player != null;
        public void Interact(VillagePlayer player)
        {
            if (cutaway)
            {
                if (entersCottage) cutaway.Enter(player, destination);
                else cutaway.Leave(player, destination);
            }
            else player.TeleportTo(destination);
        }
        void Reset()
        {
            var trigger = GetComponent<Collider>();
            trigger.isTrigger = true;
        }
    }
}
