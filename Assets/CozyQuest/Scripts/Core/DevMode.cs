using UnityEngine;

namespace CozyQuest
{
    /// <summary>Switches for while the game is being made (Manas, 2026-10-04: "let me buy everything first, I'm the
    /// developer; take it out when the game is released"). **Before release: set them false, or delete this file and the
    /// few lines that ask it (find "DevMode").** The play checks turn them off for their run (Suspended), so prices,
    /// refusals and opening hours are still checked as players will meet them.</summary>
    public static class DevMode
    {
        /// <summary>Everything in the shops and at the seed stall is had without coins (the cards still show the price).</summary>
        public static readonly bool FreeShoppingSwitch = true;
        /// <summary>The shops serve at any hour, not only from opening to closing.</summary>
        public static readonly bool ShopsAlwaysOpenSwitch = true;
        /// <summary>Set by the play checks for their run; back to false at every start of play.</summary>
        public static bool Suspended { get; set; }
        public static bool FreeShopping => FreeShoppingSwitch && !Suspended;
        public static bool ShopsAlwaysOpen => ShopsAlwaysOpenSwitch && !Suspended;
        /// <summary>What a thing of this price costs now: nothing while shopping is free.</summary>
        public static int Cost(int price) => FreeShopping ? 0 : price;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() => Suspended = false;
    }
}
