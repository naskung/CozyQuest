using System.Collections.Generic;
using UnityEngine;

namespace CozyQuest
{
    /// <summary>Colliders that only stand in the way: boxes over what a model draws between the knee and the head
    /// (<see cref="Solidity.Boxes"/>), made for the village and the town by `VillageBuilder.Solid.cs`. Never ground: feet
    /// looking for what they stand on (townsfolk, villagers, creatures) pass through them.</summary>
    public sealed class SolidBody : MonoBehaviour
    {
        static readonly HashSet<Collider> all = new HashSet<Collider>();
        /// <summary>Whether this collider only stands in the way (in the editor too, where nothing has been enabled).</summary>
        public static bool Is(Collider collider) =>
            collider && (all.Contains(collider) || !Application.isPlaying && collider.GetComponent<SolidBody>());
        void OnEnable() { foreach (Collider collider in GetComponents<Collider>()) all.Add(collider); }
        void OnDisable() { foreach (Collider collider in GetComponents<Collider>()) all.Remove(collider); }
    }
}
