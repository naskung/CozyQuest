namespace CozyQuest
{
    public interface IInteractable
    {
        string Prompt { get; }
        bool CanInteract(VillagePlayer player);
        void Interact(VillagePlayer player);
    }
}
