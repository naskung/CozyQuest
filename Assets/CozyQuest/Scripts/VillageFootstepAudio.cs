using System;
using UnityEngine;
using Object = UnityEngine.Object;

namespace CozyQuest
{
    [Serializable]
    public sealed class FootstepSoundSettings
    {
        [Range(0f, 1f), Tooltip("Overall footstep loudness. Zero mutes footsteps.")]
        public float masterVolume = .8f;
        [Range(0f, 1f)] public float walkingVolume = .22f;
        [Range(0f, 1f)] public float runningVolume = .28f;
    }

    /// <summary>Locally generated, gently filtered soil impacts and grass rustle. No imported audio.</summary>
    public sealed class VillageFootstepAudio : IDisposable
    {
        const int Variations = 8;
        readonly AudioSource source;
        readonly FootstepSoundSettings settings;
        readonly AudioClip[] walking = new AudioClip[Variations];
        readonly AudioClip[] running = new AudioClip[Variations];
        readonly System.Random choice = new System.Random(9137);
        int previous = -1;

        public VillageFootstepAudio(Transform player, FootstepSoundSettings settings)
        {
            this.settings = settings ?? new FootstepSoundSettings();
            var audioObject = new GameObject("Grass and earth footsteps");
            audioObject.transform.SetParent(player, false);
            source = audioObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            source.volume = 1f;
            for (int i = 0; i < Variations; i++)
            {
                walking[i] = Generate(i, false);
                running[i] = Generate(i, true);
            }
        }

        public void Play(float runAmount)
        {
            runAmount = Mathf.Clamp01(runAmount);
            // Exclude the preceding variation, with subtle independent pitch and gain changes.
            int index = previous < 0 ? choice.Next(Variations) : (previous + choice.Next(1, Variations)) % Variations;
            previous = index;
            AudioClip clip = choice.NextDouble() < runAmount ? running[index] : walking[index];
            source.pitch = 1f + ((float)choice.NextDouble() - .5f) * .07f - runAmount * .045f;
            float gain = Mathf.Clamp01(settings.masterVolume)
                * Mathf.Lerp(Mathf.Clamp01(settings.walkingVolume), Mathf.Clamp01(settings.runningVolume), runAmount)
                * Mathf.Lerp(.94f, 1f, (float)choice.NextDouble());
            source.PlayOneShot(clip, gain);
        }

        static AudioClip Generate(int variation, bool run)
        {
            const int rate = 22050;
            var random = new System.Random(641 + variation * 127 + (run ? 4099 : 0));
            float duration = (run ? .205f : .17f) + (float)random.NextDouble() * .015f;
            var samples = new float[Mathf.CeilToInt(rate * duration)];
            float bodyA = 0, bodyB = 0, dc = 0, rustleLow = 0, rustleBase = 0, grain = 0;
            float bodyCutoff = (run ? 165f : 205f) + (float)random.NextDouble() * 35f;
            float bodyFilter = Filter(bodyCutoff, rate);
            float dcFilter = Filter(35f, rate);
            float rustleFilter = Filter(run ? 1600f : 1850f, rate);
            float rustleBaseFilter = Filter(430f, rate);
            float grainFilter = Filter(22f, rate);
            float peak = 0;
            for (int i = 0; i < samples.Length; i++)
            {
                float t = i / (float)rate;
                float noise = (float)random.NextDouble() * 2f - 1f;
                bodyA += bodyFilter * (noise - bodyA);
                bodyB += bodyFilter * (bodyA - bodyB);
                dc += dcFilter * (bodyB - dc);
                float grassNoise = (float)random.NextDouble() * 2f - 1f;
                rustleLow += rustleFilter * (grassNoise - rustleLow);
                rustleBase += rustleBaseFilter * (rustleLow - rustleBase);
                grain += grainFilter * ((float)random.NextDouble() - grain);
                // Rounded attack and a short warm impact; no pitched oscillator or hard click.
                float impact = (1f - Mathf.Exp(-t / .0045f)) * Mathf.Exp(-t / (run ? .038f : .03f));
                // Two irregular pressure/rustle envelopes suggest a soft sole rolling over grass.
                float rustle = (1f - Mathf.Exp(-t / .012f)) * Mathf.Exp(-t / .048f);
                float scuff = Mathf.Exp(-Mathf.Pow((t - .055f - variation * .002f) / .022f, 2f)) * .28f;
                float sample = (bodyB - dc) * impact * (run ? 5.6f : 4.6f)
                    + (rustleLow - rustleBase) * (rustle + scuff) * (.10f + grain * .10f);
                // Explicit zero endpoints prevent clicks even if a variant ends on a transient.
                sample *= Mathf.SmoothStep(0f, 1f, i / 80f)
                    * Mathf.SmoothStep(0f, 1f, (samples.Length - 1 - i) / 330f);
                samples[i] = sample;
                peak = Mathf.Max(peak, Mathf.Abs(sample));
            }
            // Consistent quiet headroom across all sixteen variations; never normalize to full scale.
            float gain = .48f / Mathf.Max(peak, .001f);
            for (int i = 0; i < samples.Length; i++) samples[i] *= gain;
            var clip = AudioClip.Create("Cozy grass-earth " + (run ? "run " : "walk ") + variation, samples.Length, 1, rate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        static float Filter(float cutoff, int rate) => 1f - Mathf.Exp(-2f * Mathf.PI * cutoff / rate);
        public void Stop() { source.Stop(); }
        public void Dispose()
        {
            foreach (AudioClip clip in walking) if (clip) Object.Destroy(clip);
            foreach (AudioClip clip in running) if (clip) Object.Destroy(clip);
            if (source) Object.Destroy(source.gameObject);
        }
    }
}
