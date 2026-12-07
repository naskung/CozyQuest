using UnityEngine;

namespace CozyQuest
{
    /// <summary>Marks a scene object as ground the map is made of (a meadow mesh, raised ground, a floor someone modelled):
    /// its bounds join the map's, and the streamed ground leaves a hole under it when it brings its own. Unity terrains
    /// need no mark: they are always found.</summary>
    public sealed class EnvironmentGround : MonoBehaviour
    {
        [Tooltip("It is the ground here: the streamed chunks lay no ground, floor or grass tiles under it.")] public bool ownsGround = true;
        [Tooltip("The ground's extent in world space. Zero size: the bounds of its colliders (or renderers).")] public Bounds extent;

        public bool TryBounds(out Bounds bounds)
        {
            bounds = extent;
            if (extent.size.sqrMagnitude > 0f) return true;
            bool any = false;
            foreach (Collider c in GetComponentsInChildren<Collider>())
            {
                if (!c.enabled || c.isTrigger) continue;
                if (!any) { bounds = c.bounds; any = true; } else bounds.Encapsulate(c.bounds);
            }
            if (any) return true;
            foreach (Renderer r in GetComponentsInChildren<Renderer>())
            {
                if (!any) { bounds = r.bounds; any = true; } else bounds.Encapsulate(r.bounds);
            }
            return any;
        }
    }
}
