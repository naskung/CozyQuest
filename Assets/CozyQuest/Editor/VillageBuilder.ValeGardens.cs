using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CozyQuest.Editor
{
    // ---- The vale's gardens grow (Manas, 2026-10-08, with a picture of the south-east garden: "add vegetables or something;
    // why is it just dug and bare? Have the NPCs pick them, take them to sell themselves and sow again, a cycle, so it looks
    // natural"). Three gardens are kept (FolkGarden): Fern's kitchen garden south-east of the square, Otto's field on the
    // terrace and Wren's herb and salad beds on the far bank. Each grows the catalogue's crops in its beds, one bed picked
    // each morning by its keeper into a basket, carried to a stall (Lina's fruit stall, the grocer's booth, Wren's own seed
    // stall), laid on the counter and sold down through the day, and sown again once it is sold. Built by the vale build, or
    // alone by CozyQuest → Vale gardens (Library/CozyQuestGardens.request), which changes nothing else in the scene.
    public static partial class VillageBuilder
    {
        /// <summary>A garden: its rect, its keeper and their place inside its gate, which way its rows run and where, the
        /// tiles along them, what it grows, and the stall its pick is sold at (the stall's object and its seller's place).</summary>
        sealed class ValeGardenPlan
        {
            public string name, keeper, spot, stall, seller;
            public Rect rect;
            public bool alongZ;
            public float[] lines;
            public float tileFrom, tileTo, level;
            public int tiles;
            public string[] crops;
        }
        static ValeGardenPlan[] ValeGardenPlans()
        {
            Rect se = ValeGardenSE, sw = ValeBedsSW, ne = ValeFieldsNE;
            // The south-east garden and the far bank's beds keep the ridges dug in the ground (ValeHeight: a ridge every metre
            // from the rect's south edge); the terrace field's ridges run north-south from its gate.
            return new[]
            {
                new ValeGardenPlan { name = "Kitchen garden", keeper = "fern", spot = "garden a", stall = "Market stall fruit", seller = "stall fruit", rect = se,
                    lines = Ridges(se.yMin, 1, 6), tileFrom = se.xMin + 1f, tileTo = se.xMax - 1f, tiles = 6,
                    crops = new[]{ "carrot", "lettuce", "cabbage", "tomato", "onion", "beet", "radish", "strawberry", "peas", "pumpkin", "kale", "leek", "spinach",
                        "chard", "redcabbage", "cauliflower", "bellpepper", "zucchini", "parsnip", "garlic", "savoy", "turnip", "broccoli", "potato" } },
                new ValeGardenPlan { name = "Terrace field", keeper = "otto", spot = "field a", stall = "Booth grocer", seller = "booth grocer", rect = ne, alongZ = true,
                    lines = Ridges(ne.xMin, 1, 6), tileFrom = ne.center.y - 1.5f, tileTo = ne.center.y + 1.5f, tiles = 3, level = ValeLevelAt(ne.center.x, ne.center.y),
                    crops = new[]{ "wheat", "barley", "oats", "rye", "corn", "sunflower", "potato", "pumpkin", "cabbage", "turnip", "brussels", "swede" } },
                new ValeGardenPlan { name = "Far bank beds", keeper = "wren", spot = "beds a", stall = "Village market stall", seller = "stall", rect = sw,
                    lines = Ridges(sw.yMin, 1, 3), tileFrom = sw.center.x - 2f, tileTo = sw.center.x + 2f, tiles = 4,
                    crops = new[]{ "basil", "parsley", "chives", "dill", "coriander", "mint", "sage", "thyme", "lavender", "lettuce", "redlettuce", "arugula",
                        "spinach", "kale", "leek", "garlic", "strawberry" } },
            };
        }
        static float[] Ridges(float edge, int first, int count) { var r = new float[count]; for (int i = 0; i < count; i++) r[i] = edge + first + i; return r; }

        /// <summary>The terrace field's soil: a sheet of dark earth and a mounded ridge along each of its rows (north-south,
        /// one a metre from the next), the plants left to its FolkGarden.</summary>
        static Mesh ValeFieldSoil(Rect r, float[] ridgesX, int seed)
        {
            var s = Crafted(seed, false);
            var rng = new System.Random(seed);
            Color soil = ArtPalette.Soil.Gloss(.02f), soilDark = ArtPalette.SoilDark.Gloss(.02f);
            Face4(s, new Vector3(r.xMin, .012f, r.yMin), new Vector3(r.xMax, .012f, r.yMin), new Vector3(r.xMax, .012f, r.yMax), new Vector3(r.xMin, .012f, r.yMax), soilDark, Vector3.up);
            foreach (float x in ridgesX)
            {
                var ridge = new List<Vector3>();
                for (float z = r.yMin + .35f; z <= r.yMax - .35f + .01f; z += (r.height - .7f) / 8f) ridge.Add(new Vector3(x + Range(rng, -.03f, .03f), .03f, z));
                s.Tube(ridge.ToArray(), t => .21f, 6, t => soil, true);
            }
            return s.Build("Vale terrace field soil");
        }

        /// <summary>The gardens (FolkGarden) in the dressing: beds along the ridges, what each grows, a day's hours from its
        /// keeper's day; the gardens kept from the hoe and the hammer (they are the villagers'). The terrace field's soil.</summary>
        static string BuildValeGardens(Transform dressing, List<Bounds> keep)
        {
            Transform old = dressing.Find("Gardens");
            if (old) Object.DestroyImmediate(old.gameObject);
            Transform group = Node("Gardens", Vector3.zero, dressing);
            var catalog = AssetDatabase.LoadAssetAtPath<CropCatalog>(CatalogPath);
            var said = new List<string>();
            foreach (ValeGardenPlan g in ValeGardenPlans())
            {
                if (g.alongZ)
                {
                    // The terrace field's soil, ridged for its rows (it was sown with young plants that never grew).
                    Transform field = dressing.Find("Terrace field");
                    Mesh soil = SaveMesh("Vale terrace field", ValeFieldSoil(g.rect, g.lines, 9711));
                    if (field) field.GetComponent<MeshFilter>().sharedMesh = soil;
                    else NoShadow(MeshObject("Terrace field", soil, new Vector3(0f, g.level, 0f), Vector3.one, CraftMat, dressing));
                }
                var garden = Node(g.name, Flat3(g.rect.center, g.alongZ ? g.level : ValeHeight(g.rect.center.x, g.rect.center.y)), group).gameObject.AddComponent<FolkGarden>();
                garden.catalog = catalog; garden.keeper = g.keeper; garden.crops = g.crops;
                // The tiles' plants (two a side, .56 m apart at their own size) as far apart within a tile as between tiles.
                garden.plantScale = Mathf.Clamp((g.tileTo - g.tileFrom) / Mathf.Max(1, g.tiles - 1) / 1.12f, 1f, 1.4f);
                garden.leaves = palette[FoliageMat]; garden.produce = palette[CraftMat];
                var beds = new List<FolkGarden.Bed>();
                for (int b = 0; b < g.lines.Length; b++)
                {
                    float line = g.lines[b];
                    Vector3 At(float along)
                    {
                        Vector2 p = g.alongZ ? new Vector2(line, along) : new Vector2(along, line);
                        return Flat3(p, g.alongZ ? g.level + .2f : ValeHeight(p.x, p.y));
                    }
                    // Its keeper stands in the furrow either side, but where that is within a body's room of the fence.
                    float lo = (g.alongZ ? g.rect.xMin : g.rect.yMin), hi = (g.alongZ ? g.rect.xMax : g.rect.yMax);
                    int sides = (line - .5f - lo >= .45f ? 1 : 0) | (hi - (line + .5f) >= .45f ? 2 : 0);
                    // (Along z, the bed's "north" side is its west: FolkGarden.Stand measures sides from its line.)
                    if (g.alongZ) sides = (line + .5f <= hi - .45f ? 1 : 0) | (line - .5f >= lo + .45f ? 2 : 0);
                    beds.Add(new FolkGarden.Bed { from = At(g.tileFrom), to = At(g.tileTo), tiles = g.tiles, offset = b, sides = sides });
                }
                garden.beds = beds.ToArray();
                keep.Add(new Bounds(Flat3(g.rect.center, garden.transform.position.y + 1f), new Vector3(g.rect.width + .4f, 3f, g.rect.height + .4f)));
                EditorUtility.SetDirty(garden);
                said.Add(g.name + " (" + g.keeper + ": " + garden.beds.Length + " beds of " + g.tiles + ")");
            }
            return "Gardens: " + string.Join(", ", said);
        }

        /// <summary>The gardens' places for the folk's days: just inside each gate (where its keeper comes to work), a second
        /// spot in the middle of the south-east garden and of the terrace field, and the customer's side of Lina's fruit stall
        /// (where Fern hands over her pick). Each off the beds, on open ground reached from the square.</summary>
        static void ValeGardenSpots(TownLife life, System.Action<string, Vector3, float> spot)
        {
            Vector3 Ground(Vector2 p) => Flat3(p, ValeHeight(p.x, p.y));
            Vector3 square = Ground(new Vector2(0f, -3.6f));
            bool Open(Vector2 p) { Vector3 q = Ground(p); return life.Walkable(q) && Solidity.Room(q, .28f, 1.5f) && life.Reachable(square, q); }
            bool OffBeds(ValeGardenPlan g, Vector2 p)
            {
                foreach (float line in g.lines)
                {
                    float across = g.alongZ ? p.x - line : p.y - line, along = g.alongZ ? p.y : p.x;
                    if (Mathf.Abs(across) < .3f && along > g.tileFrom - .45f && along < g.tileTo + .45f) return false;
                }
                return true;
            }
            var gates = ValeFenceGates();
            ValeGardenPlan[] plans = ValeGardenPlans();
            var inside = new Dictionary<string, Vector2>();
            foreach (ValeGardenPlan g in plans)
            {
                var (_, gate, inward) = System.Array.Find(gates, x => x.rect == g.rect);
                Vector2 side = new Vector2(inward.y, -inward.x), best = gate + inward * .8f;
                bool found = false;
                foreach (float d in new[]{ .8f, 1f, .6f, 1.25f, 1.5f })
                    foreach (float s in new[]{ 0f, .5f, -.5f, .25f, -.25f, 1f, -1f })
                    {
                        Vector2 p = gate + inward * d + side * s;
                        if (found || !OffBeds(g, p) || !Open(p)) continue;
                        best = p; found = true;
                    }
                inside[g.name] = best;
                spot(g.spot, Ground(best), Mathf.Atan2(inward.x, inward.y) * Mathf.Rad2Deg);
            }
            Vector2 Middle(Vector2 p, string garden) => Open(p) ? p : inside[garden];
            spot("garden b", Ground(Middle(new Vector2(ValeGardenSE.center.x + .5f, ValeGardenSE.yMin + 3.5f), "Kitchen garden")), 0f);
            spot("field b", Ground(Middle(new Vector2(ValeFieldsNE.xMin + 2.5f, ValeFieldsNE.center.y), "Terrace field")), 90f);
            // Before the fruit stall, between it and the well, on open ground reached from the square.
            float deg = System.Array.Find(ValeKitStalls, k => k.what == "fruit").deg;
            Vector2 stall = ValeRingAt(deg, 4.25f), before = ValeRingAt(deg, 2.8f);
            for (float r = 3.1f; r >= 2.1f; r -= .1f) if (Open(ValeRingAt(deg, r))) { before = ValeRingAt(deg, r); break; }
            spot("deliver fruit", Ground(before), Mathf.Atan2(stall.x - before.x, stall.y - before.y) * Mathf.Rad2Deg);
        }

        /// <summary>Each garden to its keeper: their basket (woven, a handle, hung from the left hand), their garden, its
        /// hours from their day, and where at the market its pick lies (the stall's counter top, found by dropping rays on it).</summary>
        static string ValeGardenKeepers(TownLife life, Transform folkGroup)
        {
            var notes = new List<string>();
            Mesh basketMesh = PropMesh("Vale harvest basket", () =>
            {
                var s = Crafted(9731);
                Kit(s, Matrix4x4.identity, 9731, () =>
                {
                    FBasket(Vector3.zero, .15f, .16f, FP.Straw);
                    FCurve(new[]{ new Vector3(-.145f, .15f, 0f), new Vector3(-.1f, .3f, 0f), new Vector3(.1f, .3f, 0f), new Vector3(.145f, .15f, 0f) }, .014f, FP.Hay);
                });
                return s.Build("Vale harvest basket");
            });
            var folkById = new Dictionary<string, Townsfolk>();
            foreach (Townsfolk f in folkGroup.GetComponentsInChildren<Townsfolk>(true)) folkById[f.id] = f;
            foreach (FolkGarden garden in parent.GetComponentsInChildren<FolkGarden>(true))
            {
                ValeGardenPlan plan = System.Array.Find(ValeGardenPlans(), g => g.name == garden.name);
                if (plan == null || !folkById.TryGetValue(plan.keeper, out Townsfolk keeper)) { notes.Add(garden.name + ": NO KEEPER"); continue; }
                keeper.garden = garden;
                // The basket: a child of theirs, put under the hand each frame (Townsfolk.LateUpdate), hidden until it is carried.
                Transform basket = keeper.transform.Find("Held basket");
                if (!basket) basket = NoShadow(MeshObject("Held basket", basketMesh, Vector3.zero, Vector3.one, CraftMat, keeper.transform)).transform;
                basket.GetComponent<MeshFilter>().sharedMesh = basketMesh;
                basket.gameObject.SetActive(false);
                keeper.basket = basket;
                keeper.basketHand = keeper.animator ? Bone(keeper.animator.gameObject, "handslot.l") : null;
                keeper.basketDrop = .3f;
                // The garden's hours from the keeper's day: picked by the time they leave for market, at the market by the
                // time they leave it, sown again by the time they leave the garden after.
                TownStop[] day = keeper.day;
                int pick = System.Array.FindIndex(day, s => s.act == TownActivity.Garden);
                int sell = pick < 0 ? -1 : System.Array.FindIndex(day, pick, s => s.act == TownActivity.Sell);
                int sow = sell < 0 ? -1 : System.Array.FindIndex(day, sell, s => s.act == TownActivity.Garden);
                if (pick < 0 || sell < 0 || sow < 0) { notes.Add(garden.name + ": " + plan.keeper + "'s day has no pick, sale and sowing"); continue; }
                // An hour's grace after each: the keeper finishes what they are doing before going on (Townsfolk.Unfinished), and
                // the clock only does what is left when time jumps.
                float After(int i) => (i + 1 < day.Length ? day[i + 1].hour : day[0].hour + 24f) + 1f;
                garden.pickedBy = day[sell].hour + 1f; garden.deliveredBy = After(sell); garden.sownBy = After(sow); garden.soldBy = 18f;
                // Each side of each bed is stood on only where the ground is open beside every one of its plants (a furrow
                // against the fence may not be).
                FolkGarden.Bed[] beds = garden.beds;
                for (int b = 0; b < beds.Length; b++)
                {
                    foreach (int side in new[]{ -1, 1 })
                    {
                        int bit = side < 0 ? 1 : 2;
                        if ((beds[b].sides & bit) == 0) continue;
                        for (int t = 0; t < beds[b].tiles; t++)
                        {
                            garden.Stand(b, t, side, out Vector3 at, out _);
                            at.y = ValeHeight(at.x, at.z);
                            if (!life.Walkable(at) || !Solidity.Room(at, .25f, 1.5f)) { beds[b].sides &= ~bit; break; }
                        }
                    }
                    if (beds[b].sides == 0) notes.Add(garden.name + " bed " + b + ": NO WAY to stand beside it");
                }
                garden.beds = beds;
                // Where its pick lies for sale: in the produce crate beside a kit stall, on the camera's side (the kit stall's
                // counter is under its sloping board, out of the high view); on the counter of the seed stall, which faces it.
                Transform stall = FindDeep(parent, plan.stall);
                int seller = life.Spot(plan.seller);
                string how = "";
                if (stall) foreach (Transform t in stall.parent.GetComponentsInChildren<Transform>(true)) if (t && t.name == "Garden pick") Object.DestroyImmediate(t.gameObject);
                if (!stall || seller < 0) garden.market = null;
                else if (stall.name.StartsWith("Village market stall")) { garden.market = ValeCounter(stall, life.spots[seller].at, out how); garden.heapArea = new Vector2(.55f, .22f); garden.heap = 8; }
                else { garden.market = ValeStallCrate(stall, out how, out Vector2 room); garden.heapArea = room; garden.heap = 7; }
                if (!garden.market) notes.Add(garden.name + ": no counter at " + plan.stall);
                else notes.Add(garden.name + " → " + plan.stall + " (" + how + "), picked by " + garden.pickedBy.ToString("0.0") + ", sold by "
                    + garden.deliveredBy.ToString("0.0") + ", sown by " + garden.sownBy.ToString("0.0"));
                EditorUtility.SetDirty(garden); EditorUtility.SetDirty(keeper);
            }
            return "Keepers: " + string.Join("; ", notes);
        }
        /// <summary>The produce crate beside a kit stall on the camera's side (it stands to the south-east), made the kit's
        /// empty crate (the same size, so nothing about what stands where changes) with a place inside its floor for the pick.</summary>
        static Transform ValeStallCrate(Transform stall, out string how, out Vector2 room)
        {
            how = "no crate beside it"; room = new Vector2(.5f, .25f);
            Vector3 cameraSide = new Vector3(1f, 0f, -1f).normalized;
            Transform crate = null; float best = float.MinValue;
            foreach (Transform t in stall.parent)
            {
                if (!t.name.StartsWith("FarmCrate_") || (t.position - stall.position).sqrMagnitude > 2.4f * 2.4f) continue;
                float toward = Vector3.Dot(t.position - stall.position, cameraSide);
                if (toward > best) { best = toward; crate = t; }
            }
            if (!crate) return null;
            Mesh empty = KitPropMesh("FarmCrate_Empty", out string[] materials);
            crate.GetComponent<MeshFilter>().sharedMesh = empty;
            crate.GetComponent<MeshRenderer>().sharedMaterials = System.Array.ConvertAll(materials, KitPropMaterial);
            crate.name = "FarmCrate_Empty (the garden's pick)";
            // Its floor: a ray dropped into it on its own mesh.
            var probe = crate.gameObject.AddComponent<MeshCollider>(); probe.sharedMesh = empty;
            Physics.SyncTransforms();
            float floor = .04f;
            if (probe.Raycast(new Ray(crate.position + Vector3.up * 2f, Vector3.down), out RaycastHit hit, 3f)) floor = hit.point.y - crate.position.y;
            Object.DestroyImmediate(probe);
            var anchor = new GameObject("Garden pick").transform;
            anchor.SetParent(crate, false);
            anchor.localPosition = new Vector3(empty.bounds.center.x, floor + .005f, empty.bounds.center.z);
            room = new Vector2(Mathf.Max(.2f, empty.bounds.size.x - .14f), Mathf.Max(.15f, empty.bounds.size.z - .12f));
            how = "in the crate beside it, its floor " + floor.ToString("0.00") + " m up, " + room.x.ToString("0.00") + " x " + room.y.ToString("0.00") + " m";
            return anchor;
        }
        static Transform FindDeep(Transform root, string name)
        {
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true)) if (t.name == name) return t;
            return null;
        }
        /// <summary>Where a stall's pick lies: on the counter's top, a little in from its front edge (the front faces away
        /// from the seller), found by dropping rays on the stall's own meshes. A child of the stall, +z to its front.</summary>
        static Transform ValeCounter(Transform stall, Vector3 seller, out string how)
        {
            Transform old = stall.Find("Garden pick");
            if (old) Object.DestroyImmediate(old.gameObject);
            var temporary = new List<MeshCollider>();
            Bounds size = new Bounds(stall.position, Vector3.zero);
            foreach (MeshFilter f in stall.GetComponentsInChildren<MeshFilter>())
            {
                if (!f.sharedMesh) continue;
                var c = f.gameObject.AddComponent<MeshCollider>(); c.sharedMesh = f.sharedMesh; temporary.Add(c);
                Renderer r = f.GetComponent<Renderer>(); if (r) size.Encapsulate(r.bounds);
            }
            Physics.SyncTransforms();
            Vector3 centre = new Vector3(size.center.x, stall.position.y, size.center.z), front = centre - seller; front.y = 0f;
            front = front.sqrMagnitude > .01f ? front.normalized : stall.forward;
            Vector3 side = Vector3.Cross(Vector3.up, front);
            // Each ray steps down through the stall surface by surface (a collider gives one hit a ray, and a kit stall is one
            // mesh: its canopy first), keeping the level ones at counter height.
            var hits = new List<(float along, float y)>();
            int surfaces = 0;
            for (float a = -1.4f; a <= 1.4f; a += .05f)
                foreach (float x in new[]{ -.3f, 0f, .3f })
                    foreach (MeshCollider c in temporary)
                    {
                        Vector3 from = centre + front * a + side * x + Vector3.up * 3.5f;
                        for (int n = 0; n < 8 && c.Raycast(new Ray(from, Vector3.down), out RaycastHit hit, from.y - centre.y + .5f); n++)
                        {
                            surfaces++;
                            float up = hit.point.y - centre.y;
                            if (up > .45f && up < 1.4f && hit.normal.y > .7f) hits.Add((a, up));
                            from = hit.point + Vector3.down * .02f;
                        }
                    }
            foreach (MeshCollider c in temporary) Object.DestroyImmediate(c);
            Physics.SyncTransforms();
            var anchor = new GameObject("Garden pick").transform;
            anchor.SetParent(stall, true);
            if (hits.Count == 0)
            {
                how = "no counter found among " + surfaces + " surfaces: at its front, a metre up";
                anchor.SetPositionAndRotation(centre + front * .5f + Vector3.up * .95f, Quaternion.LookRotation(front));
                return anchor;
            }
            // The counter: the height most of the hits share; its front edge the furthest of them toward the front.
            hits.Sort((p, q) => q.y.CompareTo(p.y));
            float top = hits[0].y; int most = 0;
            foreach (var (_, y) in hits) { int n = hits.FindAll(h => Mathf.Abs(h.y - y) < .03f).Count; if (n > most) { most = n; top = y; } }
            float edge = float.MinValue;
            foreach (var (a, y) in hits) if (Mathf.Abs(y - top) < .03f) edge = Mathf.Max(edge, a);
            anchor.SetPositionAndRotation(centre + front * (edge - .2f) + Vector3.up * (top + .005f), Quaternion.LookRotation(front));
            how = "counter " + top.ToString("0.00") + " m up, " + most + " rays";
            return anchor;
        }

        /// <summary>The gardens alone, in the scene as it is: their beds and soil, their keepers' places, days and baskets,
        /// the stalls' counters, the gardens kept from the hoe and the hammer; then every keeper's way checked (each part of
        /// their day reached from the one before, every bed's plant reached straight from the keeper's place inside its gate).</summary>
        [MenuItem("CozyQuest/Vale gardens (crops, keepers, market)")]
        public static void ValeGardensMenu()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            void Fail(string why) { File.WriteAllText("Library/CozyQuestGardens.result", "FAIL: " + why + "\n"); Debug.LogError("CozyQuest: " + why); }
            Scene scene = SceneManager.GetActiveScene();
            if (scene.path != "Assets/Scenes/SampleScene.unity") scene = EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity");
            parent = GameObject.Find("Willowmere Village")?.transform;
            Transform vale = parent ? parent.Find(ValeGroup) : null;
            Transform dressing = vale ? vale.Find("Dressing") : null;
            TownLife life = vale ? vale.GetComponentInChildren<TownLife>(true) : null;
            if (!dressing || !life) { Fail("no vale village (its dressing and life) in the scene"); return; }
            LoadPalette();
            foreach (string name in new[]{ FoliageMat, CraftMat })
                if (!palette.ContainsKey(name) || !palette[name]) palette[name] = AssetDatabase.LoadAssetAtPath<Material>(Root + "/Materials/" + name + ".mat");
            valeLevels = null; valeLanes = null; valeRiverLine = null; valeSteps = null; propMeshes.Clear();
            var report = new StringBuilder();
            try
            {
                var keep = new List<Bounds>();
                report.AppendLine(BuildValeGardens(dressing, keep));
                // Kept from the hoe and the hammer: added to what is already kept (the vale build's list).
                var belt = Object.FindAnyObjectByType<PlayerToolbelt>();
                MeadowFarming field = belt && belt.field ? belt.field : Object.FindAnyObjectByType<MeadowFarming>();
                BuildWorld world = Object.FindAnyObjectByType<BuildWorld>();
                List<Bounds> Merge(Bounds[] had)
                {
                    var list = new List<Bounds>(had ?? new Bounds[0]);
                    foreach (Bounds b in keep) if (!list.Exists(x => (x.center - b.center).sqrMagnitude < .01f && (x.size - b.size).sqrMagnitude < .01f)) list.Add(b);
                    return list;
                }
                if (field) { field.protectedGround = Merge(field.protectedGround).ToArray(); EditorUtility.SetDirty(field); }
                if (world) { world.keepClear = Merge(world.keepClear).ToArray(); EditorUtility.SetDirty(world); }
                // The far bank's beds open to the greenhouse now, and the people's ground is laid again for it.
                report.AppendLine(ValeBedsFence(dressing));
                report.AppendLine("Walk: " + BakeValeWalk(life));
                // The places: replaced where they were, added after the others (the days keep places by number).
                var spots = new List<TownSpot>(life.spots);
                ValeGardenSpots(life, (name, at, yaw) =>
                {
                    int i = spots.FindIndex(s => s.name == name);
                    var spot = new TownSpot { name = name, at = at, yaw = yaw, node = -1 };
                    if (i >= 0) spots[i] = spot; else spots.Add(spot);
                });
                life.spots = spots.ToArray();
                EditorUtility.SetDirty(life);
                // The keepers' days (and Wren's home) as the cast has them now.
                int P(string name) { int i = life.Spot(name); if (i < 0) throw new System.Exception("the vale has no place called " + name); return i; }
                Transform folkGroup = life.transform.Find("Townsfolk") ?? life.transform;
                var castDays = new Dictionary<string, TownStop[]>();
                foreach (Folk f in ValeFolkCast(P)) castDays[f.id] = f.day;
                foreach (Townsfolk t in folkGroup.GetComponentsInChildren<Townsfolk>(true))
                    if (t.id == "fern" || t.id == "otto" || t.id == "wren") { t.day = castDays[t.id]; EditorUtility.SetDirty(t); }
                report.AppendLine(ValeGardenKeepers(life, folkGroup));
                report.AppendLine(ValeGardenWays(life, folkGroup));
                report.AppendLine(ValeEveryWay(life));
            }
            catch (System.Exception e) { Fail(e.ToString()); return; }
            EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene); AssetDatabase.SaveAssets();
            File.WriteAllText("Library/CozyQuestGardens.txt", report.ToString());
            bool cut = report.ToString().Contains("NO WAY") || report.ToString().Contains("NO KEEPER") || report.ToString().Contains("no counter");
            File.WriteAllText("Library/CozyQuestGardens.result", (cut ? "FAIL: " : "PASS: ") + report + "\n");
            Debug.Log("CozyQuest: the vale's gardens are planted.\n" + report);
        }

        /// <summary>The far bank beds' fence again, its gate now to the north (it opened onto the river's wall): the old
        /// pieces and their stops taken away, and any solid box left standing in the new gateway.</summary>
        static string ValeBedsFence(Transform dressing)
        {
            Transform fences = dressing.Find("Fences");
            if (!fences) return "Fence: NO WAY (no fences in the dressing)";
            Rect r = ValeBedsSW, near = new Rect(r.x - .3f, r.y - .3f, r.width + .6f, r.height + .6f);
            var old = new List<GameObject>();
            foreach (Transform t in fences)
            {
                Renderer look = t.GetComponent<Renderer>();
                Vector3 c = look ? look.bounds.center : t.position;
                if (near.Contains(new Vector2(c.x, c.z))) old.Add(t.gameObject);
            }
            foreach (GameObject g in old) Object.DestroyImmediate(g);
            int before = fences.childCount;
            Vector2 gate = ValeFenceGates()[1].gate;
            ValeFenceRect(ValeBedsSW, fences, gate);
            ValeBlockersOnly(fences);
            int cleared = 0;
            Transform solid = parent.Find(SolidGroup);
            if (solid)
                foreach (BoxCollider box in solid.GetComponentsInChildren<BoxCollider>(true))
                {
                    Bounds b = box.bounds;
                    if (b.min.x < gate.x + .8f && b.max.x > gate.x - .8f && b.min.z < gate.y + .4f && b.max.z > gate.y - .4f) { Object.DestroyImmediate(box.gameObject); cleared++; }
                }
            Physics.SyncTransforms();
            return "Fence: the far bank beds' " + old.Count + " pieces made again with the gate to the greenhouse (" + (fences.childCount - before) + " pieces"
                + (cleared > 0 ? ", " + cleared + " solid boxes cleared from the gateway" : "") + ")";
        }
        /// <summary>Every place walked to from every other and from the square, on the ground as laid now.</summary>
        static string ValeEveryWay(TownLife life)
        {
            var cut = new List<string>(); var path = new List<Vector3>(); float longest = 0f;
            var froms = new List<(string name, Vector3 at)> { ("the square", Flat3(new Vector2(0f, -3.6f), ValeHeight(0f, -3.6f))) };
            foreach (TownSpot s in life.spots) froms.Add((s.name, s.at));
            for (int i = 0; i < life.spots.Length; i++)
                foreach (var (name, at) in froms)
                {
                    float length = life.Route(at, i, path);
                    if (length < 0f) cut.Add(name + " to " + life.spots[i].name); else longest = Mathf.Max(longest, length);
                }
            return cut.Count == 0 ? "Every way: each of the " + life.spots.Length + " places walked to from every other and from the square (longest " + longest.ToString("0") + " m)"
                : "Every way: NO WAY " + cut.Count + ": " + string.Join(", ", cut.GetRange(0, Mathf.Min(30, cut.Count)));
        }
        /// <summary>Every keeper's way: each part of their day reached from where the part before leaves them, and inside
        /// each garden every plant's furrow walked to straight from the place by the gate and from every other plant's.</summary>
        static string ValeGardenWays(TownLife life, Transform folkGroup)
        {
            var notes = new List<string>(); var cut = new List<string>();
            var path = new List<Vector3>();
            foreach (Townsfolk t in folkGroup.GetComponentsInChildren<Townsfolk>(true))
            {
                if (!t.garden) continue;
                float walked = 0f, longest = 0f;
                for (int i = 0; i < t.day.Length; i++)
                {
                    TownSpot from = life.spots[t.day[(i + t.day.Length - 1) % t.day.Length].spot];
                    float length = life.Route(from.at, t.day[i].spot, path);
                    if (length < 0f) cut.Add(t.id + ": " + from.name + " to " + life.spots[t.day[i].spot].name);
                    else { walked += length; longest = Mathf.Max(longest, length); }
                }
                // Inside the garden: every plant has a furrow place beside it on open ground, reached from the place by the gate
                // one straight walk after another (the keeper goes from plant to plant, the nearest they can walk to first).
                FolkGarden g = t.garden;
                TownSpot gate = life.spots[life.Spot(System.Array.Find(ValeGardenPlans(), p => p.keeper == t.id).spot)];
                var stands = new List<(int bed, int tile, Vector3 at)>();
                int shut = 0, cramped = 0;
                for (int b = 0; b < g.beds.Length; b++)
                    for (int k = 0; k < g.beds[b].tiles; k++)
                        foreach (int side in new[]{ -1, 1 })
                        {
                            if (!g.Stand(b, k, side, out Vector3 at, out _)) continue;
                            at.y = ValeHeight(at.x, at.z);
                            if (!life.Walkable(at)) { shut++; continue; }
                            if (!Solidity.Room(at, .25f, 1.5f)) { cramped++; continue; }
                            stands.Add((b, k, at));
                        }
                var reached = new bool[stands.Count]; var queue = new Queue<int>();
                for (int i = 0; i < stands.Count; i++) if (life.Straight(gate.at, stands[i].at, false, .25f, t.height)) { reached[i] = true; queue.Enqueue(i); }
                int first = queue.Count;
                while (queue.Count > 0)
                {
                    int i = queue.Dequeue();
                    for (int j = 0; j < stands.Count; j++)
                        if (!reached[j] && life.Straight(stands[i].at, stands[j].at, false, .25f, t.height)) { reached[j] = true; queue.Enqueue(j); }
                }
                var lostTiles = new List<string>();
                for (int b = 0; b < g.beds.Length; b++)
                    for (int k = 0; k < g.beds[b].tiles; k++)
                    {
                        bool any = false;
                        for (int i = 0; i < stands.Count; i++) if (stands[i].bed == b && stands[i].tile == k && reached[i]) any = true;
                        if (!any) lostTiles.Add(b + "/" + k);
                    }
                int unreached = System.Array.FindAll(reached, x => !x).Length;
                if (lostTiles.Count > 0) cut.Add(t.id + ": plants (bed/tile) " + string.Join(" ", lostTiles) + " of " + g.name + " not reached from its gate");
                notes.Add(t.id + " (" + g.name + "): their day " + walked.ToString("0") + " m walked (longest " + longest.ToString("0") + " m, "
                    + (longest / t.pace * VillageClock.MinutesPerSecond).ToString("0") + " village minutes); " + stands.Count + " furrow places open (" + shut + " not walkable, "
                    + cramped + " cramped), " + first + " straight from the gate, " + (stands.Count - unreached) + " reached");
            }
            return "Ways: " + string.Join("; ", notes) + (cut.Count == 0 ? "" : "; NO WAY: " + string.Join(", ", cut));
        }
    }
}
