using UnityEngine;

namespace CozyQuest
{
    /// <summary>Fresh water the wanderer can drink from: a reach along the brook, round the spring or at the pond's edge.
    /// {Use} there takes a long drink, which fills the water bar.</summary>
    public sealed class DrinkingWater : MonoBehaviour, IInteractable
    {
        [Tooltip("The name said in the prompt: water.brook, water.spring or water.pond.")] public string place = "water.brook";
        [Tooltip("How much a drink fills the water bar (0–100).")] public float drink = 40f;
        public string Prompt
        {
            get
            {
                PlayerVitals vitals = PlayerVitals.Active;
                return vitals && vitals.Water >= PlayerVitals.Max - .5f ? Lang.F("water.full", Lang.T(place)) : Lang.F("water.drink", Lang.T(place));
            }
        }
        // Only offered to a wanderer who could do with a drink, so the brook and the pond stay quiet otherwise.
        public bool CanInteract(VillagePlayer player) => player && PlayerVitals.Active && PlayerVitals.Active.Water < PlayerVitals.Max - 5f;
        public void Interact(VillagePlayer player) => Sip(player, place, drink);

        /// <summary>A drink of water from somewhere: fills the water bar, or says the wanderer is not thirsty.</summary>
        public static bool Sip(VillagePlayer player, string place, float amount)
        {
            PlayerVitals vitals = PlayerVitals.Active;
            var belt = player ? player.GetComponent<PlayerToolbelt>() : null;
            if (!vitals || !player) return false;
            if (vitals.Water >= PlayerVitals.Max - .5f) { belt?.Refuse(Lang.T("water.not_thirsty")); return false; }
            vitals.Drink(amount);
            VillageSounds.Play(Sfx.Drink, .8f);
            belt?.Say(Lang.F("water.drank", Lang.T(place), Mathf.RoundToInt(vitals.Water)));
            return true;
        }
    }
}
