using UnityEngine;

namespace CozyQuest
{
    /// <summary>A tree the axe can fell: one of the village's own, or one grown by a streamed chunk.</summary>
    public interface IChoppable
    {
        bool IsStump { get; }
        /// <summary>Blows still needed to fell it.</summary>
        int Hits { get; }
        /// <summary>One blow of the axe. Returns what to say.</summary>
        string Chop(PlayerBag bag);
        /// <summary>Its stump has been dug out with the shovel: nothing stands there until it grows back (or, dug out inside a
        /// homestead's claim, ever again).</summary>
        bool DugOut { get; }
        /// <summary>One strike of the shovel at its stump; <paramref name="forGood"/> when it stands inside a homestead's
        /// claim, so the tree never grows back. Returns what to say; <paramref name="done"/> once the stump is out.</summary>
        string DigStump(PlayerBag bag, bool forGood, out bool done);
        // Every tree is a component; the toolbelt measures from its foot.
        Transform transform { get; }
    }
}
