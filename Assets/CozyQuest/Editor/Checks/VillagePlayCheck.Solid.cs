using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;
using Object = UnityEngine.Object;

namespace CozyQuest.Editor
{
    // Nothing is walked through (2026-09-30): everything drawn between the wanderer's knees and head, in the village, the
    // town and every chunk of the streamed world, stands in something solid. Each part is sampled across its faces, and a
    // column is open where the wanderer's own capsule fits with its middle close enough to sink into the part.
    public sealed partial class VillageCheckRunner
    {
        const string SolidReport = "Library/CozyQuestSolid.txt";
        // The body the controller carries (VillageBuilder: radius .3, 1.8 tall). Below the knee is stepped over or
        // waded through (grass, flowers, kerbs); above the head is walked under (eaves, crowns, awnings).
        const float Body = .3f, Knee = .35f, Head = 1.6f;
        // How close the body's middle may come to a part and still count as stopped by it: the body sinks in by
        // Body − Sink at most.
        const float Sink = .15f, Step = .2f;
        static readonly Collider[] solidHits = new Collider[32];
        static readonly RaycastHit[] groundHits = new RaycastHit[16];
        static readonly Vector2[] around = { Vector2.zero, new Vector2(1f, 0f), new Vector2(-1f, 0f), new Vector2(0f, 1f), new Vector2(0f, -1f),
            new Vector2(.7071f, .7071f), new Vector2(-.7071f, .7071f), new Vector2(.7071f, -.7071f), new Vector2(-.7071f, -.7071f) };

        /// <summary>The ground under a point: the streamed land's height, or the highland where it rises.</summary>
        static float GroundAt(float x, float z)
        {
            float g = ChunkLayout.Height(x, z);
            if (!RaisedGround.Any) return g;
            int n = Physics.RaycastNonAlloc(new Vector3(x, g + RaisedGround.Highest + 1f, z), Vector3.down, groundHits, RaisedGround.Highest + 1.2f, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++) if (RaisedGround.Is(groundHits[i].collider)) g = Mathf.Max(g, groundHits[i].point.y);
            return g;
        }
        /// <summary>Whether something the wanderer bumps into overlaps their body standing here.</summary>
        static bool Blocked(Vector3 foot, int layer)
        {
            int n = Physics.OverlapCapsuleNonAlloc(foot + Vector3.up * (Knee + Body), foot + Vector3.up * (1.8f - Body), Body, solidHits, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                Collider c = solidHits[i];
                if (Physics.GetIgnoreLayerCollision(layer, c.gameObject.layer)) continue;
                if (c.GetComponentInParent<VillagePlayer>() || c.GetComponentInParent<Townsfolk>() || c.GetComponentInParent<VillageNpc>() || c.GetComponentInParent<AmbientCreature>()) continue;
                return true;
            }
            return false;
        }
        /// <summary>Whether the wanderer can stand with their middle within <see cref="Sink"/> of this column.</summary>
        static bool OpenColumn(float x, float z, float ground, int layer)
        {
            foreach (Vector2 d in around)
                if (!Blocked(new Vector3(x + d.x * Sink, ground, z + d.y * Sink), layer)) return true;
            return false;
        }

        /// <summary>The columns (on a <see cref="Step"/> grid) where a mesh, placed by <paramref name="place"/>, has a part at
        /// body height over the ground.</summary>
        static void BodyColumns(Mesh mesh, Matrix4x4 place, HashSet<Vector2Int> into)
        {
            Vector3[] v = mesh.vertices; int[] t = mesh.triangles;
            var w = new Vector3[v.Length];
            for (int i = 0; i < v.Length; i++) w[i] = place.MultiplyPoint3x4(v[i]);
            for (int i = 0; i + 2 < t.Length; i += 3)
            {
                Vector3 a = w[t[i]], b = w[t[i + 1]], c = w[t[i + 2]];
                float low = Mathf.Min(a.y, Mathf.Min(b.y, c.y)), high = Mathf.Max(a.y, Mathf.Max(b.y, c.y));
                float g = GroundAt((a.x + b.x + c.x) / 3f, (a.z + b.z + c.z) / 3f);
                if (high < g + Knee || low > g + Head) continue;
                float longest = Mathf.Max((a - b).magnitude, Mathf.Max((b - c).magnitude, (c - a).magnitude));
                int n = Mathf.Clamp(Mathf.CeilToInt(longest / (Step * .5f)), 1, 400);
                for (int s = 0; s <= n; s++) for (int r = 0; r <= n - s; r++)
                {
                    Vector3 p = a + (b - a) * (s / (float)n) + (c - a) * (r / (float)n);
                    if (p.y < g + Knee || p.y > g + Head) continue;
                    into.Add(new Vector2Int(Mathf.RoundToInt(p.x / Step), Mathf.RoundToInt(p.z / Step)));
                }
            }
        }
        static List<Bounds> doorways = new List<Bounds>();
        /// <summary>Of those columns, the ones the wanderer can walk into (doorways are left open on purpose).</summary>
        static List<Vector2> OpenOf(HashSet<Vector2Int> columns, int layer)
        {
            var open = new List<Vector2>();
            foreach (Vector2Int c in columns)
            {
                float x = c.x * Step, z = c.y * Step;
                if (doorways.Exists(d => x > d.min.x && x < d.max.x && z > d.min.z && z < d.max.z)) continue;
                if (OpenColumn(x, z, GroundAt(x, z), layer)) open.Add(new Vector2(x, z));
            }
            return open;
        }
        /// <summary>Open columns gathered into places a metre apart, largest first: "(x, z)×count".</summary>
        static string Places(List<Vector2> open, int most = 6)
        {
            var cells = new Dictionary<Vector2Int, List<Vector2>>();
            foreach (Vector2 p in open)
            {
                var k = new Vector2Int(Mathf.FloorToInt(p.x), Mathf.FloorToInt(p.y));
                if (!cells.TryGetValue(k, out var l)) cells[k] = l = new List<Vector2>();
                l.Add(p);
            }
            // Neighbouring metres join into one place.
            var seen = new HashSet<Vector2Int>(); var places = new List<List<Vector2>>();
            foreach (Vector2Int start in cells.Keys)
            {
                if (!seen.Add(start)) continue;
                var place = new List<Vector2>(); var todo = new Stack<Vector2Int>(); todo.Push(start);
                while (todo.Count > 0)
                {
                    Vector2Int k = todo.Pop(); place.AddRange(cells[k]);
                    for (int dx = -1; dx <= 1; dx++) for (int dz = -1; dz <= 1; dz++)
                    { var m = new Vector2Int(k.x + dx, k.y + dz); if (cells.ContainsKey(m) && seen.Add(m)) todo.Push(m); }
                }
                places.Add(place);
            }
            return string.Join(" ", places.OrderByDescending(p => p.Count).Take(most).Select(p =>
            { Vector2 m = Vector2.zero; foreach (Vector2 q in p) m += q; m /= p.Count; return "(" + m.x.ToString("0.0") + ", " + m.y.ToString("0.0") + ")×" + p.Count; }))
                + (places.Count > most ? " … " + places.Count + " places" : "");
        }
        static string Flat2(Vector3 p) => "(" + p.x.ToString("0.0") + ", " + p.z.ToString("0.0") + ")";
        static string PathOf(Transform t) { var s = t.name; for (t = t.parent; t; t = t.parent) s = t.name + "/" + s; return s; }

        /// <summary>What may be walked through on purpose, and why (VillageBuilder.WalkedThrough, shared with the pass that
        /// makes things solid); null for anything that should stand in the way, trees and rocks with their own colliders too.</summary>
        static string WalkedThrough(Renderer r)
        {
            string why = VillageBuilder.WalkedThrough(r);
            return why != null && (why.StartsWith("a tree") || why.StartsWith("a rock")) ? null : why;
        }
        // Of the streamed world's plants, the ones waded through: grass tufts, flowers, pebbles, the fern and the mushrooms.
        static bool WadedThrough(string kind, Mesh m) => kind == "tuft" || kind == "flower" || kind == "pebbles"
            || kind == "woodland floor" && !(m.name.Contains("log") || m.name.Contains("stump"));

        IEnumerator SolidChecks(VillagePlayer player)
        {
            var report = new StringBuilder("CozyQuest: nothing is walked through (" + DateTime.Now.ToString("yyyy-MM-dd HH:mm") + ")\n");
            int layer = player.gameObject.layer;
            Physics.SyncTransforms();
            Transform village = GameObject.Find("Willowmere Village").transform;
            doorways = VillageBuilder.Doorways(village);
            Check(village.Find("Solid bodies") && village.Find("Solid bodies").GetComponentsInChildren<BoxCollider>().Length > 100,
                "What the village and the town draw at body height stands in solid boxes (" + (village.Find("Solid bodies") ? village.Find("Solid bodies").GetComponentsInChildren<BoxCollider>().Length : 0) + ")");
            // ---- The scene: the village, the highland, the town, everything drawn by a renderer of its own.
            var open = new List<(string path, string mat, string why, List<Vector2> at)>();
            int looked = 0, unreadable = 0;
            foreach (MeshRenderer r in Object.FindObjectsByType<MeshRenderer>())
            {
                if (!r.enabled || !r.gameObject.activeInHierarchy || r.GetComponentInParent<Canvas>() || r.GetComponentInParent<Camera>()) continue;
                if (r.GetComponentInParent<WorldChunk>() || r.GetComponentInParent<WorldStreamer>()) continue;
                if (r.GetComponentInParent<VillagePlayer>() || r.GetComponentInParent<Townsfolk>() || r.GetComponentInParent<VillageNpc>() || r.GetComponentInParent<AmbientCreature>()) continue;
                Mesh mesh = r.GetComponent<MeshFilter>() ? r.GetComponent<MeshFilter>().sharedMesh : null;
                if (!mesh) continue;
                Bounds bb = r.bounds;
                float g = GroundAt(bb.center.x, bb.center.z);
                if (bb.max.y < g + Knee - 1f) continue;
                if (!mesh.isReadable) { unreadable++; report.Append("  unreadable: " + PathOf(r.transform) + "\n"); continue; }
                looked++;
                var columns = new HashSet<Vector2Int>();
                BodyColumns(mesh, r.localToWorldMatrix, columns);
                if (columns.Count == 0) continue;
                List<Vector2> walked = OpenOf(columns, layer);
                if (walked.Count > 0) open.Add((PathOf(r.transform), r.sharedMaterial ? r.sharedMaterial.name : "-", WalkedThrough(r), walked));
                if (looked % 40 == 0) yield return null;
            }
            int sceneOpen = open.Where(o => o.why == null).Sum(o => o.at.Count);
            report.Append("\nScene: " + looked + " renderers looked at, " + unreadable + " unreadable; " + sceneOpen + " open columns (" + Step + " m) in "
                + open.Count(o => o.why == null) + " things that should be solid\n");
            foreach (var o in open.Where(o => o.why == null).OrderByDescending(o => o.at.Count))
                report.Append("  OPEN " + o.at.Count + "  " + o.path + " [" + o.mat + "]  " + Places(o.at) + "\n");
            foreach (var o in open.Where(o => o.why != null).OrderByDescending(o => o.at.Count))
                report.Append("  ok (" + o.why + ") " + o.at.Count + "  " + o.path + "\n");

            // ---- The streamed world: every chunk loaded in turn (3 × 3 at a time), each plant sampled from its kit model.
            WorldStreamer streamer = WorldStreamer.Active;
            var kinds = new Dictionary<string, (int plants, int openPlants, int columns, List<Vector2> at)>();
            if (streamer)
            {
                ChunkKit kit = streamer.kit;
                var done = new HashSet<Vector2Int>();
                int reach = streamer.NearReach, stride = reach * 2 + 1;
                for (int cz = WorldGrid.MinZ + reach; cz <= WorldGrid.MaxZ + reach; cz += stride)
                    for (int cx = WorldGrid.MinX + reach; cx <= WorldGrid.MaxX + reach; cx += stride)
                    {
                        var centre = new Vector2Int(Mathf.Min(cx, WorldGrid.MaxX), Mathf.Min(cz, WorldGrid.MaxZ));
                        Vector3 at = WorldGrid.Centre(centre); at.y = GroundAt(at.x, at.z) + .1f;
                        player.TeleportTo(at);
                        yield return null; yield return null;
                        Physics.SyncTransforms();
                        foreach (Vector2Int coord in streamer.Loaded.ToArray())
                        {
                            if (!done.Add(coord)) continue;
                            WorldChunk chunk = streamer.ChunkAt(WorldGrid.Centre(coord));
                            ChunkLayout layout = chunk ? chunk.Layout : null;
                            if (layout == null) continue;
                            void Sample(string kind, List<ChunkLayout.Plant> plants, Func<int, ChunkLayout.Plant, Mesh> meshOf)
                            {
                                for (int i = 0; i < plants.Count; i++)
                                {
                                    ChunkLayout.Plant p = plants[i];
                                    Mesh m = meshOf(i, p);
                                    if (!m) continue;
                                    string key = (WadedThrough(kind, m) ? "(waded) " : "") + kind + " " + m.name;
                                    kinds.TryGetValue(key, out var k);
                                    if (k.at == null) k.at = new List<Vector2>();
                                    k.plants++;
                                    var columns = new HashSet<Vector2Int>();
                                    BodyColumns(m, Matrix4x4.TRS(p.at, Quaternion.Euler(0f, p.yaw, 0f), Vector3.one * p.scale), columns);
                                    List<Vector2> walked = OpenOf(columns, layer);
                                    if (walked.Count > 0) { k.openPlants++; k.columns += walked.Count; if (k.at.Count < 200) k.at.Add(walked[0]); }
                                    kinds[key] = k;
                                }
                            }
                            Sample("tree", layout.trees, (i, p) => i < chunk.Trees.Count && chunk.Trees[i].IsStump ? kit.stump : p.variant < kit.trees.Length ? kit.trees[p.variant] : null);
                            Sample("bush", layout.bushes, (i, p) => p.variant < kit.bushes.Length ? kit.bushes[p.variant] : null);
                            Sample("rock", layout.rocks, (i, p) => kit.rocks.Length > 0 ? kit.rocks[Mathf.Clamp(p.variant, 0, kit.rocks.Length - 1)] : null);
                            Sample("berry bush", layout.berries, (i, p) => i < chunk.BerryBushes.Count && kit.berryBushes != null && p.variant < kit.berryBushes.Length
                                ? (chunk.BerryBushes[i].Ripe ? kit.berryBushes : kit.berryBare)[p.variant] : null);
                            if (kit.details != null) Sample("woodland floor", layout.details, (i, p) => p.variant < kit.details.Length ? kit.details[p.variant] : null);
                            Sample("tuft", layout.tufts, (i, p) => p.variant < kit.tufts.Length ? kit.tufts[p.variant] : null);
                            Sample("flower", layout.flowers, (i, p) => p.variant < kit.flowers.Length ? kit.flowers[p.variant] : null);
                            Sample("pebbles", layout.pebbles, (i, p) => p.variant < kit.pebbles.Length ? kit.pebbles[p.variant] : null);
                            yield return null;
                        }
                    }
                report.Append("\nStreamed world: " + done.Count + " chunks of " + (WorldGrid.CountX * WorldGrid.CountZ) + "\n");
                foreach (var pair in kinds.OrderByDescending(k => k.Value.openPlants))
                    report.Append("  " + (pair.Value.openPlants > 0 ? "OPEN " : "solid ") + pair.Key + ": " + pair.Value.openPlants + " of " + pair.Value.plants
                        + " walked into (" + pair.Value.columns + " columns)" + (pair.Value.at.Count > 0 ? "  e.g. " + string.Join(" ", pair.Value.at.Take(4).Select(p => "(" + p.x.ToString("0") + ", " + p.y.ToString("0") + ")")) : "") + "\n");
            }
            int wildOpen = kinds.Where(k => !k.Key.StartsWith("(waded)")).Sum(k => k.Value.openPlants);
            player.ReturnHome(); Physics.SyncTransforms();
            yield return null;

            // ---- The townsfolk's paths and places, and the villagers' rounds, go round everything.
            TownLife life = Object.FindAnyObjectByType<TownLife>();
            var ways = new List<string>();
            if (life)
            {
                for (int i = 0; i < life.nodes.Length; i++) if (!Solidity.Room(life.nodes[i])) ways.Add("node " + i + " " + Flat2(life.nodes[i]));
                for (int i = 0; i + 1 < life.links.Length; i += 2)
                {
                    Vector3 a = life.nodes[life.links[i]], b = life.nodes[life.links[i + 1]];
                    if (!Solidity.Clear(a, b) || !Solidity.Clear(b, a)) ways.Add("link " + Flat2(a) + "–" + Flat2(b));
                }
                foreach (TownSpot s in life.spots)
                    if (s.node >= 0 && s.node < life.nodes.Length && !Solidity.Clear(life.nodes[s.node], s.at, into: true)) ways.Add("into " + s.name);
            }
            foreach (VillageNpc npc in Object.FindObjectsByType<VillageNpc>())
                if (npc.mode == VillageNpc.Mode.Stroll)
                    for (int i = 0; i < npc.route.Length; i++)
                        if (!Solidity.Clear(npc.route[i], npc.route[(i + 1) % npc.route.Length])) ways.Add(npc.name + " leg " + (i + 1));
            report.Append("\nWays walked by the townsfolk and villagers through something: " + ways.Count + "\n");
            foreach (string w in ways) report.Append("  " + w + "\n");
            File.WriteAllText(SolidReport, report.ToString());
            Check(sceneOpen == 0, "Nothing the village or the town draws at body height is walked through (" + sceneOpen + " open columns; " + SolidReport + ")");
            Check(wildOpen == 0, "Every tree, bush, rock, berry bush, log and stump of the whole streamed world stands in the way (" + wildOpen + " walked into)");
            Check(life && ways.Count == 0, "The townsfolk's paths and places and the villagers' rounds go round everything (" + (ways.Count == 0 ? "all clear" : string.Join("; ", ways.Take(6))) + ")");
        }
    }
}
