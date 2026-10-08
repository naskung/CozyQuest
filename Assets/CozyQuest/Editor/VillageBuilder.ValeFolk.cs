using System.Collections.Generic;
using UnityEngine;
using A = CozyQuest.TownActivity;

namespace CozyQuest.Editor
{
    // ---- The vale's people living their days (Manas, 2026-10-01: "make the villagers lively, going about their day as if
    // they had a mind of their own"): the town's Townsfolk and TownLife (VillageBuilder.Townsfolk.cs), given the vale's paths
    // and places. Seven of the town's people move in: the fruit seller keeps the market stall, the farmer works the terrace
    // field, the gardener the garden and the greenhouse, the carpenter chops at the woodpile, the fisher fishes the pool and
    // the river, the elder reads on the benches and strolls, the child plays on the square. Each is out of their door in the
    // morning (opening it), at work, home or on a bench at noon, by the well with the others of an evening, and home to bed;
    // {Use} beside one and they turn and talk. The vale's three old villagers (VillageNpc) are put away.
    public static partial class VillageBuilder
    {
        static string BuildValeFolk(Transform root, VillagePlayer player)
        {
            foreach (VillageNpc old in Object.FindObjectsByType<VillageNpc>(FindObjectsInactive.Include, FindObjectsSortMode.None)) old.gameObject.SetActive(false);
            Physics.SyncTransforms();
            Transform group = Node("Vale life", Vector3.zero, root);
            var life = group.gameObject.AddComponent<TownLife>();
            life.player = player;

            // First the ground as the people know it (Manas, 2026-10-01: "they must not walk through anything, nor where no
            // one could; one just walked straight through the water"): BakeValeWalk.
            string ground = BakeValeWalk(life);

            // ---- The places.
            var spots = new List<TownSpot>();
            void Spot(string name, Vector3 at, float yaw, float roam = 0f) => spots.Add(new TownSpot { name = name, at = at, yaw = yaw, node = -1, roam = roam });
            Vector3 Ground(Vector2 p) => Flat3(p, ValeHeight(p.x, p.y));
            float Facing(Vector2 way) => Mathf.Atan2(way.x, way.y) * Mathf.Rad2Deg;
            // Somewhere round a thing, this far from it, to stand at it: dry, room to stand, on the given level with the
            // ground round it level too (not on a wall's edge), as near the preferred side as can be.
            Vector2 StandBy(Vector2 centre, float distance, Vector2 prefer, float level)
            {
                Vector2 best = centre + prefer.normalized * distance; float least = float.MaxValue;
                for (int k = 0; k < 36; k++)
                {
                    float a = k * 10f * Mathf.Deg2Rad;
                    Vector2 dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a)), q = centre + dir * distance;
                    Vector3 foot = Ground(q);
                    if (Mathf.Abs(foot.y - level) > .2f || !life.Walkable(foot) || !Solidity.Room(foot, .3f, 1.5f)) continue;
                    bool flat = true;
                    for (int r = 0; r < 8 && flat; r++)
                    {
                        Vector2 round = q + new Vector2(Mathf.Cos(r * Mathf.PI / 4f), Mathf.Sin(r * Mathf.PI / 4f)) * .8f;
                        flat = Mathf.Abs(ValeHeight(round.x, round.y) - level) < .2f && life.Walkable(Ground(round));
                    }
                    if (!flat) continue;
                    float off = Vector2.Angle(dir, prefer);
                    if (off < least) { least = off; best = q; }
                }
                return best;
            }
            // Each house's door (at the foot of its steps; going "inside" there is going home) and its yard before it.
            foreach (ValeHouse h in ValeHouses)
            {
                if (h.home) continue;
                string key = ValeFolkKey(h);
                Vector2 door = h.Local(h.doorX, -h.d * .5f - (h.plinth > .1f ? 1.35f : .8f)), yard = h.Local(h.doorX + .4f, -h.d * .5f - 2.6f);
                float outward = h.yaw + 180f;
                Spot("door:" + key, Ground(door), outward);
                Spot("yard:" + key, Ground(yard), outward);
            }
            // The market stall: the seller beside its counter, looking out over the square.
            // The market round the well: the seed seller behind the seed stall, the others behind theirs, facing the well.
            Spot("stall", Ground(ValeRingAt(ValeSeedStallDeg, 5.9f)), Facing(-ValeRingAt(ValeSeedStallDeg, 1f)));
            foreach (var (what, deg) in ValeKitStalls) Spot("stall " + what, Ground(ValeRingAt(deg, 5.15f)), Facing(-ValeRingAt(deg, 1f)));
            // The market street's booths (BuildValeMarket): their keepers behind them, facing the lane.
            // Behind it where that is open and reached from the square, else beside it, else before it on the lane's side (two of
            // the booths back on to the east house's corner).
            Vector3 square = Ground(new Vector2(0f, -3.6f));
            foreach (var (shop, at, yaw) in valeBooths)
            {
                Vector3 fwd = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward, right = Quaternion.Euler(0f, yaw, 0f) * Vector3.right, middle = at + fwd * 1.05f;
                Vector3 chosen = at;
                foreach (Vector3 c in new[]{ at, middle + right * 1.6f, middle - right * 1.6f, middle + right * 1.5f + fwd * .7f, middle - right * 1.5f + fwd * .7f, middle + fwd * 1.1f + right * .7f })
                {
                    Vector3 q = Ground(new Vector2(c.x, c.z));
                    if (life.Walkable(q) && Solidity.Room(q, .28f, 1.5f) && life.Reachable(square, q)) { chosen = q; break; }
                }
                Spot("booth " + shop, chosen, yaw);
            }
            // The craftsmen behind the stalls by their workshops' doors (BuildValeMarket), facing out over them.
            foreach (var (shop, at, yaw) in valeStallKeepers) Spot("keep " + shop, Ground(new Vector2(at.x, at.z)), yaw);
            // The terrace field, the garden and the far bank's beds, inside their gates, in the furrows (VillageBuilder.ValeGardens.cs),
            // and before the fruit stall; the greenhouse's door.
            ValeGardenSpots(life, (name, at, yaw) => Spot(name, at, yaw));
            Spot("greenhouse", Ground(valeGlassAt + new Vector2(0f, -2.4f)), 0f);
            // The woodpile by the west house, and somewhere to stand to chop at it.
            // (and the inn's, the cook's).
            foreach (var (house, name) in new[]{ (ValeHouses[1], "woodpile"), (ValeHouseCalled("Inn"), "inn woodpile") })
            {
                Vector3 woodpile = Ground(house.Local(0f, -house.d * .5f - 2.4f));
                foreach (var placed in valePlaced) if (placed.mesh.Contains("woodpile") && placed.cluster.StartsWith(house.id)) woodpile = placed.at;
                Vector2 pile = new Vector2(woodpile.x, woodpile.z), chop = StandBy(pile, 1.15f, pile - house.At, woodpile.y);
                Spot(name, Ground(chop), Facing(pile - chop));
            }
            // The pool's edge (on the village's side of it) and the river's bank below the stone bridge.
            Vector2 toVillage = (Vector2.zero - ValePoolAt).normalized;
            Vector2 poolEdge = StandBy(ValePoolAt, ValePoolRadius + .8f, (Vector2)(Quaternion.Euler(0f, 0f, 25f) * toVillage), ValeLevels[1].height);
            Spot("pool", Ground(poolEdge), Facing(ValePoolAt - poolEdge));
            ValeBridgeEnds(0, out Vector2 s0, out Vector2 s1); if (Vector2.Distance(s0, Vector2.zero) > Vector2.Distance(s1, Vector2.zero)) (s0, s1) = (s1, s0);
            Vector2 across = (s1 - s0).normalized, bank = s0 + new Vector2(across.y, -across.x) * 3.2f - across * .3f;
            Spot("river", Ground(bank), Facing(across));
            // The benches (two seats each): round the well facing it ("bench sq1a"...), round the green's oak facing out from it
            // ("bench gr1a"...), the home's and the inn's facing away from their walls ("bench homea", "bench inna").
            var counted = new Dictionary<string, int>();
            foreach (var placed in valePlaced)
            {
                if (!placed.mesh.Contains("Bench")) continue;
                string by = placed.cluster.Split(' ')[0];
                string tag = by == "Square" ? "sq" : by == "Green" ? "gr" : by.ToLowerInvariant();
                counted[tag] = counted.TryGetValue(tag, out int n) ? n + 1 : 1;
                string name = "bench " + tag + (tag == "sq" || tag == "gr" ? counted[tag].ToString() : "");
                Vector3 right = Quaternion.Euler(0f, placed.yaw, 0f) * Vector3.right;
                Vector2 middle = new Vector2(placed.at.x, placed.at.z);
                // Sat across it, facing whichever of its two long sides looks to the well, out from the oak, or away from the
                // house it stands against.
                ValeHouse against = System.Array.Find(ValeHouses, x => placed.cluster.StartsWith(x.id) || x.home && by == "Home");
                Vector2 want = by == "Square" ? -middle : by == "Green" ? middle - ValeGreenAt : middle - (against != null ? against.At : ValeHouses[0].At);
                float yaw = placed.yaw;
                if (Vector2.Dot(new Vector2(Mathf.Sin(yaw * Mathf.Deg2Rad), Mathf.Cos(yaw * Mathf.Deg2Rad)), want) < 0f) yaw += 180f;
                // Two seats along it, each where a step forward off it is onto open ground (a bench's end may stand against
                // the stall or a bush), as near a third of the way in from each end as can be and a body's width apart.
                Vector3 forward = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
                var free = new List<float>();
                for (float o = -1.1f; o <= 1.11f; o += .1f)
                {
                    Vector3 seat = placed.at + right * o, step = seat + forward * .8f;
                    if (life.Walkable(step) && life.Straight(seat, step)) free.Add(o);
                }
                float sa = -.6f, sb = .6f;
                if (free.Count > 0)
                {
                    free.Sort((x, y) => Mathf.Abs(x + .6f).CompareTo(Mathf.Abs(y + .6f))); sa = free[0];
                    float bAt = sa; float best = float.MaxValue;
                    foreach (float o in free) if (Mathf.Abs(o - sa) >= .6f && Mathf.Abs(o - .6f) < best) { best = Mathf.Abs(o - .6f); bAt = o; }
                    if (bAt == sa) foreach (float o in free) if (Mathf.Abs(o - sa) > Mathf.Abs(bAt - sa)) bAt = o;
                    sb = bAt;
                }
                Spot(name + "a", placed.at + right * Mathf.Min(sa, sb), yaw);
                Spot(name + "b", placed.at + right * Mathf.Max(sa, sb), yaw);
            }
            // A ring of friends round the well, and the square to play on.
            for (int k = 0; k < 6; k++)
            {
                float a = (k * 60f + 15f) * Mathf.Deg2Rad;
                Vector2 at = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 2.4f;
                Spot("ring " + (k + 1), Ground(at), Facing(-at));
            }
            Spot("square play", Ground(new Vector2(2.6f, -2.4f)), 0f, 2.6f);
            // The elder's stroll: by the stone bridge, the garden's gate, the market, the fields' steps.
            Spot("stroll 1", Ground(s0 - across * 1.4f), Facing(across));
            Spot("stroll 2", Ground(new Vector2(ValeGardenSE.xMin - 1.3f, ValeGardenSE.center.y)), 90f);
            Spot("stroll 3", Ground(ValeRingAt(165f, 3.2f)), Facing(ValeRingAt(165f, 1f)));
            ValeStep(1, out Vector3 fieldFoot, out _, out Vector3 fieldDown, out _, out _);
            Spot("stroll 4", fieldFoot + fieldDown * .9f, Facing(new Vector2(-fieldDown.x, -fieldDown.z)));
            // ---- The green's quarter (VillageBuilder.ValeQuarter.cs): friends round the oak, the green to play on, the shop's
            // door, the smith's anvil and forge, the baker's stall, the flower seller's cart and beds, the washing line.
            Vector2 green = ValeGreenAt;
            for (int k = 0; k < 6; k++)
            {
                float a = (k * 60f) * Mathf.Deg2Rad;
                Vector2 at = VW(ValeGreenU + Mathf.Cos(a) * 4.1f, ValeGreenV + Mathf.Sin(a) * 4.1f);
                Spot("green ring " + (k + 1), Ground(at), Facing(green - at));
            }
            Spot("green play", Ground(VW(ValeGreenU, ValeGreenV - 4.3f)), 0f, 2.4f);
            ValeHouse store = ValeHouseCalled("Store"), smithy = ValeHouseCalled("Smithy"), bakery = ValeHouseCalled("Bakery"), cottage = ValeHouseCalled("Flower cottage"), lane = ValeHouseCalled("Lane house");
            // A place before something in a house's frame, facing it.
            void At(string name, ValeHouse h, float x, float z, float tx, float tz)
            {
                Vector2 at = h.Local(x, z), to = h.Local(tx, tz);
                Spot(name, Ground(at), Facing(to - at));
            }
            At("store counter", store, 1.7f, -store.d * .5f - 1.3f, 1.7f, -store.d * .5f - 5f);
            At("anvil", smithy, -1.6f, -smithy.d * .5f - 2.25f, -1.6f, 0f);
            At("forge", smithy, 1.8f, -smithy.d * .5f - 2f, 1.8f, 0f);
            At("bakery counter", bakery, 2.4f, -bakery.d * .5f - 1f, 2.4f, -bakery.d * .5f - 5f);
            At("flower bed a", cottage, -1.8f, -cottage.d * .5f - 1.35f, -1.8f, 0f);
            At("flower bed b", cottage, 1.9f, -cottage.d * .5f - 1.35f, 1.9f, 0f);
            At("laundry", lane, lane.w * .5f + 1.6f, -1.2f, lane.w * .5f + 1.6f, .2f);
            // The bowyer's range: where he stands to shoot at the straw men.
            ValeHouse bowyerCabin = ValeHouseCalled("Bowyer cabin");
            At("range", bowyerCabin, bowyerCabin.w * .5f + 1.6f, .4f, bowyerCabin.w * .5f + 6.5f, .4f);
            {
                Vector2 cart = VW(36f, -7.8f), toward = (green - cart).normalized;
                Vector2 at = cart + toward * 1.2f + new Vector2(toward.y, -toward.x) * .6f;
                Spot("flower stall", Ground(at), Facing(cart - at));
            }

            // ---- No paths of nodes: the way is found over the ground's cells (TownLife.GridRoute).
            life.nodes = new Vector3[0]; life.links = new int[0];
            life.spots = spots.ToArray();
            UnityEditor.EditorUtility.SetDirty(life);
            int people = BuildTownsfolk(life, group, ValeFolkCast);
            string keepers = ValeGardenKeepers(life, group);
            // Every place walked to from every other place and from the square, as they will walk it (drawn: from the square).
            var routes = new List<List<Vector3>>(); var cut = new List<string>();
            var froms = new List<(string name, Vector3 at)> { ("the square", Ground(new Vector2(0f, -3.6f))) };
            foreach (TownSpot s in spots) froms.Add((s.name, s.at));
            float longest = 0f;
            for (int i = 0; i < spots.Count; i++)
                foreach (var (fromName, from) in froms)
                {
                    var path = new List<Vector3>();
                    float length = life.Route(from, i, path);
                    if (length < 0f) { cut.Add(fromName + " to " + spots[i].name); continue; }
                    longest = Mathf.Max(longest, length);
                    if (fromName != "the square") continue;
                    var whole = new List<Vector3> { from }; whole.AddRange(path); routes.Add(whole);
                }
            ValeFolkMap(life, routes, spots, ValeCore, 6, "Library/CozyQuestValeFolkMap.png");
            ValeFolkMap(life, routes, spots, Rect.MinMaxRect(-35f, -24f, -2f, 6f), 20, "Library/CozyQuestValeFolkWest.png");
            ValeFolkMap(life, routes, spots, Rect.MinMaxRect(-8f, -8f, 8f, 8f), 30, "Library/CozyQuestValeFolkSquare.png");
            ValePlanMap(life, routes, spots, Rect.MinMaxRect(-60f, -60f, 80f, 60f), 5, "Library/CozyQuestValePlan.png");
            return "Folk: " + people + " townsfolk living their days, " + spots.Count + " places; " + keepers + "; " + ground + "; "
                +  (cut.Count == 0 ? "every place walked to from every other and from the square (longest " + longest.ToString("0") + " m)" : "NO WAY: " + string.Join(", ", cut));
        }
        /// <summary>The vale's ground as the people know it (TownLife.walk): a half-metre grid over the whole vale, each cell
        /// either no one's (the river's channel wall to wall and the pool, except under a bridge's deck; anything solid from
        /// a kerb's height to the head, with a body's room round its middle) or the height of what is stood on there: the
        /// ground, a stair (rising along its flight), a bridge's deck (rising to its crown). Laid once what is solid is.</summary>
        static string BakeValeWalk(TownLife life)
        {
            Rect area = ValeGround;
            life.walkCell = .5f; life.walkBase = -2f; life.walkStep = .03f; life.walkCorner = area.min;
            life.walkWidth = Mathf.CeilToInt(area.width / life.walkCell); life.walkDepth = Mathf.CeilToInt(area.height / life.walkCell);
            life.walkWithin = ValeCore;
            var flights = new List<(Vector2 top, Vector2 down, float run, float width, float high, float low)>();
            for (int i = 0; i < ValeStepList.Count; i++)
            {
                ValeStep(i, out Vector3 foot, out Vector3 top, out Vector3 down, out float width, out _);
                Vector2 t = new Vector2(top.x, top.z), f = new Vector2(foot.x, foot.z);
                flights.Add((t, (f - t).normalized, Vector2.Distance(t, f), width, top.y, foot.y));
            }
            var decks = new List<(Vector2 centre, Vector2 across, float half, float width, float baseY, float crown)>();
            for (int i = 0; i < ValeBridges.Length; i++)
            {
                ValeBridge(i, out Vector3 c, out Vector3 across, out float length, out _);
                decks.Add((new Vector2(c.x, c.z), new Vector2(across.x, across.z).normalized, length * .5f, ValeBridges[i].width, c.y, ValeBridges[i].crown));
            }
            var walk = new byte[life.walkWidth * life.walkDepth];
            int wet = 0, solid = 0, onSteps = 0, onDecks = 0;
            for (int z = 0; z < life.walkDepth; z++)
                for (int x = 0; x < life.walkWidth; x++)
                {
                    Vector2 p = area.min + new Vector2(x + .5f, z + .5f) * life.walkCell;
                    float h = ValeHeight(p.x, p.y);
                    bool deck = false;
                    foreach (var f in flights)
                    {
                        Vector2 rel = p - f.top;
                        float along = Vector2.Dot(rel, f.down), side = Mathf.Abs(Vector2.Dot(rel, new Vector2(f.down.y, -f.down.x)));
                        if (along >= -.1f && along <= f.run + .1f && side <= f.width * .5f) { h = Mathf.Lerp(f.high, f.low, Mathf.Clamp01(along / f.run)); onSteps++; }
                    }
                    foreach (var d in decks)
                    {
                        Vector2 rel = p - d.centre;
                        float along = Vector2.Dot(rel, d.across), side = Mathf.Abs(Vector2.Dot(rel, new Vector2(d.across.y, -d.across.x)));
                        if (Mathf.Abs(along) <= d.half && side <= d.width * .5f - .05f) { h = d.baseY + d.crown * (1f - (along / d.half) * (along / d.half)); deck = true; onDecks++; }
                    }
                    if (!deck && (FromLine(p, ValeRiverLine, out float on) < ValeRiverWall(on) + .1f || Vector2.Distance(p, ValePoolAt) < ValePoolRadius + .25f)) { wet++; continue; }
                    if (!Solidity.Room(new Vector3(p.x, h, p.y), .25f, 1.5f)) { solid++; continue; }
                    walk[z * life.walkWidth + x] = (byte)Mathf.Clamp(1 + Mathf.RoundToInt((h - life.walkBase) / life.walkStep), 1, 255);
                }
            life.walk = walk;
            return "the ground " + life.walkWidth + " x " + life.walkDepth + " cells of 0.5 m: " + wet + " water, " + solid + " solid, " + onSteps + " on stairs, " + onDecks + " on bridges";
        }
        /// <summary>The people's ground drawn as the camera sees it (Library/CozyQuestValePlan.png): picture space, u to the right
        /// and v up, every 10 m a grid line (the well at the crossing of the black ones), the woods round the village darker,
        /// off the world black; otherwise as ValeFolkMap, with the houses' doors in white.</summary>
        static void ValePlanMap(TownLife life, List<List<Vector3>> routes, List<TownSpot> spots, Rect plan, int Px, string file)
        {
            // Every cell reached from the square the way TownLife's search goes (eight ways, no corner cut, no rise over a
            // stair's, inside the village); a free cell not reached is drawn purple.
            int W = life.walkWidth, D = life.walkDepth;
            var reached = new bool[life.walk.Length];
            {
                float Hgt(int c) => life.walkBase + (life.walk[c] - 1) * life.walkStep;
                Vector3 sq = Flat3(new Vector2(0f, -3.6f));
                int sx = Mathf.FloorToInt((sq.x - life.walkCorner.x) / life.walkCell), sz = Mathf.FloorToInt((sq.z - life.walkCorner.y) / life.walkCell);
                var queue = new Queue<int>(); int start = sz * W + sx;
                if (life.walk[start] != 0) { reached[start] = true; queue.Enqueue(start); }
                while (queue.Count > 0)
                {
                    int c = queue.Dequeue(), cx = c % W, cz = c / W;
                    for (int dz = -1; dz <= 1; dz++)
                        for (int dx = -1; dx <= 1; dx++)
                        {
                            int x = cx + dx, z = cz + dz;
                            if ((dx == 0 && dz == 0) || x < 0 || z < 0 || x >= W || z >= D) continue;
                            int n = z * W + x;
                            if (reached[n] || life.walk[n] == 0 || Mathf.Abs(Hgt(n) - Hgt(c)) > TownLife.Rise) continue;
                            if (dx != 0 && dz != 0 && (life.walk[cz * W + x] == 0 || life.walk[z * W + cx] == 0)) continue;
                            if (life.walkWithin.width > 0f && !life.walkWithin.Contains(new Vector2(life.walkCorner.x + (x + .5f) * life.walkCell, life.walkCorner.y + (z + .5f) * life.walkCell))) continue;
                            reached[n] = true; queue.Enqueue(n);
                        }
                }
            }
            int w = Mathf.CeilToInt(plan.width * Px), h = Mathf.CeilToInt(plan.height * Px);
            var pixels = new Color32[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float u = plan.xMin + (x + .5f) / Px, v = plan.yMin + (y + .5f) / Px;
                    Vector2 p = VW(u, v);
                    Color32 c;
                    if (!ValeGround.Contains(p)) c = new Color32(0, 0, 0, 255);
                    else
                    {
                        int code = life.Cell(Flat3(p));
                        bool water = FromLine(p, ValeRiverLine, out float on) < ValeRiverWall(on) || Vector2.Distance(p, ValePoolAt) < ValePoolRadius;
                        float g = code > 0 ? life.walkBase + (code - 1) * life.walkStep : 0f;
                        byte grey = (byte)Mathf.Clamp(150 + g * 25f, 0, 255);
                        c = code > 0 ? new Color32(grey, grey, grey, 255) : water ? new Color32(60, 110, 200, 255) : new Color32(120, 30, 30, 255);
                        int cx = Mathf.FloorToInt((p.x - life.walkCorner.x) / life.walkCell), cz = Mathf.FloorToInt((p.y - life.walkCorner.y) / life.walkCell);
                        if (code > 0 && cx >= 0 && cz >= 0 && cx < W && cz < D && !reached[cz * W + cx] && ValeCore.Contains(p)) c = new Color32(170, 60, 200, 255);
                        if (!ValeCore.Contains(p)) c = new Color32((byte)(c.r * .55f), (byte)(c.g * .75f), (byte)(c.b * .55f), 255);
                    }
                    if (Mathf.Abs(Mathf.Repeat(u + 5f, 10f) - 5f) < .55f / Px || Mathf.Abs(Mathf.Repeat(v + 5f, 10f) - 5f) < .55f / Px) c = new Color32(40, 40, 40, 255);
                    if (Mathf.Abs(u) < .55f / Px || Mathf.Abs(v) < .55f / Px) c = new Color32(0, 0, 0, 255);
                    pixels[y * w + x] = c;
                }
            void Put(int px, int py, Color32 col) { if (px >= 0 && py >= 0 && px < w && py < h) pixels[py * w + px] = col; }
            Vector2Int P(Vector3 at) { Vector2 q = ToPlan(at.x, at.z); return new Vector2Int(Mathf.RoundToInt((q.x - plan.xMin) * Px), Mathf.RoundToInt((q.y - plan.yMin) * Px)); }
            foreach (var route in routes)
                for (int i = 0; i + 1 < route.Count; i++)
                {
                    Vector2Int a = P(route[i]), b = P(route[i + 1]);
                    int n = Mathf.Max(Mathf.Abs(b.x - a.x), Mathf.Abs(b.y - a.y), 1);
                    for (int k = 0; k <= n; k++) Put(Mathf.RoundToInt(Mathf.Lerp(a.x, b.x, k / (float)n)), Mathf.RoundToInt(Mathf.Lerp(a.y, b.y, k / (float)n)), new Color32(240, 220, 60, 255));
                }
            foreach (TownSpot s in spots) { Vector2Int c = P(s.at); for (int dy = -2; dy <= 2; dy++) for (int dx = -2; dx <= 2; dx++) Put(c.x + dx, c.y + dy, new Color32(255, 120, 0, 255)); }
            foreach (ValeHouse hs in ValeHouses) { Vector2Int c = P(Flat3(hs.Local(hs.doorX, -hs.d * .5f))); for (int dy = -2; dy <= 2; dy++) for (int dx = -2; dx <= 2; dx++) Put(c.x + dx, c.y + dy, new Color32(255, 255, 255, 255)); }
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.SetPixels32(pixels); tex.Apply();
            System.IO.File.WriteAllBytes(file, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
        }
        /// <summary>The people's ground drawn from above (north up): cells no one may stand in dark red, the river and pool
        /// blue, the ground grey by its height, every way walked yellow, places in orange.</summary>
        static void ValeFolkMap(TownLife life, List<List<Vector3>> routes, List<TownSpot> spots, Rect area, int Px, string file)
        {
            int w = Mathf.CeilToInt(area.width * Px), h = Mathf.CeilToInt(area.height * Px);
            var pixels = new Color32[w * h];
            Vector2Int P(Vector3 at) => new Vector2Int(Mathf.RoundToInt((at.x - area.xMin) * Px), Mathf.RoundToInt((at.z - area.yMin) * Px));
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    var at = new Vector3(area.xMin + (x + .5f) / Px, 0f, area.yMin + (y + .5f) / Px);
                    int code = life.Cell(at);
                    var flat = new Vector2(at.x, at.z);
                    bool water = FromLine(flat, ValeRiverLine, out float on) < ValeRiverWall(on) || Vector2.Distance(flat, ValePoolAt) < ValePoolRadius;
                    float g = code > 0 ? life.walkBase + (code - 1) * life.walkStep : 0f;
                    byte grey = (byte)Mathf.Clamp(150 + g * 25f, 0, 255);
                    pixels[y * w + x] = code > 0 ? new Color32(grey, grey, grey, 255) : water ? new Color32(60, 110, 200, 255) : new Color32(120, 30, 30, 255);
                }
            void Put(int px, int py, Color32 col) { if (px >= 0 && py >= 0 && px < w && py < h) pixels[py * w + px] = col; }
            foreach (var route in routes)
                for (int i = 0; i + 1 < route.Count; i++)
                {
                    Vector2Int a = P(route[i]), b = P(route[i + 1]);
                    int n = Mathf.Max(Mathf.Abs(b.x - a.x), Mathf.Abs(b.y - a.y), 1);
                    for (int k = 0; k <= n; k++) Put(Mathf.RoundToInt(Mathf.Lerp(a.x, b.x, k / (float)n)), Mathf.RoundToInt(Mathf.Lerp(a.y, b.y, k / (float)n)), new Color32(240, 220, 60, 255));
                }
            int r = Mathf.Max(2, Px / 5);
            foreach (TownSpot s in spots) { Vector2Int c = P(s.at); for (int dy = -r; dy <= r; dy++) for (int dx = -r; dx <= r; dx++) Put(c.x + dx, c.y + dy, new Color32(255, 120, 0, 255)); }
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.SetPixels32(pixels); tex.Apply();
            System.IO.File.WriteAllBytes(file, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
        }
        // ---- The vale's dog and cat (Manas, 2026-10-01: they "walk strangely" and are "abnormally small"): sized against the
        // wanderer (a dog's head at 0.42 of their height, a cat's at a quarter), their walk measured from the clip itself —
        // how fast a planted foot slides back under the body — so it plays as fast as they go and their feet stay put. The
        // dog tags along after the wanderer; the cat keeps its distance.
        static string ValeAnimals(VillagePlayer player)
        {
            float tall = player ? StandingHeight(player, true) : 0f;
            if (tall < .5f) tall = 1.2f;
            var notes = new List<string>();
            foreach (AmbientCreature c in Object.FindObjectsByType<AmbientCreature>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (c.flies || !c.animator) continue;
                Transform model = c.animator.transform;
                // Facing the way it walks: these rigs have no bone called a head (what the import turned them by), so they
                // walked sideways; their legs' IK targets say which end is the front.
                Vector3 front = CreatureFront(c);
                if (front.sqrMagnitude > .5f && Vector3.Angle(front, Vector3.forward) > 2f)
                {
                    notes.Add(c.name + " turned " + Vector3.SignedAngle(front, Vector3.forward, Vector3.up).ToString("0") + "° to walk forwards");
                    model.localRotation = Quaternion.FromToRotation(front, Vector3.forward) * model.localRotation;
                }
                bool dog = c.name.Contains("Dog"), cat = c.name.Contains("Cat");
                if (!dog && !cat) { UnityEditor.EditorUtility.SetDirty(model); continue; }
                // By the height of its head (the top of its front half), not its bounds: a cat's tail held up stood
                // twice as tall as its head, so it was sized by its tail and looked a kitten.
                float was = HeadHeight(c);
                if (was > .01f) model.localScale *= tall * (dog ? .42f : .25f) / was;
                float now = HeadHeight(c);
                c.pace = dog ? 1f : .6f; c.roam = dog ? 2.6f : 1.6f;
                c.follows = dog; c.shy = cat;
                c.rest = dog ? new Vector2(2f, 6f) : new Vector2(4f, 10f);
                AnimationClip walk = null, idle = null;
                if (c.animator.runtimeAnimatorController is UnityEditor.Animations.AnimatorController controller)
                    foreach (var s in controller.layers[0].stateMachine.states)
                    {
                        if (s.state.name == "Moving") walk = s.state.motion as AnimationClip;
                        if (s.state.name == "Idle") idle = s.state.motion as AnimationClip;
                    }
                float stride = WalkSpeed(c, walk);
                if (idle) idle.SampleAnimation(model.gameObject, 0f);
                c.stride = stride > .05f && stride < 3f ? stride : c.pace;
                // An amble with the clip played a little quick; a dog after the wanderer hurries to nearly twice that.
                if (c.stride != c.pace) c.pace = c.stride * (dog ? 1.7f : 1.6f);
                UnityEditor.EditorUtility.SetDirty(c); UnityEditor.EditorUtility.SetDirty(model);
                notes.Add(c.name + "'s head " + was.ToString("0.00") + " → " + now.ToString("0.00") + " m up (" + CreatureHeight(c).ToString("0.00") + " m tall to its tail's tip), its walk " + stride.ToString("0.00") + " m/s");
            }
            return "Animals (beside a " + tall.ToString("0.00") + " m wanderer): " + string.Join("; ", notes);
        }
        /// <summary>Which way the animal's front is, flat, from its frame: from its back legs' IK targets to its front legs'.</summary>
        static Vector3 CreatureFront(AmbientCreature c)
        {
            Vector3 front = Vector3.zero, back = Vector3.zero; int fronts = 0, backs = 0;
            foreach (Transform t in c.GetComponentsInChildren<Transform>(true))
            {
                if (t.name.StartsWith("IKFront")) { front += c.transform.InverseTransformPoint(t.position); fronts++; }
                else if (t.name.StartsWith("IKBack")) { back += c.transform.InverseTransformPoint(t.position); backs++; }
            }
            if (fronts == 0 || backs == 0) return Vector3.zero;
            Vector3 way = front / fronts - back / backs; way.y = 0f;
            return way.sqrMagnitude > 1e-4f ? way.normalized : Vector3.zero;
        }
        /// <summary>How high its head is as posed now: the highest of its bones in its front half.</summary>
        static float HeadHeight(AmbientCreature c)
        {
            Vector3 front = CreatureFront(c);
            var bones = new List<Vector3>();
            foreach (Transform t in c.animator.GetComponentsInChildren<Transform>(true)) if (t != c.animator.transform && !t.GetComponent<Renderer>()) bones.Add(c.transform.InverseTransformPoint(t.position));
            if (bones.Count == 0 || front.sqrMagnitude < .5f) return CreatureHeight(c);
            Vector3 middle = Vector3.zero; float low = float.MaxValue;
            foreach (Vector3 b in bones) { middle += b; low = Mathf.Min(low, b.y); }
            middle /= bones.Count;
            float head = float.MinValue;
            foreach (Vector3 b in bones) if (Vector3.Dot(new Vector3(b.x - middle.x, 0f, b.z - middle.z), front) > 0f) head = Mathf.Max(head, b.y);
            return head > low ? head - Mathf.Min(low, 0f) : CreatureHeight(c);
        }
        /// <summary>How tall it stands as posed now (its renderers' bounds, which follow its scale).</summary>
        static float CreatureHeight(AmbientCreature c) => StandingHeight(c, false);
        static float StandingHeight(Component c, bool shownSkinOnly)
        {
            float low = float.MaxValue, high = float.MinValue;
            foreach (Renderer r in c.GetComponentsInChildren<Renderer>(!shownSkinOnly))
            {
                if (shownSkinOnly && (!r.enabled || !(r is SkinnedMeshRenderer))) continue;
                low = Mathf.Min(low, r.bounds.min.y); high = Mathf.Max(high, r.bounds.max.y);
            }
            return high > low ? high - low : 0f;
        }
        /// <summary>How fast a walk clip carries its animal, played at its own speed: the feet (the lowest bones at the end of
        /// a chain) slide back under the body as fast as the body goes while they are planted, so the median of that backward
        /// speed over the frames each foot is at its lowest.</summary>
        static float WalkSpeed(AmbientCreature c, AnimationClip walk)
        {
            if (!walk) return 0f;
            GameObject model = c.animator.gameObject;
            var ends = new List<Transform>();
            foreach (Transform b in model.GetComponentsInChildren<Transform>(true)) if (b.childCount == 0 && !b.GetComponent<Renderer>()) ends.Add(b);
            walk.SampleAnimation(model, 0f);
            float lowest = float.MaxValue;
            foreach (Transform b in ends) lowest = Mathf.Min(lowest, c.transform.InverseTransformPoint(b.position).y);
            float height = CreatureHeight(c);
            ends.RemoveAll(b => c.transform.InverseTransformPoint(b.position).y > lowest + height * .2f);
            if (ends.Count == 0) return 0f;
            const int Steps = 96;
            float dt = walk.length / Steps;
            var path = new Vector3[ends.Count, Steps + 1];
            for (int i = 0; i <= Steps; i++)
            {
                walk.SampleAnimation(model, i * dt);
                for (int f = 0; f < ends.Count; f++) path[f, i] = c.transform.InverseTransformPoint(ends[f].position);
            }
            var speeds = new List<float>();
            for (int f = 0; f < ends.Count; f++)
            {
                var ys = new List<float>();
                for (int i = 0; i <= Steps; i++) ys.Add(path[f, i].y);
                ys.Sort();
                float planted = ys[Steps * 2 / 5];
                for (int i = 0; i < Steps; i++)
                    if (path[f, i].y <= planted && path[f, i + 1].y <= planted) speeds.Add(-(path[f, i + 1].z - path[f, i].z) / dt);
            }
            if (speeds.Count == 0) return 0f;
            speeds.Sort();
            return speeds[speeds.Count / 2];
        }

        /// <summary>The name a house's door and yard go by in the folk's days: "door:west", "door:inn"...</summary>
        static string ValeFolkKey(ValeHouse h) =>
            h.id == "West house" ? "west" : h.id == "East house" ? "east" : h.id == "Watermill" ? "mill" : h.id.ToLowerInvariant().Replace(' ', '_');

        /// <summary>Who lives in the vale and their days (the town's people: their names, work and words are already in every
        /// language). Each day's last part carries on over midnight until its first.</summary>
        static List<Folk> ValeFolkCast(System.Func<string, int> P)
        {
            return new List<Folk>
            {
                new Folk { id = "lina", job = "fruitseller", home = "east", tunic = "C9573E", trim = "F0D9A8", hair = "8E3F24",
                    day = new[]{ S(6.9f, P("yard:east"), A.Stand), S(7.5f, P("stall fruit"), A.Tend), S(12f, P("bench gr1b"), A.SitBench, .7f, P("door:east"), A.Inside),
                        S(13f, P("stall fruit"), A.Tend), S(17.2f, P("ring 1"), A.Chat, .8f, P("bench gr1b"), A.SitBench), S(19.6f, P("door:east"), A.Inside) } },
                // The three who keep the gardens (VillageBuilder.ValeGardens.cs): the day's bed picked into a basket first thing,
                // taken to a stall and laid out on its counter, sown again once it is sold; hoeing between the young plants after.
                new Folk { id = "otto", job = "farmer", home = "east", tunic = "6E8B3D", trim = "C9A15A", hair = "5A3A26", hold = "1H_Axe", holdFrom = "Barbarian",
                    day = new[]{ S(5.9f, P("yard:east"), A.Stand), S(6.2f, P("field a"), A.Garden), S(8f, P("booth grocer"), A.Sell), S(9.6f, P("field a"), A.Garden),
                        S(11.9f, P("door:east"), A.Inside), S(13f, P("booth grocer"), A.Tend), S(15.5f, P("field b"), A.Garden), S(17.6f, P("ring 2"), A.Chat, .7f, P("bench gr3b"), A.SitBench),
                        S(20f, P("door:east"), A.Inside) } },
                new Folk { id = "fern", job = "gardener", home = "west", tunic = "4E883A", trim = "EFE0BF", hair = "E3BE6E",
                    // Off to the garden at first light (the walk from the west house is the longest of the three).
                    day = new[]{ S(5.6f, P("garden a"), A.Garden), S(8.3f, P("deliver fruit"), A.Sell), S(9.4f, P("garden a"), A.Garden),
                        S(11.4f, P("greenhouse"), A.Tend), S(12.2f, P("bench homea"), A.SitBench, .6f, P("door:west"), A.Inside),
                        S(13.4f, P("garden b"), A.Garden), S(15.8f, P("greenhouse"), A.Tend), S(17.4f, P("ring 3"), A.Chat), S(19.8f, P("door:west"), A.Inside) } },
                new Folk { id = "cedric", job = "carpenter", home = "mill", tunic = "9C7A52", trim = "4B3932", hair = "5A3A26", head = "Knight_Head", hold = "1H_Axe", holdFrom = "Barbarian",
                    day = new[]{ S(6.4f, P("yard:mill"), A.Stand), S(7.1f, P("woodpile"), A.Chop), S(9f, P("keep carpenter"), A.Tend), S(12f, P("door:carpentry"), A.Inside), S(13f, P("keep carpenter"), A.Tend),
                        S(16.7f, P("bench homea"), A.SitBench, .6f, P("ring 4"), A.Chat), S(19f, P("door:mill"), A.Inside) } },
                new Folk { id = "gus", job = "fisher", home = "mill", tunic = "3E5C7A", trim = "D9C9A0", hair = "2F2623",
                    day = new[]{ S(5.8f, P("pool"), A.Fish), S(11f, P("door:mill"), A.Inside), S(13.8f, P("booth tackle"), A.Tend, .7f, P("river"), A.Fish), S(17.6f, P("ring 5"), A.Chat, .6f, P("bench homeb"), A.SitBench),
                        S(20.4f, P("door:mill"), A.Inside) } },
                new Folk { id = "abel", job = "elder", home = "west", tunic = "5A3A26", trim = "C9A15A", hair = "D8D0C0", head = "Mage_Head", hold = "Spellbook", holdFrom = "Mage",
                    day = new[]{ S(7.8f, P("yard:west"), A.Stand), S(8.4f, P("bench homeb"), A.SitBench), S(10.2f, P("stroll 1"), A.Patrol), S(12f, P("door:west"), A.Inside),
                        S(14f, P("stroll 2"), A.Patrol), S(15.6f, P("bench gr3b"), A.SitBench, .7f, P("bench homeb"), A.SitBench), S(17.8f, P("ring 6"), A.Chat), S(19.3f, P("door:west"), A.Inside) },
                    rounds = new[]{ "stroll 1", "stroll 2", "stroll 3", "stroll 4" } },
                new Folk { id = "finn", job = "child", home = "east", child = true, tunic = "E2553A", trim = "EDE2C4", hair = "2F2623",
                    day = new[]{ S(7.8f, P("square play"), A.Play), S(12f, P("door:east"), A.Inside), S(13.2f, P("square play"), A.Play), S(16.4f, P("ring 3"), A.Chat, .5f, P("square play"), A.Play),
                        S(18.5f, P("door:east"), A.Inside) } },
                // ---- The green's quarter (2026-10-02): the town's people, their days in the vale's places.
                new Folk { id = "rosa", job = "innkeeper", home = "inn", tunic = "C4623F", trim = "EFE0BF", hair = "6B3A22", hold = "Mug", holdFrom = "Barbarian",
                    day = new[]{ S(6.3f, P("yard:inn"), A.Sweep), S(7f, P("door:inn"), A.Inside), S(11.5f, P("yard:inn"), A.Stand, .6f), S(12.3f, P("door:inn"), A.Inside),
                        S(16.8f, P("yard:inn"), A.Stand, .7f), S(17.6f, P("door:inn"), A.Inside) } },
                new Folk { id = "tomas", job = "cook", home = "inn", tunic = "EDE2C4", trim = "7D4038", hair = "2F2623", hold = "Knife", holdFrom = "Rogue",
                    day = new[]{ S(6.4f, P("door:inn"), A.Inside), S(10f, P("inn woodpile"), A.Chop, .7f), S(10.8f, P("door:inn"), A.Inside), S(15f, P("green ring 1"), A.Chat, .5f),
                        S(15.7f, P("door:inn"), A.Inside) } },
                new Folk { id = "greta", job = "baker", home = "bakery", tunic = "E8D8B0", trim = "C07B4F", hair = "E3BE6E",
                    day = new[]{ S(5.4f, P("door:bakery"), A.Inside), S(8f, P("bakery counter"), A.Tend), S(12f, P("door:bakery"), A.Inside), S(13f, P("bakery counter"), A.Tend),
                        S(16.6f, P("green ring 2"), A.Chat, .8f, P("door:bakery"), A.Inside), S(20.3f, P("door:bakery"), A.Inside) } },
                new Folk { id = "pip", job = "apprentice", home = "bakery", tunic = "D9A441", trim = "8A5A34", hair = "8E3F24",
                    // The morning's bread at the market, then errands to the inn.
                    day = new[]{ S(6.2f, P("door:bakery"), A.Inside), S(7.6f, P("stall bread"), A.Tend), S(11f, P("yard:inn"), A.Stand),
                        S(11.5f, P("door:bakery"), A.Inside), S(14f, P("yard:bakery"), A.Sweep), S(15f, P("door:bakery"), A.Inside), S(16.8f, P("green ring 5"), A.Chat), S(19.2f, P("door:bakery"), A.Inside) } },
                new Folk { id = "bram", job = "smith", home = "smithy", tunic = "4B3932", trim = "6E4A2C", hair = "1E1A18", skin = "C98A62", head = "Barbarian_Head", hold = "1H_Axe", holdFrom = "Barbarian",
                    day = new[]{ S(6.6f, P("yard:smithy"), A.Stand), S(7.3f, P("anvil"), A.Hammer), S(10f, P("forge"), A.Tend), S(10.6f, P("anvil"), A.Hammer),
                        S(12f, P("door:inn"), A.Inside, .5f, P("door:smithy"), A.Inside), S(13f, P("anvil"), A.Hammer), S(15.5f, P("forge"), A.Tend), S(16f, P("anvil"), A.Hammer),
                        S(17.6f, P("green ring 3"), A.Chat, .75f, P("bench gr1a"), A.SitBench), S(19.3f, P("door:inn"), A.Inside, .5f, P("door:smithy"), A.Inside), S(21.4f, P("door:smithy"), A.Inside) } },
                new Folk { id = "ivy", job = "storekeeper", home = "store", tunic = "5E7F6A", trim = "E8D4A8", hair = "3A2A20",
                    day = new[]{ S(6.8f, P("yard:store"), A.Sweep), S(7.5f, P("store counter"), A.Tend), S(12f, P("door:store"), A.Inside), S(13f, P("store counter"), A.Tend),
                        S(17.5f, P("bench gr2a"), A.SitBench, .6f, P("green ring 4"), A.Chat), S(19.4f, P("door:store"), A.Inside) } },
                new Folk { id = "dora", job = "florist", home = "flower_cottage", tunic = "F58FAE", trim = "FFFBEE", hair = "C98A62",
                    // Her flowers at the market of a morning, her beds before dinner, her cart on the green after.
                    day = new[]{ S(7.3f, P("stall flowers"), A.Tend), S(10.4f, P("flower bed a"), A.Dig), S(11.2f, P("flower bed b"), A.Dig), S(12f, P("door:flower_cottage"), A.Inside),
                        S(13f, P("flower stall"), A.Tend), S(16.3f, P("green ring 6"), A.Chat), S(19f, P("door:flower_cottage"), A.Inside) } },
                new Folk { id = "sam", job = "child", home = "lane_house", child = true, tunic = "93B4F2", trim = "F2E8CF", hair = "E3BE6E",
                    day = new[]{ S(7.5f, P("yard:lane_house"), A.Stand), S(8.5f, P("green play"), A.Play), S(12f, P("door:lane_house"), A.Inside),
                        S(13.1f, P("green play"), A.Play, .5f, P("square play"), A.Play), S(16f, P("square play"), A.Play), S(18.5f, P("door:lane_house"), A.Inside) } },
                new Folk { id = "tilly", job = "child", home = "lane_house", child = true, tunic = "FFD95C", trim = "C8563E", hair = "8E3F24",
                    day = new[]{ S(7.8f, P("yard:lane_house"), A.Stand), S(8.6f, P("green play"), A.Play), S(12.1f, P("door:lane_house"), A.Inside), S(13.3f, P("square play"), A.Play),
                        S(16.2f, P("green play"), A.Play, .5f, P("square play"), A.Play), S(18.3f, P("door:lane_house"), A.Inside) } },
                new Folk { id = "clara", job = "tailor", home = "lane_house", tunic = "B9A3D6", trim = "FFFBEE", hair = "8E3F24",
                    // The washing first, then her shop on the market street.
                    day = new[]{ S(6.8f, P("laundry"), A.Tend), S(8f, P("keep tailor"), A.Tend), S(12f, P("door:tailor_shop"), A.Inside), S(13f, P("keep tailor"), A.Tend),
                        S(16.6f, P("green ring 1"), A.Chat), S(18f, P("door:lane_house"), A.Inside) } },
                // The market street's own: the herbalist at the apothecary's booth, the travelling merchant at the general booth.
                new Folk { id = "juniper", job = "herbalist", home = "apothecary", tunic = "4E883A", trim = "B9A3D6", hair = "E8E0D0", head = "Rogue_Head_Hooded", hold = "Spellbook_open", holdFrom = "Mage",
                    day = new[]{ S(7.2f, P("keep apothecary"), A.Tend), S(12f, P("door:apothecary"), A.Inside), S(13f, P("keep apothecary"), A.Tend),
                        S(17.3f, P("green ring 4"), A.Chat, .6f, P("bench gr2b"), A.SitBench), S(19.4f, P("door:apothecary"), A.Inside) } },
                new Folk { id = "hugo", job = "merchant", home = "inn", tunic = "6F8FA6", trim = "C8563E", hair = "1E1A18",
                    day = new[]{ S(7.6f, P("booth general"), A.Tend), S(12f, P("door:inn"), A.Inside), S(13f, P("booth general"), A.Tend), S(17.8f, P("yard:inn"), A.Stand),
                        S(18.4f, P("door:inn"), A.Inside) } },
                // The bowyer at his cabin by the woods: his stall, and the range of a morning and an afternoon.
                new Folk { id = "hale", job = "bowyer", home = "bowyer_cabin", tunic = "5B6B3A", trim = "A0703F", hair = "6B3A22", head = "Rogue_Head_Hooded", hold = "1H_Crossbow", holdFrom = "Rogue",
                    day = new[]{ S(6.5f, P("yard:bowyer_cabin"), A.Stand), S(7.2f, P("keep bowyer"), A.Tend), S(10f, P("range"), A.Tend), S(10.8f, P("keep bowyer"), A.Tend),
                        S(12f, P("door:inn"), A.Inside), S(13f, P("keep bowyer"), A.Tend), S(16f, P("range"), A.Tend), S(17.4f, P("green ring 5"), A.Chat, .7f, P("bench gr3a"), A.SitBench),
                        S(19.5f, P("door:bowyer_cabin"), A.Inside) } },
                // The seed seller at the market's seed stall (the wanderer's seeds are bought there), who grows herbs and salads in
                // the far bank's beds: picked at dawn, laid out on his stall, the beds sown again after dinner. He lives in the west
                // house, a step from the footbridge (2026-10-08; he lived in the lane house, across the whole village from his beds).
                new Folk { id = "wren", job = "farmer", home = "west", tunic = "A0703F", trim = "5E7F6A", hair = "E3BE6E", head = "Rogue_Head_Hooded",
                    day = new[]{ S(5.8f, P("yard:west"), A.Stand), S(6.1f, P("beds a"), A.Garden), S(7.6f, P("stall"), A.Sell), S(12f, P("bench homeb"), A.SitBench, .6f, P("door:west"), A.Inside),
                        S(12.8f, P("beds a"), A.Garden), S(14.2f, P("stall"), A.Tend), S(17.2f, P("ring 4"), A.Chat, .6f, P("green ring 2"), A.Chat), S(19.6f, P("door:west"), A.Inside) } },
                // The night watch: round the green, the inn, the square, the stone bridge, the market and the shop with his lantern.
                new Folk { id = "quill", job = "watchman", home = "lane_house", tunic = "34383D", trim = "8A8F96", hair = "5A3A26", hat = "Knight_Helmet", lantern = true,
                    rounds = new[]{ "green ring 1", "yard:inn", "ring 2", "stroll 1", "stroll 3", "yard:store" },
                    day = new[]{ S(0f, P("green ring 1"), A.Patrol), S(6f, P("door:lane_house"), A.Inside), S(14.5f, P("yard:lane_house"), A.Stand), S(15.2f, P("door:inn"), A.Inside),
                        S(17.5f, P("bench gr3a"), A.SitBench), S(19.8f, P("green ring 1"), A.Patrol) } },
            };
        }
    }
}
