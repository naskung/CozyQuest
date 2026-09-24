using UnityEngine;
using UnityEngine.InputSystem;

namespace CozyQuest
{
    [RequireComponent(typeof(VillagePlayer))]
    public sealed class PlayerInteractor : MonoBehaviour
    {
        public float range = 2f;
        readonly Collider[] nearby = new Collider[16];
        InputAction interact;
        VillagePlayer player;
        VillageHud hud;
        IInteractable current;
        string shown = string.Empty;

        void Awake()
        {
            player = GetComponent<VillagePlayer>();
            hud = Object.FindAnyObjectByType<VillageHud>();
            interact = VillageKeys.Button("Interact", Control.Use);
            interact.performed += OnInteract;
        }
        void OnEnable() => interact.Enable();
        void OnDisable() { interact.Disable(); SetCurrent(null); }
        void OnDestroy() { interact.performed -= OnInteract; interact.Dispose(); }
        void Update()
        {
            // With a window open over the game, nothing in the world offers itself.
            if (VillageWindows.AnyOpen) { SetCurrent(null); return; }
            FindNearest();
        }
        void OnInteract(InputAction.CallbackContext _) { if (current != null && !player.InputLocked && !VillageKeys.Listening) current.Interact(player); }
        void FindNearest()
        {
            int count = Physics.OverlapSphereNonAlloc(transform.position + Vector3.up, range, nearby, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide);
            IInteractable closest = null;
            float closestDistance = float.MaxValue;
            for (int i = 0; i < count; i++)
            {
                var candidate = nearby[i].GetComponentInParent(typeof(IInteractable)) as IInteractable;
                if (candidate == null || !candidate.CanInteract(player)) continue;
                float distance = (nearby[i].ClosestPoint(transform.position) - transform.position).sqrMagnitude;
                if (distance < closestDistance) { closest = candidate; closestDistance = distance; }
            }
            SetCurrent(closest);
        }
        void SetCurrent(IInteractable next)
        {
            // The prompt is re-read every frame, so a door that swings open can say so at once.
            string prompt = next == null ? string.Empty : next.Prompt;
            if (ReferenceEquals(current, next) && prompt == shown) return;
            current = next;
            shown = prompt;
            if (!hud) hud = Object.FindAnyObjectByType<VillageHud>();
            if (hud) hud.SetInteraction(prompt);
        }
    }
}
