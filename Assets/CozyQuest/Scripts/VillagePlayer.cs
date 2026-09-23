using UnityEngine;
using UnityEngine.InputSystem;

namespace CozyQuest
{
    [RequireComponent(typeof(CharacterController))]
    public sealed class VillagePlayer : MonoBehaviour
    {
        public Transform view;
        public Transform model;
        public float speed = 4.5f;
        public float runSpeed = 7.5f;
        public float RunAmount => Mathf.InverseLerp(speed, Mathf.Max(speed + .01f, runSpeed), PlanarVelocity.magnitude);
        public float acceleration = 24f;
        public float braking = 30f;
        [Header("Footstep sound")]
        public FootstepSoundSettings footstepSound = new FootstepSoundSettings();
        public Vector3 PlanarVelocity { get; private set; }
        public int FootstepCount => walkAnimation == null ? 0 : walkAnimation.FootstepCount;
        public float GaitAmount => walkAnimation == null ? 0 : walkAnimation.GaitAmount;
        public float RecoilAmount => walkAnimation == null ? 0 : walkAnimation.RecoilAmount;
        public float ToolActionAmount => walkAnimation == null ? 0f : walkAnimation.ToolActionAmount;
        public bool Carrying { get => walkAnimation != null && walkAnimation.Carrying; set { if (walkAnimation != null) walkAnimation.Carrying = value; } }
        public bool InputLocked { get; private set; }
        CharacterController controller;
        InputAction move;
        InputAction reset;
        InputAction run;
        Vector3 spawn;
        Vector3 velocity;
        float fallSpeed;
        bool wasBlocked;
        VillageWalkAnimation walkAnimation;
        VillageCamera follow;
        public PlayerInteractor Interactor { get; private set; }
        public PlayerBag Bag { get; private set; }

        void Awake()
        {
            controller = GetComponent<CharacterController>();
            Interactor = GetComponent<PlayerInteractor>();
            Bag = GetComponent<PlayerBag>();
            spawn = transform.position;
            follow = view ? view.GetComponent<VillageCamera>() : null;
            walkAnimation = new VillageWalkAnimation(model, transform, footstepSound, () => { if (follow) follow.Footfall(RunAmount); });
            move = new InputAction("Move", InputActionType.Value);
            move.AddCompositeBinding("2DVector").With("Up", "<Keyboard>/w").With("Down", "<Keyboard>/s")
                .With("Left", "<Keyboard>/a").With("Right", "<Keyboard>/d");
            move.AddCompositeBinding("2DVector").With("Up", "<Keyboard>/upArrow").With("Down", "<Keyboard>/downArrow")
                .With("Left", "<Keyboard>/leftArrow").With("Right", "<Keyboard>/rightArrow");
            run = new InputAction("Run", InputActionType.Button);
            run.AddBinding("<Keyboard>/leftShift");
            run.AddBinding("<Keyboard>/rightShift");
            reset = new InputAction("Return home", InputActionType.Button, "<Keyboard>/r");
        }
        void OnEnable() { move.Enable(); reset.Enable(); run.Enable(); }
        void OnDisable() { move.Disable(); reset.Disable(); run.Disable(); velocity = PlanarVelocity = Vector3.zero; }
        void OnDestroy() { move?.Dispose(); reset?.Dispose(); run?.Dispose(); walkAnimation?.Dispose(); }
        void Update()
        {
            if (reset.WasPressedThisFrame() || transform.position.y < -5f) ReturnHome();
            Move(InputLocked ? Vector2.zero : move.ReadValue<Vector2>(), Time.deltaTime, !InputLocked && run.IsPressed());
        }
        // A second player's input source can drive its own instance of this motor later.
        public void Move(Vector2 input, float deltaTime, bool running = false)
        {
            if (deltaTime <= 0f) return;
            input = Vector2.ClampMagnitude(input, 1f);
            Vector3 forward = view ? Vector3.ProjectOnPlane(view.forward, Vector3.up).normalized : Vector3.forward;
            Vector3 right = Vector3.Cross(Vector3.up, forward);
            Vector3 direction = forward * input.y + right * input.x;
            Vector3 previousVelocity = velocity;
            float targetSpeed = running ? Mathf.Max(speed, runSpeed) : speed;
            Vector3 desiredVelocity = direction * targetSpeed;
            float changeRate = desiredVelocity.magnitude < velocity.magnitude ? braking : acceleration;
            velocity = Vector3.MoveTowards(velocity, desiredVelocity, changeRate * deltaTime);
            fallSpeed = controller.isGrounded && fallSpeed < 0f ? -2f : Mathf.Max(fallSpeed - 24f * deltaTime, -30f);
            Vector3 beforeMove = transform.position;
            CollisionFlags contacts = controller.Move((velocity + Vector3.up * fallSpeed) * deltaTime);
            PlanarVelocity = Vector3.ProjectOnPlane(transform.position - beforeMove, Vector3.up) / deltaTime;
            bool grounded = controller.isGrounded || (contacts & CollisionFlags.Below) != 0;
            bool blocked = (contacts & CollisionFlags.Sides) != 0 && velocity.magnitude > .01f
                && Vector3.Dot(PlanarVelocity, velocity.normalized) < velocity.magnitude * .55f;
            if (blocked && !wasBlocked) walkAnimation?.Bump(Mathf.Clamp01(velocity.magnitude / Mathf.Max(speed, runSpeed)));
            if (blocked) wasBlocked = true;
            else if (input.sqrMagnitude < .01f || PlanarVelocity.magnitude > .3f) wasBlocked = false;
            // Match internal momentum to the resolved motion, preventing a surge off obstacles.
            if (blocked) velocity = PlanarVelocity;
            Vector3 facing = direction.sqrMagnitude > .01f ? direction : velocity;
            if (model && facing.sqrMagnitude > .01f)
                model.rotation = Quaternion.Slerp(model.rotation, Quaternion.LookRotation(facing), 1f - Mathf.Exp(-14f * deltaTime));
            Vector3 localAcceleration = model ? model.InverseTransformDirection((velocity - previousVelocity) / deltaTime) : Vector3.zero;
            walkAnimation?.Tick(grounded ? PlanarVelocity.magnitude : 0f, speed, runSpeed, localAcceleration, grounded, blocked, deltaTime);
        }
        public void ReturnHome()
        {
            TeleportTo(spawn);
        }
        public void PlayToolAction(ToolKind kind)
        {
            walkAnimation?.UseTool(kind);
        }
        public void SetInputLocked(bool locked)
        {
            InputLocked = locked;
            if (locked) velocity = PlanarVelocity = Vector3.zero;
        }
        public void TeleportTo(Vector3 position)
        {
            controller.enabled = false;
            transform.position = position;
            controller.enabled = true;
            fallSpeed = 0f;
            velocity = PlanarVelocity = Vector3.zero;
            wasBlocked = false;
            walkAnimation?.Reset();
        }
    }
}
