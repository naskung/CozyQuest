using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace CozyQuest
{
    /// <summary>The bed in the cottage. {Use} there sleeps until six the next morning: the screen fades out, the night
    /// passes (crops grow and soil dries as it would have), the day is saved to the auto slot, and the screen fades in.</summary>
    public sealed class CottageBed : MonoBehaviour, IInteractable
    {
        [Tooltip("A full-screen black image on the HUD, faded in and out around the night.")] public Image fade;
        public bool Sleeping { get; private set; }
        public string Prompt
        {
            get
            {
                VillageClock clock = VillageClock.Active;
                return clock && clock.Hour >= 6f && clock.Hour < 17f ? Lang.T("bed.nap") : Lang.T("bed.sleep");
            }
        }
        public bool CanInteract(VillagePlayer player) => player && !Sleeping && VillageClock.Active;
        public void Interact(VillagePlayer player) { if (!Sleeping) StartCoroutine(Sleep(player, 6f)); }
        /// <summary>A night in a bed of the homestead's, anywhere: the cottage bed's fade and morning, then rested for so
        /// many hours. False when there is no cottage bed to fade the screen with.</summary>
        public static bool SleepAnywhere(VillagePlayer player, float restHours)
        {
            CottageBed bed = FindAnyObjectByType<CottageBed>();
            if (!bed || bed.Sleeping || !player || !VillageClock.Active) return false;
            bed.StartCoroutine(bed.Sleep(player, restHours));
            return true;
        }
        IEnumerator Sleep(VillagePlayer player, float restHours)
        {
            VillageClock clock = VillageClock.Active;
            if (!clock) yield break;
            Sleeping = true;
            player.SetInputLocked(true);
            yield return Fade(0f, 1f, .6f);
            // The night passes at the sleeping rates: a little hungrier and thirstier, rested again.
            PlayerVitals vitals = PlayerVitals.Active;
            if (vitals) vitals.Asleep = true;
            clock.Skip(clock.UntilMorning);
            // Two frames: one for the clock to move on, one for every plot to catch up on the night.
            yield return null; yield return null;
            if (vitals) vitals.Asleep = false;
            PlayerBuffs.Active?.Give(Buff.Rested, restHours);
            SaveGame.Save(SaveGame.AutoSlot);
            player.GetComponent<PlayerToolbelt>()?.Notify(Lang.F("bed.morning", VillageHud.SeasonName(clock.Season), clock.Day));
            yield return new WaitForSeconds(.3f);
            yield return Fade(1f, 0f, .8f);
            player.SetInputLocked(false);
            Sleeping = false;
        }
        /// <summary>The wanderer has fainted: the screen fades, and they wake at home in the morning (then
        /// <paramref name="woke"/>). False when there is no cottage bed to fade the screen with.</summary>
        public static bool PassOut(VillagePlayer player, System.Action woke)
        {
            CottageBed bed = FindAnyObjectByType<CottageBed>();
            if (!bed || bed.Sleeping || !player) return false;
            bed.StartCoroutine(bed.Faint(player, woke));
            return true;
        }
        IEnumerator Faint(VillagePlayer player, System.Action woke)
        {
            Sleeping = true;
            player.SetInputLocked(true);
            yield return new WaitForSeconds(.5f);
            yield return Fade(0f, 1f, 1.1f);
            player.ReturnHome();
            VillageClock clock = VillageClock.Active;
            PlayerVitals vitals = PlayerVitals.Active;
            if (vitals) vitals.Asleep = true;
            if (clock) clock.Skip(clock.UntilMorning);
            yield return null; yield return null;
            if (vitals) vitals.Asleep = false;
            woke?.Invoke();
            yield return new WaitForSeconds(.4f);
            yield return Fade(1f, 0f, .9f);
            player.SetInputLocked(false);
            Sleeping = false;
        }
        IEnumerator Fade(float from, float to, float time)
        {
            if (!fade) yield break;
            fade.gameObject.SetActive(true);
            for (float t = 0f; t < time; t += Time.unscaledDeltaTime)
            {
                fade.color = new Color(0f, 0f, 0f, Mathf.Lerp(from, to, t / time));
                yield return null;
            }
            fade.color = new Color(0f, 0f, 0f, to);
            if (to <= 0f) fade.gameObject.SetActive(false);
        }
    }
}
