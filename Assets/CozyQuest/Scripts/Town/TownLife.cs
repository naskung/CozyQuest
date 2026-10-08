using System;
using System.Collections.Generic;
using UnityEngine;

namespace CozyQuest
{
    /// <summary>What a townsfolk does at a place. Inside is behind a door: at home asleep, at the inn, at work indoors.
    /// Garden: works their <see cref="FolkGarden"/> (picks the day's bed into a basket, sows it again once the pick is sold,
    /// else hoes between the young plants); Sell: takes the basket to market and lays the pick out on the stall. Appended
    /// only: the days in the scene keep these by number.</summary>
    public enum TownActivity { Inside, Stand, Tend, Hammer, Dig, Chop, Sweep, SitBench, SitGround, Chat, Play, Patrol, Fish, Read, Garden, Sell }
    /// <summary>Which days a part of a townsfolk's day happens on: every day, or only on (or off) market days.</summary>
    public enum TownDays { Every, MarketDay, NotMarketDay }

    /// <summary>A place in the town a townsfolk goes to: a door, a counter, an anvil, a bench, a spot in a ring of friends.
    /// They walk the town's paths to its node, then step straight to it and face its way.</summary>
    [Serializable]
    public struct TownSpot
    {
        public string name;
        public Vector3 at;
        public float yaw;
        [Tooltip("The path node walked to before stepping straight to the spot.")] public int node;
        [Tooltip("For play: they run about the spot as far as this.")] public float roam;
    }

    /// <summary>One part of a townsfolk's day: from an hour (village time, 0–24), at a spot, doing something. With a chance
    /// under 1 it may not happen on a day: then the alternative does, or (with none) what came before carries on.</summary>
    [Serializable]
    public struct TownStop
    {
        public float hour;
        public int spot;
        public TownActivity act;
        [Range(0, 1)] public float chance;
        [Tooltip("-1: none.")] public int altSpot;
        public TownActivity altAct;
        [Tooltip("None: in every season.")] public Seasons seasons;
        public TownDays days;
    }

    /// <summary>The life of Willowmere's town: its paths as a graph of nodes, its places, and the townsfolk living their
    /// days along them (<see cref="Townsfolk"/>). Everything they do follows the village clock, so a night's sleep or a
    /// loaded game finds everyone where the hour puts them. Built by `VillageBuilder.Town.cs`.</summary>
    public sealed class TownLife : MonoBehaviour
    {
        public Vector3[] nodes = Array.Empty<Vector3>();
        [Tooltip("The graph's links, in pairs of node indices.")] public int[] links = Array.Empty<int>();
        public TownSpot[] spots = Array.Empty<TownSpot>();
        [Tooltip("The wanderer, whom the townsfolk greet.")] public VillagePlayer player;
        [Header("Where one may walk")]
        [Tooltip("The ground as a grid of cells from this corner (x, z): 0 where no one may stand (water, or something solid at "
            + "body height), else the height of what is stood on there (the ground, a stair, a bridge's deck), 1 + (height - "
            + "walkBase) / walkStep. With it the way is found over the cells (A*); without it, along the nodes and links.")]
        public byte[] walk = Array.Empty<byte>();
        public Vector2 walkCorner;
        public float walkCell = .5f, walkBase = -2f, walkStep = .03f;
        public int walkWidth, walkDepth;
        [Tooltip("The way is only found inside this (the village, not the streamed woods round it, whose trees come and go). "
            + "Empty: the whole grid.")] public Rect walkWithin;
        /// <summary>The most the ground may rise or fall between two steps a quarter of a metre apart: a kerb.</summary>
        public const float Kerb = .3f;
        /// <summary>The most it may rise or fall from one cell to the next (a stair's tread is about 0.32 a cell).</summary>
        public const float Rise = .45f;
        public static TownLife Active { get; private set; }
        /// <summary>One day in seven the market is on: stalls in the square and more folk about it.</summary>
        public static bool MarketDay => VillageClock.Active && IsMarketDay(VillageClock.Active.DayNumber);
        public static bool IsMarketDay(int dayNumber) => dayNumber % 7 == 5;

        List<int>[] around;
        float[] cost; int[] from; bool[] done;

        [Tooltip("The vale's own life, the one the dog, the cat and the creatures ask about the ground. A hamlet of the wide "
            + "lands has a life of its own for its people, not this.")] public bool primary = true;
        /// <summary>Every life there is: the vale's and the hamlets'.</summary>
        public static readonly List<TownLife> All = new List<TownLife>();
        void OnEnable() { All.Add(this); if (primary) Active = this; }
        void OnDisable() { All.Remove(this); if (Active == this) Active = null; }
        /// <summary>The life whose ground a point is on (a hamlet's or the vale's), or null.</summary>
        public static TownLife At(Vector3 p)
        {
            foreach (TownLife life in All)
                if (life && life.Cell(p) >= 0 && (life.walkWithin.width <= 0f || life.walkWithin.Contains(new Vector2(p.x, p.z)))) return life;
            return null;
        }

        void Links()
        {
            if (around != null && around.Length == nodes.Length) return;
            around = new List<int>[nodes.Length];
            for (int i = 0; i < nodes.Length; i++) around[i] = new List<int>(4);
            for (int i = 0; i + 1 < links.Length; i += 2)
            {
                int a = links[i], b = links[i + 1];
                if (a < 0 || b < 0 || a >= nodes.Length || b >= nodes.Length) continue;
                around[a].Add(b); around[b].Add(a);
            }
            cost = new float[nodes.Length]; from = new int[nodes.Length]; done = new bool[nodes.Length];
        }
        /// <summary>The ground's cell code under a point: 0 water, else its height; -1 off the grid (unknown, so open).</summary>
        public int Cell(Vector3 at)
        {
            if (walk == null || walk.Length == 0 || walkCell <= 0f) return -1;
            int x = Mathf.FloorToInt((at.x - walkCorner.x) / walkCell), z = Mathf.FloorToInt((at.z - walkCorner.y) / walkCell);
            if (x < 0 || z < 0 || x >= walkWidth || z >= walkDepth) return -1;
            return walk[z * walkWidth + x];
        }
        /// <summary>Whether a body may stand here: not in water.</summary>
        public bool Walkable(Vector3 at) => Cell(at) != 0;
        /// <summary>Whether a body may walk straight from a to b: on open ground the whole way (no water, no climb or drop of
        /// more than a kerb between steps) and through nothing solid. What it stands in at the start is left behind, and
        /// with <paramref name="into"/> what it steps into at the end (a bench, a counter).</summary>
        public bool Straight(Vector3 a, Vector3 b, bool into = false, float radius = .25f, float tall = Solidity.Head)
        {
            float length = Flat.Distance(a, b);
            int n = Mathf.Max(1, Mathf.CeilToInt(length / .25f));
            float step = length / n;
            // What they stand in at the start (a bench got up from, a bank's edge) is left behind for up to a metre, and with
            // into, what they step into at the end (the bench sat down on, the counter) for up to a metre; between, every
            // step on open ground.
            int first = 0, last = n;
            while (first <= n && Cell(Vector3.Lerp(a, b, first / (float)n)) == 0) first++;
            if (first * step > 1f) return false;
            if (into) while (last >= first && Cell(Vector3.Lerp(a, b, last / (float)n)) == 0) last--;
            if ((n - last) * step > 1f) return false;
            float prior = float.NaN;
            for (int k = first; k <= last; k++)
            {
                int code = Cell(Vector3.Lerp(a, b, k / (float)n));
                if (code < 0) { prior = float.NaN; continue; }
                if (code == 0) return false;
                float h = walkBase + (code - 1) * walkStep;
                if (!float.IsNaN(prior) && Mathf.Abs(h - prior) > Kerb) return false;
                prior = h;
            }
            return Solidity.Clear(a, b, radius, tall, into);
        }
        public int Nearest(Vector3 at)
        {
            int best = -1; float bestD = float.MaxValue;
            for (int i = 0; i < nodes.Length; i++)
            {
                float dx = nodes[i].x - at.x, dz = nodes[i].z - at.z, d = dx * dx + dz * dz;
                if (d < bestD) { bestD = d; best = i; }
            }
            return best;
        }
        /// <summary>The nearest node reached straight from here over open ground without going through anything (the bench
        /// or counter stood at left behind); the nearest of all when none of the closest dozen is (mid-stair, say).</summary>
        public int NearestClear(Vector3 at)
        {
            int nearest = Nearest(at);
            if (nearest < 0 || Straight(at, nodes[nearest])) return nearest;
            var order = new List<int>(nodes.Length);
            for (int i = 0; i < nodes.Length; i++) order.Add(i);
            order.Sort((a, b) => Flat.Distance(at, nodes[a]).CompareTo(Flat.Distance(at, nodes[b])));
            for (int i = 1; i < Mathf.Min(12, order.Count); i++) if (Straight(at, nodes[order[i]])) return order[i];
            return nearest;
        }
        public int Spot(string name)
        {
            for (int i = 0; i < spots.Length; i++) if (spots[i].name == name) return i;
            return -1;
        }

        /// <summary>The way from a point to a spot along the town's paths: to the nearest node, node by node (the shortest
        /// way), then straight to the spot. Returns its length in metres, or -1 when the paths do not reach it (then the
        /// way is empty: no one walks straight over water or through a wall to get there).</summary>
        public float Route(Vector3 start, int spot, List<Vector3> into)
        {
            into.Clear();
            if (spot < 0 || spot >= spots.Length) return 0f;
            TownSpot goal = spots[spot];
            if (walk != null && walk.Length > 0) return GridRoute(start, goal, into);
            Links();
            int a = NearestClear(start), b = goal.node;
            if (Flat.Distance(start, goal.at) < 2.5f && Straight(start, goal.at, true)) { into.Add(goal.at); return Flat.Distance(start, goal.at); }
            if (a < 0 || b < 0 || b >= nodes.Length) return -1f;
            for (int i = 0; i < nodes.Length; i++) { cost[i] = float.MaxValue; from[i] = -1; done[i] = false; }
            cost[a] = 0f;
            // The shortest way (Dijkstra, the nearest open node taken from a heap).
            heap.Clear(); heap.Add((0f, a));
            while (heap.Count > 0)
            {
                var (least, next) = heap[0];
                heap[0] = heap[heap.Count - 1]; heap.RemoveAt(heap.Count - 1); Down(0);
                if (done[next] || least > cost[next]) continue;
                if (next == b) break;
                done[next] = true;
                foreach (int n in around[next])
                {
                    float c = cost[next] + Flat.Distance(nodes[next], nodes[n]);
                    if (c < cost[n]) { cost[n] = c; from[n] = next; heap.Add((c, n)); Up(heap.Count - 1); }
                }
            }
            if (cost[b] == float.MaxValue) return -1f;
            var path = new List<Vector3>();
            for (int n = b; n >= 0; n = from[n]) path.Add(nodes[n]);
            path.Reverse();
            // Straightened, as anyone walks: from where they are on to the farthest of the next few nodes they can walk to
            // straight over open ground (never cutting a bridge, a stair or a wall), so the grid's corners are not walked.
            Vector3 at = start;
            int i0 = 0;
            while (i0 < path.Count)
            {
                int far = i0;
                for (int j = Mathf.Min(path.Count - 1, i0 + 8); j > i0; j--) if (Straight(at, path[j])) { far = j; break; }
                at = path[far]; into.Add(at); i0 = far + 1;
            }
            into.Add(goal.at);
            float length = Flat.Distance(start, into[0]);
            for (int i = 1; i < into.Count; i++) length += Flat.Distance(into[i - 1], into[i]);
            return length;
        }
        // ---- The way over the ground's cells: A* from the free cell where they stand to the free cell at the place (the one
        // nearest its front: a bench is come to from in front), eight ways round, never cutting a corner, never into a cell no
        // one may stand in, never a rise of more than a stair's between cells; then straightened (the farthest of the next
        // cells walked to straight, again and again) and on into the place itself.
        float[] gScore = Array.Empty<float>();
        int[] parent = Array.Empty<int>(), seen = Array.Empty<int>(), closed = Array.Empty<int>();
        int stamp;
        bool Free(int c) => walk[c] != 0;
        float CellHeight(int c) => walkBase + (walk[c] - 1) * walkStep;
        int CellOf(Vector3 at)
        {
            int x = Mathf.FloorToInt((at.x - walkCorner.x) / walkCell), z = Mathf.FloorToInt((at.z - walkCorner.y) / walkCell);
            return x < 0 || z < 0 || x >= walkWidth || z >= walkDepth ? -1 : z * walkWidth + x;
        }
        Vector3 CellCentre(int c) => new Vector3(walkCorner.x + (c % walkWidth + .5f) * walkCell, CellHeight(c), walkCorner.y + (c / walkWidth + .5f) * walkCell);
        /// <summary>Whether there is a way over the ground from one point to another (with no grid, any).</summary>
        public bool Reachable(Vector3 from, Vector3 to) => walk == null || walk.Length == 0 || Search(from, to, to, out _);
        float GridRoute(Vector3 start, TownSpot goal, List<Vector3> into)
        {
            if (Flat.Distance(start, goal.at) < 2.5f && Straight(start, goal.at, true)) { into.Add(goal.at); return Flat.Distance(start, goal.at); }
            Vector3 front = goal.at + Quaternion.Euler(0f, goal.yaw, 0f) * Vector3.forward * .6f;
            if (!Search(start, goal.at, front, out int found)) return -1f;
            var cells = new List<Vector3>();
            for (int c = found; c >= 0; c = parent[c]) cells.Add(CellCentre(c));
            cells.Reverse();
            Vector3 at = start;
            int i0 = 0;
            while (i0 < cells.Count)
            {
                int far = i0;
                for (int j = Mathf.Min(cells.Count - 1, i0 + 16); j > i0; j--) if (Straight(at, cells[j])) { far = j; break; }
                at = cells[far]; into.Add(at); i0 = far + 1;
            }
            into.Add(goal.at);
            float length = Flat.Distance(start, into[0]);
            for (int i = 1; i < into.Count; i++) length += Flat.Distance(into[i - 1], into[i]);
            return length;
        }
        /// <summary>A* from the free cells within a step and a half of where they stand that they step to straight (the one
        /// under them may be a pocket with no way on), to any free cell within a step and a half of the place that steps
        /// straight into it (those in front of it first: a bench is sat on from its front).</summary>
        bool Search(Vector3 start, Vector3 goalAt, Vector3 front, out int found)
        {
            const float Reach = 1.6f;
            found = -1;
            int count = walk.Length;
            if (gScore.Length != count)
            {
                gScore = new float[count]; parent = new int[count]; seen = new int[count]; closed = new int[count]; goalMark = new int[count]; goalExtra = new float[count];
                stamp = 0;
            }
            stamp++;
            heap.Clear();
            int gc = CellOf(goalAt), sc = CellOf(start);
            if (gc < 0 || sc < 0) return false;
            int goals = 0;
            foreach (int n in Around(gc, 3))
            {
                Vector3 c = CellCentre(n);
                if (Flat.Distance(c, goalAt) > Reach || !Straight(c, goalAt, true)) continue;
                goalMark[n] = stamp; goalExtra[n] = Flat.Distance(c, front) * 2f; goals++;
            }
            if (goals == 0) return false;
            float H(int n) => Mathf.Max(0f, Flat.Distance(CellCentre(n), goalAt) - Reach) + (goalMark[n] == stamp ? goalExtra[n] : 0f);
            foreach (int n in Around(sc, 3))
            {
                Vector3 c = CellCentre(n);
                if (Flat.Distance(c, start) > Reach || n != sc && !Straight(start, c)) continue;
                gScore[n] = Flat.Distance(start, c); parent[n] = -1; seen[n] = stamp;
                heap.Add((gScore[n] + H(n), n)); Up(heap.Count - 1);
            }
            while (heap.Count > 0)
            {
                int c = heap[0].node;
                heap[0] = heap[heap.Count - 1]; heap.RemoveAt(heap.Count - 1); Down(0);
                if (closed[c] == stamp) continue;
                closed[c] = stamp;
                if (goalMark[c] == stamp) { found = c; return true; }
                int cx = c % walkWidth, cz = c / walkWidth;
                float h = CellHeight(c);
                for (int dz = -1; dz <= 1; dz++)
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        if (dx == 0 && dz == 0) continue;
                        int x = cx + dx, z = cz + dz;
                        if (x < 0 || z < 0 || x >= walkWidth || z >= walkDepth) continue;
                        int n = z * walkWidth + x;
                        if (!Free(n) || closed[n] == stamp || Mathf.Abs(CellHeight(n) - h) > Rise) continue;
                        if (walkWithin.width > 0f && !walkWithin.Contains(new Vector2(walkCorner.x + (x + .5f) * walkCell, walkCorner.y + (z + .5f) * walkCell))) continue;
                        // Never round a corner through what blocks it.
                        if (dx != 0 && dz != 0 && (!Free(cz * walkWidth + x) || !Free(z * walkWidth + cx))) continue;
                        float cost = gScore[c] + (dx != 0 && dz != 0 ? 1.4142f : 1f) * walkCell;
                        if (seen[n] == stamp && cost >= gScore[n]) continue;
                        seen[n] = stamp; gScore[n] = cost; parent[n] = c;
                        heap.Add((cost + H(n), n)); Up(heap.Count - 1);
                    }
            }
            return false;
        }
        int[] goalMark = Array.Empty<int>();
        float[] goalExtra = Array.Empty<float>();
        /// <summary>The free cells within this many cells of one (it among them).</summary>
        IEnumerable<int> Around(int c, int reach)
        {
            int cx = c % walkWidth, cz = c / walkWidth;
            for (int dz = -reach; dz <= reach; dz++)
                for (int dx = -reach; dx <= reach; dx++)
                {
                    int x = cx + dx, z = cz + dz;
                    if (x < 0 || z < 0 || x >= walkWidth || z >= walkDepth) continue;
                    int n = z * walkWidth + x;
                    if (Free(n)) yield return n;
                }
        }
        readonly List<(float cost, int node)> heap = new List<(float, int)>();
        void Up(int i)
        {
            while (i > 0) { int up = (i - 1) / 2; if (heap[up].cost <= heap[i].cost) break; (heap[up], heap[i]) = (heap[i], heap[up]); i = up; }
        }
        void Down(int i)
        {
            while (true)
            {
                int l = i * 2 + 1, r = l + 1, least = i;
                if (l < heap.Count && heap[l].cost < heap[least].cost) least = l;
                if (r < heap.Count && heap[r].cost < heap[least].cost) least = r;
                if (least == i) return;
                (heap[least], heap[i]) = (heap[i], heap[least]); i = least;
            }
        }
    }
}
