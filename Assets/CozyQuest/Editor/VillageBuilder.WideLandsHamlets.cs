using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using static CozyQuest.Editor.Sculpt;
using A = CozyQuest.TownActivity;
using Object = UnityEngine.Object;

namespace CozyQuest.Editor
{
    // ---- The wide lands' hamlets (Manas, 2026-10-05: "small villages… the villagers living their days, walking about like in
    // the vale"): five, from World/Wide lands.json, each four houses of the Medieval Village MegaKit (walked into, as the
    // vale's) round a green with a roofed well, cobbled lanes to every door and out to the road, what its people work at —
    // the fishers' jetty and drying rack, the farmers' fenced fields, the miners' adit and anvil, the woodcutters' blocks and
    // woodpile, the traders' stalls — a shop counter, and four people living their days on the hamlet's own ground
    // (TownLife, not the vale's: a half-metre grid of it, walked with A*). Each hamlet is put away while the wanderer is far
    // (FarPlace). The abandoned houses about the land are VillageBuilder.WideLandsRuins.cs.
    public static partial class VillageBuilder
    {
        struct HamletHouseSpec { public string furnish; public float w, d; public int storeys; public ValeRoof roof; public bool stone, boards; public string plaster; }
        static HamletHouseSpec HS(string furnish, float w, float d, int storeys, ValeRoof roof, bool stone = false, bool boards = false, string plaster = "EFDDBA") =>
            new HamletHouseSpec { furnish = furnish, w = w, d = d, storeys = storeys, roof = roof, stone = stone, boards = boards, plaster = plaster };
        static HamletHouseSpec[] HamletHouseSpecs(string kind) => kind switch
        {
            "lake" => new[]{ HS("fisher", 6f, 4f, 1, ValeRoof.Thatch, boards: true), HS("fisher", 8f, 6f, 1, ValeRoof.Shingle, boards: true),
                HS("home", 8f, 6f, 2, ValeRoof.Thatch, plaster: "F2E6CC"), HS("trader", 6f, 4f, 1, ValeRoof.Shingle, boards: true) },
            "farm" => new[]{ HS("home", 10f, 6f, 2, ValeRoof.Clay, plaster: "F3E2C2"), HS("home", 8f, 6f, 1, ValeRoof.Thatch, plaster: "F6EEDC"),
                HS("trader", 8f, 6f, 1, ValeRoof.Shingle, boards: true), HS("home", 6f, 4f, 1, ValeRoof.Clay, plaster: "EEDDC0") },
            "mountain" => new[]{ HS("miner", 8f, 6f, 1, ValeRoof.Slate, stone: true), HS("miner", 6f, 6f, 1, ValeRoof.Slate, stone: true),
                HS("miner", 8f, 6f, 2, ValeRoof.Slate, stone: true, plaster: "E4DCCB"), HS("home", 6f, 4f, 1, ValeRoof.Shingle, stone: true) },
            "wood" => new[]{ HS("woodcutter", 8f, 6f, 1, ValeRoof.Shingle, boards: true), HS("woodcutter", 6f, 4f, 1, ValeRoof.Shingle, boards: true),
                HS("trader", 8f, 6f, 2, ValeRoof.Clay, plaster: "F1DDB4"), HS("home", 6f, 6f, 1, ValeRoof.Thatch, plaster: "F2E4CF") },
            _ => new[]{ HS("trader", 8f, 6f, 1, ValeRoof.Clay, plaster: "EAD2A6"), HS("home", 8f, 6f, 2, ValeRoof.Clay, stone: true, plaster: "F0D8B0"),
                HS("home", 6f, 4f, 1, ValeRoof.Clay, plaster: "EED4A8"), HS("home", 6f, 6f, 1, ValeRoof.Shingle, plaster: "F2DDB8") },
        };
        static string HamletShop(string kind) => kind switch { "lake" => "tackle", "farm" => "grocer", "mountain" => "smith", "wood" => "carpenter", _ => "general" };

        /// <summary>A sheet of the Medieval kit's cobbles over a plaza and lanes (as the vale's ValePaving: marching squares on a
        /// quarter-metre grid, a few centimetres over the wide lands' ground, its texture in the world's frame).</summary>
        static Mesh LandsPaving(string name, Vector2 plaza, float plazaRadius, List<(List<Vector2> line, float half)> lanes)
        {
            const float Step = .25f, Repeat = 1.8f;
            Rect box = new Rect(plaza - Vector2.one * (plazaRadius + 1f), Vector2.one * (plazaRadius + 1f) * 2f);
            foreach (var (line, half) in lanes)
                foreach (Vector2 q in line) box = Rect.MinMaxRect(Mathf.Min(box.xMin, q.x - half - 1f), Mathf.Min(box.yMin, q.y - half - 1f), Mathf.Max(box.xMax, q.x + half + 1f), Mathf.Max(box.yMax, q.y + half + 1f));
            float Field(Vector2 p)
            {
                float best = Vector2.Distance(p, plaza) - plazaRadius;
                foreach (var (line, half) in lanes) best = Mathf.Min(best, FromLine(p, line, out _) - half);
                return best;
            }
            int nx = Mathf.CeilToInt(box.width / Step) + 1, nz = Mathf.CeilToInt(box.height / Step) + 1;
            var f = new float[nx, nz];
            for (int i = 0; i < nx; i++) for (int k = 0; k < nz; k++) f[i, k] = Field(box.min + new Vector2(i, k) * Step);
            var points = new List<Vector3>(); var uvs = new List<Vector2>(); var normals = new List<Vector3>(); var tris = new List<int>();
            var poly = new List<Vector2>(8);
            for (int i = 0; i + 1 < nx; i++)
                for (int k = 0; k + 1 < nz; k++)
                {
                    float f00 = f[i, k], f10 = f[i + 1, k], f11 = f[i + 1, k + 1], f01 = f[i, k + 1];
                    if (f00 >= 0f && f10 >= 0f && f11 >= 0f && f01 >= 0f) continue;
                    Vector2 c = box.min + new Vector2(i, k) * Step;
                    if (WideLands.Water(c.x, c.y, out float level) && WideLands.Height(c.x, c.y) < level) continue;
                    var corners = new[]{ (c, f00), (c + new Vector2(Step, 0f), f10), (c + new Vector2(Step, Step), f11), (c + new Vector2(0f, Step), f01) };
                    poly.Clear();
                    for (int e = 0; e < 4; e++)
                    {
                        var (pa, fa) = corners[e]; var (pb, fb) = corners[(e + 1) % 4];
                        if (fa < 0f) poly.Add(pa);
                        if ((fa < 0f) != (fb < 0f)) poly.Add(Vector2.Lerp(pa, pb, fa / (fa - fb)));
                    }
                    if (poly.Count < 3) continue;
                    int start = points.Count;
                    foreach (Vector2 q in poly) { points.Add(new Vector3(q.x, WideLands.Height(q.x, q.y) + .04f, q.y)); uvs.Add(q / Repeat); normals.Add(WideLands.Normal(q.x, q.y)); }
                    for (int t = 1; t + 1 < poly.Count; t++) tris.AddRange(new[]{ start, start + t + 1, start + t });
                }
            var mesh = new Mesh { name = name, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            mesh.SetVertices(points); mesh.SetNormals(normals); mesh.SetUVs(0, uvs); mesh.SetTriangles(tris, 0);
            var colours = new Color[points.Count]; for (int i = 0; i < colours.Length; i++) colours[i] = Color.white;
            mesh.SetColors(colours); mesh.RecalculateTangents(); mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>A kit prop standing on the wide lands' ground, solid (a box as big as it is drawn, in the way, never stood on).</summary>
        static GameObject LandsProp(string model, Transform parent, Vector2 at, float yaw, bool solid = true, float scale = 1f)
        {
            GameObject made = KitPropObject(model, parent, Vector3.zero, yaw, scale);
            made.transform.position = new Vector3(at.x, WideLands.Height(at.x, at.y), at.y);
            if (solid)
            {
                Bounds size = made.GetComponent<MeshFilter>().sharedMesh.bounds;
                var box = made.AddComponent<BoxCollider>(); box.center = size.center; box.size = size.size;
                made.AddComponent<SolidBody>();
            }
            return made;
        }
        /// <summary>A furnishing of the catalogue standing out of doors on the wide lands' ground (a drying rack, a woodpile, a
        /// scarecrow), solid.</summary>
        static GameObject LandsFurnishing(string id, Transform parent, Vector2 at, float yaw)
        {
            var furniture = AssetDatabase.LoadAssetAtPath<FurnitureCatalog>(FurnitureCatalogPath);
            FurnitureCatalog.Entry e = furniture ? furniture.Find(id) : null;
            if (e == null || !e.mesh) return null;
            GameObject made = MeshObject(id, e.mesh, Vector3.zero, Vector3.one, CraftMat, parent);
            made.transform.SetPositionAndRotation(new Vector3(at.x, WideLands.Height(at.x, at.y), at.y), Quaternion.Euler(0f, yaw + 180f, 0f));
            var box = made.AddComponent<BoxCollider>(); box.center = e.mesh.bounds.center; box.size = e.mesh.bounds.size;
            made.AddComponent<SolidBody>();
            return made;
        }

        static string BuildLandsHamlets(Transform root, WideLandsPlaces places, VillagePlayer player)
        {
            Transform group = Node("Hamlets", Vector3.zero, root);
            Material glow = ShaderMaterial("Window glow", "CozyQuest/Window glow"), puff = ShaderMaterial("Smoke puff", "CozyQuest/Smoke puff");
            ShopWindow window = Object.FindAnyObjectByType<ShopWindow>();
            CobbleMat();
            var notes = new List<string>();
            int houses = 0, people = 0, vertices = 0;
            foreach (WideLandsPlaces.Hamlet hamlet in places.hamlets)
            {
                notes.Add(BuildHamlet(group, hamlet, places, player, glow, puff, window, ref houses, ref people, ref vertices));
            }
            return "Hamlets: " + places.hamlets.Length + " (" + houses + " houses, " + vertices + " points; " + people + " people)\n  " + string.Join("\n  ", notes);
        }

        static string BuildHamlet(Transform group, WideLandsPlaces.Hamlet spot, WideLandsPlaces places, VillagePlayer player, Material glow, Material puff, ShopWindow window,
            ref int houseCount, ref int peopleCount, ref int vertices)
        {
            string name = char.ToUpperInvariant(spot.id[0]) + spot.id.Substring(1);
            Vector2 c = new Vector2(spot.x, spot.z);
            float y = WideLands.Height(c.x, c.y);
            Transform node = Node("Hamlet " + name, new Vector3(c.x, y, c.y), group);
            Transform built = Node("Houses", Vector3.zero, node); built.position = Vector3.zero;
            Transform props = Node("Dressing", Vector3.zero, node); props.position = Vector3.zero;
            Transform smoke = Node("Chimney smoke", Vector3.zero, built);
            var rng = new System.Random(spot.id.GetHashCode() & 0x7FFFFFFF);
            Vector2 Pic(float u, float v) => c + new Vector2(ValeRight.x * u + ValeUp.x * v, ValeRight.z * u + ValeUp.z * v);
            float Facing(Vector2 way) => Mathf.Atan2(way.x, way.y) * Mathf.Rad2Deg;
            Vector3 G(Vector2 p) => new Vector3(p.x, WideLands.Height(p.x, p.y), p.y);
            var keepOff = new List<Bounds>(); var lanesAreas = new List<Bounds>();
            const float GreenRadius = 6.5f, PlazaRadius = 3.6f;

            // ---- The houses round the green, their fronts to it (the upper ones' fronts to the camera too).
            HamletHouseSpec[] specs = HamletHouseSpecs(spot.kind);
            float[] slots = { 152f, 112f, 68f, 28f };
            var homes = new List<ValeHouse>();
            for (int i = 0; i < specs.Length; i++)
            {
                HamletHouseSpec sp = specs[i];
                float a = slots[i % slots.Length] * Mathf.Deg2Rad, reach = GreenRadius + 5.5f + sp.d * .5f;
                Vector2 at = Pic(Mathf.Cos(a) * reach, Mathf.Sin(a) * reach);
                Vector2 toGreen = (c - at).normalized;
                float yaw = Mathf.Round(Mathf.Atan2(-toGreen.x, -toGreen.y) * Mathf.Rad2Deg / 15f) * 15f;
                Vector2 plan = ToPlan(at.x, at.y);
                var h = new ValeHouse
                {
                    id = name + " house " + (i + 1), u = plan.x, v = plan.y, yaw = yaw, w = sp.w, d = sp.d, storey = KitStorey, storeys = sp.storeys,
                    plinth = sp.stone ? .35f : .3f, dormers = 0, doorX = sp.w > 7f ? (i % 2 == 0 ? -1f : 1f) : 0f, chimneyX = sp.w * .5f - 1.4f,
                    seed = 9800 + houseCount * 7 + i, roof = sp.roof, stoneGround = sp.stone, boards = sp.boards, plaster = Hex(sp.plaster),
                    furnish = sp.furnish, awning = false, vines = rng.NextDouble() < .6,
                    timber = sp.roof == ValeRoof.Thatch ? Mix(ArtPalette.Oak, ArtPalette.Timber, .35f) : ArtPalette.Timber,
                };
                // Its floor over the highest of the ground under its corners.
                float floor = float.MinValue;
                foreach (Vector2 corner in new[]{ h.Local(-h.w * .5f, -h.d * .5f), h.Local(h.w * .5f, -h.d * .5f), h.Local(-h.w * .5f, h.d * .5f), h.Local(h.w * .5f, h.d * .5f), at })
                    floor = Mathf.Max(floor, WideLands.Height(corner.x, corner.y));
                BuildKitHouse(h, new Vector3(at.x, floor, at.y), built, glow, puff, smoke, keepOff, ref vertices);
                homes.Add(h);
                houseCount++;
            }

            // ---- The green: a roofed well in the middle of a cobbled plaza, benches and lanterns round it.
            Transform well = Node("Well", Vector3.zero, props); well.position = G(c);
            var wellMesh = AssetDatabase.LoadAssetAtPath<Mesh>(Root + "/Meshes/Vale well.asset");
            if (wellMesh) MeshObject("Well", wellMesh, Vector3.zero, Vector3.one, CraftMat, well);
            var drum = well.gameObject.AddComponent<CapsuleCollider>(); drum.radius = 1.05f; drum.height = 2f; drum.center = new Vector3(0f, 1f, 0f);
            well.gameObject.AddComponent<SolidBody>();
            var reachWell = new GameObject("Well reach", typeof(SphereCollider)); reachWell.transform.SetParent(well, false);
            var sphere = reachWell.GetComponent<SphereCollider>(); sphere.isTrigger = true; sphere.radius = 1.9f; sphere.center = Vector3.up * .8f;
            reachWell.AddComponent<VillageWell>();
            keepOff.Add(new Bounds(G(c) + Vector3.up, new Vector3(2.6f, 3f, 2.6f)));
            var benches = new List<(Vector3 at, float yaw)>();
            foreach (float deg in new[]{ 200f, 330f })
            {
                float a = deg * Mathf.Deg2Rad;
                Vector2 at = Pic(Mathf.Cos(a) * (GreenRadius - .8f), Mathf.Sin(a) * (GreenRadius - .8f));
                float yaw = Facing(c - at) + 90f;
                GameObject bench = LandsProp("Bench", props, at, yaw);
                benches.Add((bench.transform.position, yaw));
            }
            foreach (float deg in new[]{ 250f, 20f, 90f })
            {
                float a = deg * Mathf.Deg2Rad;
                VillageLantern(G(Pic(Mathf.Cos(a) * (GreenRadius + .6f), Mathf.Sin(a) * (GreenRadius + .6f))), props);
            }
            // Flowers and a tree or two about the green's edge.
            for (int k = 0; k < 2; k++)
            {
                float a = (230f + k * 95f) * Mathf.Deg2Rad;
                Vector2 at = Pic(Mathf.Cos(a) * (GreenRadius + 3.2f), Mathf.Sin(a) * (GreenRadius + 3.2f));
                KitTree(G(at) - node.position, .9f + (float)rng.NextDouble() * .25f, node, spot.kind == "mountain", k, spot.kind == "wood" ? "orange" : "fresh");
                keepOff.Add(new Bounds(G(at) + Vector3.up, new Vector3(2f, 3f, 2f)));
            }

            // ---- Lanes: from the plaza to every door, and out to the road.
            var lanes = new List<(List<Vector2> line, float half)>();
            var doors = new List<(Vector2 door, Vector2 yard, float outward)>();
            foreach (ValeHouse h in homes)
            {
                Vector2 door = h.Local(h.doorX, -h.d * .5f - (h.plinth > .1f ? 1.35f : .8f)), yard = h.Local(h.doorX + .5f, -h.d * .5f - 2.8f);
                doors.Add((door, yard, h.yaw + 180f));
                Vector2 toward = (c - door).normalized;
                lanes.Add((new List<Vector2> { h.Local(h.doorX, -h.d * .5f - .4f), c - toward * (PlazaRadius - .3f) }, .85f));
            }
            Vector2 road = c; float roadGap = float.MaxValue;
            foreach (WideLandsPlaces.Line path in places.paths)
                for (int i = 0; i + 2 < path.points.Length; i += 3)
                {
                    var q = new Vector2(path.points[i], path.points[i + 1]);
                    float dd = Vector2.Distance(q, c);
                    if (dd < roadGap) { roadGap = dd; road = q; }
                }
            if (roadGap < spot.r + 30f && roadGap > PlazaRadius + 1f)
            {
                Vector2 dir = (road - c).normalized;
                lanes.Add((new List<Vector2> { c + dir * (PlazaRadius - .3f), road }, 1f));
            }
            Mesh paving = LandsPaving("Wide lands " + name + " cobbles", c, PlazaRadius, lanes);
            NoShadow(MeshObject("Cobbled green and lanes", SaveMesh("Wide lands " + name + " cobbles", paving), Vector3.zero, Vector3.one, CobbleMat(), props));
            lanesAreas.Add(new Bounds(G(c), new Vector3(PlazaRadius * 2f + .6f, 4f, PlazaRadius * 2f + .6f)));
            foreach (var (line, half) in lanes)
                for (int i = 0; i + 1 < line.Count; i++)
                {
                    float length = Vector2.Distance(line[i], line[i + 1]);
                    for (float s = 0f; s <= length; s += 1f)
                        lanesAreas.Add(new Bounds(G(Vector2.Lerp(line[i], line[i + 1], s / Mathf.Max(length, .01f))), new Vector3(half * 2f + .4f, 4f, half * 2f + .4f)));
                }

            // ---- Flowers and long grass along the lanes and before the houses, bushes at their corners, trees round the edge.
            {
                var drifts = new List<(string model, float scale, Vector3 at, float yaw, float tilt)>();
                bool Open(Vector2 q)
                {
                    if (WideLands.Has(q.x, q.y, LandFlag.Water)) return false;
                    foreach (Bounds b in lanesAreas) if (b.Contains(new Vector3(q.x, b.center.y, q.y))) return false;
                    foreach (Bounds b in keepOff) if (b.Contains(new Vector3(q.x, b.center.y, q.y))) return false;
                    foreach (ValeHouse h in homes)
                    {
                        Vector3 rel = Quaternion.Euler(0f, -h.yaw, 0f) * new Vector3(q.x - h.At.x, 0f, q.y - h.At.y);
                        if (Mathf.Abs(rel.x) < h.w * .5f + .3f && Mathf.Abs(rel.z) < h.d * .5f + .3f) return false;
                    }
                    return true;
                }
                void Drift(Vector2 q)
                {
                    if (!Open(q)) return;
                    var kind = rng.NextDouble() < .62 ? KitFlowerKinds[rng.Next(KitFlowerKinds.Length)] : KitGrassKinds[rng.Next(KitGrassKinds.Length)];
                    drifts.Add((kind.name, kind.scale * (.85f + (float)rng.NextDouble() * .4f), G(q) + Vector3.down * .02f, (float)rng.NextDouble() * 360f, 0f));
                }
                foreach (var (line, half) in lanes)
                    for (int i = 0; i + 1 < line.Count; i++)
                    {
                        Vector2 dir = (line[i + 1] - line[i]).normalized, side = new Vector2(dir.y, -dir.x);
                        float length = Vector2.Distance(line[i], line[i + 1]);
                        for (float t = .6f; t < length - .4f; t += 1.3f)
                            foreach (float sgn in new[]{ -1f, 1f })
                                Drift(line[i] + dir * t + side * sgn * (half + .45f + (float)rng.NextDouble() * .5f));
                    }
                foreach (ValeHouse h in homes)
                {
                    for (float x = -h.w * .5f + .4f; x < h.w * .5f - .3f; x += .7f)
                        if (Mathf.Abs(x - h.doorX) > 1.1f) Drift(h.Local(x, -h.d * .5f - .55f - (float)rng.NextDouble() * .35f));
                    foreach (float sx in new[]{ -1f, 1f })
                    {
                        Vector2 q = h.Local(sx * (h.w * .5f + .8f), -h.d * .5f + .4f);
                        if (Open(q)) { drifts.Add(("Bush_Common", .9f + (float)rng.NextDouble() * .3f, G(q), (float)rng.NextDouble() * 360f, 0f)); Took(q, 1.4f); }
                    }
                }
                if (drifts.Count > 0) KitScatter("Hamlet " + name + " drifts", drifts, props);
                int trees = 0;
                for (int k = 0; k < 14 && trees < 7; k++)
                {
                    float a = (float)rng.NextDouble() * Mathf.PI * 2f, r = spot.r * .8f + (float)rng.NextDouble() * 6f;
                    Vector2 q = c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;
                    if (!Open(q) || WideLands.Slope(q.x, q.y) > .5f) continue;
                    bool near = false;
                    foreach (var (door, yard, _) in doors) if (Vector2.Distance(door, q) < 5f || Vector2.Distance(yard, q) < 4f) near = true;
                    if (near) continue;
                    bool fir = spot.kind == "mountain" ? rng.NextDouble() < .7 : rng.NextDouble() < .2;
                    KitTree(G(q) - node.position, .85f + (float)rng.NextDouble() * .3f, node, fir, rng.Next(5), spot.kind == "wood" ? (rng.NextDouble() < .6 ? "orange" : "gold") : "fresh");
                    Took(q, 2.2f); trees++;
                }
            }

            // ---- What its people work at, and the shop's counter.
            var work = new Dictionary<string, (Vector2 at, float yaw)>();
            Vector2 Free(Vector2 want, float room = .9f)
            {
                for (float r = 0f; r < 4f; r += .4f)
                    for (int k = 0; k < 12; k++)
                    {
                        Vector2 q = want + new Vector2(Mathf.Cos(k * .5236f), Mathf.Sin(k * .5236f)) * r;
                        bool clear = true;
                        foreach (Bounds b in keepOff) if (b.SqrDistance(G(q) + Vector3.up) < room * room) { clear = false; break; }
                        foreach (Bounds b in lanesAreas) if (b.Contains(new Vector3(q.x, b.center.y, q.y))) { clear = false; break; }
                        if (clear && !WideLands.Has(q.x, q.y, LandFlag.Water)) return q;
                        if (r == 0f) break;
                    }
                return want;
            }
            void Took(Vector2 at, float size) => keepOff.Add(new Bounds(G(at) + Vector3.up, new Vector3(size, 3f, size)));
            string shop = HamletShop(spot.kind);
            {
                // The trade's stall below the green, its counter before it and its keeper behind it.
                Vector2 stall = Free(Pic(-4.5f, -GreenRadius - 3.4f), 1.6f);
                float yaw = Facing(c - stall) + 180f;
                LandsProp("Stall_Empty", props, stall, yaw);
                Vector2 toward = (c - stall).normalized;
                foreach (var (model, side) in new[]{ (spot.kind == "lake" ? "Bucket_Wooden_1" : spot.kind == "farm" ? "FarmCrate_Carrot" : spot.kind == "mountain" ? "Crate_Metal" : spot.kind == "wood" ? "Crate_Wooden" : "Barrel", 1.4f),
                    (spot.kind == "lake" ? "Rope_1" : spot.kind == "farm" ? "FarmCrate_Apple" : spot.kind == "mountain" ? "Pickaxe_Bronze" : spot.kind == "wood" ? "Axe_Bronze" : "FarmCrate_Apple", -1.4f) })
                    LandsProp(model, props, stall + new Vector2(toward.y, -toward.x) * side, yaw + 15f * side, model != "Pickaxe_Bronze" && model != "Axe_Bronze");
                Took(stall, 3.4f);
                if (window) ShopCounter(shop, G(stall + toward * .95f), props, window, 1.6f);
                work["counter"] = (stall - toward * 1.05f, Facing(toward));
            }
            switch (spot.kind)
            {
                case "lake":
                {
                    // The jetty: planks out over the shallows toward the deeper water, as far as it stays shallow.
                    Vector2 shoreDir = Vector2.up; float shore = float.MaxValue;
                    for (int k = 0; k < 72; k++)
                    {
                        Vector2 dir = new Vector2(Mathf.Cos(k * Mathf.PI / 36f), Mathf.Sin(k * Mathf.PI / 36f));
                        for (float r = 4f; r < spot.r + 40f; r += 1f)
                        {
                            Vector2 q = c + dir * r;
                            if (WideLands.Water(q.x, q.y, out float lv) && lv - WideLands.Height(q.x, q.y) > .2f) { if (r < shore) { shore = r; shoreDir = dir; } break; }
                        }
                    }
                    Vector2 jetty0 = c + shoreDir * (shore - 2f);
                    WideLands.Water(c.x + shoreDir.x * (shore + 1f), c.y + shoreDir.y * (shore + 1f), out float level);
                    float length = 2f;
                    while (length < 11f)
                    {
                        Vector2 q = jetty0 + shoreDir * (length + .5f);
                        if (WideLands.Water(q.x, q.y, out float l2) && l2 - WideLands.Height(q.x, q.y) > .92f) break;
                        length += .5f;
                    }
                    float deck = level + .45f;
                    Transform jetty = Node("Jetty", Vector3.zero, props); jetty.position = new Vector3(jetty0.x, deck, jetty0.y);
                    jetty.rotation = Quaternion.LookRotation(new Vector3(shoreDir.x, 0f, shoreDir.y));
                    var s = Crafted(9901); var jr = new System.Random(9901);
                    Color plank = ArtPalette.Oak.Gloss(.08f), beam = ArtPalette.OakDark.Gloss(.08f);
                    for (float z = .1f; z < length; z += .26f)
                        s.Block(new Vector3(Range(jr, -.03f, .03f), .02f, z), new Vector3(1.8f + Range(jr, -.06f, .08f), .07f, .23f), Quaternion.Euler(0f, Range(jr, -2f, 2f), 0f), Shade(plank, Range(jr, .85f, 1.05f)));
                    foreach (float x in new[]{ -.75f, .75f })
                    {
                        Timber(s, new Vector3(x, -.1f, 0f), new Vector3(x, -.1f, length), .16f, beam);
                        for (float z = 1f; z < length + .1f; z += 2f) Timber(s, new Vector3(x, -1.6f, z), new Vector3(x, .25f, z), .16f, beam);
                    }
                    MeshObject("Jetty planks", SaveMesh("Wide lands " + name + " jetty", s.Build("Wide lands " + name + " jetty")), Vector3.zero, Vector3.one, CraftMat, jetty);
                    var deckBox = Node("Jetty deck", new Vector3(0f, -.2f, length * .5f), jetty).gameObject;
                    deckBox.AddComponent<BoxCollider>().size = new Vector3(1.8f, .4f, length); deckBox.AddComponent<RaisedGround>();
                    foreach (float x in new[]{ -.95f, .95f })
                    {
                        var rail = Node("Jetty edge", new Vector3(x, .9f, length * .5f + .4f), jetty).gameObject;
                        rail.AddComponent<BoxCollider>().size = new Vector3(.12f, 1.6f, length - .8f); rail.AddComponent<SolidBody>();
                    }
                    hamletDecks.Add((jetty0, shoreDir, length, 1.8f, deck));
                    work["jetty"] = (jetty0 + shoreDir * (length - .7f), Facing(shoreDir));
                    // Shore spots either side of it, a step back from the water.
                    foreach (float side in new[]{ -1f, 1f })
                    {
                        Vector2 along = new Vector2(shoreDir.y, -shoreDir.x) * side;
                        Vector2 q = jetty0 + along * 6f;
                        for (int k = 0; k < 10 && WideLands.Has(q.x, q.y, LandFlag.Water); k++) q -= shoreDir;
                        work[side < 0f ? "shore a" : "shore b"] = (q - shoreDir * .4f, Facing(shoreDir));
                    }
                    Vector2 rack = Free(Pic(GreenRadius + 5f, -2f), 1.4f);
                    LandsFurnishing("drying_rack", props, rack, Facing(c - rack)); Took(rack, 2f);
                    work["rack"] = (rack + (c - rack).normalized * 1.1f, Facing(rack - c));
                    Vector2 herbs = Free(Pic(-GreenRadius - 6f, -3f), 2f);
                    LandsGarden(props, herbs, Facing(c - herbs), 3.6f, 2.4f, "herb", keepOff);
                    work["garden"] = (herbs + (c - herbs).normalized * 2.2f, Facing(herbs - c));
                    foreach (string model in new[]{ "Barrel", "Rope_2" }) { Vector2 q = Free(jetty0 - shoreDir * 2.5f + new Vector2(shoreDir.y, -shoreDir.x) * 2f, 1f); LandsProp(model, props, q, (float)rng.NextDouble() * 360f, model == "Barrel"); Took(q, 1f); }
                    break;
                }
                case "farm":
                {
                    // Two fenced fields, furrowed and sown, either side below the green; crates of what they grow; a scarecrow.
                    foreach (var (key, u, v) in new[]{ ("field a", -GreenRadius - 11f, -6f), ("field b", GreenRadius + 11f, -6f) })
                    {
                        Vector2 at = Pic(u, v);
                        LandsGarden(props, at, Facing(c - at), 9f, 6f, key, keepOff);
                        work[key] = (at + Rot(Facing(c - at), new Vector2(-1.8f, .2f)), Facing(c - at) + 90f);
                        work[key + " far"] = (at + Rot(Facing(c - at), new Vector2(2f, -1.2f)), Facing(c - at) - 90f);
                    }
                    Vector2 crates = Free(Pic(-GreenRadius - 2f, -GreenRadius - 1f), 1.4f);
                    LandsProp("FarmCrate_Carrot", props, crates, 20f); LandsProp("FarmCrate_Apple", props, crates + new Vector2(1.1f, .3f), -10f); Took(crates, 2.8f);
                    work["crates"] = (crates + (c - crates).normalized * 1.3f, Facing(crates - c));
                    LandsFurnishing("scarecrow", props, Pic(GreenRadius + 11f, -6f) + new Vector2(0f, 0f), 180f);
                    break;
                }
                case "mountain":
                {
                    // An adit into the rock up behind the hamlet: a timber frame in a heap of boulders; an anvil on a log, a whetstone.
                    Vector2 adit = Pic(0f, spot.r - 3f);
                    for (int k = 0; k < 18 && WideLands.Slope(adit.x, adit.y) < .2f && Vector2.Distance(adit, c) < spot.r + 12f; k++) adit = Pic(0f, spot.r - 3f + k);
                    float yaw = Facing(c - adit);
                    LandsAdit(props, adit, yaw);
                    Took(adit, 5f);
                    Vector2 front = adit + (c - adit).normalized * 2.4f;
                    work["mine"] = (front, Facing(adit - front));
                    work["mine b"] = (front + new Vector2((c - adit).normalized.y, -(c - adit).normalized.x) * 1.6f, Facing(adit - front));
                    Vector2 anvil = Free(Pic(GreenRadius + 4f, -1f), 1.3f);
                    LandsProp("Anvil_Log", props, anvil, Facing(c - anvil)); LandsProp("Whetstone", props, anvil + (c - anvil).normalized.Perp() * 1.4f, 30f); Took(anvil, 2.4f);
                    work["anvil"] = (anvil + (c - anvil).normalized * 1.1f, Facing(anvil - c));
                    Vector2 cart = Free(Pic(-GreenRadius - 3f, 2f), 1.4f);
                    LandsProp("Crate_Metal", props, cart, 10f); LandsProp("Pickaxe_Bronze", props, cart + new Vector2(.8f, .2f), 70f, false); Took(cart, 2f);
                    work["cart"] = (cart + (c - cart).normalized * 1.2f, Facing(cart - c));
                    break;
                }
                case "wood":
                {
                    // Chopping blocks with an axe in each, a woodpile, a sawhorse.
                    foreach (var (key, u, v) in new[]{ ("chop a", GreenRadius + 4.5f, -2f), ("chop b", -GreenRadius - 4.5f, -1f) })
                    {
                        Vector2 block = Free(Pic(u, v), 1.2f);
                        LandsProp("Anvil_Log", props, block, (float)rng.NextDouble() * 360f); Took(block, 1.6f);
                        LandsProp("Axe_Bronze", props, block + new Vector2(.6f, .4f), 40f, false);
                        work[key] = (block + (c - block).normalized * 1f, Facing(block - c));
                    }
                    Vector2 pile = Free(Pic(GreenRadius + 7f, 3.5f), 1.6f);
                    LandsFurnishing("woodpile", props, pile, Facing(c - pile)); Took(pile, 2.4f);
                    Vector2 saw = Free(Pic(-GreenRadius - 6f, 3f), 1.5f);
                    LandsProp("Workbench", props, saw, Facing(c - saw)); Took(saw, 2.4f);
                    work["saw"] = (saw + (c - saw).normalized * 1.1f, Facing(saw - c));
                    break;
                }
                default:
                {
                    // A crossing on the dry plain: a second stall for the grocer, a cart, a banner; the watch's rounds.
                    Vector2 stall = Free(Pic(4.5f, -GreenRadius - 3.4f), 1.6f);
                    float yaw = Facing(c - stall) + 180f;
                    LandsProp("Stall_Empty", props, stall, yaw);
                    Vector2 toward = (c - stall).normalized;
                    LandsProp("FarmCrate_Apple", props, stall + toward.Perp() * 1.4f, yaw + 10f); LandsProp("Barrel_Apples", props, stall - toward.Perp() * 1.4f, yaw - 12f);
                    Took(stall, 3.4f);
                    if (window) ShopCounter("grocer", G(stall + toward * .95f), props, window, 1.6f);
                    work["counter b"] = (stall - toward * 1.05f, Facing(toward));
                    Vector2 cart = Free(Pic(-GreenRadius - 5f, 1f), 2f);
                    LandsProp("Stall_Cart_Empty", props, cart, Facing(c - cart) + 90f); Took(cart, 3f);
                    work["cart"] = (cart + (c - cart).normalized * 1.6f, Facing(cart - c));
                    break;
                }
            }

            // ---- What stays clear of the wild's grass and flowers: the houses and props, the lanes and the plaza.
            var houseArea = node.gameObject.AddComponent<EnvironmentArea>();
            houseArea.kind = EnvironmentAreaKind.Building; houseArea.label = name + " houses and props";
            var footprints = new List<Bounds>(keepOff);
            foreach (ValeHouse h in homes) { Vector2 half = h.Half; footprints.Add(new Bounds(G(h.At) + Vector3.up, new Vector3(half.x * 2f + 1.2f, 6f, half.y * 2f + 1.2f))); }
            houseArea.boxes = footprints.ToArray();
            var laneArea = props.gameObject.AddComponent<EnvironmentArea>();
            laneArea.kind = EnvironmentAreaKind.Path; laneArea.label = name + " lanes"; laneArea.boxes = lanesAreas.ToArray();

            // ---- Its people, on the hamlet's own ground.
            Physics.SyncTransforms();
            string folk = BuildHamletFolk(node, spot, name, homes, doors, benches, work, player, out int made);
            peopleCount += made;
            hamletDecks.Clear();

            // Put away while the wanderer is far.
            var far = node.gameObject.AddComponent<FarPlace>();
            var parts = new List<GameObject> { built.gameObject, props.gameObject };
            Transform life = node.Find("Hamlet life");
            if (life) parts.Add(life.gameObject);
            foreach (Transform child in node) if (child.name.StartsWith("Tree")) parts.Add(child.gameObject);
            far.parts = parts.ToArray(); far.reach = 120f;
            return name + ": " + homes.Count + " houses, a " + shop + " counter; " + folk;
        }
        static Vector2 Rot(float yaw, Vector2 local) { Vector3 p = Quaternion.Euler(0f, yaw, 0f) * new Vector3(local.x, 0f, local.y); return new Vector2(p.x, p.z); }
        static Vector2 Perp(this Vector2 v) => new Vector2(v.y, -v.x);

        /// <summary>Decks walked on over the water in the hamlet being built (its jetty): start, way out, length, width, height.</summary>
        static readonly List<(Vector2 start, Vector2 dir, float length, float width, float y)> hamletDecks = new List<(Vector2, Vector2, float, float, float)>();

        /// <summary>A fenced plot of furrowed soil sown in rows (a field, a herb garden), its gate toward <paramref name="yaw"/>.</summary>
        static void LandsGarden(Transform parent, Vector2 at, float yaw, float w, float d, string label, List<Bounds> keepOff)
        {
            float ground = WideLands.Height(at.x, at.y);
            Transform node = Node("Plot " + label, Vector3.zero, parent); node.position = new Vector3(at.x, ground, at.y);
            node.rotation = Quaternion.Euler(0f, yaw, 0f);
            var s = Crafted(9950 + label.Length * 7); var rng = new System.Random(9950 + label.Length * 7);
            Color soil = ArtPalette.Soil.Gloss(.04f), dark = ArtPalette.SoilDark.Gloss(.04f);
            s.Block(new Vector3(0f, .02f, 0f), new Vector3(w - .3f, .06f, d - .3f), dark);
            for (float z = -d * .5f + .5f; z < d * .5f - .3f; z += .8f)
            {
                s.Block(new Vector3(0f, .08f, z), new Vector3(w - .7f, .1f, .38f), Shade(soil, Range(rng, .9f, 1.05f)));
                for (float x = -w * .5f + .6f; x < w * .5f - .5f; x += .55f)
                {
                    Color leaf = Mix(label.Contains("herb") ? ArtPalette.GrassSun : ArtPalette.GrassDeep, ArtPalette.GrassLight, Range(rng, 0f, .6f)).Gloss(.1f);
                    s.Blob(new Vector3(x + Range(rng, -.08f, .08f), .2f, z), Vector3.one * Range(rng, .14f, .22f), 6, 4, rng, _ => leaf, .15f);
                }
            }
            MeshObject("Sown rows", SaveMesh("Wide lands plot " + label + " " + Mathf.RoundToInt(at.x) + "," + Mathf.RoundToInt(at.y), s.Build("Wide lands plot " + label)), Vector3.zero, Vector3.one, CraftMat, node);
            // Its fence, with a gateway on the side toward the green.
            Vector2 Corner(float x, float z) => at + Rot(yaw, new Vector2(x, z));
            Vector3 P(Vector2 p) => new Vector3(p.x, WideLands.Height(p.x, p.y), p.y);
            float hw = w * .5f, hd = d * .5f;
            ValeKitFence(P(Corner(-hw, -hd)), P(Corner(hw, -hd)), parent);
            ValeKitFence(P(Corner(hw, -hd)), P(Corner(hw, hd)), parent);
            ValeKitFence(P(Corner(-hw, hd)), P(Corner(-hw, -hd)), parent);
            ValeKitFence(P(Corner(hw, hd)), P(Corner(.9f, hd)), parent);
            ValeKitFence(P(Corner(-.9f, hd)), P(Corner(-hw, hd)), parent);
            keepOff.Add(new Bounds(new Vector3(at.x, ground + 1f, at.y), new Vector3(Mathf.Max(w, d) + 1f, 3f, Mathf.Max(w, d) + 1f)));
        }

        /// <summary>A mine's mouth: a timber frame (posts, a lintel, a dark way in) set in a heap of boulders.</summary>
        static void LandsAdit(Transform parent, Vector2 at, float yaw)
        {
            float ground = WideLands.Height(at.x, at.y);
            Transform node = Node("Adit", Vector3.zero, parent); node.position = new Vector3(at.x, ground, at.y);
            node.rotation = Quaternion.Euler(0f, yaw, 0f);
            var s = Crafted(9971);
            Color beam = ArtPalette.OakDark.Gloss(.06f), dark = Hex("1A1612");
            s.Block(new Vector3(0f, 1.15f, .35f), new Vector3(1.9f, 2.3f, .2f), dark);
            foreach (float x in new[]{ -1.05f, 1.05f }) Timber(s, new Vector3(x, 0f, 0f), new Vector3(x, 2.5f, 0f), .26f, beam);
            Timber(s, new Vector3(-1.4f, 2.45f, 0f), new Vector3(1.4f, 2.45f, 0f), .3f, beam);
            Timber(s, new Vector3(-.7f, 0f, -.6f), new Vector3(.6f, .05f, -1.4f), .12f, ArtPalette.IronDark.Gloss(.4f));
            MeshObject("Mine mouth", SaveMesh("Wide lands adit " + Mathf.RoundToInt(at.x) + "," + Mathf.RoundToInt(at.y), s.Build("Wide lands adit")), Vector3.zero, Vector3.one, CraftMat, node);
            var box = Node("Mine mouth solid", new Vector3(0f, 1.3f, .4f), node).gameObject;
            box.AddComponent<BoxCollider>().size = new Vector3(3f, 2.6f, 1f); box.AddComponent<SolidBody>();
            for (int k = 0; k < 7; k++)
            {
                float side = k % 2 == 0 ? -1f : 1f, along = k / 7f;
                Vector3 local = new Vector3(side * (1.9f + along * 1.6f), -.4f, .9f + along * 1.2f) + (k == 6 ? new Vector3(-side * 1.9f, 2.4f, .4f) : Vector3.zero);
                LandsBoulder(node, node.TransformPoint(local), 1.5f + along * 1.4f + (k == 6 ? .6f : 0f), k * 47f, k);
            }
        }
    }
}
