using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace CozyQuest
{
    /// <summary>Procedural pose, footsteps and pooled dust for the original primitive character.</summary>
    public sealed class VillageWalkAnimation : IDisposable
    {
        readonly Transform body;
        readonly Transform head;
        readonly Transform owner;
        readonly List<Limb> limbs = new List<Limb>();
        readonly Puff[] dust = new Puff[12];
        readonly Action onFootstep;
        readonly VillageFootstepAudio footsteps;
        readonly Material dustMaterial;
        float phase, weight, idleTime, recoil, lean, runBlend, toolClock = 1f, carry, air, landing;
        ToolKind toolKind;
        bool usingTool;
        int nextPuff;
        /// <summary>Empty node in the right palm. Anything parented to it is held, not carried alongside.</summary>
        public const string GripName = "Right hand grip";
        /// <summary>Where the closed fist meets the handle, in tool space.</summary>
        public static readonly Vector3 ToolGripPoint = new Vector3(0, .16f, 0);
        public static readonly Quaternion ToolCarryTilt = Quaternion.Euler(-16f, 0f, -14f);
        /// <summary>While a tool is held the hand comes out from under the sleeve, so the shaft rising
        /// out of the fist passes outside the arm instead of through it. Nothing else moves.</summary>
        public static readonly Vector3 CarryOffset = new Vector3(.12f, 0f, .04f);
        /// <summary>Local position that keeps the grip point in the palm, whatever the wrist is doing.</summary>
        public static Vector3 ToolHold(Quaternion tilt) => tilt * -ToolGripPoint;
        public int FootstepCount { get; private set; }
        public float GaitAmount => weight;
        public float RecoilAmount => recoil;
        public float ToolActionAmount => usingTool ? 1f - toolClock : 0f;
        /// <summary>A hand closed round a handle barely swings, so the walk pose eases that arm off.</summary>
        public bool Carrying { get; set; }

        sealed class Limb
        {
            public Transform part;
            public Vector3 restPosition;
            public Quaternion restRotation;
            public Vector3 pivot;
            public Vector3 carryOffset;
            public float side;
            public bool leg;
        }
        sealed class Puff { public Transform part; public Vector3 origin, drift; public float age = 1f; public float scale = 1f; }

        public VillageWalkAnimation(Transform model, Transform player, FootstepSoundSettings soundSettings, Action onFootstep)
        {
            owner = player;
            this.onFootstep = onFootstep;
            if (!model) return;
            body = new GameObject("Walk animation pivot").transform;
            body.SetParent(model, false);
            head = new GameObject("Head counter-motion pivot").transform;
            head.SetParent(body, false);
            head.localPosition = new Vector3(0, 1.53f, 0);
            var parts = new List<Transform>();
            foreach (Transform part in model) if (part != body) parts.Add(part);
            foreach (Transform part in parts)
            {
                part.SetParent(body, false);
                if (part.name == "Head" || part.name == "Eye" || part.name.StartsWith("Straw hat"))
                {
                    part.SetParent(head, true);
                    continue;
                }
                bool leg = part.name == "Boot";
                // The grip shares the right hand's shoulder pivot, so a held tool travels with the arm.
                if (!leg && part.name != "Sleeve" && part.name != "Hand" && part.name != GripName) continue;
                Vector3 position = part.localPosition;
                bool holds = position.x > 0f && (part.name == GripName || part.name == "Hand");
                limbs.Add(new Limb { part = part, restPosition = position, restRotation = part.localRotation,
                    pivot = new Vector3(position.x, leg ? .56f : 1.25f, 0), side = position.x < 0 ? -1f : 1f, leg = leg,
                    carryOffset = holds ? CarryOffset : Vector3.zero });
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
            footsteps = new VillageFootstepAudio(player, soundSettings);
        }

        public void Bump(float strength) { recoil = Mathf.Max(recoil, Mathf.Lerp(.35f, 1f, strength)); }

        // One deliberate arc is shared by the arms and held tool: lift, strike the ground, recover.
        public void UseTool(ToolKind kind)
        {
            toolKind = kind;
            toolClock = 0f;
            usingTool = kind != ToolKind.Seeds;
        }

        /// <summary>Degrees the tool turns about the closed fist: blade up behind, then down in front.</summary>
        public static float ToolWristAt(float pose) => pose > 0f ? -pose * 55f : -pose * 125f;

        public static float ToolPoseAt(float progress)
        {
            if (progress < .28f) return Mathf.SmoothStep(0f, 1f, progress / .28f);
            if (progress < .62f) return Mathf.Lerp(1f, -.72f, Mathf.SmoothStep(0f, 1f, (progress - .28f) / .34f));
            return Mathf.Lerp(-.72f, 0f, Mathf.SmoothStep(0f, 1f, (progress - .62f) / .38f));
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
            toolClock = Mathf.Min(1f, toolClock + deltaTime / .55f);
            carry = Mathf.MoveTowards(carry, Carrying ? 1f : 0f, deltaTime * 4f);
            air = Mathf.MoveTowards(air, grounded ? 0f : 1f, deltaTime * (grounded ? 12f : 6f));
            landing = Mathf.MoveTowards(landing, 0f, deltaTime * 3.5f);
            if (toolClock >= 1f) usingTool = false;
            float toolPose = usingTool ? ToolPoseAt(toolClock) : 0f;
            float impact = Mathf.Clamp01(-toolPose);
            float desiredLean = Mathf.Clamp(acceleration.z * .15f, -4.5f, 4.5f) + weight * Mathf.Lerp(4f, 9f, runBlend);
            if (blocked) desiredLean = -3f;
            lean = Mathf.Lerp(lean, desiredLean, 1f - Mathf.Exp(-10f * deltaTime));
            int previousBeat = Mathf.FloorToInt((phase + Mathf.PI * .5f) / Mathf.PI);
            phase += target * deltaTime * Mathf.Lerp(11f, 15.5f, runBlend);
            int beat = Mathf.FloorToInt((phase + Mathf.PI * .5f) / Mathf.PI);
            float swing = Mathf.Sin(phase);
            foreach (Limb limb in limbs)
            {
                float angle = swing * limb.side * (limb.leg ? Mathf.Lerp(36f, 49f, runBlend) : -Mathf.Lerp(29f, 42f, runBlend)) * weight;
                // In the air one knee comes up, the other trails, and both arms lift for balance.
                angle += air * (limb.leg ? (limb.side > 0f ? -26f : 12f) : -30f);
                if (!limb.leg)
                {
                    if (limb.side > 0f) angle *= Mathf.Lerp(1f, .34f, carry);
                    angle -= recoil * 10f;
                    if (usingTool)
                    {
                        // The arm only leads the arc now; the tool itself turns about the fist that holds it.
                        float handWeight = limb.side > 0f ? 1f : .65f;
                        float force = toolKind == ToolKind.Axe ? 40f : 36f;
                        angle -= toolPose * force * handWeight;
                    }
                }
                Quaternion rotation = Quaternion.Euler(angle, 0, !limb.leg ? limb.side * recoil * 7f : 0);
                Vector3 rest = limb.restPosition + limb.carryOffset * carry;
                limb.part.localPosition = limb.pivot + rotation * (rest - limb.pivot);
                limb.part.localRotation = rotation * limb.restRotation;
            }
            float breath = Mathf.Sin(idleTime * 2.1f) * .013f * (1f - weight);
            body.localPosition = new Vector3(swing * .024f * weight,
                Mathf.Abs(Mathf.Cos(phase)) * Mathf.Lerp(.06f, .085f, runBlend) * weight + breath - impact * .035f - landing * .09f, -recoil * .045f);
            body.localRotation = Quaternion.Euler(lean - recoil * 9f - toolPose * 8f + landing * 7f, swing * 2f * weight, -swing * 2.8f * weight - toolPose * 2f);
            head.localRotation = Quaternion.Euler(-lean * .55f + recoil * 5f + toolPose * 3f, -swing * 3f * weight, swing * 2f * weight);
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

        void Step(float side)
        {
            FootstepCount++;
            onFootstep?.Invoke();
            Vector3 point = owner.position;
            foreach (Limb limb in limbs) if (limb.leg && limb.side == side) { point = limb.part.position; break; }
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
            footsteps.Play(runBlend);
        }

        /// <summary>Take-off cancels any landing squash still settling.</summary>
        public void Jump() => landing = 0f;
        /// <summary>Touchdown: a squash scaled by how hard the fall was, plus a footstep and dust.</summary>
        public void Land(float impact)
        {
            landing = Mathf.Max(landing, impact);
            Step(1f);
        }
        public void Reset()
        {
            if (!body) return;
            phase = weight = recoil = lean = runBlend = air = landing = 0;
            carry = Carrying ? 1f : 0f;
            toolClock = 1f;
            usingTool = false;
            body.localPosition = Vector3.zero;
            body.localRotation = head.localRotation = Quaternion.identity;
            foreach (Limb limb in limbs) { limb.part.localPosition = limb.restPosition; limb.part.localRotation = limb.restRotation; }
            foreach (Puff puff in dust) { puff.age = 1f; puff.part.gameObject.SetActive(false); }
            footsteps.Stop();
        }
        public void Dispose()
        {
            if (dustMaterial) Object.Destroy(dustMaterial);
            footsteps?.Dispose();
        }
    }
}
