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
        float phase, weight, idleTime, recoil, lean, runBlend;
        int nextPuff;
        public int FootstepCount { get; private set; }
        public float GaitAmount => weight;
        public float RecoilAmount => recoil;

        sealed class Limb
        {
            public Transform part;
            public Vector3 restPosition;
            public Quaternion restRotation;
            public Vector3 pivot;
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
                if (!leg && part.name != "Sleeve" && part.name != "Hand") continue;
                Vector3 position = part.localPosition;
                limbs.Add(new Limb { part = part, restPosition = position, restRotation = part.localRotation,
                    pivot = new Vector3(position.x, leg ? .56f : 1.25f, 0), side = position.x < 0 ? -1f : 1f, leg = leg });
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
                if (!limb.leg) angle -= recoil * 10f;
                Quaternion rotation = Quaternion.Euler(angle, 0, !limb.leg ? limb.side * recoil * 7f : 0);
                limb.part.localPosition = limb.pivot + rotation * (limb.restPosition - limb.pivot);
                limb.part.localRotation = rotation * limb.restRotation;
            }
            float breath = Mathf.Sin(idleTime * 2.1f) * .013f * (1f - weight);
            body.localPosition = new Vector3(swing * .024f * weight,
                Mathf.Abs(Mathf.Cos(phase)) * Mathf.Lerp(.06f, .085f, runBlend) * weight + breath, -recoil * .045f);
            body.localRotation = Quaternion.Euler(lean - recoil * 9f, swing * 2f * weight, -swing * 2.8f * weight);
            head.localRotation = Quaternion.Euler(-lean * .55f + recoil * 5f, -swing * 3f * weight, swing * 2f * weight);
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

        public void Reset()
        {
            if (!body) return;
            phase = weight = recoil = lean = runBlend = 0;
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
