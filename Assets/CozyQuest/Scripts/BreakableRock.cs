using UnityEngine;

namespace CozyQuest
{
    /// <summary>A rock in the meadow that the hammer breaks for stone. Three blows split it; stone goes in the bag and
    /// the rock is gone, and a new one has pushed up out of the ground two days later.</summary>
    public sealed class BreakableRock : MonoBehaviour
    {
        public int hits = 3, stone = 4, regrowDays = 2;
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
        public string Strike(PlayerBag bag)
        {
            if (Broken) return Lang.T("rock.gone");
            if (left < 0) left = hits;
            if (left == 1 && (!bag || bag.Space < stone)) return Lang.F("rock.bag_full", stone);
            Struck?.Invoke(this);
            // Sharp tools split it in fewer blows.
            left = Mathf.Max(left == 1 || bag && bag.Space >= stone ? 0 : 1, left - PlayerBuffs.Blows); shake = 1f;
            Chips(left == 0 ? 16 : 6);
            if (left > 0) return Lang.F("rock.hit", left);
            bag.Add(Items.Stone, stone);
            Break(VillageClock.Active ? VillageClock.Active.DayNumber : 0);
            VillageSounds.PlayAt(Sfx.RockBreak, transform.position, .9f);
            string ore = Homestead.Ore(bag);
            return Lang.F("rock.broken", stone) + (ore != null ? "   " + ore : "");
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
