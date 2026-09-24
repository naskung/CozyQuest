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
        public const float TileSize = 1.2f;
        public int Used { get; private set; }
        readonly List<Mesh> copies = new List<Mesh>();
        public FarmPlot PlotAt(Vector3 at)
        {
            foreach (var plot in plots)
                if (plot.gameObject.activeSelf && Contains(plot.transform.position, at, TileSize * .6f)) return plot;
            return null;
        }
        public bool CanTill(VillagePlayer player, Vector3 at, out string reason)
        {
            reason = "Find clear meadow ground.";
            if (!meadow || Vector3.ProjectOnPlane(at - player.transform.position, Vector3.up).magnitude > 2.1f) return false;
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
                reason = hit.GetComponentInParent<FarmPlot>() ? "There is already a plot here." : "Something is in the way.";
                return false;
            }
            if (!ClearReach(player, at, null)) { reason = "Something is between you and that soil."; return false; }
            if (Used >= plots.Length) { reason = "All meadow plots are in use. Replant existing soil."; return false; }
            reason = "{Tool} · Till meadow"; return true;
        }
        public FarmPlot Till(VillagePlayer player, Vector3 at, out string message)
        {
            if (!CanTill(player, at, out message)) return null;
            var plot = plots[Used++];
            plot.transform.position = at;
            plot.gameObject.SetActive(true);
            ClearGrass(at);
            message = "Soil tilled. Take out the seeds, then {Tool} to plant.";
            return plot;
        }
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
