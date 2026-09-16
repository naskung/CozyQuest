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
        static VillageBuilder() { EditorApplication.delayCall += BuildIfRequested; }
        static void BuildIfRequested()
        {
            if (!File.Exists("Library/CozyQuestBuild.request")) return;
            if (EditorApplication.isCompiling || EditorApplication.isUpdating) { EditorApplication.delayCall += BuildIfRequested; return; }
            File.Delete("Library/CozyQuestBuild.request");
            Build();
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
            cone = SaveMesh("Pine crown", ConeMesh());
            roof = SaveMesh("Gable roof", RoofMesh());
            Transform world = Group("Landscape");
            Box("Village meadow", new Vector3(0,-.45f,0), new Vector3(48,.9f,48), "Meadow", world);
            Box("Soil foundation", new Vector3(0,-1.05f,0), new Vector3(48, .45f,48), "Earth", world);
            // Discreet collision boundary beyond the grove; the player cannot fall off the map.
            foreach (float side in new[] {-1f,1f})
            {
                InvisibleWall(new Vector3(side*23.7f,2,0), new Vector3(.4f,4,48), world);
                InvisibleWall(new Vector3(0,2,side*23.7f), new Vector3(48,4,.4f), world);
            }
            BuildPaths(); BuildHouse(); BuildGarden(); BuildForest(); BuildCave(); BuildDetails();
            var player = BuildPlayer();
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
        static void BuildHouse()
        {
            Transform p=Group("Timber cottage");
            Box("Stone footing",new Vector3(-8,.25f,5),new Vector3(6.5f,.5f,5.3f),"Rock",p);
            Box("Warm plaster walls",new Vector3(-8,1.9f,5),new Vector3(6,3.2f,4.8f),"Plaster",p);
            MeshObject("Terracotta gable roof",roof,new Vector3(-8,3.45f,5),new Vector3(6.9f,2.2f,5.9f),"Roof",p);
            Box("Roof ridge",new Vector3(-8,5.68f,5),new Vector3(.22f,.18f,6.1f),"Roof trim",p,false);
            foreach(float x in new[] {-10.85f,-5.15f}) Box("Corner beam",new Vector3(x,1.9f,2.52f),new Vector3(.25f,3.3f,.25f),"Dark timber",p,false);
            Box("Crossbeam",new Vector3(-8,3.22f,2.52f),new Vector3(6,.25f,.25f),"Dark timber",p,false);
            Box("Oak front door",new Vector3(-8,1.2f,2.53f),new Vector3(1.1f,1.95f,.18f),"Wood",p,false);
            Box("Door lintel",new Vector3(-8,2.24f,2.35f),new Vector3(1.4f,.17f,.32f),"Dark timber",p,false);
            Sphere("Brass doorknob",new Vector3(-7.65f,1.15f,2.38f),Vector3.one*.12f,"Flower",p);
            foreach(float x in new[] {-10f,-6f})
            {
                Box("Window frame",new Vector3(x,2,2.5f),new Vector3(1.18f,1.22f,.18f),"Dark timber",p,false);
                Box("Amber window",new Vector3(x,2,2.38f),new Vector3(.96f,1,.08f),"Window",p,false);
                Box("Window mullion",new Vector3(x,2,2.30f),new Vector3(.07f,1.03f,.07f),"Wood",p,false);
                Box("Flower box",new Vector3(x,1.3f,2.25f),new Vector3(1.4f,.25f,.48f),"Wood",p,false);
                for(int j=0;j<4;j++) Flower(new Vector3(x-.45f+j*.3f,1.43f,2.15f),p,j%2==0?"Lavender":"Flower");
            }
            Box("Front step",new Vector3(-8,.13f,1.86f),new Vector3(1.8f,.26f,.8f),"Stone",p);
            Box("Chimney",new Vector3(-9.5f,5.2f,6.3f),new Vector3(.85f,2,.9f),"Rock",p);
            Box("Chimney cap",new Vector3(-9.5f,6.22f,6.3f),new Vector3(1.08f,.2f,1.1f),"Stone",p);
            Fence(new Vector3(-12,0,0),new Vector3(-12,0,9),p);
            Fence(new Vector3(-12,0,9),new Vector3(-4,0,9),p);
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
                    Vector3 pos=new Vector3(x-.48f+a*.94f,.3f,z-.99f+b*.66f);
                    if(col==0) { Sphere("Golden turnip",pos,new Vector3(.3f,.32f,.3f),"Carrot",p); }
                    for(int leaf=0;leaf<3;leaf++)
                    {
                        var l=Box("Crop leaf",pos+Vector3.up*.23f,new Vector3(.11f,.52f,.22f),col==2?"Leaves light":"Leaves",p,false);
                        l.transform.rotation=Quaternion.Euler(leaf*24-24,leaf*60,20);
                    }
                    if(col==2) Sphere("Lavender bloom",pos+Vector3.up*.52f,new Vector3(.19f,.3f,.19f),"Lavender",p);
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
            var player=go.AddComponent<VillagePlayer>(); player.model=m; return player;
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
            for(int i=0;i<3;i++) MeshObject("Faceted evergreen crown",cone,pos+Vector3.up*(1.25f+i*.83f)*scale,new Vector3((2.9f-i*.65f)*scale,(2.35f-i*.35f)*scale,(2.9f-i*.65f)*scale),broad?"Leaves light":i%2==0?"Pine":"Leaves",p);
        }
        static void Flower(Vector3 pos,Transform p,string color)
        {
            Box("Flower stem",pos+Vector3.up*.17f,new Vector3(.045f,.34f,.045f),"Leaves",p,false);
            Sphere("Wildflower",pos+Vector3.up*.36f,new Vector3(.19f,.15f,.19f),color,p);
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
        static void Sphere(string n,Vector3 pos,Vector3 size,string mat,Transform p) => Primitive(n,PrimitiveType.Sphere,pos,size,mat,p,false);
        static void Cylinder(string n,Vector3 pos,Vector3 size,string mat,Transform p,bool solid) => Primitive(n,PrimitiveType.Cylinder,pos,size,mat,p,solid);
        static GameObject Primitive(string n,PrimitiveType type,Vector3 pos,Vector3 size,string mat,Transform p,bool solid)
        {
            var go=GameObject.CreatePrimitive(type);go.name=n;go.transform.SetParent(p,false);go.transform.localPosition=pos;go.transform.localScale=size;go.GetComponent<Renderer>().sharedMaterial=palette[mat];
            if(!solid) Object.DestroyImmediate(go.GetComponent<Collider>());return go;
        }
        static void MeshObject(string n,Mesh mesh,Vector3 pos,Vector3 scale,string mat,Transform p)
        {
            var go=new GameObject(n,typeof(MeshFilter),typeof(MeshRenderer));go.transform.SetParent(p,false);go.transform.localPosition=pos;go.transform.localScale=scale;go.GetComponent<MeshFilter>().sharedMesh=mesh;go.GetComponent<MeshRenderer>().sharedMaterial=palette[mat];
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
        static void Triangle(List<Vector3> v,List<int> t,Vector3 a,Vector3 b,Vector3 c) {int i=v.Count;v.Add(a);v.Add(b);v.Add(c);t.Add(i);t.Add(i+1);t.Add(i+2);}
        static Mesh MeshFrom(List<Vector3> v,List<int> t) {var m=new Mesh();m.SetVertices(v);m.SetTriangles(t,0);m.RecalculateNormals();m.RecalculateBounds();return m;}
    }
}
