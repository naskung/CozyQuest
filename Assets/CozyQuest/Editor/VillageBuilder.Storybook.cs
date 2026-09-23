using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace CozyQuest.Editor
{
    public static partial class VillageBuilder
    {
        const string ArtGroup = "Storybook craft";

        [MenuItem("CozyQuest/Refresh storybook art")]
        public static void RefreshStorybookArt()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            Scene scene = SceneManager.GetActiveScene();
            if (scene.path != "Assets/Scenes/SampleScene.unity") return;
            parent = GameObject.Find("Willowmere Village")?.transform;
            if (!parent) return;
            LoadPalette();
            ApplyStorybookArt();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log("CozyQuest: Storybook art refreshed in place; gameplay and layout retained.");
        }
        static void ApplyStorybookArt()
        {
            ConfigureVillageLighting();
            Mat("Clay sunlit","C17E62"); Mat("Clay rose","B36851"); Mat("Clay aged","9E594B");
            Mat("Old mortar","888C7E"); Mat("Lime plaster","DFD5B9"); Mat("Oak grain","6E4B35");
            Mat("Rose petals","CF8A9F"); Mat("Blue petals","99A9CA"); Mat("Daisy petals","ECE6C9");
            Mat("Path dust","8E805F");
            Material foliage = VertexMaterial("Orchard foliage");
            Material meadow = VertexMaterial("Meadow weave");
            var floor = parent.Find("Landscape/Village meadow");
            if (floor)
            {
                floor.GetComponent<MeshFilter>().sharedMesh = SaveMesh("Living meadow surface",MeadowSurface());
                floor.GetComponent<Renderer>().sharedMaterial = meadow;
            }
            var variants = new Mesh[6];
            for (int i=0;i<variants.Length;i++) variants[i]=SaveMesh("Orchard crown "+i,OrchardCrown(i*71+9,i));
            foreach(var node in parent.GetComponentsInChildren<Transform>(true))
            {
                if(node.name != "Tree crown") continue;
                int index=Mathf.Abs(Mathf.RoundToInt(node.position.x*11+node.position.z*7));
                foreach(var filter in node.GetComponentsInChildren<MeshFilter>())
                {
                    filter.sharedMesh=variants[index%variants.Length];
                    filter.GetComponent<Renderer>().sharedMaterial=foliage;
                }
            }
            CraftCottage();
            CraftLanes();
            CraftMeadow();
            CraftVillageProps();
            // The new flower meshes participate in the same local clearing as the grass carpets.
            var field=parent.GetComponentInChildren<MeadowFarming>();
            if(field)
            {
                var carpets=new List<MeshFilter>();
                foreach(var filter in parent.GetComponentsInChildren<MeshFilter>())
                    if(filter.name=="Ground grass" || filter.name.StartsWith("Meadow ribbon")) carpets.Add(filter);
                field.grassCarpets=carpets.ToArray();
            }
        }
        static Material VertexMaterial(string name)
        {
            string path=Root+"/Materials/"+name+".mat";
            var material=AssetDatabase.LoadAssetAtPath<Material>(path);
            var shader=Shader.Find("CozyQuest/Storybook lit");
            if(!material) {material=new Material(shader);AssetDatabase.CreateAsset(material,path);}
            material.shader=shader;
            // Crowns wrap the light further and glow where the sun comes through them; the ground stays matte.
            bool leafy=name=="Orchard foliage";
            material.SetColor("_BaseColor",Color.white);material.SetFloat("_Gloss",0f);
            material.SetFloat("_Wrap",leafy?.5f:.3f);material.SetFloat("_Rim",leafy?.22f:.03f);material.SetFloat("_Glow",leafy?.4f:0f);
            EditorUtility.SetDirty(material);palette[name]=material;return material;
        }
        static Mesh MeadowSurface()
        {
            const int steps=96;
            var v=new List<Vector3>();var t=new List<int>();var colors=new List<Color>();
            for(int z=0;z<=steps;z++) for(int x=0;x<=steps;x++)
            {
                float wx=x*.5f-24,wz=z*.5f-24;
                v.Add(new Vector3(wx/48f,.5f,wz/48f));
                colors.Add(MeadowTone(wx,wz).linear);
                if(x<steps && z<steps) {int a=z*(steps+1)+x;Quad(t,a,a+steps+1,a+steps+2,a+1);}
            }
            var mesh=MeshFrom(v,t);mesh.SetColors(colors);return mesh;
        }
        static Mesh OrchardCrown(int seed,int variant)
        {
            var rng=new System.Random(seed);var v=new List<Vector3>();var t=new List<int>();var colors=new List<Color>();
            int lobes=9+variant%3;
            // Three greens and three autumn crowns: amber-orange, gold and russet, like the woods in late September.
            string[] tones=new[]{new[]{"3B7A38","79AE45","C0D96A"},new[]{"A5471C","E0812D","F6B84E"},new[]{"4A8A3A","8BB84A","CCDD70"},
                new[]{"B47E1F","E2B53F","F6DB78"},new[]{"8C2F20","C8542B","ED8C48"},new[]{"356E40","6CA24C","B2D26A"}}[variant];
            float tall=variant%3==0?1.25f:1f;
            for(int i=0;i<lobes;i++)
            {
                float angle=i*2.39996f;
                float reach=i<6?Range(rng,.62f,1.15f):Range(rng,.1f,.58f);
                Vector3 centre=new Vector3(Mathf.Cos(angle)*reach, (i<6?2.25f:3.12f)*tall+Range(rng,-.22f,.25f),Mathf.Sin(angle)*reach);
                Vector3 radius=new Vector3(Range(rng,.66f,.94f),Range(rng,.63f,.9f),Range(rng,.66f,.94f));
                int first=v.Count;Blob(v,t,centre,radius,rng);
                Color baseColor=Color.Lerp(ColorHex(tones[0]),ColorHex(tones[1]),Range(rng,.2f,.9f));
                for(int j=first;j<v.Count;j++)
                {
                    float height=Mathf.InverseLerp(centre.y-radius.y,centre.y+radius.y,v[j].y);
                    colors.Add(Color.Lerp(baseColor*.72f,Color.Lerp(baseColor,ColorHex(tones[2]),.45f),height).linear);
                }
            }
            // Small leafy clumps over the lobes break the smooth outline into the crunchy, leafy edge of a painted tree.
            for(int i=0;i<34;i++)
            {
                var dir=new Vector3(Range(rng,-1f,1f),Range(rng,-.2f,1f),Range(rng,-1f,1f)).normalized;
                Vector3 centre=new Vector3(dir.x*1.45f,(2.75f+dir.y*1.1f)*tall,dir.z*1.45f);
                int first=v.Count;Blob(v,t,centre,Vector3.one*Range(rng,.22f,.36f),rng);
                Color tip=Color.Lerp(ColorHex(tones[1]),ColorHex(tones[2]),Range(rng,.3f,.9f));
                for(int j=first;j<v.Count;j++) colors.Add(Color.Lerp(tip*.8f,tip,Mathf.InverseLerp(centre.y-.3f,centre.y+.3f,v[j].y)).linear);
            }
            // Branch forks share the crown mesh so an axe removes them with the foliage.
            for(int i=0;i<3;i++)
            {
                float angle=i*2.1f+variant;
                Vector3 from=new Vector3(0,1.4f,0),to=new Vector3(Mathf.Cos(angle)*.9f,2.5f,Mathf.Sin(angle)*.9f);
                Branch(v,t,from,to,.12f,.055f);
                while(colors.Count<v.Count) colors.Add(ColorHex("79583E").linear);
            }
            var mesh=MeshFrom(v,t);mesh.SetColors(colors);return mesh;
        }
        static void Branch(List<Vector3> v,List<int> t,Vector3 from,Vector3 to,float width,float tip)
        {
            Quaternion turn=Quaternion.FromToRotation(Vector3.up,(to-from).normalized);
            for(int i=0;i<7;i++)
            {
                Vector3 a=turn*new Vector3(Mathf.Cos(i*Mathf.PI*2/7),0,Mathf.Sin(i*Mathf.PI*2/7));
                Vector3 b=turn*new Vector3(Mathf.Cos((i+1)*Mathf.PI*2/7),0,Mathf.Sin((i+1)*Mathf.PI*2/7));
                Triangle(v,t,from+a*width,to+a*tip,to+b*tip);Triangle(v,t,from+a*width,to+b*tip,from+b*width);
            }
        }
        static Transform FreshArt(Transform owner,string name)
        {
            var prior=owner.Find(name);if(prior) Object.DestroyImmediate(prior.gameObject);
            return Node(name,Vector3.zero,owner);
        }
        static void CraftCottage()
        {
            Transform cottage=parent.Find("Timber cottage"),shell=cottage?cottage.Find("Cottage shell"):null;
            if(!shell) return;
            var oldTiles=new List<GameObject>();
            foreach(Transform child in shell) if(child.name=="Rounded roof tile") oldTiles.Add(child.gameObject);
            foreach(var tile in oldTiles) Object.DestroyImmediate(tile);
            Transform craft=FreshArt(shell,ArtGroup);
            var rng=new System.Random(803);
            const int rows=16,columns=15;
            for(int row=0;row<rows;row++)
            {
                float u=(row+.5f)/rows;
                float x=-8+(u-.5f)*6.9f,y=3.45f+Mathf.Sin(u*Mathf.PI)*2.2f+.045f;
                float slope=Mathf.Atan(Mathf.Cos(u*Mathf.PI)*Mathf.PI*2.2f/6.9f)*Mathf.Rad2Deg;
                for(int col=0;col<columns;col++)
                {
                    string shade=new[]{"Roof","Clay sunlit","Clay rose","Clay aged"}[rng.Next(4)];
                    var tile=Box("Clay shingle",new Vector3(x,y,2.18f+col*.4f+(row%2)*.045f),new Vector3(.60f,.085f,.43f),shade,craft,false);
                    tile.transform.localRotation=Quaternion.Euler(0,0,slope+Range(rng,-1.5f,1.5f));
                }
            }
            // Framing, shutters and plaster repair patches stay on the fadeable shell.
            foreach(float x in new[]{-10.75f,-9.12f,-6.88f,-5.25f})
                Box("Oak upright",new Vector3(x,2.02f,2.54f),new Vector3(.13f,2.64f,.14f),"Dark timber",craft,false);
            foreach(float y in new[]{.68f,2.82f}) Box("Facade rail",new Vector3(-8,y,2.54f),new Vector3(5.7f,.12f,.14f),"Dark timber",craft,false);
            foreach(float x in new[]{-10f,-6f}) foreach(float side in new[]{-1f,1f})
            {
                Box("Shutter",new Vector3(x+side*.72f,2f,2.51f),new Vector3(.30f,1.08f,.13f),"Wood",craft,false);
                for(int n=0;n<6;n++) Box("Shutter slat",new Vector3(x+side*.72f,1.57f+n*.17f,2.425f),new Vector3(.28f,.045f,.04f),"Oak grain",craft,false);
            }
            for(int i=0;i<28;i++)
            {
                float x=Range(rng,-10.6f,-5.4f),y=Range(rng,.82f,2.65f);
                if(Mathf.Abs(x+8)<.88f || (Mathf.Abs(x+10)<.77f || Mathf.Abs(x+6)<.77f) && y>1.2f) continue;
                Box("Lime wash",new Vector3(x,y,2.588f),new Vector3(Range(rng,.1f,.34f),Range(rng,.05f,.14f),.013f),"Lime plaster",craft,false);
            }
            for(int side=0;side<2;side++)
            {
                float z=4.2f+side*1.7f;
                Box("Side window frame",new Vector3(-4.978f,2,z),new Vector3(.1f,1.2f,.93f),"Dark timber",craft,false);
                Box("Side amber glass",new Vector3(-4.918f,2,z),new Vector3(.025f,1.02f,.76f),"Window",craft,false);
                Box("Side mullion",new Vector3(-4.895f,2,z),new Vector3(.04f,1.03f,.06f),"Wood",craft,false);
                Box("Side crossbar",new Vector3(-4.895f,2,z),new Vector3(.04f,.07f,.78f),"Wood",craft,false);
            }
            Consolidate(craft,"Cottage craft");
            Transform masonry=FreshArt(cottage,"Cottage masonry");
            for(int row=0;row<2;row++) for(int brick=0;brick<13;brick++)
            {
                float x=-11.05f+brick*.5f+(row%2)*.16f;
                if(Mathf.Abs(x+8)<1.1f) continue;
                Box("Footing stone",new Vector3(x,.1f+row*.24f,2.31f),new Vector3(.47f,.205f,.12f),brick%3==0?"Rock light":"Old mortar",masonry,false);
            }
            Consolidate(masonry,"Cottage masonry");
            cottage.GetComponent<BuildingCutaway>().shell=shell.GetComponentsInChildren<Renderer>();
        }
        static void Consolidate(Transform group,string assetPrefix)
        {
            var byMaterial=new Dictionary<Material,List<MeshFilter>>();
            foreach(var filter in group.GetComponentsInChildren<MeshFilter>())
            {
                var mat=filter.GetComponent<Renderer>().sharedMaterial;
                if(!byMaterial.ContainsKey(mat)) byMaterial.Add(mat,new List<MeshFilter>());
                byMaterial[mat].Add(filter);
            }
            foreach(var entry in byMaterial)
            {
                var combine=new CombineInstance[entry.Value.Count];
                for(int i=0;i<combine.Length;i++) combine[i]=new CombineInstance{mesh=entry.Value[i].sharedMesh,transform=group.worldToLocalMatrix*entry.Value[i].transform.localToWorldMatrix};
                var mesh=new Mesh{indexFormat=IndexFormat.UInt32};mesh.CombineMeshes(combine,true,true);
                foreach(var filter in entry.Value) Object.DestroyImmediate(filter.gameObject);
                var node=Node(entry.Key.name,Vector3.zero,group);
                node.gameObject.AddComponent<MeshFilter>().sharedMesh=SaveMesh(assetPrefix+" "+entry.Key.name,mesh);
                var renderer=node.gameObject.AddComponent<MeshRenderer>();renderer.sharedMaterial=entry.Key;renderer.shadowCastingMode=ShadowCastingMode.Off;
            }
        }
        static void CraftLanes()
        {
            Transform lanes=parent.Find("Stone lanes");if(!lanes) return;
            var rng=new System.Random(130);
            // Keep every authored stone's position and gameplay footprint; vary only its appearance.
            foreach(var renderer in lanes.GetComponentsInChildren<MeshRenderer>())
                renderer.sharedMaterial=palette[rng.Next(4)==0?"Rock light":"Stone"];
            Transform verges=FreshArt(parent,"Lane verges");
            var v=new List<Vector3>();var t=new List<int>();
            foreach(var stone in lanes.GetComponentsInChildren<MeshRenderer>())
            {
                Vector3 at=stone.bounds.center;at.y=.008f;
                Shard(v,t,at,Mathf.Max(stone.bounds.extents.x,stone.bounds.extents.z)+.17f,rng);
            }
            NoShadow(MeshObject("Worn lane earth",SaveMesh("Worn lane earth",MeshFrom(v,t)),Vector3.zero,Vector3.one,"Path dust",verges));
        }
        static void CraftMeadow()
        {
            Transform ribbons=FreshArt(parent,"Meadow flower ribbons");
            var rng=new System.Random(5649);
            var leaves=new List<Vector3>();var leafTris=new List<int>();
            string[] shades={"Daisy petals","Rose petals","Blue petals"};
            for(int shade=0;shade<3;shade++)
            {
                var v=new List<Vector3>();var t=new List<int>();
                for(int i=0;i<600;i++)
                {
                    float x=Range(rng,-21f,21f),z=Range(rng,-20f,20f);
                    float patch=Mathf.PerlinNoise(x*.23f+50,z*.23f+50);
                    if(patch<.52f || !MeadowClear(x,z,.15f,1.3f)) continue;
                    // Flowers cluster along fences and woodland, leaving the main green open to farming.
                    Vector3 at=new Vector3(x,0,z);float h=Range(rng,.15f,.36f);
                    Branch(leaves,leafTris,at,at+Vector3.up*h,.012f,.008f);
                    for(int petal=0;petal<5;petal++)
                    {
                        float angle=petal*Mathf.PI*2/5;
                        Vector3 centre=at+new Vector3(Mathf.Cos(angle)*.065f,h,Mathf.Sin(angle)*.065f);
                        for(int edge=0;edge<6;edge++)
                        {
                            float a=edge*Mathf.PI/3,b=(edge+1)*Mathf.PI/3;
                            Face(v,t,centre+Vector3.up*.018f,centre+new Vector3(Mathf.Cos(b)*.054f,0,Mathf.Sin(b)*.054f),centre+new Vector3(Mathf.Cos(a)*.054f,0,Mathf.Sin(a)*.054f));
                        }
                    }
                    LeafCard(leaves,leafTris,at+Vector3.up*h*.35f,.23f,Range(rng,0,360));
                }
                NoShadow(MeshObject("Meadow ribbon "+shade,SaveMesh("Meadow ribbon "+shade,MeshFrom(v,t)),Vector3.zero,Vector3.one,shades[shade],ribbons));
            }
            NoShadow(MeshObject("Meadow ribbon leaves",SaveMesh("Meadow ribbon leaves",MeshFrom(leaves,leafTris)),Vector3.zero,Vector3.one,"Leaves",ribbons));
        }
        static void CraftVillageProps()
        {
            Transform details=parent.Find("Village details");if(!details) return;
            Transform craft=FreshArt(details,ArtGroup);
            var well=details.Find("Village well");
            if(well) for(int row=0;row<3;row++) for(int i=0;i<12;i++)
            {
                float angle=(i+(row%2)*.5f)*Mathf.PI*2/12;
                Vector3 at=well.localPosition+new Vector3(Mathf.Cos(angle)*.66f,.22f+row*.21f,Mathf.Sin(angle)*.66f);
                var stone=Box("Well masonry",at,new Vector3(.32f,.18f,.2f),i%3==0?"Rock light":"Stone",craft,false);
                stone.transform.localRotation=Quaternion.Euler(0,-angle*Mathf.Rad2Deg+90,0);
            }
            var stall=details.Find("Village market stall");
            if(stall) foreach(float x in new[]{-1.18f,0f,1.18f})
            {
                for(int slat=0;slat<4;slat++) Box("Crate joinery",stall.localPosition+new Vector3(x,.14f+slat*.18f,-.423f),new Vector3(.82f,.028f,.013f),"Oak grain",craft,false);
                foreach(float side in new[]{-1f,1f}) Box("Crate corner",stall.localPosition+new Vector3(x+side*.36f,.42f,-.43f),new Vector3(.065f,.69f,.04f),"Dark timber",craft,false);
            }
            Consolidate(craft,"Village craft");
        }
    }
}
