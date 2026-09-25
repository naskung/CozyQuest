using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;

namespace CozyQuest.Editor
{
    // Bakes ordinary, editable scene objects. Nothing is generated when the game starts.
    [InitializeOnLoad]
    public static partial class VillageBuilder
    {
        const string Root = "Assets/CozyQuest";
        static readonly Dictionary<string, Material> palette = new Dictionary<string, Material>();
        static Transform parent;
        static Mesh roof;
        static Mesh softBox;
        static Mesh leaf;
        static Mesh[] grass;
        static Mesh[] shrub;
        static Mesh[] canopy;
        static double nextWatch;
        static VillageBuilder() { EditorApplication.update += WatchForRequests; }
        // An agent editing this project from outside Unity leaves a request file behind. The open editor
        // notices it within a second and regenerates that part of the village itself.
        static void WatchForRequests()
        {
            if (EditorApplication.timeSinceStartup < nextWatch) return;
            nextWatch = EditorApplication.timeSinceStartup + 1d;
            if (EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (Requested("Library/CozyQuestBuild.request")) Build();
            else if (Requested("Library/CozyQuestCottage.request")) RebuildCottage();
            else if (Requested("Library/CozyQuestGarden.request")) RebuildGarden();
            else if (Requested("Library/CozyQuestTools.request")) InstallTools();
            else if (Requested("Library/CozyQuestInventory.request")) InstallInventory();
            else if (Requested("Library/CozyQuestArt.request")) RefreshStorybookArt();
            else if (Requested("Library/CozyQuestHud.request")) RebuildHud();
            else if (Requested("Library/CozyQuestLook.request")) ApplyGoldenHourArt();
            else if (Requested("Library/CozyQuestAudio.request")) RebuildSounds();
            else if (Requested("Library/CozyQuestWanderer.request")) RebuildWanderer();
        }
        static bool Requested(string path)
        {
            if (!File.Exists(path)) return false;
            File.Delete(path);
            return true;
        }
        [MenuItem("CozyQuest/Build starter village")]
        public static void Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            Scene scene = SceneManager.GetActiveScene();
            if (scene.path != "Assets/Scenes/SampleScene.unity")
                scene = EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity");
            // Preserve the template camera, sun, volume, and any unrelated scene objects.
            var previous = GameObject.Find("Willowmere Village");
            if (previous) Object.DestroyImmediate(previous);
            parent = new GameObject("Willowmere Village").transform;
            Directory.CreateDirectory(Root + "/Materials");
            Directory.CreateDirectory(Root + "/Meshes");
            LoadPalette();
            softBox = SaveMesh("Soft rounded box", RoundedBoxMesh());
            roof = SaveMesh("Soft cottage roof", SoftRoofMesh());
            leaf = SaveMesh("Leaf", LeafMesh());
            // Undergrowth is baked into shared cluster meshes. One renderer per patch or bush, not one per blade.
            grass = Variants("Grass patch", 6, GrassPatchMesh);
            shrub = Variants("Leafy bush", 4, BushMesh);
            canopy = Variants("Broadleaf canopy", 4, CanopyMesh);
            Transform world = Group("Landscape");
            Box("Village meadow", new Vector3(0,-.45f,0), new Vector3(48,.9f,48), "Meadow", world);
            Box("Soil foundation", new Vector3(0,-1.05f,0), new Vector3(48, .45f,48), "Earth", world);
            // The meadow opens onto the streamed world (InstallWorld); its edge is the world's, 512 metres across.
            BuildGroundCover(); BuildPaths(); BuildHouse(); BuildGarden(); BuildForest(); BuildCave(); BuildDetails(); BuildUndergrowth();
            var player = BuildPlayer();
            BuildWeather(player);
            Camera camera = Camera.main;
            if (!camera) { camera = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener)).GetComponent<Camera>(); camera.tag = "MainCamera"; }
            camera.allowHDR=true;
            var follow = camera.GetComponent<VillageCamera>();
            if (!follow) follow = camera.gameObject.AddComponent<VillageCamera>();
            follow.target = player.transform; player.view = camera.transform;
            ConfigureVillageLighting();
            BuildHud(player);
            BuildTools(player);
            BuildWindows(Object.FindAnyObjectByType<VillageHud>(), player);
            BuildGroundItems();
            InstallCrops(player, Object.FindAnyObjectByType<VillageHud>());
            InstallTime(player, Object.FindAnyObjectByType<VillageHud>());
            InstallCraft(player, Object.FindAnyObjectByType<VillageHud>());
            InstallFurniture(player, Object.FindAnyObjectByType<VillageHud>());
            InstallMap(player, Object.FindAnyObjectByType<VillageHud>());
            InstallWildlife(player);
            PortraitLayer(player);
            ApplyStorybookArt();
            BuildGoldenHour(player);
            InstallWorld(player);
            BuildAudio(player);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            if (SceneView.lastActiveSceneView) SceneView.lastActiveSceneView.LookAt(new Vector3(0,0,2), Quaternion.Euler(45,-30,0), 27f);
            File.WriteAllText("Library/CozyQuestBuild.result", "PASS: Starter village saved to SampleScene.\n");
            Debug.Log("CozyQuest: Starter village is ready. Open Game and press Play. WASD / arrows to walk; R to return home.");
        }
        // This is deliberately a full art rebuild: all generated cubes are replaced with the shared rounded mesh.
        // Gameplay components are re-created and rebound by Build, but manual transforms in the generated hierarchy reset.
        [MenuItem("CozyQuest/Rebuild rounded visual style")]
        public static void RebuildRoundedVisualStyle()
        {
            Build();
            Debug.Log("CozyQuest: Rebuilt the complete village in the rounded storybook visual style.");
        }
        // Rebuilds the cottage alone, so the walk-in house can be reshaped without resetting the village.
        [MenuItem("CozyQuest/Rebuild cottage")]
        public static void RebuildCottage()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            Scene scene = SceneManager.GetActiveScene();
            if (scene.path != "Assets/Scenes/SampleScene.unity") scene = EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity");
            parent = GameObject.Find("Willowmere Village")?.transform;
            if (!parent) { Build(); return; }
            LoadPalette();
            softBox = SaveMesh("Soft rounded box", RoundedBoxMesh());
            roof = SaveMesh("Soft cottage roof", SoftRoofMesh());
            // Clear the cottage and anything left over from the old teleporting interior.
            foreach (string stale in new[]{"Timber cottage","Cottage interior","Cottage door interaction"})
            {
                Transform previous = parent.Find(stale);
                if (previous) Object.DestroyImmediate(previous.gameObject);
            }
            BuildHouse();
            var player = Object.FindAnyObjectByType<VillagePlayer>();
            if (player && !player.GetComponent<PlayerInteractor>()) player.gameObject.AddComponent<PlayerInteractor>();
            // The old cutaway lived on the character. Clear what it left behind.
            foreach (Transform node in parent.GetComponentsInChildren<Transform>(true))
                GameObjectUtility.RemoveMonoBehavioursWithMissingScript(node.gameObject);
            BuildInteractionPrompt(Object.FindAnyObjectByType<VillageHud>());
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log("CozyQuest: Cottage rebuilt. Walk up to the door, press E, and step inside.");
        }
        // Every material the village uses. Cheap to reload, and no partial rebuild can miss one.
        // Rebuilds the kitchen garden alone, so the farming plots can be reshaped without resetting the village.
        [MenuItem("CozyQuest/Rebuild garden")]
        public static void RebuildGarden()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            Scene scene = SceneManager.GetActiveScene();
            if (scene.path != "Assets/Scenes/SampleScene.unity") scene = EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity");
            parent = GameObject.Find("Willowmere Village")?.transform;
            if (!parent) { Build(); return; }
            LoadPalette();
            Transform previous = parent.Find("Kitchen garden");
            if (previous) Object.DestroyImmediate(previous.gameObject);
            BuildGarden();
            var player = Object.FindAnyObjectByType<VillagePlayer>();
            if (player && !player.GetComponent<PlayerInteractor>()) player.gameObject.AddComponent<PlayerInteractor>();
            var hud = Object.FindAnyObjectByType<VillageHud>();
            BuildInteractionPrompt(hud);
            BuildSatchelPanel(hud, player ? Bag(player) : null);
            foreach (Transform node in parent.GetComponentsInChildren<Transform>(true))
                GameObjectUtility.RemoveMonoBehavioursWithMissingScript(node.gameObject);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log("CozyQuest: Kitchen garden rebuilt. Stand on a bed and press E to sow or pick.");
        }
        static PlayerBag Bag(VillagePlayer player)
        {
            var bag = player.GetComponent<PlayerBag>();
            return bag ? bag : player.gameObject.AddComponent<PlayerBag>();
        }
        // Generated trees and rocks receive a deterministic identity at bake time. SaveGame uses this rather than
        // nearest-position matching, so a later art pass can move scenery without corrupting a player's world state.
        static void SetWorldId(Component target, string kind, Vector3 position)
        {
            var marker = target.GetComponent<PersistentWorldId>() ?? target.gameObject.AddComponent<PersistentWorldId>();
            marker.Set(kind + ":" + Mathf.RoundToInt(position.x * 100f) + ":" + Mathf.RoundToInt(position.z * 100f));
            EditorUtility.SetDirty(marker);
        }
        [MenuItem("CozyQuest/Install meadow tools")]
        public static void InstallTools()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            Scene scene = SceneManager.GetActiveScene();
            if (scene.path != "Assets/Scenes/SampleScene.unity") return;
            parent = GameObject.Find("Willowmere Village")?.transform;
            if (!parent) return;
            // Only finish the pending migrations if this saved scene has not received them yet.
            if (!Object.FindAnyObjectByType<BuildingCutaway>()) RebuildCottage();
            if (Object.FindObjectsByType<FarmPlot>().Length == 0) RebuildGarden();
            LoadPalette();
            BuildTools(Object.FindAnyObjectByType<VillagePlayer>());
            BuildInventory(Object.FindAnyObjectByType<VillageHud>(), Object.FindAnyObjectByType<VillagePlayer>());
            EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene); AssetDatabase.SaveAssets();
            Debug.Log("CozyQuest: Meadow tools and inventory installed; select 1/2/3, F to use, Tab or I for inventory.");
        }
        [MenuItem("CozyQuest/Install inventory")]
        public static void InstallInventory()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            Scene scene = SceneManager.GetActiveScene();
            if (scene.path != "Assets/Scenes/SampleScene.unity") return;
            parent = GameObject.Find("Willowmere Village")?.transform;
            if (!parent) return;
            var player = Object.FindAnyObjectByType<VillagePlayer>();
            var belt = player ? player.GetComponent<PlayerToolbelt>() : null;
            if (!belt) { InstallTools(); return; }
            BuildInventory(Object.FindAnyObjectByType<VillageHud>(), player);
            EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene); AssetDatabase.SaveAssets();
            Debug.Log("CozyQuest: Inventory installed. Press Tab or I to open it.");
        }
        // Regenerates the HUD canvas alone. Landmarks and every gameplay object are left untouched.
        [MenuItem("CozyQuest/Rebuild HUD")]
        public static void RebuildHud()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            Scene scene = SceneManager.GetActiveScene();
            if (scene.path != "Assets/Scenes/SampleScene.unity") scene = EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity");
            parent = GameObject.Find("Willowmere Village")?.transform;
            var hud = Object.FindAnyObjectByType<VillageHud>();
            var player = Object.FindAnyObjectByType<VillagePlayer>();
            if (!parent || !hud || !player) return;
            BakeIcons();
            BakeUiSprites();
            BuildHudLayout(hud, player);
            BuildWindows(hud, player);
            EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene); AssetDatabase.SaveAssets();
            File.WriteAllText("Library/CozyQuestHud.result", "PASS: HUD rebuilt.\n");
            Debug.Log("CozyQuest: HUD rebuilt.");
        }
        [MenuItem("CozyQuest/Rebuild visual foundation")]
        public static void RebuildVisualFoundation()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            Scene scene = SceneManager.GetActiveScene();
            if (scene.path != "Assets/Scenes/SampleScene.unity") scene = EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity");
            parent = GameObject.Find("Willowmere Village")?.transform;
            if (!parent) { Build(); return; }
            LoadPalette();
            Transform previous = parent.Find("Village details");
            if (previous) Object.DestroyImmediate(previous.gameObject);
            BuildDetails();
            ConfigureVillageLighting();
            EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene); AssetDatabase.SaveAssets();
            Debug.Log("CozyQuest: Visual foundation rebuilt with the village well, market, lanterns and layered props.");
        }
        static void BuildTools(VillagePlayer player)
        {
            if (!player) return;
            var belt = player.GetComponent<PlayerToolbelt>();
            if (!belt) belt = player.gameObject.AddComponent<PlayerToolbelt>();
            if (!player.GetComponent<VillageToolAudio>()) player.gameObject.AddComponent<VillageToolAudio>();
            var field = parent.GetComponentInChildren<MeadowFarming>();
            if (!field)
            {
                field = Group("Meadow farming").gameObject.AddComponent<MeadowFarming>();
                field.meadow = parent.Find("Landscape/Village meadow").GetComponent<Collider>();
                // One mesh for the furrowed tile, one for its leaves and one for its roots. RefreshMeadowCrops fills them in.
                Transform prototype = Node("Meadow plot 1",Vector3.zero,field.transform);
                NoShadow(MeshObject("Furrowed soil",null,Vector3.zero,Vector3.one,CraftMat,prototype));
                Transform plant = Node("Turnip cluster",new Vector3(0,.1f,0),prototype);
                NoShadow(MeshObject("Leaves",null,Vector3.zero,Vector3.one,FoliageMat,plant));
                Renderer rootRenderer = NoShadow(MeshObject("Roots",null,Vector3.zero,Vector3.one,CraftMat,plant)).GetComponent<Renderer>();
                var reach = prototype.gameObject.AddComponent<BoxCollider>();
                reach.isTrigger = true; reach.center = new Vector3(0,.6f,0); reach.size = new Vector3(1.2f,1.2f,1.2f);
                var plot = prototype.gameObject.AddComponent<FarmPlot>();
                plot.needsSeeds = true; plot.harvest = 4; plot.plants = new[]{plant}; plot.vegetables = new[]{rootRenderer}; plot.Prime(false);
                field.plots = new FarmPlot[24]; field.plots[0] = plot;
                for(int i=1;i<field.plots.Length;i++)
                {
                    field.plots[i] = Object.Instantiate(plot,field.transform);
                    field.plots[i].name = "Meadow plot " + (i+1);
                }
                foreach(var tile in field.plots) tile.gameObject.SetActive(false);
            }
            belt.field = field;
            // Room for 24 meadow plots, so a twelve-plot pattern leaves as many again. An older scene with 12 gets
            // copies of its first (hidden) plot; plots already tilled in it are kept as they are.
            const int meadowPlots = 24;
            if (field.plots.Length < meadowPlots && field.plots.Length > 0 && field.plots[0])
            {
                var grown = new FarmPlot[meadowPlots];
                System.Array.Copy(field.plots, grown, field.plots.Length);
                for (int i = field.plots.Length; i < meadowPlots; i++)
                {
                    grown[i] = Object.Instantiate(field.plots[0], field.transform);
                    grown[i].name = "Meadow plot " + (i + 1);
                    grown[i].gameObject.SetActive(false);
                }
                field.plots = grown;
            }
            RefreshMeadowCrops(field);
            var excluded = new List<Bounds>();
            foreach(string name in new[]{"Stone lanes","Timber cottage","Old forest mine"})
            {
                Transform group = parent.Find(name); if (!group) continue;
                foreach(var renderer in group.GetComponentsInChildren<MeshRenderer>())
                {
                    Bounds bounds = renderer.bounds;
                    bounds.center = new Vector3(bounds.center.x,.5f,bounds.center.z);
                    bounds.size = new Vector3(bounds.size.x+.25f,2f,bounds.size.z+.25f);
                    excluded.Add(bounds);
                }
            }
            var carpets = new List<MeshFilter>(); var tufts = new List<Transform>();
            Mesh felledTrunk = SaveMesh("Felled trunk", FelledTrunkMesh()); ParticleSystem fallingLeaves = FellingLeaves();
            foreach(var node in parent.GetComponentsInChildren<Transform>())
            {
                if (node.name == "Ground grass" || node.name.StartsWith("Meadow ribbon")) carpets.Add(node.GetComponent<MeshFilter>());
                if (node.name == "Grass patch" || node.name == "Wildflower") tufts.Add(node);
                if (node.name == "Leafy bush")
                    foreach(var renderer in node.GetComponentsInChildren<Renderer>())
                    { var bounds = renderer.bounds; bounds.Expand(.2f); excluded.Add(bounds); }
                if (node.name != "Tree trunk") continue;
                var tree = node.GetComponent<ChoppableTree>();
                if (!tree) tree = node.gameObject.AddComponent<ChoppableTree>();
                SetWorldId(tree, "tree", node.position);
                foreach(Transform sibling in node.parent)
                    if (sibling.name == "Tree crown" && Vector3.ProjectOnPlane(sibling.position-node.position,Vector3.up).sqrMagnitude < .01f)
                        tree.crown = sibling;
                // A felled tree topples instead of vanishing: the trunk above the cut rides down with its crown.
                DressFelledTrunk(tree,felledTrunk); tree.leafBurst = fallingLeaves;
            }
            field.protectedGround = excluded.ToArray(); field.grassCarpets = carpets.ToArray(); field.tufts = tufts.ToArray();
            field.clippings = fallingLeaves;
            // Every wanderer starts with a sickle for cutting the grass before tilling. Unity saves an empty slot as a
            // default hoe, so the saved quick slots never hold gaps: one of each tool, in order, with the sickle added
            // to an older scene (the toolbelt pads the slots out to ten when the game starts).
            var starter = new List<ToolStack>();
            foreach (var item in belt.items) if (item != null && !starter.Exists(kept => kept.kind == item.kind)) starter.Add(item);
            // The watering can joins them the same way, full.
            bool Stored(ToolKind kind) { foreach (var item in belt.backpackItems) if (item != null && item.kind == kind && item.amount > 0) return true; return false; }
            if (!Stored(ToolKind.Sickle) && !starter.Exists(kept => kept.kind == ToolKind.Sickle)) starter.Add(new ToolStack { kind = ToolKind.Sickle });
            if (!Stored(ToolKind.WateringCan) && !starter.Exists(kept => kept.kind == ToolKind.WateringCan)) starter.Add(new ToolStack { kind = ToolKind.WateringCan, amount = PlayerToolbelt.CanCapacity });
            belt.items = starter.ToArray();
            // The tool hangs from a grip node in the right palm, which the walk rig swings with that arm.
            // It is rebuilt every time, so a change to its shape or its grip reaches an existing scene.
            if (!player.model.Find("Forearm")) BuildArms(player.model);
            Transform grip = player.model.Find(VillageWalkAnimation.GripName);
            foreach(Transform stale in player.model.GetComponentsInChildren<Transform>(true))
                if (stale && stale.name=="Held tool") Object.DestroyImmediate(stale.gameObject);
            if (!grip) grip = Node(VillageWalkAnimation.GripName,Vector3.zero,player.model);
            // Saved in the carry pose, so the editor shows the tool the way it is held in play.
            grip.SetLocalPositionAndRotation(VillageWalkAnimation.CarryGrip,VillageWalkAnimation.CarryRotation(ToolKind.Hoe));
            belt.tool = Node("Held tool",VillageWalkAnimation.ToolHold(Quaternion.identity),grip);
            // Each piece keeps the envelope of the box it replaced; the model is fitted inside that box.
            belt.handle = MeshObject("Handle",SaveMesh("Tool handle",ToolHandleMesh()),new Vector3(0,.28f,0),HandleScale,CraftMat,belt.tool);
            // The sickle brings its own short handle; the long one hides while it is in the hand.
            belt.sickleHandle = MeshObject("Sickle handle",SaveMesh("Sickle handle",SickleMesh(Fit(SickleHandleAt,SickleHandleScale),true,false)),SickleHandleAt,SickleHandleScale,CraftMat,belt.tool);
            belt.sickleHead = MeshObject("Sickle blade",SaveMesh("Sickle blade",SickleMesh(Fit(SickleBladeAt,SickleBladeScale),false,true)),SickleBladeAt,SickleBladeScale,CraftMat,belt.tool);
            belt.sickleHandle.SetActive(false); belt.sickleHead.SetActive(false);
            InstallWateringCan(player, belt);
            InstallRodAndHammer(player, belt);
            // Blade set a little outboard of the shaft, where it swings past the sleeve instead of through it.
            belt.hoeHead = MeshObject("Hoe head",SaveMesh("Hoe head",HoeHeadMesh()),new Vector3(.03f,.66f,.12f),HoeScale,CraftMat,belt.tool);
            belt.axeHead = MeshObject("Axe head",SaveMesh("Axe head",AxeHeadMesh()),new Vector3(.09f,.63f,0),AxeScale,CraftMat,belt.tool);
            belt.axeHead.SetActive(false);
            if (!belt.marker)
            {
                Transform marker = Node("Tool footprint",Vector3.zero,field.transform);
                foreach(float side in new[]{-1f,1f})
                {
                    Box("Edge",new Vector3(side*.6f,0,0),new Vector3(.035f,.02f,1.2f),"Cream",marker,false);
                    Box("Edge",new Vector3(0,0,side*.6f),new Vector3(1.2f,.02f,.035f),"Cream",marker,false);
                }
                belt.marker = BakeCluster(marker,"Tool footprint","Cream");
                belt.readyMaterial = palette["Cream"]; belt.blockedMaterial = palette["Roof"];
            }
            var hud = Object.FindAnyObjectByType<VillageHud>();
            if (hud && !hud.tools) BuildHudLayout(hud, player);
        }
        static Renderer BakeCluster(Transform node,string name,string material)
        {
            var filters = node.GetComponentsInChildren<MeshFilter>();
            var parts = new CombineInstance[filters.Length];
            for(int i=0;i<filters.Length;i++) parts[i] = new CombineInstance { mesh=filters[i].sharedMesh, transform=node.worldToLocalMatrix*filters[i].transform.localToWorldMatrix };
            var mesh = new Mesh(); mesh.CombineMeshes(parts,true,true);
            foreach(var filter in filters) Object.DestroyImmediate(filter.gameObject);
            node.gameObject.AddComponent<MeshFilter>().sharedMesh = SaveMesh(name,mesh);
            var renderer = node.gameObject.AddComponent<MeshRenderer>(); renderer.sharedMaterial = palette[material]; renderer.shadowCastingMode = ShadowCastingMode.Off;
            return renderer;
        }
        static void BuildSatchelPanel(VillageHud hud, PlayerBag bag)
        {
            if (!hud) return;
            hud.bag = bag;
            if (hud.satchel) return;
            hud.satchel = Card("Satchel", HudColumn(hud), "Satchel is empty");
            hud.satchel.transform.parent.gameObject.SetActive(bag && bag.Total > 0);
        }
        static void LoadPalette()
        {
            palette.Clear();
            Mat("Meadow", "86B452"); Mat("Moss", "6E9E48"); Mat("Earth", "78513A"); Mat("Soil", "754530");
            Mat("Wood", "9B623B"); Mat("Dark timber", "4B3932"); Mat("Plaster", "F0D6A2"); Mat("Roof", "B95743"); Mat("Roof highlight", "D77A58");
            Mat("Roof trim", "7D4038"); Mat("Stone", "A7A294"); Mat("Rock", "6F837C"); Mat("Rock light", "919A8E");
            Mat("Leaves", "3F7C45"); Mat("Leaves light", "86B24E"); Mat("Pine", "356557"); Mat("Window", "FFD18A");
            Mat("Carrot", "F29843"); Mat("Lavender", "B9A3D6"); Mat("Flower", "F1C66D"); Mat("Cream", "FFF0CE");
            Mat("Coat", "3F9997"); Mat("Skin", "E8B78B"); Mat("Boots", "453934"); Mat("Hat", "DBAC64"); Mat("Dark", "293E43");
            Mat("Grass", "7BB04A"); Mat("Grass light", "9CC35A"); Mat("Grass dry", "B0B25C");
            Mat("Bush", "4F8A42"); Mat("Leaf drift", "D58A4E"); Mat("Canvas", "D9BF8A"); Mat("Water", "5BA7A2"); Mat("Accent", "D67C4D");
            palette["Water"].SetFloat("_Smoothness", .48f);
            CraftMaterials();
        }
        static void BuildInteractionPrompt(VillageHud hud)
        {
            if (!hud || hud.interaction) return;
            RectTransform pill = Panel("Interaction prompt", hud.transform, new Vector2(.5f, 0), new Vector2(.5f, 0), new Vector2(0, 124), new Vector2(300, 44));
            Skin(pill, "Panel", 3f);
            var layout = pill.gameObject.AddComponent<HorizontalLayoutGroup>(); layout.padding = new RectOffset(24, 24, 10, 12);
            layout.childControlWidth = layout.childControlHeight = true; layout.childForceExpandWidth = layout.childForceExpandHeight = false;
            pill.gameObject.AddComponent<ContentSizeFitter>().horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            var prompt = Label("Prompt", pill, "", Vector2.zero, new Vector2(264, 18), 14, FontStyle.Bold);
            // Never clipped: a line of Nunito is taller than its font size.
            prompt.alignment = TextAnchor.MiddleCenter; prompt.color = Ink; prompt.verticalOverflow = VerticalWrapMode.Overflow;
            prompt.gameObject.SetActive(false); pill.gameObject.SetActive(false); hud.interaction = prompt;
        }
        static void BuildPaths()
        {
            Transform p = Group("Stone lanes");
            for (int i=0; i<28; i++)
            {
                float z=-18+i*1.25f;
                float x=z>8 ? (z-8)*.68f : .3f*Mathf.Sin(i*.6f);
                for(int j=0;j<2;j++)
                {
                    var s=Box("Stepping stone", new Vector3(x+(j-.5f)*1.03f,.04f,z+j*.13f),new Vector3(.91f,.08f,1.05f),"Stone",p,false);
                    s.transform.rotation=Quaternion.Euler(0,Mathf.Sin(i*7+j)*9,0);
                }
            }
            for(int i=0;i<7;i++) Box("Cottage lane",new Vector3(-1.5f-i,.05f,1),new Vector3(.85f,.1f,1.15f),"Stone",p,false);
            for(int i=0;i<4;i++) Box("Garden lane",new Vector3(-1.5f-i,.05f,-6),new Vector3(.85f,.1f,1.1f),"Stone",p,false);
        }
        // A real, hollow cottage. The character walks in through the doorway and stays exactly where
        // they are; only the half of the shell facing the camera fades away behind them.
        static void BuildHouse()
        {
            Transform p=Group("Timber cottage");
            Transform shell=Node("Cottage shell",Vector3.zero,p);
            Box("Stone footing",new Vector3(-8,.25f,5),new Vector3(6.5f,.5f,5.3f),"Rock",p);
            NoShadow(Box("Wooden floor",new Vector3(-8,.53f,5),new Vector3(5.5f,.06f,4.3f),"Wood",p));
            Box("Back plaster wall",new Vector3(-8,2,7.275f),new Vector3(6,3,.25f),"Plaster",p);
            Box("Left plaster wall",new Vector3(-10.875f,2,5),new Vector3(.25f,3,4.3f),"Plaster",p);
            // Everything under the shell node dissolves while somebody is home.
            Box("Right plaster wall",new Vector3(-5.125f,2,5),new Vector3(.25f,3,4.3f),"Plaster",shell);
            Box("Front wall left",new Vector3(-9.825f,2,2.725f),new Vector3(2.35f,3,.25f),"Plaster",shell);
            Box("Front wall right",new Vector3(-6.175f,2,2.725f),new Vector3(2.35f,3,.25f),"Plaster",shell);
            Box("Door header",new Vector3(-8,3.05f,2.725f),new Vector3(1.3f,.9f,.25f),"Plaster",shell,false);
            MeshObject("Soft terracotta roof",roof,new Vector3(-8,3.45f,5),new Vector3(6.9f,4.4f,5.9f),"Roof",shell);
            BuildCottageRoofDetail(shell);
            Box("Roof ridge",new Vector3(-8,5.68f,5),new Vector3(.22f,.18f,6.1f),"Roof trim",shell,false);
            Box("Chimney",new Vector3(-9.5f,5.2f,6.3f),new Vector3(.85f,2,.9f),"Rock",shell);
            Box("Chimney cap",new Vector3(-9.5f,6.22f,6.3f),new Vector3(1.08f,.2f,1.1f),"Stone",shell);
            foreach(float x in new[] {-10.85f,-5.15f}) Box("Corner beam",new Vector3(x,2,2.47f),new Vector3(.25f,3,.25f),"Dark timber",shell,false);
            Box("Crossbeam",new Vector3(-8,3.38f,2.47f),new Vector3(6,.25f,.25f),"Dark timber",shell,false);
            foreach(float x in new[] {-10f,-6f})
            {
                Box("Window frame",new Vector3(x,2,2.5f),new Vector3(1.18f,1.22f,.18f),"Dark timber",shell,false);
                NoShadow(Box("Amber window",new Vector3(x,2,2.38f),new Vector3(.96f,1,.08f),"Window",shell,false));
                NoShadow(Box("Window mullion",new Vector3(x,2,2.30f),new Vector3(.07f,1.03f,.07f),"Wood",shell,false));
                Box("Flower box",new Vector3(x,1.3f,2.25f),new Vector3(1.4f,.25f,.48f),"Wood",shell,false);
                for(int j=0;j<4;j++) Flower(new Vector3(x-.45f+j*.3f,1.43f,2.15f),shell,j%2==0?"Lavender":"Flower");
            }
            BuildCottageDoor(p);
            BuildCottageRoom(p);
            // Two shallow steps up to the threshold, both inside the character controller's step height.
            Box("Front step",new Vector3(-8,.13f,2f),new Vector3(2,.26f,1),"Stone",p);
            Fence(new Vector3(-12,0,0),new Vector3(-12,0,9),p);
            Fence(new Vector3(-12,0,9),new Vector3(-4,0,9),p);
            var cutaway=p.gameObject.AddComponent<BuildingCutaway>();
            cutaway.shell=shell.GetComponentsInChildren<Renderer>();
            cutaway.room=new Bounds(new Vector3(-8,2f,4.9f),new Vector3(5.4f,3.2f,4.6f));
            cutaway.fadeTime=.32f;
        }
        // Rounded, overlapping tiles catch the warm light and give the cottage a crafted silhouette
        // without introducing an external art pack. These belong to the fadeable shell with the roof.
        static void BuildCottageRoofDetail(Transform shell)
        {
            const int rows=7,columns=4;
            for(int row=0;row<rows;row++)
            {
                float u=(row+.5f)/rows;
                float x=-8f+(u-.5f)*6.9f;
                float y=3.45f+Mathf.Sin(u*Mathf.PI)*2.2f+.06f;
                float slope=Mathf.Atan(Mathf.Cos(u*Mathf.PI)*Mathf.PI*2.2f/6.9f)*Mathf.Rad2Deg;
                for(int column=0;column<columns;column++)
                {
                    float z=5f+(column-(columns-1)*.5f)*1.47f+(row%2==0?.08f:-.08f);
                    var tile=Box("Rounded roof tile",new Vector3(x,y,z),new Vector3(1.03f,.095f,1.55f),
                        (row+column)%3==0?"Roof highlight":"Roof trim",shell,false);
                    tile.transform.localRotation=Quaternion.Euler(0,0,-slope);
                }
            }
            NoShadow(Sphere("Round attic window",new Vector3(-8,4.48f,2.03f),new Vector3(.58f,.58f,.12f),"Window",shell));
            NoShadow(Sphere("Attic window rim",new Vector3(-8,4.48f,2.1f),new Vector3(.73f,.73f,.10f),"Roof trim",shell));
        }
        // The leaf swings on its own hinge and blocks the opening while it is shut. It never moves the player.
        static void BuildCottageDoor(Transform p)
        {
            foreach(float x in new[] {-8.58f,-7.42f}) Box("Door jamb",new Vector3(x,1.55f,2.725f),new Vector3(.16f,2.1f,.28f),"Dark timber",p,false);
            Box("Door lintel",new Vector3(-8,2.68f,2.725f),new Vector3(1.62f,.16f,.34f),"Dark timber",p,false);
            Transform door=Node("Cottage door",new Vector3(-8.5f,.5f,2.72f),p);
            var reach=door.gameObject.AddComponent<SphereCollider>(); reach.isTrigger=true; reach.radius=1.5f; reach.center=new Vector3(.5f,.7f,-.2f);
            Transform leaf=Node("Door leaf",Vector3.zero,door);
            Box("Oak front door",new Vector3(.51f,1.05f,0),new Vector3(1.02f,2.1f,.12f),"Wood",leaf);
            Sphere("Brass doorknob",new Vector3(.88f,1f,-.1f),Vector3.one*.12f,"Flower",leaf);
            var hinged=door.gameObject.AddComponent<HingedDoor>();
            hinged.leaf=leaf; hinged.openAngle=-104f; hinged.openPrompt="door.open"; hinged.shutPrompt="door.close";
        }
        // Furniture sits on the floor of the real room. There is no second copy of the cottage anywhere.
        static void BuildCottageRoom(Transform p)
        {
            NoShadow(Box("Woven rug",new Vector3(-8.1f,.575f,4.8f),new Vector3(2.4f,.03f,2.1f),"Cream",p,false));
            Box("Hearth",new Vector3(-9.5f,.91f,6.83f),new Vector3(1.6f,.7f,.6f),"Stone",p);
            NoShadow(Box("Hearth opening",new Vector3(-9.5f,.8f,6.5f),new Vector3(.85f,.42f,.08f),"Earth",p,false));
            Box("Hearth mantle",new Vector3(-9.5f,1.34f,6.85f),new Vector3(1.85f,.16f,.8f),"Dark timber",p,false);
            Box("Chimney breast",new Vector3(-9.5f,2.45f,7f),new Vector3(1.2f,2.1f,.4f),"Plaster",p,false);
            // Table and bench sit off to one side: the line from the doorway to the hearth stays walkable.
            Box("Dining table",new Vector3(-6.6f,1.3f,5f),new Vector3(1.7f,.14f,1.1f),"Wood",p);
            foreach(float x in new[]{-7.25f,-5.95f}) foreach(float z in new[]{4.6f,5.4f}) Box("Table leg",new Vector3(x,.89f,z),new Vector3(.13f,.67f,.13f),"Dark timber",p);
            Box("Bench",new Vector3(-6.6f,1.02f,6.1f),new Vector3(1.9f,.16f,.42f),"Wood",p);
            foreach(float x in new[]{-7.25f,-5.95f}) NoShadow(Box("Bench leg",new Vector3(x,.75f,6.1f),new Vector3(.12f,.38f,.32f),"Dark timber",p,false));
            Box("Kitchen shelf",new Vector3(-10.45f,1.66f,4f),new Vector3(.55f,2.2f,1.4f),"Dark timber",p);
            for(int i=0;i<3;i++) NoShadow(Box("Shelf",new Vector3(-10.4f,.92f+i*.6f,4f),new Vector3(.46f,.1f,1.5f),"Wood",p,false));
            foreach(float z in new[]{4.1f,6f}) NoShadow(Box("Ceiling beam",new Vector3(-8,3.38f,z),new Vector3(5.6f,.18f,.22f),"Dark timber",p,false));
            NoShadow(Box("Lamp cord",new Vector3(-6.6f,3.24f,5f),new Vector3(.05f,.42f,.05f),"Dark timber",p,false));
            NoShadow(Cylinder("Amber lamp",new Vector3(-6.6f,2.94f,5f),new Vector3(.42f,.22f,.42f),"Window",p,false));
            var lamp=new GameObject("Warm cottage light",typeof(Light)); lamp.transform.SetParent(p,false); lamp.transform.localPosition=new Vector3(-6.9f,2.7f,5f);
            var light=lamp.GetComponent<Light>(); light.type=LightType.Point; light.color=ColorHex("FFD18A"); light.range=6.5f; light.intensity=1.9f; light.shadows=LightShadows.None;
        }
        // Six raised beds, each one a FarmPlot: sow it with E, let it ripen, pick it into the satchel.
        static void BuildGarden()
        {
            Transform p=Group("Kitchen garden");
            string[] crops={"Golden turnip","Garden cabbage","Purple beet"}, ids={"turnip","cabbage","beet"};
            var frames=new Mesh[3];
            for(int i=0;i<frames.Length;i++) frames[i]=SaveMesh("Raised bed "+(char)('A'+i),RaisedBedMesh(i*13+4));
            for(int row=0;row<2;row++) for(int col=0;col<3;col++)
            {
                float x=-10+col*2.35f,z=-3.5f-row*3.7f;
                var crop=(Crop)col;
                Mesh root=SaveMesh(crops[col]+" crop",CropRoot(crop));
                var stages=new Mesh[3];
                for(int stage=0;stage<3;stage++) stages[stage]=SaveMesh(crops[col]+" leaves "+(stage+1),CropLeaves(crop,stage));
                Transform bed=Node("Raised bed",new Vector3(x,0,z),p);
                MeshObject("Planked bed and soil",frames[(row*3+col)%frames.Length],Vector3.zero,Vector3.one,CraftMat,bed);
                var plants=new List<Transform>(); var vegetables=new List<Renderer>(); var foliage=new List<MeshFilter>();
                for(int a=0;a<2;a++) for(int b=0;b<4;b++)
                {
                    Transform plant=Node("Crop plant",new Vector3(-.48f+a*.94f,.3f,-.99f+b*.66f),bed);
                    plant.localRotation=Quaternion.Euler(0,(a*4+b)*47f+col*20f,0);
                    foliage.Add(MeshObject("Crop leaves",stages[2],Vector3.zero,Vector3.one,FoliageMat,plant).GetComponent<MeshFilter>());
                    // Root crops sit in their soil mound; the cabbage head nestles among its wrapper leaves.
                    var vegetable=NoShadow(MeshObject(crops[col],root,Vector3.zero,Vector3.one,CraftMat,plant));
                    plants.Add(plant); vegetables.Add(vegetable.GetComponent<Renderer>());
                    Sway(plant,6.5f,x*1.3f+z*2.1f+a*3.7f+b*1.9f,2.4f,.34f);
                }
                var reach=bed.gameObject.AddComponent<BoxCollider>();
                reach.isTrigger=true; reach.center=new Vector3(0,.8f,0); reach.size=new Vector3(2.2f,1.6f,3f);
                var plot=bed.gameObject.AddComponent<FarmPlot>();
                plot.cropId=ids[col]; plot.seedling=.5f;
                plot.plants=plants.ToArray(); plot.vegetables=vegetables.ToArray(); plot.harvest=plants.Count;
                plot.stages=stages; plot.foliage=foliage.ToArray();
                // Half the garden is standing ready to pick, half is bare and waiting to be sown.
                plot.Prime((row+col)%2==0);
            }
            Fence(new Vector3(-12,0,-10),new Vector3(-3,0,-10),p);
            Fence(new Vector3(-12,0,-10),new Vector3(-12,0,-1.5f),p);
            Cylinder("Rain barrel",new Vector3(-3.1f,.55f,-2.4f),new Vector3(.9f,.55f,.9f),"Wood",p,true);
            Cylinder("Barrel rim",new Vector3(-3.1f,1.05f,-2.4f),new Vector3(.94f,.06f,.94f),"Dark timber",p,false);
        }
        static void BuildForest()
        {
            Transform p=Group("Forest and meadow");
            var rng=new System.Random(31);
            for(int i=0;i<40;i++)
            {
                float x,z;
                if(i<15) {x=-20+i*2.9f;z=20+(float)rng.NextDouble()*2;}
                else if(i<28) {x=-20+(float)rng.NextDouble()*3;z=-19+(i-15)*2.9f;}
                else {x=17+(float)rng.NextDouble()*4;z=-18+(i-28)*3.1f;}
                Tree(new Vector3(x,0,z),.8f+(float)rng.NextDouble()*.45f,p,i%3==0);
            }
            foreach(var pos in new[]{new Vector3(7,0,4),new Vector3(12,0,9),new Vector3(-7,0,14),new Vector3(6,0,-11),new Vector3(-13,0,-15)}) Tree(pos,1.1f,p,false);
            for(int i=0;i<110;i++)
            {
                float x=(float)rng.NextDouble()*36-18,z=(float)rng.NextDouble()*36-18;
                if(Mathf.Abs(x)<2.5f || (x< -2 && x> -13 && z> -11 && z<10) || z>12) continue;
                Flower(new Vector3(x,0,z),p,i%3==0?"Lavender":"Flower");
            }
        }
        static void BuildCave()
        {
            Transform p=Group("Old forest mine");
            // Open arch with a walkable threshold and a solid dark back wall.
            Box("Mine interior",new Vector3(8,1.5f,19),new Vector3(3.8f,3,1),"Dark",p);
            for(int side=-1;side<=1;side+=2) for(int i=0;i<3;i++)
            {
                var rock=Box("Faceted cliff",new Vector3(8+side*(2.3f+i*1.05f),1.75f,17.2f+i*.65f),new Vector3(2.3f,3.6f+i*.5f,3.5f),i%2==0?"Rock":"Rock light",p);
                rock.transform.rotation=Quaternion.Euler(0,side*(i*8+8),side*8);
            }
            var arch=Box("Arch capstone",new Vector3(8,3.65f,17.35f),new Vector3(5.5f,1.4f,3.5f),"Rock",p); arch.transform.rotation=Quaternion.Euler(0,0,5);
            Box("Mine threshold",new Vector3(8,.07f,16.8f),new Vector3(3.6f,.14f,3.6f),"Soil",p,false);
            foreach(float x in new[]{6.5f,9.5f}) Box("Mine timber support",new Vector3(x,1.45f,16),new Vector3(.27f,2.9f,.35f),"Dark timber",p);
            Box("Mine timber lintel",new Vector3(8,2.95f,16),new Vector3(3.4f,.35f,.4f),"Wood",p);
            Sign(new Vector3(4.7f,0,13.5f),"OLD MINE",p);
            foreach(float x in new[]{6.15f,9.85f})
            {
                Box("Lantern bracket",new Vector3(x,1.8f,15.65f),new Vector3(.16f,.18f,.65f),"Dark timber",p,false);
                Box("Warm lantern",new Vector3(x,1.6f,15.35f),new Vector3(.3f,.45f,.3f),"Window",p,false);
                Box("Lantern lid",new Vector3(x,1.87f,15.35f),new Vector3(.4f,.09f,.4f),"Dark timber",p,false);
            }
        }
        static void BuildDetails()
        {
            Transform p=Group("Village details");
            Sign(new Vector3(2,0,-2),"WILLOWMERE",p);
            // Bench beside the green.
            Box("Bench seat",new Vector3(4,.6f,-3),new Vector3(2.4f,.18f,.8f),"Wood",p);
            Box("Bench back",new Vector3(4,1.14f,-2.7f),new Vector3(2.4f,.55f,.15f),"Wood",p);
            foreach(float x in new[]{3.15f,4.85f}) Box("Bench leg",new Vector3(x,.3f,-3),new Vector3(.2f,.6f,.65f),"Dark timber",p);
            for(int i=0;i<5;i++)
            {
                var r=Box("Meadow boulder",new Vector3(10+i*1.1f,.32f,-7+Mathf.Sin(i)*.6f),new Vector3(.85f,.7f,.8f),"Rock light",p);
                r.transform.rotation=Quaternion.Euler(10,i*31,15);
            }
            BuildVillageWell(new Vector3(3.45f,0,2.8f),p);
            BuildMarketStall(new Vector3(4.25f,0,7.2f),p);
            foreach(Vector3 at in new[]{new Vector3(-2.1f,0,-.6f),new Vector3(1.45f,0,4.5f),new Vector3(5.85f,0,1.0f)})
                BuildLantern(at,p);
            // Intentional flower clusters read far better from the elevated camera than a uniform sprinkle.
            foreach(Vector3 at in new[]{new Vector3(-3.3f,0,2.3f),new Vector3(-2.8f,0,2.8f),new Vector3(2.0f,0,2.7f),
                new Vector3(4.9f,0,4.3f),new Vector3(5.8f,0,5.5f),new Vector3(2.0f,0,7.9f),new Vector3(-1.2f,0,6.8f)})
            {
                Flower(at,p,"Flower");
                Flower(at+new Vector3(.22f,0,.16f),p,"Lavender");
            }
        }
        // The focal props are small, modular rounded forms. They give the village a recognisable centre
        // without blocking the lane or adding an imported art dependency.
        static void BuildVillageWell(Vector3 at,Transform p)
        {
            Transform well=Node("Village well",at,p);
            NoShadow(Cylinder("Well stone base",Vector3.up*.16f,new Vector3(1.7f,.18f,1.7f),"Stone",well,false));
            NoShadow(Cylinder("Well lower ring",Vector3.up*.39f,new Vector3(1.37f,.26f,1.37f),"Rock light",well,false));
            NoShadow(Cylinder("Well upper ring",Vector3.up*.64f,new Vector3(1.18f,.25f,1.18f),"Stone",well,false));
            NoShadow(Cylinder("Clear well water",Vector3.up*.72f,new Vector3(.85f,.025f,.85f),"Water",well,false));
            foreach(float x in new[]{-.58f,.58f}) Box("Well post",new Vector3(x,1.65f,0),new Vector3(.16f,2.1f,.16f),"Dark timber",well,false);
            Box("Well cross beam",new Vector3(0,2.45f,0),new Vector3(1.55f,.14f,.16f),"Dark timber",well,false);
            Cylinder("Well spindle",new Vector3(0,1.98f,0),new Vector3(.12f,.85f,.12f),"Wood",well,false).transform.localRotation=Quaternion.Euler(0,0,90);
            NoShadow(Box("Well rope",new Vector3(0,1.37f,0),new Vector3(.035f,1.15f,.035f),"Cream",well,false));
            NoShadow(Cylinder("Well bucket",new Vector3(0,.9f,0),new Vector3(.32f,.25f,.32f),"Wood",well,false));
            var canopy=Box("Well canvas canopy",new Vector3(0,2.68f,0),new Vector3(1.9f,.14f,1.7f),"Canvas",well,false);
            canopy.transform.localRotation=Quaternion.Euler(0,0,-8f);
        }
        static void BuildMarketStall(Vector3 at,Transform p)
        {
            Transform stall=Node("Village market stall",at,p);
            NoShadow(Box("Market rug",new Vector3(0,.035f,0),new Vector3(3.7f,.04f,2.2f),"Earth",stall,false));
            foreach(float x in new[]{-1.55f,1.55f}) foreach(float z in new[]{-.78f,.78f})
                NoShadow(Box("Market post",new Vector3(x,1.45f,z),new Vector3(.14f,2.9f,.14f),"Dark timber",stall,false));
            var roof=Box("Striped market canopy",new Vector3(0,2.82f,0),new Vector3(3.7f,.14f,2.3f),"Canvas",stall,false);
            roof.transform.localRotation=Quaternion.Euler(0,0,5f);
            NoShadow(Box("Canopy stripe",new Vector3(0,2.91f,-.78f),new Vector3(3.8f,.035f,.22f),"Accent",stall,false));
            NoShadow(Box("Market counter",new Vector3(0,.9f,-.55f),new Vector3(3.1f,.16f,.7f),"Wood",stall,false));
            foreach(float x in new[]{-1.18f,0f,1.18f})
            {
                NoShadow(Box("Market crate",new Vector3(x,.42f,-.04f),new Vector3(.86f,.72f,.74f),"Wood",stall,false));
                for(int i=0;i<3;i++) NoShadow(Sphere("Market produce",new Vector3(x-.2f+i*.2f,1.1f,-.55f),Vector3.one*.22f,i%2==0?"Carrot":"Leaves light",stall));
            }
            var orders = NoShadow(Box("Market order board",new Vector3(-1.18f,1.58f,-.48f),new Vector3(.76f,.52f,.055f),"Dark",stall,false));
            orders.AddComponent<MarketOrders>();
            NoShadow(Box("Market sign trim",new Vector3(-1.18f,1.88f,-.48f),new Vector3(.9f,.08f,.08f),"Wood",stall,false));
        }
        static void BuildLantern(Vector3 at,Transform p)
        {
            Transform lantern=Node("Village lantern",at,p);
            NoShadow(Box("Lantern post",new Vector3(0,1.1f,0),new Vector3(.12f,2.2f,.12f),"Dark timber",lantern,false));
            NoShadow(Box("Lantern arm",new Vector3(.27f,2.0f,0),new Vector3(.55f,.1f,.1f),"Dark timber",lantern,false));
            NoShadow(Box("Amber lantern",new Vector3(.53f,1.75f,0),new Vector3(.25f,.38f,.25f),"Window",lantern,false));
            var glow=new GameObject("Lantern glow",typeof(Light)); glow.transform.SetParent(lantern,false); glow.transform.localPosition=new Vector3(.53f,1.75f,0);
            var light=glow.GetComponent<Light>(); light.type=LightType.Point; light.color=ColorHex("FFD18A"); light.range=3.6f; light.intensity=.42f; light.shadows=LightShadows.None;
        }
        static VillagePlayer BuildPlayer()
        {
            var go=new GameObject("Player 1 • Wanderer"); go.transform.SetParent(parent); go.transform.position=new Vector3(0,.12f,-6);
            var cc=go.AddComponent<CharacterController>(); cc.height=1.8f; cc.radius=.3f; cc.center=new Vector3(0,.9f,0); cc.stepOffset=.3f; cc.slopeLimit=45; cc.skinWidth=.035f; cc.minMoveDistance=0;
            Transform m=new GameObject("Character model").transform; m.SetParent(go.transform,false);
            var player=go.AddComponent<VillagePlayer>(); go.AddComponent<PlayerInteractor>(); go.AddComponent<PlayerBag>(); go.AddComponent<PlayerWallet>(); player.model=m;
            // Model parts use local coordinates; the motor rotates only this visual child.
            BuildWandererModel(player, BuildWardrobeCatalog());
            return player;
        }
        // Upper arm, forearm and hand, hung from the shoulder, so the rig can bend an elbow and bring both hands
        // to a handle. The arms reach mid-thigh, like a person's.
        static void BuildArms(Transform m)
        {
            var stale = new List<GameObject>();
            foreach (Transform part in m) if (part.name == "Sleeve" || part.name == "Forearm" || part.name == "Hand") stale.Add(part.gameObject);
            foreach (GameObject part in stale) Object.DestroyImmediate(part);
            foreach (float side in new[]{-1f,1f})
            {
                Box("Sleeve",new Vector3(side*.34f,1.08f,0),new Vector3(.17f,.34f,.21f),"Coat",m,false);
                Box("Forearm",new Vector3(side*.34f,.74f,.01f),new Vector3(.14f,.32f,.16f),"Coat",m,false);
                Sphere("Hand",new Vector3(side*.34f,.55f,.02f),Vector3.one*.17f,"Skin",m);
            }
        }
        static void BuildHud(VillagePlayer player)
        {
            var go=new GameObject("Village HUD",typeof(Canvas),typeof(CanvasScaler)); go.transform.SetParent(parent);
            var canvas=go.GetComponent<Canvas>(); canvas.renderMode=RenderMode.ScreenSpaceOverlay;
            var scaler=go.GetComponent<CanvasScaler>(); scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize; scaler.referenceResolution=new Vector2(1280,720); scaler.matchWidthOrHeight=.5f;
            var hud=go.AddComponent<VillageHud>();
            hud.landmarks=new[]{Landmark("Cottage arrival",new Vector3(-8,0,1)),Landmark("Garden arrival",new Vector3(-6,0,-6)),Landmark("Mine arrival",new Vector3(8,0,15))};
            BuildHudLayout(hud,player);
        }
        // Parchment cards in the corners and the quick slots as sockets on a stitched leather strip along the
        // bottom edge. Prompts and the satchel card only appear while they have something to say.
        static void BuildHudLayout(VillageHud hud, VillagePlayer player)
        {
            if (!Ui("Panel")) BakeUiSprites();
            var stale = new List<GameObject>();
            foreach (Transform child in hud.transform) stale.Add(child.gameObject);
            foreach (GameObject child in stale) Object.DestroyImmediate(child);
            hud.places = hud.location = hud.interaction = hud.satchel = hud.tools = hud.coins = hud.order = null; hud.hotbar = null;
            hud.player = player.transform;
            hud.slotSprite = Ui("Socket"); hud.slotSelected = Ui("Socket gold");

            RectTransform place = Panel("Place", hud.transform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(8, -8), new Vector2(214, 72));
            Skin(place, "Panel", 2.4f);
            Label("Title", place, Lang.English("ui.village"), new Vector2(22, -17), new Vector2(172, 20), 15, FontStyle.Bold).color = Ink;
            hud.location = Label("Location", place, "Village green", new Vector2(22, -37), new Vector2(172, 16), 12, FontStyle.Normal);
            hud.location.color = InkMuted;
            hud.places = Card("Exploration", HudColumn(hud), "<b>EXPLORE</b>");
            BuildClockCard(hud);
            BuildSatchelPanel(hud, Bag(player));
            hud.coins = Card("Coin purse", HudColumn(hud), "");
            hud.order = Card("Market order", HudColumn(hud), "");

            // The slot in hand turns gold and stands a little proud; each carries its number key on a leather disc.
            const float slot = 48f, gap = 6f, pad = 14f;
            float width = PlayerToolbelt.QuickSlotCount * slot + (PlayerToolbelt.QuickSlotCount - 1) * gap + pad * 2f;
            RectTransform bar = Panel("Hotbar", hud.transform, new Vector2(.5f, 0), new Vector2(.5f, 0), new Vector2(0, 8), new Vector2(width, slot + pad * 2f));
            Skin(bar, "Leather", 1.6f);
            for (int i = 0; i < PlayerToolbelt.QuickSlotCount; i++)
                HudSlot("Hotbar slot " + (i + 1), bar, new Vector2(pad + slot * .5f + i * (slot + gap), -pad - slot * .5f), slot, .6f, i == 9 ? "0" : (i + 1).ToString());
            hud.hotbar = bar;
            // The tidy-rows switch sits just left of the hotbar, shown while the hoe is out.
            RectTransform rows = Panel("Rows button", hud.transform, new Vector2(.5f, 0), new Vector2(.5f, .5f), new Vector2(-width * .5f - 36f, 8 + slot * .5f + pad), new Vector2(52, 52));
            Image rowsFace = rows.GetComponent<Image>(); rowsFace.sprite = Ui("Round button on"); rowsFace.type = Image.Type.Simple; rowsFace.color = Color.white; rowsFace.raycastTarget = true;
            Picture("Icon", rows, new Vector2(.5f, .5f), new Vector2(0, 1), new Vector2(32, 32)).sprite = Ui("Rows");
            KeyBadge(rows, VillageKeys.Readable(VillageKeys.Default(Control.Rows)));
            hud.rowsButton = rows; hud.rowsOn = Ui("Round button on"); hud.rowsOff = Ui("Round button");
            hud.rowsKey = rows.Find("Key/Digit")?.GetComponent<Text>();
            rows.gameObject.SetActive(false);
            BuildPatternControls(hud, new Vector2(-width * .5f - 96f, 8 + slot * .5f + pad), 8 + slot + pad * 2f + 34f);
            hud.tools = Label("Tools", hud.transform, "", Vector2.zero, new Vector2(width, 18), 13, FontStyle.Normal);
            Anchor(hud.tools.rectTransform, new Vector2(.5f, 0), new Vector2(0, 8 + slot + pad * 2f + 8f));
            hud.tools.alignment = TextAnchor.MiddleCenter; Soften(hud.tools);
            BuildInteractionPrompt(hud);

            // Which key does what lives in How to play, behind the (i); the gear opens Settings.
            BuildCornerButtons(hud);
        }
        static Transform HudColumn(VillageHud hud)
        {
            Transform found = hud.transform.Find("Right column");
            if (found) return found;
            var go = new GameObject("Right column", typeof(RectTransform), typeof(VerticalLayoutGroup)); go.transform.SetParent(hud.transform, false);
            var rect = (RectTransform)go.transform; rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.one; rect.anchoredPosition = new Vector2(-16, -70); rect.sizeDelta = new Vector2(196, 420);
            var layout = go.GetComponent<VerticalLayoutGroup>(); layout.spacing = 8; layout.childAlignment = TextAnchor.UpperRight;
            layout.childControlWidth = layout.childControlHeight = true; layout.childForceExpandWidth = layout.childForceExpandHeight = false;
            return go.transform;
        }
        // A card that grows to fit its text, stacked in the right-hand column.
        static Text Card(string name, Transform column, string value)
        {
            RectTransform card = Panel(name, column, Vector2.one, Vector2.one, Vector2.zero, new Vector2(196, 40));
            Skin(card, "Panel", 2.4f);
            var layout = card.gameObject.AddComponent<VerticalLayoutGroup>(); layout.padding = new RectOffset(20, 20, 15, 17);
            layout.childControlWidth = layout.childControlHeight = true; layout.childForceExpandWidth = true; layout.childForceExpandHeight = false;
            var text = Label("Text", card, value, Vector2.zero, new Vector2(156, 18), 13, FontStyle.Normal);
            text.lineSpacing = 1.1f; text.color = Ink;
            return text;
        }
        // Pivoted on its centre, so the selected slot grows evenly.
        static void HudSlot(string name, Transform bar, Vector2 centre, float size, float iconScale, string key)
        {
            RectTransform slot = Panel(name, bar, new Vector2(0, 1), new Vector2(.5f, .5f), centre, new Vector2(size, size));
            Skin(slot, "Socket", 2.2f);
            BuildInventoryIcon(slot, iconScale);
            Text count = SlotCorner("Count", slot, "", 12, TextAnchor.LowerRight); count.color = Ink; Halo(count);
            KeyBadge(slot, key);
        }
        // A pale outline, so a stack count reads over the icon beneath it.
        static void Halo(Text text)
        {
            var outline = text.gameObject.AddComponent<Outline>(); outline.effectColor = new Color(1f, .97f, .88f, .9f); outline.effectDistance = new Vector2(1f, -1f);
        }
        static Text SlotCorner(string name, Transform slot, string value, int fontSize, TextAnchor alignment)
        {
            var text = Label(name, slot, value, Vector2.zero, Vector2.zero, fontSize, FontStyle.Bold);
            var rect = text.rectTransform; rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.offsetMin = new Vector2(4, 2); rect.offsetMax = new Vector2(-4, -2);
            text.alignment = alignment;
            return text;
        }
        static void Anchor(RectTransform rect, Vector2 anchor, Vector2 position)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = anchor; rect.anchoredPosition = position;
        }
        // Text floating over the meadow gets a soft drop shadow so it reads on grass and paths alike.
        static void Soften(Text text)
        {
            var shadow = text.gameObject.AddComponent<Shadow>(); shadow.effectColor = new Color(.05f, .1f, .09f, .75f); shadow.effectDistance = new Vector2(1, -1);
        }
        static void BuildInventory(VillageHud hud, VillagePlayer player)
        {
            if (!hud || !player) return;
            foreach (Transform stale in hud.transform)
                if (stale.name == "Inventory panel") Object.DestroyImmediate(stale.gameObject);
            if (!Object.FindAnyObjectByType<EventSystem>())
            {
                var events = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
                events.transform.SetParent(parent);
            }
            var window = hud.GetComponent<InventoryWindow>();
            if (!window) window = hud.gameObject.AddComponent<InventoryWindow>();
            if (!Ui("Panel")) BakeUiSprites();
            // Every cell a bag could open is drawn; the ones the worn bag does not open show a padlock.
            const float cell = 62f, cellGap = 8f, quick = 50f, left = 36f;
            const int columns = 8;
            float gridWidth = columns * cell + (columns - 1) * cellGap, quickGap = (gridWidth - PlayerToolbelt.QuickSlotCount * quick) / (PlayerToolbelt.QuickSlotCount - 1);
            RectTransform panel = Panel("Inventory panel", hud.transform, new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(0, 24), new Vector2(gridWidth + left * 2f, 432));
            Skin(panel, "Panel", 1.5f).raycastTarget = true;
            Ribbon(panel, "SATCHEL", out Text title);
            var close = Label("Close hint", panel, Lang.English("ui.bag_close"), new Vector2(left, -40), new Vector2(200, 18), 12, FontStyle.Normal);
            close.color = InkMuted;
            var summary = Label("Summary", panel, "", new Vector2(left + gridWidth - 260, -40), new Vector2(260, 18), 12, FontStyle.Normal);
            summary.alignment = TextAnchor.UpperRight; summary.color = InkMuted;
            Label("Backpack", panel, Lang.English("ui.backpack"), new Vector2(left, -64), new Vector2(300, 16), 12, FontStyle.Bold).color = Ink;
            var backpack = new Button[PlayerToolbelt.MaxBackpack];
            var backpackLabels = new Text[PlayerToolbelt.MaxBackpack];
            for (int i = 0; i < backpack.Length; i++)
            {
                backpack[i] = InventorySlot("Backpack slot " + (i + 1), panel, new Vector2(left + i % columns * (cell + cellGap), -86 - i / columns * (cell + cellGap)), cell, .7f, null, out backpackLabels[i]);
                Image padlock = Picture("Locked", backpack[i].transform, new Vector2(.5f, .5f), Vector2.zero, new Vector2(26, 26));
                padlock.sprite = Ui("Padlock"); padlock.color = new Color(1f, 1f, 1f, .7f); padlock.gameObject.SetActive(false);
            }
            Label("Equipment", panel, Lang.English("ui.in_hand"), new Vector2(left, -306), new Vector2(400, 16), 12, FontStyle.Bold).color = Ink;
            var equipment = new Button[PlayerToolbelt.QuickSlotCount];
            var equipmentLabels = new Text[PlayerToolbelt.QuickSlotCount];
            for (int i = 0; i < equipment.Length; i++)
                equipment[i] = InventorySlot("Quick slot " + (i + 1), panel, new Vector2(left + i * (quick + quickGap), -326), quick, .56f, i == 9 ? "0" : (i + 1).ToString(), out equipmentLabels[i]);
            var detail = Label("Detail", panel, "", new Vector2(left, -392), new Vector2(gridWidth, 22), 13, FontStyle.Normal);
            detail.color = Ink;
            window.panel = panel; window.player = player; window.bag = Bag(player); window.toolbelt = player.GetComponent<PlayerToolbelt>();
            window.summary = summary; window.detail = detail; window.equipmentSlots = equipment; window.backpackSlots = backpack;
            window.equipmentLabels = equipmentLabels; window.backpackLabels = backpackLabels;
            window.bagTitle = title;
            window.slotSprite = Ui("Socket"); window.slotSelected = Ui("Socket gold"); window.slotTarget = Ui("Socket target"); window.slotLocked = Ui("Socket locked");
            // Furniture is its own placed-world layer, independent from hammer blocks. It can therefore live at a
            // player's remote settlement as well as inside the starting village.
            var furnishings = parent.GetComponent<FurnitureWorld>();
            if (!furnishings) furnishings = parent.gameObject.AddComponent<FurnitureWorld>();
            FurniturePlacement.Ensure(player);
            // Rebind the craft page every time the inventory is rebuilt. Without this, an older scene can keep
            // the backpack grid but lose the paged furniture catalogue and its previous/next controls.
            BuildCraftTab(hud, player);
            panel.gameObject.SetActive(false);
            window.Refresh();
        }
        static Button InventorySlot(string name, Transform parent, Vector2 position, float size, float iconScale, string key, out Text label)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            var rect = (RectTransform)go.transform; rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1); rect.anchoredPosition = position; rect.sizeDelta = new Vector2(size, size);
            var image = go.GetComponent<Image>(); image.color = VillageHud.SlotColor; image.raycastTarget = true;
            image.sprite = RoundSprite; image.type = Image.Type.Sliced; image.pixelsPerUnitMultiplier = 1.6f;
            Skin(go.transform, "Socket", 2.2f);
            var button = go.GetComponent<Button>(); button.targetGraphic = image; button.transition = Selectable.Transition.None;
            BuildInventoryIcon(go.transform, iconScale);
            // The first Text under a slot is the one InventoryWindow writes the stack size into.
            label = SlotCorner("Item", go.transform, "", 12, TextAnchor.LowerRight);
            label.color = Ink; Halo(label);
            if (key != null) KeyBadge(go.transform, key);
            return button;
        }
        static void BuildInventoryIcon(Transform parent, float scale)
        {
            if (!AssetDatabase.LoadAssetAtPath<Sprite>(IconFolder + "/" + IconNames[IconNames.Length - 1] + ".png")) BakeIcons();
            var root = new GameObject("Icon", typeof(RectTransform)); root.transform.SetParent(parent, false);
            var rect = (RectTransform)root.transform; rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(.5f, .5f); rect.anchoredPosition = Vector2.zero; rect.sizeDelta = new Vector2(66, 66);
            rect.localScale = new Vector3(scale, scale, 1f);
            // One picture, set from ItemIcons at run time, and a badge in the corner for what a seed pouch grows.
            var picture = IconVariant("Picture", root.transform).gameObject.AddComponent<Image>();
            picture.preserveAspect = true; picture.raycastTarget = false;
            var badge = new GameObject("Badge", typeof(RectTransform), typeof(Image)); badge.transform.SetParent(root.transform, false);
            var corner = (RectTransform)badge.transform; corner.anchorMin = corner.anchorMax = corner.pivot = Vector2.zero;
            corner.anchoredPosition = new Vector2(-4, -4); corner.sizeDelta = new Vector2(32, 32);
            var badgeImage = badge.GetComponent<Image>(); badgeImage.preserveAspect = true; badgeImage.raycastTarget = false;
            badge.SetActive(false);
            root.SetActive(false);
        }
        static Transform IconVariant(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform)); go.transform.SetParent(parent, false);
            var rect = (RectTransform)go.transform; rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.offsetMin = rect.offsetMax = Vector2.zero;
            return go.transform;
        }
        static Sprite RoundSprite => AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Background.psd");
        static RectTransform Panel(string name,Transform p,Vector2 anchor,Vector2 pivot,Vector2 pos,Vector2 size)
        {
            var go=new GameObject(name,typeof(RectTransform),typeof(Image)); go.transform.SetParent(p,false);
            var rect=(RectTransform)go.transform; rect.anchorMin=rect.anchorMax=anchor; rect.pivot=pivot; rect.anchoredPosition=pos; rect.sizeDelta=size;
            var image=go.GetComponent<Image>(); image.sprite=RoundSprite; image.type=Image.Type.Sliced; image.pixelsPerUnitMultiplier=.8f;
            image.color=new Color(.10f,.18f,.17f,.84f); image.raycastTarget=false; return rect;
        }
        static Text Label(string name,Transform p,string value,Vector2 pos,Vector2 size,int fontSize,FontStyle style)
        {
            var go=new GameObject(name,typeof(RectTransform),typeof(Text)); go.transform.SetParent(p,false);
            var rect=(RectTransform)go.transform; rect.anchorMin=rect.anchorMax=rect.pivot=new Vector2(0,1); rect.anchoredPosition=pos; rect.sizeDelta=size;
            // Nunito comes as separate weights, so bold is its own file rather than a synthesised style.
            Font nunito=UiFont(style==FontStyle.Bold);
            var text=go.GetComponent<Text>(); text.font=nunito ? nunito : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); text.text=value; text.fontSize=fontSize;
            text.fontStyle=nunito ? FontStyle.Normal : style; text.color=ColorHex("FFF0CE"); text.raycastTarget=false; text.verticalOverflow=VerticalWrapMode.Overflow; return text;
        }
        static Transform Landmark(string name,Vector3 pos) {var go=new GameObject(name);go.transform.SetParent(parent);go.transform.position=pos;return go.transform;}
        static void Tree(Vector3 pos,float scale,Transform p,bool broad)
        {
            Cylinder("Tree trunk",pos+Vector3.up*scale,new Vector3(.45f,scale,.45f),"Wood",p,true);
            // The whole crown hangs off one node, so the breeze bends it from the foot of the trunk.
            Transform crown=Node("Tree crown",pos,p);
            // Every tree uses a single, smooth multi-lobed canopy rather than stacked primitive balls.
            // The two palettes make the forest read as varied foliage from the elevated game camera.
            int pick=Mathf.Abs(Mathf.RoundToInt(pos.x*3f+pos.z*7f));
            string leaves=broad ? (pick%2==0?"Leaves":"Leaves light") : (pick%2==0?"Pine":"Leaves");
            MeshObject(broad?"Broadleaf canopy":"Evergreen canopy",canopy[pick%canopy.Length],
                new Vector3(0,-.12f*scale,0),Vector3.one*(broad?scale:scale*1.08f),leaves,crown);
            Sway(crown,2.6f,pos.x*.37f+pos.z*.61f,1.15f,.5f);
        }
        static void Flower(Vector3 pos,Transform p,string color)
        {
            Transform stalk=Node("Wildflower",pos,p);
            NoShadow(Box("Flower stem",Vector3.up*.17f,new Vector3(.045f,.34f,.045f),"Leaves",stalk,false));
            NoShadow(Sphere("Wildflower bloom",Vector3.up*.36f,new Vector3(.19f,.15f,.19f),color,stalk));
            Sway(stalk,12.5f,pos.x*1.7f+pos.z*2.3f,2.9f,.45f);
        }
        static void Sign(Vector3 pos,string title,Transform p)
        {
            Box("Signpost",pos+Vector3.up*.7f,new Vector3(.18f,1.4f,.18f),"Dark timber",p);
            Box(title+" sign",pos+Vector3.up*1.5f,new Vector3(1.9f,.65f,.2f),"Wood",p,false);
            var go=new GameObject(title);go.transform.SetParent(p);go.transform.position=pos+new Vector3(0,1.5f,-.115f);go.transform.rotation=Quaternion.identity;
            var text=go.AddComponent<TextMesh>(); text.text=title;text.fontSize=48;text.characterSize=.052f;text.anchor=TextAnchor.MiddleCenter;text.color=ColorHex("FFF0CE");
            // Face the sign toward the village approach and the elevated camera.
        }
        static void Fence(Vector3 a,Vector3 b,Transform p)
        {
            int count=Mathf.CeilToInt(Vector3.Distance(a,b)/1.8f); Vector3 step=(b-a)/count;
            for(int i=0;i<=count;i++) Box("Fence post",a+step*i+Vector3.up*.57f,new Vector3(.18f,1.14f,.18f),"Wood",p);
            for(int i=0;i<count;i++) foreach(float y in new[]{.4f,.85f})
            {
                var rail=Box("Fence rail",a+step*(i+.5f)+Vector3.up*y,new Vector3(.13f,.14f,step.magnitude),"Wood",p);
                rail.transform.rotation=Quaternion.LookRotation(step);
            }
        }
        static Transform Group(string name) {var go=new GameObject(name);go.transform.SetParent(parent);return go.transform;}
        // Shared rounded geometry removes the hard primitive-cube look while the BoxCollider preserves
        // the exact old gameplay footprint for paths, walls, furniture and trees.
        static GameObject Box(string n,Vector3 pos,Vector3 size,string mat,Transform p,bool solid=true)
        {
            var go=MeshObject(n,SoftBox(),pos,size,mat,p);
            if(solid) go.AddComponent<BoxCollider>();
            return go;
        }
        static GameObject Sphere(string n,Vector3 pos,Vector3 size,string mat,Transform p) => Primitive(n,PrimitiveType.Sphere,pos,size,mat,p,false);
        static GameObject Cylinder(string n,Vector3 pos,Vector3 size,string mat,Transform p,bool solid) => Primitive(n,PrimitiveType.Cylinder,pos,size,mat,p,solid);
        static GameObject Primitive(string n,PrimitiveType type,Vector3 pos,Vector3 size,string mat,Transform p,bool solid)
        {
            var go=GameObject.CreatePrimitive(type);go.name=n;go.transform.SetParent(p,false);go.transform.localPosition=pos;go.transform.localScale=size;go.GetComponent<Renderer>().sharedMaterial=palette[mat];
            if(!solid) Object.DestroyImmediate(go.GetComponent<Collider>());return go;
        }
        static GameObject MeshObject(string n,Mesh mesh,Vector3 pos,Vector3 scale,string mat,Transform p)
        {
            var go=new GameObject(n,typeof(MeshFilter),typeof(MeshRenderer));go.transform.SetParent(p,false);go.transform.localPosition=pos;go.transform.localScale=scale;go.GetComponent<MeshFilter>().sharedMesh=mesh;go.GetComponent<MeshRenderer>().sharedMaterial=palette[mat];
            return go;
        }
        static void BuildGroundCover()
        {
            var rng=new System.Random(4021);
            Transform p=Group("Ground cover");
            // Soft, sparse colour patches keep the meadow from reading as a flat plane without making
            // a noisy tiled mosaic under the storybook props.
            foreach(string shade in new[]{"Moss","Grass light","Earth"})
            {
                var v=new List<Vector3>();var t=new List<int>();
                if(shade=="Earth")
                    // Bare earth only shows where feet wear it, so the verge follows the stepping stones.
                    for(int i=0;i<16;i++)
                    {
                        float z=Range(rng,-18.5f,16.5f);
                        float x=(z>8f?(z-8f)*.68f:0f)+(rng.NextDouble()>.5?1f:-1f)*Range(rng,.8f,2.5f);
                        if(!MeadowClear(x,z,0f,0f)) continue;
                        Shard(v,t,new Vector3(x,.012f,z),Range(rng,.13f,.31f),rng);
                    }
                else
                    for(int i=0;i<55;i++)
                    {
                        Vector3 at=new Vector3(Range(rng,-21.4f,21.4f),.012f,Range(rng,-21.4f,21.4f));
                        if(!MeadowClear(at.x,at.z,0f,0f)) continue;
                        Shard(v,t,at,Range(rng,.22f,.58f),rng);
                    }
                NoShadow(MeshObject("Ground shading",SaveMesh("Ground shading "+shade,MeshFrom(v,t)),Vector3.zero,Vector3.one,shade,p));
            }
            // A short carpet of blades. One mesh per shade covers the whole map in three draw calls.
            string[] carpet={"Grass","Grass light","Moss"};
            var blades=new List<Vector3>[3];var bladeTris=new List<int>[3];
            for(int i=0;i<3;i++) {blades[i]=new List<Vector3>();bladeTris[i]=new List<int>();}
            for(int i=0;i<4200;i++)
            {
                Vector3 at=new Vector3(Range(rng,-21.4f,21.4f),0,Range(rng,-21.4f,21.4f));
                if(!MeadowClear(at.x,at.z,0f,.8f)) continue;
                int shade=rng.Next(3);
                GroundBlades(blades[shade],bladeTris[shade],at,Range(rng,0,360f),.14f+Range(rng,0,.18f),rng);
            }
            for(int i=0;i<3;i++)
                NoShadow(MeshObject("Ground grass",SaveMesh("Ground grass "+carpet[i],MeshFrom(blades[i],bladeTris[i])),Vector3.zero,Vector3.one,carpet[i],p));
            // Pebbles and loose stones give the meadow grit and a sense of scale.
            foreach(string shade in new[]{"Rock light","Rock","Stone"})
            {
                var v=new List<Vector3>();var t=new List<int>();
                for(int i=0;i<420;i++)
                {
                    Vector3 at=new Vector3(Range(rng,-21.4f,21.4f),0,Range(rng,-21.4f,21.4f));
                    if(!MeadowClear(at.x,at.z,0f,.55f)) continue;
                    // Stones gather along the lanes and out toward the mine workings.
                    float near=Mathf.Clamp01(1f-Mathf.Abs(LaneOffset(at.x,at.z))*.12f)+Mathf.Clamp01((at.z-8f)*.06f);
                    if(rng.NextDouble()>.22f+near*.34f) continue;
                    float size=.06f+Range(rng,0,.11f)+(rng.NextDouble()>.9?Range(rng,.1f,.28f):0f);
                    Pebble(v,t,at,new Vector3(size,size*Range(rng,.5f,.85f),size*Range(rng,.75f,1.3f)),Range(rng,0,6.3f),rng);
                }
                NoShadow(MeshObject("Pebbles",SaveMesh("Pebbles "+shade,MeshFrom(v,t)),Vector3.zero,Vector3.one,shade,p));
            }
        }
        static void BuildUndergrowth()
        {
            var rng=new System.Random(907);
            Transform patches=Group("Meadow grass");
            string[] shades={"Grass","Grass light","Grass","Grass light","Grass dry"};
            for(int gx=0;gx<13;gx++) for(int gz=0;gz<13;gz++)
            {
                Vector3 pos=new Vector3(gx*3.4f-20.4f+Range(rng,-1f,1f),0,gz*3.4f-20.4f+Range(rng,-1f,1f));
                if(!MeadowClear(pos.x,pos.z,.9f) || rng.NextDouble()>.68) continue;
                var patch=MeshObject("Grass patch",grass[rng.Next(grass.Length)],pos,Vector3.one*(.85f+Range(rng,0,.4f)),shades[rng.Next(shades.Length)],patches);
                patch.transform.localRotation=Quaternion.Euler(0,Range(rng,0,360f),0);
                NoShadow(patch);
                Sway(patch.transform,11f+Range(rng,0,6f),Range(rng,0,20f),2.2f+Range(rng,0,1.5f),.34f);
            }
            Transform bushes=Group("Leafy bushes");
            for(int i=0;i<150;i++)
            {
                Vector3 pos=new Vector3(Range(rng,-20f,20f),0,Range(rng,-20f,20f));
                // The village green stays open; bushes gather toward the treeline.
                if(!MeadowClear(pos.x,pos.z,.6f) || new Vector2(pos.x,pos.z).magnitude<9f || rng.NextDouble()>.28) continue;
                var bush=MeshObject("Leafy bush",shrub[rng.Next(shrub.Length)],pos,Vector3.one*(.8f+Range(rng,0,.6f)),i%3==0?"Leaves light":"Bush",bushes);
                bush.transform.localRotation=Quaternion.Euler(0,Range(rng,0,360f),0);
                Sway(bush.transform,5.5f+Range(rng,0,3.5f),Range(rng,0,20f),1.5f+Range(rng,0,1f),.3f);
            }
            Transform litter=Group("Fallen leaves");
            foreach(string shade in new[]{"Leaf drift","Leaves light","Grass dry"})
            {
                var v=new List<Vector3>();var t=new List<int>();
                for(int i=0;i<90;i++)
                {
                    Vector3 pos=new Vector3(Range(rng,-21f,21f),.035f,Range(rng,-21f,21f));
                    if(!MeadowClear(pos.x,pos.z)) continue;
                    // Litter gathers where the forest sheds it, thinning out toward the open green.
                    if(rng.NextDouble()>.08f+Mathf.InverseLerp(6f,19f,Mathf.Max(Mathf.Abs(pos.x),Mathf.Abs(pos.z)))*.82f) continue;
                    LeafCard(v,t,pos,.17f+Range(rng,0,.13f),Range(rng,0,360f));
                }
                // Fallen leaves never move, so every leaf of one colour becomes a single map-wide mesh.
                NoShadow(MeshObject("Fallen leaves",SaveMesh("Fallen leaves "+shade,MeshFrom(v,t)),Vector3.zero,Vector3.one,shade,litter));
            }
        }
        static void BuildWeather(VillagePlayer player)
        {
            var go=new GameObject("Meadow breeze");
            go.transform.SetParent(Group("Weather"),false);
            go.AddComponent<VillageWind>();
            var drift=go.AddComponent<VillageLeafDrift>();
            drift.follow=player.transform; drift.leafMesh=leaf;
            drift.leafMaterials=new[]{palette["Leaf drift"],palette["Leaves light"],palette["Grass dry"],palette["Leaves"]};
        }
        // Centre x, centre z, half width, half depth. Undergrowth keeps out of the built village and its lanes.
        static readonly Vector4[] keepOut =
        {
            new Vector4(-8f,5f,3.8f,3.4f),       // cottage, footing and chimney
            new Vector4(-7.65f,-5.4f,3.6f,3.4f), // raised soil beds
            new Vector4(-3.1f,-2.4f,1f,1f),      // rain barrel
            new Vector4(8f,18f,7.2f,4.4f),       // mine cliffs and threshold
            new Vector4(4f,-2.9f,1.7f,1.1f),     // bench
            new Vector4(12.2f,-7f,3.7f,1.4f),    // meadow boulders
            new Vector4(-4.5f,1f,3.6f,.9f),      // cottage lane
            new Vector4(-3f,-6f,2.3f,.9f),       // garden lane
            new Vector4(2f,-2f,1.3f,1f),         // village signpost
            new Vector4(3.45f,2.8f,1.2f,1.2f),   // village well
            new Vector4(4.25f,7.2f,2.2f,1.5f),   // market stall
            new Vector4(4.7f,13.5f,1.3f,1f),     // mine signpost
            new Vector4(0f,-6f,1.2f,1.2f),       // where the wanderer starts
            new Vector4(12.1f,.3f,3.6f,3f),      // the pond and its dock
        };
        static bool MeadowClear(float x,float z,float margin=0f,float lane=1.05f)
        {
            if(Mathf.Abs(x)>21.6f || Mathf.Abs(z)>21.6f) return false;
            foreach(Vector4 zone in keepOut) if(Mathf.Abs(x-zone.x)<zone.z+margin && Mathf.Abs(z-zone.y)<zone.w+margin) return false;
            // Leave the stepping stones bare, but let ground detail crowd right up to their edges.
            return !(lane>0f && z>-19f && z<17f && Mathf.Abs(LaneOffset(x,z))<lane);
        }
        static float LaneOffset(float x,float z) => x-(z>8f ? (z-8f)*.68f : 0f);
        static float Range(System.Random rng,float from,float to) => from+(float)rng.NextDouble()*(to-from);
        static Transform Node(string name,Vector3 pos,Transform p) {var go=new GameObject(name);go.transform.SetParent(p,false);go.transform.localPosition=pos;return go.transform;}
        static void Sway(Transform t,float bend,float phase,float flutter,float wag)
        {
            var sway=t.gameObject.AddComponent<VillageSway>();
            sway.bend=bend;sway.phase=phase;sway.flutter=flutter;sway.wag=wag;
        }
        // Hundreds of blades casting soft shadows only muddies the meadow, so the small stuff receives but never casts.
        static GameObject NoShadow(GameObject go)
        {
            var renderer=go.GetComponent<Renderer>();
            if(renderer) {renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=true;}
            return go;
        }
        static Color ColorHex(string hex) {ColorUtility.TryParseHtmlString("#"+hex,out var color);return color;}
        // Golden hour: a low warm sun from the western woods, cool sky fill in the shadows, and a warm haze
        // that swallows the far edge of the world. The camera is a high perspective view over a miniature.
        static void ConfigureVillageLighting()
        {
            Camera camera=Camera.main;
            if(camera)
            {
                camera.clearFlags=CameraClearFlags.SolidColor;
                camera.backgroundColor=ColorHex("D9D0AE");
                camera.allowMSAA=true; camera.allowHDR=true;
                camera.orthographic=false; camera.fieldOfView=DioramaFov; camera.nearClipPlane=2f; camera.farClipPlane=190f;
                var cameraData=camera.GetComponent<UniversalAdditionalCameraData>() ?? camera.gameObject.AddComponent<UniversalAdditionalCameraData>();
                cameraData.renderPostProcessing=true; cameraData.antialiasing=AntialiasingMode.SubpixelMorphologicalAntiAliasing;
                var follow=camera.GetComponent<VillageCamera>();
                if(follow) {follow.offset=DioramaOffset; follow.Snap();}
            }
            var sun=GameObject.Find("Directional Light")?.GetComponent<Light>();
            if(sun)
            {
                sun.transform.rotation=GoldenSun;
                sun.color=ColorHex("FFE0B2");
                sun.intensity=2.0f;
                sun.shadows=LightShadows.Soft;
                sun.shadowStrength=.88f;
            }
            RenderSettings.ambientMode=AmbientMode.Trilight;
            RenderSettings.ambientSkyColor=ColorHex("A9C0DE");
            RenderSettings.ambientEquatorColor=ColorHex("CDB892");
            RenderSettings.ambientGroundColor=ColorHex("6F6246");
            RenderSettings.fog=true; RenderSettings.fogMode=FogMode.Linear;
            RenderSettings.fogColor=ColorHex("D9D0AE"); RenderSettings.fogStartDistance=58f; RenderSettings.fogEndDistance=160f;
            ConfigureStorybookPostProcessing();
        }
        static void ConfigureStorybookPostProcessing()
        {
            const string profilePath=Root+"/Materials/Storybook daylight.asset";
            var profile=AssetDatabase.LoadAssetAtPath<VolumeProfile>(profilePath);
            if(!profile) {profile=ScriptableObject.CreateInstance<VolumeProfile>();AssetDatabase.CreateAsset(profile,profilePath);}
            var node=GameObject.Find("Storybook post processing") ?? new GameObject("Storybook post processing");
            var volume=node.GetComponent<Volume>() ?? node.AddComponent<Volume>();
            volume.isGlobal=true;volume.priority=10f;volume.sharedProfile=profile;
            if(!profile.TryGet(out Tonemapping tone)) tone=profile.Add<Tonemapping>(true);
            tone.mode.Override(TonemappingMode.ACES);
            if(!profile.TryGet(out ColorAdjustments grade)) grade=profile.Add<ColorAdjustments>(true);
            // Warmth comes from the sun, the white balance and a split tone. The overall colour filter stays neutral.
            grade.postExposure.Override(.2f);grade.contrast.Override(9f);grade.saturation.Override(20f);grade.colorFilter.Override(Color.white);
            if(!profile.TryGet(out WhiteBalance balance)) balance=profile.Add<WhiteBalance>(true);
            balance.temperature.Override(3f);balance.tint.Override(2f);
            if(!profile.TryGet(out SplitToning split)) split=profile.Add<SplitToning>(true);
            split.shadows.Override(ColorHex("5C7894"));split.highlights.Override(ColorHex("FFCB8A"));split.balance.Override(0f);
            if(!profile.TryGet(out Bloom bloom)) bloom=profile.Add<Bloom>(true);
            bloom.threshold.Override(1f);bloom.intensity.Override(.5f);bloom.scatter.Override(.72f);bloom.tint.Override(ColorHex("FFD39C"));bloom.highQualityFiltering.Override(true);
            if(!profile.TryGet(out Vignette vignette)) vignette=profile.Add<Vignette>(true);
            vignette.color.Override(ColorHex("3B2615"));vignette.intensity.Override(.26f);vignette.smoothness.Override(.48f);vignette.rounded.Override(true);
            // A gentle tilt-shift: the wanderer's ground is sharp, the near and far edges of the frame soften.
            if(!profile.TryGet(out DepthOfField focus)) focus=profile.Add<DepthOfField>(true);
            focus.mode.Override(DepthOfFieldMode.Bokeh);focus.focusDistance.Override(DioramaOffset.magnitude);
            focus.focalLength.Override(220f);focus.aperture.Override(4.2f);focus.bladeCount.Override(6);
            foreach(var component in profile.components)
                if(!AssetDatabase.Contains(component)) AssetDatabase.AddObjectToAsset(component,profile);
            EditorUtility.SetDirty(profile);
        }
        static void Mat(string name,string hex)
        {
            string path=Root+"/Materials/"+name+".mat";
            var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(!mat) {mat=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(mat,path);}
            mat.SetTexture("_BaseMap",null);
            mat.color=ColorHex(hex);
            float smoothness=name=="Water"?.68f:name=="Window"?.42f:name=="Plaster"||name=="Canvas"?.24f:
                name=="Wood"||name=="Dark timber"?.20f:name=="Roof"||name=="Roof trim"?.16f:.11f;
            mat.SetFloat("_Smoothness",smoothness);mat.SetFloat("_Metallic",0f);EditorUtility.SetDirty(mat);palette[name]=mat;
        }
        static Mesh SaveMesh(string name,Mesh mesh)
        {
            mesh.name=name;
            string path=Root+"/Meshes/"+name+".asset"; var saved=AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if(saved) {Refill(saved,mesh);Object.DestroyImmediate(mesh);EditorUtility.SetDirty(saved);return saved;}
            mesh.name=name;AssetDatabase.CreateAsset(mesh,path);return mesh;
        }
        // Rewrites an existing mesh asset through the Mesh API. It keeps the GUID, so scene references survive, and
        // unlike CopySerialized it marks the mesh changed, so an editor that already drew the old version redraws it.
        static void Refill(Mesh to,Mesh from)
        {
            to.Clear();to.indexFormat=from.indexFormat;to.SetVertices(from.vertices);
            if(from.normals.Length>0) to.SetNormals(from.normals);
            if(from.tangents.Length>0) to.SetTangents(from.tangents);
            if(from.colors.Length>0) to.SetColors(from.colors);
            var uv=new List<Vector4>();
            for(int channel=0;channel<4;channel++) {from.GetUVs(channel,uv);if(uv.Count>0) to.SetUVs(channel,uv);}
            to.subMeshCount=from.subMeshCount;
            for(int sub=0;sub<from.subMeshCount;sub++) to.SetTriangles(from.GetTriangles(sub),sub,false);
            to.bounds=from.bounds;
        }
        static Mesh SoftBox()
        {
            if(softBox) return softBox;
            softBox=AssetDatabase.LoadAssetAtPath<Mesh>(Root+"/Meshes/Soft rounded box.asset");
            return softBox ? softBox : SaveMesh("Soft rounded box",RoundedBoxMesh());
        }
        // A smooth, subtly bevelled cube. Face centres remain practical for architecture, while the
        // rounded edges catch light instead of reading as raw Unity primitives.
        static Mesh RoundedBoxMesh()
        {
            const int points=5;
            const float bevel=.18f;
            var vertices=new List<Vector3>();var triangles=new List<int>();var ids=new int[points,points,points];
            for(int x=0;x<points;x++) for(int y=0;y<points;y++) for(int z=0;z<points;z++)
            {
                if(x!=0&&x!=points-1&&y!=0&&y!=points-1&&z!=0&&z!=points-1) continue;
                Vector3 raw=new Vector3(x/(float)(points-1)-.5f,y/(float)(points-1)-.5f,z/(float)(points-1)-.5f);
                Vector3 inner=new Vector3(Mathf.Clamp(raw.x,-.5f+bevel,.5f-bevel),Mathf.Clamp(raw.y,-.5f+bevel,.5f-bevel),Mathf.Clamp(raw.z,-.5f+bevel,.5f-bevel));
                Vector3 normal=(raw-inner).normalized;
                ids[x,y,z]=vertices.Count;vertices.Add(inner+normal*bevel);
            }
            for(int y=0;y<points-1;y++) for(int z=0;z<points-1;z++)
            {
                Quad(triangles,ids[points-1,y,z],ids[points-1,y+1,z],ids[points-1,y+1,z+1],ids[points-1,y,z+1]);
                Quad(triangles,ids[0,y,z],ids[0,y,z+1],ids[0,y+1,z+1],ids[0,y+1,z]);
            }
            for(int x=0;x<points-1;x++) for(int z=0;z<points-1;z++)
            {
                Quad(triangles,ids[x,points-1,z],ids[x,points-1,z+1],ids[x+1,points-1,z+1],ids[x+1,points-1,z]);
                Quad(triangles,ids[x,0,z],ids[x+1,0,z],ids[x+1,0,z+1],ids[x,0,z+1]);
            }
            for(int x=0;x<points-1;x++) for(int y=0;y<points-1;y++)
            {
                Quad(triangles,ids[x,y,points-1],ids[x+1,y,points-1],ids[x+1,y+1,points-1],ids[x,y+1,points-1]);
                Quad(triangles,ids[x,y,0],ids[x,y+1,0],ids[x+1,y+1,0],ids[x+1,y,0]);
            }
            return SmoothMesh("Soft rounded box",vertices,triangles);
        }
        // A barrel roof makes the cottage read as a soft storybook home, while remaining a single
        // renderer for the existing BuildingCutaway system to fade.
        static Mesh SoftRoofMesh()
        {
            const int across=20,length=8;
            var vertices=new List<Vector3>();var triangles=new List<int>();
            for(int x=0;x<=across;x++) for(int z=0;z<=length;z++)
            {
                float u=x/(float)across;
                vertices.Add(new Vector3(u-.5f,Mathf.Sin(u*Mathf.PI)*.5f,z/(float)length-.5f));
            }
            for(int x=0;x<across;x++) for(int z=0;z<length;z++)
            {
                int a=x*(length+1)+z,b=(x+1)*(length+1)+z,c=(x+1)*(length+1)+z+1,d=x*(length+1)+z+1;
                Quad(triangles,a,d,c,b);
            }
            int front=vertices.Count;vertices.Add(new Vector3(0,0,-.5f));
            int back=vertices.Count;vertices.Add(new Vector3(0,0,.5f));
            for(int x=0;x<across;x++)
            {
                int a=x*(length+1),b=(x+1)*(length+1);
                triangles.Add(front);triangles.Add(a);triangles.Add(b);
                a+=length;b+=length;
                triangles.Add(back);triangles.Add(b);triangles.Add(a);
            }
            return SmoothMesh("Soft cottage roof",vertices,triangles);
        }
        static void Quad(List<int> triangles,int a,int b,int c,int d)
        {
            triangles.Add(a);triangles.Add(b);triangles.Add(c);triangles.Add(a);triangles.Add(c);triangles.Add(d);
        }
        static Mesh SmoothMesh(string name,List<Vector3> vertices,List<int> triangles)
        {
            var mesh=new Mesh { name=name };mesh.SetVertices(vertices);mesh.SetTriangles(triangles,0);
            var uv=new List<Vector2>(vertices.Count);
            for(int i=0;i<vertices.Count;i++) uv.Add(new Vector2(vertices[i].x+.5f,vertices[i].z+.5f));
            mesh.SetUVs(0,uv);mesh.RecalculateNormals();mesh.RecalculateBounds();return mesh;
        }
        static Mesh[] Variants(string name,int count,System.Func<int,Mesh> make)
        {
            var made=new Mesh[count];
            for(int i=0;i<count;i++) made[i]=SaveMesh(name+" "+(char)('A'+i),make(i*37+5));
            return made;
        }
        static Mesh GrassPatchMesh(int seed)
        {
            var rng=new System.Random(seed);var v=new List<Vector3>();var t=new List<int>();
            // Tufts are scattered inside the patch, so a single renderer covers a few square metres of meadow.
            int tufts=5+rng.Next(3);
            for(int i=0;i<tufts;i++) GrassBlades(v,t,new Vector3(Range(rng,-1.3f,1.3f),0,Range(rng,-1.3f,1.3f)),Range(rng,0,360f),.6f+Range(rng,0,.6f),rng);
            return MeshFrom(v,t);
        }
        static void GrassBlades(List<Vector3> v,List<int> t,Vector3 origin,float yaw,float scale,System.Random rng)
        {
            Quaternion turn=Quaternion.Euler(0,yaw,0);
            int blades=5+rng.Next(3);
            for(int i=0;i<blades;i++)
            {
                float around=(float)rng.NextDouble()*Mathf.PI*2f;
                Vector3 outward=new Vector3(Mathf.Cos(around),0,Mathf.Sin(around));
                Vector3 wide=Vector3.Cross(Vector3.up,outward)*(.05f+(float)rng.NextDouble()*.035f);
                Vector3 root=outward*((float)rng.NextDouble()*.15f);
                float height=.62f+(float)rng.NextDouble()*.5f,lean=.22f+(float)rng.NextDouble()*.5f;
                for(int seg=0;seg<3;seg++)
                {
                    // The blade curves over as it rises, so a tuft reads as grass rather than a fan of spikes.
                    float low=seg/3f,high=(seg+1)/3f;
                    Vector3 a=root+new Vector3(outward.x*lean*low*low,height*low,outward.z*lean*low*low);
                    Vector3 b=root+new Vector3(outward.x*lean*high*high,height*high,outward.z*lean*high*high);
                    Vector3 aw=wide*Mathf.Lerp(1f,.08f,low),bw=wide*Mathf.Lerp(1f,.08f,high);
                    Face(v,t,origin+turn*((a-aw)*scale),origin+turn*((b-bw)*scale),origin+turn*((a+aw)*scale));
                    Face(v,t,origin+turn*((a+aw)*scale),origin+turn*((b-bw)*scale),origin+turn*((b+bw)*scale));
                }
            }
        }
        // A small, rounded patch of colour laid a centimetre over the meadow. It is intentionally
        // subtle: the ground should feel painted and organic, never like a tiled polygon mosaic.
        static void Shard(List<Vector3> v,List<int> t,Vector3 at,float radius,System.Random rng)
        {
            const int sides=14;
            var ring=new Vector3[sides];
            for(int i=0;i<sides;i++)
            {
                float around=Mathf.PI*2f*i/sides;
                float reach=radius*(.78f+(float)rng.NextDouble()*.28f);
                ring[i]=at+new Vector3(Mathf.Cos(around)*reach,0,Mathf.Sin(around)*reach);
            }
            for(int i=0;i<sides;i++) Triangle(v,t,at,ring[(i+1)%sides],ring[i]);
        }
        // A six-sided dome. The ground hides its underside, so it needs no base.
        static void Pebble(List<Vector3> v,List<int> t,Vector3 at,Vector3 radius,float yaw,System.Random rng)
        {
            const int sides=6;
            var ring=new Vector3[sides];
            for(int i=0;i<sides;i++)
            {
                float around=Mathf.PI*2f*i/sides+yaw,dent=.72f+(float)rng.NextDouble()*.5f;
                ring[i]=at+new Vector3(Mathf.Cos(around)*radius.x*dent,0,Mathf.Sin(around)*radius.z*dent);
            }
            Vector3 top=at+new Vector3(Range(rng,-.25f,.25f)*radius.x,radius.y,Range(rng,-.25f,.25f)*radius.z);
            for(int i=0;i<sides;i++) Triangle(v,t,ring[i],top,ring[(i+1)%sides]);
        }
        // Ankle-high fuzz: three tapered blades splayed apart, each visible from either side.
        static void GroundBlades(List<Vector3> v,List<int> t,Vector3 at,float yaw,float height,System.Random rng)
        {
            for(int i=0;i<3;i++)
            {
                float around=yaw*Mathf.Deg2Rad+i*Mathf.PI*2f/3f+Range(rng,-.45f,.45f);
                Vector3 outward=new Vector3(Mathf.Cos(around),0,Mathf.Sin(around));
                Vector3 wide=Vector3.Cross(Vector3.up,outward)*(.026f+Range(rng,0,.024f));
                float tall=height*(.65f+Range(rng,0,.7f));
                Vector3 root=at+outward*Range(rng,0,.1f);
                Vector3 tip=root+new Vector3(outward.x*tall*.5f,tall,outward.z*tall*.5f);
                Face(v,t,root-wide,tip,root+wide);
            }
        }
        static Mesh BushMesh(int seed)
        {
            var rng=new System.Random(seed);var v=new List<Vector3>();var t=new List<int>();
            int lobes=5+rng.Next(3);
            for(int i=0;i<lobes;i++)
            {
                float around=i*Mathf.PI*2f/lobes+Range(rng,0,1f);
                float reach=.26f+Range(rng,0,.28f);
                Blob(v,t,new Vector3(Mathf.Cos(around)*reach,.32f+Range(rng,0,.3f),Mathf.Sin(around)*reach),
                    new Vector3(.46f,.38f,.46f)*(.72f+Range(rng,0,.5f)),rng);
            }
            return MeshFrom(v,t);
        }
        static Mesh CanopyMesh(int seed)
        {
            var rng=new System.Random(seed);var v=new List<Vector3>();var t=new List<int>();
            for(int i=0;i<5;i++)
            {
                float around=i*Mathf.PI*2f/5f+Range(rng,0,.7f);
                Blob(v,t,new Vector3(Mathf.Cos(around)*.92f,2.5f+(i%2)*.62f,Mathf.Sin(around)*.92f),
                    new Vector3(1.08f,.86f,1.08f)*(i%2==0?1f:.84f),rng);
            }
            return MeshFrom(v,t);
        }
        // An irregular but smoothly shaded foliage lump. Shared vertices make bushes and broadleaf
        // canopies read as soft clusters rather than the old faceted low-poly rocks.
        static void Blob(List<Vector3> v,List<int> t,Vector3 centre,Vector3 radius,System.Random rng)
        {
            const int segments=16,rings=8;
            int top=v.Count;v.Add(centre+Vector3.up*radius.y);
            int firstRing=v.Count;
            for(int r=1;r<rings;r++)
            {
                float polar=Mathf.PI*r/rings;
                for(int i=0;i<segments;i++)
                {
                    float around=Mathf.PI*2f*i/segments;
                    float dent=.91f+(float)rng.NextDouble()*.16f;
                    v.Add(centre+new Vector3(Mathf.Sin(polar)*Mathf.Cos(around)*radius.x,Mathf.Cos(polar)*radius.y,Mathf.Sin(polar)*Mathf.Sin(around)*radius.z)*dent);
                }
            }
            int bottom=v.Count;v.Add(centre-Vector3.up*radius.y);
            for(int i=0;i<segments;i++)
            {
                int n=(i+1)%segments;
                t.Add(top);t.Add(firstRing+n);t.Add(firstRing+i);
            }
            for(int r=0;r<rings-2;r++) for(int i=0;i<segments;i++)
            {
                int n=(i+1)%segments;
                int a=firstRing+r*segments+i,b=firstRing+r*segments+n,c=firstRing+(r+1)*segments+n,d=firstRing+(r+1)*segments+i;
                Quad(t,a,b,c,d);
            }
            int lastRing=firstRing+(rings-2)*segments;
            for(int i=0;i<segments;i++) {int n=(i+1)%segments;t.Add(bottom);t.Add(lastRing+i);t.Add(lastRing+n);}
        }
        static void LeafCard(List<Vector3> v,List<int> t,Vector3 centre,float size,float yaw)
        {
            Quaternion turn=Quaternion.Euler(0,yaw,0);
            Vector3 tip=turn*new Vector3(0,0,.5f)*size,tail=turn*new Vector3(0,0,-.5f)*size;
            Vector3 left=turn*new Vector3(-.3f,.012f,.05f)*size,right=turn*new Vector3(.3f,.012f,.05f)*size;
            Face(v,t,centre+tail,centre+left,centre+tip); Face(v,t,centre+tail,centre+tip,centre+right);
        }
        static Mesh LeafMesh()
        {
            var v=new List<Vector3>();var t=new List<int>();
            // A shallow fold down the midrib keeps a leaf readable from the elevated camera.
            Vector3 tip=new Vector3(0,.5f,-.06f),tail=new Vector3(0,-.5f,-.06f),left=new Vector3(-.3f,.05f,0),right=new Vector3(.3f,.05f,0);
            Face(v,t,tail,left,tip); Face(v,t,tail,tip,right);
            return MeshFrom(v,t);
        }
        // Blades and leaves are paper thin, so every face is built twice and lit from both sides.
        static void Face(List<Vector3> v,List<int> t,Vector3 a,Vector3 b,Vector3 c) {Triangle(v,t,a,b,c);Triangle(v,t,c,b,a);}
        static void Triangle(List<Vector3> v,List<int> t,Vector3 a,Vector3 b,Vector3 c) {int i=v.Count;v.Add(a);v.Add(b);v.Add(c);t.Add(i);t.Add(i+1);t.Add(i+2);}
        static Mesh MeshFrom(List<Vector3> v,List<int> t)
        {
            var m=new Mesh();
            if(v.Count>65000) m.indexFormat=IndexFormat.UInt32;
            m.SetVertices(v);m.SetTriangles(t,0);m.RecalculateNormals();m.RecalculateBounds();return m;
        }
    }
}
