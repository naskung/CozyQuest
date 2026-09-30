using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace CozyQuest.Editor
{
    // Nothing is walked through (2026-09-30). Everything the village and the town draw between the knee and the head
    // stands in something solid: the fountain's basin, the stalls, the facades' plinths, porches and benches, the garden
    // fences and barrels, the bushes and hedges, the cliffs' bulges. Boxes are measured from what each model draws
    // (Solidity.Boxes) where no collider stands already, and kept under "Solid bodies" (SolidBody: in the way, never
    // ground). What is meant to be walked through or on is named in WalkedThrough, shared with the play check. The
    // townsfolk's paths are then cleared of them: nodes stood in are moved aside, links through anything dropped, and each
    // place reached from a node with a clear way to it. Run by the town builder and `CozyQuest → Make everything solid`
    // (Library/CozyQuestSolid.request); run it again after any pass that changes what stands in the village.
    public static partial class VillageBuilder
    {
        const string SolidGroup = "Solid bodies";
        const float BodyCell = .2f;

        [MenuItem("CozyQuest/Make everything solid")]
        static void MakeSolidMenu()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            Scene scene = SceneManager.GetActiveScene();
            if (scene.path != "Assets/Scenes/SampleScene.unity") scene = EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity");
            parent = GameObject.Find("Willowmere Village")?.transform;
            if (!parent) { Debug.LogError("CozyQuest: no village to make solid."); return; }
            string report = MakeSolid();
            TownLife life = parent.GetComponentInChildren<TownLife>(true);
            if (life) report += "; " + ClearTownWays(life);
            EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
            File.WriteAllText("Library/CozyQuestSolid.result", "PASS: " + report + "\n");
            Debug.Log("CozyQuest: " + report);
        }

        static readonly string[] WalkedGroups = { "Streets", "Stone lanes", "Ground cover", "Meadow grass", "Meadow flower ribbons", "Landscape",
            "Meadow farming", "Weather", "Fallen leaves", "Drinking water", "Fishing gear", "Ground items", "Village HUD", "Built things", "Footbridge",
            "Chimney smoke", "Streamed world", SolidGroup };
        // In the model's own name: grass and flowers waded through, water, and what is walked on (paths, floors, steps,
        // decks, the highland's tops, banks and beds).
        static readonly (string word, string why)[] WalkedWords = {
            ("grass", "grass"), ("flower", "flowers"), ("ribbon", "flowers"), ("fern", "ferns"), ("plants", "reeds and tufts"), ("leaves", "leaves"),
            ("leaf", "leaves"), ("sunbeam", "light"), ("pollen", "light"), ("glow", "light"), ("pebble", "pebbles"), ("shading", "the ground"),
            ("soil", "the ground"), ("meadow", "the ground"), ("path", "walked on"), ("lane", "walked on"), ("floor", "walked on"), ("rug", "walked on"),
            ("step", "walked on"), ("deck", "walked on"), ("dock", "walked on"), ("threshold", "walked on"), ("town square", "walked on"),
            ("footprint", "walked on"), ("field", "walked on"), ("water", "water"), ("runnel", "water"), ("spring fall", "water"), ("bank", "the water's edge"),
            ("pond bed", "the water's edge") };

        /// <summary>What may be walked through (or on) on purpose, and why; null for what should stand in the way.</summary>
        internal static string WalkedThrough(Renderer r)
        {
            if (!(r is MeshRenderer)) return "someone";
            Transform t = r.transform;
            if (t.GetComponentInParent<Canvas>() || t.GetComponentInParent<Camera>()) return "the interface";
            if (t.GetComponentInParent<VillagePlayer>() || t.GetComponentInParent<Townsfolk>() || t.GetComponentInParent<VillageNpc>()
                || t.GetComponentInParent<AmbientCreature>()) return "someone";
            if (t.GetComponentInParent<WorldChunk>() || t.GetComponentInParent<WorldStreamer>()) return "the streamed world (colliders of its own)";
            if (t.GetComponentInParent<GroundItem>()) return "gathered by walking over it";
            if (t.GetComponentInParent<FarmPlot>()) return "crops";
            if (t.GetComponentInParent<BuiltBlock>() || t.GetComponentInParent<FurnitureInstance>()) return "built by the wanderer (colliders of its own)";
            if (t.GetComponentInParent<HingedDoor>()) return "a door";
            if (t.GetComponentInParent<BreakableRock>()) return "a rock (a collider of its own)";
            for (Transform a = t; a; a = a.parent)
            {
                if (a.GetComponent<ChoppableTree>() || a.name == "Tree crown") return "a tree (its trunk reaches round its crown)";
                if (a != t && System.Array.IndexOf(WalkedGroups, a.name) >= 0) return a.name == SolidGroup ? "itself" : "walked over (" + a.name + ")";
            }
            string name = t.name.ToLowerInvariant();
            // Highland tops are walked on; their bulges over the edge are the cliffs'.
            if (name.EndsWith(" top")) return "walked on";
            foreach (var (word, why) in WalkedWords) if (name.Contains(word)) return why;
            return null;
        }

        // The ground under a point: the meadow and the town (at 0), or the highland where it rises.
        static readonly RaycastHit[] solidGround = new RaycastHit[16];
        static float SolidGroundAt(float x, float z)
        {
            float g = 0f;
            int n = Physics.RaycastNonAlloc(new Vector3(x, RaisedGround.Highest + 2f, z), Vector3.down, solidGround, RaisedGround.Highest + 3f, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++) if (solidGround[i].collider.GetComponent<RaisedGround>()) g = Mathf.Max(g, solidGround[i].point.y);
            return g;
        }
        static readonly Collider[] solidHere = new Collider[16];
        // Whether a cell's middle already stands in something solid at body height (what walks about never counts). Only
        // its middle: a cell a collider merely grazes gets its box too, so nothing is left a finger's width open.
        static bool AlreadySolid(Vector3 foot, Quaternion turn)
        {
            float low = foot.y + .12f, high = foot.y + Solidity.Head;
            int n = Physics.OverlapBoxNonAlloc(new Vector3(foot.x, (low + high) * .5f, foot.z), new Vector3(.03f, (high - low) * .5f, .03f),
                solidHere, turn, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                Collider c = solidHere[i];
                if (c.GetComponentInParent<VillagePlayer>() || c.GetComponentInParent<Townsfolk>() || c.GetComponentInParent<VillageNpc>() || c.GetComponentInParent<AmbientCreature>()) continue;
                return true;
            }
            return false;
        }
        // Doorways kept open: round every door, in front of every town door, and the mine's mouth.
        internal static List<Bounds> Doorways(Transform village)
        {
            var ways = new List<Bounds>();
            foreach (HingedDoor door in village.GetComponentsInChildren<HingedDoor>(true))
                foreach (Renderer r in door.GetComponentsInChildren<Renderer>(true)) { Bounds b = r.bounds; b.Expand(new Vector3(2f, 0f, 2f)); ways.Add(b); }
            TownLife life = village.GetComponentInChildren<TownLife>(true);
            if (life) foreach (TownSpot s in life.spots) if (s.name.StartsWith("door:")) ways.Add(new Bounds(s.at, new Vector3(1.4f, 4f, 1.4f)));
            Transform mine = village.Find("Old forest mine/Mine threshold");
            if (mine && mine.GetComponent<Renderer>()) { Bounds b = mine.GetComponent<Renderer>().bounds; b.Expand(new Vector3(.6f, 4f, .6f)); ways.Add(b); }
            return ways;
        }

        /// <summary>Boxes over whatever the village and the town draw at body height with nothing solid there yet.</summary>
        static string MakeSolid()
        {
            Transform group = FreshArt(parent, SolidGroup);
            Physics.SyncTransforms();
            List<Bounds> doorways = Doorways(parent);
            var why = new Dictionary<string, int>();
            int bodies = 0, boxes = 0, unreadable = 0;
            foreach (MeshRenderer r in parent.GetComponentsInChildren<MeshRenderer>())
            {
                if (!r || !r.enabled) continue;
                string reason = WalkedThrough(r);
                if (reason != null) { why[reason] = why.TryGetValue(reason, out int k) ? k + 1 : 1; continue; }
                MeshFilter filter = r.GetComponent<MeshFilter>();
                Mesh mesh = filter ? filter.sharedMesh : null;
                if (!mesh) continue;
                if (!mesh.isReadable) { unreadable++; continue; }
                Bounds bb = r.bounds;
                if (bb.max.y < Solidity.Knee || bb.min.y > RaisedGround.Highest + Solidity.Head) continue;
                Transform t = r.transform;
                Quaternion turn = Quaternion.Euler(0f, t.eulerAngles.y, 0f);
                Matrix4x4 frame = Matrix4x4.TRS(t.position, turn, Vector3.one), back = frame.inverse;
                float lift = t.position.y;
                List<Bounds> found = Solidity.Boxes(mesh, back * t.localToWorldMatrix,
                    (x, z) => { Vector3 w = frame.MultiplyPoint3x4(new Vector3(x, 0f, z)); return SolidGroundAt(w.x, w.z) - lift; }, BodyCell,
                    (x, z) =>
                    {
                        Vector3 w = frame.MultiplyPoint3x4(new Vector3(x, 0f, z));
                        foreach (Bounds d in doorways) if (w.x > d.min.x && w.x < d.max.x && w.z > d.min.z && w.z < d.max.z) return false;
                        w.y = SolidGroundAt(w.x, w.z);
                        return !AlreadySolid(w, turn);
                    });
                if (found.Count == 0) continue;
                var body = new GameObject("Solid " + t.name);
                body.transform.SetParent(group, false);
                body.transform.SetPositionAndRotation(t.position, turn);
                foreach (Bounds b in found) { var box = body.AddComponent<BoxCollider>(); box.center = b.center; box.size = b.size; }
                body.AddComponent<SolidBody>();
                bodies++; boxes += found.Count;
                // The next model's columns see these as solid already.
                Physics.SyncTransforms();
            }
            string walked = string.Join(", ", why.OrderByDescending(p => p.Value).Select(p => p.Value + " " + p.Key));
            return "solid: " + boxes + " boxes over " + bodies + " models" + (unreadable > 0 ? " (" + unreadable + " unreadable)" : "") + "; walked through: " + walked;
        }

        /// <summary>The townsfolk's paths cleared of what stands in the way (the trees' crowns as they stand in play): a
        /// node stood in is moved aside (or dropped), a link through something dropped, each place tied to the nearest node
        /// with a clear way to it.</summary>
        static string ClearTownWays(TownLife life)
        {
            // Standing trees reach as far round as their crowns in play (ChoppableTree.Skirt as it wakes): the same here.
            var probes = new List<GameObject>();
            foreach (ChoppableTree tree in parent.GetComponentsInChildren<ChoppableTree>())
            {
                var trunk = tree.GetComponent<CapsuleCollider>();
                if (!trunk) continue;
                var probe = new GameObject("Skirt probe");
                probe.transform.SetParent(tree.transform, false);
                var c = probe.AddComponent<CapsuleCollider>(); c.direction = trunk.direction; c.radius = trunk.radius; c.height = trunk.height; c.center = trunk.center;
                ChoppableTree.Skirt(c, tree.crown, tree.felledTrunk);
                probes.Add(probe);
            }
            Physics.SyncTransforms();
            try
            {
                Vector3[] nodes = life.nodes;
                int moved = 0, dropped = 0;
                var keep = new bool[nodes.Length];
                for (int i = 0; i < nodes.Length; i++)
                {
                    keep[i] = Solidity.Room(nodes[i]);
                    for (float r = .3f; !keep[i] && r <= 1.51f; r += .3f)
                        for (int a = 0; a < 12 && !keep[i]; a++)
                        {
                            Vector3 aside = nodes[i] + Quaternion.Euler(0f, a * 30f, 0f) * Vector3.forward * r;
                            if (Solidity.Room(aside)) { nodes[i] = aside; keep[i] = true; moved++; }
                        }
                    if (!keep[i]) dropped++;
                }
                var index = new int[nodes.Length]; var kept = new List<Vector3>();
                for (int i = 0; i < nodes.Length; i++) { index[i] = keep[i] ? kept.Count : -1; if (keep[i]) kept.Add(nodes[i]); }
                var links = new List<int>(); int cut = 0, detoured = 0;
                for (int i = 0; i + 1 < life.links.Length; i += 2)
                {
                    int a = life.links[i], b = life.links[i + 1];
                    if (a < 0 || b < 0 || a >= nodes.Length || b >= nodes.Length || index[a] < 0 || index[b] < 0) { cut++; continue; }
                    if (!Solidity.Clear(nodes[a], nodes[b]) || !Solidity.Clear(nodes[b], nodes[a]))
                    {
                        // Something stands across it (a stall, a garden's fence, a rail): a way round it through a new node
                        // beside it, when there is one clear both ways; otherwise the link goes.
                        if (Detour(nodes[a], nodes[b], out Vector3 round)) { kept.Add(round); links.Add(index[a]); links.Add(kept.Count - 1); links.Add(kept.Count - 1); links.Add(index[b]); detoured++; }
                        else cut++;
                        continue;
                    }
                    links.Add(index[a]); links.Add(index[b]);
                }
                // Each place from the nearest node with a clear way into it (the bench or counter at the place left out).
                TownSpot[] spots = life.spots;
                var stuck = new List<string>();
                for (int s = 0; s < spots.Length; s++)
                {
                    int best = -1; float bestD = float.MaxValue, anyD = float.MaxValue; int any = -1;
                    for (int n = 0; n < kept.Count; n++)
                    {
                        float d = Flat(kept[n], spots[s].at);
                        if (d < anyD) { anyD = d; any = n; }
                        if (d < bestD && d < 12f && Solidity.Clear(kept[n], spots[s].at, into: true)) { bestD = d; best = n; }
                    }
                    if (best < 0) { stuck.Add(spots[s].name); best = any; }
                    spots[s].node = best;
                }
                life.nodes = kept.ToArray(); life.links = links.ToArray(); life.spots = spots;
                EditorUtility.SetDirty(life);
                // Every place reached from every other along the paths.
                var root = new int[kept.Count];
                for (int i = 0; i < root.Length; i++) root[i] = i;
                int Root(int i) { while (root[i] != i) i = root[i] = root[root[i]]; return i; }
                for (int i = 0; i + 1 < links.Count; i += 2) root[Root(links[i])] = Root(links[i + 1]);
                var parts = spots.Where(s => s.node >= 0).GroupBy(s => Root(s.node)).OrderByDescending(g => g.Count()).ToList();
                var apart = parts.Skip(1).SelectMany(g => g.Select(s => s.name)).ToList();
                return "town paths: " + kept.Count + " nodes (" + moved + " moved aside, " + dropped + " dropped), " + links.Count / 2 + " links (" + detoured + " round something in the way, " + cut + " cut)"
                    + (stuck.Count > 0 ? "; no clear way into " + string.Join(", ", stuck) : "")
                    + (apart.Count > 0 ? "; cut off from the rest: " + string.Join(", ", apart) : "");
            }
            finally { foreach (GameObject probe in probes) Object.DestroyImmediate(probe); }
        }
        /// <summary>A point beside the way from a to b (off its middle, or a third along) that a body can stand at and walk to
        /// from both ends: the nearest there is, up to two metres aside.</summary>
        static bool Detour(Vector3 a, Vector3 b, out Vector3 round)
        {
            Vector3 across = Vector3.Cross(Vector3.up, b - a); across.y = 0f; across.Normalize();
            for (float d = .3f; d <= 2.01f; d += .15f)
                foreach (float along in new[]{ .5f, .35f, .65f })
                    foreach (float side in new[]{ 1f, -1f })
                    {
                        round = Vector3.Lerp(a, b, along) + across * d * side;
                        if (Solidity.Room(round) && Solidity.Clear(a, round) && Solidity.Clear(round, a) && Solidity.Clear(round, b) && Solidity.Clear(b, round)) return true;
                    }
            round = default;
            return false;
        }
    }
}
