using UnityEngine;

namespace CozyQuest
{
    /// <summary>Bends one plant around its base. VillageWind drives every instance, so this component has no Update of its own.</summary>
    public sealed class VillageSway : MonoBehaviour
    {
        [Tooltip("Degrees of bend at the steady breeze. Grass leans far, a tree crown barely at all.")]
        public float bend = 9f;
        [Tooltip("The point this leans around, relative to its own origin, in parent space. Zero pivots at the stem.")]
        public Vector3 pivotOffset;
        [Tooltip("Offsets this plant from its neighbours so nothing moves in lockstep.")]
        public float phase;
        [Tooltip("Speed of the small flutter riding on top of the bend.")]
        public float flutter = 2.6f;
        [Tooltip("Sideways twist, as a fraction of the bend.")]
        [Range(0f, 1f)] public float wag = .3f;

        Transform parentSpace;
        Vector3 restPosition;
        Quaternion restRotation;
        bool cached;
        /// <summary>Resting world position, used to place this plant along a travelling gust front.</summary>
        public Vector3 Anchor { get; private set; }
        public Quaternion RestRotation => restRotation;

        void Awake() { Cache(); }
        void OnEnable() { Cache(); VillageWind.Register(this); }
        void OnDisable() { VillageWind.Unregister(this); Restore(); }

        void Cache()
        {
            if (cached) return;
            parentSpace = transform.parent;
            restPosition = transform.localPosition;
            restRotation = transform.localRotation;
            Anchor = transform.position;
            cached = true;
        }

        public void Restore()
        {
            if (!cached) return;
            transform.SetLocalPositionAndRotation(restPosition, restRotation);
        }

        public void ApplyWind(Vector3 bendAxis, float amount, float elapsed)
        {
            if (!cached) return;
            float lean = amount * (1f + Mathf.Sin(elapsed * flutter + phase) * .22f);
            float twist = amount * wag * Mathf.Sin(elapsed * flutter * .61f + phase * 1.7f);
            Vector3 up = Vector3.up;
            if (parentSpace)
            {
                bendAxis = parentSpace.InverseTransformDirection(bendAxis);
                up = parentSpace.InverseTransformDirection(up);
            }
            Quaternion tilt = Quaternion.AngleAxis(lean * bend, bendAxis) * Quaternion.AngleAxis(twist * bend, up);
            transform.SetLocalPositionAndRotation(restPosition + pivotOffset - tilt * pivotOffset, tilt * restRotation);
        }
    }
}
