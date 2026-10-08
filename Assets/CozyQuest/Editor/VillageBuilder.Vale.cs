using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using static CozyQuest.Editor.Sculpt;
using Object = UnityEngine.Object;

namespace CozyQuest.Editor
{
    // ---- The vale village (2026-10-01): the start map as Manas's concept picture has it, on the cleared map
    // (VillageBuilder.ClearMap.cs), the whole world about the picture's size. A round cobbled square with a roofed well in
    // the middle; three timber-framed houses round it — the wanderer's home to the north on a stone plinth, a house on a
    // raised terrace to the west over the river, one to the east — a market stall and a covered cart to the south-east, a
    // fenced vegetable garden past them, fields on a terrace to the north-east. A river rises in a spring on the upland in
    // the north-west (a watermill beside it), falls over the upland's edge into a pool and runs in a stone-walled channel
    // down the west side and across the south, under a stone arch bridge; a wooden footbridge crosses to a greenhouse,
    // garden beds and an orchard on the far bank. The levels meet in dry-stone walls with stone steps; round it all, woods
    // (the streamed chunks grow them in a band inside the world's edge, the village itself left as it is built).
    //
    // The plan is written in picture space: u across the screen to the right and v up it, in metres, the well at (0, 0).
    // The game camera looks along v (ValeYaw), so the village reads from it as the picture does; the houses stand square to
    // the world (the hammer's lattice), which turns them the picture's way on screen.
    //
    // What plays is put back: the wanderer (spawn by the square), the home's bed, the well, the seed stall and order board,
    // drinking and fishing at the river, farming on the level ground (the south-east garden and the far bank's beds are open
    // for it), the hammer, trees and rocks as resources, villagers and animals, footsteps.
    // CozyQuest → Build the vale village, or Library/CozyQuestVale.request (Library/CozyQuestVale.result, .txt).
    // A copy of the scene as it was is kept first (Assets/Scenes/Backups). See Documentation/VALE_VILLAGE.md.
    public static partial class VillageBuilder
    {
        const string ValeGroup = "Vale village";
        const string ValeBackup = "Assets/Scenes/Backups/SampleScene (before the vale village).unity";
        // The camera: the classic isometric diagonal (looking north-west), 40° down, as the concept picture frames the village.
        public const float ValeYaw = -45f, ValePitch = 40f, ValeZoom = 14f;
        /// <summary>Where the 15:00 sun shines toward (degrees, 0 north; VillageDaylight.bearing, which turns it 13° an hour).
        /// The camera stands to the south-east, so the sun is kept on its side all day: in the east at 9:00, the south-south-east
        /// at 15:00, the south-south-west at 18:00. The roofs and walls the camera sees stay lit and their shadows fall away from
        /// it. (At 250 the morning sun stood in the north, behind the houses: the front roofs caught it edge-on and every
        /// dormer threw a long, tile-stepped shadow down them.)</summary>
        public const float ValeSunBearing = 340f;
        static readonly Vector3 ValeRight = Quaternion.Euler(0f, ValeYaw, 0f) * Vector3.right, ValeUp = Quaternion.Euler(0f, ValeYaw, 0f) * Vector3.forward;
        /// <summary>A point of the plan (u right, v up the screen) in the world.</summary>
        static Vector3 VP(float u, float v, float y = 0f) => ValeRight * u + ValeUp * v + Vector3.up * y;
        static Vector2 VW(float u, float v) { Vector3 p = VP(u, v); return new Vector2(p.x, p.z); }
        static Vector2 ToPlan(float x, float z) => new Vector2(x * ValeRight.x + z * ValeRight.z, x * ValeUp.x + z * ValeUp.z);
        static Vector2[] ValePlan(params float[] uv) { var p = new Vector2[uv.Length / 2]; for (int i = 0; i < p.Length; i++) p[i] = VW(uv[i * 2], uv[i * 2 + 1]); return p; }
        static Vector3 Flat3(Vector2 p, float y = 0f) => new Vector3(p.x, y, p.y);
        /// <summary>The world: the ground the village is modelled over, world x and z.</summary>
        static readonly Rect ValeGround = Rect.MinMaxRect(-44f, -42f, 65f, 66f);
        /// <summary>The village itself, left as built; the band between it and the world's edge grows wild woods. Grown to
        /// the north-east for the green's quarter (2026-10-02; it was 66 x 61 m); the old village's bounds are ValeOldCore.</summary>
        static readonly Rect ValeCore = Rect.MinMaxRect(-35f, -33f, 56f, 57f);
        static readonly Rect ValeOldCore = Rect.MinMaxRect(-35f, -33f, 31f, 28f);

        // ---- The levels: raised ground in dry-stone walls. The upland (the spring, the watermill) highest, the west
        // terrace under the west house, the fields' terrace in the north-east, the home's plinth.
        sealed class ValeLevel { public string name; public Vector2[] edge; public float height; }
        static ValeLevel[] valeLevels;
        static ValeLevel[] ValeLevels => valeLevels ??= new[]
        {
            new ValeLevel { name = "Upland", height = 3.1f, edge = ValePlan(-48f, 10.2f, -15.2f, 10.2f, -14.2f, 15f, -13.5f, 36f, -48f, 36f) },
            new ValeLevel { name = "West terrace", height = 1.4f, edge = ValePlan(-21.3f, -2.5f, -7.2f, -2.5f, -6.2f, 1.5f, -7f, 7.5f, -11f, 10.2f, -17.6f, 10.2f, -18.6f, 6f, -21.3f, 3f) },
            new ValeLevel { name = "Field terrace", height = 1.6f, edge = ValePlan(7f, 7.4f, 27f, 7.4f, 31f, 30f, 4f, 30f) },
            new ValeLevel { name = "Home plinth", height = .8f, edge = HomePlinth() },
        };
        // The home's plinth: its footprint and a porch in front (south), square to the world like the house.
        static Vector2[] HomePlinth()
        {
            ValeHouse home = ValeHouses[0];
            Vector2 c = home.At;
            float hx = home.w * .5f + .7f, front = home.d * .5f + 1.7f, back = home.d * .5f + .6f;
            return new[]{ c + new Vector2(-hx, -front), c + new Vector2(hx, -front), c + new Vector2(hx, back), c + new Vector2(-hx, back) };
        }
        // The steps between the levels: where each meets its wall (picture space), the way down (picture space), its width,
        // from and to. The home's steps come down from its porch to the south (ValeStepList).
        static readonly (float u, float v, float du, float dv, float width, float low, float high)[] ValeStepsPlan =
        {
            (-6.4f, 2.9f, .99f, .13f, 2.3f, 0f, 1.4f),      // the square up to the west terrace
            (9f, 7.4f, 0f, -1f, 2.1f, 0f, 1.6f),            // the lane up to the fields
            (-16.3f, 10.2f, 0f, -1f, 1.6f, 1.4f, 3.1f),     // the west terrace up to the upland
        };
        static List<(Vector3 top, Vector3 down, float width, float low, float high)> valeSteps;
        static List<(Vector3 top, Vector3 down, float width, float low, float high)> ValeStepList
        {
            get
            {
                if (valeSteps != null) return valeSteps;
                valeSteps = new List<(Vector3, Vector3, float, float, float)>();
                foreach (var p in ValeStepsPlan) valeSteps.Add((VP(p.u, p.v), Flat3((VW(p.du, p.dv) - VW(0f, 0f)).normalized), p.width, p.low, p.high));
                ValeHouse home = ValeHouses[0];
                valeSteps.Add((Flat3(home.At + new Vector2(home.doorX, -home.d * .5f - 1.7f)), Vector3.back, 2.4f, 0f, .8f));
                return valeSteps;
            }
        }

        static bool InPolygon(Vector2 p, Vector2[] poly)
        {
            bool inside = false;
            for (int i = 0, j = poly.Length - 1; i < poly.Length; j = i++)
                if ((poly[i].y > p.y) != (poly[j].y > p.y) && p.x < (poly[j].x - poly[i].x) * (p.y - poly[i].y) / (poly[j].y - poly[i].y) + poly[i].x) inside = !inside;
            return inside;
        }
        /// <summary>How far in from the world's edge a point is.</summary>
        static float IntoValeGround(float x, float z) => Mathf.Min(Mathf.Min(x - ValeGround.xMin, ValeGround.xMax - x), Mathf.Min(z - ValeGround.yMin, ValeGround.yMax - z));
        /// <summary>The height of the levels at a point (no river): the highest level it is on, 0 elsewhere, easing down to 0
        /// in the last metres before the world's edge so the woods there stand level.</summary>
        static float ValeLevelAt(float x, float z)
        {
            var p = new Vector2(x, z); float h = 0f;
            foreach (ValeLevel level in ValeLevels) if (level.height > h && InPolygon(p, level.edge)) h = level.height;
            return h * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(1f, 7f, IntoValeGround(x, z)));
        }
        /// <summary>The ground's height at a point, the river's channel and pool cut into it.</summary>
        static float ValeHeight(float x, float z)
        {
            float h = ValeLevelAt(x, z);
            float d = FromLine(new Vector2(x, z), ValeRiverLine, out float along);
            // A bed that shelves from a hand's depth at the walls to most of a metre mid-stream, and a bowl under the pool:
            // the water's colour deepens with it.
            float mid = 1f - Mathf.Clamp01(d / ValeRiverWall(along));
            if (d < ValeRiverWall(along)) h = Mathf.Min(h, ValeRiverSurface(along) - .3f - (1f - (1f - mid) * (1f - mid)) * .55f);
            float pool = Vector2.Distance(new Vector2(x, z), ValePoolAt) / (ValePoolRadius + .25f);
            if (pool < 1f) h = Mathf.Min(h, ValeSurface - .35f - (1f - pool * pool) * .75f);
            // The gardens open for the hoe lie dug in ridges and furrows a metre apart (the ground's half-metre grid,
            // every other row down), so they read as worked soil rather than a flat green.
            foreach (Rect garden in new[]{ ValeGardenSE, ValeBedsSW })
                if (garden.Contains(new Vector2(x, z)) && Mathf.RoundToInt((z - garden.yMin) / .5f) % 2 == 1) h -= .07f;
            return h;
        }

        /// <summary>The vale's invisible blockers (the river's rails, a bridge's sides, a house's box, the home's walls, the
        /// well's drum, props' boxes) only stand in the way: feet looking for the ground (villagers and animals,
        /// Solidity.Floor) pass through them. Without it a villager whose stroll crossed a river rail — seven metres tall —
        /// walked on top of it, in the air. What is stood on (the ground, the levels, steps, ramps) is a mesh collider or
        /// RaisedGround and is left alone.</summary>
        static string ValeBlockersOnly(params Transform[] roots)
        {
            int n = 0;
            foreach (Transform r in roots)
                if (r)
                    foreach (Collider c in r.GetComponentsInChildren<Collider>(true))
                    {
                        if (c.isTrigger || c is MeshCollider || c.GetComponent<RaisedGround>() || c.GetComponent<SolidBody>()) continue;
                        c.gameObject.AddComponent<SolidBody>(); n++;
                    }
            return "Blockers: " + n + " colliders only stand in the way (never stood on)";
        }

        /// <summary>A softer picture (Manas: "I want it to look smoother, it looks hard"): the grade's contrast and saturation
        /// brought down (from +20 and +14) and the bloom a little wider and warmer, so light falls off gently instead of
        /// snapping between lit and shaded. (MSAA 4x and high soft shadows are set in Settings/PC_RPAsset.)</summary>
        static string ValeSoftLook()
        {
            var profile = AssetDatabase.LoadAssetAtPath<UnityEngine.Rendering.VolumeProfile>(Root + "/Materials/Storybook daylight.asset");
            if (!profile) return "Look: no Storybook daylight profile";
            // Contrast and saturation a little back up from the first softening (8 and 6 read washed out), still well under
            // the old +20 and +14: storybook colour is rich, not hard.
            if (profile.TryGet(out UnityEngine.Rendering.Universal.ColorAdjustments grade)) { grade.contrast.Override(11f); grade.saturation.Override(11f); }
            if (profile.TryGet(out UnityEngine.Rendering.Universal.Bloom bloom)) { bloom.intensity.Override(.32f); bloom.scatter.Override(.8f); }
            EditorUtility.SetDirty(profile);
            // The light wraps further round what it lights, so lit and shaded sides meet softly (Storybook craft's _Wrap).
            var craft = AssetDatabase.LoadAssetAtPath<Material>(Root + "/Materials/Storybook craft.mat");
            if (craft) { craft.SetFloat("_Wrap", .4f); EditorUtility.SetDirty(craft); }
            // Painted detail (the storybook restyle's third step, 2026-10-01): the hand-modelled props take wood grain, stone and
            // a soft brushed mottle (Textures/Painted), the ground a broad soft mottle only.
            string painted = Root + "/Textures/Painted/";
            void Paint(Material m, float amount, float scale, string wood, string stone, string soft)
            {
                if (!m) return;
                m.SetFloat("_Detail", amount); m.SetFloat("_DetailScale", scale);
                m.SetTexture("_DetailWood", AssetDatabase.LoadAssetAtPath<Texture2D>(painted + wood + ".png"));
                m.SetTexture("_DetailStone", AssetDatabase.LoadAssetAtPath<Texture2D>(painted + stone + ".png"));
                m.SetTexture("_DetailSoft", AssetDatabase.LoadAssetAtPath<Texture2D>(painted + soft + ".png"));
                m.SetVector("_DetailLuma", new Vector4(KitTextureLuma(painted + wood + ".png"), KitTextureLuma(painted + stone + ".png"), KitTextureLuma(painted + soft + ".png"), 0f));
                EditorUtility.SetDirty(m);
            }
            Paint(craft, .55f, .7f, "Painted wood", "Painted stone", "Painted soft");
            // (Stone in its grey: the wide lands' rock faces and scree read as rock, not sand.)
            Paint(AssetDatabase.LoadAssetAtPath<Material>(Root + "/Materials/Meadow weave.mat"), .4f, .22f, "Painted soft", "Painted stone", "Painted soft");
            // The characters and animals (Storybook textured): a soft painted mottle in their own frame and a warmer rim, so
            // they read as painted and stand off the ground as figures in a picture book do.
            int folk = 0;
            Texture2D soft = AssetDatabase.LoadAssetAtPath<Texture2D>(painted + "Painted soft.png");
            foreach (string guid in AssetDatabase.FindAssets("t:Material", new[]{ Root }))
            {
                var m = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(guid));
                if (!m || !m.shader || m.shader.name != "CozyQuest/Storybook textured") continue;
                m.SetFloat("_Painted", .22f); m.SetFloat("_PaintScale", 6f); m.SetTexture("_PaintMap", soft); m.SetFloat("_PaintLuma", KitTextureLuma(painted + "Painted soft.png"));
                m.SetFloat("_Rim", Mathf.Max(m.GetFloat("_Rim"), .26f));
                EditorUtility.SetDirty(m); folk++;
            }
            // The tilt-shift (TiltShiftFeature) on the PC renderer, once.
            string tilt = "no renderer";
            var renderer = AssetDatabase.LoadAssetAtPath<UnityEngine.Rendering.Universal.UniversalRendererData>("Assets/Settings/PC_Renderer.asset");
            if (renderer)
            {
                Material blur = ShaderMaterial("Tilt shift", "CozyQuest/Tilt shift");
                TiltShiftFeature feature = null;
                foreach (var f in renderer.rendererFeatures) if (f is TiltShiftFeature t) feature = t;
                if (!feature)
                {
                    feature = ScriptableObject.CreateInstance<TiltShiftFeature>(); feature.name = "Tilt shift";
                    AssetDatabase.AddObjectToAsset(feature, renderer);
                    renderer.rendererFeatures.Add(feature);
                    // The renderer keeps the features' file ids beside the list; a feature missing from it is lost on load.
                    if (AssetDatabase.TryGetGUIDAndLocalFileIdentifier(feature, out string _, out long id))
                    {
                        var map = typeof(UnityEngine.Rendering.Universal.ScriptableRendererData).GetField("m_RendererFeatureMap", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                        if (map?.GetValue(renderer) is List<long> ids) ids.Add(id);
                    }
                }
                feature.material = blur; feature.SetActive(true);
                EditorUtility.SetDirty(feature); EditorUtility.SetDirty(renderer); AssetDatabase.SaveAssets();
                tilt = "tilt-shift on";
            }
            return "Look: contrast 11, saturation 11, bloom .32, wrap .4, painted detail on the props and the ground, a painted mottle and a warm rim on " + folk + " character and animal materials, a warm fill (VillageDaylight.fill), " + tilt;
        }

        [MenuItem("CozyQuest/Build the vale village (new map)")]
        public static void ValeVillageMenu()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            void Fail(string why) { File.WriteAllText("Library/CozyQuestVale.result", "FAIL: " + why + "\n"); Debug.LogError("CozyQuest: " + why); }
            Scene scene = SceneManager.GetActiveScene();
            if (scene.path != "Assets/Scenes/SampleScene.unity") scene = EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity");
            parent = GameObject.Find("Willowmere Village")?.transform;
            if (!parent) { Fail("no village in the scene"); return; }
            if (!AssetDatabase.IsValidFolder("Assets/Scenes/Backups")) AssetDatabase.CreateFolder("Assets/Scenes", "Backups");
            if (!File.Exists(ValeBackup)) { EditorSceneManager.SaveScene(scene); AssetDatabase.CopyAsset(scene.path, ValeBackup); }
            LoadPalette();
            if (!palette.ContainsKey(CraftMat)) CraftMaterials();
            foreach (string name in new[]{ "Meadow weave", "Grass", "Grass light", "Moss", FoliageMat, CraftMat })
                if (!palette.ContainsKey(name) || !palette[name]) palette[name] = AssetDatabase.LoadAssetAtPath<Material>(Root + "/Materials/" + name + ".mat");
            valeLevels = null; valeRiverLine = null; valeSteps = null; valeFallAlong = -1f; valeLanes = null; natureMeshes.Clear();
            valeTaken.Clear(); valeMoved.Clear(); valePlaced.Clear(); valeHouses = null;
            var report = new StringBuilder();
            var player = Object.FindAnyObjectByType<VillagePlayer>();
            var belt = player ? player.GetComponent<PlayerToolbelt>() : null;
            MeadowFarming field = belt && belt.field ? belt.field : Object.FindAnyObjectByType<MeadowFarming>();
            try
            {
                report.AppendLine(ClearForVale());
                Transform root = FreshArt(parent, ValeGroup);
                var keep = new List<Bounds>();
                report.AppendLine(BuildValeGround(root, field));
                report.AppendLine(BuildValeWalls(root));
                report.AppendLine(BuildValeSteps(root, keep));
                report.AppendLine(BuildValeRiver(root, keep));
                report.AppendLine(BuildValeHouses(root, keep));
                report.AppendLine(BuildValeSquare(root, keep));
                report.AppendLine(BuildValeDressing(root, keep, field));
                report.AppendLine(BuildValeMarket(root, keep, player));
                report.AppendLine(BuildValeQuarter(root, keep));
                report.AppendLine(ValeLanesUnderHouses());
                report.AppendLine(BuildValeNature(root, keep));
                report.AppendLine(RebindValePlay(root, player, field, keep));
                report.AppendLine(StorybookWildKit(Object.FindAnyObjectByType<WorldStreamer>()?.kit));
                report.AppendLine(ValeBlockersOnly(root, GameObject.Find("Village details")?.transform));
                report.AppendLine(ValeSoftLook());
            }
            catch (System.Exception e) { Fail(e.ToString()); return; }
            EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene); AssetDatabase.SaveAssets();
            // What stands at body height is solid (props, walls), and the scene is saved again.
            string solid = MakeSolid();
            report.AppendLine("Solid: " + solid.Substring(0, Mathf.Min(solid.Length, 400)));
            // The people's paths go round what is solid, so they are laid once it is.
            try
            {
                report.AppendLine(BuildValeFolk(parent.Find(ValeGroup), player));
                report.AppendLine(BuildValeMonsters(parent.Find(ValeGroup)));
                report.AppendLine(InstallCombat(player));
                report.AppendLine(InstallClaims());
                report.AppendLine(ValeAnimals(player));
            }
            catch (System.Exception e) { Fail(e.ToString()); return; }
            EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
            File.WriteAllText("Library/CozyQuestVale.txt", report.ToString());
            File.WriteAllText("Library/CozyQuestVale.result", "PASS: " + report + "\n");
            Debug.Log("CozyQuest: the vale village is built.\n" + report);
        }

        // ---- Anything the start map had drawn goes (whether the map was cleared first or not); a second run replaces the
        // village it built before. What plays stays.
        static string ClearForVale()
        {
            int gone = 0;
            foreach (string name in new[]
            {
                TownGroup, "Village river", "Reference village landscape", "Village details", "Stone lanes", "Timber cottage", "Cottage interior",
                "Kitchen garden", "Forest and meadow", "Old forest mine", "Ground cover", "Meadow grass", "Leafy bushes", "Fallen leaves", "Golden hour",
                "Meadow flower ribbons", HomesteadGroup, "Village pond", "Meadow rocks", "Village life", "Drinking water", SolidGroup, "Environment areas",
            })
            {
                Transform stale = parent.Find(name);
                if (stale) { Object.DestroyImmediate(stale.gameObject); gone++; }
            }
            Transform landscape = parent.Find("Landscape");
            if (landscape)
                foreach (Transform child in landscape)
                    foreach (Renderer r in child.GetComponentsInChildren<Renderer>(true)) r.enabled = false;
            return "Cleared " + gone + " groups of the old start map";
        }

        // ---- The ground: one mesh over the whole world at half a metre, coloured by what it is — meadow in the village's
        // own tones, worn earth along the lanes, mossy at the foot of the walls, damp down the river's channel, bare soil in
        // the gardens — and a carpet of blades over the grass.
        static string BuildValeGround(Transform root, MeadowFarming field)
        {
            Transform group = Node("Ground", Vector3.zero, root);
            const float step = .5f;
            int nx = Mathf.RoundToInt(ValeGround.width / step), nz = Mathf.RoundToInt(ValeGround.height / step);
            int pieces = 0;
            for (int px = 0; px < 2; px++)
                for (int pz = 0; pz < 2; pz++)
                {
                    int x0 = px * nx / 2, x1 = (px + 1) * nx / 2, z0 = pz * nz / 2, z1 = (pz + 1) * nz / 2;
                    var s = new Sculpt();
                    var ids = new int[x1 - x0 + 1, z1 - z0 + 1];
                    for (int i = x0; i <= x1; i++)
                        for (int k = z0; k <= z1; k++)
                        {
                            float x = ValeGround.xMin + i * step, z = ValeGround.yMin + k * step;
                            float y = ValeHeight(x, z);
                            ids[i - x0, k - z0] = s.Point(new Vector3(x, y, z), ValeGroundTone(x, z, y));
                        }
                    for (int i = 0; i < x1 - x0; i++)
                        for (int k = 0; k < z1 - z0; k++) s.Quad(ids[i, k], ids[i, k + 1], ids[i + 1, k + 1], ids[i + 1, k]);
                    string id = "Vale ground " + (pieces + 1);
                    var go = NoShadow(MeshObject(id, SaveMesh(id, s.Build(id)), Vector3.zero, Vector3.one, "Meadow weave", group));
                    go.GetComponent<MeshRenderer>().receiveShadows = true;
                    pieces++;
                }
            var rng = new System.Random(9101);
            var blades = new List<Vector3>[3]; var tris = new List<int>[3];
            for (int i = 0; i < 3; i++) { blades[i] = new List<Vector3>(); tris[i] = new List<int>(); }
            int count = 0;
            for (int i = 0; i < 30000; i++)
            {
                float x = Range(rng, ValeGround.xMin + 1f, ValeGround.xMax - 1f), z = Range(rng, ValeGround.yMin + 1f, ValeGround.yMax - 1f);
                if (!ValeGrassy(x, z)) continue;
                int shade = rng.Next(3);
                GroundBlades(blades[shade], tris[shade], new Vector3(x, ValeHeight(x, z), z), Range(rng, 0f, 360f), .14f + Range(rng, 0f, .2f), rng);
                count++;
            }
            string[] shades = { "Grass", "Grass light", "Moss" };
            var carpets = new List<MeshFilter>();
            for (int i = 0; i < 3; i++)
            {
                if (!palette.ContainsKey(shades[i]) || !palette[shades[i]]) palette[shades[i]] = AssetDatabase.LoadAssetAtPath<Material>(Root + "/Materials/" + shades[i] + ".mat");
                GameObject carpet = NoShadow(MeshObject("Ground grass", SaveMesh("Vale grass " + shades[i], MeshFrom(blades[i], tris[i])), Vector3.zero, Vector3.one, shades[i], group));
                carpets.Add(carpet.GetComponent<MeshFilter>());
            }
            if (field) { field.grassCarpets = carpets.ToArray(); field.tufts = new Transform[0]; EditorUtility.SetDirty(field); }
            return "Ground: " + ValeGround.width + " x " + ValeGround.height + " m in " + pieces + " pieces, " + count + " tufts of grass";
        }
        /// <summary>The ground's colour at a point (sRGB).</summary>
        static Color ValeGroundTone(float x, float z, float y)
        {
            Color c = MeadowTone(x, z);
            // Lusher than the meadow beyond, as a storybook village's green is (the restyle, 2026-10-01): a fresh green in
            // broad patches, lighter and darker.
            float patch = Mathf.PerlinNoise(x * .11f + 3.1f, z * .11f + 7.7f);
            c = Mix(c, Mix(Hex("4E8834"), Hex("86AE48"), patch), .32f);
            if (y > .3f) c = Mix(c, ArtPalette.GrassSun, .12f);
            float lane = ValeLaneDistance(x, z);
            // Beaten earth under the flagstones, fading out close round them (wider halos read as a yellow smear round
            // every lane).
            if (lane < .45f) c = Mix(c, Mix(ArtPalette.EarthWorn, ArtPalette.EarthPath, Mathf.PerlinNoise(x * .9f, z * .9f) * .6f), Mathf.SmoothStep(.45f, -.15f, lane) * .7f);
            float wall = ValeWallDistance(x, z);
            if (wall < .8f) c = Mix(c, Mix(ArtPalette.GrassMoss, ArtPalette.EarthDamp, .4f), Mathf.SmoothStep(.8f, .05f, wall) * .45f);
            if (y < -.2f) c = Mix(ArtPalette.EarthDamp, Hex("3A4234"), Mathf.InverseLerp(-.2f, -1.4f, y));
            // Gravel under the water, warm at the edges and darker mid-stream, for the water to colour.
            float bed = Mathf.Min(FromLine(new Vector2(x, z), ValeRiverLine, out float along) - ValeRiverWall(along),
                Vector2.Distance(new Vector2(x, z), ValePoolAt) - ValePoolRadius - .25f);
            if (bed < 0f) c = Mix(Mix(Hex("B3A784"), Hex("8E9478"), Mathf.PerlinNoise(x * 1.7f, z * 1.7f)), Hex("5F6A58"), Mathf.Clamp01(-bed / 1.4f));
            float soil = ValeFieldDistance(x, z);
            if (soil < .5f) c = Mix(c, Mix(ArtPalette.Soil, ArtPalette.EarthWorn, .4f), Mathf.SmoothStep(.5f, -.2f, soil) * .85f);
            // The dug gardens: dark soil, the furrows darker still and the ridges catching the light.
            foreach (Rect garden in new[]{ ValeGardenSE, ValeBedsSW })
                if (garden.Contains(new Vector2(x, z)))
                {
                    bool furrow = Mathf.RoundToInt((z - garden.yMin) / .5f) % 2 == 1;
                    Color dug = Mix(ArtPalette.Soil, ArtPalette.EarthDamp, Mathf.PerlinNoise(x * 1.3f, z * 1.3f) * .5f);
                    c = furrow ? Shade(dug, .78f) : Mix(dug, ArtPalette.EarthWorn, .25f);
                }
            return c;
        }
        /// <summary>Whether blades of grass grow at a point.</summary>
        static bool ValeGrassy(float x, float z)
        {
            if (ValeLaneDistance(x, z) < .2f || ValeFieldDistance(x, z) < .15f) return false;
            if (FromLine(new Vector2(x, z), ValeRiverLine, out float along) < ValeRiverWall(along) + .2f || Vector2.Distance(new Vector2(x, z), ValePoolAt) < ValePoolRadius + .6f) return false;
            if (ValeUnderHouse(x, z, .3f)) return false;
            return IntoValeGround(x, z) > .5f;
        }
        /// <summary>How far a point is from the nearest wall of a level (for moss at their feet).</summary>
        static float ValeWallDistance(float x, float z)
        {
            var p = new Vector2(x, z); float best = float.MaxValue;
            foreach (ValeLevel level in ValeLevels)
                for (int i = 0; i < level.edge.Length; i++)
                {
                    Vector2 a = level.edge[i], ab = level.edge[(i + 1) % level.edge.Length] - a;
                    float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(ab.sqrMagnitude, 1e-5f));
                    best = Mathf.Min(best, Vector2.Distance(p, a + ab * t));
                }
            return best;
        }

        // ---- Stone walls where a level stands above the ground beside it (fieldstone with capstones, VillageBuilder.ValeStone.cs):
        // from the lower ground up to the top; the nature kit's grass along their foot and hanging over their capstones, ferns,
        // flowers and rocks at their feet here and there. Steps break through them.
        static string BuildValeWalls(Transform root)
        {
            var rng = new System.Random(9151); var footRocks = new List<Facet>();
            var wallPlants = new List<(string model, float scale, Vector3 at, float yaw, float tilt)>();
            int runs = 0, pieces = 0;
            foreach (ValeLevel level in ValeLevels)
            {
                var face = new List<Facet>();
                Vector2[] e = level.edge;
                for (int i = 0; i < e.Length; i++)
                {
                    Vector2 a = e[i], b = e[(i + 1) % e.Length];
                    int spans = Mathf.Max(1, Mathf.CeilToInt(Vector2.Distance(a, b) / 1.5f));
                    for (int k = 0; k < spans; k++)
                    {
                        Vector2 p = Vector2.Lerp(a, b, k / (float)spans), q = Vector2.Lerp(a, b, (k + 1) / (float)spans), mid = (p + q) * .5f;
                        Vector2 dir = (q - p).normalized, outward = new Vector2(dir.y, -dir.x);
                        if (InPolygon(mid + outward * .3f, e)) outward = -outward;
                        Vector2 inner = mid - outward * .3f, outer = mid + outward * .5f;
                        float top = ValeLevelAt(inner.x, inner.y), low = ValeHeight(outer.x, outer.y);
                        // Where a higher level runs on outside, the river's own walls take over, or steps come through.
                        if (top - low < .25f || low < -.3f || ValeOnSteps(mid, .1f)) continue;
                        // Half a metre out and most of a metre deep: the ground's half-metre grid runs across the edges and
                        // slopes the grass down up to .7 m beyond them, which buried a face set at the edge (it showed as a
                        // band of grass); out here the face stands clear and its top covers that slope.
                        pieces += CliffRun(face, p, q, low - .12f, top + .03f, outward, rng, true, .85f, 1.25f, .5f);
                        runs++;
                        // Breaks in the line: now and then a fern or a rock at the foot.
                        Vector2 foot2 = mid + dir * Range(rng, -.5f, .5f) + outward * Range(rng, .7f, 1f);
                        double roll = rng.NextDouble();
                        if (!ValeOnSteps(foot2, .4f) && ValeLaneDistance(foot2.x, foot2.y) > .3f)
                        {
                            if (roll < .16) Boulder(footRocks, roll < .06 ? ValeBoulderShapes : ValeSmallRockShapes, Flat3(foot2, ValeHeight(foot2.x, foot2.y)), Range(rng, .55f, .95f), Range(rng, 0f, 360f), rng);
                            else if (roll < .5) wallPlants.Add((roll < .36 ? "Fern_1" : "Flower_3_Group", roll < .36 ? .12f : .26f, Flat3(foot2, ValeHeight(foot2.x, foot2.y) - .02f), Range(rng, 0f, 360f), 0f));
                        }
                        // The nature kit's grass along the wall's foot (so it grows out of the ground, not stands on it), and
                        // hanging over its capstones here and there.
                        for (float t = .15f; t < 1f; t += .35f)
                        {
                            Vector2 at = Vector2.Lerp(p, q, t + Range(rng, -.1f, .1f)) + outward * Range(rng, .45f, .62f);
                            if (ValeOnSteps(at, .3f) || ValeLaneDistance(at.x, at.y) < .25f || rng.NextDouble() < .25) continue;
                            wallPlants.Add((rng.NextDouble() < .6 ? "Grass_Common_Short" : "Grass_Wispy_Short", Range(rng, .34f, .46f), Flat3(at, ValeHeight(at.x, at.y) - .03f), Range(rng, 0f, 360f), 0f));
                        }
                        if (rng.NextDouble() < .55)
                        {
                            Vector2 at = mid + dir * Range(rng, -.5f, .5f) + outward * .5f;
                            wallPlants.Add(("Grass_Wispy_Short", Range(rng, .4f, .5f), Flat3(at, top + .02f), Mathf.Atan2(outward.x, outward.y) * Mathf.Rad2Deg, 28f));
                        }
                    }
                }
                ValeRock(level.name + " rock face", face, root, 9160 + runs);
            }
            KitScatter("Wall plants", wallPlants, root);
            ValeRock("Stones at the wall feet", footRocks, root, 9171, true);
            // What the wanderer walks on up there: each level's top, and its sides straight down to below the ground.
            Transform solids = Node("Raised ground", Vector3.zero, root);
            foreach (ValeLevel level in ValeLevels)
            {
                var node = Node(level.name + " ground", Vector3.zero, solids);
                node.gameObject.AddComponent<MeshCollider>().sharedMesh = SaveMesh("Vale " + level.name + " solid", ValeLevelSolid(level));
                node.gameObject.AddComponent<RaisedGround>();
            }
            return "Walls: " + runs + " runs of rock face (" + pieces + " stretches of painted stone) round " + ValeLevels.Length + " levels";
        }
        // A level as something to stand on: its top on a half-metre grid (following its ease at the world's edge), and a
        // skirt down every side, its channel and pool cut out.
        static Mesh ValeLevelSolid(ValeLevel level)
        {
            var min = new Vector2(float.MaxValue, float.MaxValue); var max = -min;
            foreach (Vector2 p in level.edge) { min = Vector2.Min(min, p); max = Vector2.Max(max, p); }
            min = Vector2.Max(min, ValeGround.min); max = Vector2.Min(max, ValeGround.max);
            const float step = .5f;
            int nx = Mathf.CeilToInt((max.x - min.x) / step), nz = Mathf.CeilToInt((max.y - min.y) / step);
            var inside = new bool[nx, nz]; var top = new float[nx, nz];
            for (int i = 0; i < nx; i++) for (int k = 0; k < nz; k++)
            {
                var c = new Vector2(min.x + (i + .5f) * step, min.y + (k + .5f) * step);
                top[i, k] = ValeLevelAt(c.x, c.y);
                inside[i, k] = InPolygon(c, level.edge) && top[i, k] >= level.height * .2f && top[i, k] <= level.height + .01f && ValeHeight(c.x, c.y) > top[i, k] - .05f;
            }
            var v = new List<Vector3>(); var t = new List<int>();
            void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d) { int n = v.Count; v.Add(a); v.Add(b); v.Add(c); v.Add(d); t.AddRange(new[]{ n, n + 1, n + 2, n, n + 2, n + 3 }); }
            for (int i = 0; i < nx; i++) for (int k = 0; k < nz; k++)
            {
                if (!inside[i, k]) continue;
                float x0 = min.x + i * step, z0 = min.y + k * step, x1 = x0 + step, z1 = z0 + step, h = top[i, k];
                Quad(new Vector3(x0, h, z0), new Vector3(x0, h, z1), new Vector3(x1, h, z1), new Vector3(x1, h, z0));
                if (i == 0 || !inside[i - 1, k]) Quad(new Vector3(x0, -.3f, z0), new Vector3(x0, -.3f, z1), new Vector3(x0, h, z1), new Vector3(x0, h, z0));
                if (i == nx - 1 || !inside[i + 1, k]) Quad(new Vector3(x1, -.3f, z1), new Vector3(x1, -.3f, z0), new Vector3(x1, h, z0), new Vector3(x1, h, z1));
                if (k == 0 || !inside[i, k - 1]) Quad(new Vector3(x1, -.3f, z0), new Vector3(x0, -.3f, z0), new Vector3(x0, h, z0), new Vector3(x1, h, z0));
                if (k == nz - 1 || !inside[i, k + 1]) Quad(new Vector3(x0, -.3f, z1), new Vector3(x1, -.3f, z1), new Vector3(x1, h, z1), new Vector3(x0, h, z1));
            }
            var mesh = new Mesh { name = "Vale " + level.name + " solid", indexFormat = IndexFormat.UInt32 };
            mesh.SetVertices(v); mesh.SetTriangles(t, 0); mesh.RecalculateNormals(); mesh.RecalculateBounds();
            return mesh;
        }

        // ---- Stone steps up through a wall: fitted treads on laid stone, stones heaped along their open sides, a ramp under
        // them that the wanderer walks up, and a landing at the top.
        static void ValeStep(int index, out Vector3 foot, out Vector3 top, out Vector3 down, out float width, out int treads)
        {
            var p = ValeStepList[index];
            down = p.down; width = p.width;
            treads = Mathf.Max(2, Mathf.CeilToInt((p.high - p.low) / .27f));
            float run = treads * .42f;
            top = new Vector3(p.top.x, p.high, p.top.z); foot = new Vector3(p.top.x, p.low, p.top.z) + down * run;
        }
        static bool ValeOnSteps(Vector2 p, float margin)
        {
            for (int i = 0; i < ValeStepList.Count; i++)
            {
                ValeStep(i, out Vector3 foot, out Vector3 top, out Vector3 down, out float width, out _);
                Vector2 t = new Vector2(top.x, top.z), dir = new Vector2(down.x, down.z), rel = p - t;
                float along = Vector2.Dot(rel, dir), side = Mathf.Abs(Vector2.Dot(rel, new Vector2(dir.y, -dir.x)));
                if (along > -.8f - margin && along < Vector2.Distance(new Vector2(foot.x, foot.z), t) + margin && side < width * .5f + .35f + margin) return true;
            }
            return false;
        }
        static string BuildValeSteps(Transform root, List<Bounds> keep)
        {
            Transform group = Node("Stone steps", Vector3.zero, root);
            var rng = new System.Random(9203); var stepRocks = new List<Facet>();
            var flights = new List<CombineInstance>();
            // How big the kit's stairs are, and whether they climb towards -z (to be turned round).
            Mesh probe = CraftKitMesh("probe", MedievalModels, "Stairs_Exterior_Straight", Matrix4x4.identity);
            Vector3 stairSize = probe.bounds.size;
            float frontY = 0f, backY = 0f; int front = 0, back = 0;
            foreach (Vector3 v in probe.vertices) { if (v.z > probe.bounds.center.z) { backY += v.y; back++; } else { frontY += v.y; front++; } }
            bool stairClimbsBack = front > 0 && back > 0 && frontY / front > backY / back;
            Object.DestroyImmediate(probe);
            for (int i = 0; i < ValeStepList.Count; i++)
            {
                ValeStep(i, out Vector3 foot, out Vector3 top, out Vector3 down, out float width, out int treads);
                Vector3 up = -down; float run = Vector3.Distance(new Vector3(foot.x, 0f, foot.z), new Vector3(top.x, 0f, top.z));
                Quaternion turn = Quaternion.LookRotation(up);
                // The Medieval Village MegaKit's stone stairs (VillageBuilder.CraftKit.cs), stretched to the flight: as wide,
                // as high and as long, climbing the way it climbs.
                Matrix4x4 place = Matrix4x4.TRS(new Vector3((foot.x + top.x) * .5f, foot.y - .02f, (foot.z + top.z) * .5f), turn, Vector3.one)
                    * Matrix4x4.Scale(new Vector3((width + .3f) / stairSize.x, (top.y - foot.y + .04f) / stairSize.y, (run + .3f) / stairSize.z))
                    * Matrix4x4.Rotate(Quaternion.Euler(0f, stairClimbsBack ? 180f : 0f, 0f));
                flights.Add(new CombineInstance { mesh = CraftKitMesh("Vale stairs " + i, MedievalModels, "Stairs_Exterior_Straight", place), transform = Matrix4x4.identity });
                // A rock or two at each side, in place of a row of little stones up it.
                Vector3 side = Vector3.Cross(Vector3.up, up);
                foreach (float sign in new[]{ -1f, 1f })
                    foreach (float along in treads >= 4 ? new[]{ .12f, .62f } : new[]{ .2f })
                    {
                        Vector3 at = new Vector3(foot.x, 0f, foot.z) + up * (run * along) + side * sign * (width * .5f + .42f);
                        at.y = Mathf.Lerp(foot.y, top.y, along);
                        // None where it would close the way past the stairs' foot (the upland's flight comes down between the
                        // west house and the pool, Manas 2026-10-01: the folk could not get by).
                        if (ValeUnderHouse(at.x, at.z, 1.1f) || Vector2.Distance(new Vector2(at.x, at.z), ValePoolAt) < ValePoolRadius + 1.4f) continue;
                        Boulder(stepRocks, along < .3f ? ValeBoulderShapes : ValeSmallRockShapes, at, Range(rng, .6f, .85f), Range(rng, 0f, 360f), rng);
                    }
                Vector3 low = foot + Vector3.up * (top.y - foot.y) * .5f / treads, high = top - up * run * .5f / treads;
                Vector3 slope = high - low;
                var ramp = Node("Steps ramp", (low + high) * .5f, group);
                ramp.rotation = Quaternion.LookRotation(slope.normalized, Vector3.up);
                var box = ramp.gameObject.AddComponent<BoxCollider>(); box.size = new Vector3(width + .2f, .6f, slope.magnitude); box.center = new Vector3(0f, -.3f, 0f);
                ramp.gameObject.AddComponent<RaisedGround>();
                var landing = Node("Steps landing", top + up * .35f - Vector3.up * .3f, group);
                landing.rotation = turn;
                landing.gameObject.AddComponent<BoxCollider>().size = new Vector3(width + .6f, .6f, 1f);
                landing.gameObject.AddComponent<RaisedGround>();
                var b = new Bounds((foot + top) * .5f, Vector3.zero);
                foreach (Vector3 c in new[]{ foot, top }) foreach (float sign in new[]{ -1f, 1f }) b.Encapsulate(c + side * sign * (width * .5f + .6f));
                b.size = new Vector3(b.size.x, 6f, b.size.z);
                keep.Add(b);
            }
            var stairs = new Mesh { name = "Vale steps", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            stairs.CombineMeshes(flights.ToArray(), true, true);
            foreach (CombineInstance c in flights) Object.DestroyImmediate(c.mesh);
            MeshObject("Stone steps", SaveMesh("Vale steps", stairs), Vector3.zero, Vector3.one, CraftMat, group);
            ValeRock("Boulders beside the stairs", stepRocks, group, 9204, true);
            return "Steps: " + ValeStepList.Count + " flights";
        }
    }
}
