using System;
using System.Collections.Generic;
using UnityEngine;

namespace CozyQuest
{
    /// <summary>What a townsfolk does at a place. Inside is behind a door: at home asleep, at the inn, at work indoors.</summary>
    public enum TownActivity { Inside, Stand, Tend, Hammer, Dig, Chop, Sweep, SitBench, SitGround, Chat, Play, Patrol, Fish, Read }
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
        public static TownLife Active { get; private set; }
        /// <summary>One day in seven the market is on: stalls in the square and more folk about it.</summary>
        public static bool MarketDay => VillageClock.Active && IsMarketDay(VillageClock.Active.DayNumber);
        public static bool IsMarketDay(int dayNumber) => dayNumber % 7 == 5;

        List<int>[] around;
        float[] cost; int[] from; bool[] done;

        void OnEnable() => Active = this;
        void OnDisable() { if (Active == this) Active = null; }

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
        /// <summary>The nearest node reached straight from here without going through anything (the bench or counter
        /// stood at left behind); the nearest of all when none of the closest few is.</summary>
        public int NearestClear(Vector3 at)
        {
            int nearest = Nearest(at);
            if (nearest < 0 || Solidity.Clear(at, nodes[nearest])) return nearest;
            var order = new List<int>(nodes.Length);
            for (int i = 0; i < nodes.Length; i++) order.Add(i);
            order.Sort((a, b) => Flat(at, nodes[a]).CompareTo(Flat(at, nodes[b])));
            for (int i = 1; i < Mathf.Min(8, order.Count); i++) if (Solidity.Clear(at, nodes[order[i]])) return order[i];
            return nearest;
        }
        public int Spot(string name)
        {
            for (int i = 0; i < spots.Length; i++) if (spots[i].name == name) return i;
            return -1;
        }

        /// <summary>The way from a point to a spot along the town's paths: to the nearest node, node by node (the shortest
        /// way), then straight to the spot. Returns its length in metres.</summary>
        public float Route(Vector3 start, int spot, List<Vector3> into)
        {
            into.Clear();
            if (spot < 0 || spot >= spots.Length) return 0f;
            TownSpot goal = spots[spot];
            Links();
            int a = NearestClear(start), b = goal.node;
            if (a < 0 || b < 0 || b >= nodes.Length || Flat(start, goal.at) < 2.5f && Solidity.Clear(start, goal.at, into: true))
            { into.Add(goal.at); return Flat(start, goal.at); }
            for (int i = 0; i < nodes.Length; i++) { cost[i] = float.MaxValue; from[i] = -1; done[i] = false; }
            cost[a] = 0f;
            while (true)
            {
                int next = -1; float least = float.MaxValue;
                for (int i = 0; i < nodes.Length; i++) if (!done[i] && cost[i] < least) { least = cost[i]; next = i; }
                if (next < 0 || next == b) break;
                done[next] = true;
                foreach (int n in around[next])
                {
                    float c = cost[next] + Flat(nodes[next], nodes[n]);
                    if (c < cost[n]) { cost[n] = c; from[n] = next; }
                }
            }
            if (cost[b] == float.MaxValue) { into.Add(goal.at); return Flat(start, goal.at); }
            for (int n = b; n >= 0; n = from[n]) into.Add(nodes[n]);
            into.Reverse();
            // Not back to a node behind: from where they stand straight on to the second when it is nearer the way (and
            // nothing stands between).
            if (into.Count > 1 && Flat(start, into[1]) < Flat(into[0], into[1]) && Solidity.Clear(start, into[1])) into.RemoveAt(0);
            into.Add(goal.at);
            float length = Flat(start, into[0]);
            for (int i = 1; i < into.Count; i++) length += Flat(into[i - 1], into[i]);
            return length;
        }
        static float Flat(Vector3 a, Vector3 b) { float dx = a.x - b.x, dz = a.z - b.z; return Mathf.Sqrt(dx * dx + dz * dz); }
    }
}
