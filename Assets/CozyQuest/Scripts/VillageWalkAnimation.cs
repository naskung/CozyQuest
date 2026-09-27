using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace CozyQuest
{
    /// <summary>Procedural pose, footsteps and pooled dust for the wanderer. The body parts are the bones: the rig moves
    /// them, and the skinned shirt and trousers bend with them.</summary>
    public sealed class VillageWalkAnimation : IDisposable
    {
        readonly Transform body;
        readonly Transform chest;
        readonly Transform head;
        readonly Transform owner;
        readonly Transform grip;
        readonly List<Limb> legs = new List<Limb>();
        readonly Arm[] arms = new Arm[2];
        readonly Puff[] dust = new Puff[12];
        readonly Action onFootstep;
        readonly VillageFootstepAudio footsteps;
        readonly Material dustMaterial;
        float phase, weight, idleTime, recoil, lean, runBlend, toolClock = 1f, carry, air, landing;
        ToolKind toolKind;
        bool usingTool;
        // Changing tools: the hand puts the old one back where it rides, then fetches the new one from where it rides.
        ToolKind? inHand, drawKind;
        Transform stowAt, drawAt;
        Vector3 stowGrab, drawGrab;
        float switchClock;
        bool switching;
        // Picking something up: bend down, take it, and put it in the bag or where it rides on the body.
        Transform satchel, pickupStash;
        Vector3 pickupItem, pickupGrab;
        float pickupClock;
        bool pickingUp, pickupLeft;
        int nextPuff;
        /// <summary>Empty node in the right palm. Anything parented to it is held, not carried alongside.</summary>
        public const string GripName = "Right hand grip";
        /// <summary>Where the right fist closes on the handle, in tool space: low down, like holding an axe.</summary>
        public static readonly Vector3 ToolGripPoint = new Vector3(0, .06f, 0);
        /// <summary>Where the left hand joins it for a two-handed swing, right at the end of the handle.</summary>
        public static readonly Vector3 ToolLeftGripPoint = new Vector3(0, -.1f, 0);
        /// <summary>A tool swing, start to finish, and the moment in it when the head strikes.</summary>
        public const float ToolTime = .6f, StrikeAt = .56f;
        /// <summary>Watering takes longer: the can is lifted and tipped, poured while the water runs, and set upright
        /// again. Water leaves the spout from PourStart to PourEnd of it.</summary>
        public const float PourTime = 1.3f, PourStart = .3f, PourEnd = .78f;
        public static float Duration(ToolKind kind) => kind == ToolKind.WateringCan ? PourTime : kind == ToolKind.FishingRod ? CastTime : ToolTime;
        /// <summary>A cast with the rod: back over the shoulder, then forward; the float leaves at StrikeAt.</summary>
        public const float CastTime = .9f;
        /// <summary>Fishing: the rod held out over the water in both hands, bending with the fish while reeling.</summary>
        public bool Fishing { get; set; }
        /// <summary>Sitting: thighs forward along the seat, shins hanging from the knees.</summary>
        public bool Seated { get; set; }
        float seat;
        /// <summary>Where the hips hinge standing, and how far above a seat's top they rest sitting.</summary>
        public const float HipHeight = .88f, SeatedHip = .05f;
        /// <summary>Where the upper body bends and turns, and where the head nods, above the feet.</summary>
        public const float WaistHeight = .96f, NeckHeight = 1.43f;
        public float Tension { get; set; }
        /// <summary>The can is tipped far enough for water to run from the spout.</summary>
        public bool Pouring => usingTool && toolKind == ToolKind.WateringCan && toolClock >= PourStart && toolClock <= PourEnd;
        /// <summary>Putting a tool back on the body, and fetching one from it.</summary>
        public const float StowTime = .3f, DrawTime = .38f;
        /// <summary>What the hand holds right now. During a change this is what is actually in the fist at that moment.</summary>
        public ToolKind? InHand => inHand;
        public bool Switching => switching;
        /// <summary>The point on the held tool that sits in the fist. It slides while a tool is drawn or put away.</summary>
        public Vector3 GripOnTool { get; private set; } = ToolGripPoint;
        /// <summary>How big the tool in the fist is drawn. A tool that rides smaller on the body grows to full size as it
        /// comes out, and shrinks as it goes back.</summary>
        public float ToolScale { get; private set; } = 1f;
        /// <summary>Picking something up: bending down to it, holding it, carrying it to the bag or to where it rides,
        /// and the arm coming back.</summary>
        public const float ReachTime = .36f, HoldTime = .06f, StowAwayTime = .42f, BackTime = .22f;
        public const float PickupTime = ReachTime + HoldTime + StowAwayTime + BackTime;
        public bool PickingUp => pickingUp;
        /// <summary>The left hand is the one picking up (the right holds a tool).</summary>
        public bool PickupLeft => pickingUp && pickupLeft;
        /// <summary>How far the body is bent over a thing being picked up, 0 to 1, and where the thing is.</summary>
        public float PickupBow => Bow();
        public Vector3 PickupItem => pickupItem;
        public float PickupClock => pickupClock;
        /// <summary>Counts pick-ups, so a thing being carried knows when its own pick-up has been cut short.</summary>
        public int PickupTicket { get; private set; }
        /// <summary>The palm doing the picking up, in world space.</summary>
        public Vector3 PickupPalm { get; private set; }
        /// <summary>The tool being carried to where it rides, which stays hidden there until it arrives.</summary>
        public ToolKind? PickupKind { get; private set; }
        /// <summary>Local position that keeps the grip point in the palm for a tool turned by tilt.</summary>
        public static Vector3 ToolHold(Quaternion tilt) => tilt * -ToolGripPoint;
        public int FootstepCount { get; private set; }
        public float GaitAmount => weight;
        public float RecoilAmount => recoil;
        public float ToolActionAmount => usingTool ? 1f - toolClock : 0f;
        /// <summary>A hand closed round a handle barely swings, so the walk pose eases that arm off.</summary>
        public bool Carrying { get; set; }
        /// <summary>Which tool is in the hand; a hoe and an axe are held turned differently.</summary>
        public ToolKind CarriedKind { get; set; }

        sealed class Limb
        {
            public Transform part;
            public Vector3 restPosition;
            public Quaternion restRotation;
            public Vector3 pivot;
            public float side;
            // The lower leg, hinged at the knee.
            public Transform shin;
            public Vector3 shinRest;
            public Quaternion shinRestRotation;
        }
        // Upper arm, forearm and hand, solved together so the hand can reach a point and the elbow bends.
        sealed class Arm
        {
            public Transform upper, fore, hand;
            public Quaternion upperRest, foreRest, handRest;
            public Vector3 shoulder, restHand;
            public float side, upperLength, foreLength, upperCentre, foreCentre;
        }
        sealed class Puff { public Transform part; public Vector3 origin, drift; public float age = 1f; public float scale = 1f; }

        // One key of a tool action, in upper-body space: where the right hand is, which way the handle points
        // from the fist towards the head, which way the blade leads, how the torso turns, and whether the
        // left hand has joined the handle.
        readonly struct Key
        {
            public readonly float at, twist, lean, crouch, hands;
            public readonly Vector3 hand, shaft, blade;
            public readonly bool snap;
            public Key(float at, Vector3 hand, Vector3 shaft, Vector3 blade, float twist, float lean, float crouch, float hands, bool snap = false)
            {
                this.at = at; this.hand = hand; this.shaft = shaft.normalized; this.blade = blade.normalized;
                this.twist = twist; this.lean = lean; this.crouch = crouch; this.hands = hands; this.snap = snap;
            }
        }
        // Carried in one hand at the side by the end of the handle, head forward and up, blade facing down and ahead.
        static readonly Vector3 CarryHand = new Vector3(.3f, .69f, .13f), CarryShaft = new Vector3(.1f, .7f, .7f), CarryBlade = new Vector3(0f, -.7f, .7f);
        // On the way from the side to both hands, the tool is brought forward first so its end clears the body.
        static readonly Vector3 LiftHand = new Vector3(.36f, .84f, .36f), LiftShaft = new Vector3(.1f, .8f, .6f);
        // Both hands meet near the middle of the chest, where both arms can reach; turning the torso is what
        // carries the tool out to the side.
        static readonly Key[] HoeKeys =
        {
            new Key(0f, CarryHand, CarryShaft, CarryBlade, 0, 0, 0, 0),
            new Key(.06f, LiftHand, LiftShaft, new Vector3(0, -.6f, .8f), 0, 0, 0, .4f),
            // Taken up in both hands, then brought down so the blade bites the soil ahead.
            new Key(.14f, new Vector3(.1f, 1.08f, .44f), new Vector3(.05f, .85f, .52f), new Vector3(0, -.52f, .85f), 8, 2, 0, 1),
            // Up past the right shoulder, over the top in front, and down.
            new Key(.36f, new Vector3(.12f, 1.45f, .3f), new Vector3(.35f, .8f, -.48f), new Vector3(0, .48f, .8f), 18, -8, 0, 1),
            new Key(.46f, new Vector3(.1f, 1.38f, .42f), new Vector3(.08f, .72f, .69f), new Vector3(0, -.69f, .72f), 6, 2, .02f, 1),
            new Key(StrikeAt, new Vector3(.1f, .92f, .5f), new Vector3(-.05f, -.82f, .57f), new Vector3(0, -.57f, -.82f), -4, 20, .1f, 1, true),
            new Key(.64f, new Vector3(.08f, .95f, .5f), new Vector3(-.04f, -.75f, .66f), new Vector3(0, -.66f, -.75f), -3, 16, .08f, 1),
            new Key(.82f, LiftHand, LiftShaft, new Vector3(0, -.6f, .8f), 0, 4, .01f, .3f),
            new Key(1f, CarryHand, CarryShaft, CarryBlade, 0, 0, 0, 0),
        };
        // The sickle: one-handed, low and sideways. Wound back to the right, the body bows and turns through a flat
        // sweep just above the grass from right to left, the crescent leading, then comes back up to the carry.
        static readonly Key[] SickleKeys =
        {
            new Key(0f, CarryHand, CarryShaft, CarryBlade, 0, 0, 0, 0),
            new Key(.1f, new Vector3(.36f, .8f, .32f), new Vector3(.3f, .45f, .85f), new Vector3(-.4f, -.2f, .9f), 8, 6, .02f, 0),
            new Key(.36f, new Vector3(.42f, .85f, .32f), new Vector3(.45f, -.25f, .85f), new Vector3(-.9f, 0f, .4f), 28, 18, .08f, 0),
            // The crescent leads left and a little forward the whole way, out in front of the knees, never back
            // towards the legs.
            new Key(StrikeAt, new Vector3(.07f, .88f, .45f), new Vector3(-.15f, -.3f, .95f), new Vector3(-.95f, .05f, .25f), -22, 34, .15f, 0, true),
            new Key(.68f, new Vector3(-.05f, .88f, .42f), new Vector3(-.45f, -.25f, .85f), new Vector3(-.8f, .05f, .5f), -28, 28, .12f, 0),
            // Back up and out to the side, the way the hoe and the axe come back, so the short handle clears the shirt.
            new Key(.84f, LiftHand, LiftShaft, new Vector3(0, -.6f, .8f), -6, 6, .02f, 0),
            new Key(1f, CarryHand, CarryShaft, CarryBlade, 0, 0, 0, 0),
        };
        // The watering can hangs upright from its back handle at the side, spout forward. Watering, it comes up and
        // forward in front of the knees, tips until the spout points down at the soil, sways a little across the rows
        // while the water runs, and is set upright again.
        static readonly Vector3 CanCarryHand = new Vector3(.32f, .69f, .08f), CanShaft = new Vector3(.06f, 1f, 0f), CanLead = new Vector3(0f, 0f, 1f);
        static readonly Key[] WaterKeys =
        {
            new Key(0f, CanCarryHand, CanShaft, CanLead, 0, 0, 0, 0),
            new Key(.16f, new Vector3(.36f, .92f, .4f), new Vector3(0f, 1f, .05f), new Vector3(0f, -.05f, 1f), -2, 6, .02f, 0),
            new Key(PourStart, new Vector3(.3f, 1.02f, .5f), new Vector3(0f, .57f, .82f), new Vector3(0f, -.82f, .57f), -4, 12, .04f, 0),
            new Key(.54f, new Vector3(.21f, 1f, .52f), new Vector3(-.12f, .55f, .83f), new Vector3(-.1f, -.83f, .55f), -9, 13, .05f, 0),
            new Key(PourEnd, new Vector3(.37f, 1f, .5f), new Vector3(.1f, .56f, .82f), new Vector3(.08f, -.82f, .56f), 2, 12, .04f, 0),
            new Key(.9f, new Vector3(.39f, .88f, .34f), new Vector3(.03f, 1f, .1f), new Vector3(0f, -.1f, 1f), 0, 5, .01f, 0),
            new Key(1f, CanCarryHand, CanShaft, CanLead, 0, 0, 0, 0),
        };
        // The rod is carried nearly upright at the side. Casting, it goes back over the right shoulder, then snaps forward
        // and settles pointing out over the water, the left hand coming to the butt.
        static readonly Vector3 RodShaft = new Vector3(.08f, .95f, .3f), RodLead = new Vector3(0f, -.3f, .95f);
        static readonly Vector3 FishHand = new Vector3(.27f, 1.02f, .5f), FishShaft = new Vector3(0f, .5f, .87f), FishLead = new Vector3(0f, -.87f, .5f);
        static readonly Key[] CastKeys =
        {
            new Key(0f, CarryHand, RodShaft, RodLead, 0, 0, 0, 0),
            new Key(.18f, new Vector3(.38f, 1.1f, .3f), new Vector3(.08f, 1f, .1f), new Vector3(0f, -.1f, 1f), 6, 0, 0, .4f),
            new Key(.36f, new Vector3(.4f, 1.3f, .16f), new Vector3(.14f, .6f, -.79f), new Vector3(0f, .8f, .6f), 14, -6, 0, 1f),
            new Key(StrikeAt, new Vector3(.3f, 1.12f, .5f), new Vector3(0f, .62f, .78f), new Vector3(0f, -.78f, .62f), -6, 8, .02f, 1f, true),
            new Key(1f, FishHand, FishShaft, FishLead, 0, 4, .02f, 1f),
        };
        static readonly Key[] AxeKeys =
        {
            new Key(0f, CarryHand, CarryShaft, CarryBlade, 0, 0, 0, 0),
            new Key(.06f, LiftHand, LiftShaft, new Vector3(0, -.6f, .8f), 5, 0, 0, .4f),
            // Taken up in both hands, wound back above the right shoulder, then a fast, flat swing into the trunk ahead.
            new Key(.12f, new Vector3(.12f, 1.05f, .42f), new Vector3(.3f, .8f, .52f), new Vector3(-.1f, -.5f, .86f), 10, 0, 0, 1),
            new Key(.36f, new Vector3(.08f, 1.3f, .34f), new Vector3(.55f, .6f, -.58f), new Vector3(.49f, .34f, .81f), 40, -5, 0, 1),
            new Key(StrikeAt, new Vector3(.06f, 1f, .52f), new Vector3(.05f, -.1f, .99f), new Vector3(-.73f, -.68f, -.03f), -15, 12, .06f, 1, true),
            new Key(.64f, new Vector3(.08f, 1.02f, .5f), new Vector3(.12f, -.05f, .99f), new Vector3(-.8f, -.6f, .05f), -12, 10, .05f, 1),
            new Key(.82f, LiftHand, LiftShaft, new Vector3(0, -.6f, .8f), -3, 3, .01f, .3f),
            new Key(1f, CarryHand, CarryShaft, CarryBlade, 0, 0, 0, 0),
        };

        public VillageWalkAnimation(Transform model, Transform player, FootstepSoundSettings soundSettings, Action onFootstep)
        {
            owner = player;
            this.onFootstep = onFootstep;
            if (!model) return;
            body = new GameObject("Walk animation pivot").transform;
            body.SetParent(model, false);
            // The upper body turns and bends at the hips for a swing while the boots stay planted.
            chest = new GameObject("Upper body pivot").transform;
            chest.SetParent(body, false);
            head = new GameObject("Head counter-motion pivot").transform;
            head.SetParent(chest, false);
            head.localPosition = new Vector3(0, NeckHeight, 0);
            var parts = new List<Transform>();
            var shins = new List<Transform>();
            // An animated puppet shown in the body's place (AnimatedWanderer) keeps its own bones: it is not a part.
            foreach (Transform part in model) if (part != body && !part.GetComponent<Animator>()) parts.Add(part);
            foreach (Transform part in parts)
            {
                if (part.name == "Shin") { part.SetParent(body, false); shins.Add(part); continue; }
                // The head, its eyes, hair, hat and anything worn on the face turn with the head.
                if (part.name == "Head" || part.name == "Eye" || part.name.StartsWith("Head ") || part.name.StartsWith("Straw hat")) { part.SetParent(head, true); continue; }
                // The seat of the trousers, the belt and whatever hangs from it stay square to the legs while the chest turns.
                if (part.name == "Hips" || part.name.StartsWith("Hips ")) { part.SetParent(body, false); continue; }
                if (part.name == "Boot")
                {
                    part.SetParent(body, false);
                    legs.Add(new Limb { part = part, restPosition = part.localPosition, restRotation = part.localRotation,
                        pivot = new Vector3(part.localPosition.x, part.localPosition.y + Mathf.Abs(part.localScale.y) * .5f, 0), side = part.localPosition.x < 0 ? -1f : 1f });
                    continue;
                }
                part.SetParent(chest, false);
                if (part.name == GripName) grip = part;
                if (part.name == "Satchel") satchel = part;
            }
            foreach (Transform shin in shins)
                foreach (Limb leg in legs)
                    if (Mathf.Sign(shin.localPosition.x) == leg.side) { leg.shin = shin; leg.shinRest = shin.localPosition; leg.shinRestRotation = shin.localRotation; }
            foreach (Transform part in chest)
            {
                if (part.name != "Sleeve") continue;
                int index = part.localPosition.x < 0 ? 0 : 1;
                arms[index] = BuildArm(part, index == 0 ? -1f : 1f);
            }
            dustMaterial = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            dustMaterial.name = "Procedural footstep dust";
            dustMaterial.color = new Color(.73f, .68f, .51f);
            dustMaterial.SetFloat("_Smoothness", 0);
            Transform effects = new GameObject("Footstep dust pool").transform;
            effects.SetParent(player, false);
            for (int i = 0; i < dust.Length; i++)
            {
                var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                go.name = "Dust mote";
                go.SetActive(false);
                Object.Destroy(go.GetComponent<Collider>());
                go.transform.SetParent(effects, false);
                var renderer = go.GetComponent<Renderer>();
                renderer.sharedMaterial = dustMaterial;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                dust[i] = new Puff { part = go.transform };
            }
            footsteps = new VillageFootstepAudio(soundSettings);
        }
        Arm BuildArm(Transform upper, float side)
        {
            Transform fore = null, hand = null;
            foreach (Transform part in chest)
            {
                if (Mathf.Sign(part.localPosition.x) != side) continue;
                if (part.name == "Forearm") fore = part;
                if (part.name == "Hand") hand = part;
            }
            Vector3 shoulder = upper.localPosition + Vector3.up * upper.localScale.y * .5f;
            Vector3 elbow = upper.localPosition - Vector3.up * upper.localScale.y * .5f;
            Vector3 palm = hand ? hand.localPosition : elbow;
            return new Arm
            {
                upper = upper, fore = fore, hand = hand, side = side, shoulder = shoulder, restHand = palm,
                upperRest = upper.localRotation, foreRest = fore ? fore.localRotation : Quaternion.identity, handRest = hand ? hand.localRotation : Quaternion.identity,
                upperLength = upper.localScale.y, upperCentre = upper.localScale.y * .5f,
                foreLength = Mathf.Max(.01f, Vector3.Distance(elbow, palm)), foreCentre = fore ? Vector3.Distance(elbow, fore.localPosition) : 0f,
            };
        }

        public void Bump(float strength)
        {
            recoil = Mathf.Max(recoil, Mathf.Lerp(.35f, 1f, strength));
            VillageSounds.Play(Sfx.Bump, .35f + strength * .55f);
        }

        // A deliberate, two-handed action: take the handle in both hands, wind up, strike, recover.
        public void UseTool(ToolKind kind)
        {
            FinishSwitch(); FinishPickup();
            toolKind = kind;
            CarriedKind = kind;
            toolClock = 0f;
            usingTool = kind != ToolKind.Seeds && kind != ToolKind.Fertiliser;
        }

        public void Tick(float actualSpeed, float walkingSpeed, float runningSpeed, Vector3 acceleration, bool grounded, bool blocked, float deltaTime)
        {
            if (!body || deltaTime <= 0) return;
            float target = Mathf.Clamp01(actualSpeed / Mathf.Max(walkingSpeed, .01f));
            float runTarget = Mathf.InverseLerp(walkingSpeed, Mathf.Max(walkingSpeed + .01f, runningSpeed), actualSpeed);
            runBlend = Mathf.MoveTowards(runBlend, runTarget, deltaTime * 6f);
            if (blocked && target < .12f) target = 0f;
            weight = Mathf.MoveTowards(weight, target, deltaTime * (target > weight ? 8f : 5f));
            idleTime += deltaTime;
            recoil = Mathf.MoveTowards(recoil, 0f, deltaTime * 3f);
            toolClock = Mathf.Min(1f, toolClock + deltaTime / Duration(toolKind));
            carry = Mathf.MoveTowards(carry, Carrying ? 1f : 0f, deltaTime * 4f);
            air = Mathf.MoveTowards(air, grounded ? 0f : 1f, deltaTime * (grounded ? 12f : 6f));
            landing = Mathf.MoveTowards(landing, 0f, deltaTime * 3.5f);
            seat = Mathf.MoveTowards(seat, Seated ? 1f : 0f, deltaTime * 5f);
            if (toolClock >= 1f) usingTool = false;
            // The pickaxe and the shovel go down into the ground like the hoe; the net sweeps like the sickle.
            Key action = usingTool ? Sample(toolKind == ToolKind.Axe || toolKind == ToolKind.Hammer ? AxeKeys : toolKind is ToolKind.Sickle or ToolKind.BugNet ? SickleKeys : toolKind == ToolKind.WateringCan ? WaterKeys
                : toolKind == ToolKind.FishingRod ? CastKeys : HoeKeys, toolClock) : Sample(HoeKeys, 0f);
            float desiredLean = Mathf.Clamp(acceleration.z * .15f, -4.5f, 4.5f) + weight * Mathf.Lerp(4f, 9f, runBlend);
            if (blocked) desiredLean = -3f;
            lean = Mathf.Lerp(lean, desiredLean, 1f - Mathf.Exp(-10f * deltaTime));
            int previousBeat = Mathf.FloorToInt((phase + Mathf.PI * .5f) / Mathf.PI);
            phase += target * deltaTime * Mathf.Lerp(11f, 15.5f, runBlend);
            int beat = Mathf.FloorToInt((phase + Mathf.PI * .5f) / Mathf.PI);
            float swing = Mathf.Sin(phase);
            float crouch = usingTool ? action.crouch : 0f;
            if (pickingUp) { pickupClock += deltaTime; if (pickupClock >= PickupTime) FinishPickup(); }
            float bow = Bow();
            // Sinking the hips, for a strike, a landing or picking something up, bends both knees so the feet stay on the ground.
            float sink = crouch + landing * .09f + bow * .42f;
            float sit = sink > 0f ? Mathf.Acos(Mathf.Clamp01(1f - sink / HipHeight)) * Mathf.Rad2Deg : 0f;
            foreach (Limb leg in legs)
            {
                float stride = swing * leg.side * Mathf.Lerp(36f, 49f, runBlend) * weight + air * (leg.side > 0f ? -26f : 12f);
                // The leg swinging through folds at the knee and straightens as the heel lands; in the air both tuck.
                float fold = Mathf.Max(0f, -Mathf.Cos(phase) * leg.side) * weight * Mathf.Lerp(40f, 75f, runBlend) + air * 40f + sit * 2f;
                fold = Mathf.Lerp(fold, 84f + leg.side * 4f, seat);
                Quaternion rotation = Quaternion.Euler(Mathf.Lerp(stride - sit, -86f, seat), 0, leg.side * 4f * seat);
                leg.part.localPosition = leg.pivot + rotation * (leg.restPosition - leg.pivot);
                leg.part.localRotation = rotation * leg.restRotation;
                if (leg.shin) leg.shin.SetLocalPositionAndRotation(leg.pivot + rotation * (leg.shinRest - leg.pivot), rotation * Quaternion.Euler(fold, 0, 0) * leg.shinRestRotation);
            }
            float idle = 1f - weight;
            float breath = Mathf.Sin(idleTime * 2.1f) * .013f * idle;
            // Standing, the weight drifts slowly from foot to foot.
            float drift = Mathf.Sin(idleTime * .9f) * idle;
            body.localPosition = new Vector3(swing * .024f * weight + drift * .008f,
                Mathf.Abs(Mathf.Cos(phase)) * Mathf.Lerp(.06f, .085f, runBlend) * weight + breath - sink, -recoil * .045f);
            body.localRotation = Quaternion.Euler(lean - recoil * 9f + landing * 7f, swing * 2f * weight, -swing * 2.8f * weight + drift * 1.3f);
            // The torso turns into the swing and bends over the strike, about the hips. Walking, the shoulders turn
            // against the hips; reaching behind for a tool, the right shoulder turns back.
            Vector3 hip = new Vector3(0, WaistHeight, 0);
            Quaternion torso = usingTool ? Quaternion.Euler(action.lean, action.twist, 0)
                : Quaternion.Euler(bow * 55f, (-swing * Mathf.Lerp(6f, 9f, runBlend) * weight + SwitchTwist()) * (1f - bow) + bow * (pickupLeft ? 10f : -10f), 0);
            chest.SetLocalPositionAndRotation(hip - torso * hip, torso);
            float glance = Mathf.Sin(idleTime * .37f) * 7f * idle;
            head.localRotation = Quaternion.Euler(-lean * .55f + recoil * 5f - (usingTool ? action.lean * .4f : 0f) + Mathf.Sin(idleTime * .53f) * 2f * idle + bow * 12f,
                (-swing * 3f * weight - (usingTool ? action.twist * .3f : 0f) + glance) * (1f - bow), swing * 2f * weight);
            AdvanceSwitch(deltaTime);
            Pose(swing, action);
            if (beat != previousBeat && grounded && target > .12f && !blocked) Step(beat % 2 == 1 ? -1f : 1f);
            if (phase > Mathf.PI * 200f) phase -= Mathf.PI * 200f;
            foreach (Puff puff in dust)
            {
                if (puff.age >= .38f) continue;
                puff.age += deltaTime;
                if (puff.age >= .38f) { puff.part.gameObject.SetActive(false); continue; }
                float t = puff.age / .38f;
                puff.part.position = puff.origin + puff.drift * t + Vector3.up * (.12f * t);
                puff.part.localScale = Vector3.one * (.06f + .06f * Mathf.Sin(t * Mathf.PI)) * (1f - t) * puff.scale;
            }
        }
        // Arms swing opposite the legs when walking; a held tool rides in the right hand, and during an action
        // the left hand closes on the handle too. Every hand is placed by solving its arm, so elbows bend.
        void Pose(float swing, Key action)
        {
            Arm left = arms[0], right = arms[1];
            // Arms hang a little away from the body with soft elbows, which bend more as the arm swings forward.
            Vector3 WalkHand(Arm arm, float scale)
            {
                float angle = swing * arm.side * -Mathf.Lerp(29f, 42f, runBlend) * weight * scale - air * 30f - recoil * 10f;
                float forward = Mathf.Clamp01(-angle / 40f);
                float reach = Mathf.Lerp(.95f, .8f, forward) - runBlend * weight * .1f + Mathf.Sin(idleTime * 2.1f) * .006f * (1f - weight);
                Vector3 relaxed = arm.shoulder + (arm.restHand - arm.shoulder) * reach + new Vector3(0, 0, .05f + forward * .05f);
                return arm.shoulder + Quaternion.Euler(angle, 0, arm.side * (4f + recoil * 7f)) * (relaxed - arm.shoulder);
            }
            Quaternion carrySwing = Quaternion.Euler(swing * -Mathf.Lerp(29f, 42f, runBlend) * weight * .34f - air * 20f - recoil * 10f, 0, 0);
            Vector3 carryHand = right != null ? right.shoulder + carrySwing * (CarryHandOf(CarriedKind) - right.shoulder) : CarryHandOf(CarriedKind);
            Quaternion carryTool = carrySwing * CarryRotation(CarriedKind);
            Vector3 rightTarget; Quaternion tool;
            if (usingTool) { rightTarget = action.hand; tool = ToolRotation(toolKind, action.shaft, action.blade); GripOnTool = ToolGripPoint; ToolScale = 1f; }
            else if (Fishing && CarriedKind == ToolKind.FishingRod)
            {
                // Held out over the water; a fish on the line pulls the tip down and the hands work.
                float pull = Tension * (.5f + .5f * Mathf.Sin(idleTime * 9f));
                rightTarget = FishHand + new Vector3(0f, -.05f * pull, .03f * Mathf.Sin(idleTime * 1.3f));
                tool = ToolRotation(CarriedKind, Vector3.Slerp(FishShaft, new Vector3(0f, .25f, .97f), pull), FishLead);
                GripOnTool = ToolGripPoint; ToolScale = 1f;
                action = new Key(0f, rightTarget, FishShaft, FishLead, 0, 4, .02f, 1f);
            }
            else if (switching && right != null) SwitchPose(WalkHand(right, 1f), carryHand, carryTool, out rightTarget, out tool);
            else if (pickingUp && !pickupLeft && right != null) { rightTarget = PickupTarget(right, WalkHand(right, 1f)); tool = carryTool; }
            else if (right != null) { rightTarget = Vector3.Lerp(WalkHand(right, 1f), carryHand, carry); tool = carryTool; }
            else { rightTarget = carryHand; tool = carryTool; }
            Vector3 rightHand = right != null ? Solve(right, rightTarget) : rightTarget;
            // While a tool goes on or comes off the body the grip follows the target exactly, so the tool in the fist
            // meets the one on the body in the same place when they swap.
            if (grip) grip.SetLocalPositionAndRotation(switching ? rightTarget : rightHand, tool);
            if (pickingUp && !pickupLeft) PickupPalm = chest.TransformPoint(rightHand);
            if (left == null) return;
            float hands = usingTool || Fishing && CarriedKind == ToolKind.FishingRod ? action.hands : 0f;
            Vector3 onHandle = rightHand + tool * (ToolLeftGripPoint - ToolGripPoint);
            // With a tool in the right hand, the left one does the picking up.
            Vector3 leftTarget = pickingUp && pickupLeft ? PickupTarget(left, WalkHand(left, 1f)) : Vector3.Lerp(WalkHand(left, 1f), onHandle, hands);
            Vector3 leftHand = Solve(left, leftTarget);
            if (pickingUp && pickupLeft) PickupPalm = chest.TransformPoint(leftHand);
        }
        // Two-bone arm: the elbow bends back and out, the way elbows do.
        static Vector3 Solve(Arm arm, Vector3 target)
        {
            float a = arm.upperLength, b = arm.foreLength;
            Vector3 toTarget = target - arm.shoulder;
            float distance = Mathf.Clamp(toTarget.magnitude, Mathf.Abs(a - b) + .001f, a + b - .001f);
            Vector3 direction = toTarget.sqrMagnitude > 1e-6f ? toTarget.normalized : Vector3.down;
            Vector3 pole = new Vector3(arm.side * .4f, -.1f, -.35f);
            Vector3 bend = Vector3.ProjectOnPlane(pole, direction);
            bend = bend.sqrMagnitude > 1e-6f ? bend.normalized : Vector3.back;
            float along = (a * a - b * b + distance * distance) / (2f * distance);
            Vector3 elbow = arm.shoulder + direction * along + bend * Mathf.Sqrt(Mathf.Max(0f, a * a - along * along));
            Vector3 hand = arm.shoulder + direction * distance;
            Vector3 upper = (elbow - arm.shoulder).normalized, fore = (hand - elbow).normalized;
            arm.upper.SetLocalPositionAndRotation(arm.shoulder + upper * arm.upperCentre, Quaternion.FromToRotation(Vector3.down, upper) * arm.upperRest);
            Quaternion forearm = Quaternion.FromToRotation(Vector3.down, fore);
            if (arm.fore) arm.fore.SetLocalPositionAndRotation(elbow + fore * arm.foreCentre, forearm * arm.foreRest);
            if (arm.hand) arm.hand.SetLocalPositionAndRotation(hand, forearm * arm.handRest);
            return hand;
        }
        /// <summary>Turns a tool so its handle runs along shaft and its blade leads along blade.
        /// A hoe's blade, and a sickle's crescent, are along the tool's z; an axe's along its x.</summary>
        public static Quaternion ToolRotation(ToolKind kind, Vector3 shaft, Vector3 blade)
        {
            Vector3 up = shaft.normalized;
            Vector3 lead = Vector3.ProjectOnPlane(blade, up);
            lead = lead.sqrMagnitude > 1e-6f ? lead.normalized : Vector3.forward;
            return kind == ToolKind.Axe || kind == ToolKind.Hammer ? Quaternion.LookRotation(Vector3.Cross(lead, up), up) : Quaternion.LookRotation(lead, up);
        }
        /// <summary>How a tool sits in the hand while it is simply carried.</summary>
        public static Quaternion CarryRotation(ToolKind kind) => kind is ToolKind.WateringCan or ToolKind.Lantern ? ToolRotation(kind, CanShaft, CanLead)
            : kind == ToolKind.FishingRod ? ToolRotation(kind, RodShaft, RodLead) : ToolRotation(kind, CarryShaft, CarryBlade);
        static Vector3 CarryHandOf(ToolKind kind) => kind is ToolKind.WateringCan or ToolKind.Lantern ? CanCarryHand : CarryHand;
        public static Vector3 CarryGrip => CarryHand;
        /// <summary>Bends down to a thing at <paramref name="item"/> and takes it. With <paramref name="stashAt"/> the hand
        /// carries it to that point on the body (a tool to where it rides, seeds to the pouch); without, into the bag.
        /// Returns the pick-up's ticket.</summary>
        public int PickUp(Vector3 item, Transform stashAt, Vector3 grab, ToolKind? toolToStash)
        {
            FinishSwitch(); FinishPickup();
            usingTool = false; toolClock = 1f;
            pickingUp = true; pickupClock = 0f;
            pickupItem = item; pickupStash = stashAt; pickupGrab = grab;
            pickupLeft = inHand.HasValue;
            PickupKind = toolToStash;
            return ++PickupTicket;
        }
        public void FinishPickup()
        {
            pickingUp = false;
            PickupKind = null;
        }
        // How far the body is bent: down while reaching, held while taking it, back up as it goes into the bag.
        float Bow()
        {
            if (!pickingUp) return 0f;
            if (pickupClock < ReachTime) return Mathf.SmoothStep(0f, 1f, pickupClock / ReachTime);
            float up = pickupClock - ReachTime - HoldTime;
            return up < 0f ? 1f : 1f - Mathf.SmoothStep(0f, 1f, up / (StowAwayTime * .8f));
        }
        // Down to the thing, a moment on it, then to the bag or where it rides, then back to the side.
        Vector3 PickupTarget(Arm arm, Vector3 relaxed)
        {
            Vector3 item = chest.InverseTransformPoint(pickupItem);
            Vector3 destination = pickupStash ? StashPoint(pickupStash, pickupGrab) : BagMouth(arm.side);
            float t = pickupClock;
            if (t < ReachTime) return Arc(relaxed, item, Mathf.SmoothStep(0f, 1f, t / ReachTime));
            t -= ReachTime;
            if (t < HoldTime) return item;
            t -= HoldTime;
            if (t < StowAwayTime) return Arc(item, destination, Mathf.SmoothStep(0f, 1f, t / StowAwayTime));
            return Arc(destination, relaxed, Mathf.SmoothStep(0f, 1f, (t - StowAwayTime) / BackTime));
        }
        // The top of the bag on the reaching hand's side, in upper-body space.
        Vector3 BagMouth(float side)
        {
            var filter = satchel ? satchel.GetComponent<MeshFilter>() : null;
            if (!filter || !filter.sharedMesh) return new Vector3(side * .12f, 1.3f, -.2f);
            Bounds b = filter.sharedMesh.bounds;
            return chest.InverseTransformPoint(satchel.TransformPoint(new Vector3(b.center.x + side * b.extents.x * .4f, b.max.y, b.center.z)));
        }

        /// <summary>Shows a tool in the hand, or none, at once.</summary>
        public void SetInHand(ToolKind? kind)
        {
            switching = false;
            inHand = kind;
            GripOnTool = ToolGripPoint;
            ToolScale = 1f;
            if (kind.HasValue) CarriedKind = kind.Value;
        }
        /// <summary>Puts <paramref name="from"/> back at <paramref name="fromAt"/> and fetches <paramref name="to"/> from
        /// <paramref name="toAt"/>. Each grab is the point on that tool the hand takes. A reach with no tool to draw
        /// (the seed pouch) touches toAt and comes back empty.</summary>
        public void SwitchTool(ToolKind? from, Transform fromAt, Vector3 fromGrab, ToolKind? to, Transform toAt, Vector3 toGrab)
        {
            FinishSwitch(); FinishPickup();
            stowAt = from.HasValue ? fromAt : null; stowGrab = fromGrab;
            drawAt = toAt; drawGrab = toGrab; drawKind = to;
            if (!stowAt && !drawAt) { SetInHand(to); return; }
            inHand = stowAt ? from : null;
            usingTool = false; toolClock = 1f;
            switching = true;
            switchClock = stowAt ? 0f : StowTime;
        }
        /// <summary>Jumps to the end of a change in progress.</summary>
        public void FinishSwitch()
        {
            if (switching) SetInHand(drawAt || !stowAt ? drawKind : null);
        }
        void AdvanceSwitch(float deltaTime)
        {
            if (!switching) return;
            float before = switchClock;
            switchClock += deltaTime;
            float handover = StowTime + DrawTime * .5f;
            if (stowAt && before < StowTime && switchClock >= StowTime) inHand = null;
            if (drawAt && before < handover && switchClock >= handover) { inHand = drawKind; if (drawKind.HasValue) CarriedKind = drawKind.Value; }
            if (switchClock >= StowTime + DrawTime) SetInHand(drawKind);
        }
        // Where a grab point on a tool riding on the body is, and which way that tool faces, in upper-body space.
        Vector3 StashPoint(Transform at, Vector3 grab) => chest.InverseTransformPoint(at.TransformPoint(grab));
        Quaternion StashTurn(Transform at) => Quaternion.Inverse(chest.rotation) * at.rotation;
        void SwitchPose(Vector3 relaxed, Vector3 carryHand, Quaternion carryTool, out Vector3 hand, out Quaternion turn)
        {
            hand = relaxed; turn = carryTool;
            if (switchClock < StowTime)
            {
                float u = Mathf.SmoothStep(0f, 1f, switchClock / StowTime);
                hand = Arc(carryHand, StashPoint(stowAt, stowGrab), u);
                turn = Quaternion.Slerp(carryTool, StashTurn(stowAt), u);
                GripOnTool = Vector3.Lerp(ToolGripPoint, stowGrab, u);
                ToolScale = Mathf.Lerp(1f, stowAt.localScale.y, u);
                return;
            }
            float v = Mathf.Clamp01((switchClock - StowTime) / DrawTime);
            Vector3 start = stowAt ? StashPoint(stowAt, stowGrab) : relaxed;
            if (!drawAt) { hand = Arc(start, relaxed, Mathf.SmoothStep(0f, 1f, v)); return; }
            Vector3 stash = StashPoint(drawAt, drawGrab);
            Quaternion stashTurn = drawKind.HasValue ? StashTurn(drawAt) : carryTool;
            if (v < .5f)
            {
                hand = Arc(start, stash, Mathf.SmoothStep(0f, 1f, v * 2f));
                turn = stashTurn; GripOnTool = drawGrab; ToolScale = drawAt.localScale.y;
                return;
            }
            float w = Mathf.SmoothStep(0f, 1f, (v - .5f) * 2f);
            hand = Arc(stash, drawKind.HasValue ? carryHand : relaxed, w);
            turn = Quaternion.Slerp(stashTurn, carryTool, w);
            GripOnTool = Vector3.Lerp(drawGrab, ToolGripPoint, w);
            ToolScale = Mathf.Lerp(drawAt.localScale.y, 1f, w);
        }
        // The hand travels round the outside of the body, not through it.
        static Vector3 Arc(Vector3 a, Vector3 b, float u)
        {
            Vector3 mid = (a + b) * .5f, away = new Vector3(mid.x, 0f, mid.z);
            away = away.sqrMagnitude > 1e-4f ? away.normalized : Vector3.right;
            Vector3 bend = mid + away * .16f + Vector3.up * .08f;
            float w = 1f - u;
            return w * w * a + 2f * w * u * bend + u * u * b;
        }
        // Reaching behind for a tool, the right shoulder turns back to meet it.
        float SwitchTwist()
        {
            if (!switching) return 0f;
            bool stowing = switchClock < StowTime;
            Transform at = stowing ? stowAt : drawAt;
            if (!at) return 0f;
            float progress = stowing ? switchClock / StowTime : (switchClock - StowTime) / DrawTime;
            float behind = Mathf.Clamp01(-StashPoint(at, stowing ? stowGrab : drawGrab).z * 4f);
            return 16f * behind * Mathf.Sin(Mathf.PI * Mathf.Clamp01(progress));
        }

        static Key Sample(Key[] keys, float t)
        {
            int next = 1;
            while (next < keys.Length - 1 && keys[next].at < t) next++;
            Key a = keys[next - 1], b = keys[next];
            float u = Mathf.Clamp01((t - a.at) / Mathf.Max(b.at - a.at, 1e-4f));
            // A strike gathers speed all the way in; everything else eases in and out.
            u = b.snap ? u * u : Mathf.SmoothStep(0f, 1f, u);
            return new Key(Mathf.Lerp(a.at, b.at, u), Vector3.Lerp(a.hand, b.hand, u), Vector3.Slerp(a.shaft, b.shaft, u), Vector3.Slerp(a.blade, b.blade, u),
                Mathf.Lerp(a.twist, b.twist, u), Mathf.Lerp(a.lean, b.lean, u), Mathf.Lerp(a.crouch, b.crouch, u), Mathf.Lerp(a.hands, b.hands, u));
        }

        void Step(float side, float weight = 1f)
        {
            FootstepCount++;
            onFootstep?.Invoke();
            Vector3 point = owner.position;
            foreach (Limb leg in legs) if (leg.side == side) { point = leg.part.position; break; }
            // Raycast only below the foot so the character's own capsule cannot become the contact surface.
            Vector3 origin = new Vector3(point.x, owner.position.y + .12f, point.z);
            if (Physics.Raycast(origin, Vector3.down, out RaycastHit hit, .65f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) point = hit.point;
            else point.y = owner.position.y;
            for (int i = 0; i < (runBlend > .5f ? 4 : 3); i++)
            {
                Puff puff = dust[nextPuff++ % dust.Length];
                float angle = (FootstepCount * 2.4f + i * 2.1f);
                puff.origin = point + Vector3.up * .035f;
                puff.drift = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle)) * (.12f + i * .025f);
                puff.scale = Mathf.Lerp(1f, 1.45f, runBlend);
                puff.drift *= Mathf.Lerp(1f, 1.6f, runBlend);
                puff.age = 0;
                puff.part.position = puff.origin;
                puff.part.localScale = Vector3.one * .06f * puff.scale;
                puff.part.gameObject.SetActive(true);
            }
            footsteps.Play(runBlend, VillageGround.At(point), weight);
        }

        /// <summary>Take-off cancels any landing squash still settling.</summary>
        public void Jump()
        {
            landing = 0f;
            VillageSounds.Play(Sfx.Jump, .55f);
        }
        /// <summary>Touchdown: a squash scaled by how hard the fall was, plus a footstep and dust.</summary>
        public void Land(float impact)
        {
            landing = Mathf.Max(landing, impact);
            Step(1f, 1.2f + impact);
            VillageSounds.Play(Sfx.Land, .3f + impact * .7f);
        }
        public void Reset()
        {
            if (!body) return;
            phase = weight = recoil = lean = runBlend = air = landing = 0;
            carry = Carrying ? 1f : 0f;
            toolClock = 1f;
            usingTool = false;
            FinishSwitch();
            FinishPickup();
            body.localPosition = Vector3.zero;
            body.localRotation = chest.localRotation = head.localRotation = Quaternion.identity;
            chest.localPosition = Vector3.zero;
            foreach (Limb leg in legs)
            {
                leg.part.localPosition = leg.restPosition; leg.part.localRotation = leg.restRotation;
                if (leg.shin) leg.shin.SetLocalPositionAndRotation(leg.shinRest, leg.shinRestRotation);
            }
            Pose(0f, Sample(HoeKeys, 0f));
            foreach (Puff puff in dust) { puff.age = 1f; puff.part.gameObject.SetActive(false); }
        }
        public void Dispose()
        {
            if (dustMaterial) Object.Destroy(dustMaterial);
        }
    }
}
