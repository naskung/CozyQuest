using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace CozyQuest.Editor
{
    // The town lived in (2026-09-28; Manas: the buildings and the town looked stiff and lifeless). Round each house a
    // garden: a fence or hedge along the front with a gap for the path, beds under the windows or a bench against the wall,
    // pots by the door, a shrub or a rain barrel at the corners, a woodpile at the side, and out back a washing line, a tree
    // and a beehive, planter or coop; a path of stepping stones from each door to the street; ivy up a side wall of some;
    // and tall grass and wildflowers along the foot of every wall and in drifts over the lawns. Everything is chosen from
    // each house's own name, so a rebuild lays the same town.
    public static partial class VillageBuilder
    {
        static readonly string[] TownHomes = { "cottage", "brick", "stone", "log", "timber", "plank" };
        static uint LotHash(string id) { uint h = 2166136261; foreach (char c in id) { h ^= c; h *= 16777619; } return h; }

        // The square and the streets as boxes (as the hammer and the grass keep off them).
        static List<Bounds> TownPaved()
        {
            var town = new List<Bounds>{ new Bounds(new Vector3(TownSquare.center.x, .5f, TownSquare.center.y), new Vector3(TownSquare.width, 2f, TownSquare.height)) };
            foreach (var street in TownStreets)
            {
                List<Vector2> line = Smooth(street.spine, .3f);
                for (int i = 0; i < line.Count - 1; i += 6)
                {
                    Vector2 a = line[i], b = line[Mathf.Min(i + 6, line.Count - 1)];
                    var box = new Bounds(new Vector3(a.x, .5f, a.y), Vector3.zero);
                    box.Encapsulate(new Vector3(b.x, .5f, b.y));
                    box.Expand(new Vector3(street.half * 2f, 2f, street.half * 2f));
                    town.Add(box);
                }
            }
            return town;
        }
        static bool OnPaving(List<Bounds> paved, Vector3 at, float margin)
        {
            foreach (Bounds b in paved)
                if (at.x > b.min.x - margin && at.x < b.max.x + margin && at.z > b.min.z - margin && at.z < b.max.z + margin) return true;
            return false;
        }
        // Whether a point is on a building (its footprint grown by the margin), other than the one named.
        static bool OnBuilding(Vector3 at, float margin, string except = null)
        {
            foreach (TownLot lot in TownLots)
            {
                if (lot.id == except) continue;
                Vector3 local = Quaternion.Inverse(Yaw(lot.yaw)) * (at - new Vector3(lot.at.x, 0f, lot.at.y));
                if (Mathf.Abs(local.x) < lot.w * .5f + margin && Mathf.Abs(local.z) < lot.d * .5f + margin) return true;
            }
            return false;
        }
        static bool InField(Vector3 at, float margin)
        {
            foreach (Rect r in TownFields) if (at.x > r.xMin - margin && at.x < r.xMax + margin && at.z > r.yMin - margin && at.z < r.yMax + margin) return true;
            return false;
        }

        // Ivy up a side wall: two houses in five of stone, brick or plaster, on one side, one or two columns clear of the
        // side's window, up the ground floor.
        static string IvyOf(string wall) => wall.StartsWith("cut_stone") ? "cut_stone_ivy_wall" : wall.StartsWith("stone") ? "stone_ivy_wall"
            : wall.StartsWith("brick") ? "brick_ivy_wall" : wall.StartsWith("plaster") ? "plaster_ivy_wall" : null;
        static bool IvyAt(TownLot lot, int x, int y, int z, out int turn)
        {
            uint h = LotHash(lot.id);
            turn = x == 0 ? 3 : 1;
            if (h % 5 >= 2 || y > 1 || z == 0 || z == lot.d - 1 || z == lot.d / 2) return false;
            if (x != ((h >> 3) % 2 == 0 ? 0 : lot.w - 1)) return false;
            return z == 1 ? (h >> 6) % 3 != 0 : (h >> 6) % 3 != 1;
        }

        /// <summary>Each garden's path, from the place at its door out to the street (laid by TownGardens), for the town's
        /// path graph: the townsfolk come and go through the gap in the fence.</summary>
        static readonly List<Vector2[]> TownDoorPaths = new List<Vector2[]>();

        static void TownGardens(TownProps p, Transform town, List<Bounds> paved)
        {
            TownDoorPaths.Clear();
            var paths = Crafted(6120, false);
            var pathRng = new System.Random(6120);
            foreach (TownLot lot in TownLots)
            {
                if (Array.IndexOf(TownHomes, lot.style) < 0) continue;
                uint h = LotHash(lot.id);
                var rng = new System.Random((int)(h & 0x7fffffff));
                bool Chance(double odds) => rng.NextDouble() < odds;
                float half = lot.w * .5f, front = -lot.d * .5f, back = lot.d * .5f, dx = lot.w / 2 - (lot.w - 1) * .5f;
                float outward = lot.yaw + 180f, inward = lot.yaw;
                Vector3 L(float x, float z) => OnLot(lot, new Vector3(x, 0f, z));
                bool Free(Vector3 at, float margin) => !OnPaving(paved, at, margin) && !OnBuilding(at, margin, lot.id) && !InField(at, margin)
                    && ChunkLayout.InTown(at, -1f);

                // The front garden's depth: as far out as the street allows.
                float depth = 0f;
                foreach (float d in new[]{ 2.6f, 2.3f, 2f, 1.7f })
                {
                    bool clear = true;
                    for (float x = -half - .5f; x <= half + .5f && clear; x += .5f) clear = Free(L(x, front - d), .3f);
                    if (clear) { depth = d; break; }
                }
                // Its fence or hedge, with a gap at the path, and short runs back to the house's front corners.
                string fence = lot.style switch { "brick" => "low_hedge", "stone" => "wattle_fence", "log" => "log_fence", "plank" => "fence", _ => "picket_fence" };
                if (depth > 0f)
                {
                    for (int i = -1; i <= lot.w; i++)
                    {
                        float x = -half + .5f + i;
                        if (Mathf.Abs(x - dx) < .9f) continue;
                        p.Block("Gardens", fence, L(x, front - depth), inward);
                    }
                    if (depth >= 1.6f)
                        foreach (float side in new[]{ -1f, 1f })
                            for (float z = front - depth + 1f; z < front - .2f; z += 1f)
                                if (Free(L(side * (half + 1f), z), .1f)) p.Block("Gardens", fence, L(side * (half + 1f), z), inward + 90f);
                }
                // Either side of the door: a bed under the window, a bench against the wall, or pots by the step.
                bool bedLeft = false, bedRight = false;
                foreach (float side in new[]{ -1f, 1f })
                {
                    float x = side < 0f ? -half + 1.5f : half - 1.5f;
                    if (Mathf.Abs(x - dx) < .9f) continue;
                    double roll = rng.NextDouble();
                    if (roll < .55 && depth >= 1.4f)
                    {
                        p.Block("Gardens", "flower_bed", L(x, front - .75f), outward, "none");
                        if (side < 0f) bedLeft = true; else bedRight = true;
                    }
                    else if (roll < .78 && lot.w >= 5 && depth >= 1.4f) p.Furnishing("Gardens", "long_bench", L(x + side * .3f, front - .45f), outward);
                }
                if (!bedLeft) p.Furnishing("Gardens", "flower_pot", L(dx - .72f, front - .3f), outward, false);
                if (!bedRight) p.Furnishing("Gardens", "flower_pot", L(dx + .72f, front - .3f), outward, false);
                // The corners: a shrub or a rain barrel in front, a shrub behind now and then.
                string shrub = lot.style == "brick" || lot.style == "stone" ? "topiary" : "bush";
                foreach (float side in new[]{ -1f, 1f })
                {
                    if (Chance(.35)) p.Furnishing("Gardens", "rain_barrel", L(side * (half + .38f), front + .55f), inward + side * 90f);
                    else if (Chance(.75)) p.Block("Gardens", shrub, L(side * (half + .5f), front + .3f), rng.Next(4) * 90f, "none");
                    if (Chance(.45) && Free(L(side * (half + .5f), back - .3f), .2f)) p.Block("Gardens", "bush", L(side * (half + .5f), back - .3f), rng.Next(4) * 90f, "none");
                }
                // A woodpile against the side without ivy.
                if ((lot.style == "log" || lot.style == "stone" || lot.style == "plank" || Chance(.3)) && Chance(.6))
                {
                    float side = (h >> 3) % 2 == 0 ? 1f : -1f;
                    Vector3 at = L(side * (half + .55f), .4f);
                    if (Free(at, .2f)) p.Furnishing("Gardens", "woodpile", at, inward + side * 90f);
                }
                // Out back: a washing line, a tree, and a beehive, planter, trellis or coop, where there is room.
                if (Chance(.5) && Free(L(0f, back + 2.1f), 1.2f)) p.Furnishing("Gardens", "clothesline", L((float)(rng.NextDouble() - .5), back + 2.1f), inward);
                if (Chance(.6))
                {
                    float x = (Chance(.5) ? -1f : 1f) * (half - .6f);
                    Vector3 at = L(x, back + 3.1f);
                    if (Free(at, 1.1f)) p.Block("Gardens", Chance(.3) ? "birch_tree" : "young_tree", at, rng.Next(360), "trunk");
                }
                if (Chance(.55))
                {
                    string[] choice = { "raised_planter", "beehive", "garden_trellis", "compost_bin", "animal_coop" };
                    Vector3 at = L((Chance(.5) ? -1f : 1f) * (half - 1.3f), back + 1.1f);
                    if (Free(at, .6f)) p.Furnishing("Gardens", choice[rng.Next(choice.Length)], at, inward);
                }
                // Stepping stones from the door out to the street.
                Vector3 step = L(dx, front - .2f), ahead = Yaw(lot.yaw) * Vector3.back;
                Vector3 end = step;
                for (float reach = .5f; reach <= 7f; reach += .25f)
                {
                    end = step + ahead * reach;
                    if (OnPaving(paved, end, -.4f)) break;
                }
                if (OnPaving(paved, end, -.4f))
                {
                    List<Vector2> line = Smooth(new[]{ new Vector2(step.x, step.z), new Vector2(end.x, end.z) }, .3f);
                    if (line.Count > 2) PathPiece(paths, line, 0, line.Count - 1, .4f, pathRng, false, true, .85f);
                    Vector3 door = L(dx, front - .95f);
                    TownDoorPaths.Add(new[]{ new Vector2(door.x, door.z), new Vector2(end.x, end.z) });
                }
            }
            NoShadow(MeshObject("Town door paths", SaveMesh("Town door paths", paths.Build("Town door paths")), Vector3.zero, Vector3.one, CraftMat, town.Find("Streets") ?? town));
        }

        // Tall grass and wildflowers at the foot of every building and in drifts over the town's lawns, from the streamed
        // world's own tufts and flowers, in four meshes (one a quarter of the town) that take the season.
        static int TownWildEdges(Transform town, List<Bounds> paved, ChunkKit kit)
        {
            if (!kit || kit.tufts.Length == 0 || kit.flowers.Length == 0 || !kit.grass) return 0;
            var rng = new System.Random(7340);
            var quarters = new List<CombineInstance>[4];
            for (int i = 0; i < 4; i++) quarters[i] = new List<CombineInstance>();
            int count = 0;
            void Plant(Vector3 at, float scale, bool flower)
            {
                Mesh mesh = flower ? kit.flowers[rng.Next(kit.flowers.Length)] : kit.tufts[rng.Next(kit.tufts.Length)];
                if (!mesh) return;
                int q = (at.x < 0f ? 0 : 1) + (at.z < -60f ? 2 : 0);
                quarters[q].Add(new CombineInstance { mesh = mesh, transform = Matrix4x4.TRS(at, Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f), Vector3.one * scale) });
                count++;
            }
            bool Open(Vector3 at, float margin) => !OnPaving(paved, at, margin) && !InField(at, margin) && ChunkLayout.InTown(at, -.5f);
            // Along the walls, clear of the door.
            foreach (TownLot lot in TownLots)
            {
                float half = lot.w * .5f, deep = lot.d * .5f, dx = lot.w / 2 - (lot.w - 1) * .5f;
                bool open = lot.style == "smithy";
                for (int side = 0; side < 4; side++)
                {
                    float length = side % 2 == 0 ? lot.w : lot.d;
                    for (float t = .2f; t < length - .2f; t += .38f + (float)rng.NextDouble() * .3f)
                    {
                        float off = .12f + (float)rng.NextDouble() * .3f;
                        Vector3 local = side switch
                        {
                            0 => new Vector3(-half + t, 0f, -deep - off),
                            1 => new Vector3(half + off, 0f, -deep + t),
                            2 => new Vector3(half - t, 0f, deep + off),
                            _ => new Vector3(-half - off, 0f, deep - t),
                        };
                        if (side == 0 && (open || Mathf.Abs(local.x - dx) < .8f)) continue;
                        Vector3 at = OnLot(lot, local);
                        if (!Open(at, .1f) || OnBuilding(at, .02f)) continue;
                        Plant(at, .7f + (float)rng.NextDouble() * .5f, rng.NextDouble() < .22);
                    }
                }
            }
            // Drifts over the lawns.
            Rect r = ChunkLayout.Towns[0];
            for (float x = r.xMin; x < r.xMax; x += 1.5f)
                for (float z = r.yMin; z < r.yMax; z += 1.5f)
                {
                    float drift = Mathf.PerlinNoise(x * .11f + 3.1f, z * .11f + 7.7f), bloom = Mathf.PerlinNoise(x * .19f + 11.3f, z * .19f + 2.9f);
                    if (drift < .5f) continue;
                    int many = drift > .68f ? 3 : drift > .58f ? 2 : 1;
                    for (int k = 0; k < many; k++)
                    {
                        var at = new Vector3(x + (float)rng.NextDouble() * 1.5f, 0f, z + (float)rng.NextDouble() * 1.5f);
                        if (!Open(at, .45f) || OnBuilding(at, .5f)) continue;
                        Plant(at, .75f + (float)rng.NextDouble() * .55f, bloom > .6f && rng.NextDouble() < .45);
                    }
                }
            Transform group = FreshArt(town, "Wild edges");
            for (int q = 0; q < 4; q++)
            {
                if (quarters[q].Count == 0) continue;
                var mesh = new Mesh { indexFormat = IndexFormat.UInt32 };
                mesh.CombineMeshes(quarters[q].ToArray(), true, true);
                mesh = SaveMesh("Town wild edges " + (q + 1), mesh);
                var go = new GameObject("Wild edges " + (q + 1), typeof(MeshFilter), typeof(MeshRenderer));
                go.transform.SetParent(group, false);
                go.GetComponent<MeshFilter>().sharedMesh = mesh;
                var look = go.GetComponent<MeshRenderer>(); look.sharedMaterial = kit.grass; look.shadowCastingMode = ShadowCastingMode.Off;
            }
            return count;
        }
    }
}
