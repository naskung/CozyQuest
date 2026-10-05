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
        [Header("Jump")]
        [Tooltip("Downward pull while rising, in m/s².")]
        public float gravity = 24f;
        [Tooltip("Extra pull on the way down, so a jump hangs at the top and lands with weight.")]
        public float fallGravityScale = 1.6f;
        public float maxFallSpeed = 30f;
        [Tooltip("Launch speed of the first jump in m/s. 7.5 with gravity 24 clears about 1.2 m.")]
        public float jumpForce = 7.5f;
        [Tooltip("Launch speed of each jump made in the air.")]
        public float doubleJumpForce = 6.5f;
        public int airJumps = 1;
        [Tooltip("A jump still counts this long after walking off an edge.")]
        public float coyoteTime = .12f;
        [Tooltip("A jump pressed this long before landing fires on touchdown.")]
        public float jumpBuffer = .15f;
        [Header("Footstep sound")]
        public FootstepSoundSettings footstepSound = new FootstepSoundSettings();
        public Vector3 PlanarVelocity { get; private set; }
        /// <summary>How fast the wanderer is getting on the way they are going, smoothed: what the legs and the footsteps
        /// follow. Pushing into a crate or a wall, what they slide along it or jiggle against it is no stride (Manas,
        /// 2026-10-02: "walking into things it should stop, but it keeps running on the spot").</summary>
        public float StrideSpeed { get; private set; }
        float strideRaw;
        public int FootstepCount => walkAnimation == null ? 0 : walkAnimation.FootstepCount;
        public float GaitAmount => walkAnimation == null ? 0 : walkAnimation.GaitAmount;
        public float RecoilAmount => walkAnimation == null ? 0 : walkAnimation.RecoilAmount;
        public float ToolActionAmount => walkAnimation == null ? 0f : walkAnimation.ToolActionAmount;
        public bool Carrying { get => walkAnimation != null && walkAnimation.Carrying; set { if (walkAnimation != null) walkAnimation.Carrying = value; } }
        public ToolKind CarriedTool { get => walkAnimation != null ? walkAnimation.CarriedKind : ToolKind.Hoe; set { if (walkAnimation != null) walkAnimation.CarriedKind = value; } }
        /// <summary>What is in the right hand right now; null for empty hands.</summary>
        public ToolKind? InHand => walkAnimation?.InHand;
        public bool Switching => walkAnimation != null && walkAnimation.Switching;
        /// <summary>Fishing: the rod held out over the water; tension from a fish on the line.</summary>
        public bool Fishing { get => walkAnimation != null && walkAnimation.Fishing; set { if (walkAnimation != null) walkAnimation.Fishing = value; } }
        public float Tension { get => walkAnimation != null ? walkAnimation.Tension : 0f; set { if (walkAnimation != null) walkAnimation.Tension = value; } }
        /// <summary>The watering can is tipped and water is running from it.</summary>
        public bool Pouring => walkAnimation != null && walkAnimation.Pouring;
        public Vector3 GripOnTool => walkAnimation != null ? walkAnimation.GripOnTool : VillageWalkAnimation.ToolGripPoint;
        public float ToolScale => walkAnimation != null ? walkAnimation.ToolScale : 1f;
        public bool PickingUp => walkAnimation != null && walkAnimation.PickingUp;
        public bool PickupLeft => walkAnimation != null && walkAnimation.PickupLeft;
        public float PickupBow => walkAnimation != null ? walkAnimation.PickupBow : 0f;
        public Vector3 PickupItem => walkAnimation != null ? walkAnimation.PickupItem : transform.position;
        public float PickupClock => walkAnimation != null ? walkAnimation.PickupClock : 0f;
        public int PickupTicket => walkAnimation != null ? walkAnimation.PickupTicket : 0;
        public Vector3 PickupPalm => walkAnimation != null ? walkAnimation.PickupPalm : transform.position;
        /// <summary>Where a thing being picked up rides: the hand that is drawn (the imported adventurer's, which reaches for
        /// the hand-built palm), else the hand-built palm itself.</summary>
        public Vector3 HoldingPalm => PickingUp && ShownPalm.HasValue ? ShownPalm.Value : PickupPalm;
        /// <summary>The drawn hand while it picks something up; set each frame by AnimatedWanderer, null when it is not shown.</summary>
        public Vector3? ShownPalm { get; set; }
        public ToolKind? PickupKind => walkAnimation?.PickupKind;
        Quaternion? turnTo;
        public bool InputLocked { get; private set; }
        public bool Grounded { get; private set; } = true;
        public float VerticalSpeed => fallSpeed;
        public int AirJumpsLeft { get; private set; }
        CharacterController controller;
        InputAction move;
        InputAction reset;
        InputAction run;
        InputAction jump;
        Vector3 spawn;
        Vector3 velocity;
        float fallSpeed;
        float coyoteLeft;
        float bufferLeft;
        bool wasBlocked;
        VillageWalkAnimation walkAnimation;
        VillageCamera follow;
        public PlayerInteractor Interactor { get; private set; }
        public PlayerBag Bag { get; private set; }
        public PlayerWallet Wallet { get; private set; }
        /// <summary>A way to walk (world space, flat) given by an outside driver instead of the keys: the game bridge
        /// (GameBridge) walking the wanderer for an assistant. Null leaves it to the keys.</summary>
        public Vector3? Autopilot { get; set; }
        public bool AutopilotRun { get; set; }

        void Awake()
        {
            controller = GetComponent<CharacterController>();
            Interactor = GetComponent<PlayerInteractor>();
            Bag = GetComponent<PlayerBag>();
            Wallet = GetComponent<PlayerWallet>();
            spawn = transform.position;
            follow = view ? view.GetComponent<VillageCamera>() : null;
            walkAnimation = new VillageWalkAnimation(model, transform, footstepSound, () => { if (follow) follow.Footfall(RunAmount); });
            // The first set of keys follows Settings; the arrow keys always walk too.
            move = new InputAction("Move", InputActionType.Value);
            move.AddCompositeBinding("2DVector").With("Up", VillageKeys.Path(Control.Forward)).With("Down", VillageKeys.Path(Control.Back))
                .With("Left", VillageKeys.Path(Control.Left)).With("Right", VillageKeys.Path(Control.Right));
            move.AddCompositeBinding("2DVector").With("Up", "<Keyboard>/upArrow").With("Down", "<Keyboard>/downArrow")
                .With("Left", "<Keyboard>/leftArrow").With("Right", "<Keyboard>/rightArrow");
            VillageKeys.Follow(move, 1, Control.Forward); VillageKeys.Follow(move, 2, Control.Back);
            VillageKeys.Follow(move, 3, Control.Left); VillageKeys.Follow(move, 4, Control.Right);
            run = VillageKeys.Button("Run", Control.Run, "<Keyboard>/rightShift");
            reset = VillageKeys.Button("Return home", Control.Home);
            jump = VillageKeys.Button("Jump", Control.Jump);
        }
        void OnEnable() { move.Enable(); reset.Enable(); run.Enable(); jump.Enable(); }
        void OnDisable() { move.Disable(); reset.Disable(); run.Disable(); jump.Disable(); velocity = PlanarVelocity = Vector3.zero; strideRaw = StrideSpeed = 0f; }
        void OnDestroy() { move?.Dispose(); reset?.Dispose(); run?.Dispose(); jump?.Dispose(); walkAnimation?.Dispose(); }
        void Update()
        {
            if (Seated)
            {
                // Any step, a jump or going home gets up again.
                if (!InputLocked && (Steering.sqrMagnitude > .1f || jump.WasPressedThisFrame() || reset.WasPressedThisFrame())) Homestead.Stand(null);
                else { walkAnimation?.Tick(0f, speed, runSpeed, Vector3.zero, true, false, Time.deltaTime); Posed?.Invoke(); return; }
            }
            if ((!InputLocked && reset.WasPressedThisFrame()) || transform.position.y < -5f) ReturnHome();
            // Bent down picking something up, the wanderer stays put.
            bool still = InputLocked || PickingUp;
            if (!still && jump.WasPressedThisFrame()) Jump();
            Move(still ? Vector2.zero : Steering, Time.deltaTime, !still && (run.IsPressed() || Autopilot.HasValue && AutopilotRun));
            Posed?.Invoke();
        }
        // The keys, or the autopilot's way turned into the same screen-relative input (see Move).
        Vector2 Steering
        {
            get
            {
                if (!Autopilot.HasValue) return move.ReadValue<Vector2>();
                Vector3 forward = view ? Vector3.ProjectOnPlane(view.forward, Vector3.up).normalized : Vector3.forward;
                Vector3 right = Vector3.Cross(Vector3.up, forward), way = Autopilot.Value;
                return Vector2.ClampMagnitude(new Vector2(Vector3.Dot(way, right), Vector3.Dot(way, forward)), 1f);
            }
        }
        /// <summary>The body has been posed for this frame in play (not when a check steps Move by hand): an animated body
        /// shown in its place (AnimatedWanderer) puts the tool back in its own hand at once.</summary>
        public event System.Action Posed;
        // A second player's input source can drive its own instance of this motor later.
        public void Move(Vector2 input, float deltaTime, bool running = false)
        {
            if (deltaTime <= 0f) return;
            input = Vector2.ClampMagnitude(input, 1f);
            Vector3 forward = view ? Vector3.ProjectOnPlane(view.forward, Vector3.up).normalized : Vector3.forward;
            Vector3 right = Vector3.Cross(Vector3.up, forward);
            Vector3 direction = forward * input.y + right * input.x;
            Vector3 previousVelocity = velocity;
            float targetSpeed = (running ? Mathf.Max(speed, runSpeed) : speed) * PlayerBuffs.Speed(transform.position);
            Vector3 desiredVelocity = direction * targetSpeed;
            float changeRate = desiredVelocity.magnitude < velocity.magnitude ? braking : acceleration;
            velocity = Vector3.MoveTowards(velocity, desiredVelocity, changeRate * deltaTime);
            float pull = fallSpeed > 0f ? gravity : gravity * fallGravityScale;
            fallSpeed = Grounded && fallSpeed < 0f ? -2f : Mathf.Max(fallSpeed - pull * deltaTime, -maxFallSpeed);
            TryJump(deltaTime);
            float landingSpeed = fallSpeed;
            Vector3 beforeMove = transform.position;
            CollisionFlags contacts = controller.Move((velocity + Vector3.up * fallSpeed) * deltaTime);
            PlanarVelocity = Vector3.ProjectOnPlane(transform.position - beforeMove, Vector3.up) / deltaTime;
            float progress = direction.sqrMagnitude > .01f ? Vector3.Dot(PlanarVelocity, direction.normalized) : PlanarVelocity.magnitude;
            strideRaw = Mathf.Lerp(strideRaw, progress, 1f - Mathf.Exp(-deltaTime / .08f));
            StrideSpeed = Mathf.Max(0f, strideRaw);
            bool grounded = fallSpeed <= 0f && (controller.isGrounded || (contacts & CollisionFlags.Below) != 0);
            if ((contacts & CollisionFlags.Above) != 0 && fallSpeed > 0f) fallSpeed = 0f;
            if (grounded && !Grounded && landingSpeed < -4f) { walkAnimation?.Land(Mathf.Clamp01(-landingSpeed / 14f)); Landed?.Invoke(-landingSpeed); }
            Grounded = grounded;
            if (grounded) { coyoteLeft = coyoteTime; AirJumpsLeft = airJumps; }
            bool blocked = (contacts & CollisionFlags.Sides) != 0 && velocity.magnitude > .01f
                && Vector3.Dot(PlanarVelocity, velocity.normalized) < velocity.magnitude * .55f;
            if (blocked && !wasBlocked) walkAnimation?.Bump(Mathf.Clamp01(velocity.magnitude / Mathf.Max(speed, runSpeed)));
            if (blocked) wasBlocked = true;
            else if (input.sqrMagnitude < .01f || PlanarVelocity.magnitude > .3f) wasBlocked = false;
            // Match internal momentum to the resolved motion, preventing a surge off obstacles.
            if (blocked) velocity = PlanarVelocity;
            Vector3 facing = direction.sqrMagnitude > .01f ? direction : velocity;
            if (direction.sqrMagnitude > .01f) turnTo = null;
            // Through a weapon's move the wanderer keeps facing where it was aimed (PlayerCombat), walking or not.
            if (model && Time.time < faceUntil)
                model.rotation = Quaternion.Slerp(model.rotation, faceHeld, 1f - Mathf.Exp(-30f * deltaTime));
            else if (model && facing.sqrMagnitude > .01f)
                model.rotation = Quaternion.Slerp(model.rotation, Quaternion.LookRotation(facing), 1f - Mathf.Exp(-14f * deltaTime));
            else if (model && turnTo.HasValue)
                model.rotation = Quaternion.Slerp(model.rotation, turnTo.Value, 1f - Mathf.Exp(-14f * deltaTime));
            Vector3 localAcceleration = model ? model.InverseTransformDirection((velocity - previousVelocity) / deltaTime) : Vector3.zero;
            walkAnimation?.Tick(grounded ? StrideSpeed : 0f, speed, runSpeed, localAcceleration, grounded, blocked, deltaTime);
        }
        Quaternion faceHeld = Quaternion.identity; float faceUntil;
        /// <summary>Turns at once to face a point and keeps facing it for so many seconds (a weapon's move, PlayerCombat).</summary>
        public void FaceToward(Vector3 point, float seconds)
        {
            Vector3 toward = Vector3.ProjectOnPlane(point - transform.position, Vector3.up);
            if (toward.sqrMagnitude < .01f || !model) return;
            faceHeld = Quaternion.LookRotation(toward);
            model.rotation = faceHeld;
            faceUntil = Time.time + seconds;
            // Standing still after the move, the wanderer keeps this way, not one turned to before (a pick-up's).
            turnTo = null;
        }
        /// <summary>Queues a jump. It fires now if it can, or on touchdown if that comes within the buffer.</summary>
        public void Jump() => bufferLeft = jumpBuffer;
        // Ground first (including the coyote window after an edge), then any air jumps left.
        void TryJump(float deltaTime)
        {
            bool fromGround = Grounded || coyoteLeft > 0f;
            if (bufferLeft > 0f && (fromGround || AirJumpsLeft > 0))
            {
                if (fromGround) fallSpeed = jumpForce;
                else { fallSpeed = doubleJumpForce; AirJumpsLeft--; }
                walkAnimation?.Jump();
                bufferLeft = coyoteLeft = 0f;
                Grounded = false;
                return;
            }
            coyoteLeft -= deltaTime;
            bufferLeft -= deltaTime;
        }
        public void ReturnHome()
        {
            BuildWorld world = BuildWorld.Active;
            TeleportTo(world != null && world.HasHome ? world.HomeSpawn : spawn);
        }
        /// <summary>Touched down from a fall or a jump, at this speed (m/s): a hard landing hurts (PlayerVitals).</summary>
        public event System.Action<float> Landed;
        /// <summary>A tool swing, pour or sowing has begun (an animated body plays its own clip for it).</summary>
        public event System.Action<ToolKind> ToolAction;
        /// <summary>The wanderer has bent down to pick something up.</summary>
        public event System.Action PickedUp;
        public void PlayToolAction(ToolKind kind)
        {
            walkAnimation?.UseTool(kind);
            ToolAction?.Invoke(kind);
        }
        public void SetInHand(ToolKind? kind) => walkAnimation?.SetInHand(kind);
        /// <summary>Turns to face a thing on the ground and bends down for it; see VillageWalkAnimation.PickUp.
        /// The wanderer stands still until it is done.</summary>
        public int PickUp(Vector3 item, Transform stashAt, Vector3 grab, ToolKind? toolToStash)
        {
            Vector3 toward = Vector3.ProjectOnPlane(item - transform.position, Vector3.up);
            if (toward.sqrMagnitude > .01f) turnTo = Quaternion.LookRotation(toward);
            PickedUp?.Invoke();
            return walkAnimation != null ? walkAnimation.PickUp(item, stashAt, grab, toolToStash) : 0;
        }
        public void FinishPickup() => walkAnimation?.FinishPickup();
        public void FinishSwitch() => walkAnimation?.FinishSwitch();
        /// <summary>Puts one tool back where it rides on the body and fetches another; see VillageWalkAnimation.SwitchTool.</summary>
        public void SwitchTool(ToolKind? from, Transform fromAt, Vector3 fromGrab, ToolKind? to, Transform toAt, Vector3 toGrab)
            => walkAnimation?.SwitchTool(from, fromAt, fromGrab, to, toAt, toGrab);
        public void SetInputLocked(bool locked)
        {
            InputLocked = locked;
            if (locked) { velocity = PlanarVelocity = Vector3.zero; strideRaw = StrideSpeed = 0f; bufferLeft = 0f; }
        }
        /// <summary>Sitting on a seat of the homestead's, hips on it.</summary>
        public bool Seated { get; private set; }
        Vector3 rise;
        /// <summary>Sits with the hips at a seat's top, facing the way given; getting up puts the wanderer back where
        /// they stood.</summary>
        public void Sit(Vector3 seat, Quaternion facing)
        {
            if (Seated) Stand();
            rise = transform.position;
            Seated = true;
            controller.enabled = false;
            velocity = PlanarVelocity = Vector3.zero; strideRaw = StrideSpeed = 0f; fallSpeed = 0f;
            transform.position = seat - facing * Vector3.forward * .1f + Vector3.up * (VillageWalkAnimation.SeatedHip - VillageWalkAnimation.HipHeight);
            if (model) model.rotation = facing;
            turnTo = null;
            if (walkAnimation != null) walkAnimation.Seated = true;
        }
        public void Stand()
        {
            if (!Seated) return;
            Seated = false;
            transform.position = rise;
            controller.enabled = true;
            if (walkAnimation != null) walkAnimation.Seated = false;
        }
        public void TeleportTo(Vector3 position)
        {
            if (Seated) Stand();
            // The ground there is loaded first, wherever in the world it is.
            WorldStreamer.Active?.Prepare(position);
            controller.enabled = false;
            transform.position = position;
            controller.enabled = true;
            fallSpeed = bufferLeft = 0f;
            Grounded = true; coyoteLeft = coyoteTime; AirJumpsLeft = airJumps;
            velocity = PlanarVelocity = Vector3.zero; strideRaw = StrideSpeed = 0f;
            wasBlocked = false;
            walkAnimation?.Reset();
        }
    }
}
