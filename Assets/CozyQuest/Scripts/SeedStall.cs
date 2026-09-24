using UnityEngine;

namespace CozyQuest
{
    /// <summary>The market stall's seed boxes: {Use} opens the seed window, where every crop in the catalogue can be
    /// taken by the handful.</summary>
    public sealed class SeedStall : MonoBehaviour, IInteractable
    {
        public SeedWindow window;
        public string Prompt => "Press {Use} to browse the seed stall";
        public bool CanInteract(VillagePlayer player) => player && window && !window.IsOpen;
        public void Interact(VillagePlayer player) { if (window) window.SetOpen(true); }
    }
}
