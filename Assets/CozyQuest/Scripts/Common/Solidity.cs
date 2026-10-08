using System;
using System.Collections.Generic;
using UnityEngine;

namespace CozyQuest
{
    /// <summary>What stops the wanderer, measured from what a model draws: how far its parts reach between the knee and
    /// the head. Trees, bushes, berry bushes, rocks, logs and stumps take their colliders from it as they are planted, so
    /// a new look can never leave behind a collider the size of the old one. Below the knee is stepped over or waded
    /// through (grass, flowers, kerbs); above the head is walked under (eaves, high crowns).</summary>
    public static class Solidity
    {
        public const float Knee = .35f, Head = 1.6f;
        const float Slice = .1f, Spacing = .1f;
        sealed class Profile
        {
            // Round the middle of what it draws low down: how far it reaches in each tenth of a metre of height.
            public Vector2 centre;
            public float[] reach;
            // A long, low thing (a fallen log): its box.
            public bool lying;
            public Bounds box;
        }
        static readonly Dictionary<Mesh, Profile> profiles = new Dictionary<Mesh, Profile>();
        static readonly RaycastHit[] floorHits = new RaycastHit[16];

        /// <summary>What feet stand on at a point: the highest face looking up, looked for from <paramref name="above"/>
        /// over it down to <paramref name="below"/> under it, no more than <paramref name="step"/> above it. Never a
        /// <see cref="SolidBody"/> (only in the way) or the wanderer.</summary>
        public static bool Floor(Vector3 at, float above, float below, float step, out float y)
        {
            y = at.y;
            int n = Physics.RaycastNonAlloc(at + Vector3.up * above, Vector3.down, floorHits, above + below, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            float best = float.MinValue;
            for (int i = 0; i < n; i++)
            {
                RaycastHit hit = floorHits[i];
                if (hit.normal.y <= .6f || hit.point.y > at.y + step || hit.point.y <= best) continue;
                if (SolidBody.Is(hit.collider) || hit.collider.GetComponentInParent<VillagePlayer>()) continue;
                best = hit.point.y;
            }
            if (best == float.MinValue) return false;
            y = best;
            return true;
        }

        static readonly Collider[] roomHits = new Collider[16];
        static readonly RaycastHit[] wayHits = new RaycastHit[32];
        // What walks about is never in anyone's way here: the wanderer, the townsfolk, the villagers, the animals.
        static bool Walker(Collider c) =>
            c.GetComponentInParent<VillagePlayer>() || c.GetComponentInParent<Townsfolk>() || c.GetComponentInParent<VillageNpc>() || c.GetComponentInParent<AmbientCreature>();
        /// <summary>Whether a body of this radius and height has room to stand with its feet here: nothing solid from a
        /// kerb's height up to its head.</summary>
        public static bool Room(Vector3 foot, float radius = .28f, float tall = Head)
        {
            int n = Physics.OverlapCapsuleNonAlloc(foot + Vector3.up * (radius + .3f), foot + Vector3.up * Mathf.Max(radius + .3f, tall - radius), radius,
                roomHits, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++) if (!Walker(roomHits[i])) return false;
            return true;
        }
        /// <summary>Whether that body can walk straight from one place to another without going through anything solid.
        /// What it stands in at the start is left behind (a bench it got up from); with <paramref name="into"/>, so is
        /// what it steps into at the end (the bench it sits down on, the counter it works at).</summary>
        public static bool Clear(Vector3 from, Vector3 to, float radius = .28f, float tall = Head, bool into = false)
        {
            Vector3 way = to - from; way.y = 0f;
            float length = way.magnitude;
            if (length < .01f) return true;
            Vector3 low = from + Vector3.up * (radius + .3f), high = from + Vector3.up * Mathf.Max(radius + .3f, tall - radius);
            int n = Physics.CapsuleCastNonAlloc(low, high, radius, way / length, wayHits, length, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                RaycastHit hit = wayHits[i];
                if (hit.distance <= 0f || Walker(hit.collider)) continue;
                if (into && Touches(hit.collider, to + (low - from), to + (high - from), radius + .05f)) continue;
                return false;
            }
            return true;
        }
        // Whether a collider comes within this distance of a body's middle line (sampled at its ends and middle).
        static bool Touches(Collider c, Vector3 low, Vector3 high, float within)
        {
            if (c is MeshCollider mesh && !mesh.convex) return false;
            for (int i = 0; i <= 2; i++)
            {
                Vector3 p = Vector3.Lerp(low, high, i * .5f);
                if ((c.ClosestPoint(p) - p).sqrMagnitude <= within * within) return true;
            }
            return false;
        }

        static Profile Of(Mesh mesh)
        {
            if (profiles.TryGetValue(mesh, out Profile known)) return known;
            var points = new List<Vector3>();
            if (mesh.isReadable) Sample(mesh, points);
            else { Bounds b = mesh.bounds; foreach (float x in new[]{ -1f, 1f }) foreach (float y in new[]{ -1f, 1f }) foreach (float z in new[]{ -1f, 1f }) points.Add(b.center + Vector3.Scale(b.extents, new Vector3(x, y, z))); }
            var p = new Profile();
            var all = new Bounds(points.Count > 0 ? points[0] : Vector3.zero, Vector3.zero);
            foreach (Vector3 q in points) all.Encapsulate(q);
            p.box = all;
            float along = Mathf.Max(all.size.x, all.size.z), across = Mathf.Min(all.size.x, all.size.z);
            p.lying = along > 2f * Mathf.Max(across, all.size.y);
            // The middle of the lower two metres (a crooked crown leaning off its trunk still sits in the reach round it).
            var low = new Bounds(); bool any = false;
            foreach (Vector3 q in points) if (q.y < 2f) { if (!any) low = new Bounds(q, Vector3.zero); else low.Encapsulate(q); any = true; }
            if (!any) low = all;
            p.centre = new Vector2(low.center.x, low.center.z);
            p.reach = new float[Mathf.Max(1, Mathf.CeilToInt(Mathf.Max(0f, all.max.y) / Slice) + 1)];
            foreach (Vector3 q in points)
            {
                if (q.y < 0f) continue;
                int i = Mathf.Min(p.reach.Length - 1, (int)(q.y / Slice));
                p.reach[i] = Mathf.Max(p.reach[i], new Vector2(q.x - p.centre.x, q.z - p.centre.y).magnitude);
            }
            profiles[mesh] = p;
            return p;
        }
        // Points across every face, a few centimetres apart, so a long thin face shows its middle too.
        static void Sample(Mesh mesh, List<Vector3> into)
        {
            Vector3[] v = mesh.vertices; int[] t = mesh.triangles;
            for (int i = 0; i + 2 < t.Length; i += 3)
            {
                Vector3 a = v[t[i]], b = v[t[i + 1]], c = v[t[i + 2]];
                float longest = Mathf.Max((a - b).magnitude, Mathf.Max((b - c).magnitude, (c - a).magnitude));
                int n = Mathf.Clamp(Mathf.CeilToInt(longest / Spacing), 1, 40);
                for (int s = 0; s <= n; s++) for (int r = 0; r <= n - s; r++) into.Add(a + (b - a) * (s / (float)n) + (c - a) * (r / (float)n));
            }
        }

        /// <summary>Shapes a capsule round what a model planted at this scale draws at body height: upright round a bush, a
        /// crown or a stump, lying along a log. The capsule's object stands where the model is planted, turned as it is (its
        /// own scale is allowed for). Never thinner than <paramref name="least"/>. False, and the capsule left alone, when
        /// nothing of the model reaches the knee.</summary>
        public static bool Fit(CapsuleCollider capsule, Mesh mesh, float scale, float least = 0f) =>
            Fit(capsule, mesh, Matrix4x4.Scale(Vector3.one * scale), 0f, least);

        /// <summary>The same for a model placed by <paramref name="place"/> (moved, scaled and turned about the upright only)
        /// in the frame of the capsule's object, its position and turn without its scale, with the ground at
        /// <paramref name="ground"/> in that frame: a crown on a trunk.</summary>
        public static bool Fit(CapsuleCollider capsule, Mesh mesh, Matrix4x4 place, float ground, float least = 0f)
        {
            if (!capsule || !mesh) return false;
            Profile p = Of(mesh);
            Vector3 x = place.GetColumn(0), y = place.GetColumn(1), z = place.GetColumn(2), at = place.GetColumn(3);
            float sx = x.magnitude, sy = y.magnitude, sz = z.magnitude, wide = Mathf.Max(sx, sz);
            Vector3 centre; float radius, height; int direction;
            if (p.lying)
            {
                if (at.y + p.box.max.y * sy - ground < Knee) return false;
                bool alongX = p.box.size.x >= p.box.size.z;
                radius = Mathf.Max(least, .5f * Mathf.Max((alongX ? p.box.size.z : p.box.size.x) * wide, p.box.size.y * sy));
                height = Mathf.Max((alongX ? p.box.size.x * sx : p.box.size.z * sz), radius * 2f);
                direction = alongX ? 0 : 2;
                centre = place.MultiplyPoint3x4(p.box.center);
            }
            else
            {
                float low = float.MaxValue, high = 0f; radius = 0f;
                for (int i = 0; i < p.reach.Length; i++)
                {
                    float bottom = at.y + i * Slice * sy - ground, top = at.y + (i + 1) * Slice * sy - ground;
                    if (p.reach[i] <= 0f || top < Knee || bottom > Head) continue;
                    radius = Mathf.Max(radius, p.reach[i] * wide);
                    low = Mathf.Min(low, Mathf.Max(bottom, Knee)); high = Mathf.Max(high, Mathf.Min(top, Head));
                }
                if (radius <= 0f) return false;
                radius = Mathf.Max(radius, least);
                // The rounded ends reach past the band, so its whole height holds the full width.
                height = high - low + radius * 2f;
                direction = 1;
                centre = place.MultiplyPoint3x4(new Vector3(p.centre.x, 0f, p.centre.y));
                centre.y = ground + (low + high) * .5f;
            }
            Vector3 own = capsule.transform.lossyScale;
            own = new Vector3(Mathf.Max(Mathf.Abs(own.x), .0001f), Mathf.Max(Mathf.Abs(own.y), .0001f), Mathf.Max(Mathf.Abs(own.z), .0001f));
            capsule.direction = direction;
            capsule.radius = radius / (direction == 0 ? Mathf.Max(own.y, own.z) : direction == 1 ? Mathf.Max(own.x, own.z) : Mathf.Max(own.x, own.y));
            capsule.height = height / (direction == 0 ? own.x : direction == 1 ? own.y : own.z);
            capsule.center = new Vector3(centre.x / own.x, centre.y / own.y, centre.z / own.z);
            return true;
        }
        /// <summary>Boxes over everything a model draws between the knee and the head, in the frame <paramref name="place"/>
        /// puts it in (moved and turned about the upright; the boxes are square to that frame): a cell a side, merged
        /// into as few as they go, each standing on the ground (<paramref name="groundAt"/>, by the cell's middle in the
        /// frame) up to the top of what stands in it. <paramref name="open"/> may leave cells out (already solid).</summary>
        public static List<Bounds> Boxes(Mesh mesh, Matrix4x4 place, Func<float, float, float> groundAt, float cell = .2f, Func<float, float, bool> open = null)
        {
            var boxes = new List<Bounds>();
            if (!mesh || !mesh.isReadable) return boxes;
            Vector3[] v = mesh.vertices; int[] t = mesh.triangles;
            var w = new Vector3[v.Length];
            for (int i = 0; i < v.Length; i++) w[i] = place.MultiplyPoint3x4(v[i]);
            var ground = new Dictionary<Vector2Int, float>();
            var tops = new Dictionary<Vector2Int, float>();
            var band = new HashSet<Vector2Int>();
            float GroundOf(Vector2Int k)
            {
                if (!ground.TryGetValue(k, out float g)) ground[k] = g = groundAt != null ? groundAt((k.x + .5f) * cell, (k.y + .5f) * cell) : 0f;
                return g;
            }
            for (int i = 0; i + 2 < t.Length; i += 3)
            {
                Vector3 a = w[t[i]], b = w[t[i + 1]], c = w[t[i + 2]];
                float longest = Mathf.Max((a - b).magnitude, Mathf.Max((b - c).magnitude, (c - a).magnitude));
                int n = Mathf.Clamp(Mathf.CeilToInt(longest / (cell * .5f)), 1, 400);
                for (int s = 0; s <= n; s++) for (int r = 0; r <= n - s; r++)
                {
                    Vector3 q = a + (b - a) * (s / (float)n) + (c - a) * (r / (float)n);
                    var k = new Vector2Int(Mathf.FloorToInt(q.x / cell), Mathf.FloorToInt(q.z / cell));
                    float g = GroundOf(k);
                    if (q.y < g + Knee) continue;
                    tops[k] = tops.TryGetValue(k, out float top) ? Mathf.Max(top, q.y) : q.y;
                    if (q.y <= g + Head) band.Add(k);
                }
            }
            // Rows of cells, then runs along each row stacked into rectangles while the next row has the same run.
            var rows = new SortedDictionary<int, List<int>>();
            foreach (Vector2Int k in band)
            {
                if (open != null && !open((k.x + .5f) * cell, (k.y + .5f) * cell)) continue;
                if (!rows.TryGetValue(k.y, out List<int> row)) rows[k.y] = row = new List<int>();
                row.Add(k.x);
            }
            var growing = new Dictionary<(int, int), (int z0, int z1)>();
            void Close((int x0, int x1) run, (int z0, int z1) span)
            {
                float low = float.MaxValue, high = float.MinValue;
                for (int z = span.z0; z <= span.z1; z++) for (int x = run.x0; x <= run.x1; x++)
                {
                    var k = new Vector2Int(x, z);
                    low = Mathf.Min(low, GroundOf(k));
                    if (tops.TryGetValue(k, out float top)) high = Mathf.Max(high, top);
                }
                if (high <= low) return;
                boxes.Add(new Bounds(new Vector3((run.x0 + run.x1 + 1) * .5f * cell, (low + high) * .5f, (span.z0 + span.z1 + 1) * .5f * cell),
                    new Vector3((run.x1 - run.x0 + 1) * cell, high - low, (span.z1 - span.z0 + 1) * cell)));
            }
            int last = int.MinValue;
            foreach (var pair in rows)
            {
                var runs = new List<(int, int)>();
                pair.Value.Sort();
                for (int i = 0; i < pair.Value.Count;)
                {
                    int j = i;
                    while (j + 1 < pair.Value.Count && pair.Value[j + 1] == pair.Value[j] + 1) j++;
                    runs.Add((pair.Value[i], pair.Value[j]));
                    i = j + 1;
                }
                var next = new Dictionary<(int, int), (int, int)>();
                foreach (var run in runs)
                    next[run] = growing.TryGetValue(run, out var span) && pair.Key == last + 1 ? (span.z0, pair.Key) : (pair.Key, pair.Key);
                foreach (var old in growing) if (!next.TryGetValue(old.Key, out var kept) || kept.Item1 != old.Value.z0) Close(old.Key, old.Value);
                growing = new Dictionary<(int, int), (int z0, int z1)>();
                foreach (var run in next) growing[run.Key] = run.Value;
                last = pair.Key;
            }
            foreach (var old in growing) Close(old.Key, old.Value);
            return boxes;
        }
    }
}
