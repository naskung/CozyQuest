using UnityEngine;
using UnityEngine.Rendering;

namespace CozyQuest
{
    /// <summary>Smoke from a chimney, a sign somebody is home: thicker at breakfast, midday and supper, through the night
    /// only a thread from the banked fire; the bakery's before dawn, the forge's through the working day, the inn's from
    /// morning to late. More in winter, less in summer. One small particle system a chimney, casting no shadow.</summary>
    [RequireComponent(typeof(ParticleSystem))]
    public sealed class ChimneySmoke : MonoBehaviour
    {
        public enum Fire { Home, Bakery, Forge, Inn }
        public Fire fire;
        [Tooltip("0..1: this household's own habits (when its fire is stoked, and how much).")] public float habit;
        ParticleSystem system;
        float shown = -1f;

        void OnEnable() => system = GetComponent<ParticleSystem>();
        void Update()
        {
            VillageClock clock = VillageClock.Active;
            float rate = Rate(clock ? clock.Hour : 12f) * (clock ? Seasonal(clock.Season) : 1f);
            if (Mathf.Abs(rate - shown) < .02f) return;
            ParticleSystem.EmissionModule emission = system.emission;
            emission.rateOverTime = rate; shown = rate;
        }
        /// <summary>Puffs a second at this hour.</summary>
        public float Rate(float h)
        {
            float w = habit;
            switch (fire)
            {
                case Fire.Bakery: return h >= 3.5f + w && h < 11f ? 2.2f : h >= 11f && h < 16f ? .9f : .35f;
                case Fire.Forge: return h >= 7.4f && h < 17.6f ? 2.4f : 0f;
                case Fire.Inn: return h >= 6f && h < 23f ? 1.5f : .45f;
                default:
                    if (h >= 5.8f + w * .9f && h < 8.4f + w * .5f) return 1.7f;
                    if (h >= 11.4f + w * .4f && h < 12.9f) return 1.1f;
                    if (h >= 16.8f + w && h < 20.6f + w * 1.2f) return 1.6f;
                    return .32f;
            }
        }
        static float Seasonal(Season season) => season == Season.Winter ? 1.5f : season == Season.Autumn ? 1.2f : season == Season.Summer ? .55f : 1f;

        /// <summary>Where a build kit chimney's mouth is, in its block's space, or null for a block with no mouth (a
        /// chimney's shaft, anything else).</summary>
        public static Vector3? TopOf(BlockType block)
        {
            if (block == null) return null;
            // The town kit's chimneys smoke from the top of their stack.
            if (block.span > 1 && (block.design == "town_chimney" || block.design == "town_chimney_top") && block.mesh)
            {
                Bounds b = block.mesh.bounds;
                return new Vector3(b.center.x, b.max.y - .05f, b.center.z);
            }
            return TopOf(block.design);
        }
        public static Vector3? TopOf(string design) => design == "chimney" ? new Vector3(0f, 1.13f, 0f) : design == "chimney_roof" ? new Vector3(.15f, 1.61f, -.12f) : (Vector3?)null;

        /// <summary>A chimney's smoke at <paramref name="top"/> (the pot's mouth, in the world).</summary>
        public static ChimneySmoke Make(Transform parent, Vector3 top, Material puff, Fire fire, float habit)
        {
            var go = new GameObject("Chimney smoke");
            go.transform.SetParent(parent, false);
            go.transform.position = top;
            var system = go.AddComponent<ParticleSystem>();
            system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ParticleSystem.MainModule main = system.main;
            main.duration = 5f; main.loop = true; main.prewarm = true; main.playOnAwake = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(5f, 7.5f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(.22f, .36f);
            main.startSize = new ParticleSystem.MinMaxCurve(.32f, .46f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(.95f, .94f, .92f, .55f), new Color(.86f, .85f, .84f, .5f));
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 40; main.gravityModifier = -.012f;
            ParticleSystem.EmissionModule emission = system.emission; emission.rateOverTime = 1f;
            ParticleSystem.ShapeModule shape = system.shape;
            shape.shapeType = ParticleSystemShapeType.Cone; shape.angle = 7f; shape.radius = .05f; shape.rotation = new Vector3(-90f, 0f, 0f);
            // Drifting away on the breeze as it rises.
            ParticleSystem.VelocityOverLifetimeModule drift = system.velocityOverLifetime;
            drift.enabled = true; drift.space = ParticleSystemSimulationSpace.World;
            drift.x = new ParticleSystem.MinMaxCurve(.12f, .24f); drift.y = new ParticleSystem.MinMaxCurve(0f, .05f); drift.z = new ParticleSystem.MinMaxCurve(.02f, .09f);
            ParticleSystem.SizeOverLifetimeModule grow = system.sizeOverLifetime;
            grow.enabled = true; grow.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, .45f), new Keyframe(.3f, 1.4f), new Keyframe(1f, 3.2f)));
            ParticleSystem.ColorOverLifetimeModule fade = system.colorOverLifetime;
            var gradient = new Gradient();
            gradient.SetKeys(new[]{ new GradientColorKey(Color.white, 0f), new GradientColorKey(new Color(.9f, .9f, .92f), 1f) },
                new[]{ new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, .12f), new GradientAlphaKey(.6f, .55f), new GradientAlphaKey(0f, 1f) });
            fade.enabled = true; fade.color = new ParticleSystem.MinMaxGradient(gradient);
            ParticleSystem.RotationOverLifetimeModule turn = system.rotationOverLifetime;
            turn.enabled = true; turn.z = new ParticleSystem.MinMaxCurve(-.35f, .35f);
            ParticleSystem.NoiseModule noise = system.noise;
            noise.enabled = true; noise.strength = .12f; noise.frequency = .45f; noise.scrollSpeed = .2f; noise.quality = ParticleSystemNoiseQuality.Low;
            var look = go.GetComponent<ParticleSystemRenderer>();
            look.sharedMaterial = puff; look.renderMode = ParticleSystemRenderMode.Billboard;
            look.shadowCastingMode = ShadowCastingMode.Off; look.receiveShadows = false; look.maxParticleSize = 1f;
            var smoke = go.AddComponent<ChimneySmoke>();
            smoke.fire = fire; smoke.habit = habit;
            system.Play();
            return smoke;
        }
    }
}
