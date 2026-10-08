using System;
using System.Collections.Generic;
using UnityEngine;

namespace CozyQuest
{
    /// <summary>Shows the wanderer as an imported, animated character (a CC0 KayKit adventurer, see
    /// Documentation/FREE_CHARACTER_ASSETS.md). The hand-built rig still runs underneath, unseen, for everything the game
    /// measures (tool timing, reach, picking up, the checks); this drives the puppet's Animator from the wanderer's state,
    /// dresses it from the wardrobe, and puts the held tool, and the tools that ride on the body, on the puppet's own
    /// bones. Turned off (or `show` false), the hand-built wanderer shows again.</summary>
    [DefaultExecutionOrder(-20)]
    public sealed class AnimatedWanderer : MonoBehaviour
    {
        /// <summary>A part of the puppet the wardrobe shows or hides: a head, a hat, a body, arms, legs or a cape.</summary>
        [Serializable]
        public sealed class Part
        {
            public string name;
            public GameObject go;
            [Tooltip("Painted from the adventurer's own atlas, so the wardrobe's colours repaint it.")] public bool ownAtlas;
        }
        public Animator animator;
        [Tooltip("The puppet's root, its right hand slot, chest and hips.")] public Transform puppet, rightHand, chest, hips;
        [Tooltip("The hand-built body's renderers, hidden while the puppet shows.")] public Renderer[] handBuilt = new Renderer[0];
        [Tooltip("The puppet's renderers.")] public Renderer[] puppetRenderers = new Renderer[0];
        public bool show = true;
        [Header("Dressing")]
        public Part[] parts = new Part[0];
        [Tooltip("The mean brightness of each of the 32 swatches of the adventurer's own atlas (linear).")] public float[] swatchLight = new float[32];
        [Tooltip("The hands with no gloves on.")] public Color bareHands = new Color(.94f, .69f, .55f);
        [Tooltip("Where hats, glasses and masks made for the hand-made head are worn: on the puppet's head, scaled to it.")]
        public MeshFilter hatWear, eyesWear, mouthWear, maskWear;
        [Tooltip("Where a bag made for the hand-made back is worn (the chest), and a belt pouch (the hips).")] public MeshFilter bagWear, pouchWear;
        [Header("Where the carried tools ride, in the puppet's chest and hips space")]
        public Vector3 backAt; public Quaternion backTurn = Quaternion.identity;
        public Vector3 beltAt; public Quaternion beltTurn = Quaternion.identity;
        [Tooltip("How far the puppet is lifted while seated, so its hips rest on the seat the hand-built hips were placed on.")]
        public float seatLift;
        [Header("Reaching (laid over the animation)")]
        [Tooltip("The arms' upper and lower bones, and the left hand slot, for reaching to where a tool rides and down to a thing.")]
        public Transform rightUpper, rightFore, leftUpper, leftFore, leftHand;
        [Tooltip("The spine, bent further over a thing being picked up than the pack's pick-up bends it, so the short arms reach it.")]
        public Transform spine;
        [Tooltip("How far, in degrees, the spine bends over at the bottom of a pick-up and turns to bring the picking shoulder "
            + "forward; how far ahead the bent-over hands reach without leaning, and the most the body leans in beyond that (metres).")]
        public float pickupBend = 45f, pickupTwist = 25f, pickupNear = .6f, pickupLean = .4f;
        /// <summary>How far the arm has gone over to reaching, and how far the reaching hand is from where it reaches for
        /// (for the checks).</summary>
        public float Reaching { get; private set; }
        public float ReachGap { get; private set; }
        /// <summary>The adventurer's own head, body and legs, shown when nothing worn names another.</summary>
        public const string OwnHead = "Rogue_Head";
        static readonly string[] OwnBody = { "Rogue_Body", "Rogue_ArmLeft", "Rogue_ArmRight" }, OwnLegs = { "Rogue_LegLeft", "Rogue_LegRight" };
        /// <summary>Swatches of the adventurer's own atlas: the gloves (for bare hands).</summary>
        public const int GloveSwatch = 21;
        /// <summary>The actions the Animator knows, by tool; then the weapons' moves (Weapons), each its own clip.</summary>
        public enum Act { None, Dig, Chop, Swipe, Hammer, Use, Cast, PickUp, Interact, Slash, Stab, Heavy, Hurt,
            SliceAcross, Hack, Bash, Hurl, Cleave, Spin, Whirl, Thrust, DualSlash, DualStab, DualChop, PunchA, PunchB, Kick, Shoot, Loose, Bolt, Blast, Nova }
        /// <summary>Whether an action is a weapon's (or the fists') move.</summary>
        public static bool Attack(Act act) => act is Act.Slash or Act.Stab or Act.Heavy || act >= Act.SliceAcross;
        public static Act ActionFor(ToolKind kind) => kind switch
        {
            ToolKind.Weapon => Act.Slash,
            ToolKind.Hoe or ToolKind.Shovel or ToolKind.Pickaxe => Act.Dig,
            ToolKind.Axe => Act.Chop,
            ToolKind.Sickle or ToolKind.BugNet => Act.Swipe,
            ToolKind.Hammer => Act.Hammer,
            ToolKind.FishingRod => Act.Cast,
            _ => Act.Use,
        };
        public static readonly int SpeedId = Animator.StringToHash("Speed"), AirborneId = Animator.StringToHash("Airborne"), SeatedId = Animator.StringToHash("Seated"),
            FishingId = Animator.StringToHash("Fishing"), ActionId = Animator.StringToHash("Action"), ActId = Animator.StringToHash("Act"), ActionTag = Animator.StringToHash("Action");
        public bool Showing => enabled && show && animator;
        /// <summary>The last action started, for the checks.</summary>
        public Act LastAct { get; private set; }
        /// <summary>How far the held tool has gone over from being carried to following the hand through a swing.</summary>
        public float SwingHold { get; private set; }
        VillagePlayer player;
        PlayerToolbelt belt;
        Wardrobe wardrobe;
        PlayerInteractor interactor;
        Vector3 reachTo;
        bool reachLeft;
        Transform grip;
        MaterialPropertyBlock block;
        float airborne, seat, lean;
        Vector3 leanTowards = Vector3.zero;

        PlayerVitals vitals;
        void Awake()
        {
            player = GetComponent<VillagePlayer>();
            belt = GetComponent<PlayerToolbelt>();
            wardrobe = GetComponent<Wardrobe>();
            interactor = GetComponent<PlayerInteractor>();
            if (player && player.model)
                foreach (Transform t in player.model.GetComponentsInChildren<Transform>(true)) if (t.name == VillageWalkAnimation.GripName) grip = t;
        }
        void OnEnable()
        {
            if (!player) Awake();
            if (player) { player.ToolAction += Play; player.PickedUp += PickUp; player.Posed += Posed; }
            if (interactor) interactor.Used += Used;
            vitals = GetComponent<PlayerVitals>();
            if (vitals) vitals.Harmed += Hurt;
            Apply();
            Dress(wardrobe);
        }
        void OnDisable()
        {
            if (player) { player.ToolAction -= Play; player.PickedUp -= PickUp; player.Posed -= Posed; player.ShownPalm = null; }
            if (interactor) interactor.Used -= Used;
            if (vitals) vitals.Harmed -= Hurt;
            foreach (Renderer r in handBuilt) if (r) r.enabled = true;
            foreach (Renderer r in puppetRenderers) if (r) r.enabled = false;
            SeedPouch(true);
        }
        /// <summary>Shows the puppet or the hand-built body, as `show` says.</summary>
        public void Apply()
        {
            bool on = Showing;
            foreach (Renderer r in handBuilt) if (r) r.enabled = !on;
            foreach (Renderer r in puppetRenderers) if (r) r.enabled = on;
            if (animator) animator.enabled = on;
            if (player && !on) player.ShownPalm = null;
            // The seed pouch hangs on a strap made for the hand-built body; the puppet goes without it.
            SeedPouch(!on);
        }
        void SeedPouch(bool on)
        {
            if (belt && belt.seedHolster) foreach (Renderer r in belt.seedHolster.GetComponentsInChildren<Renderer>(true)) r.enabled = on;
        }

        // ---- Dressing, from what the wardrobe says is worn.
        /// <summary>Shows the parts the worn things name (the adventurer's own where none do), repaints its own atlas in
        /// the worn colours, and puts on the hats, glasses, masks and bags made for the hand-made wanderer, scaled to fit.</summary>
        public void Dress(Wardrobe from)
        {
            if (!from || parts == null) return;
            WardrobeItem hat = from.Item(from.hat), eyes = from.Item(from.eyes), mouth = from.Item(from.mouth), mask = from.Item(from.mask),
                shirt = from.Item(from.shirt), pants = from.Item(from.pants), shoes = from.Item(from.shoes), gloves = from.Item(from.gloves), bag = from.Bag;
            var worn = new[]{ hat, eyes, mouth, mask, shirt, pants, shoes, gloves, bag };
            var shown = new HashSet<string>();
            foreach (WardrobeItem item in worn) if (item?.puppetParts != null) shown.UnionWith(item.puppetParts);
            bool Named(string kind) { foreach (string n in shown) if (n.Contains(kind)) return true; return false; }
            if (!Named("_Head")) shown.Add(OwnHead);
            if (!Named("_Body")) shown.UnionWith(OwnBody);
            if (!Named("_Leg")) shown.UnionWith(OwnLegs);
            foreach (Part part in parts) if (part != null && part.go) part.go.SetActive(shown.Contains(part.name));

            var paint = new Vector4[32];
            if (gloves == null) Paint(paint, GloveSwatch, bareHands);
            foreach (WardrobeItem item in new[]{ shirt, pants, shoes, gloves })
                if (item?.puppetCells != null) for (int i = 0; i < item.puppetCells.Length && i < item.puppetColours.Length; i++) Paint(paint, item.puppetCells[i], item.puppetColours[i]);
            block ??= new MaterialPropertyBlock();
            block.Clear();
            block.SetVectorArray("_Swatch", paint);
            block.SetFloatArray("_SwatchLight", swatchLight != null && swatchLight.Length == 32 ? swatchLight : new float[32]);
            foreach (Part part in parts)
                if (part != null && part.go && part.ownAtlas) foreach (Renderer r in part.go.GetComponentsInChildren<Renderer>(true)) r.SetPropertyBlock(block);

            bool ownHat = hat != null && (hat.puppetParts == null || hat.puppetParts.Length == 0);
            Wear(hatWear, ownHat ? hat.head : null);
            Wear(eyesWear, eyes?.head); Wear(mouthWear, mouth?.head); Wear(maskWear, mask?.head);
            bool pouch = bag != null && bag.depth <= 0f;
            Wear(bagWear, bag != null && !pouch ? bag.bag : null);
            Wear(pouchWear, pouch ? bag.bag : null);
        }
        static void Paint(Vector4[] paint, int cell, Color colour)
        {
            if (cell < 0 || cell >= paint.Length) return;
            Color c = colour.linear;
            paint[cell] = new Vector4(c.r, c.g, c.b, 1f);
        }
        static void Wear(MeshFilter at, Mesh mesh)
        {
            if (!at) return;
            at.sharedMesh = mesh;
            at.gameObject.SetActive(mesh);
        }

        // ---- Actions.
        // A weapon's moves are played by the fight itself (PlayerCombat → Strike), one of its combo at a time.
        void Play(ToolKind kind) { if (kind != ToolKind.Weapon) Trigger(ActionFor(kind)); }
        /// <summary>A weapon's (or the fists') move (PlayerCombat).</summary>
        public void Strike(Act act) => Trigger(act);
        /// <summary>Whether an action is the swing of this tool.</summary>
        static bool Swings(Act act, ToolKind kind) => kind == ToolKind.Weapon ? Attack(act) : act == ActionFor(kind);
        // A flinch when something bites (Monster), unless sitting or fishing.
        void Hurt(float amount) { if (player && !player.Seated && !player.Fishing && amount >= 1f) Trigger(Act.Hurt); }
        void PickUp() => Trigger(Act.PickUp);
        // Using things: a crop is pulled and a furnishing lifted with the pick-up; anything else (a chest, a station, a door,
        // the well, the stall) gets a hand put out to it. A thing picked up off the ground has already started its own
        // pick-up; a seat or a bed has its own pose.
        void Used(IInteractable target, bool held)
        {
            if (!player || player.Seated || player.PickingUp) return;
            Trigger(held || target is FarmPlot ? Act.PickUp : Act.Interact);
        }
        void Trigger(Act act)
        {
            LastAct = act;
            if (!Showing) return;
            animator.SetInteger(ActionId, (int)act);
            animator.SetTrigger(ActId);
        }
        /// <summary>A swing the tool follows the hand through: digging, chopping, swiping and hammering. Pouring, sowing and
        /// casting keep the tool's own angle (the can tips, the rod points), carried in the adventurer's hand.</summary>
        static bool FollowsHand(Act act) => act is Act.Dig or Act.Chop or Act.Swipe or Act.Hammer || Attack(act);
        bool InAction => animator.GetCurrentAnimatorStateInfo(0).tagHash == ActionTag
            || animator.IsInTransition(0) && animator.GetNextAnimatorStateInfo(0).tagHash == ActionTag;
        /// <summary>How a tool lies in the hand slot for a swing. The pack's right-hand weapons have the handle along the
        /// slot's y and the edge towards its -x (the axe it gives the Barbarian). A tool's own leading side is +x for the axe
        /// and hammer (a half turn) and +z for the hoe, sickle, pickaxe, shovel and net (a quarter turn).</summary>
        public static Quaternion SwingTurn(ToolKind kind) => kind is ToolKind.Axe or ToolKind.Hammer or ToolKind.Weapon ? Quaternion.Euler(0f, 180f, 0f) : Quaternion.Euler(0f, -90f, 0f);

        void Update() => Drive(Time.deltaTime);
        void LateUpdate() => Hold(Time.deltaTime);
        /// <summary>Feeds the Animator the wanderer's pace, whether they are in the air, sitting or fishing.</summary>
        public void Drive(float dt)
        {
            if (!Showing || !player) return;
            // A step off a kerb is not a jump: in the air for a moment, or rising or falling fast.
            airborne = player.Grounded || player.Seated ? 0f : airborne + dt;
            bool flying = airborne > .18f || !player.Grounded && Mathf.Abs(player.VerticalSpeed) > 4f;
            animator.SetFloat(SpeedId, player.Grounded ? player.StrideSpeed : 0f, .06f, dt);
            animator.SetBool(AirborneId, flying);
            animator.SetBool(SeatedId, player.Seated);
            animator.SetBool(FishingId, player.Fishing);
        }
        /// <summary>After the Animator: the held tool into the puppet's hand, the carried ones onto its back and belt, and
        /// the puppet lifted onto a seat.</summary>
        public void Hold(float dt)
        {
            if (!Showing) return;
            if (player)
            {
                // Only through the tool's own swing: picking up or reaching for something, it stays as carried.
                ToolKind kind = player.InHand ?? player.CarriedTool;
                bool swinging = Swings(LastAct, kind) && FollowsHand(LastAct) && InAction;
                SwingHold = Mathf.MoveTowards(SwingHold, swinging ? 1f : 0f, dt * 12f);
            }
            seat = Mathf.MoveTowards(seat, player && player.Seated ? 1f : 0f, dt * 5f);
            lean = player && player.PickingUp ? player.PickupBow : Mathf.MoveTowards(lean, 0f, dt * 4f);
            if (player && player.PickingUp && player.model)
            {
                // A thing within the bent-over reach needs no lean; one farther off, as much as it is beyond it.
                Vector3 towards = player.model.InverseTransformDirection(Vector3.ProjectOnPlane(player.PickupItem - player.model.position, Vector3.up));
                towards.y = 0f;
                leanTowards = towards.sqrMagnitude > .01f ? towards.normalized * Mathf.Clamp(towards.magnitude - pickupNear, 0f, pickupLean) : Vector3.zero;
            }
            Lift();
            // Reaching, over the clip: while tools change hands the right hand goes where the hand-built rig's does (to
            // where the tool rides on the back or the belt, and back); picking up, the picking hand goes down to the thing
            // and carries it where the hand-built palm does, so the thing is always in a visible hand.
            if (player && grip)
            {
                bool switching = player.Switching, picking = player.PickingUp;
                if (switching) { reachTo = posed ? posedGrip : grip.position; reachLeft = false; }
                else if (picking)
                {
                    // Down to the thing itself (the hand-built arm is longer, and bends a longer body), a moment on it, then
                    // with the hand-built hand to the bag or to where it rides.
                    float t = player.PickupClock, down = VillageWalkAnimation.ReachTime, held = down + VillageWalkAnimation.HoldTime;
                    float onThing = t < down ? Mathf.SmoothStep(0f, 1f, t / down) : 1f - Mathf.SmoothStep(0f, 1f, (t - held) / .2f);
                    reachTo = Vector3.Lerp(player.PickupPalm, player.PickupItem, onThing); reachLeft = player.PickupLeft;
                }
                Reaching = Mathf.MoveTowards(Reaching, switching || picking ? 1f : 0f, dt * 7f);
                // Bent over the thing as the hand-built body bends, round the model's own left-right line, the picking shoulder
                // turned forward.
                if (picking && spine)
                {
                    float bow = player.PickupBow;
                    spine.rotation = Quaternion.AngleAxis(pickupBend * bow, player.model.right) * Quaternion.AngleAxis(pickupTwist * bow * (player.PickupLeft ? 1f : -1f), player.model.up) * spine.rotation;
                }
                if (Reaching > 0f)
                {
                    Vector3 hint = -player.model.up + player.model.right * (reachLeft ? -.4f : .4f) - player.model.forward * .3f;
                    if (reachLeft) Reach(leftUpper, leftFore, leftHand, reachTo, Reaching, hint);
                    else Reach(rightUpper, rightFore, rightHand, reachTo, Reaching, hint);
                }
                Transform palm = reachLeft ? leftHand : rightHand;
                player.ShownPalm = picking && palm ? palm.position : null;
                ReachGap = Reaching > 0f && palm ? Vector3.Distance(palm.position, reachTo) : 0f;
            }
            Offhand();
            Settle();
            posed = false;
        }
        [Tooltip("The second weapon in the left hand (the twin daggers' other knife), on the puppet's left hand slot, and the weapons that carry it.")]
        public GameObject offhandPiece;
        /// <summary>The second weapon in the left hand, shown while a weapon that has one is in hand.</summary>
        void Offhand()
        {
            if (!offhandPiece) return;
            WeaponType weapon = belt && player && player.InHand == ToolKind.Weapon ? belt.SelectedWeapon : null;
            bool show = weapon?.offhand != null;
            if (offhandPiece.activeSelf != show) offhandPiece.SetActive(show);
        }
        /// <summary>Two bones, upper arm and forearm, turned so the hand slot reaches a point (as far as the arm goes),
        /// the elbow keeping to the side it bends now; blended over the pose by `weight`.</summary>
        static void Reach(Transform upper, Transform fore, Transform end, Vector3 target, float weight, Vector3 hint)
        {
            if (!upper || !fore || !end || weight <= 0f) return;
            Vector3 a = upper.position, b = fore.position, c = end.position;
            float ab = Vector3.Distance(a, b), bc = Vector3.Distance(b, c);
            if (ab < 1e-4f || bc < 1e-4f) return;
            Vector3 toTarget = target - a;
            float d = Mathf.Clamp(toTarget.magnitude, Mathf.Abs(ab - bc) + 1e-3f, ab + bc - 1e-3f);
            Vector3 dir = toTarget.sqrMagnitude > 1e-8f ? toTarget.normalized : (c - a).normalized;
            Vector3 bend = Vector3.ProjectOnPlane(b - a, dir);
            if (bend.sqrMagnitude < 1e-6f) bend = Vector3.ProjectOnPlane(hint, dir);
            bend = bend.sqrMagnitude > 1e-8f ? bend.normalized : Vector3.down;
            float along = (ab * ab - bc * bc + d * d) / (2f * d);
            Vector3 elbow = a + dir * along + bend * Mathf.Sqrt(Mathf.Max(0f, ab * ab - along * along));
            upper.rotation = Quaternion.Slerp(upper.rotation, Quaternion.FromToRotation(b - a, elbow - a) * upper.rotation, weight);
            b = fore.position; c = end.position;
            fore.rotation = Quaternion.Slerp(fore.rotation, Quaternion.FromToRotation(c - b, a + dir * d - b) * fore.rotation, weight);
        }
        // The angle the hand-built rig gave the tool this frame, kept when it posed, before the tool moved to the puppet.
        Quaternion posedTurn;
        Vector3 posedGrip;
        bool posed;
        void Posed()
        {
            if (!grip) return;
            posedTurn = grip.rotation; posedGrip = grip.position; posed = true;
            Settle();
        }
        /// <summary>Puts the tools on the puppet as it stands now: straight after the hand-built rig has posed itself in play,
        /// so everything that reads the tool during the frame (the pour, the cast) finds it in the visible hand, and again
        /// after the Animator.</summary>
        void Settle()
        {
            if (!Showing) return;
            if (grip && rightHand && player)
            {
                // Carried, a tool keeps the angle the hand-built pose gives it (head up and forward at the side, the can hanging,
                // the rod up; going onto the back or the belt, turning to lie as it rides there), only in the adventurer's hand,
                // which reaches where the hand-built one does. Through a swing it turns over to follow the hand, and back after.
                ToolKind kind = player.InHand ?? player.CarriedTool;
                Quaternion carried = posed ? posedTurn : grip.rotation;
                grip.SetPositionAndRotation(rightHand.position, Quaternion.Slerp(carried, rightHand.rotation * SwingTurn(kind), SwingHold));
            }
            if (belt)
            {
                Place(belt.hoeHolster, chest, backAt, backTurn);
                Place(belt.axeHolster, hips, beltAt, beltTurn);
            }
            Lift();
        }
        // Lifted onto a seat, and leaning in over a thing being picked up.
        void Lift()
        {
            if (puppet) puppet.localPosition = Vector3.up * seatLift * seat + leanTowards * lean;
        }
        static void Place(GameObject holster, Transform bone, Vector3 at, Quaternion turn)
        {
            if (holster && bone) holster.transform.SetPositionAndRotation(bone.TransformPoint(at), bone.rotation * turn);
        }
        /// <summary>Steps the puppet by hand, for reviews and checks that step the wanderer without real frames.</summary>
        public void Step(float dt)
        {
            if (!Showing) return;
            Drive(dt);
            animator.Update(dt);
            Hold(dt);
        }
    }
}
