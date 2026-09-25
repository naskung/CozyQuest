using System.Collections.Generic;
using UnityEngine;

namespace CozyQuest
{
    /// <summary>Water that can be fished: an outline on the ground (world x and z) and the height of its surface.</summary>
    public sealed class FishingWater : MonoBehaviour
    {
        public Vector2[] outline = new Vector2[0];
        public float surface = .03f;
        public static readonly List<FishingWater> All = new List<FishingWater>();
        void OnEnable() { if (!All.Contains(this)) All.Add(this); }
        void OnDisable() => All.Remove(this);
        public bool Contains(Vector3 at)
        {
            bool inside = false;
            for (int i = 0, j = outline.Length - 1; i < outline.Length; j = i++)
            {
                Vector2 a = outline[i], b = outline[j];
                if ((a.y > at.z) != (b.y > at.z) && at.x < (b.x - a.x) * (at.z - a.y) / (b.y - a.y) + a.x) inside = !inside;
            }
            return inside;
        }
        /// <summary>How far a point is from the nearest bank.</summary>
        public float Edge(Vector3 at)
        {
            var p = new Vector2(at.x, at.z); float best = float.MaxValue;
            for (int i = 0, j = outline.Length - 1; i < outline.Length; j = i++)
            {
                Vector2 a = outline[j], b = outline[i], ab = b - a;
                float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(ab.sqrMagnitude, 1e-5f));
                best = Mathf.Min(best, Vector2.Distance(p, a + ab * t));
            }
            return best;
        }
        public static FishingWater Under(Vector3 at) { foreach (FishingWater water in All) if (water && water.Contains(at)) return water; return null; }
        /// <summary>The nearest point of any water, and how far it is.</summary>
        public static float Distance(Vector3 at)
        {
            float best = float.MaxValue;
            foreach (FishingWater water in All) if (water) best = Mathf.Min(best, water.Contains(at) ? 0f : water.Edge(at));
            return best;
        }
    }
}
