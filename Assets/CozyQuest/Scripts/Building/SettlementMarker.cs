using UnityEngine;

namespace CozyQuest
{
    /// <summary>A buildable homestead flag. Placing it is not enough to move home accidentally: press Use on a flag to
    /// make it the active settlement. Return Home then goes to the clear tile beside that flag.</summary>
    public sealed class SettlementMarker : MonoBehaviour, IInteractable
    {
        public BuildWorld world;
        public Vector3Int cell;

        public string Prompt => world != null && world.IsHome(cell) ? Lang.T("settlement.current") : Lang.T("settlement.prompt");
        public bool CanInteract(VillagePlayer player) => player != null && world != null && world.Has(cell);

        public void Interact(VillagePlayer player)
        {
            if (!CanInteract(player)) return;
            world.SetHome(cell);
            player.GetComponent<PlayerToolbelt>()?.Notify(Lang.T("settlement.set"));
            VillageSounds.Play(Sfx.Equip, .6f, 1.05f);
        }
    }
}
