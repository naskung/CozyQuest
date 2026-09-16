using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

namespace CozyQuest.Editor
{
    // Bakes ordinary, editable scene objects. Nothing is generated when the game starts.
    [InitializeOnLoad]
    public static class VillageBuilder
    {
        const string Root = "Assets/CozyQuest";
        static readonly Dictionary<string, Material> palette = new Dictionary<string, Material>();
        static Transform parent;
        static Mesh cone;
        static Mesh roof;
        static Mesh leaf;
        static Mesh[] grass;
        static Mesh[] shrub;
        static Mesh[] canopy;
        static VillageBuilder() { EditorApplication.delayCall += BuildIfRequested; EditorApplication.delayCall += RebuildCottageIfRequested; }
        static void BuildIfRequested()
        {
            if (!File.Exists("Library/CozyQuestBuild.request")) return;
            if (EditorApplication.isCompiling || EditorApplication.isUpdating) { EditorApplication.delayCall += BuildIfRequested; return; }
            File.Delete("Library/CozyQuestBuild.request");
            Build();
        }
        // Lets an agent ask the open editor for the cottage alone, without resetting the whole village.
        static void RebuildCottageIfRequested()
        {
            if (!File.Exists("Library/CozyQuestCottage.request")) return;
            if (EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode)
            { EditorApplication.delayCall += RebuildCottageIfRequested; return; }
            File.Delete("Library/CozyQuestCottage.request");
            RebuildCottage();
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
            palette.Clear();
            Mat("Meadow", "8BBC68"); Mat("Moss", "67964F"); Mat("Earth", "6D503E"); Mat("Soil", "704B38");
            Mat("Wood", "97633F"); Mat("Dark timber", "503B34"); Mat("Plaster", "F1D8A5"); Mat("Roof", "BE624E");
            Mat("Roof trim", "834940"); Mat("Stone", "ADB6AD"); Mat("Rock", "7A8B87"); Mat("Rock light", "96A29B");
            Mat("Leaves", "427F59"); Mat("Leaves light", "73A653"); Mat("Pine", "386A59"); Mat("Window", "FCD28A");
            Mat("Carrot", "F29843"); Mat("Lavender", "B9A3D6"); Mat("Flower", "F1C66D"); Mat("Cream", "FFF0CE");
            Mat("Coat", "3F9997"); Mat("Skin", "E8B78B"); Mat("Boots", "453934"); Mat("Hat", "DBAC64"); Mat("Dark", "293E43");
            Mat("Grass", "76B05C"); Mat("Grass light", "97C76A"); Mat("Grass dry", "C2B173");
            Mat("Bush", "4E8A52"); Mat("Leaf drift", "D89A55");
            cone = SaveMesh("Pine crown", ConeMesh());
            roof = SaveMesh("Gable roof", RoofMesh());
            leaf = SaveMesh("Leaf", LeafMesh());
            // Undergrowth is baked into shared cluster meshes. One renderer per patch or bush, not one per blade.
            grass = Variants("Grass patch", 6, GrassPatchMesh);
            shrub = Variants("Leafy bush", 4, BushMesh);
            canopy = Variants("Broadleaf canopy", 4, CanopyMesh);
            Transform world = Group("Landscape");
            Box("Village meadow", new Vector3(0,-.45f,0), new Vector3(48,.9f,48), "Meadow", world);
            Box("Soil foundation", new Vector3(0,-1.05f,0), new Vector3(48, .45f,48), "Earth", world);
            // Discreet collision boundary beyond the grove; the player cannot fall off the map.
            foreach (float side in new[] {-1f,1f})
            {
                InvisibleWall(new Vector3(side*23.7f,2,0), new Vector3(.4f,4,48), world);
                InvisibleWall(new Vector3(0,2,side*23.7f), new Vector3(48,4,.4f), world);
            }
            BuildGroundCover(); BuildPaths(); BuildHouse(); BuildGarden(); BuildForest(); BuildCave(); BuildDetails(); BuildUndergrowth();
            var player = BuildPlayer();
            BuildWeather(player);
            Camera camera = Camera.main;
            if (!camera) { camera = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener)).GetComponent<Camera>(); camera.tag = "MainCamera"; }
            camera.orthographic = true; camera.orthographicSize = 10.8f; camera.nearClipPlane = .1f; camera.farClipPlane = 110f;
            camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = ColorHex("C9DDD0");
            var follow = camera.GetComponent<VillageCamera>();
            if (!follow) follow = camera.gameObject.AddComponent<VillageCamera>();
            follow.target = player.transform; follow.Snap(); player.view = camera.transform;
            var sun = GameObject.Find("Directional Light").GetComponent<Light>();
            sun.transform.rotation = Quaternion.Euler(48,-38,0); sun.color = ColorHex("FFF1D1"); sun.intensity = 1.65f;
            sun.shadows = LightShadows.Soft; sun.shadowStrength = .75f;
            RenderSettings.ambientMode = AmbientMode.Flat; RenderSettings.ambientLight = ColorHex("B7C6BD");
            RenderSettings.fog = false;
            BuildHud(player);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            if (SceneView.lastActiveSceneView) SceneView.lastActiveSceneView.LookAt(new Vector3(0,0,2), Quaternion.Euler(45,-30,0), 27f);
            File.WriteAllText("Library/CozyQuestBuild.result", "PASS: Starter village saved to SampleScene.\n");
            Debug.Log("CozyQuest: Starter village is ready. Open Game and press Play. WASD / arrows to walk; R to return home.");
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
            LoadCottagePalette();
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
        static void LoadCottagePalette()
        {
            palette.Clear();
            Mat("Wood", "97633F"); Mat("Dark timber", "503B34"); Mat("Plaster", "F1D8A5"); Mat("Stone", "ADB6AD");
            Mat("Earth", "6D503E"); Mat("Window", "FCD28A"); Mat("Roof", "BE624E"); Mat("Roof trim", "834940");
            Mat("Rock", "7A8B87"); Mat("Cream", "FFF0CE"); Mat("Flower", "F1C66D"); Mat("Lavender", "B9A3D6");
            Mat("Leaves", "427F59");
            roof = SaveMesh("Gable roof", RoofMesh());
        }
        static void BuildInteractionPrompt(VillageHud hud)
        {
            if (!hud || hud.interaction) return;
            RectTransform panel=Panel("Interaction prompt",hud.transform,new Vector2(.5f,0),new Vector2(.5f,0),new Vector2(0,108),new Vector2(360,44));
            panel.GetComponent<Image>().color=new Color(.12f,.22f,.20f,.92f);
            var prompt=Label("Prompt",panel,"",Vector2.zero,new Vector2(360,44),17,FontStyle.Bold);
            var rect=prompt.rectTransform; rect.anchorMin=Vector2.zero; rect.anchorMax=Vector2.one; rect.pivot=.5f*Vector2.one; rect.anchoredPosition=Vector2.zero; rect.sizeDelta=Vector2.zero;
            prompt.alignment=TextAnchor.MiddleCenter; prompt.gameObject.SetActive(false); hud.interaction=prompt;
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
            MeshObject("Terracotta gable roof",roof,new Vector3(-8,3.45f,5),new Vector3(6.9f,2.2f,5.9f),"Roof",shell);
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
            hinged.leaf=leaf; hinged.openAngle=-104f; hinged.openPrompt="Press E to open the door"; hinged.shutPrompt="Press E to close the door";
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
        static void BuildGarden()
        {
            Transform p=Group("Kitchen garden");
            for(int row=0;row<2;row++) for(int col=0;col<3;col++)
            {
                float x=-10+col*2.35f,z=-3.5f-row*3.7f;
                Box("Raised soil bed",new Vector3(x,.12f,z),new Vector3(1.95f,.24f,2.75f),"Soil",p,false);
                foreach(float side in new[]{-1f,1f}) Box("Bed edging",new Vector3(x+side*1.02f,.16f,z),new Vector3(.13f,.32f,2.9f),"Wood",p,false);
                foreach(float side in new[]{-1f,1f}) Box("Bed edging",new Vector3(x,.16f,z+side*1.4f),new Vector3(2.15f,.32f,.12f),"Wood",p,false);
                for(int a=0;a<2;a++) for(int b=0;b<4;b++)
                {
                    Transform crop=Node("Crop plant",new Vector3(x-.48f+a*.94f,.3f,z-.99f+b*.66f),p);
                    if(col==0) NoShadow(Sphere("Golden turnip",Vector3.zero,new Vector3(.3f,.32f,.3f),"Carrot",crop));
                    for(int blade=0;blade<3;blade++)
                    {
                        var l=NoShadow(Box("Crop leaf",Vector3.up*.23f,new Vector3(.11f,.52f,.22f),col==2?"Leaves light":"Leaves",crop,false));
                        l.transform.localRotation=Quaternion.Euler(blade*24-24,blade*60,20);
                    }
                    if(col==2) NoShadow(Sphere("Lavender bloom",Vector3.up*.52f,new Vector3(.19f,.3f,.19f),"Lavender",crop));
                    Sway(crop,6.5f,x*1.3f+z*2.1f+a*3.7f+b*1.9f,2.4f,.34f);
                }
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
        }
        static VillagePlayer BuildPlayer()
        {
            var go=new GameObject("Player 1 • Wanderer"); go.transform.SetParent(parent); go.transform.position=new Vector3(0,.12f,-6);
            var cc=go.AddComponent<CharacterController>(); cc.height=1.8f; cc.radius=.3f; cc.center=new Vector3(0,.9f,0); cc.stepOffset=.3f; cc.slopeLimit=45; cc.skinWidth=.035f; cc.minMoveDistance=0;
            Transform m=new GameObject("Character model").transform; m.SetParent(go.transform,false);
            // Model parts use local coordinates; the motor rotates only this visual child.
            Box("Tunic",new Vector3(0,.95f,0),new Vector3(.6f,.7f,.4f),"Coat",m,false);
            Sphere("Head",new Vector3(0,1.53f,0),new Vector3(.47f,.49f,.44f),"Skin",m);
            Cylinder("Straw hat brim",new Vector3(0,1.77f,0),new Vector3(.9f,.045f,.8f),"Hat",m,false);
            Cylinder("Straw hat crown",new Vector3(0,1.9f,0),new Vector3(.53f,.12f,.5f),"Hat",m,false);
            foreach(float side in new[]{-1f,1f})
            {
                Box("Boot",new Vector3(side*.18f,.25f,.045f),new Vector3(.23f,.5f,.34f),"Boots",m,false);
                Box("Sleeve",new Vector3(side*.39f,1.05f,0),new Vector3(.18f,.42f,.26f),"Coat",m,false);
                Sphere("Hand",new Vector3(side*.4f,.78f,.03f),Vector3.one*.2f,"Skin",m);
                Sphere("Eye",new Vector3(side*.105f,1.55f,.203f),Vector3.one*.055f,"Dark",m);
            }
            Box("Satchel",new Vector3(0,1,-.28f),new Vector3(.42f,.44f,.22f),"Wood",m,false);
            var player=go.AddComponent<VillagePlayer>(); go.AddComponent<PlayerInteractor>(); player.model=m; return player;
        }
        static void BuildHud(VillagePlayer player)
        {
            var go=new GameObject("Village HUD",typeof(Canvas),typeof(CanvasScaler)); go.transform.SetParent(parent);
            var canvas=go.GetComponent<Canvas>(); canvas.renderMode=RenderMode.ScreenSpaceOverlay;
            var scaler=go.GetComponent<CanvasScaler>(); scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize; scaler.referenceResolution=new Vector2(1280,720); scaler.matchWidthOrHeight=.5f;
            RectTransform header=Panel("Welcome",go.transform,new Vector2(0,1),new Vector2(0,1),new Vector2(24,-24),new Vector2(342,103));
            Label("Title",header,"WILLOWMERE",new Vector2(18,-12),new Vector2(310,35),27,FontStyle.Bold);
            Label("Subtitle",header,"A CozyQuest place to begin",new Vector2(19,-54),new Vector2(306,28),16,FontStyle.Normal);
            RectTransform card=Panel("Exploration",go.transform,Vector2.one,Vector2.one,new Vector2(-24,-24),new Vector2(354,142));
            Text places=Label("Places",card,"Take a little walk",new Vector2(18,-14),new Vector2(322,120),17,FontStyle.Normal);
            RectTransform footer=Panel("Controls",go.transform,new Vector2(.5f,0),new Vector2(.5f,0),new Vector2(0,20),new Vector2(670,74));
            var location=Label("Location",footer,"VILLAGE GREEN",new Vector2(18,-10),new Vector2(634,24),14,FontStyle.Bold); location.alignment=TextAnchor.MiddleCenter;
            var controls=Label("Keys",footer,"WASD / Arrows   Move    •    Hold Shift   Run    •    R   Home",new Vector2(18,-37),new Vector2(634,26),17,FontStyle.Normal); controls.alignment=TextAnchor.MiddleCenter;
            var hud=go.AddComponent<VillageHud>(); hud.player=player.transform; hud.places=places; hud.location=location;
            hud.landmarks=new[]{Landmark("Cottage arrival",new Vector3(-8,0,1)),Landmark("Garden arrival",new Vector3(-6,0,-6)),Landmark("Mine arrival",new Vector3(8,0,15))};
            BuildInteractionPrompt(hud);
        }
        static RectTransform Panel(string name,Transform p,Vector2 anchor,Vector2 pivot,Vector2 pos,Vector2 size)
        {
            var go=new GameObject(name,typeof(RectTransform),typeof(Image)); go.transform.SetParent(p,false);
            var rect=(RectTransform)go.transform; rect.anchorMin=rect.anchorMax=anchor; rect.pivot=pivot; rect.anchoredPosition=pos; rect.sizeDelta=size;
            go.GetComponent<Image>().color=new Color(.12f,.22f,.20f,.9f); go.GetComponent<Image>().raycastTarget=false; return rect;
        }
        static Text Label(string name,Transform p,string value,Vector2 pos,Vector2 size,int fontSize,FontStyle style)
        {
            var go=new GameObject(name,typeof(RectTransform),typeof(Text)); go.transform.SetParent(p,false);
            var rect=(RectTransform)go.transform; rect.anchorMin=rect.anchorMax=rect.pivot=new Vector2(0,1); rect.anchoredPosition=pos; rect.sizeDelta=size;
            var text=go.GetComponent<Text>(); text.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); text.text=value; text.fontSize=fontSize; text.fontStyle=style; text.color=ColorHex("FFF0CE"); text.raycastTarget=false; return text;
        }
        static Transform Landmark(string name,Vector3 pos) {var go=new GameObject(name);go.transform.SetParent(parent);go.transform.position=pos;return go.transform;}
        static void Tree(Vector3 pos,float scale,Transform p,bool broad)
        {
            Cylinder("Tree trunk",pos+Vector3.up*scale,new Vector3(.45f,scale,.45f),"Wood",p,true);
            // The whole crown hangs off one node, so the breeze bends it from the foot of the trunk.
            Transform crown=Node("Tree crown",pos,p);
            if(broad)
            {
                int pick=Mathf.Abs(Mathf.RoundToInt(pos.x*3f+pos.z*7f));
                MeshObject("Broadleaf canopy",canopy[pick%canopy.Length],Vector3.zero,Vector3.one*scale,pick%2==0?"Leaves":"Leaves light",crown);
            }
            else
                for(int i=0;i<3;i++) MeshObject("Faceted evergreen crown",cone,Vector3.up*(1.25f+i*.83f)*scale,new Vector3((2.9f-i*.65f)*scale,(2.35f-i*.35f)*scale,(2.9f-i*.65f)*scale),i%2==0?"Pine":"Leaves",crown);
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
        static void InvisibleWall(Vector3 pos,Vector3 size,Transform p) {var go=new GameObject("Meadow boundary");go.transform.SetParent(p);go.transform.position=pos;go.AddComponent<BoxCollider>().size=size;}
        static GameObject Box(string n,Vector3 pos,Vector3 size,string mat,Transform p,bool solid=true) => Primitive(n,PrimitiveType.Cube,pos,size,mat,p,solid);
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
            // Irregular colour shards break the flat 48-metre meadow plane before a single blade is drawn.
            foreach(string shade in new[]{"Moss","Grass light","Grass dry","Earth"})
            {
                var v=new List<Vector3>();var t=new List<int>();
                if(shade=="Earth")
                    // Bare earth only shows where feet wear it, so the verge follows the stepping stones.
                    for(int i=0;i<170;i++)
                    {
                        float z=Range(rng,-18.5f,16.5f);
                        float x=(z>8f?(z-8f)*.68f:0f)+(rng.NextDouble()>.5?1f:-1f)*Range(rng,.8f,2.5f);
                        if(!MeadowClear(x,z,0f,0f)) continue;
                        Shard(v,t,new Vector3(x,.012f,z),Range(rng,.4f,1.25f),rng);
                    }
                else
                    for(int i=0;i<300;i++)
                    {
                        Vector3 at=new Vector3(Range(rng,-21.4f,21.4f),.012f,Range(rng,-21.4f,21.4f));
                        if(!MeadowClear(at.x,at.z,0f,0f)) continue;
                        Shard(v,t,at,Range(rng,.9f,3f),rng);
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
            new Vector4(4.7f,13.5f,1.3f,1f),     // mine signpost
            new Vector4(0f,-6f,1.2f,1.2f),       // where the wanderer starts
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
        static void Mat(string name,string hex)
        {
            string path=Root+"/Materials/"+name+".mat";
            var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(!mat) {mat=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(mat,path);}
            mat.color=ColorHex(hex);mat.SetFloat("_Smoothness",.08f);EditorUtility.SetDirty(mat);palette[name]=mat;
        }
        static Mesh SaveMesh(string name,Mesh mesh)
        {
            string path=Root+"/Meshes/"+name+".asset"; var saved=AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if(saved) {EditorUtility.CopySerialized(mesh,saved);Object.DestroyImmediate(mesh);return saved;}
            mesh.name=name;AssetDatabase.CreateAsset(mesh,path);return mesh;
        }
        static Mesh ConeMesh()
        {
            var v=new List<Vector3>();var t=new List<int>();
            for(int i=0;i<7;i++)
            {
                float a=i*Mathf.PI*2/7,b=(i+1)*Mathf.PI*2/7;
                Vector3 p=new Vector3(Mathf.Cos(a)*.5f,0,Mathf.Sin(a)*.5f),q=new Vector3(Mathf.Cos(b)*.5f,0,Mathf.Sin(b)*.5f);
                Triangle(v,t,p,Vector3.up,q); Triangle(v,t,Vector3.zero,p,q);
            }
            return MeshFrom(v,t);
        }
        static Mesh RoofMesh()
        {
            Vector3 a=new Vector3(-.5f,0,-.5f),b=new Vector3(.5f,0,-.5f),c=new Vector3(0,1,-.5f),d=new Vector3(-.5f,0,.5f),e=new Vector3(.5f,0,.5f),f=new Vector3(0,1,.5f);
            var v=new List<Vector3>();var t=new List<int>();
            Triangle(v,t,a,c,b);Triangle(v,t,d,e,f);Triangle(v,t,a,d,f);Triangle(v,t,a,f,c);Triangle(v,t,c,f,e);Triangle(v,t,c,e,b);Triangle(v,t,a,b,e);Triangle(v,t,a,e,d);return MeshFrom(v,t);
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
        // A flat, irregular patch of colour laid a centimetre over the meadow.
        static void Shard(List<Vector3> v,List<int> t,Vector3 at,float radius,System.Random rng)
        {
            int sides=5+rng.Next(3);
            var ring=new Vector3[sides];
            for(int i=0;i<sides;i++)
            {
                float around=Mathf.PI*2f*i/sides;
                float reach=radius*(.55f+(float)rng.NextDouble()*.75f);
                ring[i]=at+new Vector3(Mathf.Cos(around)*reach,0,Mathf.Sin(around)*reach);
            }
            for(int i=1;i<sides-1;i++) Triangle(v,t,ring[0],ring[i+1],ring[i]);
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
        // A faceted lump. Far cheaper than Unity's 768-triangle sphere and a better match for the village.
        static void Blob(List<Vector3> v,List<int> t,Vector3 centre,Vector3 radius,System.Random rng)
        {
            const int segments=8,rings=4;
            var grid=new Vector3[rings+1,segments];
            for(int r=0;r<=rings;r++)
            {
                float polar=Mathf.PI*r/rings,dent=.86f+(float)rng.NextDouble()*.28f;
                for(int i=0;i<segments;i++)
                {
                    float around=Mathf.PI*2f*i/segments;
                    grid[r,i]=centre+new Vector3(Mathf.Sin(polar)*Mathf.Cos(around)*radius.x,Mathf.Cos(polar)*radius.y,Mathf.Sin(polar)*Mathf.Sin(around)*radius.z)*dent;
                }
            }
            for(int r=0;r<rings;r++) for(int i=0;i<segments;i++)
            {
                int n=(i+1)%segments;
                if(r>0) Triangle(v,t,grid[r,i],grid[r,n],grid[r+1,n]);
                if(r<rings-1) Triangle(v,t,grid[r,i],grid[r+1,n],grid[r+1,i]);
            }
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
