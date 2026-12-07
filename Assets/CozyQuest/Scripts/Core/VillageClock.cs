using System;
using UnityEngine;

namespace CozyQuest
{
    public enum Season { Spring, Summer, Autumn, Winter }
    /// <summary>Which seasons a crop grows well in.</summary>
    [Flags] public enum Seasons { None = 0, Spring = 1, Summer = 2, Autumn = 4, Winter = 8, All = 15 }

    /// <summary>The village's calendar and time of day. Ten minutes of village time pass every seven seconds, so a day
    /// is about seventeen minutes; a season is 28 days, four seasons a year. Crops, soil moisture, the light and the
    /// save all follow it. Sleeping in the cottage bed skips to the next morning.</summary>
    [DefaultExecutionOrder(-50)]
    public sealed class VillageClock : MonoBehaviour
    {
        public const int DaysPerSeason = 28;
        public const float MinutesPerSecond = 10f / 7f;
        public const float Dawn = 6 * 60f, DayLength = 24 * 60f;
        [SerializeField] int day = 1, year = 1;
        [SerializeField] Season season = Season.Spring;
        [SerializeField, Range(0f, DayLength)] float minutes = 9 * 60f;
        [Tooltip("How fast village time runs: 1 in play; the checks speed it up.")] public float speed = 1f;
        /// <summary>Faster still while the wanderer sits and watches the day go by (not saved).</summary>
        [System.NonSerialized] public float hurry = 1f;
        float skip;
        public static VillageClock Active { get; private set; }
        /// <summary>Village minutes that passed this frame. Everything that grows or dries uses it.</summary>
        public static float DeltaMinutes { get; private set; }
        /// <summary>Village minutes this frame, or real time at the clock's rate when there is no clock.</summary>
        public static float Minutes(float deltaTime) => Active ? DeltaMinutes : deltaTime * MinutesPerSecond;
        public int Day => day;
        public int Year => year;
        public Season Season => season;
        public float TimeOfDay => minutes;
        public float Hour => minutes / 60f;
        /// <summary>Days since the first morning, counting from 0.</summary>
        public int DayNumber => ((year - 1) * 4 + (int)season) * DaysPerSeason + day - 1;
        public event Action DayStarted, Changed;
        public static Seasons Flag(Season season) => (Seasons)(1 << (int)season);

        void OnEnable() => Active = this;
        void OnDisable() { if (Active == this) { Active = null; DeltaMinutes = 0f; } }
        void Update()
        {
            float delta = Time.deltaTime * MinutesPerSecond * speed * hurry + skip;
            skip = 0f;
            DeltaMinutes = delta;
            if (delta > 0f) Advance(delta);
            // For what lights up by the clock in shaders (lit windows, Handmade.WindowLight).
            Shader.SetGlobalFloat(HourId, Hour); Shader.SetGlobalFloat(NightId, Night);
        }
        static readonly int HourId = Shader.PropertyToID("_CozyHour"), NightId = Shader.PropertyToID("_CozyNight");
        void Advance(float delta)
        {
            int before = Mathf.FloorToInt(minutes / 10f);
            minutes += delta;
            bool newDay = false;
            while (minutes >= DayLength) { minutes -= DayLength; NextDay(); newDay = true; }
            if (newDay) DayStarted?.Invoke();
            if (newDay || Mathf.FloorToInt(minutes / 10f) != before) Changed?.Invoke();
        }
        void NextDay()
        {
            day++;
            if (day <= DaysPerSeason) return;
            day = 1;
            if (season == Season.Winter) { season = Season.Spring; year++; }
            else season++;
        }
        /// <summary>Lets this many village minutes pass at once, next frame: growing and drying catch up on them.</summary>
        public void Skip(float gameMinutes) { if (gameMinutes > 0f) skip += gameMinutes; }
        /// <summary>How long until the next 6:00 in the morning.</summary>
        public float UntilMorning => minutes < Dawn ? Dawn - minutes : DayLength - minutes + Dawn;
        /// <summary>Puts the clock at a date and time, for loading a save.</summary>
        public void Set(int newDay, Season newSeason, int newYear, float newMinutes)
        {
            day = Mathf.Clamp(newDay, 1, DaysPerSeason); season = newSeason; year = Mathf.Max(1, newYear);
            minutes = Mathf.Repeat(newMinutes, DayLength);
            Changed?.Invoke();
        }
        /// <summary>How many hours freshly watered soil stays wet: the summer sun dries it fastest.</summary>
        public float DryHours => DryHoursIn(season);
        public static float DryHoursIn(Season season) => season switch { Season.Summer => 18f, Season.Autumn => 26f, Season.Winter => 34f, _ => 22f };
        public static float CurrentDryHours => Active ? Active.DryHours : 22f;
        public static Season CurrentSeason => Active ? Active.season : Season.Spring;
        public string Clock => ((int)(minutes / 60f)).ToString("00") + ":" + ((int)(minutes % 60f) / 10 * 10).ToString("00");
        /// <summary>0 in full daylight, 1 in the dead of night.</summary>
        public float Night
        {
            get
            {
                float h = Hour;
                if (h >= 7f && h <= 18f) return 0f;
                if (h > 18f && h < 20.5f) return Mathf.SmoothStep(0f, 1f, (h - 18f) / 2.5f);
                if (h > 4.5f && h < 7f) return Mathf.SmoothStep(1f, 0f, (h - 4.5f) / 2.5f);
                return 1f;
            }
        }
    }
}
