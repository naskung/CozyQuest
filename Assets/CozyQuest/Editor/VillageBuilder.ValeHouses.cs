using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;
using static CozyQuest.Editor.Sculpt;

namespace CozyQuest.Editor
{
    // ---- The vale's houses (VillageBuilder.Vale.cs), modelled in the picture's way: a stone plinth, cream plaster in a dark
    // timber frame with braces, an upper storey jettied out over the lower, windows with frames, shutters and flower boxes,
    // a plank door under a small tiled porch roof, a steep gabled roof laid tile by tile in several clay tones over a dark
    // sheet with a rounded ridge, dormers with their own little roofs, a stone chimney that smokes, vines up a corner and a
    // striped awning over a window. Each is one mesh, square to the world, put together when it loads (TownModels) so its
    // windows light up of an evening. The home has a real doorway, a room inside with the bed, and walls to walk round; the
    // others are solid. The same models are the hammer's house plans (VillageBuilder.ValeBuild.cs).
    public static partial class VillageBuilder
    {
        enum ValeRoof { Clay, Slate, Thatch, Shingle }
        sealed class ValeHouse
        {
            public string id;
            /// <summary>Where it stands, picture space; its front faces yaw (0 south, -90 east).</summary>
            public float u, v, yaw;
            /// <summary>Across its front and front to back, metres; a storey's height; how high its floor stands.</summary>
            public float w, d, storey = 2.7f, plinth = .5f, doorX;
            public int storeys = 2, dormers = 1, seed;
            public bool home, awning, vines = true, porch = true;
            public float chimneyX = 1.6f;
            public Color plaster = ArtPalette.Plaster;
            /// <summary>What makes each house its own (Manas: "make each house different"): what the roof is laid with, a
            /// ground storey of stone, walls clad in boards, the frame's timber, the roof's pitch in degrees.</summary>
            public ValeRoof roof = ValeRoof.Clay;
            public bool stoneGround, boards;
            public Color timber = ArtPalette.Timber;
            public float pitch = 50f;
            /// <summary>A hamlet's house in the wide lands (VillageBuilder.WideLandsHamlets.cs): what its rooms hold (home, fisher,
            /// miner, woodcutter, trader); and whether it is an abandoned house: no roof, no door, its rooms overturned.</summary>
            public string furnish;
            public bool ruin;
            public Vector2 At => VW(u, v);
            /// <summary>The half size of the box round its footprint in the world (turned with it, at any angle).</summary>
            public Vector2 Half
            {
                get
                {
                    float c = Mathf.Abs(Mathf.Cos(yaw * Mathf.Deg2Rad)), sn = Mathf.Abs(Mathf.Sin(yaw * Mathf.Deg2Rad));
                    return new Vector2(c * w * .5f + sn * d * .5f, sn * w * .5f + c * d * .5f);
                }
            }
            /// <summary>A point given in its own frame (x across its front, z towards its back), in the world.</summary>
            public Vector2 Local(float x, float z)
            {
                Vector3 p = Quaternion.Euler(0f, yaw, 0f) * new Vector3(x, 0f, z);
                return At + new Vector2(p.x, p.z);
            }
        }
        static ValeHouse[] valeHouses;
        static ValeHouse[] ValeHouses => valeHouses ??= new[]
        {
            // Footprints on the Medieval Village MegaKit's 2 m grid, storeys its 3.12 m, doors on a whole cell (VillageBuilder.ValeKit.cs).
            new ValeHouse { id = "Vale home", u = -1f, v = 13.4f, yaw = 0f, w = 10f, d = 6f, storey = KitStorey, plinth = .02f, dormers = 2, home = true, awning = true, doorX = -2f, chimneyX = 2.6f, seed = 9501 },
            // Slate and stone: a blue-grey slate roof, steeper, over a ground storey of stone and a timbered upper one.
            new ValeHouse { id = "West house", u = -14.2f, v = 3.5f, yaw = -90f, w = 8f, d = 6f, storey = KitStorey, plinth = .5f, dormers = 1, doorX = 1f, chimneyX = -2.4f, seed = 9502, plaster = Hex("EED7AC"),
                roof = ValeRoof.Slate, stoneGround = true, pitch = 55f },
            // A thatched cottage: one storey under a deep golden thatch, white walls in a light oak frame.
            new ValeHouse { id = "East house", u = 14.5f, v = 0f, yaw = 0f, w = 8f, d = 6f, plinth = .45f, storeys = 1, storey = KitStorey, dormers = 0, doorX = 1f, chimneyX = -2.2f, seed = 9503,
                plaster = Hex("F6EEDC"), roof = ValeRoof.Thatch, timber = Mix(ArtPalette.Oak, ArtPalette.Timber, .35f), pitch = 52f },
            // The mill is turned square to the picture (-45°), its east side along the upland stream, so its wheel stands in the
            // water (set square to the world, the stream ran past it on the slant and the wheel stood on the grass).
            new ValeHouse { id = "Watermill", u = ValeStreamU(14.8f) - 1.4f - 3f, v = 14.8f, yaw = -45f, w = 6f, d = 4f, storeys = 1, storey = KitStorey, plinth = .5f, dormers = 0, doorX = -2f, chimneyX = -1.4f, seed = 9504, awning = false, plaster = Hex("E8D2A6"),
                roof = ValeRoof.Shingle, boards = true },
            // ---- The green's quarter (Manas, 2026-10-02: "make the village bigger, with more people"; VillageBuilder.ValeQuarter.cs),
            // past the east house: round a green with an oak, square to the picture (-45°, their fronts to the camera) but the
            // smithy, which faces the green across it (45°).
            // The inn: two storeys over the green, stone below, its rooms upstairs.
            new ValeHouse { id = "Inn", u = 41.5f, v = 10.2f, yaw = -45f, w = 10f, d = 6f, storey = KitStorey, plinth = .45f, dormers = 0, doorX = 0f, chimneyX = 3f, seed = 9505,
                plaster = Hex("F1DDB4"), roof = ValeRoof.Clay, stoneGround = true },
            // The shop: one storey of boards under slate, on the lane into the green.
            new ValeHouse { id = "Store", u = 30.5f, v = 3.6f, yaw = -45f, w = 6f, d = 6f, storeys = 1, storey = KitStorey, plinth = .4f, dormers = 0, doorX = 0f, chimneyX = -1.4f, seed = 9506,
                roof = ValeRoof.Slate, boards = true },
            // The smithy: low and stone-built, its door to the green, its anvil and forge before it.
            new ValeHouse { id = "Smithy", u = 51f, v = -1f, yaw = 45f, w = 6f, d = 4f, storeys = 1, storey = KitStorey, plinth = .3f, dormers = 0, doorX = 0f, chimneyX = 1.6f, seed = 9507,
                roof = ValeRoof.Shingle, stoneGround = true, vines = false },
            // The bakery: one storey, warm plaster and clay tiles, its stall by the door.
            new ValeHouse { id = "Bakery", u = 48.5f, v = -11f, yaw = -45f, w = 8f, d = 6f, storeys = 1, storey = KitStorey, plinth = .4f, dormers = 0, doorX = -1f, chimneyX = 2.2f, seed = 9508,
                plaster = Hex("F3E2C2"), roof = ValeRoof.Clay },
            // The flower seller's cottage: small and thatched, planters round it.
            new ValeHouse { id = "Flower cottage", u = 36.5f, v = -14f, yaw = -45f, w = 6f, d = 4f, storeys = 1, storey = KitStorey, plinth = .3f, dormers = 0, doorX = 0f, chimneyX = -1.4f, seed = 9509,
                plaster = Hex("F6E9E0"), roof = ValeRoof.Thatch, timber = Mix(ArtPalette.Oak, ArtPalette.Timber, .35f) },
            // A family's house up the lane beyond the inn: two storeys, slate, the children's beds upstairs.
            new ValeHouse { id = "Lane house", u = 53f, v = 12.5f, yaw = -45f, w = 8f, d = 6f, storey = KitStorey, plinth = .45f, dormers = 0, doorX = 1f, chimneyX = -2.2f, seed = 9510,
                plaster = Hex("EEDDC0"), roof = ValeRoof.Slate },
            // ---- The craftsmen's workshops (Manas, 2026-10-02: "the smith in his smithy, the archer in a cabin; each trade
            // sells its own materials"): each sells at a stall before its door (VillageBuilder.Market.cs).
            // The tailor's, on the market street between the east house and the shop: plaster over a stone ground, slate.
            new ValeHouse { id = "Tailor shop", u = 23.5f, v = 2.8f, yaw = -45f, w = 6f, d = 4f, storeys = 1, storey = KitStorey, plinth = .3f, dormers = 0, doorX = -1f, chimneyX = 1.6f, seed = 9511,
                plaster = Hex("F2E4CF"), roof = ValeRoof.Slate },
            // The herbalist's, past the bakery: thatched, in a light frame, herbs round it.
            new ValeHouse { id = "Apothecary", u = 60f, v = -10f, yaw = -45f, w = 6f, d = 4f, storeys = 1, storey = KitStorey, plinth = .35f, dormers = 0, doorX = -1f, chimneyX = -1.6f, seed = 9512,
                plaster = Hex("E9E4CC"), roof = ValeRoof.Thatch, timber = Mix(ArtPalette.Oak, ArtPalette.Timber, .35f) },
            // The carpenter's, south by the woods: a long shed clad in boards under shingles, its lumber yard beside it.
            new ValeHouse { id = "Carpentry", u = 28f, v = -24f, yaw = -45f, w = 8f, d = 6f, storeys = 1, storey = KitStorey, plinth = .3f, dormers = 0, doorX = 1f, chimneyX = -2.4f, seed = 9513,
                roof = ValeRoof.Shingle, boards = true, vines = false },
            // The bowyer's cabin at the east edge, by the woods, boards and shingles, its archery range before it.
            new ValeHouse { id = "Bowyer cabin", u = 65f, v = 3.5f, yaw = -45f, w = 6f, d = 4f, storeys = 1, storey = KitStorey, plinth = .3f, dormers = 0, doorX = -1f, chimneyX = 1.6f, seed = 9514,
                roof = ValeRoof.Shingle, boards = true, timber = Mix(ArtPalette.Timber, Hex("4A3322"), .4f), vines = false },
        };
        /// <summary>Where the upland stream's middle is across the picture (u) at a height up it (v), from the river's line.</summary>
        static float ValeStreamU(float v)
        {
            List<Vector2> line = ValeRiverLine;
            int fall = Mathf.RoundToInt(ValeFallAlong * (line.Count - 1));
            float bestU = -21f, best = float.MaxValue;
            for (int i = 0; i < fall; i++)
            {
                Vector2 p = line[i];
                float pu = Vector2.Dot(p, new Vector2(ValeRight.x, ValeRight.z)), pv = Vector2.Dot(p, new Vector2(ValeUp.x, ValeUp.z));
                if (Mathf.Abs(pv - v) < best) { best = Mathf.Abs(pv - v); bestU = pu; }
            }
            return bestU;
        }
        static Vector3 ValeHouseBase(ValeHouse h) => Flat3(h.At, ValeLevelAt(h.At.x, h.At.y));
        static bool ValeUnderHouse(float x, float z, float margin)
        {
            foreach (ValeHouse h in ValeHouses)
            {
                // In its own frame, so a house turned at any angle (the mill) is measured by its walls, not a box round it.
                Vector3 rel = Quaternion.Euler(0f, -h.yaw, 0f) * new Vector3(x - h.At.x, 0f, z - h.At.y);
                if (Mathf.Abs(rel.x) < h.w * .5f + margin && Mathf.Abs(rel.z) < h.d * .5f + margin) return true;
            }
            return false;
        }

        static string BuildValeHouses(Transform root, List<Bounds> keep)
        {
            Transform group = Node("Houses", Vector3.zero, root);
            Material glow = ShaderMaterial("Window glow", "CozyQuest/Window glow"), puff = ShaderMaterial("Smoke puff", "CozyQuest/Smoke puff");
            Transform smoke = Node("Chimney smoke", Vector3.zero, group);
            int vertices = 0;
            foreach (ValeHouse h in ValeHouses) BuildKitHouse(h, ValeHouseBase(h), group, glow, puff, smoke, keep, ref vertices);
            return "Houses: " + ValeHouses.Length + " houses from the Medieval Village MegaKit (" + vertices + " points), each smoking, each with a door that opens and a roof that goes while the wanderer is in";
        }

        /// <summary>One house of the Medieval Village MegaKit standing at <paramref name="at"/>: its parts (what stays, the
        /// walls facing the camera, the upper storey, the roof), lit windows, stairs and an upper floor for two storeys, a door
        /// that opens with a lantern by it, its base and steps, chimney smoke, its inside (ValeInside) and its cutaway. The
        /// vale's houses and the wide lands' hamlets alike.</summary>
        static GameObject BuildKitHouse(ValeHouse h, Vector3 at, Transform group, Material glow, Material puff, Transform smoke, List<Bounds> keep, ref int vertices)
        {
            int points = 0;
            // Put together from the Medieval Village MegaKit, in its painted textures (VillageBuilder.ValeKit.cs), in parts:
            // what always stands is the house itself; the walls facing the camera and the storeys above with the roof go
            // while the wanderer is inside (HouseCutaway).
            Quaternion turn = Quaternion.Euler(0f, h.yaw, 0f);
            KitHouseParts kit = ValeKitHouse(h, Quaternion.Inverse(turn) * Vector3.ProjectOnPlane(DioramaOffset, Vector3.up).normalized);
            var go = new GameObject(h.id, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(group, false);
            go.transform.SetPositionAndRotation(at, turn);
            var shell = new List<Renderer>();
            List<Renderer> made = null;
            void Dress(GameObject part, KitBuilder parts, string asset, bool goes)
            {
                made = new List<Renderer> { part.GetComponent<MeshRenderer>() };
                Mesh mesh = SaveMesh(asset, parts.Build(asset + " (kit)", out string[] kitMaterials));
                points += mesh.vertexCount;
                part.GetComponent<MeshFilter>().sharedMesh = mesh;
                var looks = new Material[kitMaterials.Length];
                for (int m = 0; m < looks.Length; m++) looks[m] = KitMaterialFor(kitMaterials[m], h);
                part.GetComponent<MeshRenderer>().sharedMaterials = looks;
                if (goes) shell.Add(part.GetComponent<MeshRenderer>());
                // Lamplight in its windows of an evening.
                Mesh litWindows = h.ruin ? null : parts.Glow(asset + " lit windows");
                if (!litWindows) return;
                var lit = new GameObject("Lit windows", typeof(MeshFilter), typeof(MeshRenderer));
                lit.transform.SetParent(part.transform, false);
                lit.GetComponent<MeshFilter>().sharedMesh = SaveMesh(asset + " lit windows", litWindows);
                var glowing = lit.GetComponent<MeshRenderer>(); glowing.sharedMaterial = glow; glowing.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                made.Add(glowing);
                if (goes) shell.Add(glowing);
            }
            Dress(go, kit.stays, h.id, false);
            // What goes, and when (HouseCutaway): downstairs everything above and in front goes; upstairs only the roof
            // and the upper walls facing the camera.
            var below = new List<Renderer>(); var above = new List<Renderer>(); var doorway = new List<Renderer>();
            foreach (var (name, parts, asset, low, high) in new[]{ ("Walls facing the camera", kit.front, h.id + " front", true, false),
                ("Upper storey", kit.upper, h.id + " upper", true, false), ("Upper storey facing the camera", kit.upperFront, h.id + " upper front", true, true),
                ("Upper floor", kit.upperFloor, h.id + " upper floor", true, false), ("Roof", kit.roof, h.id + " roof", true, true) })
            {
                // An abandoned house has lost its roof, its upper storey and the walls on the camera's side.
                if (parts.pieces == 0 || h.ruin && name != "Upper floor") continue;
                var part = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
                part.transform.SetParent(go.transform, false);
                Dress(part, parts, asset, true);
                if (low) below.AddRange(made);
                if (high) above.AddRange(made);
            }
            // The stairs up (a two-storey house): walked up on a ramp, solid beneath; the upper floor stood on round the
            // stairwell, with rails along the well's open sides.
            float stairTop = ValeStairTop(h);
            if (!float.IsNaN(stairTop))
            {
                var steps = new GameObject("Indoor steps", typeof(MeshFilter), typeof(MeshRenderer));
                steps.transform.SetParent(go.transform, false);
                Dress(steps, kit.stairs, h.id + " stairs", false);
                float y0 = h.plinth, yu = h.plinth + KitStorey, sz = ValeStairZ(h), foot = stairTop - StairRun;
                Vector3 low = new Vector3(foot, y0, sz), high = new Vector3(stairTop - .15f, yu, sz);
                var ramp = Node("Indoor steps ramp", (low + high) * .5f, go.transform);
                ramp.localRotation = Quaternion.LookRotation(high - low, Vector3.up);
                var rb = ramp.gameObject.AddComponent<BoxCollider>(); rb.size = new Vector3(StairWidth - .25f, .3f, (high - low).magnitude + .1f); rb.center = new Vector3(0f, -.15f, 0f);
                ramp.gameObject.AddComponent<RaisedGround>();
                // Beneath it, solid in steps (walked round downstairs, never under).
                for (float x = foot + .6f; x < stairTop - .1f; x += .5f)
                {
                    float under = Mathf.Lerp(y0, yu, (x - foot) / (stairTop - .15f - foot)) - .35f;
                    if (under - y0 < .15f) continue;
                    var block = Node("Under the stairs", new Vector3(x + .25f, (y0 + under) * .5f, sz), go.transform);
                    block.gameObject.AddComponent<BoxCollider>().size = new Vector3(.5f, under - y0, StairWidth - .1f);
                }
                int nxu = Mathf.Max(2, Mathf.RoundToInt(h.w / KitCell)), nzu = Mathf.Max(2, Mathf.RoundToInt(h.d / KitCell));
                float hwu = nxu * KitCell * .5f, hdu = nzu * KitCell * .5f;
                for (int i = 0; i < nxu; i++)
                    for (int k = 0; k < nzu; k++)
                    {
                        float x = -hwu + 1f + i * KitCell;
                        if (k == nzu - 1 && x > stairTop - 2f * KitCell && x < stairTop) continue;
                        var floor = Node("Upper floor", new Vector3(x, yu - .1f, -hdu + 1f + k * KitCell), go.transform);
                        floor.gameObject.AddComponent<BoxCollider>().size = new Vector3(KitCell, .2f, KitCell);
                        floor.gameObject.AddComponent<RaisedGround>();
                    }
                Node("Stairwell rail", new Vector3(stairTop - KitCell, yu + .55f, hdu - KitCell), go.transform).gameObject.AddComponent<BoxCollider>().size = new Vector3(2f * KitCell, 1.1f, .15f);
                Node("Stairwell rail", new Vector3(stairTop - 2f * KitCell, yu + .55f, hdu - KitCell * .5f), go.transform).gameObject.AddComponent<BoxCollider>().size = new Vector3(.15f, 1.1f, KitCell);
            }
            // The door: {Use} opens and shuts it (HingedDoor); shut, it stands in the way.
            if (kit.leaf.pieces > 0 && !h.ruin)
            {
                Transform door = Node("Door", kit.hinge, go.transform);
                door.localRotation = Quaternion.Euler(0f, kit.doorYaw, 0f);
                var reach = door.gameObject.AddComponent<SphereCollider>(); reach.isTrigger = true; reach.radius = 1.5f; reach.center = kit.leafBounds.center;
                Transform swing = Node("Door leaf", Vector3.zero, door);
                var leaf = new GameObject("Door", typeof(MeshFilter), typeof(MeshRenderer));
                leaf.transform.SetParent(swing, false);
                // The door itself stays while the wanderer is inside (Manas, 2026-10-02: "inside I can't find the door"),
                // and its frame stands in for the wall round it.
                Dress(leaf, kit.leaf, h.id + " door", false);
                if (kit.doorInFront && kit.doorway.pieces > 0)
                {
                    var frame = new GameObject("Doorway seen from inside", typeof(MeshFilter), typeof(MeshRenderer));
                    frame.transform.SetParent(go.transform, false);
                    Dress(frame, kit.doorway, h.id + " doorway", false);
                    foreach (Renderer r in made) r.enabled = false;
                    doorway.AddRange(made);
                }
                var shut = leaf.AddComponent<BoxCollider>(); shut.center = kit.leafBounds.center;
                shut.size = new Vector3(kit.leafBounds.size.x, kit.leafBounds.size.y, Mathf.Max(kit.leafBounds.size.z, .12f));
                var hinged = door.gameObject.AddComponent<HingedDoor>();
                hinged.leaf = swing; hinged.openAngle = 100f; hinged.openPrompt = "door.open"; hinged.shutPrompt = "door.close";
                // A lantern on the wall beside the door (the props kit's), lit of an evening.
                Quaternion facing = Quaternion.Euler(0f, kit.doorYaw, 0f);
                Vector3 lamp = kit.hinge + facing * new Vector3(kit.leafBounds.size.x + .55f, 1.75f, .78f);
                GameObject lantern = KitPropObject("Lantern_Wall", go.transform, lamp, kit.doorYaw, .8f);
                if (kit.doorInFront) { shell.Add(lantern.GetComponent<MeshRenderer>()); below.Add(lantern.GetComponent<MeshRenderer>()); }
                Glow(h.id + " door lamp", lamp + facing * new Vector3(0f, .1f, .35f), go.transform, 4.5f, .55f);
            }
            int nx = Mathf.Max(2, Mathf.RoundToInt(h.w / KitCell)), nz = Mathf.Max(2, Mathf.RoundToInt(h.d / KitCell));
            // Its stone base and the steps up to its door, where it stands raised.
            if (h.plinth > .1f) MeshObject("Base and steps", SaveMesh(h.id + " base", ValeKitBase(h)), Vector3.zero, Vector3.one, CraftMat, go.transform);
            if (!h.ruin) ChimneySmoke.Make(smoke, go.transform.TransformPoint(kit.chimneyTop), puff, ChimneySmoke.Fire.Home, (h.seed % 100) / 100f);
            float top = h.plinth + h.storey * h.storeys;
            below.AddRange(ValeInside(h, go.transform, top));
            // Downstairs (feet below 1.8 m over the floor) the house opens to its ground floor; upstairs (on the stairs'
            // upper half and above) to its upper floor.
            var cutaway = go.AddComponent<HouseCutaway>();
            cutaway.shell = shell.ToArray();
            cutaway.room = new Bounds(new Vector3(0f, h.plinth + 1.25f, 0f), new Vector3(nx * KitCell - .5f, 3.1f, nz * KitCell - .5f));
            cutaway.levels = !float.IsNaN(stairTop)
                ? new[]
                {
                    new HouseCutaway.Level { room = new Bounds(new Vector3(0f, h.plinth + .65f, 0f), new Vector3(nx * KitCell - .4f, 2.3f, nz * KitCell - .4f)), hidden = below.ToArray(), shown = doorway.ToArray() },
                    new HouseCutaway.Level { room = new Bounds(new Vector3(0f, h.plinth + 3.5f, 0f), new Vector3(nx * KitCell - .4f, 3.4f, nz * KitCell - .4f)), hidden = above.ToArray(), shown = new Renderer[0] },
                }
                : new[]{ new HouseCutaway.Level { room = cutaway.room, hidden = shell.ToArray(), shown = doorway.ToArray() } };
            Vector2 half = h.Half;
            keep.Add(new Bounds(at + Vector3.up * 2f, new Vector3(half.x * 2f + 3f, 8f, half.y * 2f + 3f)));
            vertices += points;
            return go;
        }

        /// <summary>A raised house's stone base: a slab under its walls a little wider than they are, and stone steps up to
        /// its door (the floor and the ramp up the steps are ValeInside's).</summary>
        static Mesh ValeKitBase(ValeHouse h)
        {
            var s = Crafted(h.seed + 7); var rng = new System.Random(h.seed + 7);
            float hw = h.w * .5f, hd = h.d * .5f, f = h.plinth;
            Color stone = Mix(ArtPalette.StoneWarm, ArtPalette.StonePale, .3f).Gloss(.08f);
            s.Block(new Vector3(0f, f * .5f - .02f, 0f), new Vector3(h.w + .5f, f + .04f, h.d + .5f), stone);
            int treads = Mathf.Max(1, Mathf.RoundToInt(f / .2f));
            for (int k = 0; k < treads; k++)
            {
                float y = f * (k + 1) / treads, out1 = .38f * (treads - k);
                s.Block(new Vector3(h.doorX, y * .5f, -hd - .25f - out1 * .5f), new Vector3(1.6f - k * .1f, y, out1), Mix(ArtPalette.StoneWarm, ArtPalette.StonePale, Range(rng, .2f, .5f)).Gloss(.1f));
            }
            return s.Build(h.id + " base");
        }

        // ---- A house's inside (every house is walked into): a doorway in its front wall, floorboards and a ceiling (in the
        // mesh), walls to walk round, a floor to stand on and a ramp up the door's steps where it stands on a plinth, a warm
        // lamp, and furniture from the catalogue for what it is: the home (its living room below, its bedroom up the stairs,
        // the bed slept in with {Use}), the west house's kitchen (a bedroom above), the east house's weaving room, the mill's
        // store. Returns what stands upstairs (hidden while the wanderer is downstairs).
        static List<Renderer> ValeInside(ValeHouse h, Transform house, float top)
        {
            var upstairs = new List<Renderer>();
            Transform inside = Node(h.home ? "Home inside" : h.id + " inside", Vector3.zero, house);
            float hw = h.w * .5f, hd = h.d * .5f, door = h.doorX, gap = .75f;
            void Wall(string name, Vector3 centre, Vector3 size) { var box = Node(name, centre, inside).gameObject.AddComponent<BoxCollider>(); box.size = size; }
            Wall("Back wall", new Vector3(0f, top * .5f, hd - .11f), new Vector3(h.w, top, .24f));
            Wall("West wall", new Vector3(-hw + .11f, top * .5f, 0f), new Vector3(.24f, top, h.d));
            Wall("East wall", new Vector3(hw - .11f, top * .5f, 0f), new Vector3(.24f, top, h.d));
            Wall("Front wall west", new Vector3((-hw + door - gap) * .5f, top * .5f, -hd + .11f), new Vector3(door - gap + hw, top, .24f));
            Wall("Front wall east", new Vector3((hw + door + gap) * .5f, top * .5f, -hd + .11f), new Vector3(hw - door - gap, top, .24f));
            Wall("Over the door", new Vector3(door, (h.plinth + 2.3f + top) * .5f, -hd + .11f), new Vector3(gap * 2f, top - h.plinth - 2.3f, .24f));
            float floor = h.plinth + .02f;
            // A floor at the plinth's height, and a ramp up the stone steps to the door (the wanderer and the villagers stand
            // on RaisedGround).
            if (h.plinth > .1f)
            {
                var deck = Node("Floor", new Vector3(0f, floor - .25f, 0f), inside).gameObject;
                deck.AddComponent<BoxCollider>().size = new Vector3(h.w - .3f, .5f, h.d - .3f); deck.AddComponent<RaisedGround>();
                float outSteps = .38f * Mathf.Max(1, Mathf.RoundToInt(h.plinth / .2f));
                Vector3 low = new Vector3(door, 0f, -hd - outSteps), high = new Vector3(door, floor, -hd + .15f);
                var ramp = Node("Door steps", (low + high) * .5f, inside);
                ramp.localRotation = Quaternion.LookRotation(high - low, Vector3.up);
                var rb = ramp.gameObject.AddComponent<BoxCollider>(); rb.size = new Vector3(1.4f, .4f, (high - low).magnitude + .1f); rb.center = new Vector3(0f, -.2f, 0f);
                ramp.gameObject.AddComponent<RaisedGround>();
            }
            // The furniture, from the catalogue's own models. Facing: 0 towards the back wall, 180 out from it, 90 out from
            // the west wall, 270 out from the east one.
            var furniture = AssetDatabase.LoadAssetAtPath<FurnitureCatalog>(FurnitureCatalogPath);
            void Put(string id, Vector3 local, float yaw, bool solid = true)
            {
                GameObject made;
                // The props kit's painted one where it has one (VillageBuilder.ValeProps.cs).
                if (KitForInside.TryGetValue(id, out string kit))
                {
                    made = KitPropObject(kit, inside, local, yaw + 180f);
                    if (solid) { Bounds size = made.GetComponent<MeshFilter>().sharedMesh.bounds; var box = made.AddComponent<BoxCollider>(); box.center = size.center; box.size = size.size; }
                }
                else
                {
                    FurnitureCatalog.Entry e = furniture ? furniture.Find(id) : null;
                    if (e == null || !e.mesh) return;
                    made = MeshObject(id, e.mesh, local, Vector3.one, CraftMat, inside);
                    made.transform.localRotation = Quaternion.Euler(0f, yaw + 180f, 0f);
                    if (solid) { var b = made.AddComponent<BoxCollider>(); b.center = e.mesh.bounds.center; b.size = e.mesh.bounds.size; }
                }
                if (local.y > floor + 1f) upstairs.AddRange(made.GetComponentsInChildren<Renderer>());
            }
            Vector3 At(float x, float z) => new Vector3(x, floor, z);
            // One of the props kit's own (not in the catalogue), solid as it is drawn.
            void Kit(string name, Vector3 local, float yaw, bool solid = true)
            {
                GameObject made = KitPropObject(name, inside, local, yaw + 180f);
                if (solid) { Bounds size = made.GetComponent<MeshFilter>().sharedMesh.bounds; var box = made.AddComponent<BoxCollider>(); box.center = size.center; box.size = size.size; }
                if (local.y > floor + 1f) upstairs.AddRange(made.GetComponentsInChildren<Renderer>());
            }
            // Upstairs (a two-storey house): on the upper floor, round the stairwell at the back.
            float up = floor - .02f + KitStorey;
            Vector3 Up(float x, float z) => new Vector3(x, up, z);
            if (h.home)
            {
                // Below, the living room round the stairs along the back wall: the table, the fire, a sofa and the books.
                Put("cloth_rug", At(.4f, -.6f), 0f, false);
                Put("dining_table", At(1.9f, -.5f), 0f);
                Put("dining_chair", At(1.9f, -1.4f), 0f, false);
                Put("indoor_fireplace", At(hw - .7f, -.2f), 270f);
                Put("sofa", At(-hw + .55f, -1.2f), 90f);
                Put("bookshelf", At(-hw + .45f, .9f), 90f);
                // Above, the bedroom: the bed (the props kit's) at the west end, its head to the back wall; {Use} sleeps in it.
                Put("bedside_table", Up(-2.4f, hd - .45f), 180f);
                Put("cloth_rug", Up(-.6f, -.9f), 0f, false);
                Put("wardrobe", Up(hw - 1f, -hd + .5f), 0f);
                Put("large_chest", Up(-hw + .55f, -1.4f), 90f);
                Put("reading_chair", Up(1.6f, -1.6f), 0f, false);
                Glow(h.id + " upstairs lamp", new Vector3(-.5f, up + 2.2f, -.5f), inside, 6f, .8f);
                var bed = KitPropObject("Bed_Twin1", inside, Up(-hw + 1.2f, hd - 1.35f), 0f);
                upstairs.AddRange(bed.GetComponentsInChildren<Renderer>());
                bed.name = "Home bed";
                Bounds bedSize = bed.GetComponent<MeshFilter>().sharedMesh.bounds;
                var solid = bed.AddComponent<BoxCollider>(); solid.center = bedSize.center; solid.size = bedSize.size;
                var reach = new GameObject("Bed reach", typeof(SphereCollider)); reach.transform.SetParent(bed.transform, false);
                var sphere = reach.GetComponent<SphereCollider>(); sphere.isTrigger = true; sphere.radius = 1.3f; sphere.center = new Vector3(0f, .6f, -bedSize.extents.z * .3f);
                var sleep = bed.AddComponent<CottageBed>();
                var hud = Object.FindAnyObjectByType<VillageHud>();
                sleep.fade = hud ? hud.transform.Find("Sleep fade")?.GetComponent<Image>() : null;
            }
            else if (h.id == "West house")
            {
                // Below, a kitchen round the stairs along the back wall: a range and a prep table along the front, a
                // pantry, a drying rack under the landing, a table for two.
                Put("iron_range", At(-hw + .65f, -hd + .55f), 0f);
                Put("prep_table", At(-1.6f, -hd + .5f), 0f);
                Put("pantry_cabinet", At(-hw + .45f, -.4f), 90f);
                Put("drying_rack", At(hw - .5f, hd - 1.2f), 270f);
                Put("cloth_rug", At(2.4f, -.4f), 0f, false);
                Put("dining_table", At(2.4f, -.4f), 0f);
                Put("dining_chair", At(2.4f, -1.3f), 0f, false);
                Put("dining_chair", At(2.4f, .5f), 180f, false);
                // Above, a bedroom: a bed at the west end, its head to the back wall, a wardrobe, a chest, a chair.
                var bed = KitPropObject("Bed_Twin1", inside, Up(-hw + 1.1f, hd - 1.35f), 0f);
                Bounds bedSize = bed.GetComponent<MeshFilter>().sharedMesh.bounds;
                var bedBox = bed.AddComponent<BoxCollider>(); bedBox.center = bedSize.center; bedBox.size = bedSize.size;
                upstairs.AddRange(bed.GetComponentsInChildren<Renderer>());
                Put("cloth_rug", Up(.2f, -1f), 0f, false);
                Put("wardrobe", Up(hw - 1f, -hd + .5f), 0f);
                Put("large_chest", Up(-hw + .55f, -1.4f), 90f);
                Put("reading_chair", Up(2.6f, -.6f), 270f, false);
                Glow(h.id + " upstairs lamp", new Vector3(0f, up + 2.2f, -.5f), inside, 6f, .8f);
            }
            else if (h.id == "East house")
            {
                // A weaving room: the loom and the wheel along the back, the dye table by the west wall, a wardrobe, a sofa.
                Put("loom", At(-hw + 1.5f, hd - .7f), 180f);
                Put("spinning_wheel", At(-.3f, hd - .6f), 180f);
                Put("dye_table", At(-hw + .5f, -.6f), 90f);
                Put("wardrobe", At(hw - 1f, hd - .45f), 180f);
                Put("sofa", At(hw - .55f, -.4f), 270f);
                Put("cloth_rug", At(.4f, .2f), 0f, false);
            }
            else if (h.id == "Inn")
            {
                // Below, the taproom: the bar along the west wall with barrels behind it, two round tables with stools, the
                // fire; above, two guest rooms' beds, a wardrobe, a chest.
                Put("trade_counter", At(-hw + 1.6f, -.8f), 90f);
                Kit("Barrel", At(-hw + .5f, .3f), 0f); Kit("Barrel", At(-hw + .5f, -1.9f), 0f);
                // (The way from the door to the stairs' foot stays clear between them.)
                Put("round_table", At(1.9f, -1.1f), 0f); Kit("Stool", At(1.1f, -1.1f), 0f, false); Kit("Stool", At(2.7f, -1.1f), 0f, false);
                Put("round_table", At(-1.5f, -1.9f), 0f); Kit("Stool", At(-1.5f, -1.1f), 0f, false);
                Put("indoor_fireplace", At(hw - .7f, -.2f), 270f);
                Put("cloth_rug", At(1.8f, -1.4f), 0f, false);
                Put("guest_bed", Up(-hw + 1.2f, hd - 1.3f), 180f);
                Put("guest_bed", Up(-1.4f, -hd + 1.3f), 0f);
                Put("bedside_table", Up(-2.5f, hd - .45f), 180f);
                Put("wardrobe", Up(hw - 1f, -hd + .5f), 0f);
                Put("large_chest", Up(2.6f, -1f), 270f);
                Put("cloth_rug", Up(.6f, -.6f), 0f, false);
                Glow(h.id + " upstairs lamp", new Vector3(0f, up + 2.2f, -.5f), inside, 6f, .8f);
            }
            else if (h.id == "Store")
            {
                // Shelves of goods along the back, the counter facing the door, crates and a parcel shelf.
                Put("display_shelf", At(-1.5f, hd - .4f), 180f);
                Put("display_shelf", At(1.5f, hd - .4f), 180f);
                Put("trade_counter", At(.2f, .4f), 0f);
                Put("delivery_crate", At(hw - .5f, -1.4f), 270f);
                Put("parcel_shelf", At(-hw + .4f, -.4f), 90f);
                Kit("Barrel_Apples", At(hw - .5f, .9f), 0f);
            }
            else if (h.id == "Smithy")
            {
                // The forge at the back, the anvil before it, a rack of tools, the quenching barrel.
                Put("small_forge", At(-1.4f, hd - .6f), 180f);
                Kit("Anvil", At(.6f, -.1f), 90f);
                Put("tool_rack", At(hw - .3f, -.2f), 270f);
                Kit("Barrel", At(-hw + .5f, -.9f), 0f);
            }
            else if (h.id == "Bakery")
            {
                // The oven and the mill along the back, the dough table, the cupboard, a table by the window.
                Put("bread_oven", At(-hw + 1f, hd - .6f), 180f);
                Put("flour_mill", At(-hw + 2.7f, hd - .6f), 180f);
                Put("prep_table", At(1.3f, hd - .5f), 180f);
                Put("kitchen_cupboard", At(hw - .45f, .5f), 270f);
                Put("round_table", At(1.8f, -1.3f), 0f); Kit("Stool", At(1.8f, -2.1f), 0f, false);
                Kit("Bag", At(-hw + .5f, -1.6f), 30f, false); Kit("Bag", At(-hw + .6f, -.9f), -20f, false);
            }
            else if (h.id == "Flower cottage")
            {
                // Its bed, a potting bench of seedlings, pots of flowers, a small table.
                var bed = KitPropObject("Bed_Twin1", inside, At(-hw + 1.1f, hd - 1.15f), 0f);
                Bounds bedSize = bed.GetComponent<MeshFilter>().sharedMesh.bounds;
                var bedBox = bed.AddComponent<BoxCollider>(); bedBox.center = bedSize.center; bedBox.size = bedSize.size;
                Put("potting_table", At(1.4f, hd - .5f), 180f);
                Put("flower_pot", At(hw - .4f, -1.4f), 270f, false);
                Put("flower_pot", At(-.4f, hd - .35f), 180f, false);
                Put("round_table", At(1.2f, -.7f), 0f);
            }
            else if (h.id == "Tailor shop")
            {
                // The loom and the spinning wheel along the back, the dye table, a rug, bolts of cloth on a shelf.
                Put("loom", At(-hw + 1.5f, hd - .7f), 180f);
                Put("spinning_wheel", At(1.2f, hd - .6f), 180f);
                Put("dye_table", At(hw - .5f, -.4f), 270f);
                Put("cloth_rug", At(0f, -.4f), 0f, false);
                Kit("Banner_2_Cloth", At(-hw + .3f, -.6f), 90f, false);
            }
            else if (h.id == "Apothecary")
            {
                // The herbalist's room: her bed, the cauldron at the back, shelves of bottles, herbs drying, a potting bench.
                var bed = KitPropObject("Bed_Twin1", inside, At(-hw + 1.1f, hd - 1.15f), 0f);
                Bounds bedSize = bed.GetComponent<MeshFilter>().sharedMesh.bounds;
                var bedBox = bed.AddComponent<BoxCollider>(); bedBox.center = bedSize.center; bedBox.size = bedSize.size;
                Kit("Cauldron", At(.9f, hd - .7f), 0f);
                Kit("Shelf_Small_Bottles", At(hw - .35f, .3f), 270f);
                Put("drying_rack", At(hw - .6f, -1.3f), 270f);
                Kit("Potion_1", At(.2f, -1.4f), 0f, false);
            }
            else if (h.id == "Carpentry")
            {
                // Benches the length of it: the carpenter's bench, the joiner's table, the saw bench, a workbench; timber stacked.
                Put("carpenter_bench", At(-hw + 1.4f, hd - .6f), 180f);
                Put("joiner_s_table", At(1.3f, hd - .6f), 180f);
                Put("sawbench", At(hw - .7f, -.6f), 270f);
                Kit("Workbench", At(-hw + .6f, -.8f), 90f);
                Kit("Crate_Wooden", At(hw - .5f, -2.2f), 15f);
            }
            else if (h.id == "Bowyer cabin")
            {
                // The bowyer's: his bed, a table and stool, bows on a stand, a barrel of arrows, his chest.
                var bed = KitPropObject("Bed_Twin1", inside, At(-hw + 1.1f, hd - 1.15f), 0f);
                Bounds bedSize = bed.GetComponent<MeshFilter>().sharedMesh.bounds;
                var bedBox = bed.AddComponent<BoxCollider>(); bedBox.center = bedSize.center; bedBox.size = bedSize.size;
                Kit("WeaponStand", At(1.2f, hd - .35f), 180f);
                Kit("Barrel", At(hw - .5f, .6f), 0f);
                Put("round_table", At(1.4f, -.9f), 0f); Kit("Stool", At(.6f, -.9f), 0f, false);
                Put("small_chest", At(-hw + .45f, -1.2f), 90f);
            }
            else if (h.id == "Lane house")
            {
                // Below, the family's kitchen and table; above, the children's beds, a wardrobe, a chest of toys.
                Put("iron_range", At(-hw + .65f, -hd + .55f), 0f);
                Put("kitchen_cupboard", At(-hw + .45f, -.2f), 90f);
                Put("dining_table", At(2f, -.6f), 0f);
                Put("dining_chair", At(2f, -1.5f), 0f, false);
                Put("dining_chair", At(2f, .3f), 180f, false);
                Put("laundry_hamper", At(hw - .5f, 1.5f), 270f);
                Put("cloth_rug", At(1.8f, -.6f), 0f, false);
                var bedA = KitPropObject("Bed_Twin1", inside, Up(-hw + 1.1f, hd - 1.35f), 0f);
                var bedB = KitPropObject("Bed_Twin1", inside, Up(-1.2f, -hd + 1.35f), 180f);
                foreach (GameObject b in new[]{ bedA, bedB })
                {
                    Bounds size = b.GetComponent<MeshFilter>().sharedMesh.bounds;
                    var box = b.AddComponent<BoxCollider>(); box.center = size.center; box.size = size.size;
                    upstairs.AddRange(b.GetComponentsInChildren<Renderer>());
                }
                Put("wardrobe", Up(hw - 1f, -hd + .5f), 0f);
                Put("large_chest", Up(-hw + .55f, -1.2f), 90f);
                Put("cloth_rug", Up(.4f, -.6f), 0f, false);
                Glow(h.id + " upstairs lamp", new Vector3(0f, up + 2.2f, -.5f), inside, 6f, .8f);
            }
            else if (h.ruin)
            {
                // Abandoned long ago: what was left lies about, a chest no one came back for.
                Put("delivery_crate", At(hw - .7f, hd - .6f), 200f);
                Put("large_chest", At(-hw + .7f, hd - .6f), 170f);
                Put("simple_workbench", At(-hw + .55f, -.6f), 100f);
            }
            else if (h.furnish != null)
            {
                // A hamlet's house: a bed (upstairs when it has one), a table and a chair, a chest, and what its people work at.
                bool two = h.storeys > 1;
                var bed = KitPropObject("Bed_Twin1", inside, two ? Up(-hw + 1.1f, hd - 1.35f) : At(-hw + 1.1f, hd - 1.35f), 0f);
                Bounds bedSize = bed.GetComponent<MeshFilter>().sharedMesh.bounds;
                var bedBox = bed.AddComponent<BoxCollider>(); bedBox.center = bedSize.center; bedBox.size = bedSize.size;
                if (two) upstairs.AddRange(bed.GetComponentsInChildren<Renderer>());
                Put("cloth_rug", At(.6f, -.5f), 0f, false);
                Put("dining_table", At(hw - 1.6f, -.6f), 0f);
                Put("dining_chair", At(hw - 1.6f, -1.5f), 0f, false);
                Put("large_chest", two ? Up(hw - .6f, -1f) : At(-hw + .55f, -1.2f), 90f);
                switch (h.furnish)
                {
                    case "fisher": Put("drying_rack", At(hw - .5f, hd - 1f), 270f); Put("fishing_tackle_box", At(.4f, hd - .45f), 180f); break;
                    case "miner": Put("simple_workbench", At(.4f, hd - .55f), 180f); Put("delivery_crate", At(hw - .5f, hd - .5f), 180f); break;
                    case "woodcutter": Put("simple_workbench", At(.4f, hd - .55f), 180f); Put("woodpile", At(hw - .6f, hd - .6f), 180f); break;
                    case "trader": Put("bookshelf", At(.4f, hd - .45f), 180f); Put("delivery_crate", At(hw - .5f, hd - .5f), 180f); Put("delivery_crate", At(hw - .5f, .4f), 270f); break;
                    default: Put("kitchen_cupboard", At(.4f, hd - .45f), 180f); Put("iron_range", At(hw - .6f, hd - .6f), 180f); break;
                }
                if (two) Glow(h.id + " upstairs lamp", new Vector3(0f, up + 2.2f, -.5f), inside, 6f, .8f);
            }
            else
            {
                // The mill's store: chests and crates of grain, a workbench, baskets.
                Put("large_chest", At(hw - .9f, hd - .5f), 180f);
                Put("delivery_crate", At(.3f, hd - .45f), 180f);
                Put("delivery_crate", At(hw - .5f, .2f), 270f);
                Put("seed_chest", At(hw - .5f, -1.2f), 270f);
                Put("simple_workbench", At(-hw + .55f, .4f), 90f);
            }
            // A warm lamp inside, brighter of an evening (VillageDaylight); none in an abandoned house.
            if (!h.ruin) Glow(h.id + " lamp", new Vector3(.3f, h.plinth + 2.2f, .3f), inside, 6f, .9f);
            return upstairs;
        }

        // ---- A house as one mesh, in its own space: front to -z, standing on y 0 at the middle of its footprint. For the
        // hammer (forBlock) the plinth is low with a step, and every house has its doorway and room (it is walked into).
        static Mesh ValeHouseMesh(ValeHouse h, bool forBlock, out Vector3 chimneyTop)
        {
            var s = Crafted(h.seed); var tiles = new Sculpt { crease = 40f, vary = .06f, varySeed = h.seed };
            var rng = new System.Random(h.seed);
            float hw = h.w * .5f, hd = h.d * .5f, f = h.plinth, H = h.storey, jetty = h.storeys > 1 ? .24f : 0f;
            float top = f + H * h.storeys, pitch = h.pitch * Mathf.Deg2Rad, eave = .55f, gable = .4f;
            float run = hd + jetty, rise = run * Mathf.Tan(pitch), ridge = top + rise;
            bool walkIn = true;             // every house is walked into (Manas: "I want every house to be walked into")
            Color plaster = h.plaster.Gloss(.04f), timber = h.timber.Gloss(.08f), timberLight = Mix(h.timber, ArtPalette.OakDark, .4f).Gloss(.08f);
            // The roof's tiles: clay, slate or wooden shingles (thatch is laid by ThatchSlope).
            Color[] roofTones = h.roof == ValeRoof.Slate ? new[]{ Hex("5E6B78"), Hex("6F7C88"), Hex("4F5B67"), Hex("7A8691"), Hex("586470") }
                : h.roof == ValeRoof.Shingle ? new[]{ Hex("6B4A33"), Hex("7A5539"), Hex("5C3F2B"), Hex("85603F"), Hex("704C34") } : null;
            float tileW = h.roof == ValeRoof.Slate ? .42f : h.roof == ValeRoof.Shingle ? .32f : .5f, course = h.roof == ValeRoof.Slate ? .33f : h.roof == ValeRoof.Shingle ? .3f : .4f;
            Color ridgeTone = h.roof == ValeRoof.Slate ? Hex("4A5560") : h.roof == ValeRoof.Shingle ? Hex("5A3E2A") : h.roof == ValeRoof.Thatch ? Hex("9C7A43") : Mix(ArtPalette.RoofRed, ArtPalette.RoofTrim, .4f);
            // ---- Plinth: a plain stone base round the foot (no courses of little stones), open at the door of a house walked
            // into, with stone steps up to the door.
            if (f > .1f)
            {
                Color plinth = Mix(ArtPalette.StoneWarm, ArtPalette.StonePale, .3f).Gloss(.08f);
                float py = (f + .06f) * .5f, ph = f + .06f, edge = .18f;
                s.Block(new Vector3(0f, py, hd + .06f), new Vector3(h.w + .48f, ph, .36f), plinth);
                foreach (float x in new[]{ -hw - .06f, hw + .06f }) s.Block(new Vector3(x, py, 0f), new Vector3(.36f, ph, h.d + .12f), plinth);
                if (!walkIn) s.Block(new Vector3(0f, py, -hd - .06f), new Vector3(h.w + .48f, ph, .36f), plinth);
                else
                    foreach (var (x0, x1) in new[]{ (-hw - .24f, h.doorX - .7f), (h.doorX + .7f, hw + .24f) })
                        if (x1 - x0 > edge) s.Block(new Vector3((x0 + x1) * .5f, py, -hd - .06f), new Vector3(x1 - x0, ph, .36f), plinth);
                int treads = Mathf.Max(1, Mathf.RoundToInt(f / .2f));
                for (int k = 0; k < treads; k++)
                {
                    float y = f * (k + 1) / treads, out1 = .38f * (treads - k);
                    s.Block(new Vector3(h.doorX, y * .5f, -hd - out1 * .5f), new Vector3(1.6f - k * .1f, y, out1), Mix(ArtPalette.StoneWarm, ArtPalette.StonePale, Range(rng, .2f, .5f)).Gloss(.1f));
                }
            }
            // ---- Walls: plaster panels storey by storey; the upper storey jettied out front and back.
            for (int st = 0; st < h.storeys; st++)
            {
                float y0 = f + st * H, y1 = y0 + H, j = st > 0 ? jetty : 0f;
                float zf = -hd - j, zb = hd + j;
                bool stone = st == 0 && h.stoneGround;
                Color wall = stone ? Shade(Mix(ArtPalette.StoneCool, ArtPalette.StoneDark, .35f), Range(rng, .96f, 1.03f)).Gloss(.06f)
                    : h.boards ? Shade(Mix(ArtPalette.Oak, ArtPalette.OakDark, .25f), Range(rng, .95f, 1.03f)).Gloss(.06f)
                    : Shade(plaster, Range(rng, .97f, 1.02f));
                if (walkIn && st == 0)
                {
                    float d0 = h.doorX - .75f, d1 = h.doorX + .75f;
                    s.Block(new Vector3((-hw + d0) * .5f, (y0 + y1) * .5f, zf + .11f), new Vector3(d0 + hw, H, .22f), wall);
                    s.Block(new Vector3((hw + d1) * .5f, (y0 + y1) * .5f, zf + .11f), new Vector3(hw - d1, H, .22f), wall);
                    s.Block(new Vector3(h.doorX, (y0 + 2.3f + y1) * .5f, zf + .11f), new Vector3(1.5f, y1 - y0 - 2.3f, .22f), wall);
                    // Floorboards, and the ceiling.
                    for (float x = -hw + .25f; x < hw - .2f; x += .32f)
                        s.Block(new Vector3(x + .15f, f + .01f, 0f), new Vector3(.3f, .04f, h.d - .44f), Shade(ArtPalette.Oak, Range(rng, .82f, 1.02f)).Gloss(.12f));
                    s.Block(new Vector3(0f, y1 - .05f, 0f), new Vector3(h.w - .44f, .1f, h.d - .44f), ArtPalette.OakDark.Gloss(.06f));
                }
                else s.Block(new Vector3(0f, (y0 + y1) * .5f, zf + .11f), new Vector3(h.w + (j > 0f ? .1f : 0f), H, .22f), wall);
                s.Block(new Vector3(0f, (y0 + y1) * .5f, zb - .11f), new Vector3(h.w, H, .22f), wall);
                foreach (float x in new[]{ -hw + .11f, hw - .11f }) s.Block(new Vector3(x, (y0 + y1) * .5f, (zf + zb) * .5f), new Vector3(.22f, H, zb - zf), wall);
                // Boards: the mill's walls clad in upright planks, a dark seam between each.
                if (h.boards)
                {
                    Color seam = ArtPalette.OakDark.Gloss(.04f);
                    for (float x = -hw + .3f; x < hw - .1f; x += .3f)
                    {
                        if (!(walkIn && st == 0 && Mathf.Abs(x - h.doorX) < .8f)) s.Block(new Vector3(x, (y0 + y1) * .5f, zf - .005f), new Vector3(.03f, H - .1f, .03f), seam);
                        s.Block(new Vector3(x, (y0 + y1) * .5f, zb + .005f), new Vector3(.03f, H - .1f, .03f), seam);
                    }
                    for (float z = zf + .3f; z < zb - .1f; z += .3f)
                        foreach (float x in new[]{ -hw - .005f, hw + .005f }) s.Block(new Vector3(x, (y0 + y1) * .5f, z), new Vector3(.03f, H - .1f, .03f), seam);
                }
                float zo = zf - .03f;
                int bays = Mathf.Max(3, Mathf.RoundToInt(h.w / 1.5f));
                // A ground storey of stone has no timber frame.
                if (!stone)
                {
                // ---- The timber frame: corner posts, posts between, a sill and a head, braces in the end bays, and on the
                // upper storey a cross in some panels.
                for (int k = 0; k <= bays; k++)
                {
                    float x = -hw + h.w * k / bays;
                    // No post across the doorway (the bays fall where they will; the door's own posts frame it).
                    if (!(walkIn && st == 0 && Mathf.Abs(x - h.doorX) < .85f))
                        Timber(s, new Vector3(x, y0, zo), new Vector3(x, y1, zo), k == 0 || k == bays ? .2f : .15f, timber);
                    if (st == 0 || k == 0 || k == bays) Timber(s, new Vector3(x, y0, zb + .03f), new Vector3(x, y1, zb + .03f), .15f, timber);
                }
                Timber(s, new Vector3(-hw - .05f, y0 + .08f, zo), new Vector3(hw + .05f, y0 + .08f, zo), .17f, timber);
                Timber(s, new Vector3(-hw - .05f, y1 - .06f, zo), new Vector3(hw + .05f, y1 - .06f, zo), .17f, timber);
                foreach (float x in new[]{ -hw - .03f, hw + .03f })
                {
                    Timber(s, new Vector3(x, y0 + .08f, zf), new Vector3(x, y0 + .08f, zb), .16f, timber);
                    Timber(s, new Vector3(x, y1 - .06f, zf), new Vector3(x, y1 - .06f, zb), .16f, timber);
                    Timber(s, new Vector3(x, y0, (zf + zb) * .5f), new Vector3(x, y1, (zf + zb) * .5f), .15f, timber);
                    Timber(s, new Vector3(x, y0 + .1f, zf + .2f), new Vector3(x, y1 - .1f, (zf + zb) * .5f - .1f), .12f, timberLight);
                }
                // Braces in the end bays of the front.
                Timber(s, new Vector3(-hw + .1f, y0 + .15f, zo), new Vector3(-hw + h.w / bays - .1f, y1 - .15f, zo), .12f, timberLight);
                Timber(s, new Vector3(hw - .1f, y0 + .15f, zo), new Vector3(hw - h.w / bays + .1f, y1 - .15f, zo), .12f, timberLight);
                if (st > 0)
                {
                    // The jetty's joist ends under the upper storey.
                    for (float x = -hw + .3f; x < hw; x += .55f) s.Block(new Vector3(x, y0 - .07f, -hd - jetty * .5f), new Vector3(.14f, .14f, jetty + .12f), timber);
                    for (int k = 1; k < bays - 1; k += 2)
                    {
                        float x0 = -hw + h.w * k / bays, x1 = -hw + h.w * (k + 1) / bays;
                        if (rng.NextDouble() < .5) continue;
                        Timber(s, new Vector3(x0 + .08f, y0 + .2f, zo), new Vector3(x1 - .08f, y0 + .95f, zo), .1f, timberLight);
                        Timber(s, new Vector3(x1 - .08f, y0 + .2f, zo), new Vector3(x0 + .08f, y0 + .95f, zo), .1f, timberLight);
                    }
                }
                }
                // ---- Windows: across the front (but where the door is), at the sides and behind; shutters on some, flower
                // boxes under the ground floor's and some of the upper.
                for (int k = 0; k < bays; k++)
                {
                    float x = -hw + h.w * (k + .5f) / bays;
                    if (st == 0 && Mathf.Abs(x - h.doorX) < 1.1f) continue;
                    if (st == 0 && k % 2 == 1 && bays > 4) continue;
                    if (st > 0 && k % 2 == 0 && bays > 4 && k != 0 && k != bays - 1) continue;
                    float y = y0 + (st == 0 ? 1.45f : 1.35f);
                    CottageWindow(s, new Vector3(x, y, zf - .03f), Vector3.back, rng.NextDouble() < .6, rng);
                    if (st == 0 || rng.NextDouble() < .5) FlowerBox(s, new Vector3(x, y - .78f, zf - .08f), Vector3.back, rng);
                }
                foreach (float x in new[]{ -hw - .03f, hw + .03f })
                    CottageWindow(s, new Vector3(x, y0 + 1.4f, (zf + zb) * .5f + (st == 0 ? .9f : -.6f)), new Vector3(Mathf.Sign(x), 0f, 0f), rng.NextDouble() < .5, rng);
                for (int k = 0; k < bays; k += 2)
                    CottageWindow(s, new Vector3(-hw + h.w * (k + .5f) / bays, y0 + 1.4f, zb + .03f), Vector3.forward, false, rng);
            }
            // ---- The door: planks in a frame, a latch, and a little tiled roof over it on brackets.
            {
                float z = -hd - .05f, x = h.doorX;
                Color board = Mix(ArtPalette.Oak, ArtPalette.OakDark, .35f).Gloss(.08f);
                if (!walkIn)
                    for (int p = 0; p < 5; p++)
                        s.Block(new Vector3(x - .48f + p * .24f, f + 1.07f, z), new Vector3(.22f, 2.1f, .08f), Quaternion.Euler(0f, 0f, Range(rng, -.8f, .8f)), Shade(board, Range(rng, .9f, 1.05f)));
                Timber(s, new Vector3(x - .7f, f, z - .03f), new Vector3(x - .7f, f + 2.3f, z - .03f), .17f, timber);
                Timber(s, new Vector3(x + .7f, f, z - .03f), new Vector3(x + .7f, f + 2.3f, z - .03f), .17f, timber);
                Timber(s, new Vector3(x - .85f, f + 2.32f, z - .03f), new Vector3(x + .85f, f + 2.32f, z - .03f), .19f, timber);
                if (!walkIn) s.Block(new Vector3(x + .32f, f + 1.05f, z - .07f), new Vector3(.1f, .1f, .06f), ArtPalette.Brass.Gloss(.3f));
                if (h.porch)
                {
                    float py = f + 2.75f;
                    foreach (float side in new[]{ -1f, 1f })
                    {
                        Timber(s, new Vector3(x + side * .8f, f + 2.1f, z), new Vector3(x + side * .8f, py - .1f, z - .75f), .1f, timber);
                        var slope = Matrix4x4.TRS(new Vector3(x + side * .86f, py - .6f, z - .55f), Quaternion.Euler(0f, side > 0 ? -90f : 90f, 0f) * Quaternion.Euler(-35f, 0f, 0f), Vector3.one);
                        if (h.roof == ValeRoof.Thatch) ThatchSlope(tiles, slope, 1.2f, 1.06f, rng);
                        else TileSlope(tiles, slope, 1.2f, 1.06f, rng, false, tileW, course, roofTones);
                    }
                    tiles.Tube(new[]{ new Vector3(x, py + .06f, z + .02f), new Vector3(x, py + .06f, z - 1.15f) }, t => .07f, 6, t => ArtPalette.RoofTrim.Gloss(.1f));
                }
            }
            // ---- The gable ends: plaster triangles in the frame, a king post and braces.
            foreach (float x in new[]{ -hw, hw })
            {
                Vector3 l = new Vector3(x, top, -run), r = new Vector3(x, top, run), peak = new Vector3(x, ridge - .05f, 0f);
                s.Facet(l, peak, r, plaster); s.Facet(l, r, peak, plaster);
                Vector3 o = new Vector3(Mathf.Sign(x) * .04f, 0f, 0f);
                Timber(s, l + o, r + o, .17f, timber);
                Timber(s, new Vector3(x, top, 0f) + o, peak + o, .15f, timber);
                Timber(s, new Vector3(x, top + .1f, -run * .6f) + o, new Vector3(x, top + rise * .55f, 0f) + o, .11f, timberLight);
                Timber(s, new Vector3(x, top + .1f, run * .6f) + o, new Vector3(x, top + rise * .55f, 0f) + o, .11f, timberLight);
                CottageWindow(s, new Vector3(x + Mathf.Sign(x) * .05f, top + rise * .32f, 0f), new Vector3(Mathf.Sign(x), 0f, 0f), false, rng);
            }
            // ---- The roof: a dark sheet, courses of tiles on each slope, a rounded ridge, bargeboards and fascias.
            float slopeLength = Mathf.Sqrt((run + eave) * (run + eave) + ((run + eave) * Mathf.Tan(pitch)) * ((run + eave) * Mathf.Tan(pitch)));
            float eaveY = top - eave * Mathf.Tan(pitch);
            foreach (float side in new[]{ -1f, 1f })
            {
                // side -1 the front slope (rising to +z), +1 the back (rising to -z).
                var frame = Matrix4x4.TRS(new Vector3(0f, eaveY, side * (run + eave)), Quaternion.Euler(0f, side > 0 ? 180f : 0f, 0f) * Quaternion.Euler(-pitch * Mathf.Rad2Deg, 0f, 0f), Vector3.one);
                if (h.roof == ValeRoof.Thatch) ThatchSlope(tiles, frame, h.w + gable * 2f, slopeLength + .05f, rng);
                else TileSlope(tiles, frame, h.w + gable * 2f, slopeLength + .05f, rng, true, tileW, course, roofTones);
                Timber(s, new Vector3(-hw - gable, eaveY - .06f, side * (run + eave)), new Vector3(hw + gable, eaveY - .06f, side * (run + eave)), .14f, ArtPalette.RoofTrim.Gloss(.08f));
                foreach (float x in new[]{ -hw - gable, hw + gable })
                    Timber(s, new Vector3(x, eaveY - .02f, side * (run + eave)), new Vector3(x, ridge + .06f, 0f), .16f, ArtPalette.RoofTrim.Gloss(.08f));
            }
            float ridgeR = h.roof == ValeRoof.Thatch ? .32f : .15f;
            tiles.Tube(new[]{ new Vector3(-hw - gable - .05f, ridge + .1f, 0f), new Vector3(hw + gable + .05f, ridge + .1f, 0f) }, t => ridgeR, 8, t => ridgeTone.Gloss(.1f));
            // ---- Dormers on the front slope: a little gabled box with a window, standing out of the tiles.
            for (int k = 0; k < h.dormers; k++)
            {
                float x = h.dormers == 1 ? -h.doorX * .5f : Mathf.Lerp(-hw + 2.1f, hw - 2.1f, k / (float)(h.dormers - 1));
                float zf2 = -run + .55f, yb = top + (.55f) * Mathf.Tan(pitch) - .1f, dw = .8f, dh = 1.25f, depth = 1.8f;
                s.Block(new Vector3(x, yb + dh * .5f, zf2 + depth * .5f), new Vector3(dw * 2f, dh, depth), plaster);
                Timber(s, new Vector3(x - dw, yb, zf2 - .03f), new Vector3(x - dw, yb + dh, zf2 - .03f), .13f, timber);
                Timber(s, new Vector3(x + dw, yb, zf2 - .03f), new Vector3(x + dw, yb + dh, zf2 - .03f), .13f, timber);
                s.At(Matrix4x4.TRS(new Vector3(x, yb + dh * .5f + .05f, zf2 - .03f), Quaternion.identity, Vector3.one * .78f));
                CottageWindow(s, Vector3.zero, Vector3.back, false, rng);
                s.At(Matrix4x4.identity);
                // Its gable: a triangle front and a pitched roof of tiles running back into the main roof.
                float dRise = dw * Mathf.Tan(48f * Mathf.Deg2Rad);
                Vector3 l = new Vector3(x - dw - .05f, yb + dh, zf2 - .02f), r = new Vector3(x + dw + .05f, yb + dh, zf2 - .02f), p = new Vector3(x, yb + dh + dRise, zf2 - .02f);
                s.Facet(l, p, r, plaster); s.Facet(l, r, p, plaster);
                foreach (float sd in new[]{ -1f, 1f })
                {
                    var slope = Matrix4x4.TRS(new Vector3(x + sd * (dw + .2f), yb + dh - .18f, zf2 + depth * .5f - .1f), Quaternion.Euler(0f, sd > 0 ? -90f : 90f, 0f) * Quaternion.Euler(-48f, 0f, 0f), Vector3.one);
                    TileSlope(tiles, slope, depth + .4f, (dw + .2f) / Mathf.Cos(48f * Mathf.Deg2Rad), rng, false, tileW, Mathf.Min(course, .33f), roofTones);
                }
                tiles.Tube(new[]{ new Vector3(x, yb + dh - .18f + (dw + .2f) * Mathf.Tan(48f * Mathf.Deg2Rad) + .05f, zf2 - .3f), new Vector3(x, yb + dh - .18f + (dw + .2f) * Mathf.Tan(48f * Mathf.Deg2Rad) + .05f, zf2 + depth + .1f) }, t => .08f, 6, t => ArtPalette.RoofTrim.Gloss(.1f));
            }
            // ---- The chimney: a stack of plain stone up through the back slope past the ridge, a cap and a pot.
            float cx = h.chimneyX, cz = run * .45f;
            float cBase = top - .4f, cTop = ridge + .95f;
            s.Block(new Vector3(cx, (cBase + cTop) * .5f, cz), new Vector3(.9f, cTop - cBase, .8f), Mix(ArtPalette.StoneWarm, ArtPalette.StonePale, .2f).Gloss(.08f));
            s.Block(new Vector3(cx, cTop + .06f, cz), new Vector3(1.08f, .12f, .98f), ArtPalette.StonePale.Gloss(.1f));
            s.At(Matrix4x4.Translate(new Vector3(cx + .12f, cTop + .12f, cz)));
            s.Lathe(new[]{ V(0f, 0f), V(.16f, 0f), V(.14f, .28f), V(.17f, .32f), V(0f, .32f) }, 8, (t, a) => ArtPalette.ClayAged.Gloss(.1f));
            s.At(Matrix4x4.identity);
            chimneyTop = new Vector3(cx + .12f, cTop + .5f, cz);
            // ---- A striped awning over a ground-floor window, its edge scalloped.
            if (h.awning)
            {
                float x0 = h.doorX + 1.6f, x1 = Mathf.Min(hw - .3f, x0 + 2.6f), y = f + 2.55f, z = -hd - .1f;
                int strips = Mathf.Max(4, Mathf.RoundToInt((x1 - x0) / .32f));
                for (int k = 0; k < strips; k++)
                {
                    float x = Mathf.Lerp(x0, x1, (k + .5f) / strips);
                    Color c = (k % 2 == 0 ? ArtPalette.Canvas : ArtPalette.CanvasStripe).Gloss(.04f);
                    s.Block(new Vector3(x, y - .3f, z - .55f), new Vector3((x1 - x0) / strips + .01f, .04f, 1.25f), Quaternion.Euler(-28f, 0f, 0f), c);
                    s.Block(new Vector3(x, y - .66f, z - 1.12f), new Vector3((x1 - x0) / strips - .03f, .18f, .03f), c);
                }
                foreach (float x in new[]{ x0, x1 }) Timber(s, new Vector3(x, y - .05f, z), new Vector3(x, y - .6f, z - 1.1f), .05f, ArtPalette.IronDark.Gloss(.4f));
            }
            // ---- Vines up the front corner and along under the eave, with a few blooms.
            if (h.vines)
            {
                float cornerX = h.doorX < 0f ? hw - .05f : -hw + .05f;
                Color leaf = ArtPalette.GrassDeep.Gloss(.05f), leafLight = Mix(ArtPalette.GrassLight, ArtPalette.GrassDeep, .3f).Gloss(.05f);
                for (float y = .2f; y < top + .1f; y += .22f)
                {
                    float wob = Mathf.Sin(y * 2.3f) * .18f;
                    var at = new Vector3(cornerX + wob * Mathf.Sign(-cornerX), y, -hd - .18f - (y > f + H ? jetty : 0f));
                    s.Blob(at, new Vector3(Range(rng, .16f, .26f), Range(rng, .14f, .22f), .12f), 7, 4, rng, dd => dd.y > 0f ? leafLight : leaf, .2f);
                    if (rng.NextDouble() < .25) s.Blob(at + new Vector3(Range(rng, -.12f, .12f), .06f, -.1f), Vector3.one * .055f, 6, 4, rng, dd => ArtPalette.Campion.Gloss(.08f), .1f);
                }
                for (float x = cornerX - Mathf.Sign(cornerX) * 2.2f; Mathf.Abs(x) < Mathf.Abs(cornerX); x += Mathf.Sign(cornerX) * .25f)
                    s.Blob(new Vector3(x, top - .15f + Mathf.Sin(x * 4f) * .08f, -hd - jetty - .18f), new Vector3(.2f, .15f, .12f), 7, 4, rng, dd => dd.y > 0f ? leafLight : leaf, .2f);
            }
            // ---- Round the foot: flower pots by the door, a barrel and a bench under a window.
            if (!forBlock)
            {
                Color pot = ArtPalette.ClayAged.Gloss(.1f);
                foreach (float side in new[]{ -1f, 1f })
                {
                    Vector3 at = new Vector3(h.doorX + side * 1.05f, h.home ? .02f : 0f, -hd - (f > .1f ? .38f * Mathf.Max(1, Mathf.RoundToInt(f / .2f)) + .25f : .35f));
                    s.At(Matrix4x4.Translate(at));
                    s.Lathe(new[]{ V(0f, 0f), V(.16f, 0f), V(.22f, .32f), V(.24f, .36f), V(0f, .36f) }, 8, (t, a) => pot);
                    s.At(Matrix4x4.identity);
                    for (int b = 0; b < 4; b++)
                        s.Blob(at + new Vector3(Range(rng, -.12f, .12f), .45f + Range(rng, 0f, .12f), Range(rng, -.12f, .12f)), Vector3.one * Range(rng, .1f, .15f), 7, 4, rng,
                            dd => (b % 2 == 0 ? ArtPalette.StemLeaf : (side < 0 ? ArtPalette.Campion : ArtPalette.Buttercup)).Gloss(.06f), .15f);
                }
            }
            Mesh body = s.Build(h.id), roofTiles = tiles.Build(h.id + " tiles");
            var mesh = new Mesh { name = h.id, indexFormat = IndexFormat.UInt32 };
            mesh.CombineMeshes(new[]{ new CombineInstance { mesh = body, transform = Matrix4x4.identity }, new CombineInstance { mesh = roofTiles, transform = Matrix4x4.identity } }, true, false);
            mesh.RecalculateBounds();
            Object.DestroyImmediate(body); Object.DestroyImmediate(roofTiles);
            return mesh;
        }

        // Thatch on a slope (in the frame, as for tiles): thick soft courses of straw, each lapping the one below and hanging
        // a little over the ends, in golden tones, darker underneath.
        static void ThatchSlope(Sculpt s, Matrix4x4 frame, float width, float length, System.Random rng)
        {
            Matrix4x4 was = s.place;
            Color[] tones = { Hex("BFA067"), Hex("B39257"), Hex("C8AA72"), Hex("A88A50") };      // muted straw (brighter read as yellow plastic)
            int rows = Mathf.Max(2, Mathf.CeilToInt(length / .5f));
            for (int r = 0; r < rows; r++)
            {
                float z = (r + .5f) * length / rows;
                Color tone = Shade(tones[rng.Next(tones.Length)], Range(rng, .94f, 1.04f)).Gloss(.03f);
                s.place = frame * Matrix4x4.TRS(new Vector3(Range(rng, -.04f, .04f), .1f, z), Quaternion.Euler(7f, 0f, 0f), Vector3.one);
                s.Pillow(Vector3.zero, new Vector3(width * .5f + .18f, .13f, length / rows * .5f + .15f), 6f, 16, 6, d => d.y > 0f ? tone : Shade(tone, .72f));
            }
            s.place = was;
        }

        // Tiles laid on a slope: in the frame, x across, z up the slope from its foot, y out of it. Each course laps the one
        // below, staggered like brickwork, each tile a little askew and in its own clay tone; a dark sheet under them.
        static void TileSlope(Sculpt s, Matrix4x4 frame, float width, float length, System.Random rng, bool sheet, float tileW = .5f, float course = .4f, Color[] tones = null)
        {
            Matrix4x4 was = s.place;
            s.place = frame;
            tones ??= new[]{ ArtPalette.RoofRed, ArtPalette.Clay, ArtPalette.ClaySun, ArtPalette.ClayRose, Hex("C9603E"), ArtPalette.ClayAged, Hex("D27A4E") };
            // The sheet is laid in cells of about a tile, so it bends with the tiles: Handmade.Bend sags a roof by up to a
            // quarter of a metre in waves a few metres long, and one sheet bent only at its four corners stood up through the
            // tiles in dark, tile-stepped bands (Manas: "the roofs look odd, black").
            if (sheet)
            {
                int cols = Mathf.Max(1, Mathf.CeilToInt(width / .6f)), deep = Mathf.Max(1, Mathf.CeilToInt(length / .4f));
                for (int r = 0; r < deep; r++)
                    for (int c = 0; c < cols; c++)
                        s.Block(new Vector3(-width * .5f + (c + .5f) * width / cols, -.06f, (r + .5f) * length / deep), new Vector3(width / cols + .02f, .05f, length / deep + .02f), Hex("4A2A20").Gloss(.02f));
            }
            int rows = Mathf.Max(1, Mathf.CeilToInt(length / course));
            for (int r = 0; r < rows; r++)
            {
                float z = (r + .5f) * length / rows, offset = r % 2 == 0 ? 0f : tileW * .5f;
                for (float x = -width * .5f + tileW * .5f - offset; x < width * .5f - tileW * .25f; x += tileW)
                {
                    float cx = Mathf.Max(x, -width * .5f + tileW * .25f), wide = Mathf.Min(tileW * .96f, width * .5f - Mathf.Abs(cx) + tileW * .45f);
                    if (wide < .12f) continue;
                    Color tone = tones[rng.Next(tones.Length)];
                    if (r < 2 && rng.NextDouble() < .06) tone = Mix(tone, ArtPalette.StoneMoss, .3f);
                    tone = Shade(tone, Range(rng, .9f, 1.06f));
                    s.Block(new Vector3(cx, .04f, z), new Vector3(wide, .055f, length / rows + .1f), Quaternion.Euler(6f + Range(rng, -1.5f, 1.5f), Range(rng, -1.5f, 1.5f), Range(rng, -1f, 1f)), tone.Gloss(.09f));
                }
            }
            s.place = was;
        }
    }
}
