using UnityEngine;

namespace CozyQuest
{
    /// <summary>Measures along the ground, height left out: how far apart, how long, and which way something faces (its
    /// yaw: degrees clockwise from north, +z, so 90 is east, +x). One place for what each script used to write out by hand.
    /// A Vector2 here is a point or a way on the ground: x is the world's x, y the world's z.</summary>
    public static class Flat
    {
        /// <summary>How far apart two points are along the ground.</summary>
        public static float Distance(Vector3 a, Vector3 b) { float dx = a.x - b.x, dz = a.z - b.z; return Mathf.Sqrt(dx * dx + dz * dz); }
        /// <summary>How far a point is from (x, z) along the ground.</summary>
        public static float Distance(Vector3 a, float x, float z) { float dx = a.x - x, dz = a.z - z; return Mathf.Sqrt(dx * dx + dz * dz); }
        /// <summary>The same, squared: cheaper, for comparing.</summary>
        public static float DistanceSq(Vector3 a, Vector3 b) { float dx = a.x - b.x, dz = a.z - b.z; return dx * dx + dz * dz; }
        /// <summary>How long a vector is along the ground.</summary>
        public static float Length(Vector3 v) => Mathf.Sqrt(v.x * v.x + v.z * v.z);
        /// <summary>A point with its height dropped (y 0).</summary>
        public static Vector3 Point(Vector3 v) => new Vector3(v.x, 0f, v.z);
        /// <summary>The yaw of a way along the ground.</summary>
        public static float Yaw(Vector3 way) => Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg;
        /// <summary>The yaw of a way on the ground given as (x, z).</summary>
        public static float Yaw(Vector2 way) => Mathf.Atan2(way.x, way.y) * Mathf.Rad2Deg;
        /// <summary>The yaw from one point to another, to face it.</summary>
        public static float YawTo(Vector3 from, Vector3 to) => Mathf.Atan2(to.x - from.x, to.z - from.z) * Mathf.Rad2Deg;
        /// <summary>The yaw from one point on the ground to another, given as (x, z).</summary>
        public static float YawTo(Vector2 from, Vector2 to) => Mathf.Atan2(to.x - from.x, to.y - from.y) * Mathf.Rad2Deg;
        /// <summary>The way along the ground a yaw faces, one metre long.</summary>
        public static Vector3 Forward(float yaw) { float r = yaw * Mathf.Deg2Rad; return new Vector3(Mathf.Sin(r), 0f, Mathf.Cos(r)); }
    }
}
