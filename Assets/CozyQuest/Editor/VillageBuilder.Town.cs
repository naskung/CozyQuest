using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using static CozyQuest.Editor.Sculpt;
using Object = UnityEngine.Object;

namespace CozyQuest.Editor
{
    // Willowmere's town (2026-09-28): the village grows south past its gate into a town — a main street down to a paved
    // square with a fountain and market stalls, a road east and west across it, the inn and the bakery on its north side,
    // the town hall (with its tower) and the general store on its south, the smithy, twenty houses of every kind, a park
    // with a pavilion, a farm with a barn and two fields — and the townsfolk who live there (VillageBuilder.Townsfolk.cs).
    // Every building is put together from the hammer's own build kit (so a player can build any of them again), and every
    // prop is a build kit block or a furnishing; the town keeps only which model goes where, and puts them together as it
    // loads (TownModels). The plan below is the one place the town is laid out; the wild keeps out of it
    // (ChunkLayout.Towns). Built by `CozyQuest → Build the town` (Library/CozyQuestTown.request).
    public static partial class VillageBuilder
    {
        const string TownGroup = "Willowmere town";

        // ---- The plan, in world metres (x east, z north). Streets: a spine, a half width, whether each end fades out
        // into the grass, and how thickly flagstones are laid in it.
        static readonly (string name, float half, Vector2[] spine, bool openStart, bool openEnd, float stones)[] TownStreets =
        {
            ("Main street north", 1.3f, new[]{ V(.1f, -19f), V(0f, -24f), V(-.2f, -30f), V(.1f, -36f), V(0f, -44f) }, false, false, 1f),
            ("Main street south", 1.3f, new[]{ V(0f, -60f), V(.2f, -66f), V(-.1f, -72f), V(.15f, -78f), V(0f, -84f), V(-.2f, -91f) }, false, true, 1f),
            ("West road", 1.1f, new[]{ V(-11f, -52f), V(-18f, -52.2f), V(-26f, -51.8f), V(-34f, -52.1f), V(-42.5f, -52f) }, false, true, .8f),
            ("East road", 1.1f, new[]{ V(11f, -52f), V(18f, -51.8f), V(26f, -52.2f), V(34f, -52f), V(42.5f, -52.3f) }, false, true, .8f),
            ("Farm track", .8f, new[]{ V(1.2f, -84.5f), V(8f, -86f), V(16f, -86.4f), V(24f, -85.6f), V(31f, -84.8f) }, false, true, .35f),
            ("Park path", .7f, new[]{ V(-1.2f, -76.5f), V(-8f, -76.6f), V(-14f, -76.3f), V(-19f, -74.8f), V(-24.5f, -75.2f), V(-28f, -78.5f), V(-25.5f, -82.5f), V(-19.5f, -82.8f), V(-15.5f, -80.5f) }, false, true, .5f),
        };
        static readonly Rect TownSquare = Rect.MinMaxRect(-11f, -60f, 11f, -44f);
        static readonly Vector2 FountainAt = new Vector2(0f, -52f);
        const float FountainRadius = 1.7f;
        static readonly Rect[] TownFields = { Rect.MinMaxRect(5f, -95f, 19f, -89f), Rect.MinMaxRect(23f, -95f, 37f, -88.5f) };

        /// <summary>What a house is made of, as the build kit's block ids.</summary>
        sealed class HouseStyle
        {
            public string plinth, wall, upper, window, upperWindow, door, shop, roofStuff, roof, ridge, attic, chimney, front;
        }
        static HouseStyle StyleOf(string name) => name switch
        {
            "cottage" => new HouseStyle { plinth = "plaster_plinth_wall", wall = "plaster_wall", window = "plaster_shuttered_window", door = "plaster_canopy_door", roofStuff = "clay_tile", roof = "tile_roof", ridge = "clay_tile_ridge", attic = "plaster_round_window", chimney = "clay_tile_chimney_roof" },
            "brick" => new HouseStyle { plinth = "brick_plinth_wall", wall = "brick_wall", window = "brick_arched_window", door = "brick_cottage_door", roofStuff = "slate", roof = "slate_roof", ridge = "slate_ridge", attic = "brick_round_window", chimney = "slate_chimney_roof" },
            "stone" => new HouseStyle { plinth = "stone_wall", wall = "stone_wall", window = "stone_window", door = "stone_door", roofStuff = "thatch", roof = "thatch_roof", ridge = "roof_ridge", chimney = "thatch_chimney_roof" },
            "log" => new HouseStyle { plinth = "log_plinth_wall", wall = "log_wall", window = "log_shuttered_window", door = "log_door", roofStuff = "shingle", roof = "shingle_roof", ridge = "shingle_ridge", chimney = "shingle_chimney_roof" },
            "timber" => new HouseStyle { plinth = "plaster_plinth_wall", wall = "plaster_framed_wall", window = "plaster_lattice_window", door = "plaster_glazed_door", roofStuff = "shingle", roof = "shingle_roof", ridge = "shingle_ridge", attic = "plaster_round_window" },
            "plank" => new HouseStyle { plinth = "plank_plinth_wall", wall = "plank_wall", window = "plank_cottage_window", door = "plank_cottage_door", roofStuff = "thatch", roof = "thatch_roof", ridge = "roof_ridge", chimney = "thatch_chimney_roof" },
            // The inn: two storeys of plaster in close timbering, cottage windows below and leaded ones above, a door under
            // a tiled canopy, clay tiles and a chimney.
            "inn" => new HouseStyle { plinth = "plaster_plinth_wall", wall = "plaster_wall", upper = "plaster_framed_wall", window = "plaster_cottage_window", upperWindow = "plaster_lattice_window",
                door = "plaster_canopy_door", roofStuff = "clay_tile", roof = "tile_roof", ridge = "clay_tile_ridge", attic = "plaster_round_window", chimney = "clay_tile_chimney_roof" },
            "bakery" => new HouseStyle { plinth = "brick_plinth_wall", wall = "brick_wall", window = "brick_shuttered_window", door = "brick_glazed_door", shop = "brick_shop_window",
                roofStuff = "clay_tile", roof = "tile_roof", ridge = "clay_tile_ridge", attic = "brick_round_window", chimney = "clay_tile_chimney_roof" },
            "store" => new HouseStyle { plinth = "plank_plinth_wall", wall = "plank_wall", window = "plank_shuttered_window", door = "plank_glazed_door", shop = "plank_shop_window",
                roofStuff = "shingle", roof = "shingle_roof", ridge = "shingle_ridge" },
            // The town hall: two storeys of dressed stone, mullioned windows below and chapel windows above, a fanlit
            // door, slate, and a round tower at a front corner.
            "hall" => new HouseStyle { plinth = "cut_stone_wall", wall = "cut_stone_wall", upper = "cut_stone_wall", window = "cut_stone_cross_window", upperWindow = "cut_stone_chapel_window",
                door = "cut_stone_transom_door", roofStuff = "slate", roof = "slate_roof", ridge = "slate_ridge", attic = "cut_stone_round_window" },
            "smithy" => new HouseStyle { plinth = "stone_wall", wall = "batten_wall", window = "plank_high_window", front = "plank_frame_bay", roofStuff = "slate", roof = "slate_roof", ridge = "slate_ridge", chimney = "slate_chimney_roof" },
            "barn" => new HouseStyle { plinth = "stone_wall", wall = "batten_wall", window = "plank_high_window", door = "plank_barn_door", roofStuff = "thatch", roof = "thatch_roof", ridge = "roof_ridge" },
            _ => null,
        };

        struct TownLot { public string id, style; public Vector2 at; public float yaw; public int w, d, storeys; }
        static TownLot Lot(string id, string style, float x, float z, float yaw, int w, int d, int storeys = 1) =>
            new TownLot { id = id, style = style, at = new Vector2(x, z), yaw = yaw, w = w, d = d, storeys = storeys };
        // Each faces its street: yaw 0 its door to the south, 90 to the west, 180 to the north, -90 to the east. Turned a
        // degree or three and set back a little each, and some of two storeys, so no row is ruled straight.
        static readonly TownLot[] TownLots =
        {
            Lot("house_n1", "cottage", -7.6f, -27.3f, -92f, 6, 5), Lot("house_n2", "brick", 7.4f, -27.8f, 91.5f, 6, 5, 2),
            Lot("house_n3", "timber", -7.8f, -34.2f, -88f, 4, 5, 2), Lot("house_n4", "plank", 7.3f, -33.9f, 93f, 4, 5),
            Lot("inn", "inn", -8f, -40.5f, 0f, 9, 6, 2), Lot("bakery", "bakery", 8f, -40.5f, -1.5f, 7, 6),
            Lot("town_hall", "hall", -8f, -64f, 180f, 9, 7, 2), Lot("store", "store", 8f, -63.5f, 181f, 7, 6),
            Lot("smithy", "smithy", -19f, -46.5f, 2f, 6, 5),
            Lot("house_w1", "log", -28f, -46.3f, 3f, 6, 5), Lot("house_w2", "stone", -37.2f, -46.8f, -2.5f, 5, 5),
            Lot("house_w3", "cottage", -19.1f, -57.7f, 178f, 6, 5, 2), Lot("house_w4", "brick", -28.2f, -57.4f, 182f, 6, 5), Lot("house_w5", "timber", -37f, -57.8f, 177f, 5, 5, 2),
            Lot("house_e1", "plank", 19.2f, -46.4f, -2f, 6, 5), Lot("house_e2", "cottage", 28f, -46.8f, 2.5f, 6, 5, 2), Lot("house_e3", "log", 37.1f, -46.4f, -3f, 5, 5),
            Lot("house_e4", "stone", 19f, -57.6f, 181.5f, 6, 5), Lot("house_e5", "timber", 28.2f, -57.3f, 178f, 6, 5, 2), Lot("house_e6", "brick", 37f, -57.7f, 183f, 5, 5),
            Lot("house_s1", "brick", -7.6f, -72f, -88f, 6, 5), Lot("house_s2", "cottage", 7.5f, -71.2f, 92f, 6, 5),
            Lot("house_s3", "plank", -7.4f, -82.2f, -91.5f, 5, 5), Lot("house_s4", "stone", 7.6f, -78f, 88f, 5, 5),
            Lot("barn", "barn", 18f, -80.5f, -2f, 7, 5),
        };
        static Quaternion Yaw(float yaw) => Quaternion.Euler(0f, yaw, 0f);
        static Vector3 OnLot(TownLot lot, Vector3 local) => new Vector3(lot.at.x, 0f, lot.at.y) + Yaw(lot.yaw) * local;

        [MenuItem("CozyQuest/Build the town")]
        public static void BuildTownMenu()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            Scene scene = SceneManager.GetActiveScene();
            if (scene.path != "Assets/Scenes/SampleScene.unity") scene = EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity");
            parent = GameObject.Find("Willowmere Village")?.transform;
            if (!parent) { Debug.LogError("CozyQuest: no village to grow a town from; build it first."); return; }
            LoadPalette();
            if (!palette.ContainsKey(CraftMat)) CraftMaterials();
            string report = BuildTown();
            RebindEnvironmentLights();
            EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene); AssetDatabase.SaveAssets();
            File.WriteAllText("Library/CozyQuestTown.result", "PASS: " + report + "\n");
            Debug.Log("CozyQuest: the town is built (" + report + ").");
        }

        /// <summary>Builds the whole town under the village: streets, square, buildings, props, lamps, fields, the park, its
        /// paths as a graph and its places, and the townsfolk. Returns a line of what it made.</summary>
        static string BuildTown()
        {
            var blocks = AssetDatabase.LoadAssetAtPath<BlockCatalog>(BlockCatalogPath);
            var furniture = AssetDatabase.LoadAssetAtPath<FurnitureCatalog>(FurnitureCatalogPath);
            if (!blocks || !furniture) { Debug.LogError("CozyQuest: the town needs the build kit and the furniture catalogue."); return "no catalogues"; }
            Transform town = FreshArt(parent, TownGroup);
            var spots = new TownSpots();
            var lights = new List<Light>();
            int vertices = 0, buildings = 0;

            // ---- Streets and the square.
            Transform ground = Node("Streets", Vector3.zero, town);
            var rng = new System.Random(8117);
            for (int n = 0; n < TownStreets.Length; n++)
            {
                var street = TownStreets[n];
                List<Vector2> line = Smooth(street.spine, .3f);
                int segments = line.Count - 1, pieces = Mathf.Max(1, Mathf.RoundToInt(segments / 10f));
                for (int piece = 0; piece < pieces; piece++)
                {
                    int start = segments * piece / pieces, end = segments * (piece + 1) / pieces;
                    Vector2 a = line[start], b = line[end], mid = (a + b) * .5f;
                    float yaw = Mathf.Atan2(b.x - a.x, b.y - a.y) * Mathf.Rad2Deg;
                    var frame = Matrix4x4.TRS(new Vector3(mid.x, 0f, mid.y), Quaternion.Euler(0f, yaw, 0f), Vector3.one);
                    var s = Crafted(9001 + n * 97 + piece, false); s.place = frame.inverse;
                    PathPiece(s, line, start, end, street.half, rng, street.openStart && start == 0, street.openEnd && end == line.Count - 1, street.stones);
                    string title = "Town " + street.name + " " + (piece + 1);
                    var go = MeshObject(street.name, SaveMesh(title, s.Build(title)), new Vector3(mid.x, 0f, mid.y), Vector3.one, CraftMat, ground);
                    go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
                    NoShadow(go);
                }
            }
            NoShadow(MeshObject("Town square", SaveMesh("Town square paving", SquarePaving()), Vector3.zero, Vector3.one, CraftMat, ground));
            var fountain = MeshObject("Town fountain", SaveMesh("Town fountain", Fountain()), new Vector3(FountainAt.x, 0f, FountainAt.y), Vector3.one, CraftMat, town);
            var basin = fountain.AddComponent<CapsuleCollider>(); basin.radius = FountainRadius; basin.height = 1.6f; basin.center = new Vector3(0f, .8f, 0f);
            for (int f = 0; f < TownFields.Length; f++)
                NoShadow(MeshObject("Field " + (f + 1), SaveMesh("Town field " + (f + 1), Field(TownFields[f], 4410 + f)), Vector3.zero, Vector3.one, CraftMat, town));

            // ---- The buildings, each put together from the build kit, bent a little as if by hand, their windows lit of
            // an evening and their chimneys smoking.
            Material glow = ShaderMaterial("Window glow", "CozyQuest/Window glow"), puff = ShaderMaterial("Smoke puff", "CozyQuest/Smoke puff");
            Transform houses = Node("Buildings", Vector3.zero, town);
            Transform smokes = Node("Chimney smoke", Vector3.zero, town);
            int chimneys = 0;
            foreach (TownLot lot in TownLots)
            {
                HouseStyle style = StyleOf(lot.style);
                var pieces = new List<TownModels.Piece>();
                Vector3 door = HousePieces(blocks, lot, style, pieces, out Vector3? flue);
                var go = new GameObject(lot.id, typeof(MeshFilter), typeof(MeshRenderer));
                go.transform.SetParent(houses, false);
                go.transform.SetPositionAndRotation(new Vector3(lot.at.x, 0f, lot.at.y), Yaw(lot.yaw));
                go.GetComponent<MeshRenderer>().sharedMaterial = palette[CraftMat];
                var models = go.AddComponent<TownModels>(); models.pieces = pieces.ToArray(); models.bend = true; models.windowLight = glow;
                int height = lot.storeys * 2;
                // A closed building's inside is never seen: the inner faces of its walls are left out as it is put together.
                if (style.front == null) models.hollow = new Bounds(new Vector3(0f, height * .5f, 0f), new Vector3(lot.w - 1.8f, height - .1f, lot.d - 1.8f));
                models.Build();
                vertices += models.Vertices; buildings++;
                if (style.front != null)
                {
                    // An open front: the back and side walls stand, the front is posts.
                    var back = go.AddComponent<BoxCollider>(); back.center = new Vector3(0f, height * .5f, lot.d * .5f - .5f); back.size = new Vector3(lot.w, height, 1f);
                    foreach (float side in new[]{ -1f, 1f })
                    { var wall = go.AddComponent<BoxCollider>(); wall.center = new Vector3(side * (lot.w * .5f - .5f), height * .5f, 0f); wall.size = new Vector3(1f, height, lot.d); }
                }
                else { var box = go.AddComponent<BoxCollider>(); box.center = new Vector3(0f, height * .5f, 0f); box.size = new Vector3(lot.w - .1f, height, lot.d - .1f); }
                if (lot.style == "hall") TownHallTower(blocks, lot, houses);
                if (flue.HasValue)
                {
                    Vector3 mouth = OnLot(lot, flue.Value);
                    ChimneySmoke.Fire fire = lot.style == "bakery" ? ChimneySmoke.Fire.Bakery : lot.style == "smithy" ? ChimneySmoke.Fire.Forge : lot.style == "inn" ? ChimneySmoke.Fire.Inn : ChimneySmoke.Fire.Home;
                    ChimneySmoke.Make(smokes, mouth + Handmade.Offset(mouth), puff, fire, (LotHash(lot.id) % 1000) / 1000f);
                    chimneys++;
                }
                // The places at its door: just in front of it (going in and coming out), and a step to its side in the yard.
                Vector3 front = OnLot(lot, door + new Vector3(0f, 0f, -.95f));
                spots.Add("door:" + lot.id, front, lot.yaw);
                spots.Add("yard:" + lot.id, OnLot(lot, door + new Vector3(1.3f, 0f, -1.8f)), lot.yaw + 180f);
            }

            // ---- Props, lamps and green things, in clusters.
            var props = new TownProps(blocks, furniture, town, lights);
            TownDressing(props, spots);
            List<Bounds> paved = TownPaved();
            TownGardens(props, town, paved);
            props.Finish();
            int wild = TownWildEdges(town, paved, AssetDatabase.LoadAssetAtPath<ChunkKit>(WorldFolder + "/Chunk kit.asset"));
            var world = parent.GetComponentInChildren<BuildWorld>(true);
            if (world)
            {
                world.smoke = puff; world.windowLight = glow;
                var wildKit = AssetDatabase.LoadAssetAtPath<ChunkKit>(WorldFolder + "/Chunk kit.asset");
                if (wildKit) { world.edgeGrass = wildKit.grass; world.edgeTufts = wildKit.tufts; world.edgeFlowers = wildKit.flowers; }
                EditorUtility.SetDirty(world);
            }

            // ---- The town's paths as a graph, its places tied to it, and the life that walks it.
            var life = town.gameObject.AddComponent<TownLife>();
            TownGraph(life, spots);
            life.player = Object.FindAnyObjectByType<VillagePlayer>();
            int folk = BuildTownsfolk(life, town);
            TownPins();
            TownKeepClear();
            EditorUtility.SetDirty(life);
            return buildings + " buildings (" + vertices + " points), " + chimneys + " smoking chimneys, " + props.Count + " props in " + props.Clusters + " clusters, "
                + wild + " tufts and flowers, " + lights.Count + " lamps, "
                + life.nodes.Length + " path nodes, " + life.spots.Length + " places, " + folk + " townsfolk";
        }

        // ---- A building's pieces: the build kit's blocks, cell by cell, as a plan would lay them (see Gabled in
        // VillageBuilder.Building.cs), centred on the lot. Returns the middle of its door's threshold, in the lot's space.
        static Vector3 HousePieces(BlockCatalog blocks, TownLot lot, HouseStyle st, List<TownModels.Piece> pieces, out Vector3? chimney)
        {
            chimney = null;
            int w = lot.w, d = lot.d, wallHeight = lot.storeys * 2, doorX = w / 2;
            Vector3 doorAt = new Vector3(doorX - (w - 1) * .5f, 0f, -(d * .5f));
            void Add(string id, int x, int y, int z, int turn)
            {
                BlockType b = blocks.Find(id);
                if (b == null) { Debug.LogWarning("CozyQuest: the town has no block " + id); return; }
                var at = new Vector3(x - (w - 1) * .5f, y, z - (d - 1) * .5f);
                pieces.Add(new TownModels.Piece { mesh = b.mesh, at = at, yaw = turn * 90f });
                // A door's or a gate's leaf, shut in its frame.
                if ((b.shape == BlockShape.Door || b.shape == BlockShape.Gate) && b.collider)
                    pieces.Add(new TownModels.Piece { mesh = b.collider, at = at + Yaw(turn * 90f) * new Vector3(-.4f, 0f, 0f), yaw = turn * 90f });
            }
            for (int y = 0; y < wallHeight; y++)
                for (int x = 0; x < w; x++)
                    for (int z = 0; z < d; z++)
                    {
                        bool west = x == 0, east = x == w - 1, south = z == 0, north = z == d - 1, corner = (west || east) && (south || north);
                        if (!west && !east && !south && !north) continue;
                        if (south && !corner && st.front != null) { if (y == 0) Add(st.front, x, 0, z, 0); if (y < 2) continue; }
                        else if (south && x == doorX && st.door != null && y < 2) { if (y == 0) Add(st.door, x, 0, z, 2); continue; }
                        bool upperRow = y >= 2, windowRow = y % 2 == 1;
                        bool glazed = windowRow && !corner && ((south || north) && (x == 1 || x == w - 2 || (w >= 7 && (x == 3 || x == w - 4) && !(south && x == doorX))) || (west || east) && z == d / 2);
                        bool shopFront = y == 0 && south && !corner && st.shop != null && Mathf.Abs(x - doorX) == 1;
                        int turn = glazed || shopFront ? (south ? 2 : north ? 0 : west ? 3 : 1) : (west || east) && !corner ? 1 : 0;
                        string id = shopFront ? st.shop : glazed ? (upperRow && st.upperWindow != null ? st.upperWindow : st.window)
                            : y == 0 ? st.plinth : upperRow && st.upper != null ? st.upper : st.wall;
                        // Ivy up a stretch of side wall on some.
                        if (!glazed && !shopFront && !corner && (west || east) && IvyOf(id) != null && IvyAt(lot, x, y, z, out int ivyTurn)) { id = IvyOf(id); turn = ivyTurn; }
                        Add(id, x, y, z, turn);
                    }
            // The roof over every cell, bargeboards at the open ends, the gable walls stepping up under it.
            string endLeft = st.roofStuff + "_roof_end_left", endRight = st.roofStuff + "_roof_end_right";
            for (int k = 0; k < d / 2; k++)
            {
                int y = wallHeight + k;
                foreach (int x in new[]{ 0, w - 1 })
                    for (int z = k + 1; z < d - 1 - k; z++)
                    {
                        bool high = st.attic != null && k == d / 2 - 1 && z == d / 2;
                        Add(high ? st.attic : st.upper ?? st.wall, x, y, z, high ? (x == 0 ? 3 : 1) : 1);
                    }
                for (int x = 0; x < w; x++)
                {
                    Add(x == 0 ? endRight : x == w - 1 ? endLeft : st.roof, x, y, k, 2);
                    bool flue = st.chimney != null && k == d / 2 - 1 && x == w - 2;
                    Add(x == 0 ? endLeft : x == w - 1 ? endRight : flue ? st.chimney : st.roof, x, y, d - 1 - k, 0);
                    if (flue) chimney = new Vector3(x - (w - 1) * .5f, y, d - 1 - k - (d - 1) * .5f) + ChimneySmoke.TopOf("chimney_roof").Value;
                }
            }
            if (d % 2 == 1) for (int x = 0; x < w; x++) Add(st.ridge, x, wallHeight + d / 2, d / 2, 0);
            return doorAt;
        }
        // The town hall's round tower at its front corner: dressed stone up past the eaves, a slate turret roof on it.
        static void TownHallTower(BlockCatalog blocks, TownLot lot, Transform under)
        {
            var go = new GameObject("Town hall tower", typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(under, false);
            Vector3 foot = OnLot(lot, new Vector3(lot.w * .5f + .55f, 0f, -lot.d * .5f + .55f));
            go.transform.SetPositionAndRotation(foot, Yaw(lot.yaw));
            go.GetComponent<MeshRenderer>().sharedMaterial = palette[CraftMat];
            var pieces = new List<TownModels.Piece>();
            int rise = lot.storeys * 2 + 2;
            for (int y = 0; y < rise; y++) pieces.Add(new TownModels.Piece { mesh = blocks.Find("cut_stone_tower_wall").mesh, at = new Vector3(0f, y, 0f) });
            pieces.Add(new TownModels.Piece { mesh = blocks.Find("slate_turret_roof").mesh, at = new Vector3(0f, rise, 0f) });
            var models = go.AddComponent<TownModels>(); models.pieces = pieces.ToArray(); models.bend = true; models.Build();
            var box = go.AddComponent<CapsuleCollider>(); box.radius = .45f; box.height = rise; box.center = new Vector3(0f, rise * .5f, 0f);
        }

        // ---- The square: pale paving in running courses, a kerb of darker stones round it.
        static Mesh SquarePaving()
        {
            var s = Crafted(7719, false);
            var rng = new System.Random(7719);
            Rect r = TownSquare;
            void Slab(float x0, float z0, float x1, float z1, float top, Color c)
            {
                float inset = .035f;
                Vector3 A = new Vector3(x0, 0f, z0), B = new Vector3(x1, 0f, z0), C = new Vector3(x1, 0f, z1), D = new Vector3(x0, 0f, z1);
                Vector3 a = new Vector3(x0 + inset, top, z0 + inset), b = new Vector3(x1 - inset, top, z0 + inset), cc = new Vector3(x1 - inset, top, z1 - inset), dd = new Vector3(x0 + inset, top, z1 - inset);
                Face4(s, a, b, cc, dd, c, Vector3.up);
                Face4(s, A, B, b, a, Shade(c, .82f), Vector3.back); Face4(s, B, C, cc, b, Shade(c, .86f), Vector3.right);
                Face4(s, C, D, dd, cc, Shade(c, .92f), Vector3.forward); Face4(s, D, A, a, dd, Shade(c, .86f), Vector3.left);
            }
            // Courses a metre deep across the square, their slabs of all lengths, and none wholly under the fountain.
            for (float z = r.yMin + .5f; z < r.yMax - .5f - .01f; z += 1f)
                for (float x = r.xMin + .5f - (float)rng.NextDouble() * .6f; x < r.xMax - .5f;)
                {
                    float len = Range(rng, .8f, 1.5f), a = Mathf.Max(x, r.xMin + .5f), b = Mathf.Min(x + len, r.xMax - .5f); x += len;
                    if (b - a < .3f) continue;
                    Vector2 mid = new Vector2((a + b) * .5f, z + .5f);
                    if (Vector2.Distance(mid, FountainAt) < FountainRadius - .5f) continue;
                    Color c = Shade(Mix(Mix(ArtPalette.StonePale, ArtPalette.StoneWarm, (float)rng.NextDouble() * .6f), ArtPalette.StoneCool, (float)rng.NextDouble() * .25f), Range(rng, .92f, 1.03f)).Gloss(.08f);
                    Slab(a, z, b, z + 1f, Range(rng, .045f, .06f), c);
                }
            // The kerb round the edge.
            for (float x = r.xMin; x < r.xMax - .01f; x += .5f)
                foreach (float z in new[]{ r.yMin, r.yMax - .5f })
                    Slab(x, z, x + .5f, z + .5f, .07f, Shade(ArtPalette.StoneDark, Range(rng, .95f, 1.1f)).Gloss(.06f));
            for (float z = r.yMin + .5f; z < r.yMax - .51f; z += .5f)
                foreach (float x in new[]{ r.xMin, r.xMax - .5f })
                    Slab(x, z, x + .5f, z + .5f, .07f, Shade(ArtPalette.StoneDark, Range(rng, .95f, 1.1f)).Gloss(.06f));
            return s.Build("Town square paving");
        }
        // ---- The square's fountain: a round basin of dressed stone, water in it, a pillar with a bowl and a spout.
        static Mesh Fountain()
        {
            var s = Crafted(6603);
            Color stone = ArtPalette.StonePale.Gloss(.1f), stoneDark = ArtPalette.StoneWarm.Gloss(.08f), water = ArtPalette.Teal.Gloss(.85f);
            float R = FountainRadius;
            s.Lathe(new[]{ V(0, 0), V(R, 0), V(R + .06f, .08f), V(R, .12f), V(R - .03f, .52f), V(R + .1f, .56f), V(R + .1f, .64f), V(R - .22f, .64f), V(R - .22f, .3f), V(0, .3f) }, 10,
                (t, a) => t > .55f && t < .8f ? stone : stoneDark, .02f, 3);
            s.Lathe(new[]{ V(R - .22f, .5f), V(0, .5f) }, 10, (t, a) => water);
            s.Lathe(new[]{ V(0, .5f), V(.3f, .5f), V(.26f, .6f), V(.2f, 1.1f), V(.26f, 1.16f), V(.62f, 1.22f), V(.6f, 1.32f), V(.18f, 1.3f), V(.14f, 1.62f), V(.2f, 1.7f), V(0, 1.8f) }, 10,
                (t, a) => t > .5f && t < .75f ? stoneDark : stone, 0f, 5);
            s.Lathe(new[]{ V(.55f, 1.28f), V(0, 1.28f) }, 10, (t, a) => water);
            // Water falling from the bowl into the basin, and ripples where it lands.
            for (int i = 0; i < 6; i++)
            {
                float a = i * Mathf.PI / 3f;
                Vector3 lip = new Vector3(Mathf.Cos(a) * .63f, 1.23f, Mathf.Sin(a) * .63f), fall = new Vector3(Mathf.Cos(a) * .82f, .52f, Mathf.Sin(a) * .82f);
                s.Tube(new[]{ lip, Vector3.Lerp(lip, fall, .5f) + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * .08f, fall }, t => .025f + t * .01f, 6, t => ArtPalette.WaterFoam.Gloss(.8f));
            }
            s.Lathe(new[]{ V(1.05f, .505f), V(.72f, .505f) }, 10, (t, a) => ArtPalette.WaterFoam.Gloss(.8f));
            return s.Build("Town fountain");
        }
        // ---- A field: soil laid in rows, each row mounded, with young plants along it.
        static Mesh Field(Rect r, int seed)
        {
            var s = Crafted(seed, false);
            var rng = new System.Random(seed);
            Color soil = ArtPalette.Soil.Gloss(.02f), soilDark = ArtPalette.SoilDark.Gloss(.02f);
            Face4(s, new Vector3(r.xMin, .012f, r.yMin), new Vector3(r.xMax, .012f, r.yMin), new Vector3(r.xMax, .012f, r.yMax), new Vector3(r.xMin, .012f, r.yMax), soilDark, Vector3.up);
            for (float z = r.yMin + .45f; z < r.yMax - .3f; z += .75f)
            {
                var ridge = new List<Vector3>();
                for (float x = r.xMin + .3f; x <= r.xMax - .3f + .01f; x += (r.width - .6f) / 8f) ridge.Add(new Vector3(x, .03f, z + Range(rng, -.03f, .03f)));
                s.Tube(ridge.ToArray(), t => .19f, 6, t => soil, true);
                Color leaf = Mix(ArtPalette.GrassDeep, ArtPalette.GrassLight, (float)rng.NextDouble()).Gloss(.1f);
                for (float x = r.xMin + .5f; x < r.xMax - .4f; x += Range(rng, .45f, .6f))
                    s.Blob(new Vector3(x, .2f, z), new Vector3(.1f, .08f, .1f) * Range(rng, .8f, 1.2f), 6, 3, rng, d => d.y > .2f ? Shade(leaf, 1.1f) : leaf, .2f);
            }
            return s.Build("Town field");
        }

        // ---- Named places for the townsfolk, gathered as the town is built.
        sealed class TownSpots
        {
            public readonly List<TownSpot> list = new List<TownSpot>();
            readonly Dictionary<string, int> index = new Dictionary<string, int>();
            public int Add(string name, Vector3 at, float yaw, float roam = 0f)
            {
                if (index.TryGetValue(name, out int old)) { list[old] = new TownSpot { name = name, at = at, yaw = yaw, node = -1, roam = roam }; return old; }
                index[name] = list.Count; list.Add(new TownSpot { name = name, at = at, yaw = yaw, node = -1, roam = roam });
                return list.Count - 1;
            }
            public int this[string name]
            {
                get
                {
                    if (index.TryGetValue(name, out int i)) return i;
                    Debug.LogError("CozyQuest: the town has no place called " + name);
                    return 0;
                }
            }
            public bool Has(string name) => index.ContainsKey(name);
        }

        // ---- Props: build kit blocks and furnishings, put together in clusters (one renderer each), with their colliders
        // and, for the lamps, their lights.
        sealed class TownProps
        {
            readonly BlockCatalog blocks; readonly FurnitureCatalog furniture; readonly Transform town; readonly List<Light> lights;
            readonly Dictionary<string, (List<TownModels.Piece> pieces, List<Bounds> boxes)> clusters = new Dictionary<string, (List<TownModels.Piece>, List<Bounds>)>();
            public int Count { get; private set; }
            public int Clusters => clusters.Count;
            public TownProps(BlockCatalog blocks, FurnitureCatalog furniture, Transform town, List<Light> lights) { this.blocks = blocks; this.furniture = furniture; this.town = town; this.lights = lights; }
            (List<TownModels.Piece> pieces, List<Bounds> boxes) Cluster(string name)
            {
                if (!clusters.TryGetValue(name, out var c)) clusters[name] = c = (new List<TownModels.Piece>(), new List<Bounds>());
                return c;
            }
            /// <summary>A build kit block (its front to <paramref name="facing"/>, 0 north, 90 east): solid as its boxes, or
            /// only at its trunk (a tree), or not at all.</summary>
            public void Block(string cluster, string id, Vector3 at, float facing, string solid = "boxes")
            {
                BlockType b = blocks.Find(id);
                if (b == null) { Debug.LogWarning("CozyQuest: the town has no block " + id); return; }
                var c = Cluster(cluster);
                c.pieces.Add(new TownModels.Piece { mesh = b.mesh, at = at, yaw = facing });
                if (b.collider && (b.shape == BlockShape.Door || b.shape == BlockShape.Gate))
                    c.pieces.Add(new TownModels.Piece { mesh = b.collider, at = at + Yaw(facing) * new Vector3(-.4f, 0f, 0f), yaw = facing });
                if (solid == "trunk") c.boxes.Add(new Bounds(at + Vector3.up * .6f, new Vector3(.32f, 1.2f, .32f)));
                else if (solid == "boxes") c.boxes.Add(Turned(b.mesh.bounds, at, facing));
                if (b.glow != Vector3.zero) Lamp(cluster, at + Yaw(facing) * b.glow);
                Count++;
            }
            /// <summary>A furnishing, its front to <paramref name="facing"/> (they are made facing -z).</summary>
            public void Furnishing(string cluster, string id, Vector3 at, float facing, bool solid = true)
            {
                FurnitureCatalog.Entry e = furniture.Find(id);
                if (e == null || !e.mesh) { Debug.LogWarning("CozyQuest: the town has no furnishing " + id); return; }
                var c = Cluster(cluster);
                c.pieces.Add(new TownModels.Piece { mesh = e.mesh, at = at, yaw = facing + 180f });
                if (solid && !e.open) c.boxes.Add(Turned(e.mesh.bounds, at, facing + 180f));
                if (e.glow != Vector3.zero) Lamp(cluster, at + Yaw(facing + 180f) * e.glow);
                Count++;
            }
            void Lamp(string cluster, Vector3 at)
            {
                var go = new GameObject("Town lamp", typeof(Light));
                go.transform.SetParent(town, false); go.transform.position = at;
                Light l = go.GetComponent<Light>(); l.type = LightType.Point; l.color = new Color(1f, .82f, .54f); l.range = 6f; l.intensity = .9f; l.shadows = LightShadows.None;
                lights.Add(l);
            }
            static Bounds Turned(Bounds local, Vector3 at, float yaw)
            {
                var b = new Bounds(at + Yaw(yaw) * local.center, Vector3.zero);
                foreach (float x in new[]{ -1f, 1f }) foreach (float y in new[]{ -1f, 1f }) foreach (float z in new[]{ -1f, 1f })
                    b.Encapsulate(at + Yaw(yaw) * (local.center + Vector3.Scale(local.extents, new Vector3(x, y, z))));
                b.size = new Vector3(Mathf.Max(b.size.x - .1f, .1f), b.size.y, Mathf.Max(b.size.z - .1f, .1f));
                return b;
            }
            public void Finish()
            {
                Transform group = Node("Dressing", Vector3.zero, town);
                foreach (var pair in clusters)
                {
                    var go = new GameObject(pair.Key, typeof(MeshFilter), typeof(MeshRenderer));
                    go.transform.SetParent(group, false);
                    go.GetComponent<MeshRenderer>().sharedMaterial = palette[CraftMat];
                    var models = go.AddComponent<TownModels>(); models.pieces = pair.Value.pieces.ToArray(); models.Build();
                    foreach (Bounds b in pair.Value.boxes) { var box = go.AddComponent<BoxCollider>(); box.center = b.center; box.size = b.size; }
                }
            }
        }

        // ---- Where every prop goes, and the places the townsfolk use by them.
        static void TownDressing(TownProps p, TownSpots spots)
        {
            Vector3 P(float x, float z, float y = 0f) => new Vector3(x, y, z);
            TownLot LotOf(string id) => Array.Find(TownLots, l => l.id == id);

            // The square: market stalls down its east side, benches, flower beds, a picnic table by the inn, lamps at its
            // corners and trees beyond them, the notice board at the town hall and the well by the west road.
            for (int i = 0; i < 3; i++)
            {
                float z = -47.8f - i * 4.2f;
                p.Furnishing("Square", "market_stall", P(7.3f, z), 270f);
                spots.Add("stall " + (i + 1), P(8.35f, z), 270f);
            }
            foreach (var (x, z, facing, name) in new[]{ (-4.5f, -45.2f, 180f, "sq1"), (-6.5f, -58.8f, 0f, "sq2"), (3.5f, -58.8f, 0f, "sq3"), (-9.9f, -55.5f, 90f, "sq4") })
            {
                p.Furnishing("Square", "long_bench", P(x, z), facing);
                // Two seats, each facing the way the bench does.
                Vector3 along = Yaw(facing) * Vector3.right * .45f;
                spots.Add("bench " + name + "a", P(x, z) - along, facing);
                spots.Add("bench " + name + "b", P(x, z) + along, facing);
            }
            foreach (var (x, z, name) in new[]{ (-9.3f, -45.8f, "sq1"), (9.4f, -58.4f, "sq2") })
            {
                p.Block("Square", "flower_bed", P(x, z), 0f, "none");
                spots.Add("bed " + name, P(x + (x < 0 ? 1.1f : -1.1f), z), x < 0 ? -90f : 90f);
            }
            p.Furnishing("Square", "picnic_table", P(-9f, -48.2f), 180f);
            foreach (var (dx, dz, yaw, n) in new[]{ (-1.45f, 0f, 90f, 1), (1.45f, 0f, 270f, 2), (0f, 1.15f, 180f, 3), (0f, -1.15f, 0f, 4) })
                spots.Add("ring C" + n, P(-9f + dx, -48.2f + dz), yaw);
            TownRing(spots, "ring A", P(-4.2f, -55.2f), 1.1f, 4);
            TownRing(spots, "ring B", P(3.6f, -49.2f), 1.35f, 6);
            spots.Add("square play", P(-3f, -48.4f), 0f, 2.4f);
            p.Furnishing("Square", "notice_board", P(-4.2f, -59.6f), 0f);
            spots.Add("notice board", P(-4.2f, -58.7f), 180f);
            p.Block("Square", "stone_well", P(-14.6f, -48.7f), 180f);
            spots.Add("well", P(-14.6f, -50f), 0f);
            foreach (var (x, z) in new[]{ (-10.2f, -44.8f), (10.2f, -44.8f), (-10.2f, -59.2f), (10.2f, -59.2f) }) p.Block("Square", "iron_lamp_post", P(x, z), x < 0 ? 90f : 270f, "trunk");
            foreach (var (x, z, id) in new[]{ (-12.8f, -44.2f, "young_tree"), (12.8f, -44.2f, "birch_tree"), (12.9f, -59.9f, "young_tree") }) p.Block("Square", id, P(x, z), 0f, "trunk");

            // The inn: a sign, bunting along its front, its woodpile and chopping block at the side.
            p.Block("Inn", "iron_hanging_sign", OnLot(LotOf("inn"), new Vector3(-1.4f, 1.1f, -3.5f)), LotOf("inn").yaw + 180f, "none");
            for (int i = 0; i < 7; i++) p.Block("Inn", "bunting", OnLot(LotOf("inn"), new Vector3(-3f + i, 1.35f, -3.45f)), 0f, "none");
            p.Furnishing("Inn", "woodpile", P(-2.6f, -38.4f), 90f);
            p.Block("Inn", "chopping_block", P(-2.4f, -40.6f), 0f);
            spots.Add("inn woodpile", P(-1.9f, -41.3f), -35f);
            // The bakery's counter out front, and the store's.
            p.Furnishing("Bakery", "trade_counter", P(6f, -44.35f), 180f);
            spots.Add("bakery counter", P(6f, -43.65f), 180f);
            p.Furnishing("Bakery", "harvest_basket", P(10.6f, -44.2f), 180f);
            p.Furnishing("Store", "trade_counter", P(10f, -59.65f), 0f);
            spots.Add("store counter", P(10f, -60.35f), 0f);
            p.Furnishing("Store", "delivery_crate", P(5.4f, -59.9f), 0f);
            p.Furnishing("Store", "rain_barrel", P(11.9f, -60.8f), 0f);
            // The smithy: the forge at the back, the anvil the smith works at, the tool rack, a trough and a woodpile.
            TownLot smithy = LotOf("smithy");
            p.Furnishing("Smithy", "small_forge", OnLot(smithy, new Vector3(-1.8f, 0f, 1.4f)), smithy.yaw + 180f);
            p.Furnishing("Smithy", "metal_anvil", OnLot(smithy, new Vector3(-.6f, 0f, -.5f)), smithy.yaw + 180f);
            p.Furnishing("Smithy", "tool_rack", OnLot(smithy, new Vector3(1.5f, 0f, 1.75f)), smithy.yaw + 180f);
            spots.Add("anvil", OnLot(smithy, new Vector3(-.6f, 0f, -1.35f)), smithy.yaw);
            spots.Add("forge", OnLot(smithy, new Vector3(-1.8f, 0f, .45f)), smithy.yaw);

            // Lamps along the streets, and trees and flowers between the houses.
            foreach (var (x, z, facing) in new[]{ (1.9f, -27f, 270f), (-1.9f, -36.5f, 90f), (-15.2f, -50.2f, 180f), (-32.5f, -53.8f, 0f), (15.2f, -53.8f, 0f), (32.5f, -50.2f, 180f),
                (1.9f, -68.5f, 270f), (-1.9f, -80f, 90f), (12f, -84.4f, 180f), (-19.8f, -75.9f, 0f) })
                p.Block("Street lamps", "iron_lamp_post", P(x, z), facing, "trunk");
            foreach (var (x, z, id) in new[]{ (-12.5f, -30f, "young_tree"), (12.5f, -31f, "fir_tree"), (-13f, -37f, "birch_tree"), (13f, -36.5f, "young_tree"),
                (-23.5f, -43.5f, "young_tree"), (-32.5f, -43.8f, "birch_tree"), (23.5f, -43.4f, "fir_tree"), (32.5f, -43.6f, "young_tree"),
                (-23.5f, -61.5f, "birch_tree"), (-32.5f, -61.2f, "young_tree"), (23.5f, -61.6f, "young_tree"), (32.5f, -61.4f, "birch_tree"),
                (-41.5f, -44f, "fir_tree"), (41.5f, -44.5f, "fir_tree"), (-41.2f, -61f, "young_tree"), (41.6f, -61.5f, "birch_tree"),
                (12.8f, -74f, "young_tree"), (-12.2f, -86f, "fir_tree") })
                p.Block("Trees", id, P(x, z), (x * 37f + z * 11f) % 360f, "trunk");
            // The park: a pavilion, benches along the path, flower beds, trees, a birdbath.
            p.Furnishing("Park", "garden_pavilion", P(-22f, -70.8f), 180f);
            spots.Add("pavilion", P(-22f, -72.6f), 180f);
            foreach (var (x, z, facing, name) in new[]{ (-15.5f, -74.3f, 180f, "park1"), (-29.6f, -79.5f, 90f, "park2"), (-17.5f, -84.3f, 0f, "park3") })
            {
                p.Furnishing("Park", "long_bench", P(x, z), facing);
                Vector3 along = Yaw(facing) * Vector3.right * .45f;
                spots.Add("bench " + name + "a", P(x, z) - along, facing);
                spots.Add("bench " + name + "b", P(x, z) + along, facing);
            }
            p.Furnishing("Park", "birdbath", P(-17.2f, -78.2f), 0f);
            foreach (var (x, z, name) in new[]{ (-13.2f, -79.8f, "park1"), (-25f, -69.2f, "park2") })
            {
                p.Block("Park", "flower_bed", P(x, z), 0f, "none");
                spots.Add("bed " + name, P(x, z + 1.1f), 180f);
            }
            spots.Add("park play", P(-21.5f, -78.8f), 0f, 3.2f);
            foreach (var (x, z, id) in new[]{ (-14f, -69f, "young_tree"), (-18.5f, -68.5f, "birch_tree"), (-28.5f, -69.5f, "young_tree"), (-30.5f, -74f, "fir_tree"),
                (-31f, -85f, "young_tree"), (-24f, -86.5f, "birch_tree"), (-13.5f, -86f, "young_tree") })
                p.Block("Park", id, P(x, z), (x * 17f) % 360f, "trunk");

            // The farm: the barn's hay and cart, a trough, the scarecrow in a field, the woodpile the carpenter works.
            foreach (var (x, z, facing) in new[]{ (22.8f, -79.6f, 90f), (22.8f, -81.1f, 90f), (23.2f, -80.35f, 0f) }) p.Block("Farm", "hay_bale", P(x, z, facing == 0f ? .5f : 0f), facing);
            p.Furnishing("Farm", "wheelbarrow", P(13.2f, -83.8f), 200f);
            p.Furnishing("Farm", "feed_trough", P(13.2f, -79f), 90f);
            spots.Add("trough", P(12.2f, -79f), 90f);
            p.Furnishing("Farm", "scarecrow", P(12f, -92.2f), 0f);
            p.Furnishing("Farm", "woodpile", P(26f, -79.2f), 180f);
            p.Block("Farm", "chopping_block", P(26f, -81.2f), 0f);
            spots.Add("barn woodpile", P(26.6f, -81.9f), -40f);
            spots.Add("field 1 a", P(9f, -91f), 90f); spots.Add("field 1 b", P(13f, -93.2f), 90f); spots.Add("field 1 c", P(16.4f, -91f), 270f);
            spots.Add("field 2 a", P(28f, -91f), 90f); spots.Add("field 2 b", P(33f, -93f), 270f);
            p.Furnishing("Farm", "long_bench", P(22.5f, -88f), 0f);
            spots.Add("farm bench a", P(22.05f, -88f), 0f); spots.Add("farm bench b", P(22.95f, -88f), 0f);
            foreach (var (x, z, id) in new[]{ (28f, -68f, "young_tree"), (32f, -68f, "young_tree"), (36f, -68f, "young_tree"), (28f, -72.5f, "young_tree"), (32f, -72.5f, "young_tree"), (36f, -72.5f, "young_tree") })
                p.Block("Orchard", id, P(x, z), (x * 29f) % 360f, "trunk");
            spots.Add("orchard", P(30f, -70.2f), 90f);

            // Beyond the town: where the herbalist gathers, the watch's rounds, the green and the pond's dock in the village.
            spots.Add("herb meadow", P(-44f, -68f), 270f);
            spots.Add("herb meadow 2", P(-43.2f, -82f), 200f);
            foreach (var (x, z, yaw, n) in new[]{ (0f, -45.6f, 180f, 1), (-38f, -52f, 90f, 2), (0f, -58.6f, 0f, 3), (38f, -52f, 270f, 4), (0f, -80f, 180f, 5), (0f, -30f, 0f, 6) })
                spots.Add("round " + n, P(x, z), yaw);
            spots.Add("village green", P(1.2f, -4.2f), 90f);
            spots.Add("dock end", P(10.5f, .3f, .2f), 90f);
        }
        static void TownRing(TownSpots spots, string name, Vector3 centre, float radius, int count)
        {
            for (int i = 0; i < count; i++)
            {
                float a = i * Mathf.PI * 2f / count + .4f;
                Vector3 at = centre + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * radius;
                Vector3 to = centre - at;
                spots.Add(name + (i + 1), at, Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg);
            }
        }

        // ---- The paths the townsfolk walk: nodes every few metres along every street, a grid over the square, the
        // village lane up to the green and the east path to the pond's dock; each place tied to its nearest node.
        static void TownGraph(TownLife life, TownSpots spots)
        {
            var nodes = new List<Vector3>(); var links = new List<int>(); var chainOf = new List<int>();
            int chain = 0;
            int Add(Vector2 p) { nodes.Add(new Vector3(p.x, 0f, p.y)); chainOf.Add(chain); return nodes.Count - 1; }
            void Link(int a, int b) { if (a >= 0 && b >= 0 && a != b) { links.Add(a); links.Add(b); } }
            List<int> Chain(IList<Vector2> line, float every = 3f)
            {
                chain++;
                var ids = new List<int>();
                float carried = every;
                for (int i = 0; i < line.Count; i++)
                {
                    if (i > 0) carried += Vector2.Distance(line[i - 1], line[i]);
                    if (carried >= every || i == line.Count - 1) { ids.Add(Add(line[i])); carried = 0f; if (ids.Count > 1) Link(ids[ids.Count - 2], ids[ids.Count - 1]); }
                }
                return ids;
            }
            foreach (var street in TownStreets) Chain(Smooth(street.spine, .3f));
            // The square, a grid of nodes every three metres, clear of the fountain and the stalls.
            chain++;
            var grid = new Dictionary<Vector2Int, int>();
            for (int ix = -3; ix <= 3; ix++)
                for (int iz = -2; iz <= 2; iz++)
                {
                    var p = new Vector2(ix * 3f, -52f + iz * 3f);
                    if (Vector2.Distance(p, FountainAt) < FountainRadius + .8f || p.x > 6f && p.x < 9f) continue;
                    grid[new Vector2Int(ix, iz)] = Add(p);
                }
            foreach (var pair in grid)
                foreach (var step in new[]{ new Vector2Int(1, 0), new Vector2Int(0, 1), new Vector2Int(1, 1), new Vector2Int(1, -1) })
                    if (grid.TryGetValue(pair.Key + step, out int other)) Link(pair.Value, other);
            // Up the village lane to the green, the east path, and down to the pond's dock.
            List<Vector2> lane = PathLines[0];
            var laneTo = new List<Vector2>();
            foreach (Vector2 q in lane) { laneTo.Add(q); if (q.y > 5.4f) break; }
            List<int> laneIds = Chain(laneTo);
            List<int> eastIds = Chain(PathLines[3]);
            List<int> dockIds = Chain(new[]{ V(8.8f, 5.6f), V(8.2f, 3.4f), V(8.1f, 1.2f), V(8.9f, .3f) }, 2f);
            // Each garden's path from the door out through the gap in its fence.
            foreach (Vector2[] line in TownDoorPaths) Chain(Smooth(line, .3f), 1.5f);
            // Out along the west road's end to the meadow where the herbalist gathers.
            Chain(new[]{ V(-42.5f, -52f), V(-43f, -60f), V(-44f, -67f), V(-43.6f, -75f), V(-43.2f, -81f) }, 3f);
            // Wherever two chains come within a step of each other, they join.
            for (int a = 0; a < nodes.Count; a++)
                for (int b = a + 1; b < nodes.Count; b++)
                    if (chainOf[a] != chainOf[b] && Flat(nodes[a], nodes[b]) < 2.2f) Link(a, b);
            // The streets into the square: each street's end to the square's nearest node.
            foreach (Vector2 end in new[]{ V(0f, -44f), V(0f, -60f), V(-11f, -52f), V(11f, -52f) })
            {
                int street = Nearest(nodes, new Vector3(end.x, 0f, end.y), n => !grid.ContainsValue(n));
                int square = Nearest(nodes, new Vector3(end.x, 0f, end.y), n => grid.ContainsValue(n));
                Link(street, square);
            }
            Link(Nearest(nodes, new Vector3(.1f, 0f, -19f), n => laneIds.Contains(n)), Nearest(nodes, new Vector3(.1f, 0f, -19f), n => !laneIds.Contains(n)));
            Link(eastIds[0], Nearest(nodes, nodes[eastIds[0]], n => laneIds.Contains(n)));
            Link(dockIds[0], Nearest(nodes, nodes[dockIds[0]], n => eastIds.Contains(n)));

            // Each place to its nearest node (the one it is reached from).
            var list = spots.list;
            for (int i = 0; i < list.Count; i++)
            {
                TownSpot s = list[i];
                s.node = Nearest(nodes, s.at, n => true);
                list[i] = s;
            }
            life.nodes = nodes.ToArray(); life.links = links.ToArray(); life.spots = list.ToArray();
        }
        static float Flat(Vector3 a, Vector3 b) => new Vector2(a.x - b.x, a.z - b.z).magnitude;
        static int Nearest(List<Vector3> nodes, Vector3 at, Func<int, bool> allowed)
        {
            int best = -1; float bestD = float.MaxValue;
            for (int i = 0; i < nodes.Count; i++)
            {
                if (!allowed(i)) continue;
                float d = Flat(nodes[i], at);
                if (d < bestD) { bestD = d; best = i; }
            }
            return best;
        }

        // ---- The hammer keeps off the town's streets and square (the buildings and props are solid anyway).
        static void TownKeepClear()
        {
            var world = parent.GetComponentInChildren<BuildWorld>(true);
            if (!world) return;
            List<Bounds> town = TownPaved();
            // The village's own areas stay; the town's from an earlier build are let go (one of its street's first boxes
            // lies north of the town's edge, so they are told apart by matching, not by where they are).
            bool Ours(Bounds b) => b.center.z <= -23.5f || town.Exists(t => (t.center - b.center).sqrMagnitude < .0001f && (t.size - b.size).sqrMagnitude < .0001f);
            var areas = new List<Bounds>();
            foreach (Bounds b in world.keepClear) if (!Ours(b)) areas.Add(b);
            areas.AddRange(town);
            world.keepClear = areas.ToArray();
            EditorUtility.SetDirty(world);
            // The same square and streets keep the streamed world's grass from poking up through them.
            var streamer = parent.GetComponentInChildren<WorldStreamer>(true);
            if (!streamer) return;
            streamer.paved = town.ToArray();
            EditorUtility.SetDirty(streamer);
        }
    }
}
