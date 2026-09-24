using System.Collections.Generic;
using UnityEngine;

namespace CozyQuest
{
    public sealed class MeadowFarming : MonoBehaviour
    {
        public Collider meadow;
        public Bounds[] protectedGround = System.Array.Empty<Bounds>();
        public FarmPlot[] plots = System.Array.Empty<FarmPlot>();
        public MeshFilter[] grassCarpets = System.Array.Empty<MeshFilter>();
        public Transform[] tufts = System.Array.Empty<Transform>();
        [Tooltip("Tilled soil for every set of tilled neighbours: bit 1 north, 2 east, 4 south, 8 west. Plots side by side join into one bed.")]
        public Mesh[] soilShapes = System.Array.Empty<Mesh>();
        public const float TileSize = 1.2f;
        /// <summary>How far from the wanderer a plot can be tilled.</summary>
        public const float Reach = 2.3f;
        /// <summary>How far a pattern of plots may stretch ahead, from the square in front.</summary>
        public const float BlockReach = 9f;
        public int Used { get; private set; }
        readonly List<Mesh> copies = new List<Mesh>();
        public FarmPlot PlotAt(Vector3 at)
        {
            foreach (var plot in plots)
                if (plot.gameObject.activeSelf && Contains(plot.transform.position, at, TileSize * .6f)) return plot;
            return null;
        }
        public bool CanTill(VillagePlayer player, Vector3 at, out string reason) => CanTill(player, at, out reason, Reach);
        public bool CanTill(VillagePlayer player, Vector3 at, out string reason, float reach)
        {
            reason = "Find clear meadow ground.";
            if (!meadow || Vector3.ProjectOnPlane(at - player.transform.position, Vector3.up).magnitude > reach) return false;
            if (Mathf.Abs(at.y - meadow.bounds.max.y) > .12f) return false;
            // Check the whole footprint, including support at every corner, not just its centre.
            float half = TileSize * .5f + .08f;
            foreach (var offset in new[]{Vector3.zero, new Vector3(-half,0,-half), new Vector3(half,0,-half), new Vector3(-half,0,half), new Vector3(half,0,half)})
                if (!Physics.Raycast(at + offset + Vector3.up * 2f, Vector3.down, out var hit, 3f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                    || hit.collider != meadow || hit.normal.y < .95f) return false;
            var footprint = new Bounds(at + Vector3.up * .5f, new Vector3(half * 2f, 1f, half * 2f));
            foreach (var area in protectedGround)
                if (area.Intersects(footprint)) { reason = "Keep paths, buildings and plants clear."; return false; }
            foreach (var hit in Physics.OverlapBox(footprint.center, footprint.extents, Quaternion.identity, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide))
            {
                if (hit == meadow || hit.transform.IsChildOf(player.transform)) continue;
                var plot = hit.GetComponentInParent<FarmPlot>();
                // A meadow plot may touch this one edge to edge; only overlapping it is refused.
                if (plot && System.Array.IndexOf(plots, plot) >= 0 && !Overlaps(plot.transform.position, at)) continue;
                reason = plot ? "There is already a plot here." : "Something is in the way.";
                return false;
            }
            if (!ClearReach(player, at, null)) { reason = "Something is between you and that soil."; return false; }
            if (Used >= plots.Length) { reason = "All meadow plots are in use. Replant existing soil."; return false; }
            reason = "{Tool} · Till meadow"; return true;
        }
        /// <summary>Tills every square of a pattern that can be: the first (the one in front) must be within reach, the
        /// rest may stretch further ahead. Returns how many were tilled.</summary>
        public int TillBlock(VillagePlayer player, IReadOnlyList<Vector3> squares, out string message)
        {
            int made = 0; string refused = null;
            for (int i = 0; i < squares.Count; i++)
            {
                if (!CanTill(player, squares[i], out string reason, i == 0 ? Reach : BlockReach)) { refused ??= reason; continue; }
                var plot = plots[Used++];
                plot.transform.position = squares[i];
                plot.gameObject.SetActive(true);
                ClearGrass(squares[i]);
                made++;
            }
            if (made > 0) JoinSoil();
            string next = "Take out the seeds, then {Tool} to plant.";
            message = made == 0 ? refused
                : made == squares.Count ? (made == 1 ? "Soil tilled. " + next : made + " plots tilled. " + next)
                : made + " of " + squares.Count + " plots tilled; " + refused;
            return made;
        }
        public FarmPlot Till(VillagePlayer player, Vector3 at, out string message)
        {
            if (!CanTill(player, at, out message)) return null;
            var plot = plots[Used++];
            plot.transform.position = at;
            plot.gameObject.SetActive(true);
            ClearGrass(at);
            JoinSoil();
            message = "Soil tilled. Take out the seeds, then {Tool} to plant.";
            return plot;
        }
        /// <summary>Tidy rows: the square to till is the one on the grid of the nearest plot (or of the meadow, when
        /// none is near) closest to where the wanderer is aiming, in front of them and not under their feet.</summary>
        public Vector3 Snap(Vector3 aim, Vector3 standing, Vector3 facing)
        {
            Vector3 anchor = Vector3.zero; float nearest = 3.5f * 3.5f;
            foreach (var plot in plots)
            {
                if (!plot || !plot.gameObject.activeSelf) continue;
                Vector3 d = plot.transform.position - aim; d.y = 0f;
                if (d.sqrMagnitude < nearest) { nearest = d.sqrMagnitude; anchor = plot.transform.position; }
            }
            float cx = Mathf.Round((aim.x - anchor.x) / TileSize), cz = Mathf.Round((aim.z - anchor.z) / TileSize);
            // If no square fits (turned side-on at the edge of one), the plain grid square is shown, and refused.
            Vector3 best = new Vector3(anchor.x + cx * TileSize, aim.y, anchor.z + cz * TileSize); float bestDistance = float.MaxValue;
            for (int i = -1; i <= 1; i++) for (int j = -1; j <= 1; j++)
            {
                var cell = new Vector3(anchor.x + (cx + i) * TileSize, aim.y, anchor.z + (cz + j) * TileSize);
                Vector3 fromFeet = cell - standing; fromFeet.y = 0f;
                bool underFeet = Mathf.Abs(fromFeet.x) < TileSize * .5f + .3f && Mathf.Abs(fromFeet.z) < TileSize * .5f + .3f;
                if (underFeet || Vector3.Dot(fromFeet, facing) < .4f || fromFeet.magnitude > Reach) continue;
                float distance = (new Vector3(cell.x - aim.x, 0f, cell.z - aim.z)).sqrMagnitude;
                if (distance < bestDistance) { bestDistance = distance; best = cell; }
            }
            return best;
        }
        /// <summary>Gives every tilled plot the soil shape for the plots beside it, so neighbours read as one bed.</summary>
        public void JoinSoil()
        {
            if (soilShapes == null || soilShapes.Length < 16) return;
            foreach (var plot in plots)
            {
                if (!plot || !plot.gameObject.activeSelf) continue;
                var soil = plot.transform.Find("Furrowed soil")?.GetComponent<MeshFilter>();
                if (soil) soil.sharedMesh = soilShapes[Neighbours(plot)];
            }
        }
        /// <summary>Which sides of a plot have a tilled plot right against them: 1 north, 2 east, 4 south, 8 west.</summary>
        public int Neighbours(FarmPlot plot)
        {
            int mask = 0; Vector3 p = plot.transform.position;
            foreach (var other in plots)
            {
                if (!other || other == plot || !other.gameObject.activeSelf) continue;
                Vector3 d = other.transform.position - p;
                if (Mathf.Abs(d.x) < .05f && Mathf.Abs(d.z - TileSize) < .05f) mask |= 1;
                if (Mathf.Abs(d.z) < .05f && Mathf.Abs(d.x - TileSize) < .05f) mask |= 2;
                if (Mathf.Abs(d.x) < .05f && Mathf.Abs(d.z + TileSize) < .05f) mask |= 4;
                if (Mathf.Abs(d.z) < .05f && Mathf.Abs(d.x + TileSize) < .05f) mask |= 8;
            }
            return mask;
        }
        static bool Overlaps(Vector3 a, Vector3 b) => Mathf.Abs(a.x - b.x) < TileSize - .02f && Mathf.Abs(a.z - b.z) < TileSize - .02f;
        public static bool ClearReach(VillagePlayer player, Vector3 at, Collider target)
        {
            Vector3 start = player.transform.position + Vector3.up * .7f;
            Vector3 end = at + Vector3.up * .7f;
            foreach (var hit in Physics.RaycastAll(start, (end-start).normalized, Vector3.Distance(start,end), Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                if (hit.collider != target && !hit.transform.IsChildOf(player.transform)) return false;
            return true;
        }
        void ClearGrass(Vector3 at)
        {
            foreach (var tuft in tufts)
                if (tuft && Contains(at, tuft.position, TileSize * .7f)) tuft.gameObject.SetActive(false);
            foreach (var filter in grassCarpets)
            {
                Mesh mesh = filter.sharedMesh;
                if (!copies.Contains(mesh)) { mesh = Instantiate(mesh); filter.sharedMesh = mesh; copies.Add(mesh); }
                var vertices = mesh.vertices; var triangles = mesh.triangles; var kept = new List<int>(triangles.Length);
                for (int i = 0; i < triangles.Length; i += 3)
                {
                    bool inside = false;
                    for (int j = 0; j < 3; j++) inside |= Contains(at, filter.transform.TransformPoint(vertices[triangles[i+j]]), TileSize * .55f);
                    if (!inside) { kept.Add(triangles[i]); kept.Add(triangles[i+1]); kept.Add(triangles[i+2]); }
                }
                mesh.SetTriangles(kept, 0);
            }
        }
        void OnDestroy() { foreach (var mesh in copies) if (mesh) Destroy(mesh); }
        static bool Contains(Vector3 centre, Vector3 at, float half) => Mathf.Abs(centre.x-at.x) < half && Mathf.Abs(centre.z-at.z) < half;
    }
}
