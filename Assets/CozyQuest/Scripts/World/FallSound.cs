using UnityEngine;

namespace CozyQuest
{
    /// <summary>A waterfall out on the wide lands, heard from where its water lands (FurnitureAudio's waterfall loop,
    /// carried further than a piece at work).</summary>
    public sealed class FallSound : MonoBehaviour
    {
        void Update() => FurnitureAudio.Want(transform.position, LoopSound.Waterfall);
    }
}
