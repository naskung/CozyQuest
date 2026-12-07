using UnityEngine;

namespace CozyQuest
{
    /// <summary>Marks a rock (or anything else that can change) grown by a streamed chunk rather than placed in the
    /// village. Its <see cref="Id"/> is its chunk and its place in that chunk's layout, the same on every visit, and its
    /// state is kept by <see cref="WorldStreamer"/>, not by the village save lists.</summary>
    public sealed class ChunkResource : MonoBehaviour
    {
        public string Id { get; internal set; }
    }
}
