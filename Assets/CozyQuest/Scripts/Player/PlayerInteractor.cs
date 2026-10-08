using UnityEngine;
using UnityEngine.InputSystem;

namespace CozyQuest
{
    [RequireComponent(typeof(VillagePlayer))]
    public sealed class PlayerInteractor : MonoBehaviour
    {
        public float range = 2f;
        // Room for everything round a busy spot (a market stall's solid boxes, a counter, a lamp) as well as what can be used,
        // so the thing to use is never crowded out of the list.
        readonly Collider[] nearby = new Collider[96];
        InputAction interact;
        VillagePlayer player;
        VillageHud hud;
        IInteractable current;
        string shown = string.Empty;
        /// <summary>How long {Use} is held on something that can be picked up (a placed furnishing) before it is.</summary>
        public const float HoldTime = .55f;
        IHoldable holding;
        float heldFor;
        /// <summary>Something was used (false) or picked up by holding {Use} (true): an animated body plays a gesture for it.</summary>
        public event System.Action<IInteractable, bool> Used;
        /// <summary>What {Use} would use now: the nearest thing in reach that offers itself, or null.</summary>
        public IInteractable Current => current;
        /// <summary>How far through a hold it is, 0 to 1, for the prompt.</summary>
        public float Held => holding != null ? Mathf.Clamp01(heldFor / HoldTime) : 0f;

        void Awake()
        {
            player = GetComponent<VillagePlayer>();
            hud = Object.FindAnyObjectByType<VillageHud>();
            interact = VillageKeys.Button("Interact", Control.Use);
            interact.performed += OnInteract;
            interact.canceled += OnRelease;
        }
        void OnEnable() => interact.Enable();
        void OnDisable() { interact.Disable(); SetCurrent(null); }
        void OnDestroy() { interact.performed -= OnInteract; interact.canceled -= OnRelease; interact.Dispose(); }
        void Update()
        {
            // Holding {Use} on a furnishing picks it up; letting go sooner uses it.
            if (holding != null)
            {
                heldFor += Time.deltaTime;
                if (heldFor >= HoldTime)
                {
                    IHoldable held = holding; holding = null;
                    if (held.CanHold(player)) { held.Hold(player); Used?.Invoke(held as IInteractable, true); }
                }
            }
            // With a window open over the game, nothing in the world offers itself.
            if (VillageWindows.AnyOpen) { SetCurrent(null); return; }
            if (player.Seated) { SetCurrent(null); return; }
            FindNearest();
        }
        void OnInteract(InputAction.CallbackContext _)
        {
            if (player.InputLocked || VillageKeys.Listening) return;
            // Seated, {Use} gets up again.
            if (player.Seated) { Homestead.Stand(null); return; }
            if (current == null) return;
            if (current is IHoldable holdable) { holding = holdable; heldFor = 0f; return; }
            Use(current);
        }
        /// <summary>Uses a thing, as {Use} does.</summary>
        public void Use(IInteractable target)
        {
            if (target == null) return;
            target.Interact(player);
            Used?.Invoke(target, false);
        }
        void OnRelease(InputAction.CallbackContext _)
        {
            if (holding == null) return;
            IHoldable released = holding; holding = null;
            if (released is IInteractable use && ReferenceEquals(use, current) && !player.InputLocked) { use.Interact(player); Used?.Invoke(use, false); }
        }
        void FindNearest()
        {
            int count = Physics.OverlapSphereNonAlloc(transform.position + Vector3.up, range, nearby, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide);
            IInteractable closest = null;
            float closestDistance = float.MaxValue;
            for (int i = 0; i < count; i++)
            {
                var candidate = nearby[i].GetComponentInParent(typeof(IInteractable)) as IInteractable;
                if (candidate == null || !candidate.CanInteract(player)) continue;
                // Not through a floor or a ceiling: what is reached is from just below the feet to a little over the head
                // (the bed upstairs is not slept in from the room below).
                float rise = nearby[i].ClosestPoint(transform.position + Vector3.up).y - transform.position.y;
                if (rise < -.6f || rise > 2.2f) continue;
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
