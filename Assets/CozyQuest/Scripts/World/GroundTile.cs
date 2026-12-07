using UnityEngine;

namespace CozyQuest
{
    /// <summary>Marks a collider as the world's ground: a streamed chunk's floor. Farming, building and the wildlife treat
    /// it like the village meadow.</summary>
    public sealed class GroundTile : MonoBehaviour
    {
        public static bool Is(Collider collider) => collider && collider.GetComponent<GroundTile>();
    }
}
