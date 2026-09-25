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
        public void Interact(VillagePlayer player) { if (!Sleeping) StartCoroutine(Sleep(player)); }
        IEnumerator Sleep(VillagePlayer player)
        {
            VillageClock clock = VillageClock.Active;
            if (!clock) yield break;
            Sleeping = true;
            player.SetInputLocked(true);
            yield return Fade(0f, 1f, .6f);
            clock.Skip(clock.UntilMorning);
            // Two frames: one for the clock to move on, one for every plot to catch up on the night.
            yield return null; yield return null;
            SaveGame.Save(SaveGame.AutoSlot);
            player.GetComponent<PlayerToolbelt>()?.Say(Lang.F("bed.morning", VillageHud.SeasonName(clock.Season), clock.Day));
            yield return new WaitForSeconds(.3f);
            yield return Fade(1f, 0f, .8f);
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
