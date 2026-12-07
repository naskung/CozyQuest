using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

namespace CozyQuest.Editor
{
    // Renders fixed art-review views of the saved scene, without entering Play mode, so an agent working
    // from outside Unity can see what the village looks like. Output: Library/CozyQuestShots/*.png.
    [InitializeOnLoad]
    public static class VillageShots
    {
        const string Folder = "Library/CozyQuestShots";
        static double nextWatch;
        static VillageShots() { EditorApplication.update += Watch; }
        static void Watch()
        {
            if (EditorApplication.timeSinceStartup < nextWatch) return;
            nextWatch = EditorApplication.timeSinceStartup + 1d;
            if (EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (!File.Exists("Library/CozyQuestShots.request")) return;
            foreach (string pending in new[]{ "Build", "Cottage", "Garden", "Tools", "Inventory", "Art", "Hud", "Look", "Audio", "Wanderer", "Homestead" })
                if (File.Exists("Library/CozyQuest" + pending + ".request")) return;
            File.Delete("Library/CozyQuestShots.request");
            Capture();
        }
        [MenuItem("CozyQuest/Capture art review shots")]
        public static void Capture()
        {
            Camera main = Camera.main;
            var player = Object.FindAnyObjectByType<VillagePlayer>();
            if (!main || !player) { File.WriteAllText("Library/CozyQuestShots.result", "FAIL: no main camera or player in the open scene.\n"); return; }
            Directory.CreateDirectory(Folder);
            var follow = main.GetComponent<VillageCamera>();
            Vector3 offset = follow ? follow.offset : new Vector3(15.4f, 28.3f, -23.8f), home = player.transform.position;
            // The scene can hold more than one volume; the lens blur is on whichever profile has it.
            focus = null;
            foreach (var volume in Object.FindObjectsByType<Volume>())
                if (!focus && volume.sharedProfile && volume.sharedProfile.TryGet(out DepthOfField found)) focus = found;
            float focusWas = focus ? focus.focusDistance.value : 0f;

            Shot(main, "gameplay", home, offset);
            Shot(main, "village", new Vector3(2f, 0, 4f), offset);
            Shot(main, "wide", new Vector3(-2f, 0, 2f), offset * 1.9f);
            Shot(main, "garden", new Vector3(-7.6f, 0, -5.6f), offset * .42f);
            Shot(main, "garden-dressing", new Vector3(-4.5f, 0, -9.5f), offset * .45f);
            Shot(main, "crops-close", new Vector3(-7.65f, .45f, -5.4f), offset.normalized * 4.2f);
            Shot(main, "wanderer", home + Vector3.up * .9f, offset.normalized * 7f);
            // The starter homestead: the whole of it, the workshop and its yard, the brook, the bridge, the spring, the lane.
            Shot(main, "homestead", new Vector3(-1f, 0, 11f), offset * 1.25f);
            Shot(main, "workshop", new Vector3(-7.2f, .8f, 14.2f), offset * .42f);
            Shot(main, "brook", new Vector3(14.2f, 0, 10f), offset * .8f);
            Shot(main, "bridge", new Vector3(13.8f, .2f, 6.1f), offset * .38f);
            Shot(main, "spring", new Vector3(16.3f, .6f, 20.2f), offset * .42f);
            Shot(main, "lane", new Vector3(2.5f, 0, 3.5f), offset * .55f);
            // The highland: the north cliff and its steps, the spring falling from its rim, the west bench, and a low
            // view that shows how high the land stands.
            Shot(main, "highland", new Vector3(0f, 1f, 18.5f), offset * .72f);
            Shot(main, "highland-steps", new Vector3(-1.2f, 1.2f, 19.4f), offset * .38f);
            Shot(main, "highland-falls", new Vector3(15.6f, 1.2f, 20.8f), offset * .45f);
            Shot(main, "highland-west", new Vector3(-17f, .6f, -8.5f), offset * .45f);
            Shot(main, "highland-low", new Vector3(1f, 1.6f, 19f), new Vector3(7f, 5.5f, -17f));
            Lineup(main, offset, player.GetComponent<PlayerToolbelt>());
            // Close-ups are for judging the model, so the lens blur is off for them.
            bool blur = focus && focus.active;
            if (focus) focus.active = false;
            Outfits(main, player);
            if (focus) focus.active = blur;
            if (focus) focus.focusDistance.value = focusWas;

            int renderers = 0, casters = 0;
            foreach (var renderer in Object.FindObjectsByType<MeshRenderer>())
            { renderers++; if (renderer.shadowCastingMode != ShadowCastingMode.Off) casters++; }
            string crops = "";
            foreach (var plot in Object.FindObjectsByType<FarmPlot>())
                if (plot.Ripe && plot.foliage.Length > 0 && plot.foliage[0])
                {
                    var leaves = plot.foliage[0]; var renderer = leaves.GetComponent<Renderer>();
                    crops += "\n  " + plot.cropId + ": " + (leaves.sharedMesh ? leaves.sharedMesh.name + " " + leaves.sharedMesh.vertexCount + " verts " + leaves.sharedMesh.bounds : "no mesh")
                        + ", renderer " + (renderer && renderer.enabled) + ", active " + leaves.gameObject.activeInHierarchy + ", world " + (renderer ? renderer.bounds.ToString() : "");
                }
            File.WriteAllText("Library/CozyQuestShots.result", "PASS: shots saved to " + Folder + " (" + renderers + " renderers, " + casters + " shadow casters while editing)" + crops + "\n");
            Debug.Log("CozyQuest: art review shots saved to " + Folder);
        }
        // The crops at each growth stage and both tools, set out on open meadow away from everything else.
        static void Lineup(Camera main, Vector3 offset, PlayerToolbelt belt)
        {
            var root = new GameObject("Art review lineup") { hideFlags = HideFlags.HideAndDontSave };
            Vector3 centre = new Vector3(9f, 0, -13.5f), back = new Vector3(offset.x, 0, offset.z).normalized, right = Vector3.Cross(Vector3.up, -back);
            var foliage = AssetDatabase.LoadAssetAtPath<Material>("Assets/CozyQuest/Materials/Storybook foliage.mat");
            var craft = AssetDatabase.LoadAssetAtPath<Material>("Assets/CozyQuest/Materials/Storybook craft.mat");
            string[] crops = { "Golden turnip", "Garden cabbage", "Purple beet" };
            for (int c = 0; c < crops.Length; c++)
                for (int stage = 0; stage < 3; stage++)
                {
                    Vector3 at = centre + right * ((stage - 1) * .75f) - back * ((c - 1) * .8f) + Vector3.up * .06f;
                    Spawn(root, "Assets/CozyQuest/Meshes/" + crops[c] + " leaves " + (stage + 1) + ".asset", foliage, at);
                    if (stage == 2) Spawn(root, "Assets/CozyQuest/Meshes/" + crops[c] + " crop.asset", craft, at);
                }
            Shot(main, "lineup-crops", centre + Vector3.up * .2f, offset.normalized * 3.4f, 30f);
            foreach (Transform child in root.transform) child.gameObject.SetActive(false);
            if (belt && belt.tool)
                foreach (bool hoe in new[]{ true, false })
                {
                    var tool = Object.Instantiate(belt.tool.gameObject, root.transform);
                    tool.SetActive(true); tool.transform.localScale = Vector3.one;
                    tool.transform.SetPositionAndRotation(centre + right * (hoe ? -.3f : .3f) + Vector3.up * .25f,
                        hoe ? Quaternion.LookRotation(right, Vector3.up) * Quaternion.Euler(-35f, 0, 0) : Quaternion.LookRotation(-back, Vector3.up));
                    foreach (Transform piece in tool.transform)
                        if (piece.name is "Hoe head" or "Tool handle" or "Axe head" or "Axe handle") piece.gameObject.SetActive(hoe == (piece.name is "Hoe head" or "Tool handle"));
                }
            Shot(main, "lineup-tools", centre + Vector3.up * .55f, offset.normalized * 2f, 30f);
            foreach (Transform child in root.transform) child.gameObject.SetActive(false);
            // Tilled soil as it joins: a block of six, an L of three, and one on its own, each square given the shape
            // for the squares beside it, as MeadowFarming does in play.
            var cells = new System.Collections.Generic.List<Vector2Int>
            {
                new Vector2Int(0, 0), new Vector2Int(1, 0), new Vector2Int(2, 0), new Vector2Int(0, 1), new Vector2Int(1, 1), new Vector2Int(2, 1),
                new Vector2Int(-3, 0), new Vector2Int(-3, 1), new Vector2Int(-2, 1), new Vector2Int(4, 0),
            };
            foreach (Vector2Int cell in cells)
            {
                int mask = (cells.Contains(cell + Vector2Int.up) ? 1 : 0) | (cells.Contains(cell + Vector2Int.right) ? 2 : 0)
                    | (cells.Contains(cell + Vector2Int.down) ? 4 : 0) | (cells.Contains(cell + Vector2Int.left) ? 8 : 0);
                Spawn(root, "Assets/CozyQuest/Meshes/Tilled soil " + mask + ".asset", craft, centre + new Vector3(cell.x, 0, cell.y) * MeadowFarming.TileSize + new Vector3(0, .005f, 4f));
            }
            Shot(main, "lineup-soil", centre + new Vector3(.6f, 0, 4.6f), offset.normalized * 7f, 30f);
            Object.DestroyImmediate(root);
        }
        // The wanderer close up, front and back, in a few outfits. The scene is put back as it was afterwards.
        static void Outfits(Camera main, VillagePlayer player)
        {
            var wardrobe = player.GetComponent<Wardrobe>();
            var belt = player.GetComponent<PlayerToolbelt>();
            if (!wardrobe || !wardrobe.catalog) return;
            string[] worn = { wardrobe.hat, wardrobe.eyes, wardrobe.mouth, wardrobe.mask, wardrobe.shirt, wardrobe.pants, wardrobe.shoes, wardrobe.gloves, wardrobe.bag };
            string[][] outfits =
            {
                worn,
                new[]{ "knit-cap", "round-glasses", "bandana", "", "flannel", "denim", "rain-boots", "garden-gloves", "rucksack" },
                new[]{ "sun-hat", "", "", "", "linen-tunic", "olive", "clogs", "leather-gloves", "belt-pouch" },
                new[]{ "ranger-cap", "goggles", "", "", "waistcoat", "brown-trousers", "leather-shoes", "mittens", "travel-pack" },
                new[]{ "", "", "", "fox-mask", "flannel", "olive", "work-boots", "", "rucksack" },
            };
            bool held = belt && belt.tool && belt.tool.gameObject.activeSelf;
            if (belt && belt.tool) belt.tool.gameObject.SetActive(false);
            Transform model = player.model;
            Vector3 focusAt = player.transform.position + Vector3.up * 1.02f;
            for (int i = 0; i < outfits.Length; i++)
            {
                Dress(wardrobe, outfits[i]);
                Shot(main, "outfit-" + i + "-front", focusAt, model.forward * 4.2f + model.right * 1.3f + Vector3.up * 1.2f, 30f);
                Shot(main, "outfit-" + i + "-back", focusAt, -model.forward * 4.2f + model.right * 1.6f + Vector3.up * 1.6f, 30f);
            }
            Dress(wardrobe, worn);
            if (belt && belt.tool) belt.tool.gameObject.SetActive(held);
        }
        static void Dress(Wardrobe wardrobe, string[] outfit)
        {
            wardrobe.hat = outfit[0]; wardrobe.eyes = outfit[1]; wardrobe.mouth = outfit[2]; wardrobe.mask = outfit[3]; wardrobe.shirt = outfit[4];
            wardrobe.pants = outfit[5]; wardrobe.shoes = outfit[6]; wardrobe.gloves = outfit[7]; wardrobe.bag = outfit[8];
            wardrobe.Apply();
        }
        static void Spawn(GameObject root, string meshPath, Material material, Vector3 at)
        {
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath); if (!mesh) return;
            Spawn(root, mesh, material, at);
        }
        static void Spawn(GameObject root, Mesh mesh, Material material, Vector3 at)
        {
            var go = new GameObject(mesh.name, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(root.transform, false); go.transform.position = at;
            go.GetComponent<MeshFilter>().sharedMesh = mesh; go.GetComponent<MeshRenderer>().sharedMaterial = material;
        }
        /// <summary>The environment's own views, for the Kenney nature pass (Library/CozyQuestNatureShots.request): the
        /// village, deep woods, the edge of a wood, open meadow, the town and its gardens, the pond, the map from high up,
        /// and the streamed world's kit in a row. Output: Library/CozyQuestShots/nature-*.png.</summary>
        public static void Nature()
        {
            Camera main = Camera.main;
            var player = Object.FindAnyObjectByType<VillagePlayer>();
            if (!main || !player) { File.WriteAllText("Library/CozyQuestNatureShots.result", "FAIL: no main camera or player in the open scene.\n"); return; }
            Directory.CreateDirectory(Folder);
            var follow = main.GetComponent<VillageCamera>();
            Vector3 offset = follow ? follow.offset : new Vector3(15.4f, 28.3f, -23.8f), home = player.transform.position;
            focus = null;
            foreach (var volume in Object.FindObjectsByType<Volume>())
                if (!focus && volume.sharedProfile && volume.sharedProfile.TryGet(out DepthOfField found)) focus = found;
            float focusWas = focus ? focus.focusDistance.value : 0f;
            var env = Object.FindAnyObjectByType<EnvironmentSystem>();
            if (env) env.Scan();
            // Places out in the wild, by how wooded they are: well inside the world, clear of towns and anything kept clear.
            Vector3 Find(System.Func<float, bool> wanted, float from)
            {
                for (float r = from; r < 220f; r += 6f)
                    for (int k = 0; k < 24; k++)
                    {
                        float a = k * Mathf.PI * 2f / 24f;
                        var at = new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r);
                        if (!WorldGrid.Inside(at, 40f) || EnvironmentRules.InSettlement(at) || EnvironmentRules.Blocked(at, 6f)) continue;
                        if (wanted(ChunkLayout.Wood(at.x, at.z))) return at;
                    }
                return new Vector3(from, 0f, 0f);
            }
            Vector3 woods = Find(w => w > .62f, 60f), edge = Find(w => w > .3f && w < .45f, 60f), meadow = Find(w => w < .05f, 70f);
            Shot(main, "nature-gameplay", home, offset);
            Shot(main, "nature-village", new Vector3(-2f, 0, 2f), offset * 1.9f);
            Shot(main, "nature-woods", woods, offset * .9f);
            Shot(main, "nature-woods-close", woods, offset * .42f);
            Shot(main, "nature-edge", edge, offset);
            Shot(main, "nature-meadow", meadow, offset);
            Shot(main, "nature-town", new Vector3(0f, 0, -58f), offset * 1.25f);
            Shot(main, "nature-town-gardens", new Vector3(-14f, 0, -72f), offset * .6f);
            Shot(main, "nature-pond", new Vector3(12f, 0, -2f), offset * .5f);
            Shot(main, "nature-high", new Vector3(-20f, 0, -20f), offset * 2.6f);
            KitRow(main, offset);
            if (focus) focus.focusDistance.value = focusWas;
            File.WriteAllText("Library/CozyQuestNatureShots.result", "PASS: nature shots saved to " + Folder + " (woods at " + woods.ToString("F0") + ", edge " + edge.ToString("F0")
                + ", meadow " + meadow.ToString("F0") + ")\n");
        }
        /// <summary>The high isometric view as the game shows it (Library/CozyQuestIsoShots.request, and the end of the
        /// isometric look pass): the wanderer's home at play's zoom, close and wide, the village, the brook, the town, the
        /// edge of the village and the wild, and the view with the hammer in hand, to Library/CozyQuestShots/iso-*.png.</summary>
        public static void Isometric()
        {
            Camera main = Camera.main;
            var player = Object.FindAnyObjectByType<VillagePlayer>();
            if (!main || !player) { File.WriteAllText("Library/CozyQuestIsoShots.result", "FAIL: no main camera or player in the open scene.\n"); return; }
            Directory.CreateDirectory(Folder);
            var follow = main.GetComponent<VillageCamera>();
            Vector3 view = follow ? follow.offset : VillageBuilder.DioramaOffset, home = player.transform.position;
            // An offset that frames this half-height (Shot frames an orthographic view as a perspective one this far back would).
            Vector3 Size(float half) => view.normalized * (half / Mathf.Tan(VillageBuilder.DioramaFov * .5f * Mathf.Deg2Rad));
            focus = null;
            var env = Object.FindAnyObjectByType<EnvironmentSystem>();
            if (env) env.Scan();
            Shot(main, "iso-home", home, Size(VillageBuilder.IsoZoom));
            Shot(main, "iso-close", home + Vector3.up * .8f, Size(6.5f));
            Shot(main, "iso-wide", new Vector3(0f, 0f, 2f), Size(24f));
            Shot(main, "iso-building", home, Size(34f));
            Shot(main, "iso-village", new Vector3(2f, 0f, 6f), Size(16f));
            Shot(main, "iso-brook", new Vector3(12f, 0f, 8f), Size(12f));
            Shot(main, "iso-town", new Vector3(0f, 0f, -58f), Size(16f));
            Shot(main, "iso-town-wide", new Vector3(0f, 0f, -52f), Size(26f));
            Shot(main, "iso-edge", new Vector3(-30f, 0f, -20f), Size(16f));
            Shot(main, "iso-wild", new Vector3(70f, 0f, 40f), Size(16f));
            File.WriteAllText("Library/CozyQuestIsoShots.result", "PASS: isometric shots saved to " + Folder + "/iso-*.png\n");
        }
        /// <summary>The vale village from the game's camera (Library/CozyQuestValeShots.request): the whole of it framed as the
        /// concept picture is, the square, each house, the fall and pool, the stone bridge, the market, the far bank, the upland,
        /// to Library/CozyQuestShots/vale-*.png.</summary>
        public static void Vale()
        {
            Camera main = Camera.main;
            var player = Object.FindAnyObjectByType<VillagePlayer>();
            if (!main || !player) { File.WriteAllText("Library/CozyQuestValeShots.result", "FAIL: no main camera or player in the open scene.\n"); return; }
            Directory.CreateDirectory(Folder);
            var follow = main.GetComponent<VillageCamera>();
            Vector3 view = follow ? follow.offset : VillageBuilder.DioramaOffset;
            Vector3 Size(float half) => view.normalized * (half / Mathf.Tan(VillageBuilder.DioramaFov * .5f * Mathf.Deg2Rad));
            Vector3 P(float u, float v, float y = 0f) => Quaternion.Euler(0f, VillageBuilder.ValeYaw, 0f) * new Vector3(u, y, v);
            focus = null;
            Shot(main, "vale-whole", P(-3f, -3f), Size(21f));
            Shot(main, "vale-play", player.transform.position, Size(14f));
            Shot(main, "vale-square", P(0f, 1.5f), Size(8f));
            Shot(main, "vale-home", P(-1f, 12f, 1f), Size(8f));
            Shot(main, "vale-west", P(-14f, 3.5f, 1.4f), Size(8f));
            Shot(main, "vale-east", P(14f, -1f), Size(8f));
            Shot(main, "vale-falls", P(-21f, 8.5f, 1f), Size(8f));
            Shot(main, "vale-bridge", P(-9.4f, -12.5f), Size(7f));
            Shot(main, "vale-market", P(8f, -6f), Size(7f));
            Shot(main, "vale-farbank", P(-25f, -12f), Size(9f));
            Shot(main, "vale-close", player.transform.position + Vector3.up * .8f, Size(6f));
            Shot(main, "vale-wall", P(-7.5f, 6.5f, .6f), Size(3.5f));
            Shot(main, "vale-wall2", P(-13f, -1.5f, .6f), Size(3.5f));
            Shot(main, "vale-fields", new Vector3(4.5f, 1.6f, 23f), Size(5.5f));
            File.WriteAllText("Library/CozyQuestValeShots.result", "PASS: vale shots saved to " + Folder + "/vale-*.png\n");
        }
        /// <summary>The kit house three ways (Library/CozyQuestKitShots.request → roof-kit-*.png): as it is, with its
        /// materials' see-through off, and in the Storybook textured shader — to find what keeps it from showing.</summary>
        public static void KitShots()
        {
            Camera main = Camera.main;
            var home = GameObject.Find("Vale home");
            if (!main || !home) { File.WriteAllText("Library/CozyQuestKitShots.result", "FAIL: no camera or home\n"); return; }
            Directory.CreateDirectory(Folder);
            var follow = main.GetComponent<VillageCamera>();
            Vector3 view = follow ? follow.offset : VillageBuilder.DioramaOffset;
            Vector3 size = view.normalized * (7f / Mathf.Tan(VillageBuilder.DioramaFov * .5f * Mathf.Deg2Rad));
            Vector3 at = home.transform.position + Vector3.up * 3f;
            focus = null;
            var r = home.GetComponent<MeshRenderer>();
            Material[] was = r.sharedMaterials;
            Shot(main, "kit-a-as-is", at, size);
            var copies = new Material[was.Length];
            for (int i = 0; i < was.Length; i++) { copies[i] = new Material(was[i]); copies[i].SetFloat("_SeeThrough", 0f); }
            r.sharedMaterials = copies;
            Shot(main, "kit-b-no-see-through", at, size);
            Shader textured = Shader.Find("CozyQuest/Storybook textured");
            for (int i = 0; i < was.Length; i++) { copies[i] = new Material(textured); copies[i].SetTexture("_BaseMap", was[i].GetTexture("_BaseMap")); }
            r.sharedMaterials = copies;
            Shot(main, "kit-c-textured-shader", at, size);
            r.sharedMaterials = was;
            File.WriteAllText("Library/CozyQuestKitShots.result", "PASS: kit shots saved to " + Folder + "/kit-*.png\n");
        }
        /// <summary>The things of the restyle still to do side by side under the vale's light (Library/CozyQuestShowcase.request
        /// → showcase-*.png): ripe crops and their produce, the animals, the wanderer and the villagers, far below the map.</summary>
        public static void Showcase()
        {
            Camera main = Camera.main;
            if (!main) { File.WriteAllText("Library/CozyQuestShowcase.result", "FAIL: no camera\n"); return; }
            Directory.CreateDirectory(Folder);
            var root = new GameObject("Showcase") { hideFlags = HideFlags.HideAndDontSave };
            Vector3 at = new Vector3(0f, -400f, 0f);
            Material craft = AssetDatabase.LoadAssetAtPath<Material>("Assets/CozyQuest/Materials/Storybook craft.mat");
            var floor = GameObject.CreatePrimitive(PrimitiveType.Plane); floor.transform.SetParent(root.transform, false);
            floor.transform.position = at + new Vector3(4f, -.01f, 2f); floor.transform.localScale = Vector3.one * 3f;
            var green = new Material(Shader.Find("Universal Render Pipeline/Lit")); green.color = new Color(.36f, .55f, .22f); floor.GetComponent<Renderer>().sharedMaterial = green;
            void Put(Mesh mesh, Vector3 where, float scale = 1f)
            {
                if (!mesh) return;
                var go = new GameObject(mesh.name, typeof(MeshFilter), typeof(MeshRenderer)); go.transform.SetParent(root.transform, false);
                go.transform.position = where; go.transform.localScale = Vector3.one * scale;
                go.GetComponent<MeshFilter>().sharedMesh = mesh; go.GetComponent<MeshRenderer>().sharedMaterial = craft;
            }
            var crops = AssetDatabase.LoadAssetAtPath<CropCatalog>(VillageBuilder.CatalogPath);
            int count = 0;
            if (crops)
                foreach (CropType crop in crops.crops)
                {
                    if (count >= 24) break;
                    int col = count % 12, row = count / 12;
                    if (crop.stages.Length > 0) Put(crop.stages[crop.stages.Length - 1], at + new Vector3(col * 1.1f - 2f, 0f, 6f - row * 1.4f), 1.6f);
                    Put(crop.single, at + new Vector3(col * 1.1f - 2f, 0f, 3.2f - row * .9f), 2.5f);
                    count++;
                }
            // The animals and the people as they stand in the scene, copied here.
            float x = -2f;
            foreach (AmbientCreature creature in Object.FindObjectsByType<AmbientCreature>(FindObjectsSortMode.None))
            {
                if (x > 12f) break;
                var copy = Object.Instantiate(creature.gameObject, root.transform); copy.transform.SetPositionAndRotation(at + new Vector3(x, 0f, -.4f), Quaternion.Euler(0f, 200f, 0f));
                foreach (MonoBehaviour b in copy.GetComponentsInChildren<MonoBehaviour>()) b.enabled = false;
                x += 1.6f;
            }
            x = -2f;
            var people = new System.Collections.Generic.List<GameObject>();
            foreach (VillagePlayer p in Object.FindObjectsByType<VillagePlayer>(FindObjectsSortMode.None)) if (p.model) people.Add(p.model.gameObject);
            foreach (VillageNpc npc in Object.FindObjectsByType<VillageNpc>(FindObjectsSortMode.None)) people.Add(npc.gameObject);
            foreach (GameObject person in people)
            {
                if (x > 12f) break;
                var copy = Object.Instantiate(person, root.transform); copy.transform.SetPositionAndRotation(at + new Vector3(x, 0f, -3f), Quaternion.Euler(0f, 200f, 0f));
                foreach (MonoBehaviour b in copy.GetComponentsInChildren<MonoBehaviour>()) b.enabled = false;
                foreach (Collider c in copy.GetComponentsInChildren<Collider>()) c.enabled = false;
                x += 1.4f;
            }
            var follow = main.GetComponent<VillageCamera>();
            Vector3 view = follow ? follow.offset : VillageBuilder.DioramaOffset;
            focus = null;
            Shot(main, "showcase-all", at + new Vector3(4.5f, .5f, 1.5f), view.normalized * (8f / Mathf.Tan(VillageBuilder.DioramaFov * .5f * Mathf.Deg2Rad)));
            Shot(main, "showcase-crops", at + new Vector3(1.5f, .3f, 4.8f), view.normalized * (2.6f / Mathf.Tan(VillageBuilder.DioramaFov * .5f * Mathf.Deg2Rad)));
            Shot(main, "showcase-animals", at + new Vector3(1.2f, .4f, -.4f), view.normalized * (2.2f / Mathf.Tan(VillageBuilder.DioramaFov * .5f * Mathf.Deg2Rad)));
            Shot(main, "showcase-folk", at + new Vector3(.2f, .7f, -3f), view.normalized * (1.8f / Mathf.Tan(VillageBuilder.DioramaFov * .5f * Mathf.Deg2Rad)));
            Object.DestroyImmediate(root); Object.DestroyImmediate(green);
            File.WriteAllText("Library/CozyQuestShowcase.result", "PASS: " + count + " crops, " + people.Count + " people\n");
        }
        /// <summary>The stone bridge's reach of the river as it is and with each of a few parts hidden
        /// (Library/CozyQuestBankShots.request → bank-*.png), to tell which part makes what.</summary>
        public static void BankShots()
        {
            Camera main = Camera.main;
            if (!main) { File.WriteAllText("Library/CozyQuestBankShots.result", "FAIL: no camera\n"); return; }
            Directory.CreateDirectory(Folder);
            var follow = main.GetComponent<VillageCamera>();
            Vector3 view = follow ? follow.offset : VillageBuilder.DioramaOffset;
            Vector3 size = view.normalized * (4f / Mathf.Tan(VillageBuilder.DioramaFov * .5f * Mathf.Deg2Rad));
            Vector3 at = Quaternion.Euler(0f, VillageBuilder.ValeYaw, 0f) * new Vector3(-12.4f, 0f, -12.5f);
            focus = null;
            Shot(main, "bank-as-is", at, size);
            var report = new System.Text.StringBuilder();
            foreach (string part in new[]{ "River rock face", "Vale ground", "Ground grass" })
            {
                var hidden = new System.Collections.Generic.List<Renderer>();
                foreach (Renderer r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
                    if (r.enabled && (r.name.StartsWith(part) || (r.GetComponent<MeshFilter>() && r.GetComponent<MeshFilter>().sharedMesh && r.GetComponent<MeshFilter>().sharedMesh.name.StartsWith(part)))) { r.enabled = false; hidden.Add(r); }
                Shot(main, "bank-without-" + part.ToLowerInvariant().Replace(' ', '-'), at, size);
                report.AppendLine(part + ": " + hidden.Count + " hidden");
                foreach (Renderer r in hidden) r.enabled = true;
            }
            File.WriteAllText("Library/CozyQuestBankShots.result", "PASS\n" + report);
        }
        /// <summary>Each vale house shut and opened up as HouseCutaway opens it while the wanderer is inside
        /// (Library/CozyQuestHouseShots.request → house-*.png).</summary>
        public static void HouseShots()
        {
            Camera main = Camera.main;
            if (!main) { File.WriteAllText("Library/CozyQuestHouseShots.result", "FAIL: no camera\n"); return; }
            Directory.CreateDirectory(Folder);
            var follow = main.GetComponent<VillageCamera>();
            Vector3 view = follow ? follow.offset : VillageBuilder.DioramaOffset;
            Vector3 size = view.normalized * (6.5f / Mathf.Tan(VillageBuilder.DioramaFov * .5f * Mathf.Deg2Rad));
            focus = null;
            var report = new System.Text.StringBuilder();
            foreach (HouseCutaway house in Object.FindObjectsByType<HouseCutaway>(FindObjectsSortMode.None))
            {
                string name = house.name.ToLowerInvariant().Replace(' ', '-');
                Vector3 at = house.transform.position + Vector3.up * 2f;
                Shot(main, "house-" + name + "-shut", at, size);
                // Opened as for each floor (a house of one storey: as for its one room).
                var floors = house.levels != null && house.levels.Length > 0 ? house.levels : new[]{ new HouseCutaway.Level { hidden = house.shell } };
                for (int i = 0; i < floors.Length; i++)
                {
                    foreach (Renderer r in floors[i].hidden) if (r) r.enabled = false;
                    if (floors[i].shown != null) foreach (Renderer r in floors[i].shown) if (r) r.enabled = true;
                    Shot(main, "house-" + name + "-open" + (floors.Length > 1 ? "-floor" + i : ""), at + Vector3.up * (i * 2.5f), size);
                    foreach (Renderer r in floors[i].hidden) if (r) r.enabled = true;
                    if (floors[i].shown != null) foreach (Renderer r in floors[i].shown) if (r) r.enabled = false;
                }
                var door = house.GetComponentInChildren<HingedDoor>();
                report.AppendLine(house.name + ": " + floors.Length + " floors (" + string.Join(", ", System.Array.ConvertAll(floors, f => f.hidden.Length + " parts go")) + "), door " + (door ? "at " + door.transform.position.ToString("F2") : "none"));
            }
            File.WriteAllText("Library/CozyQuestHouseShots.result", "PASS: house shots saved to " + Folder + "/house-*.png\n" + report);
        }
        /// <summary>A look at the east house's roof three ways: as it is, without the sun's shadows, and with the sun from the
        /// other side (Library/CozyQuestRoofTest.request, Library/CozyQuestShots/roof-*.png). A mark that stays in all three
        /// is in the roof itself; one that goes without shadows, or moves with the sun, is a shadow.</summary>
        public static void RoofTest()
        {
            Camera main = Camera.main;
            var daylight = Object.FindAnyObjectByType<VillageDaylight>();
            Light sun = daylight ? daylight.sun : null;
            if (!main || !sun) { File.WriteAllText("Library/CozyQuestRoofTest.result", "FAIL: no main camera or sun in the open scene.\n"); return; }
            Directory.CreateDirectory(Folder);
            var follow = main.GetComponent<VillageCamera>();
            Vector3 view = follow ? follow.offset : VillageBuilder.DioramaOffset;
            Vector3 size = view.normalized * (5f / Mathf.Tan(VillageBuilder.DioramaFov * .5f * Mathf.Deg2Rad));
            Vector3 at = Quaternion.Euler(0f, VillageBuilder.ValeYaw, 0f) * new Vector3(14.5f, 4f, 0f);
            focus = null;
            Shot(main, "roof-as-is", at, size);
            LightShadows shadows = sun.shadows; sun.shadows = LightShadows.None;
            Shot(main, "roof-no-shadows", at, size);
            sun.shadows = shadows;
            Quaternion was = sun.transform.rotation; sun.transform.rotation = Quaternion.Euler(40f, 160f, 0f);
            Shot(main, "roof-sun-160", at, size);
            sun.transform.rotation = was;
            File.WriteAllText("Library/CozyQuestRoofTest.result", "PASS: roof shots saved to " + Folder + "/roof-*.png (sun " + was.eulerAngles + ")\n");
        }
        // Every model of the streamed world's kit in rows on a patch of meadow far below the map.
        static void KitRow(Camera main, Vector3 offset)
        {
            var streamer = Object.FindAnyObjectByType<WorldStreamer>();
            ChunkKit kit = streamer ? streamer.kit : null;
            if (!kit) return;
            var root = new GameObject("Kit row") { hideFlags = HideFlags.HideAndDontSave };
            var at = new Vector3(0f, -400f, 0f);
            var rows = new (Mesh[] meshes, Material material, float step)[]
            {
                (kit.trees, kit.flora, 4.5f), (new[]{ kit.stump }, kit.flora, 2f), (kit.bushes, kit.flora, 2.4f), (kit.details ?? new Mesh[0], kit.flora, 2f), (kit.rocks, kit.stone, 2.2f),
                (kit.pebbles, kit.stone, 1.2f), (kit.flowers, kit.grass, 1.2f), (kit.tufts, kit.grass, 1.2f),
            };
            float z = 0f, width = 0f;
            foreach (var row in rows)
            {
                float x = 0f;
                foreach (Mesh mesh in row.meshes)
                {
                    if (!mesh) continue;
                    Spawn(root, mesh, row.material, at + new Vector3(x, 0f, z));
                    x += row.step;
                }
                width = Mathf.Max(width, x);
                z -= row.step >= 4f ? 6f : 2.6f;
            }
            // The ground under them.
            var ground = new Mesh { hideFlags = HideFlags.HideAndDontSave };
            Color green = ArtPalette.GrassLight.linear;
            ground.SetVertices(new[]{ at + new Vector3(-8f, -.01f, 8f), at + new Vector3(width + 8f, -.01f, 8f), at + new Vector3(width + 8f, -.01f, z - 8f), at + new Vector3(-8f, -.01f, z - 8f) });
            ground.SetColors(new[]{ green, green, green, green }); ground.SetTriangles(new[]{ 0, 1, 2, 0, 2, 3 }, 0); ground.RecalculateNormals();
            Spawn(root, ground, kit.ground, Vector3.zero);
            // Framed on the models themselves: all of them, then the small ones (everything but the trees) up close.
            void Framed(string name, System.Func<Renderer, bool> which)
            {
                var models = new Bounds(at, Vector3.zero); bool any = false;
                foreach (Renderer r in root.GetComponentsInChildren<Renderer>())
                    if (r.GetComponent<MeshFilter>().sharedMesh != ground && which(r)) { if (!any) models = r.bounds; else models.Encapsulate(r.bounds); any = true; }
                float distance = models.extents.magnitude / Mathf.Tan(main.fieldOfView * .5f * Mathf.Deg2Rad) * .8f;
                Shot(main, name, models.center, offset.normalized * distance);
            }
            Framed("nature-kit", r => true);
            Framed("nature-kit-small", r => r.transform.position.z < at.z - 1f);
            Object.DestroyImmediate(ground);
            Object.DestroyImmediate(root);
        }
        static DepthOfField focus;
        // Every shot is focused on its own subject, so close-ups are as sharp as the game view.
        internal static void Shot(Camera template, string name, Vector3 subject, Vector3 offset, float fov = 0f)
        {
            if (focus && !template.orthographic) focus.focusDistance.value = offset.magnitude;
            var go = new GameObject("Art review camera") { hideFlags = HideFlags.HideAndDontSave };
            var camera = go.AddComponent<Camera>();
            camera.CopyFrom(template);
            if (fov > 0f) camera.fieldOfView = fov;
            Vector3 back = offset;
            if (camera.orthographic)
            {
                // What a perspective view this far back would frame at the subject; stood well back, as the game camera is.
                camera.orthographicSize = Mathf.Max(.4f, offset.magnitude * Mathf.Tan((fov > 0f ? fov : VillageBuilder.DioramaFov) * .5f * Mathf.Deg2Rad));
                back = offset.normalized * VillageBuilder.DioramaOffset.magnitude;
                camera.nearClipPlane = 1f; camera.farClipPlane = back.magnitude + 120f;
            }
            else camera.nearClipPlane = Mathf.Min(template.nearClipPlane, offset.magnitude * .2f);
            var data = go.AddComponent<UniversalAdditionalCameraData>();
            data.renderPostProcessing = true; data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            go.transform.SetPositionAndRotation(subject + back, Quaternion.LookRotation(-offset));
            var target = new RenderTexture(1600, 900, 24, RenderTextureFormat.ARGB32) { antiAliasing = 1 };
            var request = new RenderPipeline.StandardRequest { destination = target };
            if (RenderPipeline.SupportsRenderRequest(camera, request)) RenderPipeline.SubmitRenderRequest(camera, request);
            else { camera.targetTexture = target; camera.Render(); camera.targetTexture = null; }
            var previous = RenderTexture.active; RenderTexture.active = target;
            var image = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0); image.Apply();
            RenderTexture.active = previous;
            File.WriteAllBytes(Folder + "/" + name + ".png", image.EncodeToPNG());
            Object.DestroyImmediate(image); target.Release(); Object.DestroyImmediate(target); Object.DestroyImmediate(go);
        }
    }
}
