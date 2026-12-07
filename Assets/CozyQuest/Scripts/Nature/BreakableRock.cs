using UnityEngine;

namespace CozyQuest
{
    /// <summary>A rock in the meadow that the hammer breaks for stone. Three blows split it into three or four lumps of
    /// stone round where it stood (one stone each, gathered by walking over them); the rock is gone, and a new one has
    /// pushed up out of the ground two days later.</summary>
    public sealed class BreakableRock : MonoBehaviour
    {
        public int hits = 3;
        [Tooltip("The most lumps of stone it breaks into; it may give one fewer.")] public int stone = 4;
        public int regrowDays = 2;
        [Tooltip("Grey chips thrown up by each blow; the meadow's clippings.")] public ParticleSystem chips;
        int left = -1, brokenOn = -1;
        float shake;
        Vector3 rest;
        public bool Broken => brokenOn >= 0;
        /// <summary>Blows still needed to split it.</summary>
        public int Left => left < 0 ? hits : left;
        public int BrokenOn => brokenOn;
        /// <summary>A blow landed (before it is counted): a streamed chunk lifts the rock out of its combined mesh to shake it.</summary>
        public event System.Action<BreakableRock> Struck;
        void Awake() { rest = transform.localPosition; if (left < 0) left = hits; }
        /// <summary>One blow of the hammer. Returns what to say.</summary>
        /// <summary>How many lumps the last rock broken split into.</summary>
        public int Pieces { get; private set; }
        public string Strike(PlayerBag bag)
        {
            if (Broken) return Lang.T("rock.gone");
            if (left < 0) left = hits;
            Struck?.Invoke(this);
            // Sharp tools split it in fewer blows.
            left = Mathf.Max(0, left - PlayerBuffs.Blows); shake = 1f;
            Chips(left == 0 ? 16 : 6);
            if (left > 0) return Lang.F("rock.hit", left);
            Pieces = Random.Range(Mathf.Max(1, stone - 1), stone + 1);
            Scatter(bag, Pieces);
            Break(VillageClock.Active ? VillageClock.Active.DayNumber : 0);
            VillageSounds.PlayAt(Sfx.RockBreak, transform.position, .9f);
            string ore = bag ? Homestead.Ore(bag) : null;
            return Lang.F("rock.broken", Pieces) + (ore != null ? "   " + ore : "");
        }
        // The lumps roll out round where the rock stood, away from whoever broke it.
        void Scatter(PlayerBag bag, int count)
        {
            if (!GroundItems.Active) { bag?.Add(Items.Stone, count); return; }
            Vector3 centre = transform.position, from = bag ? bag.transform.position : centre - Vector3.forward;
            float facing = Mathf.Atan2(centre.z - from.z, centre.x - from.x);
            for (int i = 0; i < count; i++)
            {
                float a = facing + (i - (count - 1) * .5f) * .85f + Random.Range(-.2f, .2f), reach = Random.Range(.8f, 1.2f);
                Vector3 at = centre + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * reach;
                GroundItems.Active.Scatter(Items.Stone, "rubble", centre + Vector3.up * .45f, at, Random.Range(0f, 360f));
            }
        }
        /// <summary>Gone until it regrows; for a blow, and for loading a save.</summary>
        public void Break(int day)
        {
            brokenOn = day; left = hits;
            foreach (Renderer part in GetComponentsInChildren<Renderer>()) part.enabled = false;
            foreach (Collider part in GetComponentsInChildren<Collider>()) part.enabled = false;
        }
        /// <summary>Whole again where it stands now: for a pooled rock moved to a new chunk.</summary>
        public void Respawn() { rest = transform.localPosition; shake = 0f; Regrow(); }
        void Regrow()
        {
            brokenOn = -1; left = hits;
            foreach (Renderer part in GetComponentsInChildren<Renderer>()) part.enabled = true;
            foreach (Collider part in GetComponentsInChildren<Collider>()) part.enabled = true;
        }
        void Update()
        {
            if (Broken)
            {
                if (VillageClock.Active && VillageClock.Active.DayNumber >= brokenOn + regrowDays) Regrow();
                return;
            }
            if (shake <= 0f) return;
            shake = Mathf.MoveTowards(shake, 0f, Time.deltaTime * 4f);
            transform.localPosition = rest + new Vector3(Mathf.Sin(shake * 60f), 0, Mathf.Cos(shake * 47f)) * shake * .03f;
        }
        void Chips(int count)
        {
            if (!chips) return;
            var burst = new ParticleSystem.EmitParams();
            for (int i = 0; i < count; i++)
            {
                burst.position = transform.position + new Vector3(Random.Range(-.3f, .3f), .4f, Random.Range(-.3f, .3f));
                burst.velocity = new Vector3(Random.Range(-1.2f, 1.2f), Random.Range(1f, 2.2f), Random.Range(-1.2f, 1.2f));
                burst.startColor = Color.Lerp(new Color(.5f, .5f, .47f), new Color(.72f, .7f, .64f), Random.value);
                burst.startSize = Random.Range(.05f, .1f);
                chips.Emit(burst, 1);
            }
        }
    }
}
