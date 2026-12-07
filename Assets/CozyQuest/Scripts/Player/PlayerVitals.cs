using System;
using UnityEngine;

namespace CozyQuest
{
    /// <summary>What a mouthful gives: how much it fills the belly and slakes thirst (each bar runs 0 to 100), the health
    /// and rest it gives back, and the good turn it brings (a buff, for so many village hours).</summary>
    public struct Nutrition
    {
        public float food, water, health, rest, hours;
        public Buff buff;
    }

    /// <summary>How the wanderer is, for the face on the HUD: from all's well down to about to faint.</summary>
    public enum Mood { Happy, Fine, Hungry, Thirsty, Sleepy, Hurt, Starving, Parched, Exhausted, Faint }
    /// <summary>The four bars, in the order the HUD shows them.</summary>
    public enum Vital { Health, Food, Water, Rest }

    /// <summary>The wanderer's life from day to day: health, food, water and rest, each a bar from 0 to 100. Food, water
    /// and rest run down through the village day (faster running, water faster in summer and food in winter, all three
    /// slowly while asleep, when rest fills again). An empty belly, no water or no rest at all wear health away; fed and
    /// watered, it mends, faster in bed. Thorns and hard landings hurt. With no health left the wanderer faints and wakes
    /// at home in the morning. Low bars slow the walk. Everything eaten or drunk fills the bars by what it is
    /// (<see cref="Goods.Nourishes"/>). Saved with the game.</summary>
    [RequireComponent(typeof(VillagePlayer))]
    public sealed class PlayerVitals : MonoBehaviour
    {
        public const float Max = 100f, Low = 25f;
        [Header("Per village hour, awake")]
        public float hunger = 4.5f;
        public float thirst = 6.5f, tiredness = 5.5f;
        [Header("Per village hour, asleep")]
        public float sleepHunger = 1.5f;
        public float sleepThirst = 2f, sleepRest = 14f;
        [Header("Health per village hour")]
        [Tooltip("Lost with an empty belly, with no water, and with no rest left.")] public float starve = 3f;
        public float parch = 5f, exhaust = 1.5f;
        [Tooltip("Mended while fed and watered (both bars half full or more), and faster asleep.")] public float mend = 1.5f;
        public float sleepMend = 4f;
        [Header("Landings")]
        [Tooltip("Landing faster than this (m/s) hurts: the plateau's cliff is safe, a jump off a tall build is not.")] public float safeLanding = 16f;
        [Tooltip("Health lost for each m/s over the safe speed.")] public float landingHurt = 4f;

        readonly float[] bars = { Max, Max, Max, Max };
        VillagePlayer player;
        PlayerToolbelt belt;
        float lastHurt = -99f;
        bool fainting;
        Mood said = Mood.Fine;
        public static PlayerVitals Active { get; private set; }
        /// <summary>The checks hold the bars where they are, so the rest of the run is not interrupted by a faint.</summary>
        public static bool Steady { get; set; }
        /// <summary>Asleep in a bed (or fainted): the night's hours pass at the sleeping rates.</summary>
        public bool Asleep { get; set; }
        public float Health => bars[(int)Vital.Health];
        public float Food => bars[(int)Vital.Food];
        public float Water => bars[(int)Vital.Water];
        public float Rest => bars[(int)Vital.Rest];
        public float this[Vital vital] => bars[(int)vital];
        /// <summary>Real seconds since the last hurt: the face winces for a moment after.</summary>
        public float SinceHurt => Time.time - lastHurt;
        public bool Fainting => fainting;
        /// <summary>Health was lost (how much): the HUD flashes the bar.</summary>
        public event Action<float> Harmed;

        void Awake() { player = GetComponent<VillagePlayer>(); belt = GetComponent<PlayerToolbelt>(); }
        void OnEnable() { Active = this; if (player) player.Landed += Landed; }
        void OnDisable() { if (Active == this) Active = null; if (player) player.Landed -= Landed; }

        void Update()
        {
            float minutes = VillageClock.Minutes(Time.deltaTime);
            if (minutes > 0f && !Steady && !fainting)
                // A long step (a night's sleep) is taken in pieces, so a bar that runs out part way counts from then.
                for (float left = minutes; left > 0f; left -= 30f) Pass(Mathf.Min(left, 30f));
            Speak();
        }
        void Pass(float minutes)
        {
            float hours = minutes / 60f;
            Season season = VillageClock.CurrentSeason;
            float running = player && !Asleep ? Mathf.Clamp01(player.RunAmount) : 0f;
            float eat = (Asleep ? sleepHunger : hunger * (1f + .5f * running)) * (season == Season.Winter ? 1.2f : 1f);
            float drink = (Asleep ? sleepThirst : thirst * (1f + .7f * running)) * (season == Season.Summer ? 1.25f : 1f);
            Change(Vital.Food, -eat * hours);
            Change(Vital.Water, -drink * hours);
            Change(Vital.Rest, Asleep ? sleepRest * hours : -tiredness * hours);
            float wear = (Food <= 0f ? starve : 0f) + (Water <= 0f ? parch : 0f) + (Rest <= 0f ? exhaust : 0f);
            if (wear > 0f) { Change(Vital.Health, -wear * hours); if (Health <= 0f) Faint(); return; }
            if (Food >= Max * .5f && Water >= Max * .5f)
                Change(Vital.Health, ((Asleep ? sleepMend : mend) + (PlayerBuffs.Has(Buff.WellFed) ? 1f : 0f)) * hours);
        }
        void Change(Vital vital, float amount) => bars[(int)vital] = Mathf.Clamp(bars[(int)vital] + amount, 0f, Max);

        // ---- Eating, drinking and getting hurt.
        /// <summary>Fills the bars from something eaten or drunk (<paramref name="rate"/> more at a table).</summary>
        public void Nourish(Nutrition meal, float rate = 1f)
        {
            Change(Vital.Food, meal.food * (meal.food > 0f ? rate : 1f));
            Change(Vital.Water, meal.water * (meal.water > 0f ? rate : 1f));
            Change(Vital.Health, meal.health * rate);
            Change(Vital.Rest, meal.rest * rate);
        }
        /// <summary>A long drink of fresh water, from the well, the brook, the spring or the pond.</summary>
        public void Drink(float amount = 40f) => Change(Vital.Water, amount);
        /// <summary>Loses health (a thorn, a hard landing). At none, the wanderer faints.</summary>
        public void Harm(float amount)
        {
            if (amount <= 0f || fainting) return;
            Change(Vital.Health, -amount);
            lastHurt = Time.time;
            Harmed?.Invoke(amount);
            VillageSounds.Play(Sfx.Bump, .7f, .8f);
            if (Health <= 0f) Faint();
        }
        void Landed(float speed)
        {
            if (speed <= safeLanding) return;
            Harm(Mathf.Round((speed - safeLanding) * landingHurt));
            if (!fainting) Say(Lang.T("vitals.hard_landing"));
        }
        /// <summary>Sets the bars at once: for loading a save, and for the checks.</summary>
        public void Set(float health, float food, float water, float rest)
        {
            bars[0] = Mathf.Clamp(health, 0f, Max); bars[1] = Mathf.Clamp(food, 0f, Max);
            bars[2] = Mathf.Clamp(water, 0f, Max); bars[3] = Mathf.Clamp(rest, 0f, Max);
            said = Mood;
        }
        public float[] Saved() => (float[])bars.Clone();
        public void Restore(float[] saved)
        {
            if (saved == null || saved.Length < bars.Length) { Set(Max, Max, Max, Max); return; }
            Set(saved[0], saved[1], saved[2], saved[3]);
            // Loaded with no health left: back on the feet, just.
            if (Health <= 0f) Revive();
        }

        // ---- Fainting.
        void Faint()
        {
            if (fainting) return;
            fainting = true;
            Say(Lang.T("vitals.fainting"));
            // The screen fades and the wanderer wakes at home in the morning, like a night's sleep (CottageBed).
            if (!CottageBed.PassOut(player, Woke)) Woke();
        }
        void Woke()
        {
            Revive();
            fainting = false;
            Say(Lang.T("vitals.fainted"));
        }
        /// <summary>Back on the feet after fainting: a little health, and enough in the belly to get to the next meal.</summary>
        public void Revive() => Set(Mathf.Max(Health, 35f), Mathf.Max(Food, 30f), Mathf.Max(Water, 30f), Mathf.Max(Rest, 60f));

        // ---- How the wanderer is.
        /// <summary>The face the HUD shows: the worst thing first.</summary>
        public Mood Mood
        {
            get
            {
                if (Health < 15f) return Mood.Faint;
                if (SinceHurt < 2.5f || Health < 40f) return Mood.Hurt;
                if (Water <= 0f) return Mood.Parched;
                if (Food <= 0f) return Mood.Starving;
                if (Rest <= 0f) return Mood.Exhausted;
                if (Water < Low) return Mood.Thirsty;
                if (Food < Low) return Mood.Hungry;
                if (Rest < Low) return Mood.Sleepy;
                if (Health >= 70f && Food >= 60f && Water >= 60f && Rest >= 45f || PlayerBuffs.Has(Buff.WellFed)) return Mood.Happy;
                return Mood.Fine;
            }
        }
        public static string MoodName(Mood mood) => Lang.T("mood." + mood.ToString().ToLowerInvariant());
        public static string VitalName(Vital vital) => Lang.T("vitals." + vital.ToString().ToLowerInvariant());
        /// <summary>How fast the wanderer can walk: tired, starving or badly hurt, slower.</summary>
        public static float Pace
        {
            get
            {
                PlayerVitals v = Active;
                if (!v) return 1f;
                float pace = v.Rest <= 0f ? .7f : v.Rest < 12f ? .85f : 1f;
                if (v.Food <= 0f || v.Water <= 0f) pace *= .9f;
                if (v.Health < 20f) pace *= .85f;
                return pace;
            }
        }
        /// <summary>A line naming what a mouthful gives: "Food +12 · Water +8".</summary>
        public static string Describe(Nutrition meal, float rate = 1f)
        {
            var parts = new System.Collections.Generic.List<string>(4);
            void Part(Vital vital, float amount) { if (Mathf.Abs(amount) >= .5f) parts.Add(VitalName(vital) + " " + (amount > 0f ? "+" : "") + Mathf.RoundToInt(amount)); }
            Part(Vital.Food, meal.food * (meal.food > 0f ? rate : 1f)); Part(Vital.Water, meal.water * (meal.water > 0f ? rate : 1f));
            Part(Vital.Health, meal.health * rate); Part(Vital.Rest, meal.rest * rate);
            return string.Join("  ·  ", parts);
        }
        // A word of warning the first time the wanderer grows hungry, thirsty or tired (and again when it gets worse).
        void Speak()
        {
            Mood now = Mood;
            if (now == said) return;
            bool worse = Worse(now) > Worse(said);
            said = now;
            if (!worse || fainting) return;
            switch (now)
            {
                case Mood.Hungry: case Mood.Thirsty: case Mood.Sleepy: case Mood.Starving: case Mood.Parched: case Mood.Exhausted:
                    Say(Lang.T("vitals.say_" + now.ToString().ToLowerInvariant()));
                    break;
            }
        }
        static int Worse(Mood mood) => mood switch
        {
            Mood.Happy => 0, Mood.Fine => 1, Mood.Sleepy => 2, Mood.Hungry => 3, Mood.Thirsty => 3,
            Mood.Exhausted => 4, Mood.Starving => 5, Mood.Parched => 5, Mood.Hurt => 4, _ => 6,
        };
        void Say(string text)
        {
            if (!belt) belt = GetComponent<PlayerToolbelt>();
            if (belt) belt.Notify(text);
        }
    }
}
