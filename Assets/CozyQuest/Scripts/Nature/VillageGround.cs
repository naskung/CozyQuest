using System;
using UnityEngine;

namespace CozyQuest
{
    /// <summary>What each part of the village floor is made of, baked by the builder as flat patches, so a
    /// footstep can sound like grass, stone, masonry, wood, soil or gravel. Anything not covered is meadow grass.</summary>
    public sealed class VillageGround : MonoBehaviour
    {
        [Serializable]
        public struct Patch
        {
            public Surface surface;
            [Tooltip("Centre of the walkable top.")] public Vector3 centre;
            [Tooltip("Half width and half depth, before the turn.")] public Vector2 half;
            public float yaw;
        }
        [Tooltip("Later patches win where they overlap, so a floor listed after its footing sounds like the floor.")]
        public Patch[] patches = Array.Empty<Patch>();
        [Tooltip("Tilled meadow plots sound like soil wherever they are dug.")]
        public MeadowFarming field;
        static VillageGround active;
        void OnEnable() => active = this;
        void OnDisable() { if (active == this) active = null; }
        public static Surface At(Vector3 point) => FurnitureWorld.OnPath(point, out FurnitureInstance path) ? path.Use.surface : active ? active.Find(point) : Surface.Grass;
        public Surface Find(Vector3 point)
        {
            if (field && field.PlotAt(point)) return Surface.Soil;
            Surface found = Surface.Grass;
            foreach (Patch patch in patches)
            {
                if (Mathf.Abs(point.y - patch.centre.y) > .45f) continue;
                Vector3 local = Quaternion.Euler(0f, -patch.yaw, 0f) * (point - patch.centre);
                if (Mathf.Abs(local.x) <= patch.half.x && Mathf.Abs(local.z) <= patch.half.y) found = patch.surface;
            }
            return found;
        }
    }
}
