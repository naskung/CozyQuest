using System.Collections.Generic;
using UnityEngine;

namespace CozyQuest
{
    /// <summary>Keeps a few creatures of one kind (Monster) about a place in the woods: each brought in at a spot it can
    /// stand on (dry, room, out of the village) within the spawner's reach, and brought in again a while after it dies. Some
    /// only come out by night (skeletons, bats): at dawn those out of the wanderer's sight go. The village is safe: no
    /// creature goes into it (Safe).</summary>
    public sealed class MonsterSpawner : MonoBehaviour
    {
        [Tooltip("The creature, laid out and put away (inactive): copies of it are what walk about.")] public Monster template;
        public int count = 3;
        public float radius = 8f;
        [Tooltip("Seconds after one dies before another comes.")] public float respawn = 45f;
        [Tooltip("Out only between these hours (village time); from = to: always.")] public int fromHour, toHour;
        [Tooltip("The village (no creature goes in): quads of corners, x and z, four to each.")] public Vector2[] safeCorners = new Vector2[0];
        static readonly List<Vector2[]> safe = new List<Vector2[]>();
        readonly List<Monster> kept = new List<Monster>();
        readonly List<float> due = new List<float>();
        public IReadOnlyList<Monster> Kept => kept;

        static int live;
        // Every spawner carries the same village; the first one on lays it out, the last one off takes it away.
        void OnEnable()
        {
            if (live++ == 0)
                for (int i = 0; i + 3 < safeCorners.Length; i += 4) safe.Add(new[]{ safeCorners[i], safeCorners[i + 1], safeCorners[i + 2], safeCorners[i + 3] });
        }
        void OnDisable() { if (--live == 0) safe.Clear(); }
        /// <summary>Whether a point is in the village, where no creature goes.</summary>
        public static bool Safe(Vector3 p)
        {
            var q = new Vector2(p.x, p.z);
            foreach (Vector2[] quad in safe) if (Inside(q, quad)) return true;
            // The wide lands' hamlets are as safe as the village.
            return WideLands.Has(p.x, p.z, LandFlag.Settle);
        }
        static bool Inside(Vector2 p, Vector2[] poly)
        {
            bool inside = false;
            for (int i = 0, j = poly.Length - 1; i < poly.Length; j = i++)
                if ((poly[i].y > p.y) != (poly[j].y > p.y) && p.x < (poly[j].x - poly[i].x) * (p.y - poly[i].y) / (poly[j].y - poly[i].y) + poly[i].x) inside = !inside;
            return inside;
        }
        bool Out
        {
            get
            {
                if (fromHour == toHour) return true;
                float h = VillageClock.Active ? VillageClock.Active.Hour : 12f;
                return fromHour < toHour ? h >= fromHour && h < toHour : h >= fromHour || h < toHour;
            }
        }
        void Start()
        {
            if (!template) return;
            template.gameObject.SetActive(false);
            for (int i = 0; i < count; i++)
            {
                Monster m = Instantiate(template, transform);
                m.name = template.name + " " + (i + 1);
                kept.Add(m); due.Add(Random.Range(0f, 4f));
            }
        }
        void Update()
        {
            bool open = Out;
            Transform wanderer = PlayerVitals.Active ? PlayerVitals.Active.transform : null;
            for (int i = 0; i < kept.Count; i++)
            {
                Monster m = kept[i];
                if (!m) continue;
                if (m.gameObject.activeSelf)
                {
                    // Out of its hours, it goes when the wanderer is not looking (well away).
                    if (!open && !m.Chasing && (!wanderer || Vector3.Distance(wanderer.position, m.transform.position) > 14f)) m.gameObject.SetActive(false);
                    else if (m.Health <= 0f) due[i] = Time.time + respawn;
                    continue;
                }
                if (!open || Time.time < due[i]) continue;
                if (Spot(out Vector3 at) && (!wanderer || Vector3.Distance(wanderer.position, at) > 9f))
                {
                    m.gameObject.SetActive(true);
                    m.Revive(at);
                }
                else due[i] = Time.time + 2f;
            }
        }
        /// <summary>Somewhere within reach a creature can stand: dry, room for it, out of the village.</summary>
        bool Spot(out Vector3 at)
        {
            for (int tries = 0; tries < 12; tries++)
            {
                Vector2 r = Random.insideUnitCircle * radius;
                at = transform.position + new Vector3(r.x, 0f, r.y);
                if (Solidity.Floor(at + Vector3.up * 3f, 1f, 8f, 4f, out float y)) at.y = y;
                if (Safe(at) || TownLife.Active && !TownLife.Active.Walkable(at) || !Solidity.Room(at, .35f, 1f)) continue;
                return true;
            }
            at = transform.position;
            return false;
        }
    }
}
