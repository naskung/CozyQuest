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
            // This short lane is deliberately a little narrower and less paved than the town's main street.  It carries the
            // player out of the original village into homes and gardens, rather than dropping them into a row of town blocks.
            ("Village threshold", .9f, new[]{ V(.1f, -10.5f), V(-.1f, -13.4f), V(.15f, -16.4f), V(.1f, -19f) }, true, false, .55f),
            ("Main street north", 1.3f, new[]{ V(.1f, -19f), V(0f, -24f), V(-.2f, -30f), V(.1f, -36f), V(0f, -44f) }, false, false, 1f),
            ("Main street south", 1.3f, new[]{ V(0f, -60f), V(.2f, -66f), V(-.1f, -72f), V(.15f, -78f), V(0f, -84f), V(-.2f, -91f) }, false, true, 1f),
            ("West road", 1.1f, new[]{ V(-11f, -52f), V(-18f, -52.2f), V(-26f, -51.8f), V(-34f, -52.1f), V(-42.5f, -52f) }, false, true, .8f),
            ("East road", 1.1f, new[]{ V(11f, -52f), V(18f, -51.8f), V(26f, -52.2f), V(34f, -52f), V(42.5f, -52.3f) }, false, true, .8f),
            ("Farm track", .8f, new[]{ V(1.2f, -84.5f), V(8f, -86f), V(16f, -86.4f), V(24f, -85.6f), V(31f, -84.8f) }, false, true, .35f),
            ("Park path", .7f, new[]{ V(-1.2f, -76.5f), V(-8f, -76.6f), V(-14f, -76.3f), V(-19f, -74.8f), V(-24.5f, -75.2f), V(-28f, -78.5f), V(-25.5f, -82.5f), V(-19.5f, -82.8f), V(-15.5f, -80.5f) }, false, true, .5f),
        };
        static readonly Rect TownSquare = Rect.MinMaxRect(-11f, -60f, 11f, -44f);
        static readonly Vector2 FountainAt = new Vector2(0f, -52f);
        const float FountainRadius = 2.3f;
        static readonly Rect[] TownFields = { Rect.MinMaxRect(5f, -95f, 19f, -89f), Rect.MinMaxRect(23f, -95f, 37f, -88.5f) };

        // A lot: w squares of the town kit along its front, d deep (each three metres), and how many storeys; w and d kept
        // in metres for the gardens and the paths.
        struct TownLot { public string id, style; public Vector2 at; public float yaw; public int w, d, squaresW, squaresD, storeys; }
        static TownLot Lot(string id, string style, float x, float z, float yaw, int squaresW, int squaresD, int storeys = 1) =>
            new TownLot { id = id, style = style, at = new Vector2(x, z), yaw = yaw, squaresW = squaresW, squaresD = squaresD, w = squaresW * 3, d = squaresD * 3, storeys = storeys };
        /// <summary>Where a lot's door is across its front, in its own space: the middle square's (the right one of two).</summary>
        static float DoorX(TownLot lot) => (lot.squaresW / 2 - (lot.squaresW - 1) * .5f) * 3f;
        // Each faces its street: yaw 0 its door to the south, 90 to the west, 180 to the north, -90 to the east. Turned a
        // degree or three and set back a little each, and some of two storeys, so no row is ruled straight.
        static readonly TownLot[] TownLots =
        {
            // The first homes make the starting area part of Willowmere.  They face the lane at human scale, with gardens,
            // instead of making the player enter through a wall of oversized roofs.
            Lot("arrival_cottage_w", "cottage", -5.7f, -15.2f, -90f, 1, 2), Lot("arrival_cottage_e", "plank", 5.7f, -15.5f, 90f, 1, 2),
            Lot("house_n1", "cottage", -6.1f, -27.3f, -92f, 1, 2), Lot("house_n2", "brick", 6.1f, -27.8f, 91.5f, 1, 2),
            Lot("house_n3", "timber", -7.8f, -34.4f, -88f, 1, 2), Lot("house_n4", "plank", 7.3f, -34.1f, 93f, 1, 2),
            Lot("inn", "inn", -8f, -40.5f, 0f, 3, 2, 2), Lot("bakery", "bakery", 8f, -40.5f, -1.5f, 3, 2),
            Lot("town_hall", "hall", -8f, -64f, 180f, 3, 2, 2), Lot("store", "store", 8f, -63.5f, 181f, 3, 2),
            Lot("smithy", "smithy", -19f, -46.5f, 2f, 2, 2),
            Lot("house_w1", "log", -28f, -46.3f, 3f, 2, 2), Lot("house_w2", "stone", -37.2f, -46.8f, -2.5f, 2, 2),
            Lot("house_w3", "cottage", -19.1f, -57.7f, 178f, 2, 2, 2), Lot("house_w4", "brick", -28.2f, -57.4f, 182f, 2, 2), Lot("house_w5", "timber", -37f, -57.8f, 177f, 2, 2, 2),
            Lot("house_e1", "plank", 19.2f, -46.4f, -2f, 2, 2), Lot("house_e2", "cottage", 28f, -46.8f, 2.5f, 2, 2, 2), Lot("house_e3", "log", 37.1f, -46.4f, -3f, 2, 2),
            Lot("house_e4", "stone", 19f, -57.6f, 181.5f, 2, 2), Lot("house_e5", "timber", 28.2f, -57.3f, 178f, 2, 2, 2), Lot("house_e6", "brick", 37f, -57.7f, 183f, 2, 2),
            Lot("house_s1", "brick", -7.6f, -72f, -88f, 2, 2), Lot("house_s2", "cottage", 7.5f, -70.8f, 92f, 2, 2),
            Lot("house_s3", "plank", -7.4f, -82.2f, -91.5f, 2, 2), Lot("house_s4", "stone", 7.6f, -78.4f, 88f, 2, 2),
            Lot("barn", "barn", 18f, -80.5f, -2f, 3, 2),
        };
        // How each style is built of the town kit.
        static KitHouseSpec SpecOf(TownLot lot)
        {
            var h = new KitHouseSpec { w = lot.squaresW, d = lot.squaresD, storeys = lot.storeys, seed = (int)(LotHash(lot.id) & 0x7fffffff) };
            switch (lot.style)
            {
                case "cottage": h.steep = true; break;
                case "brick": h.upper = "wood"; break;
                case "stone": break;
                case "log": h.lower = "wood"; h.steep = true; break;
                case "timber": h.upper = "wood"; h.steep = true; break;
                case "plank": h.lower = "wood"; break;
                case "inn": h.upper = "wood"; h.steep = true; h.dormer = true; break;
                case "bakery": h.dormer = true; break;
                case "store": h.lower = "wood"; h.dormer = true; break;
                case "hall": h.steep = true; h.dormer = true; h.shutters = false; break;
                case "smithy": h.lower = "wood"; h.front = "-doorway-square-wide"; break;
                case "barn": h.lower = "wood"; h.steep = true; h.chimney = false; h.front = "-doorway-square-wide-curved"; break;
            }
            return h;
        }
        static Quaternion Yaw(float yaw) => Quaternion.Euler(0f, yaw, 0f);
        /// <summary>Where the square's market stalls stand along its east side (their awnings too: TownMarketDetails).</summary>
        /// The first stays where it always stood, so the bakery's counter keeps its room in front; the others step south.
        static float MarketStallZ(int i) => -47.8f - i * 4.6f;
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
            // Our own: a basin, a pillar and a bowl the water falls from. (The kit's carved fountain, blown up to the square,
            // was a flat ring round a hollow drum.)
            var fountain = MeshObject("Town fountain", SaveMesh("Town fountain", Fountain()), new Vector3(FountainAt.x, 0f, FountainAt.y), Vector3.one, CraftMat, town);
            var basin = fountain.AddComponent<CapsuleCollider>(); basin.radius = FountainRadius + .1f; basin.height = 1.6f; basin.center = new Vector3(0f, .8f, 0f);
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
                var pieces = new List<TownModels.Piece>();
                Vector3 door = KitLotPieces(blocks, lot, pieces, out Vector3? flue, true);
                bool open = SpecOf(lot).front != null && lot.style == "smithy";
                var go = new GameObject(lot.id, typeof(MeshFilter), typeof(MeshRenderer));
                go.transform.SetParent(houses, false);
                go.transform.SetPositionAndRotation(new Vector3(lot.at.x, 0f, lot.at.y), Yaw(lot.yaw));
                go.GetComponent<MeshRenderer>().sharedMaterial = palette[CraftMat];
                var models = go.AddComponent<TownModels>(); models.pieces = pieces.ToArray(); models.bend = true; models.windowLight = glow;
                int height = lot.storeys * 3;
                // A closed building's inside is never seen: the inner faces of its walls are left out as it is put together
                // (the glass, in the middle of the walls, stays).
                if (!open) models.hollow = new Bounds(new Vector3(0f, height * .5f, 0f), new Vector3(lot.w - .5f, height - .1f, lot.d - .5f));
                models.Build();
                vertices += models.Vertices; buildings++;
                if (open)
                {
                    // An open front: the back and side walls stand, the front is posts.
                    var back = go.AddComponent<BoxCollider>(); back.center = new Vector3(0f, height * .5f, lot.d * .5f - .5f); back.size = new Vector3(lot.w, height, 1f);
                    foreach (float side in new[]{ -1f, 1f })
                    { var wall = go.AddComponent<BoxCollider>(); wall.center = new Vector3(side * (lot.w * .5f - .5f), height * .5f, 0f); wall.size = new Vector3(1f, height, lot.d); }
                }
                else { var box = go.AddComponent<BoxCollider>(); box.center = new Vector3(0f, height * .5f, 0f); box.size = new Vector3(lot.w - .1f, height, lot.d - .1f); }
                if (lot.style == "hall") TownHallTower(blocks, lot, houses, glow);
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

            // The build-kit structure keeps its colliders and interior cutaway. A hand-crafted facade is layered over
            // it for the visible town: plinth stones, timber framing, working shutters, flower boxes and tile eaves.
            DetailTownArchitecture(town, houses);

            // ---- Props, lamps and green things, in clusters.
            var props = new TownProps(blocks, furniture, town, lights);
            TownDressing(props, spots);
            List<Bounds> paved = TownPaved();
            TownGardens(props, town, paved);
            props.Finish();
            TownAreas(town, houses, paved);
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
            // Keep this as part of the town build, not as a one-off art pass.  New streets and homes may exclude wild
            // growth, but a tree or loose rock that remains visible is always a normal world resource.
            string nature = EnforceNaturalWorldRules();
            // Nothing the town draws is walked through, and the townsfolk go round it (VillageBuilder.Solid.cs).
            string solid = MakeSolid() + "; " + ClearTownWays(life);
            return buildings + " buildings (" + vertices + " points), " + chimneys + " smoking chimneys, " + props.Count + " props in " + props.Clusters + " clusters, "
                + lights.Count + " lamps, "
                + life.nodes.Length + " path nodes, " + life.spots.Length + " places, " + folk + " townsfolk; " + nature + "; " + solid;
        }

        // ---- A building of the town kit: its pieces in its own space (centred on the lot), its door's middle at the foot
        // of its front, and where its chimney's mouth is.
        static Vector3 KitLotPieces(BlockCatalog blocks, TownLot lot, List<TownModels.Piece> pieces, out Vector3? chimney, bool tiledRoof = false)
        {
            chimney = null;
            foreach (KitPart part in KitHouse(SpecOf(lot)))
            {
                // Under the hand-laid tile roof (VillageBuilder.TownDetail.cs) the kit's own plain roof would stand over it:
                // left out, the chimney kept.
                if (tiledRoof && part.model.StartsWith("roof")) continue;
                BlockType b = blocks.Find(KitBlockOf(part.model) ?? "");
                if (b == null) { Debug.LogWarning("CozyQuest: the town has no kit block for " + part.model); continue; }
                var at = new Vector3((part.square.x - (lot.squaresW - 1) * .5f) * 3f, part.square.y * 3f, (part.square.z - (lot.squaresD - 1) * .5f) * 3f);
                pieces.Add(new TownModels.Piece { mesh = b.mesh, at = at, yaw = part.turn * 90f });
                // A door's leaf, shut.
                if (b.shape == BlockShape.Door && b.collider) pieces.Add(new TownModels.Piece { mesh = b.collider, at = at, yaw = part.turn * 90f });
                Vector3? mouth = ChimneySmoke.TopOf(b);
                if (mouth.HasValue) chimney = at + Yaw(part.turn * 90f) * mouth.Value;
            }
            return new Vector3(DoorX(lot), 0f, -lot.d * .5f);
        }
        // The town hall's tower at its front corner: a kit tower of three storeys under a steep point.
        static void TownHallTower(BlockCatalog blocks, TownLot lot, Transform under, Material glow)
        {
            var go = new GameObject("Town hall tower", typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(under, false);
            Vector3 foot = OnLot(lot, new Vector3(lot.w * .5f + 1.5f, 0f, -lot.d * .5f + 1.5f));
            go.transform.SetPositionAndRotation(foot, Yaw(lot.yaw));
            go.GetComponent<MeshRenderer>().sharedMaterial = palette[CraftMat];
            var pieces = new List<TownModels.Piece>();
            foreach (KitPart part in KitHouse(new KitHouseSpec { w = 1, d = 1, storeys = 3, steep = true, chimney = false, shutters = false, seed = 5101 }))
            {
                BlockType b = blocks.Find(KitBlockOf(part.model) ?? "");
                if (b == null) continue;
                pieces.Add(new TownModels.Piece { mesh = b.mesh, at = new Vector3(0f, part.square.y * 3f, 0f), yaw = part.turn * 90f });
                if (b.shape == BlockShape.Door && b.collider) pieces.Add(new TownModels.Piece { mesh = b.collider, at = new Vector3(0f, part.square.y * 3f, 0f), yaw = part.turn * 90f });
            }
            var models = go.AddComponent<TownModels>(); models.pieces = pieces.ToArray(); models.bend = true; models.windowLight = glow;
            models.hollow = new Bounds(new Vector3(0f, 4.5f, 0f), new Vector3(2.5f, 8.9f, 2.5f));
            models.Build();
            var box = go.AddComponent<BoxCollider>(); box.center = new Vector3(0f, 4.5f, 0f); box.size = new Vector3(2.9f, 9f, 2.9f);
        }

        // ---- The square: warm cobbles (the isometric village look, 2026-09-30). Rings of setts round the fountain with a
        // darker band at their edge, running courses of cobbles of all lengths beyond, a few cooler, darker or mossy, over a
        // bed the colour of the joints, and a kerb of darker stones round it all: from the high camera it reads as laid stone,
        // not a pale floor.
        static Mesh SquarePaving()
        {
            var s = Crafted(7719, false);
            var rng = new System.Random(7719);
            Rect r = TownSquare;
            Face4(s, new Vector3(r.xMin, .012f, r.yMin), new Vector3(r.xMax, .012f, r.yMin), new Vector3(r.xMax, .012f, r.yMax), new Vector3(r.xMin, .012f, r.yMax),
                Mix(ArtPalette.EarthPath, ArtPalette.StoneDark, .45f).Gloss(.02f), Vector3.up);
            // A sett: a flat, bevelled stone, turned to yaw degrees.
            void Sett(Vector2 at, float wide, float deep, float yaw, float top, Color c)
            {
                Quaternion turn = Quaternion.Euler(0f, yaw, 0f);
                Vector3 P(float x, float y, float z) => new Vector3(at.x, 0f, at.y) + turn * new Vector3(x, y, z);
                float w = wide * .5f, d = deep * .5f, inset = Mathf.Min(.045f, Mathf.Min(w, d) * .3f);
                Vector3 A = P(-w, .012f, -d), B = P(w, .012f, -d), C = P(w, .012f, d), D = P(-w, .012f, d);
                Vector3 a = P(-w + inset, top, -d + inset), b = P(w - inset, top, -d + inset), cc = P(w - inset, top, d - inset), dd = P(-w + inset, top, d - inset);
                Face4(s, a, b, cc, dd, c, Vector3.up);
                Face4(s, A, B, b, a, Shade(c, .8f), turn * Vector3.back); Face4(s, B, C, cc, b, Shade(c, .86f), turn * Vector3.right);
                Face4(s, C, D, dd, cc, Shade(c, .92f), turn * Vector3.forward); Face4(s, D, A, a, dd, Shade(c, .86f), turn * Vector3.left);
            }
            Color Cobble()
            {
                Color c = Mix(Mix(ArtPalette.StoneWarm, ArtPalette.StonePale, (float)rng.NextDouble() * .75f), ArtPalette.Clay, Range(rng, 0f, .18f));
                double roll = rng.NextDouble();
                if (roll < .1) c = Mix(c, ArtPalette.StoneCool, .5f);
                else if (roll < .16) c = Mix(c, ArtPalette.StoneMoss, .3f);
                return Shade(c, Range(rng, .84f, 1.02f)).Gloss(.1f);
            }
            // Rings round the fountain: setts along each ring, the outermost two a darker band.
            float inner = FountainRadius + .12f, outer = FountainRadius + 3.3f;
            int ringCount = Mathf.RoundToInt((outer - inner) / .42f);
            for (int ring = 0; ring < ringCount; ring++)
            {
                float radius = inner + (ring + .5f) * .42f;
                int count = Mathf.Max(8, Mathf.RoundToInt(2f * Mathf.PI * radius / .46f));
                float start = Range(rng, 0f, 360f);
                bool band = ring >= ringCount - 2 && ring < ringCount - 1;
                for (int k = 0; k < count; k++)
                {
                    float angle = start + k * 360f / count, rad = angle * Mathf.Deg2Rad;
                    var at = FountainAt + new Vector2(Mathf.Cos(rad), Mathf.Sin(rad)) * radius;
                    Color c = band ? Shade(Mix(ArtPalette.StoneDark, ArtPalette.ClayAged, .35f), Range(rng, .9f, 1.05f)).Gloss(.08f) : Cobble();
                    Sett(at, 2f * Mathf.PI * radius / count - .05f, .38f, -angle, Range(rng, .045f, .06f), c);
                }
            }
            // Running courses beyond, about forty centimetres deep, their stones of all lengths.
            for (float z = r.yMin + .5f; z < r.yMax - .5f - .01f; z += .42f)
                for (float x = r.xMin + .5f - (float)rng.NextDouble() * .4f; x < r.xMax - .5f;)
                {
                    float len = Range(rng, .34f, .62f), a = Mathf.Max(x, r.xMin + .5f), b = Mathf.Min(x + len, r.xMax - .5f); x += len;
                    if (b - a < .18f) continue;
                    Vector2 mid = new Vector2((a + b) * .5f, z + .21f);
                    if (Vector2.Distance(mid, FountainAt) < outer + .12f) continue;
                    Sett(mid, b - a - .05f, .37f, Range(rng, -2f, 2f), Range(rng, .045f, .06f), Cobble());
                }
            // The kerb round the edge.
            for (float x = r.xMin; x < r.xMax - .01f; x += .5f)
                foreach (float z in new[]{ r.yMin, r.yMax - .5f })
                    Sett(new Vector2(x + .25f, z + .25f), .48f, .48f, 0f, .075f, Shade(ArtPalette.StoneDark, Range(rng, .95f, 1.1f)).Gloss(.06f));
            for (float z = r.yMin + .5f; z < r.yMax - .51f; z += .5f)
                foreach (float x in new[]{ r.xMin, r.xMax - .5f })
                    Sett(new Vector2(x + .25f, z + .25f), .48f, .48f, 0f, .075f, Shade(ArtPalette.StoneDark, Range(rng, .95f, 1.1f)).Gloss(.06f));
            return s.Build("Town square paving");
        }
        // ---- The square's fountain: an eight-sided basin with a broad seat of a rim, a stem, a wide lower bowl, a smaller
        // upper bowl and a finial, water in all three and falling from both bowls.
        static Mesh Fountain()
        {
            var s = Crafted(6603);
            Color stone = Mix(ArtPalette.StonePale, ArtPalette.StoneWarm, .45f).Gloss(.1f), stoneWarm = Mix(ArtPalette.StoneWarm, ArtPalette.Clay, .18f).Gloss(.08f), water = ArtPalette.Teal.Gloss(.85f), foam = ArtPalette.WaterFoam.Gloss(.8f);
            float R = FountainRadius;
            // Nothing stands out past the basin's collider (R + .1), so the solid pass adds nothing round it.
            s.Lathe(new[]{ V(0, 0), V(R + .08f, 0), V(R + .08f, .1f), V(R - .02f, .16f), V(R - .04f, .5f), V(R + .08f, .54f), V(R + .08f, .68f), V(R - .3f, .68f), V(R - .3f, .3f), V(0, .3f) }, 8,
                (t, a) => t > .5f && t < .82f ? stone : stoneWarm, .015f, 3);
            s.Lathe(new[]{ V(R - .3f, .52f), V(0, .52f) }, 16, (t, a) => water);
            s.Lathe(new[]{ V(0, .5f), V(.42f, .5f), V(.36f, .7f), V(.24f, 1.05f), V(.3f, 1.12f), V(1.05f, 1.22f), V(1.08f, 1.34f), V(.95f, 1.38f), V(.2f, 1.32f), V(.16f, 1.7f),
                V(.22f, 1.76f), V(.55f, 1.84f), V(.56f, 1.93f), V(.46f, 1.95f), V(.12f, 1.92f), V(.1f, 2.2f), V(.16f, 2.3f), V(.06f, 2.5f), V(0, 2.56f) }, 10,
                (t, a) => t < .2f ? stoneWarm : stone, 0f, 5);
            s.Lathe(new[]{ V(.98f, 1.3f), V(0, 1.3f) }, 12, (t, a) => water);
            s.Lathe(new[]{ V(.5f, 1.9f), V(0, 1.9f) }, 10, (t, a) => water);
            for (int i = 0; i < 10; i++)
            {
                float a = i * Mathf.PI * 2f / 10f;
                Vector3 dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)), lip = dir * 1.09f + Vector3.up * 1.3f, fall = dir * 1.55f + Vector3.up * .53f;
                s.Tube(new[]{ lip, Vector3.Lerp(lip, fall, .5f) + dir * .12f, fall }, t => .028f + t * .014f, 6, t => foam);
            }
            for (int i = 0; i < 6; i++)
            {
                float a = (i + .5f) * Mathf.PI * 2f / 6f;
                Vector3 dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)), lip = dir * .57f + Vector3.up * 1.9f, fall = dir * .82f + Vector3.up * 1.31f;
                s.Tube(new[]{ lip, Vector3.Lerp(lip, fall, .5f) + dir * .06f, fall }, t => .022f + t * .01f, 6, t => foam);
            }
            s.Lathe(new[]{ V(1.8f, .525f), V(1.35f, .525f) }, 16, (t, a) => foam);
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
            readonly BlockCatalog blocks; readonly FurnitureCatalog furniture; readonly Transform town, natural; readonly List<Light> lights;
            readonly Dictionary<string, (List<TownModels.Piece> pieces, List<Bounds> boxes)> clusters = new Dictionary<string, (List<TownModels.Piece>, List<Bounds>)>();
            // Where trees already stand: a garden's tree is not planted into a street's.
            readonly List<Vector3> trees = new List<Vector3>();
            public int Count { get; private set; }
            public int Clusters => clusters.Count;
            public TownProps(BlockCatalog blocks, FurnitureCatalog furniture, Transform town, List<Light> lights)
            {
                this.blocks = blocks; this.furniture = furniture; this.town = town; this.lights = lights;
                natural = Node("Natural resources", Vector3.zero, town);
            }
            (List<TownModels.Piece> pieces, List<Bounds> boxes) Cluster(string name)
            {
                if (!clusters.TryGetValue(name, out var c)) clusters[name] = c = (new List<TownModels.Piece>(), new List<Bounds>());
                return c;
            }
            /// <summary>A build kit block (its front to <paramref name="facing"/>, 0 north, 90 east): solid as its boxes, or
            /// only at its trunk (a tree), or not at all.</summary>
            public void Block(string cluster, string id, Vector3 at, float facing, string solid = "boxes")
            {
                if (IsTree(id))
                {
                    if (trees.Exists(t => Flat(t, at) < 3f)) return;
                    trees.Add(at);
                    // Town trees used to be folded into one decorative mesh.  Make each one a normal world tree instead:
                    // it has a trunk collider, falls to the axe, saves its stump and thins out over the player.
                    TreeKind kind = id == "birch_tree" ? TreeKind.Birch : TreeKind.Broadleaf;
                    float scale = id.Contains("tall") ? 1.16f : id.Contains("crooked") ? .94f : .88f;
                    Tree(at, scale, natural, true, kind);
                    Count++;
                    return;
                }
                BlockType b = blocks.Find(id);
                if (b == null) { Debug.LogWarning("CozyQuest: the town has no block " + id); return; }
                var c = Cluster(cluster);
                // Garden trees and shrubs are drawn as Kenney's, like every tree and bush of the map (VillageBuilder.KenneyNature.cs).
                c.pieces.Add(new TownModels.Piece { mesh = TownGreenery(id, at) ?? b.mesh, at = at, yaw = facing });
                if (b.collider && (b.shape == BlockShape.Door || b.shape == BlockShape.Gate))
                    c.pieces.Add(new TownModels.Piece { mesh = b.collider, at = at + Yaw(facing) * new Vector3(-.4f, 0f, 0f), yaw = facing });
                if (solid == "trunk") c.boxes.Add(new Bounds(at + Vector3.up * .6f, new Vector3(.32f, 1.2f, .32f)));
                else if (solid == "boxes") c.boxes.Add(Turned(b.mesh.bounds, at, facing));
                if (b.glow != Vector3.zero) Lamp(cluster, at + Yaw(facing) * b.glow);
                Count++;
            }
            static bool IsTree(string id) => id == "young_tree" || id == "birch_tree" || id.StartsWith("town_tree_");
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
                // A body's width between each stall and the next, so the square's east side is walked through, not walled off.
                float z = MarketStallZ(i);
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
            foreach (var (x, z) in new[]{ (-10.2f, -44.8f), (10.2f, -44.8f), (-10.2f, -59.2f), (10.2f, -59.2f) }) p.Block("Square", "town_lantern", P(x, z), x < 0 ? 90f : 270f, "trunk");
            foreach (var (x, z, id) in new[]{ (-12.8f, -44.2f, "town_tree_crooked"), (12.8f, -44.2f, "town_tree_tall_round"), (12.9f, -59.9f, "town_tree_crooked") }) p.Block("Square", id, P(x, z), 0f, "trunk");

            // The inn: a sign, bunting along its front, its woodpile and chopping block at the side.
            p.Block("Inn", "iron_hanging_sign", OnLot(LotOf("inn"), new Vector3(-1.6f, 2.1f, -3.55f)), LotOf("inn").yaw + 180f, "none");
            for (int i = 0; i < 9; i++) p.Block("Inn", "bunting", OnLot(LotOf("inn"), new Vector3(-4f + i, 2.75f, -3.5f)), 0f, "none");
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

            // The first few metres south of the old village are a lived-in threshold, not an empty forecourt.  These are
            // deliberately small, useful things a resident would leave outside: a bench, rain barrel, basket and woodpile.
            // Trees are individual world resources: imported Kenney-shaped crowns, axe interaction and camera fading.
            p.Furnishing("Village threshold", "long_bench", P(-2.45f, -14.4f), 90f);
            spots.Add("arrival bench west", P(-2.45f, -14.85f), 90f);
            p.Furnishing("Village threshold", "rain_barrel", P(3.05f, -13.8f), 180f);
            p.Furnishing("Village threshold", "harvest_basket", P(2.65f, -17.5f), 35f);
            p.Furnishing("Village threshold", "woodpile", P(-3.15f, -17.35f), 90f);
            p.Block("Village threshold", "flower_bed", P(-2.8f, -12.5f), 15f, "none");
            p.Block("Village threshold", "flower_bed", P(2.85f, -18.35f), -20f, "none");
            foreach (var (x, z, id) in new[]{ (-9.1f, -13.9f, "young_tree"), (9.2f, -17.8f, "young_tree"), (-3.2f, -19.15f, "bush"), (3.25f, -19.25f, "bush") })
                p.Block("Village threshold", id, P(x, z), (x * 31f + z * 17f) % 360f, "trunk");
            p.Block("Village threshold", "town_lantern", P(1.9f, -16.25f), 270f, "trunk");

            // Lamps along the streets, and trees and flowers between the houses.
            foreach (var (x, z, facing) in new[]{ (1.9f, -27f, 270f), (-1.9f, -36.5f, 90f), (-15.2f, -50.2f, 180f), (-32.5f, -53.8f, 0f), (15.2f, -53.8f, 0f), (32.5f, -50.2f, 180f),
                (1.9f, -68.5f, 270f), (-1.9f, -80f, 90f), (12f, -84.4f, 180f), (-19.8f, -75.9f, 0f) })
                p.Block("Street lamps", "town_lantern", P(x, z), facing, "trunk");
            foreach (var (x, z, id) in new[]{ (-12.5f, -30f, "town_tree_crooked"), (12.5f, -31f, "town_tree_tall"), (-13f, -37f, "town_tree_tall_round"), (13f, -36.5f, "town_tree_crooked"),
                (-23.5f, -43.5f, "town_tree_crooked"), (-32.5f, -43.8f, "town_tree_tall_round"), (23.5f, -43.4f, "town_tree_tall"), (32.5f, -43.6f, "town_tree_crooked"),
                (-23.5f, -61.5f, "town_tree_tall_round"), (-32.5f, -61.2f, "town_tree_crooked"), (23.5f, -61.6f, "town_tree_crooked"), (32.5f, -61.4f, "town_tree_tall_round"),
                (-41.5f, -44f, "town_tree_tall"), (41.5f, -44.5f, "town_tree_tall"), (-41.2f, -61f, "town_tree_crooked"), (41.6f, -61.5f, "town_tree_tall_round"),
                (12.8f, -74f, "town_tree_crooked"), (-12.2f, -86f, "town_tree_tall") })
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
            foreach (var (x, z, id) in new[]{ (-14f, -69f, "town_tree_crooked"), (-18.5f, -68.5f, "town_tree_tall_round"), (-28.5f, -69.5f, "town_tree_crooked"), (-30.5f, -74f, "town_tree_tall"),
                (-31f, -85f, "town_tree_crooked"), (-24f, -86.5f, "town_tree_tall_round"), (-13.5f, -86f, "town_tree_crooked") })
                p.Block("Park", id, P(x, z), (x * 17f) % 360f, "trunk");

            // The farm: the barn's hay and cart, a trough, the scarecrow in a field, the woodpile the carpenter works.
            foreach (var (x, z, facing) in new[]{ (24f, -79.6f, 90f), (24f, -81.1f, 90f), (24.4f, -80.35f, 0f) }) p.Block("Farm", "hay_bale", P(x, z, facing == 0f ? .5f : 0f), facing);
            p.Furnishing("Farm", "wheelbarrow", P(13.2f, -83.8f), 200f);
            p.Furnishing("Farm", "feed_trough", P(12.1f, -79f), 90f);
            spots.Add("trough", P(11.1f, -79f), 90f);
            p.Furnishing("Farm", "scarecrow", P(12f, -92.2f), 0f);
            p.Furnishing("Farm", "woodpile", P(26.6f, -79.2f), 180f);
            p.Block("Farm", "chopping_block", P(26.6f, -81.2f), 0f);
            spots.Add("barn woodpile", P(27.2f, -81.9f), -40f);
            spots.Add("field 1 a", P(9f, -91f), 90f); spots.Add("field 1 b", P(13f, -93.2f), 90f); spots.Add("field 1 c", P(16.4f, -91f), 270f);
            spots.Add("field 2 a", P(28f, -91f), 90f); spots.Add("field 2 b", P(33f, -93f), 270f);
            p.Furnishing("Farm", "long_bench", P(22.5f, -88f), 0f);
            spots.Add("farm bench a", P(22.05f, -88f), 0f); spots.Add("farm bench b", P(22.95f, -88f), 0f);
            foreach (var (x, z, id) in new[]{ (28f, -68f, "town_tree_crooked"), (32f, -68f, "town_tree_crooked"), (36f, -68f, "town_tree_crooked"), (28f, -72.5f, "town_tree_crooked"), (32f, -72.5f, "town_tree_crooked"), (36f, -72.5f, "town_tree_crooked") })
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
            // Through the gaps between the market stalls, so the square's east side is walked across, not round.
            for (int i = 0; i + 1 < 3; i++)
            {
                float z = (MarketStallZ(i) + MarketStallZ(i + 1)) * .5f;
                Chain(new[]{ V(5.4f, z), V(7.3f, z), V(9.6f, z) }, 1.8f);
            }
            // Up the village lane to the green, the east path, and down to the pond's dock.
            List<Vector2> lane = PathLines[0];
            var laneTo = new List<Vector2>();
            foreach (Vector2 q in lane) { laneTo.Add(q); if (q.y > 5.4f) break; }
            List<int> laneIds = Chain(laneTo);
            List<int> eastIds = Chain(PathLines[3]);
            // Round the landward end of the dock's rail, then out along the dock.
            List<int> dockIds = Chain(new[]{ V(8.8f, 5.6f), V(8.2f, 3.4f), V(7.6f, 1.5f), V(7.6f, .3f), V(8.9f, .3f) }, 2f);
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
        }

        // ---- The town for the whole-map environment (EnvironmentSystem, EnvironmentRules): the town a settlement (few
        // trees, more flowers); its square, streets and garden paths paths (nothing on them, grass and pebbles along them);
        // its buildings buildings and its fields fields (grass and flowers round their feet and margins); its props kept
        // clear. The environment decorates the town by these; nothing here scatters anything itself.
        static void TownAreas(Transform town, Transform houses, List<Bounds> paved)
        {
            EnvironmentArea Mark(GameObject go, EnvironmentAreaKind kind, string label, Bounds[] boxes = null)
            {
                var area = go.GetComponent<EnvironmentArea>() ?? go.AddComponent<EnvironmentArea>();
                area.kind = kind; area.label = label; area.boxes = boxes ?? new Bounds[0];
                return area;
            }
            Rect extent = TownExtent();
            Mark(town.gameObject, EnvironmentAreaKind.Settlement, "town", new[]{ new Bounds(new Vector3(extent.center.x, 0f, extent.center.y), new Vector3(extent.width, 1f, extent.height)) });
            var ways = new List<Bounds>(paved);
            foreach (Vector2[] line in TownDoorPaths)
            {
                List<Vector2> path = Smooth(line, .5f);
                for (int i = 0; i + 1 < path.Count; i++)
                {
                    var box = new Bounds(new Vector3(path[i].x, .5f, path[i].y), Vector3.zero);
                    box.Encapsulate(new Vector3(path[i + 1].x, .5f, path[i + 1].y));
                    box.Expand(new Vector3(.8f, 1f, .8f));
                    ways.Add(box);
                }
            }
            Transform streets = town.Find("Streets");
            if (streets) Mark(streets.gameObject, EnvironmentAreaKind.Path, "streets, square and garden paths", ways.ToArray());
            foreach (Transform building in houses) Mark(building.gameObject, EnvironmentAreaKind.Building, building.name);
            for (int f = 0; f < TownFields.Length; f++)
            {
                Transform field = town.Find("Field " + (f + 1));
                Rect r = TownFields[f];
                if (field) Mark(field.gameObject, EnvironmentAreaKind.Farm, "field " + (f + 1), new[]{ new Bounds(new Vector3(r.center.x, .5f, r.center.y), new Vector3(r.width, 1f, r.height)) });
            }
            Transform dressing = town.Find("Dressing");
            if (dressing) foreach (Transform cluster in dressing) Mark(cluster.gameObject, EnvironmentAreaKind.Clear, cluster.name);
            Transform natural = town.Find("Natural resources");
            if (natural) Mark(natural.gameObject, EnvironmentAreaKind.Clear, "authored natural resources");
            Transform fountain = town.Find("Town fountain");
            if (fountain) Mark(fountain.gameObject, EnvironmentAreaKind.Water, "fountain");
            var env = Object.FindAnyObjectByType<EnvironmentSystem>();
            if (env) { env.Scan(); EditorUtility.SetDirty(env); }
        }
    }
}
