using System.Collections.Generic;
using UnityEngine;

namespace CozyQuest.Editor
{
    // ---- Placing the vale's props clear of each other and of what is built (Manas, 2026-10-01: "placed oddly, not lined
    // up, on top of each other"). Every prop and lantern is checked where the plan puts it: not in a house, the river or the
    // pool, on steps, on a bridge or where one lands, across a fence line, across the edge of a level (half on a terrace and
    // half off, so it floats or sinks), by the well, or over something already standing (a building, the greenhouse, also
    // off the lanes); if it is, it moves to the nearest clear spot within a metre and a half (more for a big thing).
    public static partial class VillageBuilder
    {
        /// <summary>What already stands on the ground, as boxes in the world (x, z). Reset each build.</summary>
        static readonly List<Rect> valeTaken = new List<Rect>();
        /// <summary>Where the props were put in the end (ValeProps.Put, after moving them clear): what, where, turned how, how
        /// big; for the townsfolk's places (a bench's seats, a woodpile's chopping spot).</summary>
        static readonly List<(string cluster, string mesh, Vector3 at, float yaw, Bounds size)> valePlaced = new List<(string, string, Vector3, float, Bounds)>();
        static Vector2 valeStallAt, valeGlassAt;
        static readonly List<string> valeMoved = new List<string>();
        static Rect[] ValeFenced => new[]{ ValeGardenSE, ValeBedsSW, ValeFieldsNE };

        /// <summary>Whether a footprint is clear to stand on; if not, what is in the way.</summary>
        static bool ValeSpotFree(Rect r, out string why, bool offLanes = false)
        {
            var corners = new[]{ r.center, new Vector2(r.xMin, r.yMin), new Vector2(r.xMax, r.yMin), new Vector2(r.xMin, r.yMax), new Vector2(r.xMax, r.yMax) };
            float low = float.MaxValue, high = float.MinValue;
            foreach (Vector2 p in corners)
            {
                if (FromLine(p, ValeRiverLine, out float along) < ValeRiverWall(along) + .3f || Vector2.Distance(p, ValePoolAt) < ValePoolRadius + .6f) { why = "the river"; return false; }
                if (ValeOnSteps(p, .15f)) { why = "steps"; return false; }
                if (ValeNearBridge(p, .5f)) { why = "a bridge"; return false; }
                if (offLanes && ValeLaneDistance(p.x, p.y) < .25f) { why = "a lane"; return false; }
                if (ValeUnderHouse(p.x, p.y, -.02f)) { why = "a house"; return false; }
                if (Vector2.Distance(p, ValePlaza) < 1.35f) { why = "the well"; return false; }
                float level = ValeLevelAt(p.x, p.y);
                low = Mathf.Min(low, level); high = Mathf.Max(high, level);
            }
            if (high - low > .15f) { why = "the edge of a level"; return false; }
            foreach (Rect fence in ValeFenced)
            {
                Rect outer = Rect.MinMaxRect(fence.xMin - .25f, fence.yMin - .25f, fence.xMax + .25f, fence.yMax + .25f);
                Rect inner = Rect.MinMaxRect(fence.xMin + .25f, fence.yMin + .25f, fence.xMax - .25f, fence.yMax - .25f);
                bool inside = r.xMin > inner.xMin && r.xMax < inner.xMax && r.yMin > inner.yMin && r.yMax < inner.yMax;
                if (r.Overlaps(outer) && !inside) { why = "a fence"; return false; }
            }
            Rect shrunk = Rect.MinMaxRect(r.xMin + .05f, r.yMin + .05f, r.xMax - .05f, r.yMax - .05f);
            foreach (Rect t in valeTaken) if (t.Overlaps(shrunk)) { why = "something already there"; return false; }
            why = null;
            return true;
        }

        /// <summary>Where a footprint of this size (centred on <paramref name="at"/>) can stand: there if clear, else the
        /// nearest clear spot within a metre and a half (more for a big thing; or there after all, noted, if none). With
        /// <paramref name="offLanes"/> it keeps off the lanes too (a building). The spot is then taken.</summary>
        static Vector2 ValeClearSpot(string what, Vector2 at, Vector2 size, bool offLanes = false)
        {
            Rect Box(Vector2 c) => new Rect(c - size * .5f, size);
            Vector2 spot = at;
            if (!ValeSpotFree(Box(at), out string why, offLanes))
            {
                bool found = false;
                float reach = 1.5f + Mathf.Max(size.x, size.y) * .5f;      // a big thing may have to move further
                for (float r = .3f; r <= reach + .01f && !found; r += .3f)
                    for (int k = 0; k < 16 && !found; k++)
                    {
                        float a = k * Mathf.PI * 2f / 16f;
                        Vector2 c = at + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;
                        if (ValeSpotFree(Box(c), out _, offLanes)) { spot = c; found = true; }
                    }
                valeMoved.Add(what + (found ? " moved " + Vector2.Distance(at, spot).ToString("F1") + " m off " : " left on ") + why);
            }
            valeTaken.Add(Box(spot));
            return spot;
        }
        /// <summary>Marks a footprint as taken without moving it (what the plan fixes: the well, the stall, the cart...).</summary>
        static void ValeTake(Vector2 at, Vector2 size) => valeTaken.Add(new Rect(at - size * .5f, size));
    }
}
