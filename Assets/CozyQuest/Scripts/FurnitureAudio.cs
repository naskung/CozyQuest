using System.Collections.Generic;
using UnityEngine;

namespace CozyQuest
{
    /// <summary>The homestead's running sounds: a fire crackling, a pot on the boil, a saw, a loom, the mill, bees at the
    /// hive, a fountain, the music box; and out on the wide lands, the waterfalls (heard from further off). Every frame each
    /// working piece near the wanderer asks for its loop; the nearest four play, from where they stand, and fade in and
    /// out, so a busy homestead never makes a voice per piece.</summary>
    [DefaultExecutionOrder(100)]
    public sealed class FurnitureAudio : MonoBehaviour
    {
        const int Voices = 4;
        const float Hear = 16f;
        struct Wish { public Vector3 at; public LoopSound loop; public float distance; }
        static readonly List<Wish> wishes = new List<Wish>();
        static FurnitureAudio active;
        readonly AudioSource[] sources = new AudioSource[Voices];
        readonly LoopSound[] playing = new LoopSound[Voices];
        readonly Vector3[] where = new Vector3[Voices];
        /// <summary>Where the loops are heard from: the wanderer.</summary>
        public static Transform Listener { get; private set; }
        /// <summary>How many loops are sounding, for the checks.</summary>
        public static int Sounding { get { int n = 0; if (active) foreach (AudioSource s in active.sources) if (s && s.isPlaying && s.volume > .01f) n++; return n; } }
        public static LoopSound[] Playing => active ? active.playing : new LoopSound[0];

        void OnEnable() { active = this; Build(); }
        void OnDisable() { if (active == this) active = null; }
        void Build()
        {
            if (sources[0]) return;
            var root = new GameObject("Homestead loops").transform;
            root.SetParent(transform, false);
            for (int i = 0; i < Voices; i++)
            {
                var source = new GameObject("Loop " + (i + 1)).AddComponent<AudioSource>();
                source.transform.SetParent(root, false);
                source.loop = true; source.playOnAwake = false; source.spatialBlend = 1f; source.volume = 0f;
                source.rolloffMode = AudioRolloffMode.Linear; source.minDistance = 1.5f; source.maxDistance = Hear;
                sources[i] = source;
            }
        }
        /// <summary>A piece at work asks to be heard this frame.</summary>
        public static void Want(Vector3 at, LoopSound loop)
        {
            if (!Listener || loop == LoopSound.None) return;
            float distance = (Listener.position - at).magnitude;
            if (distance < Reach(loop)) wishes.Add(new Wish { at = at, loop = loop, distance = distance });
        }
        void Update()
        {
            if (!Listener) Listener = FindAnyObjectByType<VillagePlayer>()?.transform;
        }
        void LateUpdate()
        {
            VillageSoundBank bank = VillageSounds.Bank;
            wishes.Sort((a, b) => a.distance.CompareTo(b.distance));
            var taken = new bool[Voices];
            int count = Mathf.Min(Voices, wishes.Count);
            var chosen = new List<Wish>(wishes.GetRange(0, count));
            // A voice keeps the loop it is already playing from the same place, so nothing restarts as you move about.
            for (int w = chosen.Count - 1; w >= 0; w--)
                for (int i = 0; i < Voices; i++)
                    if (!taken[i] && playing[i] == chosen[w].loop && (where[i] - chosen[w].at).sqrMagnitude < .25f && sources[i].isPlaying)
                    { taken[i] = true; Fade(i, 1f); chosen.RemoveAt(w); break; }
            foreach (Wish wish in chosen)
            {
                AudioClip clip = bank ? bank.Loop(wish.loop) : null;
                if (!clip) continue;
                for (int i = 0; i < Voices; i++)
                {
                    if (taken[i]) continue;
                    taken[i] = true;
                    AudioSource source = sources[i];
                    source.clip = clip; source.transform.position = wish.at; source.volume = 0f;
                    source.maxDistance = Reach(wish.loop); source.minDistance = wish.loop == LoopSound.Waterfall ? 4f : 1.5f;
                    source.time = Random.Range(0f, clip.length * .9f);
                    source.pitch = wish.loop == LoopSound.Swing ? 1f : Random.Range(.96f, 1.04f);
                    source.Play();
                    playing[i] = wish.loop; where[i] = wish.at;
                    break;
                }
            }
            for (int i = 0; i < Voices; i++) if (!taken[i]) Fade(i, 0f);
            wishes.Clear();
        }
        void Fade(int i, float to)
        {
            AudioSource source = sources[i];
            if (!source) return;
            float level = to * (VillageSounds.Active ? VillageSounds.Active.effectsVolume : 1f) * Level(playing[i]);
            source.volume = Mathf.MoveTowards(source.volume, level, Time.deltaTime * 1.5f);
            if (to <= 0f && source.volume <= 0f && source.isPlaying) { source.Stop(); playing[i] = LoopSound.None; }
        }
        /// <summary>How far off a loop is heard: a waterfall carries much further than a piece at work.</summary>
        static float Reach(LoopSound loop) => loop == LoopSound.Waterfall ? 36f : Hear;
        static float Level(LoopSound loop) => loop switch
        {
            LoopSound.Fire => .55f, LoopSound.Bees => .35f, LoopSound.Fountain => .4f, LoopSound.MusicBox => .45f, LoopSound.Clock => .3f,
            LoopSound.Anvil => .5f, LoopSound.Saw => .45f, LoopSound.Waterfall => .7f, _ => .42f,
        };
    }
}
