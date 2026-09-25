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
        // Every tree is a component; the toolbelt measures from its foot.
        Transform transform { get; }
    }
}
