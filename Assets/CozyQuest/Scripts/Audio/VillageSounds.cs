using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CozyQuest
{
    /// <summary>Plays the village's recorded sounds: a small pool of voices for one-off effects, and the
    /// meadow and breeze beds underneath, the breeze rising and falling with the wind's gusts, and crickets taking over
    /// from the meadow after dark.</summary>
    public sealed class VillageSounds : MonoBehaviour
    {
        public VillageSoundBank bank;
        [Range(0f, 1f)] public float effectsVolume = .9f;
        [Range(0f, 1f)] public float ambienceVolume = 1f;
        const int Voices = 14;
        static VillageSounds active;
        readonly AudioSource[] voices = new AudioSource[Voices];
        readonly System.Random random = new System.Random(1717);
        readonly Dictionary<VillageSoundBank.Sound, int> lastTake = new Dictionary<VillageSoundBank.Sound, int>();
        AudioSource meadow, breeze, night;
        float fadeIn;
        /// <summary>How many sounds have been played this session, for the play check.</summary>
        public static int Played { get; private set; }
        public static VillageSoundBank Bank => active ? active.bank : null;
        public static VillageSounds Active => active;

        void Awake() => BuildVoices();
        // The voices are not serialized, so a script reload during play empties them; they are rebuilt then too.
        void BuildVoices()
        {
            Transform stale = transform.Find("Village sound voices");
            if (stale) Destroy(stale.gameObject);
            Transform root = new GameObject("Village sound voices").transform;
            root.SetParent(transform, false);
            for (int i = 0; i < Voices; i++) voices[i] = Voice(root, "Voice " + (i + 1), false);
            meadow = Voice(root, "Meadow ambience", true);
            breeze = Voice(root, "Breeze ambience", true);
            night = Voice(root, "Night ambience", true);
        }
        void OnEnable()
        {
            if (!voices[0] || !meadow) BuildVoices();
            active = this;
            if (!bank) return;
            StartLoop(meadow, bank.meadow, 0f);
            StartLoop(breeze, bank.breeze, .37f);
            StartLoop(night, bank.night, .6f);
            if (!GetComponent<FurnitureAudio>()) gameObject.AddComponent<FurnitureAudio>();
        }
        void OnDisable() { if (active == this) active = null; }
        static AudioSource Voice(Transform root, string name, bool loop)
        {
            var source = new GameObject(name).AddComponent<AudioSource>();
            source.transform.SetParent(root, false);
            source.playOnAwake = false; source.loop = loop; source.spatialBlend = 0f; source.volume = 0f;
            return source;
        }
        void StartLoop(AudioSource source, AudioClip clip, float offset)
        {
            if (!clip) return;
            source.clip = clip; source.volume = 0f;
            source.time = clip.length * offset;
            source.Play();
        }
        void Update()
        {
            if (!bank) return;
            // Ambience eases in over two seconds, and the breeze swells when a gust crosses the meadow.
            fadeIn = Mathf.MoveTowards(fadeIn, 1f, Time.deltaTime * .5f);
            VillageWind wind = VillageWind.Active;
            float gust = wind ? Mathf.Clamp(wind.strength * (.55f + .75f * wind.Gust), 0f, 1.6f) : 1f;
            float dark = VillageClock.Active ? VillageClock.Active.Night : 0f;
            meadow.volume = bank.meadowVolume * ambienceVolume * fadeIn * (1f - .7f * dark);
            if (night) night.volume = bank.nightVolume * ambienceVolume * fadeIn * dark;
            breeze.volume = Mathf.MoveTowards(breeze.volume, bank.breezeVolume * ambienceVolume * fadeIn * gust, Time.deltaTime * .3f);
        }

        public static bool Play(Sfx sfx, float gain = 1f, float pitch = 1f) => active && active.bank && active.PlayOne(active.bank.Get(sfx), gain, pitch);
        public static bool Play(VillageSoundBank.Sound sound, float gain = 1f, float pitch = 1f) => active && active.PlayOne(sound, gain, pitch);
        /// <summary>Plays a small real-world call from its creature rather than the centre of the camera. The voice pool
        /// remains shared, so a busy meadow never creates one AudioSource per animal.</summary>
        public static bool PlayAt(VillageSoundBank.Sound sound, Vector3 position, float gain = 1f, float pitch = 1f)
            => active && active.PlayOne(sound, gain, pitch, position);
        /// <summary>A one-off sound from a place in the world: a furnishing, an animal, a station.</summary>
        public static bool PlayAt(Sfx sfx, Vector3 position, float gain = 1f, float pitch = 1f) => active && active.bank && active.PlayOne(active.bank.Get(sfx), gain, pitch, position);
        public static void PlayLater(Sfx sfx, float delay, float gain = 1f)
        {
            if (active) active.StartCoroutine(active.After(delay, sfx, gain));
        }
        IEnumerator After(float delay, Sfx sfx, float gain)
        {
            yield return new WaitForSeconds(delay);
            Play(sfx, gain);
        }
        bool PlayOne(VillageSoundBank.Sound sound, float gain, float pitch, Vector3? position = null)
        {
            if (sound == null || sound.Empty) return false;
            // A free voice if there is one; otherwise the one closest to finishing, so a falling tree is never cut short by footsteps.
            AudioSource voice = null; float least = float.MaxValue;
            foreach (AudioSource candidate in voices)
            {
                if (!candidate.isPlaying) { voice = candidate; break; }
                float left = candidate.clip ? candidate.clip.length - candidate.time : 0f;
                if (left < least) { least = left; voice = candidate; }
            }
            // Never the same take twice running.
            int take = random.Next(sound.clips.Length);
            if (sound.clips.Length > 1 && lastTake.TryGetValue(sound, out int previous) && take == previous) take = (take + 1 + random.Next(sound.clips.Length - 1)) % sound.clips.Length;
            lastTake[sound] = take;
            voice.clip = sound.clips[take];
            voice.spatialBlend = position.HasValue ? 1f : 0f;
            if (position.HasValue)
            {
                voice.transform.position = position.Value;
                voice.rolloffMode = AudioRolloffMode.Linear;
                voice.minDistance = 2f;
                voice.maxDistance = 18f;
            }
            voice.pitch = Mathf.Lerp(sound.pitch.x, sound.pitch.y, (float)random.NextDouble()) * pitch;
            voice.volume = Mathf.Clamp01(sound.volume * gain * effectsVolume * Mathf.Lerp(.9f, 1f, (float)random.NextDouble()));
            voice.Play();
            Played++;
            return true;
        }
    }
}
