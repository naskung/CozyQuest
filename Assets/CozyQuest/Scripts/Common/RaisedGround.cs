using System.Collections.Generic;
using UnityEngine;

namespace CozyQuest
{
    /// <summary>Marks walkable ground raised above the meadow: the village's highland and the steps up it. Things that
    /// look for the ground from just above the meadow cast down onto it from higher up.</summary>
    public sealed class RaisedGround : MonoBehaviour
    {
        /// <summary>How far above the meadow any raised ground reaches.</summary>
        public const float Highest = 4f;
        static readonly HashSet<Collider> all = new HashSet<Collider>();
        public static bool Any => all.Count > 0;
        public static bool Is(Collider collider) => collider && all.Contains(collider);
        void OnEnable() { foreach (Collider collider in GetComponents<Collider>()) all.Add(collider); }
        void OnDisable() { foreach (Collider collider in GetComponents<Collider>()) all.Remove(collider); }
    }
}
