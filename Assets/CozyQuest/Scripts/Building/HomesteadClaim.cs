using System.Collections.Generic;
using UnityEngine;

namespace CozyQuest
{
    /// <summary>The land a homestead flag claims (Manas, 2026-10-05: "once a house-building area is set, a stump dug out in
    /// it never grows back"): the square of <see cref="Size"/> metres round every flag built, square to the world. A tree's
    /// stump dug out with the shovel inside it is gone for good; outside, the tree still grows back on its day. While the
    /// shovel or the hammer is in hand, each claim within sight has its border drawn on the ground (one line each).</summary>
    public sealed class HomesteadClaim : MonoBehaviour
    {
        public const float Size = 40f, Half = Size * .5f;
        [Tooltip("The border's line on the ground.")] public Material line;
        [Tooltip("The wanderer, whose tool in hand shows the borders.")] public PlayerToolbelt belt;
        readonly List<LineRenderer> borders = new List<LineRenderer>();
        readonly List<Vector3> flags = new List<Vector3>(), drawnFor = new List<Vector3>();
        float nextLook;

        /// <summary>Whether a point lies inside any homestead flag's claim.</summary>
        public static bool Claimed(Vector3 at)
        {
            BuildWorld world = BuildWorld.Active;
            if (!world) return false;
            foreach (Vector3 flag in world.Flags)
                if (Mathf.Abs(at.x - flag.x) <= Half && Mathf.Abs(at.z - flag.z) <= Half) return true;
            return false;
        }

        void Update()
        {
            if (!belt) belt = FindAnyObjectByType<PlayerToolbelt>();
            ToolKind? hand = belt ? belt.Held : null;
            bool show = hand is ToolKind.Shovel or ToolKind.Hammer && BuildWorld.Active;
            if (!show) { Show(0); return; }
            if (Time.time < nextLook) return;
            nextLook = Time.time + .5f;
            flags.Clear();
            Vector3 me = belt.transform.position;
            foreach (Vector3 flag in BuildWorld.Active.Flags)
                if (Mathf.Abs(flag.x - me.x) < 70f && Mathf.Abs(flag.z - me.z) < 70f) flags.Add(flag);
            Show(flags.Count);
            for (int i = 0; i < flags.Count; i++)
                if (i >= drawnFor.Count || (drawnFor[i] - flags[i]).sqrMagnitude > .01f || Time.frameCount % 20 == 0) Lay(borders[i], flags[i], i);
        }
        void Show(int count)
        {
            while (borders.Count < count) borders.Add(NewBorder());
            for (int i = 0; i < borders.Count; i++) if (borders[i].gameObject.activeSelf != i < count) borders[i].gameObject.SetActive(i < count);
        }
        LineRenderer NewBorder()
        {
            var go = new GameObject("Homestead claim border", typeof(LineRenderer));
            go.transform.SetParent(transform, false);
            var border = go.GetComponent<LineRenderer>();
            if (!line) line = new Material(Shader.Find("Universal Render Pipeline/Unlit")) { color = new Color(1f, .86f, .45f) };
            border.sharedMaterial = line; border.loop = true; border.useWorldSpace = true;
            border.widthMultiplier = .14f; border.numCornerVertices = 2;
            border.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; border.receiveShadows = false;
            border.alignment = LineAlignment.TransformZ;
            go.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            return border;
        }
        static readonly List<Vector3> points = new List<Vector3>();
        // Round the square a point a metre, each on the ground under it (the vale's, a chunk's), a hand above it.
        void Lay(LineRenderer border, Vector3 flag, int index)
        {
            while (drawnFor.Count <= index) drawnFor.Add(Vector3.zero);
            drawnFor[index] = flag;
            points.Clear();
            int side = Mathf.RoundToInt(Size);
            void Edge(Vector3 from, Vector3 step) { for (int i = 0; i < side; i++) points.Add(OnGround(from + step * i, flag.y)); }
            Vector3 sw = new Vector3(flag.x - Half, 0f, flag.z - Half);
            Edge(sw, Vector3.right); Edge(sw + Vector3.right * Size, Vector3.forward);
            Edge(sw + new Vector3(Size, 0f, Size), Vector3.left); Edge(sw + Vector3.forward * Size, Vector3.back);
            border.positionCount = points.Count;
            border.SetPositions(points.ToArray());
        }
        static Vector3 OnGround(Vector3 p, float fallback)
        {
            p.y = EnvironmentRules.Surface(p.x, p.z, out float y) ? y : fallback;
            if (Physics.Raycast(new Vector3(p.x, p.y + 3f, p.z), Vector3.down, out RaycastHit hit, 6f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                && (hit.collider is TerrainCollider || hit.collider.GetComponentInParent<EnvironmentGround>() || GroundTile.Is(hit.collider) || hit.collider.GetComponent<RaisedGround>()))
                p.y = hit.point.y;
            p.y += .06f;
            return p;
        }
    }
}
