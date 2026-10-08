using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using A = CozyQuest.TownActivity;

namespace CozyQuest.Editor
{
    // ---- The hamlets' people (VillageBuilder.WideLandsHamlets.cs): each hamlet a TownLife of its own (not the vale's) over its
    // own ground — a half-metre grid of the wide lands' heights, water and anything solid, the jetty's deck — with its places
    // (doors, yards, the ring round the well, the benches' seats, where each works), and four people living their days on
    // it, walking between them with A* (TownLife.GridRoute) and never through anything or into the water.
    public static partial class VillageBuilder
    {
        static string BuildHamletFolk(Transform node, WideLandsPlaces.Hamlet spot, string name, List<ValeHouse> homes, List<(Vector2 door, Vector2 yard, float outward)> doors,
            List<(Vector3 at, float yaw)> benches, Dictionary<string, (Vector2 at, float yaw)> work, VillagePlayer player, out int made)
        {
            Transform group = Node("Hamlet life", Vector3.zero, node); group.position = Vector3.zero;
            var life = group.gameObject.AddComponent<TownLife>();
            life.primary = false; life.player = player;
            string ground = BakeHamletWalk(life, spot);
            var spots = new List<TownSpot>();
            var moved = new List<string>();
            // On open ground there (the nearest free cell within a few steps that is reached from the well), facing its way.
            Vector3 well = new Vector3(spot.x, WideLands.Height(spot.x, spot.z), spot.z) + new Vector3(ValeRight.x, 0f, ValeRight.z) * 2.6f;
            Vector3 OnFoot(Vector2 p, string what)
            {
                Vector3 at = Ground(p);
                if (life.Walkable(at) && life.Cell(at) > 0 && Solidity.Room(at + Vector3.up * .05f, .28f, 1.5f) && life.Reachable(well, at)) return at;
                for (float r = .5f; r <= 3f; r += .5f)
                    for (int k = 0; k < 16; k++)
                    {
                        Vector2 q = p + new Vector2(Mathf.Cos(k * Mathf.PI / 8f), Mathf.Sin(k * Mathf.PI / 8f)) * r;
                        Vector3 g = Ground(q);
                        if (life.Cell(g) > 0 && Solidity.Room(g + Vector3.up * .05f, .28f, 1.5f) && life.Reachable(well, g)) { moved.Add(what); return g; }
                    }
                moved.Add(what + " (no free ground)");
                return at;
            }
            Vector3 Ground(Vector2 p)
            {
                foreach (var d in hamletDecks)
                {
                    Vector2 rel = p - d.start;
                    float along = Vector2.Dot(rel, d.dir), side = Mathf.Abs(Vector2.Dot(rel, new Vector2(d.dir.y, -d.dir.x)));
                    if (along >= 0f && along <= d.length && side <= d.width * .5f) return new Vector3(p.x, d.y, p.y);
                }
                return new Vector3(p.x, WideLands.Height(p.x, p.y), p.y);
            }
            void Spot(string what, Vector2 at, float yaw, float roam = 0f) => spots.Add(new TownSpot { name = what, at = OnFoot(at, what), yaw = yaw, node = -1, roam = roam });
            float Facing(Vector2 way) => Mathf.Atan2(way.x, way.y) * Mathf.Rad2Deg;
            Vector2 c = new Vector2(spot.x, spot.z);
            for (int i = 0; i < doors.Count; i++)
            {
                spots.Add(new TownSpot { name = "door:h" + i, at = Ground(doors[i].door), yaw = doors[i].outward, node = -1 });
                Spot("yard:h" + i, doors[i].yard, doors[i].outward);
            }
            for (int k = 0; k < 6; k++)
            {
                float a = (k * 60f + 15f) * Mathf.Deg2Rad;
                Vector2 at = c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 2.7f;
                Spot("ring " + (k + 1), at, Facing(c - at));
            }
            for (int b = 0; b < benches.Count; b++)
            {
                var (at, _) = benches[b];
                Vector2 middle = new Vector2(at.x, at.z), toward = (c - middle).normalized, along = new Vector2(toward.y, -toward.x);
                float yaw = Facing(toward);
                spots.Add(new TownSpot { name = "bench " + (char)('a' + b) + "1", at = new Vector3(middle.x + along.x * .55f, at.y, middle.y + along.y * .55f), yaw = yaw, node = -1 });
                spots.Add(new TownSpot { name = "bench " + (char)('a' + b) + "2", at = new Vector3(middle.x - along.x * .55f, at.y, middle.y - along.y * .55f), yaw = yaw, node = -1 });
            }
            Spot("play", c + new Vector2(-ValeUp.x, -ValeUp.z) * 5f, 0f, 2.4f);
            foreach (var pair in work) Spot(pair.Key, pair.Value.at, pair.Value.yaw);
            // The watch's rounds (the steppe's): the well, the stall, the far lane.
            if (spot.kind == "steppe")
            {
                Spot("watch a", c + new Vector2(ValeRight.x, ValeRight.z) * 4f, 90f);
                Spot("watch b", c - new Vector2(ValeRight.x, ValeRight.z) * 8f, 270f);
                Spot("watch c", c + new Vector2(ValeUp.x, ValeUp.z) * 9f, 0f);
            }
            life.nodes = new Vector3[0]; life.links = new int[0];
            life.spots = spots.ToArray();
            EditorUtility.SetDirty(life);
            made = BuildTownsfolk(life, group, HamletCast(spot.kind));
            // Every place walked to from every other, as they will walk it.
            var cut = new List<string>(); float longest = 0f;
            var path = new List<Vector3>();
            for (int i = 0; i < spots.Count; i++)
                for (int j = 0; j < spots.Count; j++)
                {
                    if (i == j) continue;
                    float length = life.Route(spots[j].at, i, path);
                    if (length < 0f) { if (cut.Count < 12) cut.Add(spots[j].name + " to " + spots[i].name); else if (cut.Count == 12) cut.Add("…"); continue; }
                    longest = Mathf.Max(longest, length);
                }
            return made + " people, " + spots.Count + " places; " + ground + "; "
                + (cut.Count == 0 ? "every place walked to from every other (longest " + longest.ToString("0") + " m)" : "NO WAY: " + string.Join(", ", cut))
                + (moved.Count > 0 ? "; moved onto open ground: " + string.Join(", ", moved) : "");
        }

        /// <summary>A hamlet's ground as its people know it: a half-metre grid round it, each cell no one's (water, a cliff,
        /// anything solid from a kerb's height to the head with a body's room round it) or the height stood on there (the
        /// ground, the jetty's deck).</summary>
        static string BakeHamletWalk(TownLife life, WideLandsPlaces.Hamlet spot)
        {
            // (Room for the fishers' jetty out over the water.)
            float reachOut = spot.kind == "lake" ? 22f : 0f;
            float half = spot.r + 10f + reachOut;
            var area = new Rect(spot.x - half, spot.z - half, half * 2f, half * 2f);
            float low = float.MaxValue;
            for (float x = area.xMin; x <= area.xMax; x += 2f) for (float z = area.yMin; z <= area.yMax; z += 2f) low = Mathf.Min(low, WideLands.Height(x, z));
            life.walkCell = .5f; life.walkBase = Mathf.Floor(low) - 1f; life.walkStep = .06f; life.walkCorner = area.min;
            life.walkWidth = Mathf.CeilToInt(area.width / life.walkCell); life.walkDepth = Mathf.CeilToInt(area.height / life.walkCell);
            float within = spot.r + 6f + reachOut;
            life.walkWithin = new Rect(spot.x - within, spot.z - within, within * 2f, within * 2f);
            var walk = new byte[life.walkWidth * life.walkDepth];
            int wet = 0, solid = 0, steep = 0, decks = 0;
            for (int z = 0; z < life.walkDepth; z++)
                for (int x = 0; x < life.walkWidth; x++)
                {
                    Vector2 p = area.min + new Vector2(x + .5f, z + .5f) * life.walkCell;
                    float h = WideLands.Height(p.x, p.y);
                    bool deck = false;
                    foreach (var d in hamletDecks)
                    {
                        Vector2 rel = p - d.start;
                        float along = Vector2.Dot(rel, d.dir), side = Mathf.Abs(Vector2.Dot(rel, new Vector2(d.dir.y, -d.dir.x)));
                        if (along >= -.2f && along <= d.length && side <= d.width * .5f - .15f) { h = d.y; deck = true; decks++; }
                    }
                    if (!deck && WideLands.Water(p.x, p.y, out float level) && level > h + .05f) { wet++; continue; }
                    if (!deck && WideLands.Slope(p.x, p.y) > .9f) { steep++; continue; }
                    if (!Solidity.Room(new Vector3(p.x, h, p.y), .25f, 1.5f)) { solid++; continue; }
                    walk[z * life.walkWidth + x] = (byte)Mathf.Clamp(1 + Mathf.RoundToInt((h - life.walkBase) / life.walkStep), 1, 255);
                }
            life.walk = walk;
            return "ground " + life.walkWidth + " x " + life.walkDepth + " cells (" + wet + " water, " + steep + " too steep, " + solid + " solid, " + decks + " on the jetty)";
        }

        /// <summary>Who lives in each kind of hamlet, and their days (spots: door:h0…, yard:h0…, ring 1–6, bench a1/a2/b1/b2, play,
        /// counter, and the trade's own).</summary>
        static System.Func<System.Func<string, int>, List<Folk>> HamletCast(string kind) => P =>
        {
            int D(int h) => P("door:h" + h);
            int Y(int h) => P("yard:h" + h);
            switch (kind)
            {
                case "lake":
                    return new List<Folk>
                    {
                        new Folk { id = "marlow", job = "fisher", home = "h0", tunic = "3E5C7A", trim = "D9C9A0", hair = "4A3A2A",
                            day = new[]{ S(5.8f, P("jetty"), A.Fish), S(11f, D(0), A.Inside), S(13f, P("counter"), A.Tend, .75f, P("shore a"), A.Fish), S(17.2f, P("ring 1"), A.Chat, .7f, P("bench a1"), A.SitBench), S(20.2f, D(0), A.Inside) } },
                        new Folk { id = "brenna", job = "fisher", home = "h1", tunic = "5C7F8A", trim = "EDE2C4", hair = "8E3F24",
                            day = new[]{ S(6.2f, Y(1), A.Stand), S(6.8f, P("shore a"), A.Fish), S(10.5f, P("rack"), A.Tend), S(12f, D(1), A.Inside), S(13.5f, P("shore b"), A.Fish),
                                S(16.8f, P("rack"), A.Tend), S(17.8f, P("ring 2"), A.Chat), S(19.8f, D(1), A.Inside) } },
                        new Folk { id = "olive", job = "herbalist", home = "h2", tunic = "6E8B3D", trim = "F2E8CF", hair = "D8D0C0", head = "Mage_Head",
                            day = new[]{ S(7f, Y(2), A.Sweep), S(7.8f, P("garden"), A.Dig), S(11.8f, D(2), A.Inside), S(13.5f, P("garden"), A.Dig), S(16f, P("bench b1"), A.SitBench, .6f, P("ring 3"), A.Chat), S(19f, D(2), A.Inside) } },
                        new Folk { id = "tad", job = "child", home = "h1", child = true, tunic = "E2A13A", trim = "EDE2C4", hair = "2F2623",
                            day = new[]{ S(7.8f, P("play"), A.Play), S(12f, D(1), A.Inside), S(13.2f, P("play"), A.Play), S(16.5f, P("ring 4"), A.Chat, .5f, P("play"), A.Play), S(18.4f, D(1), A.Inside) } },
                    };
                case "farm":
                    return new List<Folk>
                    {
                        new Folk { id = "hollis", job = "farmer", home = "h0", tunic = "6E8B3D", trim = "C9A15A", hair = "5A3A26", hold = "1H_Axe", holdFrom = "Barbarian",
                            day = new[]{ S(6f, Y(0), A.Stand), S(6.5f, P("field a"), A.Dig), S(9.5f, P("field b"), A.Dig), S(12f, D(0), A.Inside), S(13f, P("field a far"), A.Dig), S(16f, P("crates"), A.Tend),
                                S(17.5f, P("ring 1"), A.Chat, .7f, P("bench a1"), A.SitBench), S(19.8f, D(0), A.Inside) } },
                        new Folk { id = "maeve", job = "farmer", home = "h1", tunic = "B5643A", trim = "EFE0BF", hair = "E3BE6E",
                            day = new[]{ S(6.4f, Y(1), A.Sweep), S(7f, P("field b far"), A.Dig), S(10f, P("crates"), A.Tend), S(12f, D(1), A.Inside), S(13.4f, P("field a"), A.Dig),
                                S(17f, P("ring 2"), A.Chat), S(19.5f, D(1), A.Inside) } },
                        new Folk { id = "mabel", job = "fruitseller", home = "h2", tunic = "C9573E", trim = "F0D9A8", hair = "6B3A22",
                            day = new[]{ S(7.2f, Y(2), A.Stand), S(7.8f, P("counter"), A.Tend), S(12f, D(2), A.Inside), S(13f, P("counter"), A.Tend), S(17.3f, P("bench b1"), A.SitBench, .7f, P("ring 3"), A.Chat), S(19.4f, D(2), A.Inside) } },
                        new Folk { id = "kit", job = "child", home = "h1", child = true, tunic = "93B4F2", trim = "F2E8CF", hair = "8E3F24",
                            day = new[]{ S(7.6f, P("play"), A.Play), S(12f, D(1), A.Inside), S(13.1f, P("play"), A.Play), S(16f, P("ring 4"), A.Chat, .5f, P("play"), A.Play), S(18.3f, D(1), A.Inside) } },
                    };
                case "mountain":
                    return new List<Folk>
                    {
                        new Folk { id = "dunstan", job = "miner", home = "h0", tunic = "5A524A", trim = "8A6444", hair = "2F2623", skin = "C98A62", head = "Barbarian_Head",
                            day = new[]{ S(6.2f, Y(0), A.Stand), S(6.8f, P("mine"), A.Hammer), S(11.8f, D(0), A.Inside), S(13f, P("mine"), A.Hammer), S(16.5f, P("ring 1"), A.Chat, .7f, P("bench a1"), A.SitBench), S(19.6f, D(0), A.Inside) } },
                        new Folk { id = "greer", job = "miner", home = "h1", tunic = "6F6B64", trim = "C9A15A", hair = "8E3F24",
                            day = new[]{ S(6.5f, P("mine b"), A.Dig), S(10f, P("cart"), A.Tend), S(12f, D(1), A.Inside), S(13.4f, P("mine b"), A.Dig), S(17f, P("ring 2"), A.Chat), S(19.8f, D(1), A.Inside) } },
                        new Folk { id = "orrin", job = "smith", home = "h2", tunic = "4B3932", trim = "6E4A2C", hair = "1E1A18", hold = "1H_Axe", holdFrom = "Barbarian",
                            day = new[]{ S(6.8f, P("anvil"), A.Hammer), S(9.5f, P("counter"), A.Tend), S(12f, D(2), A.Inside), S(13f, P("anvil"), A.Hammer), S(15.5f, P("counter"), A.Tend),
                                S(17.6f, P("ring 3"), A.Chat, .7f, P("bench b1"), A.SitBench), S(19.2f, D(2), A.Inside) } },
                        new Folk { id = "nell", job = "teacher", home = "h3", tunic = "8E4A3C", trim = "EDE2C4", hair = "2F2623", hold = "Spellbook", holdFrom = "Mage",
                            day = new[]{ S(8f, P("bench a2"), A.Read), S(11.6f, D(3), A.Inside), S(13.6f, P("bench b2"), A.Read), S(16.5f, P("ring 4"), A.Chat), S(19f, D(3), A.Inside) } },
                    };
                case "wood":
                    return new List<Folk>
                    {
                        new Folk { id = "rowan", job = "woodcutter", home = "h0", tunic = "7A5A32", trim = "C9A15A", hair = "5A3A26", hold = "1H_Axe", holdFrom = "Barbarian",
                            day = new[]{ S(6.3f, P("chop a"), A.Chop), S(9.5f, P("saw"), A.Tend), S(12f, D(0), A.Inside), S(13f, P("chop a"), A.Chop), S(17.2f, P("ring 1"), A.Chat, .7f, P("bench a1"), A.SitBench), S(19.5f, D(0), A.Inside) } },
                        new Folk { id = "birk", job = "woodcutter", home = "h1", tunic = "4E6B3A", trim = "8A6444", hair = "D9A441", hold = "1H_Axe", holdFrom = "Barbarian",
                            day = new[]{ S(6.6f, P("chop b"), A.Chop), S(11.8f, D(1), A.Inside), S(13.2f, P("chop b"), A.Chop), S(16f, P("saw"), A.Tend), S(17.5f, P("ring 2"), A.Chat), S(20f, D(1), A.Inside) } },
                        new Folk { id = "ida", job = "carpenter", home = "h2", tunic = "9C7A52", trim = "4B3932", hair = "6B3A22",
                            day = new[]{ S(7.4f, Y(2), A.Sweep), S(8f, P("counter"), A.Tend), S(12f, D(2), A.Inside), S(13f, P("counter"), A.Tend), S(17.4f, P("bench b1"), A.SitBench, .6f, P("ring 3"), A.Chat), S(19.3f, D(2), A.Inside) } },
                        new Folk { id = "wynn", job = "child", home = "h1", child = true, tunic = "E2553A", trim = "EDE2C4", hair = "E3BE6E",
                            day = new[]{ S(7.7f, P("play"), A.Play), S(12f, D(1), A.Inside), S(13.3f, P("play"), A.Play), S(16.2f, P("ring 4"), A.Chat, .5f, P("play"), A.Play), S(18.5f, D(1), A.Inside) } },
                    };
                default:
                    return new List<Folk>
                    {
                        new Folk { id = "sabine", job = "merchant", home = "h0", tunic = "7A3E5C", trim = "D9AC45", hair = "2F2623",
                            day = new[]{ S(7f, Y(0), A.Sweep), S(7.6f, P("counter"), A.Tend), S(12f, D(0), A.Inside), S(13f, P("counter"), A.Tend), S(17.5f, P("ring 1"), A.Chat), S(19.6f, D(0), A.Inside) } },
                        new Folk { id = "hester", job = "fruitseller", home = "h1", tunic = "C4623F", trim = "EFE0BF", hair = "E3BE6E",
                            day = new[]{ S(7.3f, P("counter b"), A.Tend), S(12f, D(1), A.Inside), S(13.2f, P("counter b"), A.Tend), S(15.5f, P("cart"), A.Tend), S(17.2f, P("bench a1"), A.SitBench, .7f, P("ring 2"), A.Chat), S(19.4f, D(1), A.Inside) } },
                        new Folk { id = "ash", job = "watchman", home = "h2", tunic = "3E4C5C", trim = "9A968C", hair = "5A3A26", lantern = true,
                            day = new[]{ S(5.6f, D(2), A.Inside), S(13f, P("cart"), A.Tend), S(15f, D(2), A.Inside), S(18.8f, P("watch a"), A.Patrol) },
                            rounds = new[]{ "watch a", "watch b", "watch c", "ring 5" } },
                        new Folk { id = "jory", job = "child", home = "h3", child = true, tunic = "D9A441", trim = "8A5A34", hair = "2F2623",
                            day = new[]{ S(7.8f, P("play"), A.Play), S(12f, D(3), A.Inside), S(13.2f, P("play"), A.Play), S(16.4f, P("ring 3"), A.Chat, .5f, P("play"), A.Play), S(18.4f, D(3), A.Inside) } },
                    };
            }
        };
    }
}
