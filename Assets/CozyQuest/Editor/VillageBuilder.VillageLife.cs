using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using static CozyQuest.Editor.Sculpt;

namespace CozyQuest.Editor
{
    // ---- Village life (the isometric village look, 2026-09-30): what makes the starter homestead read, from the high
    // camera, as part of a village people live in rather than a clearing — a market corner by the stall with crates,
    // baskets, a flower cart and a supply cart, bunting strung over the lane; the cottage's rain barrel, woodpile and planter;
    // a wheelbarrow by the garden; a trough by the well; planters and a lantern where the lane meets the town; and planting
    // along the foot of the highland's long straight cliffs (bushes, grass, flowers, a few trees and rocks), so the edge of
    // the raised land reads as grown in, not cut. And the town square gets bunting between its lamps.
    //
    // Everything is drawn from models the project already has (the furniture catalogue's pieces, the village's Kenney
    // bushes, grass and flowers), put together in a handful of clusters (TownModels: one renderer each). Props and bushes
    // are solid as their boxes; grass and flowers are waded through. Trees are ordinary choppable trees (Tree) and rocks
    // ordinary breakable rocks, with world ids, like every other. Nothing is placed on a path, a plot, the water, the bridge,
    // the yard left for the player's building, the highland's steps or anything already standing (each spot is checked, and
    // what does not fit is left out and reported). Their footprints join the ground the farm and the hammer leave alone.
    // Menu CozyQuest → Village life dressing, or Library/CozyQuestLife.request (Library/CozyQuestLife.result); it ends with
    // the solid pass, so what stands at body height is solid and the townsfolk's ways stay clear.
    public static partial class VillageBuilder
    {
        const string LifeGroup = "Village life";

        [MenuItem("CozyQuest/Village life dressing")]
        public static void VillageLifeMenu()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            Scene scene = SceneManager.GetActiveScene();
            if (scene.path != "Assets/Scenes/SampleScene.unity") scene = EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity");
            parent = GameObject.Find("Willowmere Village")?.transform;
            if (!parent) { File.WriteAllText("Library/CozyQuestLife.result", "FAIL: no village in the scene\n"); return; }
            LoadPalette();
            if (!palette.ContainsKey(CraftMat)) CraftMaterials();
            string report = BuildVillageLife();
            EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene); AssetDatabase.SaveAssets();
            MakeSolidMenu();
            string solid = File.Exists("Library/CozyQuestSolid.result") ? File.ReadAllText("Library/CozyQuestSolid.result").Trim() : "no solid result";
            File.WriteAllText("Library/CozyQuestLife.result", "PASS: " + report + "\nSolid: " + solid + "\n");
            Debug.Log("CozyQuest: village life. " + report);
        }

        sealed class LifeProps
        {
            readonly FurnitureCatalog furniture; readonly Transform root; readonly MeadowFarming field;
            readonly Dictionary<string, (string material, List<TownModels.Piece> pieces, List<Bounds> boxes)> clusters =
                new Dictionary<string, (string, List<TownModels.Piece>, List<Bounds>)>();
            readonly List<Bounds> taken = new List<Bounds>();
            public readonly List<string> skipped = new List<string>();
            public readonly List<Bounds> footprints = new List<Bounds>();
            public int placed;
            public LifeProps(FurnitureCatalog furniture, Transform root, MeadowFarming field) { this.furniture = furniture; this.root = root; this.field = field; }

            /// <summary>Whether a thing this wide (radius, metres) can stand here: off every path, plot, the water and bridge,
            /// the yard, and clear of anything solid already standing and of what this pass has placed.</summary>
            public bool Free(Vector3 at, float radius, bool low = false)
            {
                if (NearPath(at.x, at.z, radius + .15f) || InBrook(at.x, at.z, radius) || OnBridge(at.x, at.z, radius)) return false;
                Rect yard = HomesteadYard;
                if (at.x > yard.xMin - radius && at.x < yard.xMax + radius && at.z > yard.yMin - radius && at.z < yard.yMax + radius) return false;
                var probe = new Bounds(at + Vector3.up * .8f, new Vector3(radius * 2f, 1.2f, radius * 2f));
                foreach (FarmPlot plot in Object.FindObjectsByType<FarmPlot>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                    if (new Bounds(plot.transform.position, new Vector3(1.4f, 3f, 1.4f)).Intersects(probe)) return false;
                if (!low)
                    foreach (Collider hit in Physics.OverlapBox(probe.center, probe.extents, Quaternion.identity, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                        // The solid pass's own boxes are made again after this pass (they may stand where this pass's things stood).
                        if (!(field && hit == field.meadow) && !hit.GetComponent<SolidBody>()) return false;
                // Grass and flowers may lie against a bush or each other; what stands may not overlap what stands.
                if (!low) foreach (Bounds b in taken) if (b.Intersects(probe)) return false;
                return true;
            }
            (string material, List<TownModels.Piece> pieces, List<Bounds> boxes) Cluster(string name, string material)
            {
                if (!clusters.TryGetValue(name, out var c)) clusters[name] = c = (material, new List<TownModels.Piece>(), new List<Bounds>());
                return c;
            }
            /// <summary>A furnishing from the catalogue, its front to <paramref name="facing"/> (0 north, 90 east).</summary>
            public void Furnishing(string cluster, string id, Vector3 at, float facing)
            {
                FurnitureCatalog.Entry e = furniture ? furniture.Find(id) : null;
                if (e == null || !e.mesh) { skipped.Add(id + " (no model)"); return; }
                Put(cluster, CraftMat, e.mesh, at, facing + 180f, !e.open, id);
            }
            /// <summary>A model of ours: solid as its box, or waded through (grass, flowers).</summary>
            public bool Put(string cluster, string material, Mesh mesh, Vector3 at, float yaw, bool solid, string what, float scale = 1f)
            {
                if (!mesh) { skipped.Add(what + " (no model)"); return false; }
                Bounds local = mesh.bounds;
                float radius = Mathf.Max(local.extents.x, local.extents.z) * scale * .9f;
                if (!Free(at, solid ? radius : Mathf.Min(radius, .3f), !solid)) { skipped.Add(what + " at " + at.ToString("F1")); return false; }
                var c = Cluster(cluster, material);
                c.pieces.Add(new TownModels.Piece { mesh = mesh, at = at, yaw = yaw });
                Bounds world = Turned(local, at, yaw);
                if (solid)
                {
                    Bounds box = world; box.size = new Vector3(Mathf.Max(box.size.x - .1f, .1f), box.size.y, Mathf.Max(box.size.z - .1f, .1f));
                    c.boxes.Add(box);
                    footprints.Add(new Bounds(new Vector3(world.center.x, 0f, world.center.z), new Vector3(world.size.x + .3f, 3f, world.size.z + .3f)));
                }
                if (solid) taken.Add(world);
                placed++;
                return true;
            }
            static Bounds Turned(Bounds local, Vector3 at, float yaw)
            {
                var b = new Bounds(at + Quaternion.Euler(0f, yaw, 0f) * local.center, Vector3.zero);
                foreach (float x in new[]{ -1f, 1f }) foreach (float y in new[]{ -1f, 1f }) foreach (float z in new[]{ -1f, 1f })
                    b.Encapsulate(at + Quaternion.Euler(0f, yaw, 0f) * (local.center + Vector3.Scale(local.extents, new Vector3(x, y, z))));
                return b;
            }
            /// <summary>Clusters as scene objects: one renderer each, put together when they load; the solid ones boxed.</summary>
            public int Finish()
            {
                foreach (var pair in clusters)
                {
                    var go = new GameObject(pair.Key, typeof(MeshFilter), typeof(MeshRenderer));
                    go.transform.SetParent(root, false);
                    var renderer = go.GetComponent<MeshRenderer>();
                    renderer.sharedMaterial = palette.TryGetValue(pair.Value.material, out Material m) ? m : palette[CraftMat];
                    bool small = pair.Value.material != CraftMat;
                    if (small) { renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On; }
                    var models = go.AddComponent<TownModels>(); models.pieces = pair.Value.pieces.ToArray(); models.Build();
                    foreach (Bounds b in pair.Value.boxes) { var box = go.AddComponent<BoxCollider>(); box.center = b.center; box.size = b.size; }
                }
                return clusters.Count;
            }
        }

        static string BuildVillageLife()
        {
            Transform root = FreshArt(parent, LifeGroup);
            Physics.SyncTransforms();
            var furniture = AssetDatabase.LoadAssetAtPath<FurnitureCatalog>(FurnitureCatalogPath);
            var belt = Object.FindAnyObjectByType<PlayerToolbelt>();
            MeadowFarming field = belt && belt.field ? belt.field : parent.GetComponentInChildren<MeadowFarming>(true);
            var p = new LifeProps(furniture, root, field);
            if (!palette.ContainsKey(FoliageMat)) palette[FoliageMat] = AssetDatabase.LoadAssetAtPath<Material>(Root + "/Materials/" + FoliageMat + ".mat");
            Vector3 P(float x, float z) => new Vector3(x, 0f, z);

            // The market corner: behind and beside the stall, where the east path meets the lane.
            p.Furnishing("Village life market", "rain_barrel", P(3.1f, 9.45f), 180f);
            p.Furnishing("Village life market", "delivery_crate", P(4.15f, 9.55f), 170f);
            p.Furnishing("Village life market", "harvest_basket", P(5.15f, 9.35f), 200f);
            p.Furnishing("Village life market", "flower_cart", P(7.7f, 8.1f), 200f);
            p.Furnishing("Village life market", "delivery_crate", P(7.05f, 7.05f), 150f);
            p.Furnishing("Village life market", "supply_cart", P(9.3f, 9.5f), 240f);
            p.Furnishing("Village life market", "pickling_crock", P(6.35f, 9.7f), 180f);
            // The cottage: a rain barrel at its corner, the woodpile and firewood rack along its east wall, a planter by its door.
            p.Furnishing("Village life cottage", "rain_barrel", P(-3.95f, 3.25f), 90f);
            p.Furnishing("Village life cottage", "woodpile", P(-3.85f, 5.25f), 90f);
            p.Furnishing("Village life cottage", "firewood_rack", P(-3.85f, 7.35f), 90f);
            p.Furnishing("Village life cottage", "planter_box", P(-10.9f, 1.3f), 180f);
            // The garden: a wheelbarrow and a basket between the beds and the lane.
            p.Furnishing("Village life garden", "wheelbarrow", P(-2.7f, -8.2f), 60f);
            p.Furnishing("Village life garden", "harvest_basket", P(-3.4f, -9.35f), 140f);
            // The well: a trough for the animals and the watering can.
            p.Furnishing("Village life well", "water_trough", P(5.55f, 2.35f), 270f);
            // Where the lane meets the town: planters and a lantern post either side.
            p.Furnishing("Village life lane", "painted_planter", P(2.75f, -9.5f), 270f);
            p.Furnishing("Village life lane", "raised_planter", P(-2.9f, -12.2f), 90f);
            p.Furnishing("Village life lane", "lantern_post", P(2.05f, -11.6f), 270f);
            p.Furnishing("Village life lane", "stone_seat", P(3.4f, -6.9f), 270f);

            // Bunting over the lane at the market: from a pole on the lane's west side to the stall's corner post, and on to
            // the cottage's gable.
            BuntingLine(root, "Village life bunting", new Vector3(-1.95f, 3.05f, 4.4f), new Vector3(2.3f, 2.72f, 8.15f), .38f, 11);
            BuntingLine(root, "Village life bunting", new Vector3(-1.95f, 3.05f, 4.4f), new Vector3(-4.35f, 2.9f, 6.9f), .22f, 12);
            BuntingPole(root, new Vector3(-1.95f, 0f, 4.4f), 3.15f);

            // Planting along the foot of the highland: the west bench's cliff (x about −16) and the north rise's (z about 18.5),
            // leaving the steps, the workshop, the mine, the spring and the brook alone.
            var rng = new System.Random(8812);
            int grown = 0, trees = 0, rocks = 0;
            var edge = new List<(Vector3 at, Vector3 outward)>();
            for (float z = -29f; z <= 16.5f; z += Range(rng, 2.4f, 3.4f)) if (z < -11.5f || z > -4.8f) edge.Add((P(-15.35f + Range(rng, -.35f, .35f), z), Vector3.right));
            for (float x = -16f; x <= -11.8f; x += Range(rng, 2.4f, 3.2f)) edge.Add((P(x, 17.45f + Range(rng, -.3f, .3f)), Vector3.back));
            for (float x = 18.8f; x <= 30f; x += Range(rng, 2.4f, 3.4f)) edge.Add((P(x, 18.55f + Range(rng, -.3f, .3f)), Vector3.back));
            Transform trunks = Node("Village life trees", Vector3.zero, root);
            ParticleSystem chips = parent.Find("Meadow rocks/Rock chips")?.GetComponent<ParticleSystem>();
            Transform rockGroup = Node("Village life rocks", Vector3.zero, root);
            int spot = 0;
            foreach (var (at, outward) in edge)
            {
                spot++;
                // Most spots a bush with grass and flowers at its feet; now and then a tree or a rock instead of the bush.
                int kind = spot % 7 == 3 ? 1 : spot % 9 == 5 ? 2 : 0;
                if (kind == 1 && p.Free(at + outward * .4f, 1.1f))
                {
                    Tree(at + outward * .4f, Range(rng, .82f, 1.02f), trunks, true);
                    trees++;
                }
                else if (kind == 2 && p.Free(at, .9f))
                {
                    var node = Node("Meadow rock", at, rockGroup);
                    node.rotation = Quaternion.Euler(0f, Range(rng, 0f, 360f), 0f);
                    Mesh rock = AssetDatabase.LoadAssetAtPath<Mesh>(Root + "/Meshes/Kenney meadow rock " + (rocks % 5) + ".asset");
                    if (rock) MeshObject("Rock", rock, Vector3.zero, Vector3.one * Range(rng, .8f, 1f), CraftMat, node);
                    var solid = node.gameObject.AddComponent<SphereCollider>(); solid.center = new Vector3(0f, .35f, 0f); solid.radius = .62f;
                    var resource = node.gameObject.AddComponent<BreakableRock>(); resource.chips = chips;
                    SetWorldId(resource, "rock", at);
                    rocks++;
                }
                else
                {
                    bool light = rng.NextDouble() < .45;
                    Mesh bush = AssetDatabase.LoadAssetAtPath<Mesh>(Root + "/Meshes/Kenney bush " + (light ? "light " : "") + rng.Next(4) + ".asset");
                    if (p.Put("Village life hedgerow", FoliageMat, bush, at, Range(rng, 0f, 360f), true, "bush")) grown++;
                }
                // Grass and flowers spill round it, towards the meadow.
                for (int k = 0; k < 2; k++)
                {
                    Vector3 near = at + outward * Range(rng, .7f, 1.5f) + Vector3.Cross(Vector3.up, outward) * Range(rng, -1.2f, 1.2f);
                    Mesh tuft = AssetDatabase.LoadAssetAtPath<Mesh>(Root + "/Meshes/Kenney grass patch " + rng.Next(2) + " " + rng.Next(6) + ".asset");
                    p.Put("Village life grass and flowers", FoliageMat, tuft, near, Range(rng, 0f, 360f), false, "grass");
                }
                Mesh bloom = AssetDatabase.LoadAssetAtPath<Mesh>(Root + "/Meshes/Kenney wildflower cluster " + rng.Next(5) + ".asset");
                p.Put("Village life grass and flowers", FoliageMat, bloom, at + outward * Range(rng, 1.1f, 1.7f), Range(rng, 0f, 360f), false, "flowers");
            }
            // Drifts of flowers and long grass round the pond's far side and along the east meadow's edges (never in the middle,
            // which is left open for building).
            foreach (var (x, z) in new[]{ (17.2f, -1.5f), (17.6f, 1.8f), (16.4f, -4.4f), (7.2f, -3.9f), (8.2f, -5.2f), (19.5f, -9.5f), (21.5f, -14.5f), (4.5f, -20.5f), (11.5f, -21.5f), (-6.5f, -19.8f) })
                for (int k = 0; k < 3; k++)
                {
                    Vector3 at = P(x + Range(rng, -1.2f, 1.2f), z + Range(rng, -1.2f, 1.2f));
                    string mesh = k == 0 ? "Kenney grass patch " + rng.Next(3) + " " + rng.Next(6) : "Kenney wildflower cluster " + rng.Next(5);
                    p.Put("Village life grass and flowers", FoliageMat, AssetDatabase.LoadAssetAtPath<Mesh>(Root + "/Meshes/" + mesh + ".asset"), at, Range(rng, 0f, 360f), false, "drift");
                }
            int clusters = p.Finish();
            // The town square: warm cobbles, the tiered fountain (their meshes refilled in place) and bunting.
            SaveMesh("Town square paving", SquarePaving()); SaveMesh("Town fountain", Fountain());
            string town = "the town square's cobbles and fountain, " + TownBunting();

            // What stands is kept from the farm's hoe and the hammer.
            if (field)
            {
                var kept = new List<Bounds>(field.protectedGround);
                kept.RemoveAll(b => b.size.y == 3f && b.center.y == 0f);
                kept.AddRange(p.footprints);
                field.protectedGround = kept.ToArray(); EditorUtility.SetDirty(field);
            }
            var world = parent.GetComponentInChildren<BuildWorld>(true);
            if (world)
            {
                var clear = new List<Bounds>(world.keepClear);
                clear.RemoveAll(b => b.size.y == 3f && b.center.y == 0f);
                clear.AddRange(p.footprints);
                world.keepClear = clear.ToArray(); EditorUtility.SetDirty(world);
            }
            // The new trees and rocks answer to the axe and the pickaxe like every other (world ids, fade, felling, chips).
            string nature = EnforceNaturalWorldRules();
            if (NatureReady()) KenneyVillage();
            return p.placed + " things in " + clusters + " clusters (market corner, cottage, garden, well, lane, highland edges, flower drifts), " + grown + " bushes, "
                + trees + " trees and " + rocks + " rocks along the highland's foot, bunting over the lane; " + town + "; " + nature
                + (p.skipped.Count > 0 ? "; left out where they would not fit: " + string.Join(", ", p.skipped) : "");
        }

        // ---- Bunting: a sagging cord with pennants of the village's colours, drawn as one mesh, above head height.
        static readonly Color[] BuntingColours = { ArtPalette.CanvasStripe, ArtPalette.Buttercup, ArtPalette.ShutterBlue, ArtPalette.Daisy, ArtPalette.GrassLight, ArtPalette.Campion };
        static void BuntingLine(Transform owner, string name, Vector3 a, Vector3 b, float sag, int seed)
        {
            var s = Crafted(seed, false, .01f);
            var rng = new System.Random(seed);
            Vector3 At(float t) => Vector3.Lerp(a, b, t) + Vector3.down * sag * 4f * t * (1f - t);
            int flags = Mathf.Max(3, Mathf.RoundToInt(Vector3.Distance(a, b) / .5f));
            var cord = new Vector3[flags + 2];
            for (int i = 0; i < cord.Length; i++) cord[i] = At(i / (float)(cord.Length - 1));
            s.Tube(cord, t => .02f, 5, t => ArtPalette.OakDark.Gloss(.05f), false);
            Vector3 along = (b - a); along.y = 0f; along.Normalize();
            for (int i = 1; i <= flags; i++)
            {
                float t = i / (float)(flags + 1);
                Vector3 top = At(t);
                Color c = BuntingColours[(i + rng.Next(2)) % BuntingColours.Length].Gloss(.05f);
                Vector3 l = top - along * .2f, r = top + along * .2f, tip = top + Vector3.down * Range(rng, .36f, .44f) + Vector3.Cross(Vector3.up, along) * Range(rng, -.04f, .04f);
                s.Facet(l, r, tip, c); s.Facet(r, l, tip, Shade(c, .82f));
            }
            var go = MeshObject(name, SaveMesh(name + " " + seed, s.Build(name + " " + seed)), Vector3.zero, Vector3.one, CraftMat, owner);
            go.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        static void BuntingPole(Transform owner, Vector3 foot, float height)
        {
            var s = Crafted(8093);
            s.Lathe(new[]{ V(0f, 0f), V(.11f, 0f), V(.09f, .12f), V(.07f, height), V(.1f, height + .04f), V(0f, height + .12f) }, 7, (t, a) => ArtPalette.OakDark.Gloss(.08f));
            StoneCourse(s, foot + new Vector3(-.25f, 0f, 0f) - foot, foot + new Vector3(.25f, 0f, 0f) - foot, 0f, .14f, .3f, new System.Random(8093));
            var go = MeshObject("Village life bunting pole", SaveMesh("Village bunting pole", s.Build("Village bunting pole")), foot, Vector3.one, CraftMat, owner);
            var solid = go.AddComponent<CapsuleCollider>(); solid.radius = .16f; solid.height = height; solid.center = Vector3.up * height * .5f;
        }
        /// <summary>The town square's bunting, between the tops of its corner lamps and across over the fountain (replaced
        /// each time; also made by the town builder).</summary>
        static string TownBunting(Transform town = null)
        {
            town ??= parent.Find(TownGroup);
            if (!town) return "town: not found";
            Transform old = town.Find("Square bunting");
            if (old) Object.DestroyImmediate(old.gameObject);
            Transform group = Node("Square bunting", Vector3.zero, town);
            float y = 3.25f;
            Vector3 nw = new Vector3(-10f, y, -45f), ne = new Vector3(10f, y, -45f), sw = new Vector3(-10f, y, -59f), se = new Vector3(10f, y, -59f);
            BuntingLine(group, "Square bunting", nw, se, .45f, 21);
            BuntingLine(group, "Square bunting", ne, sw, .45f, 22);
            BuntingLine(group, "Square bunting", nw, ne, .35f, 23);
            BuntingLine(group, "Square bunting", sw, se, .35f, 24);
            return "the town square's bunting (4 lines)";
        }
    }
}
