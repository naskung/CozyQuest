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
            var go = new GameObject(mesh.name, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(root.transform, false); go.transform.position = at;
            go.GetComponent<MeshFilter>().sharedMesh = mesh; go.GetComponent<MeshRenderer>().sharedMaterial = material;
        }
        static DepthOfField focus;
        // Every shot is focused on its own subject, so close-ups are as sharp as the game view.
        static void Shot(Camera template, string name, Vector3 subject, Vector3 offset, float fov = 0f)
        {
            if (focus) focus.focusDistance.value = offset.magnitude;
            var go = new GameObject("Art review camera") { hideFlags = HideFlags.HideAndDontSave };
            var camera = go.AddComponent<Camera>();
            camera.CopyFrom(template);
            if (fov > 0f) camera.fieldOfView = fov;
            camera.nearClipPlane = Mathf.Min(template.nearClipPlane, offset.magnitude * .2f);
            var data = go.AddComponent<UniversalAdditionalCameraData>();
            data.renderPostProcessing = true; data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            go.transform.SetPositionAndRotation(subject + offset, Quaternion.LookRotation(-offset));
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
