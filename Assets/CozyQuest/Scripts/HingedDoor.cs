using UnityEngine;

namespace CozyQuest
{
    // A door that swings on its own hinge. E opens or shuts it; the character then walks through the
    // opening under their own feet. Nothing here moves the player.
    public sealed class HingedDoor : MonoBehaviour, IInteractable
    {
        public Transform leaf;
        [TextArea] public string openPrompt = "Press E to open the door";
        [TextArea] public string shutPrompt = "Press E to close the door";
        public float openAngle = 96f;
        public float swingTime = .45f;
        public bool IsOpen { get; private set; }
        float swing;
        float shutYaw;
        public string Prompt => IsOpen ? shutPrompt : openPrompt;
        public bool CanInteract(VillagePlayer player) => player;
        // The latch and creak as it opens; the thud only when the leaf actually meets the frame.
        public void Interact(VillagePlayer player)
        {
            IsOpen = !IsOpen;
            if (IsOpen) VillageSounds.Play(Sfx.DoorOpen);
        }
        void Awake() { if (leaf) shutYaw = leaf.localEulerAngles.y; }
        void Update()
        {
            float target = IsOpen ? 1f : 0f;
            if (!leaf || Mathf.Approximately(swing, target)) return;
            float before = swing;
            swing = Mathf.MoveTowards(swing, target, Time.deltaTime / Mathf.Max(swingTime, .01f));
            if (before > 0f && swing <= 0f) VillageSounds.Play(Sfx.DoorClose);
            leaf.localRotation = Quaternion.Euler(0f, shutYaw + openAngle * Mathf.SmoothStep(0f, 1f, swing), 0f);
        }
    }
}
