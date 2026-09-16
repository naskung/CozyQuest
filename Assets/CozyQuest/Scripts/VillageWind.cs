using System.Collections.Generic;
using UnityEngine;

namespace CozyQuest
{
    /// <summary>One shared breeze over the meadow. Gust fronts travel downwind and every VillageSway is bent from a single loop.</summary>
    public sealed class VillageWind : MonoBehaviour
    {
        [Tooltip("Heading the breeze blows toward, in degrees around the map.")]
        [Range(0f, 360f)] public float direction = 125f;
        [Tooltip("Overall bend. Zero leaves the meadow perfectly still.")]
        [Range(0f, 2f)] public float strength = 1f;
        [Tooltip("Metres between gust fronts. Longer waves read as a calmer afternoon.")]
        public float wavelength = 13f;
        [Tooltip("How fast a gust front crosses the meadow, in metres per second.")]
        public float frontSpeed = 7.5f;
        [Tooltip("Gusts per second.")]
        [Range(.02f, 1f)] public float gustRate = .21f;
        [Tooltip("How far a gust swells past the steady breeze.")]
        [Range(0f, 1.5f)] public float gustStrength = .7f;

        static readonly List<VillageSway> sways = new List<VillageSway>();
        float elapsed;
        public static VillageWind Active { get; private set; }
        public static int SwayCount => sways.Count;
        public Vector3 Heading { get; private set; } = Vector3.forward;
        /// <summary>Zero on a steady breeze, one at the peak of a gust.</summary>
        public float Gust { get; private set; }

        public static void Register(VillageSway sway) { if (sway && !sways.Contains(sway)) sways.Add(sway); }
        public static void Unregister(VillageSway sway) { sways.Remove(sway); }

        void OnEnable() { Active = this; elapsed = 0f; Heading = Quaternion.Euler(0f, direction, 0f) * Vector3.forward; }
        void OnDisable()
        {
            if (Active == this) Active = null;
            foreach (VillageSway sway in sways) if (sway) sway.Restore();
        }

        /// <summary>Bend at a point, where one is the steady breeze and a gust pushes past it.</summary>
        public float Bend(Vector3 position)
        {
            float travelled = elapsed * frontSpeed - Vector3.Dot(position, Heading);
            float breeze = .62f + .38f * Mathf.Sin(travelled * (Mathf.PI * 2f / Mathf.Max(wavelength, .1f)));
            return strength * breeze * (1f + gustStrength * Gust);
        }

        void LateUpdate()
        {
            elapsed += Time.deltaTime;
            Heading = Quaternion.Euler(0f, direction, 0f) * Vector3.forward;
            // Two swells that never line up, so gusts arrive on an unhurried, irregular rhythm.
            float swell = Mathf.Sin(elapsed * gustRate * Mathf.PI * 2f) * .62f + Mathf.Sin(elapsed * gustRate * Mathf.PI * .74f) * .38f;
            Gust = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(swell * .5f + .5f));
            Vector3 axis = Vector3.Cross(Vector3.up, Heading);
            for (int i = sways.Count - 1; i >= 0; i--)
            {
                VillageSway sway = sways[i];
                if (!sway) { sways.RemoveAt(i); continue; }
                sway.ApplyWind(axis, Bend(sway.Anchor), elapsed);
            }
        }
    }
}
