using System;
using System.Collections.Generic;
using UnityEngine;

namespace CozyQuest
{
    /// <summary>The good turns the wanderer has taken, each for so many village minutes: well fed (walks and runs
    /// faster), rested (harvests come a star better), fresh (creatures let you come closer), lucky (fish bite sooner and
    /// come a star better), and sharp tools (the axe and the pickaxe need fewer blows). Saved with the game.</summary>
    [RequireComponent(typeof(VillagePlayer))]
    public sealed class PlayerBuffs : MonoBehaviour
    {
        public const float WellFedSpeed = 1.15f;
        static PlayerBuffs active;
        readonly float[] left = new float[Enum.GetValues(typeof(Buff)).Length];
        public event Action Changed;
        public static PlayerBuffs Active => active;

        void OnEnable() => active = this;
        void OnDisable() { if (active == this) active = null; }
        void Update()
        {
            float minutes = VillageClock.Minutes(Time.deltaTime);
            if (minutes <= 0f) return;
            bool ended = false;
            for (int i = 0; i < left.Length; i++)
            {
                if (left[i] <= 0f) continue;
                left[i] = Mathf.Max(0f, left[i] - minutes);
                if (left[i] <= 0f) ended = true;
            }
            if (ended) Changed?.Invoke();
        }
        public static bool Has(Buff buff) => active && active.left[(int)buff] > 0f;
        public float Left(Buff buff) => left[(int)buff];
        /// <summary>Gives a buff for so many village hours, or tops it up to that; it never shortens one already longer.</summary>
        public void Give(Buff buff, float hours)
        {
            left[(int)buff] = Mathf.Max(left[(int)buff], hours * 60f);
            Changed?.Invoke();
        }
        public void Clear() { Array.Clear(left, 0, left.Length); Changed?.Invoke(); }
        /// <summary>What the HUD shows: each buff and its time left, "Well fed 2:30", a line each.</summary>
        public string Summary()
        {
            var parts = new List<string>();
            for (int i = 0; i < left.Length; i++)
                if (left[i] > 0f) parts.Add(Name((Buff)i) + " " + ((int)(left[i] / 60f)) + ":" + ((int)(left[i] % 60f)).ToString("00"));
            return string.Join("\n", parts);
        }
        public static string Name(Buff buff) => Lang.T("buff." + buff.ToString().ToLowerInvariant());
        public float[] Saved() => (float[])left.Clone();
        public void Restore(float[] saved)
        {
            Array.Clear(left, 0, left.Length);
            if (saved != null) for (int i = 0; i < left.Length && i < saved.Length; i++) left[i] = Mathf.Max(0f, saved[i]);
            Changed?.Invoke();
        }
        /// <summary>Walking and running speed: faster well fed, and faster on a path; slower tired, starving or hurt.</summary>
        public static float Speed(Vector3 at) => (Has(Buff.WellFed) ? WellFedSpeed : 1f) * FurnitureWorld.PathSpeed(at) * PlayerVitals.Pace;
        /// <summary>A star more on harvests while rested.</summary>
        public static int HarvestStars => Has(Buff.Rested) ? 1 : 0;
        /// <summary>How near a creature lets you come before it takes fright.</summary>
        public static float Calm => Has(Buff.Fresh) ? .5f : 1f;
        /// <summary>How long a fish takes to bite, against usual.</summary>
        public static float BiteWait => Has(Buff.Lucky) ? .6f : 1f;
        /// <summary>Blows an axe or a pickaxe lands with each swing.</summary>
        public static int Blows => Has(Buff.Sharp) ? 2 : 1;
    }
}
