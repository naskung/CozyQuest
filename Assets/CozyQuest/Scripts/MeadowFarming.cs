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
        [Tooltip("Thrown up in green bits where the sickle cuts; the felled-tree leaf burst.")] public ParticleSystem clippings;
        [Tooltip("Every crop the plots can grow.")] public CropCatalog crops;
        [Tooltip("The village well, where the watering can is filled.")] public Transform well;
        /// <summary>How close to the well's middle the wanderer must stand to fill the can.</summary>
        public const float WellReach = 2.1f;
        public bool NearWell(VillagePlayer player) => well && player
            && Vector3.ProjectOnPlane(player.transform.position - well.position, Vector3.up).magnitude < WellReach;
        /// <summary>Whether a collider is ground that can be farmed: the village meadow, or a streamed chunk's floor.</summary>
        public bool IsGround(Collider collider) => collider && (collider == meadow || GroundTile.Is(collider));
        /// <summary>The height of the meadow's ground (the vale's level ground).</summary>
        public float GroundLevel => meadow ? meadow.bounds.max.y : 0f;
        /// <summary>The height of farmable ground under a point (the meadow, or a chunk's ground on the wide lands' hills),
        /// looked for from a few metres above it; false where there is none.</summary>
        public bool GroundAt(Vector3 at, out float y)
        {
            y = GroundLevel;
            foreach (RaycastHit hit in Physics.RaycastAll(new Vector3(at.x, at.y + 4f, at.z), Vector3.down, 9f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                if (IsGround(hit.collider) && (y == GroundLevel || hit.point.y > y)) { y = hit.point.y; return true; }
            return false;
        }
        /// <summary>The meadow is grass everywhere until the sickle cuts it. Cut ground is kept as small cells, so
        /// a square cut on the grid is exactly the square the hoe then tills.</summary>
        const float Fine = .3f;
        readonly HashSet<Vector2Int> cut = new HashSet<Vector2Int>();
        public int Used { get; private set; }
        readonly List<Mesh> copies = new List<Mesh>();
        public FarmPlot PlotAt(Vector3 at)
        {
            foreach (var plot in plots)
                if (plot.gameObject.activeSelf && Contains(plot.transform.position, at, TileSize * .6f)) return plot;
            return null;
        }
        public bool CanTill(VillagePlayer player, Vector3 at, out string reason) => CanTill(player, at, out reason, Reach);
        /// <summary>Whether the hoe can till this square. <paramref name="grass"/> false skips the rule that the grass
        /// must be cut first, for checks that look at the ground alone.</summary>
        public bool CanTill(VillagePlayer player, Vector3 at, out string reason, float reach, bool grass = true)
        {
            reason = Lang.T("till.find");
            if (!meadow || Vector3.ProjectOnPlane(at - player.transform.position, Vector3.up).magnitude > reach) return false;
            if (!GroundAt(at, out float ground) || Mathf.Abs(at.y - ground) > .12f) return false;
            // Check the whole footprint, including support at every corner, not just its centre, and that it is about level
            // (on the wide lands' hills a plot goes only where the ground is flat enough for its square of soil).
            float half = TileSize * .5f + .08f;
            foreach (var offset in new[]{Vector3.zero, new Vector3(-half,0,-half), new Vector3(half,0,-half), new Vector3(-half,0,half), new Vector3(half,0,half)})
                if (!Physics.Raycast(at + offset + Vector3.up * 2f, Vector3.down, out var hit, 3f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                    || !IsGround(hit.collider) || hit.normal.y < .95f || Mathf.Abs(hit.point.y - at.y) > .16f) { reason = Lang.T("till.slope"); return false; }
            var footprint = new Bounds(at + Vector3.up * .5f, new Vector3(half * 2f, 1f, half * 2f));
            foreach (var area in protectedGround)
                if (area.Intersects(footprint)) { reason = Lang.T("ground.keep_clear"); return false; }
            if (WorldStreamer.Active && WorldStreamer.Active.Undergrowth(at, half)) { reason = Lang.T("till.in_way"); return false; }
            foreach (var hit in Physics.OverlapBox(footprint.center, footprint.extents, Quaternion.identity, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide))
            {
                if (IsGround(hit) || hit.transform.IsChildOf(player.transform)) continue;
                // Townsfolk walk on by: the reach they can be talked from is no obstacle.
                if (hit.isTrigger && hit.GetComponentInParent<Townsfolk>()) continue;
                var plot = hit.GetComponentInParent<FarmPlot>();
                // A meadow plot may touch this one edge to edge; only overlapping it is refused.
                if (plot && System.Array.IndexOf(plots, plot) >= 0 && !Overlaps(plot.transform.position, at)) continue;
                reason = Lang.T(plot ? "till.plot_here" : "till.in_way");
                return false;
            }
            if (grass && Grassy(at)) { reason = Lang.T("till.grass"); return false; }
            if (!ClearReach(player, at, null)) { reason = Lang.T("till.blocked"); return false; }
            if (!CanGrowPlots) { reason = Lang.T("till.full"); return false; }
            reason = Lang.T("hint.till"); return true;
        }

        // The scene keeps one hidden, fully dressed plot as a prototype. Grow the pool only when a player actually
        // needs it, so a homestead can have as many fields as its chosen part of the meadow allows without paying to
        // render hundreds of empty plot objects from the start.
        bool CanGrowPlots => plots != null && plots.Length > 0 && plots[0] != null;
        /// <summary>Makes room for this many plots at once: for a save with more plots than the scene starts with.</summary>
        public bool Reserve(int count) => EnsurePlotCapacity(count);
        bool EnsurePlotCapacity(int needed)
        {
            if (needed <= (plots == null ? 0 : plots.Length)) return true;
            if (!CanGrowPlots) return false;
            int oldLength = plots.Length;
            int newLength = Mathf.Max(needed, oldLength + 24);
            System.Array.Resize(ref plots, newLength);
            FarmPlot prototype = plots[0];
            for (int i = oldLength; i < newLength; i++)
            {
                plots[i] = Instantiate(prototype, transform);
                plots[i].name = "Meadow plot " + (i + 1);
                plots[i].gameObject.SetActive(false);
                // The first plot is in use by now, often sown: a copy of it starts as bare soil.
                plots[i].Restore(false, null, 0f, 0f, default, 0f, 0f);
            }
            return true;
        }
        /// <summary>Tills every square of a pattern that can be: the first (the one in front) must be within reach, the
        /// rest may stretch further ahead. Returns how many were tilled.</summary>
        public int TillBlock(VillagePlayer player, IReadOnlyList<Vector3> squares, out string message)
        {
            int made = 0; string refused = null;
            for (int i = 0; i < squares.Count; i++)
            {
                if (!CanTill(player, squares[i], out string reason, i == 0 ? Reach : BlockReach)) { refused ??= reason; continue; }
                if (!EnsurePlotCapacity(Used + 1)) { refused ??= Lang.T("till.full"); continue; }
                var plot = plots[Used++];
                plot.transform.position = squares[i];
                plot.gameObject.SetActive(true);
                ClearGrass(squares[i]); MarkCut(squares[i]); Cleared(squares[i], .7f);
                made++;
            }
            if (made > 0) JoinSoil();
            message = made == 0 ? refused : made == squares.Count ? Lang.F("till.done", made) : Lang.F("till.partial", made, squares.Count, refused);
            return made;
        }
        public FarmPlot Till(VillagePlayer player, Vector3 at, out string message)
        {
            if (!CanTill(player, at, out message)) return null;
            if (!EnsurePlotCapacity(Used + 1)) { message = Lang.T("till.full"); return null; }
            var plot = plots[Used++];
            plot.transform.position = at;
            plot.gameObject.SetActive(true);
            ClearGrass(at); MarkCut(at); Cleared(at, .7f);
            JoinSoil();
            message = Lang.F("till.done", 1);
            return plot;
        }
        /// <summary>Whether any grass is left standing on this square.</summary>
        public bool Grassy(Vector3 at)
        {
            float half = TileSize * .5f - .1f;
            int x0 = Mathf.FloorToInt((at.x - half) / Fine), x1 = Mathf.FloorToInt((at.x + half) / Fine);
            int z0 = Mathf.FloorToInt((at.z - half) / Fine), z1 = Mathf.FloorToInt((at.z + half) / Fine);
            for (int x = x0; x <= x1; x++) for (int z = z0; z <= z1; z++)
            {
                float cx = (x + .5f) * Fine, cz = (z + .5f) * Fine;
                if (Mathf.Abs(cx - at.x) < half && Mathf.Abs(cz - at.z) < half && !cut.Contains(new Vector2Int(x, z))) return true;
            }
            return false;
        }
        /// <summary>Whether the grass at this point has been cut (or built over): for a chunk growing its carpet again.</summary>
        public bool IsCut(Vector3 at) => cut.Count > 0 && cut.Contains(new Vector2Int(Mathf.FloorToInt(at.x / Fine), Mathf.FloorToInt(at.z / Fine)));
        /// <summary>Whether any square inside this area has been cut.</summary>
        public bool AnyCut(Bounds area)
        {
            foreach (Vector4 s in cleared)
                if (s.x > area.min.x - TileSize && s.x < area.max.x + TileSize && s.z > area.min.z - TileSize && s.z < area.max.z + TileSize) return true;
            return false;
        }
        void MarkCut(Vector3 at)
        {
            float half = TileSize * .5f + .05f;
            for (int x = Mathf.FloorToInt((at.x - half) / Fine); x <= Mathf.FloorToInt((at.x + half) / Fine); x++)
                for (int z = Mathf.FloorToInt((at.z - half) / Fine); z <= Mathf.FloorToInt((at.z + half) / Fine); z++)
                    if (Mathf.Abs((x + .5f) * Fine - at.x) < half && Mathf.Abs((z + .5f) * Fine - at.z) < half) cut.Add(new Vector2Int(x, z));
        }
        /// <summary>Whether the sickle has anything to cut on this square: meadow ground with grass still standing,
        /// clear of paths and buildings and not already tilled.</summary>
        public bool CanCut(VillagePlayer player, Vector3 at, out string reason, float reach)
        {
            reason = Lang.T("cut.nothing");
            if (!meadow || Vector3.ProjectOnPlane(at - player.transform.position, Vector3.up).magnitude > reach) { reason = Lang.T("cut.far"); return false; }
            if (!Physics.Raycast(at + Vector3.up * 2f, Vector3.down, out var hit, 3f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) || !IsGround(hit.collider)) return false;
            var footprint = new Bounds(at + Vector3.up * .5f, new Vector3(TileSize, 1f, TileSize));
            foreach (var area in protectedGround) if (area.Intersects(footprint)) { reason = Lang.T("ground.keep_clear"); return false; }
            if (PlotAt(at)) { reason = Lang.T("cut.tilled"); return false; }
            if (!Grassy(at)) { reason = Lang.T("cut.done"); return false; }
            return true;
        }
        /// <summary>Cuts the grass on one square: the blades, any tall tuft or wildflower on it. Returns the fibre it
        /// gives: one for the grass, two for each tall tuft, one for each flower.</summary>
        /// <summary>Clears the grass under something built here, quietly: no clippings and no fibre.</summary>
        public void ClearUnder(Vector3 at)
        {
            if (!Grassy(at)) return;
            foreach (var tuft in tufts) if (tuft && tuft.gameObject.activeSelf && Contains(at, tuft.position, TileSize * .55f)) tuft.gameObject.SetActive(false);
            ClearGrass(at, .5f);
            MarkCut(at); Cleared(at, .55f);
        }
        public int Cut(Vector3 at)
        {
            if (!Grassy(at)) return 0;
            int fibre = 1;
            foreach (var tuft in tufts)
                if (tuft && tuft.gameObject.activeSelf && Contains(at, tuft.position, TileSize * .55f))
                {
                    fibre += tuft.name == "Grass patch" ? 2 : 1;
                    tuft.gameObject.SetActive(false);
                }
            ClearGrass(at, .5f);
            MarkCut(at); Cleared(at, .55f);
            if (clippings)
            {
                // A spray of green bits, thrown up and to the side as the blade passes.
                var burst = new ParticleSystem.EmitParams();
                for (int i = 0; i < 10; i++)
                {
                    burst.position = at + new Vector3(Random.Range(-.5f, .5f), .12f, Random.Range(-.5f, .5f));
                    burst.velocity = new Vector3(Random.Range(-1.2f, .4f), Random.Range(.8f, 1.8f), Random.Range(-.4f, .4f));
                    burst.startColor = Color.Lerp(new Color(.36f, .6f, .22f), new Color(.72f, .8f, .38f), Random.value);
                    burst.startSize = Random.Range(.06f, .12f);
                    clippings.Emit(burst, 1);
                }
            }
            return fibre;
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
        // Grass carpets of the streamed chunks loaded now. Their meshes belong to their chunk, so they are cut in place.
        readonly List<MeshFilter> streamed = new List<MeshFilter>();
        public IReadOnlyList<MeshFilter> StreamedCarpets => streamed;
        public void AddCarpet(MeshFilter carpet) { if (carpet && !streamed.Contains(carpet)) streamed.Add(carpet); }
        public void RemoveCarpet(MeshFilter carpet) => streamed.Remove(carpet);
        IEnumerable<MeshFilter> Carpets()
        {
            foreach (var filter in grassCarpets) if (filter) yield return filter;
            foreach (var filter in streamed) if (filter) yield return filter;
        }
        void ClearGrass(Vector3 at, float reach = .7f)
        {
            foreach (var tuft in tufts)
                if (tuft && Contains(at, tuft.position, TileSize * reach)) tuft.gameObject.SetActive(false);
            foreach (var filter in Carpets())
            {
                Mesh mesh = filter.sharedMesh;
                if (!mesh) continue;
                // Only carpets that reach this square.
                var carpet = filter.GetComponent<Renderer>();
                if (carpet && !Contains(carpet.bounds.center, at, Mathf.Max(carpet.bounds.extents.x, carpet.bounds.extents.z) + TileSize)) continue;
                if (!streamed.Contains(filter) && !copies.Contains(mesh)) { mesh = Instantiate(mesh); filter.sharedMesh = mesh; copies.Add(mesh); }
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
        // ---- Saving: every square cut or tilled (x, y, z, and how far round it the grass went), and the plots in use.
        readonly List<Vector4> cleared = new List<Vector4>();
        public IReadOnlyList<Vector4> ClearedSquares => cleared;
        void Cleared(Vector3 at, float reach) => cleared.Add(new Vector4(at.x, at.y, at.z, reach));
        /// <summary>Takes the grass off every saved square in one pass over the carpets, and marks them cut.</summary>
        public void RestoreGround(IList<Vector4> squares)
        {
            if (squares == null || squares.Count == 0) return;
            foreach (Vector4 s in squares)
            {
                var at = new Vector3(s.x, s.y, s.z);
                foreach (var tuft in tufts) if (tuft && Contains(at, tuft.position, TileSize * Mathf.Max(s.w, .55f))) tuft.gameObject.SetActive(false);
                MarkCut(at); cleared.Add(s);
            }
            var near = new List<Vector4>(squares.Count);
            foreach (var filter in grassCarpets)
            {
                if (!filter) continue;
                // Only the squares on this carpet: the ones far out in the world are nothing to do with the meadow's.
                near.Clear();
                var carpet = filter.GetComponent<Renderer>();
                foreach (Vector4 s in squares)
                    if (!carpet || Contains(carpet.bounds.center, new Vector3(s.x, 0f, s.z), Mathf.Max(carpet.bounds.extents.x, carpet.bounds.extents.z) + TileSize)) near.Add(s);
                if (near.Count == 0) continue;
                Mesh mesh = filter.sharedMesh;
                if (!copies.Contains(mesh)) { mesh = Instantiate(mesh); filter.sharedMesh = mesh; copies.Add(mesh); }
                var vertices = mesh.vertices; var triangles = mesh.triangles; var kept = new List<int>(triangles.Length);
                var world = new Vector3[vertices.Length];
                for (int v = 0; v < vertices.Length; v++) world[v] = filter.transform.TransformPoint(vertices[v]);
                for (int i = 0; i < triangles.Length; i += 3)
                {
                    bool inside = false;
                    foreach (Vector4 s in near)
                        for (int j = 0; j < 3 && !inside; j++) inside |= Contains(new Vector3(s.x, 0, s.z), world[triangles[i + j]], TileSize * .55f);
                    if (!inside) { kept.Add(triangles[i]); kept.Add(triangles[i + 1]); kept.Add(triangles[i + 2]); }
                }
                mesh.SetTriangles(kept, 0);
            }
            foreach (var filter in streamed) TrimCut(filter);
        }
        // A streamed carpet loses every blade on a cut square, looked up cell by cell rather than square by square.
        void TrimCut(MeshFilter filter)
        {
            Mesh mesh = filter ? filter.sharedMesh : null;
            if (!mesh) return;
            var vertices = mesh.vertices; var triangles = mesh.triangles; var kept = new List<int>(triangles.Length);
            Vector3 origin = filter.transform.position;
            for (int i = 0; i < triangles.Length; i += 3)
                if (!IsCut(vertices[triangles[i]] + origin) && !IsCut(vertices[triangles[i + 1]] + origin) && !IsCut(vertices[triangles[i + 2]] + origin))
                { kept.Add(triangles[i]); kept.Add(triangles[i + 1]); kept.Add(triangles[i + 2]); }
            mesh.SetTriangles(kept, 0);
        }
        /// <summary>After the saved plots are put back in the first slots: how many are in use, and their joined soil.</summary>
        public void RestorePlots(int used) { Used = Mathf.Clamp(used, 0, plots.Length); JoinSoil(); }
        static bool Contains(Vector3 centre, Vector3 at, float half) => Mathf.Abs(centre.x-at.x) < half && Mathf.Abs(centre.z-at.z) < half;
    }
}
