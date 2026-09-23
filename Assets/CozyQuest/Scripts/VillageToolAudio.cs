using System;
using UnityEngine;
using Object = UnityEngine.Object;

namespace CozyQuest
{
    [Serializable]
    public sealed class ToolSoundSettings
    {
        [Range(0f, 1f), Tooltip("Overall hoe and axe loudness. Zero mutes tool sounds.")]
        public float masterVolume = .9f;
        [Range(0f, 1f)] public float swingVolume = .24f;
        [Range(0f, 1f)] public float impactVolume = .52f;
    }

    /// <summary>Generated tool whooshes and material impacts. No imported audio clips are required.</summary>
    public sealed class VillageToolAudio : MonoBehaviour
    {
        const int Variations = 5;
        public ToolSoundSettings settings = new ToolSoundSettings();
        [Header("Recorded sounds (Kenney, CC0). Left empty, the generated ones play instead.")]
        [Tooltip("The crisp bite of an axe blade into wood.")] public AudioClip[] woodBite = System.Array.Empty<AudioClip>();
        [Tooltip("The heavy body of a hit on a trunk.")] public AudioClip[] woodBody = System.Array.Empty<AudioClip>();
        [Tooltip("A hoe thudding into soil.")] public AudioClip[] soilBody = System.Array.Empty<AudioClip>();
        [Tooltip("Loose grit and leaves.")] public AudioClip[] grit = System.Array.Empty<AudioClip>();
        [Tooltip("A trunk groaning as it goes over.")] public AudioClip[] creaks = System.Array.Empty<AudioClip>();
        public int SwingCount { get; private set; }
        public int ImpactCount { get; private set; }
        public ToolKind LastSwing { get; private set; }
        public ToolKind LastImpact { get; private set; }

        AudioSource swingSource;
        AudioSource impactSource;
        AudioSource fallSource;
        AudioSource layerSource;
        AudioClip creak, crash;
        readonly AudioClip[] hoeSwings = new AudioClip[Variations];
        readonly AudioClip[] axeSwings = new AudioClip[Variations];
        readonly AudioClip[] hoeImpacts = new AudioClip[Variations];
        readonly AudioClip[] axeImpacts = new AudioClip[Variations];
        readonly System.Random variation = new System.Random(44291);
        int previousHoeSwing = -1;
        int previousAxeSwing = -1;
        int previousHoeImpact = -1;
        int previousAxeImpact = -1;

        void Awake()
        {
            Transform root = new GameObject("Tool action audio").transform;
            root.SetParent(transform, false);
            swingSource = Source("Tool swing", root);
            impactSource = Source("Tool impact", root);
            fallSource = Source("Tree fall", root);
            layerSource = Source("Tool impact layer", root);
            creak = GenerateCreak(); crash = GenerateCrash();
            for (int i = 0; i < Variations; i++)
            {
                hoeSwings[i] = GenerateSwing(ToolKind.Hoe, i);
                axeSwings[i] = GenerateSwing(ToolKind.Axe, i);
                hoeImpacts[i] = GenerateImpact(ToolKind.Hoe, i);
                axeImpacts[i] = GenerateImpact(ToolKind.Axe, i);
            }
        }

        public void PlaySwing(ToolKind kind)
        {
            if (kind != ToolKind.Hoe && kind != ToolKind.Axe) return;
            SwingCount++;
            LastSwing = kind;
            swingSource.pitch = 1f + RandomRange(-.025f, .025f);
            AudioClip clip = kind == ToolKind.Axe
                ? axeSwings[NextClip(ref previousAxeSwing)]
                : hoeSwings[NextClip(ref previousHoeSwing)];
            swingSource.PlayOneShot(clip,
                Mathf.Clamp01(settings.masterVolume) * Mathf.Clamp01(settings.swingVolume) * RandomRange(.93f, 1f));
        }

        public void PlayImpact(ToolKind kind)
        {
            if (kind != ToolKind.Hoe && kind != ToolKind.Axe) return;
            ImpactCount++;
            LastImpact = kind;
            float volume = Mathf.Clamp01(settings.masterVolume) * Mathf.Clamp01(settings.impactVolume) * RandomRange(.94f, 1f);
            // Recorded: an axe is a sharp bite over a deep wooden knock; a hoe a dull thud with a spray of grit.
            AudioClip[] body = kind == ToolKind.Axe ? woodBody : soilBody, layer = kind == ToolKind.Axe ? woodBite : grit;
            if (body.Length > 0)
            {
                impactSource.pitch = RandomRange(.93f, 1.05f);
                impactSource.PlayOneShot(Pick(body, ref kind == ToolKind.Axe ? ref previousAxeImpact : ref previousHoeImpact), volume);
                if (layer.Length > 0)
                {
                    layerSource.pitch = RandomRange(.9f, 1.08f);
                    layerSource.PlayOneShot(layer[variation.Next(layer.Length)], volume * (kind == ToolKind.Axe ? .75f : .45f));
                }
                return;
            }
            impactSource.pitch = 1f + RandomRange(-.018f, .018f);
            AudioClip clip = kind == ToolKind.Axe
                ? axeImpacts[NextClip(ref previousAxeImpact)]
                : hoeImpacts[NextClip(ref previousHoeImpact)];
            impactSource.PlayOneShot(clip, volume);
        }
        AudioClip Pick(AudioClip[] clips, ref int previous)
        {
            int index = clips.Length == 1 ? 0 : previous < 0 ? variation.Next(clips.Length) : (previous + variation.Next(1, clips.Length)) % clips.Length;
            previous = index;
            return clips[index];
        }

        // A felled tree: the trunk groans as it goes over, then the crown lands in a heavy, leafy crash.
        // Neither is a tool impact, so neither touches the swing and impact counters.
        public void PlayTreeCreak()
        {
            float volume = Mathf.Clamp01(settings.masterVolume) * Mathf.Clamp01(settings.impactVolume);
            // A big trunk groans lower than a floorboard, so the recorded creak is pitched down.
            if (creaks.Length > 0) { fallSource.pitch = RandomRange(.62f, .72f); fallSource.PlayOneShot(creaks[variation.Next(creaks.Length)], volume * .9f); return; }
            fallSource.pitch = 1f + RandomRange(-.04f, .04f);
            fallSource.PlayOneShot(creak, volume * .8f);
        }
        public void PlayTreeFall()
        {
            float volume = Mathf.Clamp01(settings.masterVolume) * Mathf.Clamp01(settings.impactVolume);
            // Recorded: a slow, heavy wooden knock and a soft thump under a rush of leaves.
            if (woodBody.Length > 0 && soilBody.Length > 0)
            {
                fallSource.pitch = RandomRange(.58f, .66f);
                fallSource.PlayOneShot(woodBody[variation.Next(woodBody.Length)], volume);
                fallSource.PlayOneShot(soilBody[variation.Next(soilBody.Length)], volume * .9f);
                if (grit.Length > 0) { layerSource.pitch = RandomRange(.7f, .8f); layerSource.PlayOneShot(grit[variation.Next(grit.Length)], volume * .7f); }
                return;
            }
            fallSource.pitch = 1f + RandomRange(-.03f, .03f);
            fallSource.PlayOneShot(crash, volume);
        }

        static AudioSource Source(string name, Transform parent)
        {
            var source = new GameObject(name).AddComponent<AudioSource>();
            source.transform.SetParent(parent, false);
            source.playOnAwake = false;
            source.spatialBlend = .08f;
            source.volume = 1f;
            return source;
        }

        static AudioClip GenerateSwing(ToolKind kind, int variation)
        {
            const int rate = 22050;
            float duration = (kind == ToolKind.Axe ? .27f : .23f) + variation * .008f;
            int count = Mathf.CeilToInt(rate * duration);
            var samples = new float[count];
            var random = new System.Random((kind == ToolKind.Axe ? 1277 : 983) + variation * 331);
            float low = 0f, air = 0f, hiss = 0f, peak = 0f;
            float lowFilter = Filter(kind == ToolKind.Axe ? 680f : 890f, rate);
            float airFilter = Filter(kind == ToolKind.Axe ? 2500f : 3200f, rate);
            float hissFilter = Filter(6200f, rate);
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)rate;
                float noise = (float)random.NextDouble() * 2f - 1f;
                low += lowFilter * (noise - low);
                float high = noise - low;
                air += airFilter * (high - air);
                hiss += hissFilter * ((float)random.NextDouble() * 2f - 1f - hiss);
                // Air pressure swells as the head travels, then peels away after the strike. There is
                // no pitched oscillator here, so repeated swings do not read as a synthetic "whoop".
                float rise = Mathf.SmoothStep(0f, 1f, t / (.040f + variation * .003f));
                float fall = Mathf.SmoothStep(1f, 0f, (t - duration * .30f) / (duration * .70f));
                float flutter = 1f + Mathf.Sin(t * (43f + variation * 7f)) * .11f
                    + Mathf.Sin(t * (91f + variation * 5f)) * .055f;
                float sample = (air * .82f + high * .17f + hiss * .08f) * rise * fall * flutter;
                sample *= Mathf.SmoothStep(0f, 1f, i / 50f) * Mathf.SmoothStep(0f, 1f, (count - 1 - i) / 95f);
                samples[i] = sample;
                peak = Mathf.Max(peak, Mathf.Abs(sample));
            }
            return Clip(kind == ToolKind.Axe ? "Cozy axe whoosh " + variation : "Cozy hoe whoosh " + variation,
                samples, rate, peak, .30f);
        }

        static AudioClip GenerateImpact(ToolKind kind, int variation)
        {
            const int rate = 22050;
            float duration = (kind == ToolKind.Axe ? .31f : .245f) + variation * .008f;
            int count = Mathf.CeilToInt(rate * duration);
            var samples = new float[count];
            var random = new System.Random((kind == ToolKind.Axe ? 5279 : 3119) + variation * 449);
            float low = 0f, low2 = 0f, grain = 0f, peak = 0f;
            float cutoff = kind == ToolKind.Axe ? 1850f : 1050f;
            float lowFilter = Filter(cutoff, rate);
            float bodyHz = (kind == ToolKind.Axe ? 126f : 78f) + variation * 3.7f;
            float upperHz = kind == ToolKind.Axe ? 268f + variation * 9f : 163f + variation * 6f;
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)rate;
                float noise = (float)random.NextDouble() * 2f - 1f;
                low += lowFilter * (noise - low);
                low2 += Filter(kind == ToolKind.Axe ? 390f : 250f, rate) * (low - low2);
                grain += Filter(kind == ToolKind.Axe ? 4800f : 2600f, rate) * ((float)random.NextDouble() * 2f - 1f - grain);
                float body = Mathf.Sin(Mathf.PI * 2f * bodyHz * t) * Mathf.Exp(-t / (kind == ToolKind.Axe ? .10f : .072f));
                float upper = Mathf.Sin(Mathf.PI * 2f * upperHz * t + .6f) * Mathf.Exp(-t / (kind == ToolKind.Axe ? .046f : .030f));
                float strike = (1f - Mathf.Exp(-t / .0022f)) * Mathf.Exp(-t / (kind == ToolKind.Axe ? .022f : .018f));
                float tail = Mathf.SmoothStep(0f, 1f, (t - .018f) / .025f) * Mathf.Exp(-(t - .018f) / (kind == ToolKind.Axe ? .072f : .052f));
                float sample;
                if (kind == ToolKind.Axe)
                {
                    // A wood crack, low trunk resonance and a few dry fibre chips after the blade bites.
                    float crack = (low - low2) * strike * 1.35f + grain * strike * .26f;
                    float fibres = (low - low2) * tail * .28f + grain * tail * .15f;
                    sample = crack + body * .50f + upper * .19f + fibres;
                }
                else
                {
                    // Soil has a heavy centre, loose grit at impact and a short scrape as the hoe settles.
                    float thump = low2 * strike * 1.95f + body * .68f;
                    float dirt = (low - low2) * strike * .52f + grain * tail * .19f;
                    sample = thump + upper * .11f + dirt;
                }
                sample *= Mathf.SmoothStep(0f, 1f, i / 28f) * Mathf.SmoothStep(0f, 1f, (count - 1 - i) / 130f);
                samples[i] = sample;
                peak = Mathf.Max(peak, Mathf.Abs(sample));
            }
            return Clip(kind == ToolKind.Axe ? "Cozy axe on wood " + variation : "Cozy hoe in soil " + variation,
                samples, rate, peak, .42f);
        }

        static AudioClip GenerateCreak()
        {
            const int rate = 22050;
            const float duration = .9f;
            int count = Mathf.CeilToInt(rate * duration);
            var samples = new float[count];
            var random = new System.Random(6151);
            float phase = 0f, tone = 0f, grit = 0f, peak = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)rate;
                // Fibres tearing: a falling, stick-slip groan with a little dry grit on top.
                phase += Mathf.Lerp(150f, 82f, t / duration) / rate;
                float saw = (phase % 1f) * 2f - 1f;
                tone += Filter(720f, rate) * (saw - tone);
                grit += Filter(3400f, rate) * ((float)random.NextDouble() * 2f - 1f - grit);
                float slip = .55f + .45f * Mathf.Abs(Mathf.Sin(t * 71f + Mathf.Sin(t * 13f) * 2f));
                float envelope = Mathf.SmoothStep(0f, 1f, t / .06f) * Mathf.SmoothStep(1f, 0f, (t - duration * .45f) / (duration * .55f));
                float sample = (tone * .8f * slip + grit * .12f * slip) * envelope;
                sample *= Mathf.SmoothStep(0f, 1f, (count - 1 - i) / 120f);
                samples[i] = sample; peak = Mathf.Max(peak, Mathf.Abs(sample));
            }
            return Clip("Cozy trunk creak", samples, rate, peak, .32f);
        }
        static AudioClip GenerateCrash()
        {
            const int rate = 22050;
            const float duration = 1.5f;
            int count = Mathf.CeilToInt(rate * duration);
            var samples = new float[count];
            var random = new System.Random(7717);
            float low = 0f, low2 = 0f, leaves = 0f, leavesLow = 0f, peak = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)rate;
                float noise = (float)random.NextDouble() * 2f - 1f;
                low += Filter(420f, rate) * (noise - low);
                low2 += Filter(140f, rate) * (low - low2);
                leaves += Filter(5200f, rate) * (noise - leaves);
                leavesLow += Filter(1400f, rate) * (leaves - leavesLow);
                // A heavy body thump, a ground rumble, and a long rustle of leaves settling around it.
                float thump = Mathf.Sin(Mathf.PI * 2f * 47f * t) * Mathf.Exp(-t / .16f) + low2 * 2.4f * Mathf.Exp(-t / .3f);
                float crack = (low - low2) * Mathf.Exp(-t / .03f) * 1.4f;
                float crackle = (random.NextDouble() < .012 ? 1f : 0f) * Mathf.Exp(-t / .5f);
                float rustle = (leaves - leavesLow) * (.35f + crackle * 2f) * Mathf.SmoothStep(0f, 1f, t / .02f) * Mathf.Exp(-t / .55f);
                float sample = thump * .9f + crack + rustle;
                sample *= Mathf.SmoothStep(0f, 1f, i / 24f) * Mathf.SmoothStep(0f, 1f, (count - 1 - i) / 400f);
                samples[i] = sample; peak = Mathf.Max(peak, Mathf.Abs(sample));
            }
            return Clip("Cozy tree crash", samples, rate, peak, .45f);
        }

        static AudioClip Clip(string name, float[] samples, int rate, float peak, float ceiling)
        {
            float gain = ceiling / Mathf.Max(peak, .001f);
            for (int i = 0; i < samples.Length; i++) samples[i] *= gain;
            var clip = AudioClip.Create(name, samples.Length, 1, rate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        static float Filter(float cutoff, int rate) => 1f - Mathf.Exp(-2f * Mathf.PI * cutoff / rate);
        float RandomRange(float min, float max) => Mathf.Lerp(min, max, (float)variation.NextDouble());
        int NextClip(ref int previous)
        {
            int index = previous < 0 ? variation.Next(Variations) : (previous + variation.Next(1, Variations)) % Variations;
            previous = index;
            return index;
        }

        void OnDestroy()
        {
            foreach (AudioClip clip in hoeSwings) if (clip) Object.Destroy(clip);
            foreach (AudioClip clip in axeSwings) if (clip) Object.Destroy(clip);
            foreach (AudioClip clip in hoeImpacts) if (clip) Object.Destroy(clip);
            foreach (AudioClip clip in axeImpacts) if (clip) Object.Destroy(clip);
            if (creak) Object.Destroy(creak);
            if (crash) Object.Destroy(crash);
        }
    }
}
