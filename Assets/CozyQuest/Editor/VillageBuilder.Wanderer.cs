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
    // The wanderer: a hand-modelled body about five heads tall whose clothes are swapped part by part, the wardrobe of
    // things to wear, and the tools that ride on the body while they sit in the quick slots. The shirt and the trousers
    // are skinned: one mesh each, bending at the shoulders, elbows, waist, hips and knees with the parts the rig moves.
    // The head and what is worn on it, the hands, the shoes and the bag are rigid.
    public static partial class VillageBuilder
    {
        const string WardrobeFolder = Root + "/Wardrobe";
        // Proportions in model space: feet on y 0, facing +z, x to the right, in metres.
        const float ShoulderX = .215f, ShoulderY = 1.33f, ElbowY = 1.02f, PalmY = .655f, HipY = .88f, LegAxis = .095f, KneeY = .47f;
        // Every part is a box the rig and the play check read: arm lengths come from the sleeve's and forearm's scales, the
        // hip hinge from the top of the thigh (Boot), and the check probes them as solids. The arms hang straight down in
        // the bind pose, so the rig's rest rotations are all identity.
        static readonly Vector3 TunicAt = new Vector3(0, 1.14f, 0), TunicScale = new Vector3(.38f, .52f, .25f);
        static readonly Vector3 SleeveAt = new Vector3(ShoulderX, (ShoulderY + ElbowY) * .5f, 0), SleeveScale = new Vector3(.13f, ShoulderY - ElbowY, .135f);
        static readonly Vector3 ForearmAt = new Vector3(ShoulderX, ElbowY - .15f, 0), ForearmScale = new Vector3(.11f, .3f, .115f);
        static readonly Vector3 HandAt = new Vector3(ShoulderX, PalmY, 0);
        const float HandSize = .15f;
        static readonly Vector3 BootAt = new Vector3(LegAxis, (HipY + KneeY) * .5f, 0), BootScale = new Vector3(.17f, HipY - KneeY, .19f);
        static readonly Vector3 HipsAt = new Vector3(0, .93f, 0);
        static readonly Vector3 SatchelAt = new Vector3(0, 1.12f, -.2f), SatchelScale = new Vector3(.36f, .38f, .19f);
        // The head, hats and face items are modelled at the size below and drawn at HeadScale, the chin at 1.425 m.
        static readonly Vector3 HeadAt = new Vector3(0, 1.59f, 0);
        const float HeadScale = .7f;
        static readonly Vector3 HeadRadius = new Vector3(.232f, .236f, .222f), HeadCentre = new Vector3(0, .005f, 0);
        // Bags were drawn on an older, rounder body; this carries them onto the back of this one.
        static readonly Matrix4x4 OnBack = Matrix4x4.Translate(new Vector3(0, 1.13f, -.112f)) * Matrix4x4.Scale(Vector3.one * .82f) * Matrix4x4.Translate(new Vector3(0, -1f, .196f));
        // The torso as rings from the seat to the neck: height, half width, half depth, and how far forward the ring's
        // middle sits (the chest). Each ring is a soft square (TorsoSquare), not a barrel.
        static readonly Vector4[] Torso =
        {
            new Vector4(.86f, .166f, .116f, 0f), new Vector4(.95f, .158f, .112f, 0f), new Vector4(1.02f, .154f, .111f, .003f),
            new Vector4(1.1f, .157f, .114f, .008f), new Vector4(1.18f, .163f, .12f, .013f), new Vector4(1.25f, .167f, .124f, .016f),
            new Vector4(1.3f, .166f, .12f, .012f), new Vector4(1.34f, .158f, .108f, .006f), new Vector4(1.37f, .138f, .095f, .001f),
            new Vector4(1.39f, .112f, .082f, -.004f), new Vector4(1.402f, .07f, .064f, -.008f),
        };
        const float TorsoSquare = 2.25f;
        // The bones every skinned garment is weighted to, in this order: left before right for each pair.
        static readonly string[] BodyBones = { "Tunic", "Hips", "Head", "Sleeve", "Sleeve", "Forearm", "Forearm", "Boot", "Boot", "Shin", "Shin" };
        const int BTunic = 0, BHips = 1, BHead = 2, BSleeve = 3, BForearm = 5, BThigh = 7, BShin = 9;
        static float BoneSide(int bone) => bone < BSleeve ? 0f : (bone - BSleeve) % 2 == 0 ? -1f : 1f;
        static Vector2 V(float x, float y) => new Vector2(x, y);
        static Matrix4x4 Fit(Vector3 at, Vector3 scale) => Matrix4x4.Scale(new Vector3(1f / scale.x, 1f / scale.y, 1f / scale.z)) * Matrix4x4.Translate(-at);
        static bool Odd(float angle, int sides) => Mathf.RoundToInt(angle * sides / (Mathf.PI * 2f)) % 2 == 1;
        static float Ramp(float from, float to, float v) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(from, to, v));

        [MenuItem("CozyQuest/Rebuild wanderer and wardrobe")]
        public static void RebuildWanderer()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            Scene scene = SceneManager.GetActiveScene();
            if (scene.path != "Assets/Scenes/SampleScene.unity") scene = EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity");
            parent = GameObject.Find("Willowmere Village")?.transform;
            var player = Object.FindAnyObjectByType<VillagePlayer>();
            var hud = Object.FindAnyObjectByType<VillageHud>();
            if (!parent || !player || !hud) { Build(); return; }
            LoadPalette();
            BuildWandererModel(player, BuildWardrobeCatalog());
            BuildTools(player);
            PortraitLayer(player);
            BakeUiSprites();
            BakeIcons();
            BuildHudLayout(hud, player);
            BuildWindows(hud, player);
            BuildGroundItems();
            InstallCrops(player, hud);
            InstallTime(player, hud);
            InstallCraft(player, hud);
            InstallFurniture(player, hud);
            InstallMap(player, hud);
            InstallWildlife(player);
            InstallCharacters(player);
            InstallWorld(player);
            EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene); AssetDatabase.SaveAssets();
            File.WriteAllText("Library/CozyQuestWanderer.result", "PASS: Wanderer, wardrobe and HUD rebuilt.\n");
            Debug.Log("CozyQuest: Wanderer and wardrobe rebuilt. Press C in play for the wardrobe.");
        }

        // ---- The body. Parts keep their old names, which the rig, the wardrobe and the play check look for.
        static void BuildWandererModel(VillagePlayer player, WardrobeCatalog catalog)
        {
            Transform m = player.model;
            Transform grip = m.Find(VillageWalkAnimation.GripName);
            var stale = new List<GameObject>();
            foreach (Transform part in m) if (part != grip) stale.Add(part.gameObject);
            foreach (GameObject part in stale) Object.DestroyImmediate(part);
            GameObject Part(string name, Mesh mesh, Vector3 at, Vector3 scale, Transform under = null) => MeshObject(name, mesh, at, scale, CraftMat, under ? under : m);
            // A bone: a part the rig moves that draws nothing of its own; the skinned clothes bend with it.
            Transform Bone(string name, Vector3 at, Vector3 scale) { Transform t = Node(name, at, m); t.localScale = scale; return t; }
            GameObject Skinned(string name, Vector3 at, Vector3 scale)
            {
                var go = new GameObject(name, typeof(SkinnedMeshRenderer));
                go.transform.SetParent(m, false); go.transform.localPosition = at; go.transform.localScale = scale;
                return go;
            }

            GameObject tunic = Skinned("Tunic", TunicAt, TunicScale);
            Part("Head", SaveMesh("Wanderer head", HeadMesh()), HeadAt, Vector3.one * HeadScale);
            foreach (string worn in new[]{ "Head hat", "Head glasses", "Head mouth", "Head mask" }) Part(worn, null, HeadAt, Vector3.one * HeadScale);
            GameObject hips = Skinned("Hips", HipsAt, Vector3.one);
            foreach (float side in new[]{ -1f, 1f })
            {
                Bone("Boot", new Vector3(side * BootAt.x, BootAt.y, BootAt.z), new Vector3(side * BootScale.x, BootScale.y, BootScale.z));
                Transform shin = Bone("Shin", new Vector3(side * LegAxis, KneeY, 0), new Vector3(side, 1f, 1f));
                Part("Shoe", null, Vector3.zero, Vector3.one, shin);
            }
            Part("Satchel", null, SatchelAt, SatchelScale);
            Part("Bag strap", null, Vector3.zero, Vector3.one);
            foreach (float side in new[]{ -1f, 1f })
            {
                Bone("Sleeve", new Vector3(side * SleeveAt.x, SleeveAt.y, SleeveAt.z), SleeveScale);
                Bone("Forearm", new Vector3(side * ForearmAt.x, ForearmAt.y, ForearmAt.z), ForearmScale);
                Part("Hand", null, new Vector3(side * HandAt.x, HandAt.y, HandAt.z), new Vector3(side * HandSize, HandSize, HandSize));
            }
            // Both garments are weighted to the same bones, in BodyBones' order.
            var bones = new Transform[BodyBones.Length];
            for (int i = 0; i < bones.Length; i++)
                foreach (Transform part in m)
                    if (part.name == BodyBones[i] && (BoneSide(i) == 0f || Mathf.Sign(part.localPosition.x) == BoneSide(i))) bones[i] = part;
            foreach (GameObject garment in new[]{ tunic, hips })
            {
                var skin = garment.GetComponent<SkinnedMeshRenderer>();
                skin.bones = bones; skin.rootBone = m; skin.sharedMaterial = palette[CraftMat];
                skin.quality = SkinQuality.Bone4; skin.updateWhenOffscreen = false;
                skin.localBounds = new Bounds(new Vector3(0, .95f, 0), new Vector3(1.8f, 2.3f, 1.8f));
            }

            var wardrobe = player.GetComponent<Wardrobe>();
            if (!wardrobe) wardrobe = player.gameObject.AddComponent<Wardrobe>();
            wardrobe.catalog = catalog;
            var belt = player.GetComponent<PlayerToolbelt>();
            if (!belt) belt = player.gameObject.AddComponent<PlayerToolbelt>();

            // A long tool rides slung across the back, over the bag, head up behind the shoulder.
            Quaternion slung = Slung;
            WardrobeItem bag = catalog.Find(wardrobe.bag);
            float depth = bag != null ? bag.depth : .12f;
            GameObject back = Part("Holster back", CarriedTool("Slung hoe", ToolKind.Hoe),
                new Vector3(0, 1.12f, Wardrobe.BackHolsterZ - depth) - slung * new Vector3(0, .28f, 0), Vector3.one);
            back.transform.localRotation = slung;
            // A short one is pushed through the back of the belt, head at the right hip where the right hand finds it, the
            // handle across the small of the back above the hips, so the thighs never reach it, blade facing out. The axe is
            // as long as the wanderer's legs, so the one on the belt is drawn hatchet-sized and grows as it comes out.
            const float hatchet = Hatchet;
            Vector3 eye = new Vector3(.2f, 1f, -.16f);
            Quaternion tucked = Tucked;
            GameObject waist = Part("Hips axe", CarriedTool("Tucked axe", ToolKind.Axe), eye - tucked * new Vector3(0, .63f * hatchet, 0), Vector3.one * hatchet);
            waist.transform.localRotation = tucked;
            GameObject seeds = Part("Seed pouch", SeedPouchHolster(), Vector3.zero, Vector3.one);
            belt.hoeHolster = back; belt.axeHolster = waist; belt.seedHolster = seeds;
            wardrobe.Apply();
            EditorUtility.SetDirty(wardrobe); EditorUtility.SetDirty(belt);
        }
        /// <summary>How a long tool rides slung across the back, and how the axe rides tucked through the back of the belt
        /// (head at the right hip, the handle across the small of the back, blade out), drawn hatchet-sized.</summary>
        static Quaternion Slung => Quaternion.AngleAxis(-30f, Vector3.forward) * Quaternion.AngleAxis(180f, Vector3.up);
        static Quaternion Tucked
        {
            get
            {
                Vector3 up = -new Vector3(-.9f, -.42f, -.05f).normalized, blade = Vector3.ProjectOnPlane(new Vector3(0, .35f, -1f), up).normalized;
                return Quaternion.LookRotation(Vector3.Cross(blade, up), up);
            }
        }
        const float Hatchet = .62f;
        // Every part of the wanderer, the held tool included, is drawn on the layer the wardrobe portrait sees.
        static void PortraitLayer(VillagePlayer player)
        {
            var tags = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            SerializedProperty layers = tags.FindProperty("layers");
            if (layers != null && layers.arraySize > CharacterWindow.PortraitLayer)
            {
                layers.GetArrayElementAtIndex(CharacterWindow.PortraitLayer).stringValue = "Wanderer";
                tags.ApplyModifiedProperties();
            }
            foreach (Transform part in player.model.GetComponentsInChildren<Transform>(true)) part.gameObject.layer = CharacterWindow.PortraitLayer;
        }

        // The tool as it is held, handle and head in one mesh, in the tool's own space.
        static Mesh CarriedTool(string name, ToolKind kind)
        {
            Mesh handle = ToolHandleMesh(), head = kind == ToolKind.Axe ? AxeHeadMesh() : HoeHeadMesh();
            Matrix4x4 headAt = kind == ToolKind.Axe ? Matrix4x4.TRS(new Vector3(.09f, .63f, 0), Quaternion.identity, AxeScale)
                : Matrix4x4.TRS(new Vector3(.03f, .66f, .12f), Quaternion.identity, HoeScale);
            var mesh = new Mesh();
            mesh.CombineMeshes(new[]
            {
                new CombineInstance { mesh = handle, transform = Matrix4x4.TRS(new Vector3(0, .28f, 0), Quaternion.identity, HandleScale) },
                new CombineInstance { mesh = head, transform = headAt },
            }, true, true);
            mesh.RecalculateNormals(); mesh.RecalculateBounds();
            Object.DestroyImmediate(handle); Object.DestroyImmediate(head);
            return SaveMesh(name, mesh);
        }
        // The seed pouch hangs from the belt at the right hip on a strap over the left shoulder.
        static Mesh SeedPouchHolster()
        {
            var s = new Sculpt();
            Color strap = Hex("A8763F", .15f), edge = Hex("8A5E32", .15f);
            var spine = new List<Vector3> { new Vector3(.17f, .95f, .135f) };
            for (int i = 0; i <= 12; i++) spine.Add(Wrap(Mathf.Lerp(40f, 116f, i / 12f), Mathf.Lerp(1.03f, 1.33f, i / 12f), .024f));
            spine.Add(new Vector3(-.128f, 1.396f, .04f)); spine.Add(new Vector3(-.128f, 1.402f, -.04f));
            for (int i = 0; i <= 12; i++) spine.Add(Wrap(Mathf.Lerp(244f, 322f, i / 12f), Mathf.Lerp(1.33f, 1.03f, i / 12f), .024f));
            for (int i = 1; i <= 4; i++) spine.Add(Wrap(Mathf.Lerp(322f, 390f, i / 4f), 1.03f, .024f));
            spine.Add(new Vector3(.18f, .96f, .125f));
            s.Tube(spine.ToArray(), t => .012f, 6, t => Odd(t * 80f, 2) ? strap : edge);
            Mesh strapMesh = s.Build("Seed pouch strap"), pouch = SeedPouchMesh(true);
            var mesh = new Mesh();
            mesh.CombineMeshes(new[]
            {
                new CombineInstance { mesh = strapMesh, transform = Matrix4x4.identity },
                new CombineInstance { mesh = pouch, transform = Matrix4x4.TRS(new Vector3(.17f, .905f, .12f), Quaternion.Euler(6f, -30f, -8f), Vector3.one * .46f) },
            }, true, true);
            mesh.RecalculateNormals(); mesh.RecalculateBounds();
            Object.DestroyImmediate(strapMesh); Object.DestroyImmediate(pouch);
            return SaveMesh("Seed pouch on strap", mesh);
        }

        // ---- The torso's shape, for the shirt and for everything that lies on it.
        static Vector4 TorsoRing(float y)
        {
            if (y <= Torso[0].x) return Torso[0];
            for (int i = 1; i < Torso.Length; i++)
                if (y <= Torso[i].x) return Vector4.Lerp(Torso[i - 1], Torso[i], Mathf.InverseLerp(Torso[i - 1].x, Torso[i].x, y));
            return Torso[Torso.Length - 1];
        }
        static float Soft(float v, float e) => Mathf.Sign(v) * Mathf.Pow(Mathf.Abs(v), e);
        static Vector3 OnRing(Vector4 ring, float angle, float lift)
        {
            float a = angle * Mathf.Deg2Rad, e = 2f / TorsoSquare;
            return new Vector3(Soft(Mathf.Cos(a), e) * (ring.y + lift), ring.x, ring.w + Soft(Mathf.Sin(a), e) * (ring.z + lift));
        }
        // A point on the torso, `lift` off it: angle 0 is the right side, 90 the chest, 180 the left, 270 the back.
        static Vector3 Wrap(float angle, float y, float lift) => OnRing(TorsoRing(y), angle, lift);
        // How far forward the torso's surface is at x, at height y.
        static float FrontZ(float x, float y)
        {
            Vector4 ring = TorsoRing(y);
            float u = Mathf.Clamp01(Mathf.Abs(x) / ring.y);
            return ring.w + ring.z * Mathf.Pow(1f - Mathf.Pow(u, TorsoSquare), 1f / TorsoSquare);
        }
        // Soft-square rings joined bottom to top, painted by height and angle; the ends may close to a point.
        static void Rings(Sculpt s, IList<Vector4> rings, int sides, Func<float, float, Color> paint, bool closeBottom, bool closeTop, float lift = 0f)
        {
            var ids = new int[rings.Count, sides];
            for (int r = 0; r < rings.Count; r++)
                for (int k = 0; k < sides; k++)
                {
                    float a = k * 360f / sides;
                    ids[r, k] = s.Point(OnRing(rings[r], a, lift), paint(rings[r].x, a));
                }
            for (int r = 0; r < rings.Count - 1; r++)
                for (int k = 0; k < sides; k++) { int n = (k + 1) % sides; s.Quad(ids[r, k], ids[r + 1, k], ids[r + 1, n], ids[r, n]); }
            if (closeTop)
            {
                Vector4 top = rings[rings.Count - 1];
                int pole = s.Point(new Vector3(0, top.x + .004f, top.w), paint(top.x, 90f));
                for (int k = 0; k < sides; k++) s.Triangle(ids[rings.Count - 1, k], pole, ids[rings.Count - 1, (k + 1) % sides]);
            }
            if (closeBottom)
            {
                Vector4 low = rings[0];
                int pole = s.Point(new Vector3(0, low.x - .004f, low.w), paint(low.x, 90f));
                for (int k = 0; k < sides; k++) s.Triangle(ids[0, k], ids[0, (k + 1) % sides], pole);
            }
        }
        static Vector2[] Densify(Vector2[] profile, float step)
        {
            var points = new List<Vector2> { profile[0] };
            for (int i = 1; i < profile.Length; i++)
            {
                int cuts = Mathf.Max(1, Mathf.CeilToInt(Vector2.Distance(profile[i - 1], profile[i]) / step));
                for (int c = 1; c <= cuts; c++) points.Add(Vector2.Lerp(profile[i - 1], profile[i], c / (float)cuts));
            }
            return points.ToArray();
        }

        // ---- Skinning. Where a garment bends: weights blend across each joint so the cloth stretches instead of
        // splitting. Ramps are in model space at the bind pose.
        static BoneWeight Weigh(params (int bone, float weight)[] pairs)
        {
            var merged = new Dictionary<int, float>();
            foreach (var (bone, weight) in pairs) if (weight > 1e-4f) merged[bone] = (merged.TryGetValue(bone, out float w) ? w : 0f) + weight;
            var list = new List<KeyValuePair<int, float>>(merged);
            list.Sort((a, b) => b.Value.CompareTo(a.Value));
            if (list.Count > 4) list.RemoveRange(4, list.Count - 4);
            float total = 0f;
            foreach (var pair in list) total += pair.Value;
            var result = new BoneWeight { boneIndex0 = BTunic, weight0 = 1f };
            if (total <= 0f) return result;
            for (int i = 0; i < list.Count; i++)
            {
                int b = list[i].Key; float w = list[i].Value / total;
                if (i == 0) { result.boneIndex0 = b; result.weight0 = w; }
                else if (i == 1) { result.boneIndex1 = b; result.weight1 = w; }
                else if (i == 2) { result.boneIndex2 = b; result.weight2 = w; }
                else { result.boneIndex3 = b; result.weight3 = w; }
            }
            return result;
        }
        // The shirt's body: the hem goes with the hips, the shoulders a little with the arms, the neck with the head, and
        // a tunic's skirt partly with the thigh behind it, so a stride swings it instead of passing through.
        static BoneWeight ShirtSkin(Vector3 p, bool tunic)
        {
            int side = p.x >= 0f ? 1 : 0;
            float hips = Ramp(1.1f, .94f, p.y);
            float thigh = tunic ? Ramp(.92f, .78f, p.y) * Ramp(0f, .06f, Mathf.Abs(p.x)) * .6f : 0f;
            float arm = Ramp(.13f, .21f, Mathf.Abs(p.x)) * Ramp(1.2f, 1.32f, p.y) * .5f;
            float head = Ramp(1.4f, 1.455f, p.y);
            float body = Mathf.Max(0f, 1f - hips - arm - head);
            return Weigh((BTunic, body), (BHips, hips * (1f - thigh)), (BThigh + side, hips * thigh), (BSleeve + side, arm), (BHead, head));
        }
        // A sleeve: the upper arm, then the forearm below the elbow.
        static BoneWeight ArmSkin(Vector3 p)
        {
            int side = p.x >= 0f ? 1 : 0;
            float fore = Ramp(1.07f, .97f, p.y);
            return Weigh((BSleeve + side, 1f - fore), (BForearm + side, fore));
        }
        // Trousers: the seat with the hips; each leg with its thigh below the hip and its shin below the knee.
        static BoneWeight TrouserSkin(Vector3 p)
        {
            int side = p.x >= 0f ? 1 : 0;
            float leg = Mathf.Max(Ramp(.97f, .8f, p.y) * Ramp(0f, .05f, Mathf.Abs(p.x)), Ramp(.84f, .72f, p.y));
            float shin = Ramp(.54f, .42f, p.y);
            return Weigh((BHips, 1f - leg), (BThigh + side, leg * (1f - shin)), (BShin + side, leg * shin));
        }
        // Where each bone stands when the body is built; a skinned mesh stores the inverse as its bind poses.
        static Matrix4x4 BoneRest(int bone)
        {
            float side = BoneSide(bone);
            if (bone == BTunic) return Matrix4x4.TRS(TunicAt, Quaternion.identity, TunicScale);
            if (bone == BHips) return Matrix4x4.TRS(HipsAt, Quaternion.identity, Vector3.one);
            if (bone == BHead) return Matrix4x4.TRS(HeadAt, Quaternion.identity, Vector3.one * HeadScale);
            if (bone < BForearm) return Matrix4x4.TRS(new Vector3(side * SleeveAt.x, SleeveAt.y, SleeveAt.z), Quaternion.identity, SleeveScale);
            if (bone < BThigh) return Matrix4x4.TRS(new Vector3(side * ForearmAt.x, ForearmAt.y, ForearmAt.z), Quaternion.identity, ForearmScale);
            if (bone < BShin) return Matrix4x4.TRS(new Vector3(side * BootAt.x, BootAt.y, BootAt.z), Quaternion.identity, new Vector3(side * BootScale.x, BootScale.y, BootScale.z));
            return Matrix4x4.TRS(new Vector3(side * LegAxis, KneeY, 0), Quaternion.identity, new Vector3(side, 1f, 1f));
        }
        static Mesh WithBindPoses(Mesh mesh)
        {
            var bind = new Matrix4x4[BodyBones.Length];
            for (int i = 0; i < bind.Length; i++) bind[i] = BoneRest(i).inverse;
            mesh.bindposes = bind;
            return mesh;
        }

        // Part of an ellipsoid shell round the head. Azimuth 0 faces forward and turns towards the right; polar 0 is
        // the crown. Each column runs from polarFrom to polarTo, and puff pushes it off the skull.
        static void Shell(Sculpt s, float azFrom, float azTo, Func<float, float> polarFrom, Func<float, float> polarTo, int around, int down,
            Func<float, float, Color> paint, Func<float, float, float> puff)
        {
            bool closed = Mathf.Approximately(azTo - azFrom, 360f);
            int columns = closed ? around : around + 1;
            var ids = new int[columns, down + 1];
            for (int a = 0; a < columns; a++)
            {
                float az = Mathf.Lerp(azFrom, azTo, a / (float)around), rad = az * Mathf.Deg2Rad;
                for (int r = 0; r <= down; r++)
                {
                    float t = r / (float)down, polar = Mathf.Lerp(polarFrom(az), polarTo(az), t) * Mathf.Deg2Rad;
                    var direction = new Vector3(Mathf.Sin(polar) * Mathf.Sin(rad), Mathf.Cos(polar), Mathf.Sin(polar) * Mathf.Cos(rad));
                    ids[a, r] = s.Point(HeadCentre + Vector3.Scale(direction, HeadRadius) * puff(az, t), paint(az, t));
                }
            }
            for (int a = 0; a < around; a++)
            {
                int n = closed ? (a + 1) % around : a + 1;
                for (int r = 0; r < down; r++) s.Quad(ids[a, r], ids[a, r + 1], ids[n, r + 1], ids[n, r]);
            }
        }
        // A point on the head's shell at an azimuth and polar angle (degrees), puffed off it.
        static Vector3 OnHead(float az, float polar, float puff)
        {
            float a = az * Mathf.Deg2Rad, p = polar * Mathf.Deg2Rad;
            return HeadCentre + Vector3.Scale(new Vector3(Mathf.Sin(p) * Mathf.Sin(a), Mathf.Cos(p), Mathf.Sin(p) * Mathf.Cos(a)), HeadRadius) * puff;
        }

        // ---- Head: an oval face that narrows to a small chin, a button nose, dark eyes with a catch of light, ears, and
        // chestnut hair in soft locks with a fringe swept to one side. Hats and face coverings are separate parts on top.
        static Mesh HeadMesh()
        {
            var s = new Sculpt(); var rng = new System.Random(4);
            Color skin = Hex("F1C39C", .08f), shade = Hex("DFA27E", .08f), blush = Hex("F0A08A", .08f), lip = Hex("B25F4A", .15f);
            Color iris = Hex("3A2618", .85f), glint = Hex("FFFFFF", .9f), brow = Hex("5A3520", .05f), lash = Hex("2E1C14", .3f);
            // The skull, fuller behind; below the cheekbones the jaw narrows and the chin comes a little forward.
            Vector3 Face(Vector3 d)
            {
                float low = Mathf.Clamp01((-d.y - .05f) / .95f);
                Vector3 r = Vector3.Scale(d, HeadRadius);
                r.x *= 1f - .27f * low * low;
                r.z *= d.z < 0f ? 1.04f : 1f - .06f * low;
                if (d.z > 0f) r.z += .03f * low * low * d.z * d.z;
                r.y *= d.y < 0f ? 1.03f : 1f;
                return HeadCentre + r;
            }
            const int rows = 18, cols = 32;
            var ids = new int[rows + 1, cols];
            for (int r = 0; r <= rows; r++)
                for (int c = 0; c < cols; c++)
                {
                    float polar = Mathf.PI * r / rows, around = Mathf.PI * 2f * c / cols;
                    var d = new Vector3(Mathf.Sin(polar) * Mathf.Sin(around), Mathf.Cos(polar), Mathf.Sin(polar) * Mathf.Cos(around));
                    float cheek = Mathf.Clamp01(1f - Vector2.Distance(new Vector2(Mathf.Abs(d.x), d.y), new Vector2(.5f, -.28f)) / .28f) * Mathf.Clamp01(d.z * 2f);
                    Color col = Mix(Mix(skin, shade, Mathf.Clamp01(-d.y - .5f) * .8f), blush, cheek * .55f);
                    ids[r, c] = r == 0 || r == rows ? (c == 0 ? s.Point(Face(d), col) : ids[r, 0]) : s.Point(Face(d), col);
                }
            for (int r = 0; r < rows; r++)
                for (int c = 0; c < cols; c++)
                {
                    int n = (c + 1) % cols;
                    if (r == 0) s.Triangle(ids[0, 0], ids[1, c], ids[1, n]);
                    else if (r == rows - 1) s.Triangle(ids[r, c], ids[rows, 0], ids[r, n]);
                    else s.Quad(ids[r, c], ids[r + 1, c], ids[r + 1, n], ids[r, n]);
                }
            // A face feature sits on the surface, turned to face out of it.
            Vector3 On(float x, float y, float out_)
            {
                Vector3 d = new Vector3(x / HeadRadius.x, y / HeadRadius.y, 0f);
                d.z = Mathf.Sqrt(Mathf.Max(0f, 1f - d.x * d.x - d.y * d.y));
                Vector3 p = Face(d.normalized);
                return p + (p - HeadCentre).normalized * out_;
            }
            // Nose: a soft button with a darker underside.
            s.Blob(On(0f, -.052f, .004f), new Vector3(.026f, .03f, .026f), 10, 7, rng, d => d.y < -.4f ? shade : Mix(skin, blush, .25f), 0f);
            foreach (float side in new[]{ -1f, 1f })
            {
                // Ears, half hidden by the hair.
                s.Blob(new Vector3(side * .224f, -.02f, -.012f), new Vector3(.03f, .054f, .04f), 10, 7, rng, d => d.x * side > .3f ? skin : shade, 0f);
                // Eyes: dark and a little tall, lashes along the top, a catch of light.
                Vector3 eye = On(side * .084f, -.004f, 0f);
                Quaternion face = Quaternion.LookRotation((eye - HeadCentre).normalized) * Quaternion.Euler(0, 0, side * -8f);
                s.At(Matrix4x4.TRS(eye, face, Vector3.one));
                s.Blob(Vector3.zero, new Vector3(.024f, .031f, .012f), 12, 8, rng, d => iris, 0f);
                s.Tube(Curve(new Vector3(-.028f, .018f, .004f), new Vector3(0f, .036f, .008f), new Vector3(.03f, .02f, .004f), 5), t => .0055f, 5, t => lash);
                s.Blob(new Vector3(side * -.008f, .01f, .01f), new Vector3(.008f, .009f, .004f), 6, 4, rng, d => glint, 0f);
                s.At(Matrix4x4.identity);
                // Brows: short, soft, a little raised at the outer end.
                s.Tube(Curve(On(side * .045f, .06f, .006f), On(side * .085f, .078f, .008f), On(side * .124f, .066f, .005f), 5), t => .0095f * (1f - .4f * t), 5, t => brow);
            }
            // A small smile.
            s.Tube(Curve(On(-.036f, -.112f, .003f), On(0f, -.124f, .004f), On(.036f, -.112f, .003f), 6), t => .0068f, 5, t => lip);
            // Hair: a cap of soft locks, down over the tops of the ears and to the nape behind.
            Color hair = Hex("7B4A2B", .2f), light = Hex("A06839", .2f), dark = Hex("58331D", .15f);
            Shell(s, -180f, 180f, az => 0f,
                az => 100f - 36f * Mathf.Cos(az * Mathf.Deg2Rad) + (Mathf.Abs(az) > 60f ? 6f * Mathf.Abs(Mathf.Sin(az * Mathf.Deg2Rad * 6f)) : 0f),
                40, 10, (az, t) => Mix(Mix(dark, light, .5f + .5f * Mathf.Sin(az * .21f + t * 3f)), dark, t * t * .55f),
                (az, t) => 1.07f + .03f * Mathf.Sin(az * Mathf.Deg2Rad * 9f) * t + .015f * (1f - t));
            // The fringe: locks from the crown swept across the forehead to the right, each tip lifting off.
            for (int k = 0; k < 8; k++)
            {
                float az0 = -62f + k * 15f, sweep = 22f - k * 2f;
                var spine = new Vector3[7];
                for (int i = 0; i < spine.Length; i++)
                {
                    float t = i / (spine.Length - 1f);
                    spine[i] = OnHead(az0 + sweep * t, Mathf.Lerp(18f, 66f + 6f * Mathf.Sin(k * 1.7f), t), 1.085f + .035f * Arch(t) + .02f * t);
                }
                s.Leaf(spine, (spine[3] - HeadCentre).normalized, t => .036f * Arch(Mathf.Lerp(.15f, 1f, t), .6f), .25f,
                    (t, e) => Mix(Mix(hair, light, t * .6f), dark, e * .45f), .012f);
            }
            // Locks at the temples and the nape.
            foreach (float az in new[]{ -104f, 104f, 150f, -150f, 180f })
            {
                var spine = new Vector3[5];
                for (int i = 0; i < spine.Length; i++) { float t = i / 4f; spine[i] = OnHead(az + 6f * t * Mathf.Sign(az), Mathf.Lerp(70f, 112f, t), 1.08f + .02f * Arch(t)); }
                s.Leaf(spine, (spine[2] - HeadCentre).normalized, t => .04f * Arch(Mathf.Lerp(.1f, 1f, t), .7f), .3f, (t, e) => Mix(hair, dark, .3f + e * .3f), .01f);
            }
            return s.Build("Wanderer head");
        }

        // ---- Shirts: the body, both sleeves and the neck in one skinned mesh. cloth(y, angle) paints the body; angle is
        // 0 at the right side and 90 degrees at the chest.
        sealed class Shirt
        {
            public string id, title;
            public Func<float, float, Color> cloth;
            public Color sleeve, sleeveDark, cuff, collar, button, skin = Hex("F1C39C", .08f);
            public bool rolled, tunic, laced, pocket, striped, vest;
        }
        static Mesh ShirtMesh(Shirt look)
        {
            var s = new Sculpt(); var rng = new System.Random(7);
            // The body: tucked into the trousers, or a tunic that flares over the hips.
            var rings = new List<Vector4>();
            if (look.tunic) rings.AddRange(new[]{ new Vector4(.76f, .194f, .14f, .008f), new Vector4(.8f, .19f, .135f, .007f), new Vector4(.87f, .18f, .127f, .005f), new Vector4(.95f, .166f, .118f, .002f) });
            else rings.Add(new Vector4(.9f, .16f, .113f, 0f));
            for (float y = rings[rings.Count - 1].x + .025f; y < Torso[Torso.Length - 1].x - .005f; y += .025f) rings.Add(TorsoRing(y));
            rings.Add(Torso[Torso.Length - 1]);
            s.Skin = p => ShirtSkin(p, look.tunic);
            Rings(s, rings, 32, look.cloth, false, true);
            // Collar points folded down over the chest, and the band round the neck.
            foreach (float side in new[]{ -1f, 1f })
                s.Leaf(Curve(new Vector3(side * .03f, 1.4f, .058f), new Vector3(side * .07f, 1.382f, .092f), new Vector3(side * .1f, 1.35f, FrontZ(.1f, 1.35f) + .008f), 5),
                    new Vector3(side * .2f, .5f, 1f), t => .034f * (1f - t * .5f), .15f, (t, e) => e > .8f ? Shade(look.collar, .85f) : look.collar);
            var band = new Vector3[17];
            for (int i = 0; i < band.Length; i++) { float a = i * Mathf.PI * 2f / (band.Length - 1); band[i] = new Vector3(Mathf.Cos(a) * .061f, 1.402f + .006f * Mathf.Sin(a), -.006f + Mathf.Sin(a) * .058f); }
            s.Tube(band, t => .011f, 6, t => look.collar, false);
            if (look.laced)
                // An open neck laced across with a cord.
                for (int i = 0; i < 3; i++)
                {
                    float y = 1.37f - i * .04f;
                    s.Tube(new[]{ new Vector3(-.028f, y, FrontZ(.028f, y) + .005f), new Vector3(0, y - .012f, FrontZ(0, y) + .009f), new Vector3(.028f, y - .024f, FrontZ(.028f, y) + .005f) },
                        t => .0045f, 4, t => look.button);
                }
            else if (!look.vest)
                for (int i = 0; i < 4; i++) { float y = 1.31f - i * .085f; s.Blob(new Vector3(0, y, FrontZ(0, y) + .004f), new Vector3(.011f, .011f, .006f), 8, 5, rng, d => look.button, 0f); }
            if (look.vest)
                for (int i = 0; i < 3; i++) { float y = 1.15f - i * .055f; s.Blob(new Vector3(0, y, FrontZ(0, y) + .005f), new Vector3(.012f, .012f, .007f), 8, 5, rng, d => look.button, 0f); }
            if (look.pocket)
            {
                float angle = 116f, y = 1.23f;
                Vector3 at = Wrap(angle, y, .004f);
                Quaternion face = Quaternion.LookRotation(new Vector3(Mathf.Cos(angle * Mathf.Deg2Rad) * .6f, 0f, 1f));
                Color pocket = look.cloth(y, 110f);
                s.Block(at, new Vector3(.075f, .072f, .01f), face, Shade(pocket, .92f));
                s.Block(at + face * new Vector3(0, .032f, .007f), new Vector3(.079f, .026f, .01f), face, Shade(pocket, .8f));
            }
            // The neck, bending into the head.
            s.Skin = p => Weigh((BTunic, 1f - Ramp(1.4f, 1.455f, p.y)), (BHead, Ramp(1.4f, 1.455f, p.y)));
            s.Tube(new[]{ new Vector3(0, 1.36f, -.008f), new Vector3(0, 1.42f, -.005f), new Vector3(0, 1.475f, 0f) }, t => Mathf.Lerp(.054f, .05f, t), 12, t => look.skin, false);
            // The sleeves: a round cap over the shoulder joint, which turns in place with the arm; the upper arm down to the
            // elbow; then the sleeve to a cuff at the wrist, or rolled at the elbow over a bare forearm.
            s.Skin = ArmSkin;
            foreach (float side in new[]{ -1f, 1f })
            {
                float x = side * ShoulderX;
                Color Band(float y) => look.striped ? Mix(look.sleeve, look.sleeveDark, Mathf.Clamp01(Mathf.Sin(y * 70f) * 2f) * .35f) : look.sleeve;
                Vector3 A(float y) => new Vector3(x, y, 0f);
                s.Blob(A(ShoulderY - .01f), new Vector3(.058f, .06f, .064f), 16, 9, rng, d => look.sleeve, 0f);
                if (look.rolled)
                {
                    float[] ys = { 1.345f, 1.25f, 1.15f, 1.07f, 1.03f };
                    s.Tube(Array.ConvertAll(ys, A), t => Mathf.Lerp(.056f, .05f, t), 14, t => Band(Mathf.Lerp(1.345f, 1.03f, t)), false);
                    s.At(Matrix4x4.Translate(new Vector3(x, 0, 0)));
                    s.Lathe(new[]{ V(.05f, .98f), V(.06f, .985f), V(.064f, 1f), V(.065f, 1.05f), V(.059f, 1.062f), V(.048f, 1.064f) }, 14, (t, a) => t < .3f ? Mix(look.cuff, look.sleeveDark, .3f) : look.cuff);
                    s.At(Matrix4x4.identity);
                    float[] arm = { 1.0f, .96f, .9f, .82f, .75f, .7f };
                    s.Tube(Array.ConvertAll(arm, A), t => Mathf.Lerp(.044f, .033f, t), 12, t => look.skin, false);
                }
                else
                {
                    float[] ys = { 1.345f, 1.25f, 1.15f, 1.07f, 1.02f, .97f, .9f, .83f, .77f };
                    s.Tube(Array.ConvertAll(ys, A), t => Mathf.Lerp(.056f, .045f, t), 14, t => Band(Mathf.Lerp(1.345f, .77f, t)), false);
                    s.At(Matrix4x4.Translate(new Vector3(x, 0, 0)));
                    s.Lathe(new[]{ V(.044f, .722f), V(.05f, .726f), V(.052f, .772f), V(.046f, .78f) }, 14, (t, a) => look.cuff);
                    s.At(Matrix4x4.identity);
                    s.Tube(new[]{ A(.735f), A(.71f), A(.69f) }, t => .033f, 10, t => look.skin, false);
                }
            }
            return WithBindPoses(s.Build("Wear " + look.id + " shirt"));
        }

        // ---- Hands: a closed fist round the handle line (the handle runs front to back through the centre), in the
        // hand's box. The fingers curl round the outside; the thumb closes over them in front.
        static Mesh HandMesh(string name, Color main, Color cuff, bool mitten, bool bare)
        {
            var s = new Sculpt(); s.At(Matrix4x4.Scale(Vector3.one / HandSize));
            Color knuckle = Shade(main, .93f);
            s.Pillow(new Vector3(-.004f, .004f, 0f), new Vector3(.033f, .044f, .041f), 3f, 16, 10, d => main);
            if (mitten) s.Pillow(new Vector3(.014f, -.034f, 0f), new Vector3(.031f, .03f, .043f), 3f, 14, 8, d => main);
            else
                for (int k = 0; k < 4; k++)
                {
                    float z = -.029f + k * .0195f, l = k == 0 ? .82f : k == 3 ? .92f : 1f;
                    s.Pillow(new Vector3(.015f, -.034f, z), new Vector3(.026f * l, .021f, .0094f), 3f, 10, 6, d => d.x > .55f ? knuckle : main);
                }
            s.Tube(Curve(new Vector3(-.027f, .012f, .026f), new Vector3(-.03f, -.018f, .048f), new Vector3(-.006f, -.028f, .05f), 5), t => Mathf.Lerp(.0145f, .0115f, t), 8, t => main);
            // The wrist, up into the sleeve.
            s.Lathe(new[]{ V(0, .02f), V(.029f, .026f), V(.03f, .08f), V(0, .084f) }, 10, (t, a) => main);
            if (!bare)
                s.Lathe(new[]{ V(.034f, .026f), V(.045f, .034f), V(.047f, .078f), V(.04f, .084f), V(0, .085f) }, 12, (t, a) => cuff);
            return s.Build(name);
        }

        // ---- Trousers: the seat, belt and both legs in one skinned mesh.
        sealed class Trousers
        {
            public string id, title;
            public Color cloth, dark, seam, belt, buckle = Hex("D8B25A", .75f), patch;
            public bool seams, patched;
        }
        static Mesh TrousersMesh(Trousers look)
        {
            var s = new Sculpt(); var rng = new System.Random(6);
            s.Skin = TrouserSkin;
            bool Seam(float angle) => look.seams && Mathf.Abs(Mathf.Cos(angle * Mathf.Deg2Rad)) > .985f;
            // The seat, up to a waistband that turns in under the shirt.
            var seat = new[]
            {
                new Vector4(.775f, .05f, .045f, -.012f), new Vector4(.8f, .125f, .09f, -.01f), new Vector4(.84f, .16f, .111f, -.007f),
                new Vector4(.88f, .171f, .118f, -.005f), new Vector4(.93f, .175f, .122f, -.002f), new Vector4(.975f, .176f, .123f, 0f),
                new Vector4(.998f, .175f, .122f, 0f), new Vector4(1.001f, .148f, .104f, 0f),
            };
            Rings(s, seat, 28, (y, a) => Seam(a) ? look.seam : look.cloth, true, false);
            Rings(s, new[]{ new Vector4(.95f, .176f, .123f, 0f), new Vector4(.954f, .18f, .127f, 0f), new Vector4(.992f, .18f, .127f, 0f), new Vector4(.996f, .176f, .123f, 0f) },
                28, (y, a) => look.belt, false, false);
            float front = .127f + .002f;
            s.Block(new Vector3(0, .973f, front + .004f), new Vector3(.056f, .046f, .012f), look.buckle);
            s.Block(new Vector3(0, .973f, front + .008f), new Vector3(.034f, .026f, .01f), look.belt);
            // Each leg, hip to ankle, a little full at the thigh and knee and tapering to the hem.
            // The knee and the calf show through the cloth, and the leg narrows to the ankle.
            Vector2[] profile = Densify(new[]{ V(.051f, .1f), V(.058f, .086f), V(.057f, .12f), V(.058f, .18f), V(.066f, .26f), V(.07f, .33f), V(.067f, .4f),
                V(.066f, .45f), V(.071f, .49f), V(.07f, .53f), V(.076f, .6f), V(.084f, .69f), V(.09f, .78f), V(.093f, .88f), V(.092f, .99f) }, .04f);
            foreach (float side in new[]{ -1f, 1f })
            {
                s.At(Matrix4x4.Translate(new Vector3(side * LegAxis, 0, 0)));
                s.Lathe(profile, 16, (t, a) =>
                {
                    float y = profile[Mathf.RoundToInt(t * (profile.Length - 1))].y, deg = a * Mathf.Rad2Deg;
                    if (y < .125f) return look.dark;
                    if (look.patched && y > .43f && y < .56f && Mathf.Abs(Mathf.DeltaAngle(deg, 90f)) < 42f) return look.patch;
                    return Seam(deg) ? look.seam : look.cloth;
                });
            }
            s.At(Matrix4x4.identity);
            return WithBindPoses(s.Build("Wear " + look.id + " trousers"));
        }

        // ---- Footwear, on the shin, round the leg's axis.
        static Mesh ShoeMesh(string id, Color upper, Color sole, Color trim, float shaft, bool clog, bool laces)
        {
            Matrix4x4 knee = Matrix4x4.Translate(new Vector3(0, -KneeY, 0));
            var s = new Sculpt(); s.At(knee); var rng = new System.Random(11);
            if (clog)
            {
                s.Pillow(new Vector3(0, .03f, .03f), new Vector3(.062f, .03f, .132f), 3.5f, 16, 8, d => Shade(upper, .82f));
                s.Blob(new Vector3(0, .085f, .04f), new Vector3(.06f, .064f, .126f), 16, 10, rng, d => d.y > .7f ? Shade(upper, 1.08f) : upper, 0f);
                s.Blob(new Vector3(0, .085f, .16f), new Vector3(.028f, .028f, .033f), 8, 6, rng, d => upper, 0f);
                s.Blob(new Vector3(0, .14f, .01f), new Vector3(.054f, .02f, .066f), 10, 6, rng, d => trim, 0f);
            }
            else
            {
                s.Pillow(new Vector3(0, .02f, .03f), new Vector3(.06f, .021f, .126f), 3.5f, 16, 8, d => sole);
                s.Blob(new Vector3(0, .07f, .035f), new Vector3(.057f, .056f, .112f), 16, 10, rng, d => d.z > .72f && d.y < .6f ? trim : upper, 0f);
            }
            if (shaft > .12f)
            {
                s.At(knee);
                s.Lathe(new[]{ V(.06f, .06f), V(.072f, .09f), V(.075f, shaft - .025f), V(.082f, shaft - .012f), V(.082f, shaft), V(.073f, shaft), V(0, shaft - .01f) }, 14,
                    (t, a) => t > .5f && t < .9f ? trim : upper);
            }
            if (laces)
                for (int i = 0; i < 3; i++)
                {
                    float y = .1f + i * .036f;
                    s.Tube(new[]{ new Vector3(-.036f, y, .058f), new Vector3(0, y + .008f, .077f), new Vector3(.036f, y + .016f, .058f) }, t => .0042f, 4, t => Hex("EAD9B5", .1f));
                }
            return s.Build("Wear " + id);
        }

        // ---- Hats, glasses and masks, centred on the head.
        static Mesh StrawHatMesh()
        {
            var s = new Sculpt(); s.At(Matrix4x4.TRS(new Vector3(0, .12f, -.012f), Quaternion.Euler(-9f, 0, 0), Vector3.one));
            Color straw = Hex("EBC77F", .12f), weave = Hex("D3AA62", .12f), band = Hex("BE4A36", .25f);
            Color Woven(float t, float a) => (Mathf.FloorToInt(a * 5f) + Mathf.FloorToInt(t * 8f)) % 2 == 0 ? straw : weave;
            s.Lathe(new[]{ V(.2f, -.01f), V(.32f, -.028f), V(.42f, -.058f), V(.445f, -.062f), V(.45f, -.05f), V(.43f, -.04f), V(.32f, -.008f), V(.22f, .012f) }, 32,
                Woven, (t, a) => .012f * Mathf.Sin(a * 3f + .4f) * Arch(t));
            var crown = new[]{ V(.232f, 0), V(.239f, .012f), V(.239f, .06f), V(.233f, .068f), V(.232f, .069f), V(.228f, .14f), V(.2f, .2f), V(.12f, .228f), V(0, .235f) };
            s.Lathe(crown, 28, (t, a) => Mathf.RoundToInt(t * (crown.Length - 1)) < 4 ? band : Woven(t, a));
            return s.Build("Wear straw hat");
        }
        static Mesh KnitCapMesh()
        {
            var s = new Sculpt(); var rng = new System.Random(12);
            s.At(Matrix4x4.TRS(new Vector3(0, .075f, -.01f), Quaternion.Euler(-7f, 0, 0), Vector3.one));
            Color wool = Hex("D98C3A", .05f), rib = Hex("B96F2A", .05f), cuff = Hex("EDE2C8", .05f), cuffRib = Hex("CFC1A0", .05f);
            s.Lathe(new[]{ V(.252f, .05f), V(.256f, .12f), V(.245f, .2f), V(.21f, .27f), V(.15f, .32f), V(.07f, .345f), V(0, .35f) }, 28, (t, a) => Odd(a, 28) ? wool : rib);
            s.Lathe(new[]{ V(.255f, -.005f), V(.264f, 0f), V(.266f, .095f), V(.258f, .1f) }, 28, (t, a) => Odd(a, 28) ? cuff : cuffRib);
            s.Blob(new Vector3(0, .39f, 0), new Vector3(.07f, .065f, .07f), 12, 8, rng, d => Mix(cuff, cuffRib, .3f + .3f * d.x), .14f);
            return s.Build("Wear knit cap");
        }
        static Mesh SunHatMesh()
        {
            var s = new Sculpt(); var rng = new System.Random(14);
            s.At(Matrix4x4.TRS(new Vector3(0, .11f, -.015f), Quaternion.Euler(-7f, 0, 0), Vector3.one));
            Color straw = Hex("F2E6C6", .1f), weave = Hex("E0CFA5", .1f), ribbon = Hex("6F9D5B", .2f), petal = Hex("F3A2AB", .15f), heart = Hex("F2C94C", .2f);
            s.Lathe(new[]{ V(.2f, -.012f), V(.35f, -.04f), V(.5f, -.085f), V(.525f, -.09f), V(.53f, -.078f), V(.5f, -.072f), V(.35f, -.028f), V(.22f, .01f) }, 40,
                (t, a) => Odd(a, 40) ? straw : weave, (t, a) => .028f * Mathf.Sin(a * 4f) * Arch(t));
            var crown = new[]{ V(.232f, 0), V(.237f, .014f), V(.237f, .056f), V(.232f, .062f), V(.231f, .063f), V(.225f, .12f), V(.19f, .16f), V(0, .172f) };
            s.Lathe(crown, 28, (t, a) => Mathf.RoundToInt(t * (crown.Length - 1)) < 4 ? ribbon : straw);
            Vector3 flower = new Vector3(-.17f, .036f, .17f), outward = new Vector3(-.7f, 0, .7f), across = new Vector3(.7f, 0, .7f);
            for (int k = 0; k < 5; k++)
            {
                float a = k * Mathf.PI * .4f;
                s.Blob(flower + (Vector3.up * Mathf.Sin(a) + across * Mathf.Cos(a)) * .026f + outward * .012f, new Vector3(.02f, .02f, .02f), 8, 5, rng, d => petal, 0f);
            }
            s.Blob(flower + outward * .026f, Vector3.one * .014f, 8, 5, rng, d => heart, 0f);
            return s.Build("Wear sun hat");
        }
        static Mesh RangerCapMesh()
        {
            var s = new Sculpt();
            Matrix4x4 at = Matrix4x4.TRS(new Vector3(0, .1f, -.02f), Quaternion.Euler(-6f, 0, 0), new Vector3(.96f, 1f, 1.14f));
            s.At(at);
            Color felt = Hex("4F7A3F", .08f), feltDark = Hex("3C6030", .08f), band = Hex("6E4A2C", .15f), feather = Hex("C8483A", .2f), tip = Hex("F4EAD8", .2f);
            var crown = new[]{ V(.236f, 0), V(.241f, .016f), V(.241f, .058f), V(.236f, .064f), V(.235f, .065f), V(.22f, .14f), V(.16f, .22f), V(.06f, .27f), V(0, .28f) };
            s.Lathe(crown, 28, (t, a) => Mathf.RoundToInt(t * (crown.Length - 1)) < 4 ? band : Mix(felt, feltDark, .5f + .5f * Mathf.Sin(a)));
            // The brim is turned up behind and dips to a peak in front.
            s.Lathe(new[]{ V(.22f, -.004f), V(.3f, -.012f), V(.335f, -.006f), V(.335f, .008f), V(.3f, .004f), V(.23f, .014f) }, 32, (t, a) => feltDark,
                (t, a) => (Mathf.Max(0f, -Mathf.Sin(a)) * .11f - Mathf.Max(0f, Mathf.Sin(a)) * .02f) * Arch(t));
            s.Leaf(Curve(new Vector3(-.235f, .05f, .03f), new Vector3(-.3f, .17f, -.06f), new Vector3(-.27f, .3f, -.22f), 8), new Vector3(-1f, .2f, 0),
                t => .028f * Arch(t, .7f), .12f, (t, e) => t > .8f ? tip : e < .15f ? tip : feather, .1f);
            return s.Build("Wear ranger cap");
        }
        static Mesh RoundGlassesMesh(string name, Color frame, float size)
        {
            var s = new Sculpt();
            Color glint = Hex("FFFFFF", .95f);
            foreach (float side in new[]{ -1f, 1f })
            {
                Vector3 centre = new Vector3(side * .086f, .006f, .228f);
                var ring = new Vector3[19];
                for (int i = 0; i < ring.Length; i++) { float a = i * Mathf.PI * 2f / (ring.Length - 1); ring[i] = centre + new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0) * size; }
                s.Tube(ring, t => .0058f, 6, t => frame, false);
                var arc = new Vector3[5];
                for (int i = 0; i < arc.Length; i++) { float a = Mathf.Lerp(1.9f, 2.6f, i / 4f); arc[i] = centre + new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0) * size * .68f + Vector3.forward * .004f; }
                s.Tube(arc, t => .0032f, 4, t => glint, false);
                s.Tube(new[]{ centre + new Vector3(side * size, .004f, -.004f), new Vector3(side * .2f, .02f, .14f), new Vector3(side * .229f, .012f, .02f) }, t => .005f, 5, t => frame);
            }
            s.Tube(Curve(new Vector3(-.086f + size, .016f, .23f), new Vector3(0, .032f, .238f), new Vector3(.086f - size, .016f, .23f), 5), t => .005f, 5, t => frame);
            return s.Build(name);
        }
        static Mesh GogglesMesh()
        {
            var s = new Sculpt();
            Color brass = Hex("C9A04A", .7f), lens = Hex("2E5A5E", .95f), strap = Hex("5A3A24", .15f);
            foreach (float side in new[]{ -1f, 1f })
            {
                s.At(Matrix4x4.TRS(new Vector3(side * .088f, .008f, .198f), Quaternion.Euler(0, side * 12f, 0) * Quaternion.Euler(90f, 0, 0), Vector3.one));
                var cup = new[]{ V(.049f, 0), V(.055f, .006f), V(.055f, .03f), V(.051f, .037f), V(.043f, .037f), V(.041f, .035f), V(0, .036f) };
                s.Lathe(cup, 16, (t, a) => Mathf.RoundToInt(t * (cup.Length - 1)) < 5 ? brass : lens);
            }
            s.At(Matrix4x4.identity);
            var band = new List<Vector3>();
            for (int i = 0; i <= 20; i++) { float a = Mathf.Lerp(14f, -194f, i / 20f) * Mathf.Deg2Rad; band.Add(new Vector3(Mathf.Cos(a) * .249f, .02f, Mathf.Sin(a) * .238f)); }
            s.Tube(band.ToArray(), t => .013f, 6, t => strap, false);
            s.Tube(Curve(new Vector3(-.04f, .014f, .226f), new Vector3(0, .026f, .236f), new Vector3(.04f, .014f, .226f), 5), t => .007f, 5, t => brass);
            return s.Build("Wear goggles");
        }
        static Mesh BandanaMesh()
        {
            var s = new Sculpt(); var rng = new System.Random(15);
            Color red = Hex("C4463A", .12f), dot = Hex("F4E9D8", .12f), fold = Hex("A83A30", .12f);
            Shell(s, -118f, 118f, az => 101f, az => 124f + 30f * Mathf.Pow(Mathf.Max(0f, Mathf.Cos(az * Mathf.Deg2Rad)), 1.5f), 36, 10,
                (az, t) => t < .12f ? fold : (Mathf.RoundToInt(az / 9f) % 3 == 0 && Mathf.RoundToInt(t * 10f) % 3 == 1) ? dot : red,
                (az, t) => 1.085f + .045f * Mathf.Max(0f, Mathf.Cos(az * Mathf.Deg2Rad)) * (1f - t));
            s.Blob(new Vector3(0, -.07f, -.238f), new Vector3(.034f, .03f, .024f), 10, 6, rng, d => fold, .05f);
            foreach (float side in new[]{ -1f, 1f })
                s.Leaf(Curve(new Vector3(0, -.08f, -.245f), new Vector3(side * .03f, -.14f, -.258f), new Vector3(side * .055f, -.2f, -.24f), 6), new Vector3(0, .1f, -1f),
                    t => .026f * (1f - t * .5f), .1f, (t, e) => red);
            return s.Build("Wear bandana");
        }
        static Mesh FoxMaskMesh()
        {
            var s = new Sculpt(); var rng = new System.Random(16);
            Color white = Hex("F7F1E6", .35f), orange = Hex("E57C3A", .3f), red = Hex("C8322E", .3f), slit = Hex("2A1D17", .5f);
            float From(float az) => 36f + 12f * Mathf.Abs(Mathf.Sin(az * Mathf.Deg2Rad));
            float To(float az) => 140f - 10f * Mathf.Abs(Mathf.Sin(az * Mathf.Deg2Rad));
            Shell(s, -86f, 86f, From, To, 44, 26, (az, t) =>
            {
                float polar = Mathf.Lerp(From(az), To(az), t);
                float eye = Mathf.Pow((Mathf.Abs(az) - 24f) / 13f, 2f) + Mathf.Pow((polar - 86f + (Mathf.Abs(az) - 24f) * .25f) / 7f, 2f);
                if (eye < 1f) return slit;
                if (Mathf.Abs(az) < 6f && polar > 44f && polar < 64f) return red;
                if (polar < 72f && Mathf.Abs(az) > 12f) return orange;
                return white;
            }, (az, t) => 1.1f + .02f * Mathf.Cos(az * Mathf.Deg2Rad));
            s.Blob(new Vector3(0, -.05f, .246f), new Vector3(.058f, .05f, .075f), 12, 8, rng, d => d.y > .5f ? Mix(white, orange, .3f) : white, 0f);
            s.Blob(new Vector3(0, -.035f, .318f), new Vector3(.022f, .017f, .015f), 8, 5, rng, d => slit, 0f);
            foreach (float side in new[]{ -1f, 1f })
            {
                s.At(Matrix4x4.TRS(new Vector3(side * .115f, .19f, .1f), Quaternion.Euler(18f, 0, side * -22f), Vector3.one));
                s.Lathe(new[]{ V(.055f, 0), V(.042f, .06f), V(.016f, .12f), V(0, .14f) }, 10, (t, a) => t > .6f ? slit : orange);
                s.At(Matrix4x4.identity);
            }
            return s.Build("Wear fox mask");
        }


        // ---- Bags, in the satchel's box, and the straps that hold them on.
        static Mesh BagMesh(string id)
        {
            var s = new Sculpt(); s.At(Fit(SatchelAt, SatchelScale) * OnBack); var rng = new System.Random(21);
            Color leather = Hex("8E5A34", .25f), dark = Hex("6E4226", .25f), brass = Hex("D8B25A", .75f);
            switch (id)
            {
                case "belt-pouch":
                    // On the belt at the front of the left hip.
                    s.At(Fit(SatchelAt, SatchelScale) * Matrix4x4.TRS(new Vector3(-.15f, .935f, .1f), Quaternion.Euler(0f, -38f, 0f), Vector3.one * .9f));
                    s.Pillow(new Vector3(0f, 0f, .02f), new Vector3(.068f, .062f, .036f), 4f, 16, 10, d => leather);
                    s.Pillow(new Vector3(0f, .038f, .054f), new Vector3(.07f, .034f, .008f), 4f, 16, 6, d => dark);
                    s.Blob(new Vector3(0f, .022f, .064f), Vector3.one * .01f, 6, 4, rng, d => brass, 0f);
                    break;
                case "satchel":
                    s.Pillow(new Vector3(0, .99f, -.29f), new Vector3(.17f, .15f, .065f), 5f, 20, 12, d => d.y < -.85f ? dark : leather);
                    s.Pillow(new Vector3(0, 1.075f, -.357f), new Vector3(.176f, .085f, .012f), 5f, 20, 8, d => Mix(dark, leather, .45f));
                    foreach (float side in new[]{ -1f, 1f })
                    {
                        s.Block(new Vector3(side * .08f, 1.03f, -.371f), new Vector3(.022f, .075f, .006f), dark);
                        s.Block(new Vector3(side * .08f, 1.0f, -.375f), new Vector3(.032f, .026f, .008f), brass);
                    }
                    break;
                case "rucksack":
                {
                    Color canvas = Hex("C9A46A", .1f), canvasDark = Hex("AE8A52", .1f), roll = Hex("5E7A45", .1f);
                    s.Pillow(new Vector3(0, 1.03f, -.33f), new Vector3(.19f, .22f, .1f), 4.5f, 20, 14, d => d.y < -.75f ? dark : canvas);
                    s.Pillow(new Vector3(0, .96f, -.438f), new Vector3(.13f, .1f, .03f), 4f, 16, 10, d => canvasDark);
                    s.Pillow(new Vector3(0, 1.04f, -.466f), new Vector3(.134f, .04f, .008f), 4f, 16, 6, d => dark);
                    s.Block(new Vector3(0, 1.0f, -.472f), new Vector3(.03f, .026f, .008f), brass);
                    s.Tube(new[]{ new Vector3(-.19f, 1.27f, -.33f), new Vector3(0, 1.275f, -.33f), new Vector3(.19f, 1.27f, -.33f) }, t => .058f, 12,
                        t => Mathf.Abs(t - .25f) < .03f || Mathf.Abs(t - .75f) < .03f ? dark : roll);
                    break;
                }
                default:
                {
                    Color canvas = Hex("6F8A4E", .1f), canvasDark = Hex("5A7240", .1f), wood = Hex("8A5E3B", .2f), blanket = Hex("E2D2A8", .1f), stripe = Hex("B5473A", .1f);
                    s.Pillow(new Vector3(0, 1.05f, -.36f), new Vector3(.21f, .28f, .12f), 4.5f, 20, 14, d => d.y < -.8f ? dark : canvas);
                    s.Pillow(new Vector3(0, .94f, -.49f), new Vector3(.15f, .12f, .035f), 4f, 16, 10, d => canvasDark);
                    s.Pillow(new Vector3(0, 1.05f, -.522f), new Vector3(.154f, .045f, .009f), 4f, 16, 6, d => dark);
                    foreach (float side in new[]{ -1f, 1f })
                    {
                        s.Block(new Vector3(side * .07f, 1.02f, -.528f), new Vector3(.028f, .024f, .008f), brass);
                        s.Tube(new[]{ new Vector3(side * .225f, .8f, -.3f), new Vector3(side * .232f, 1.1f, -.31f), new Vector3(side * .225f, 1.46f, -.3f) }, t => .016f, 6, t => wood);
                        s.Pillow(new Vector3(side * .235f, .98f, -.37f), new Vector3(.035f, .09f, .07f), 4f, 12, 8, d => canvasDark);
                    }
                    s.Tube(new[]{ new Vector3(-.26f, 1.4f, -.35f), new Vector3(0, 1.405f, -.35f), new Vector3(.26f, 1.4f, -.35f) }, t => .075f, 14,
                        t => Mathf.Abs(t - .2f) < .04f || Mathf.Abs(t - .8f) < .04f ? stripe : blanket);
                    break;
                }
            }
            return s.Build("Wear " + id);
        }
        static Mesh StrapMesh(string id)
        {
            var s = new Sculpt();
            Color strap = Hex("5E3B24", .2f), edge = Hex("4A2E1C", .2f);
            Func<float, Color> paint = t => Odd(t * 60f, 2) ? strap : edge;
            // Up the back from `back` degrees, over the shoulder on `side`, and down onto the chest at `front` degrees.
            List<Vector3> Over(float side, float back, float front)
            {
                var path = new List<Vector3>();
                for (int i = 0; i <= 3; i++) path.Add(Wrap(Mathf.Lerp(back, back + side * -8f, i / 3f), Mathf.Lerp(1.24f, 1.34f, i / 3f), .014f));
                path.Add(new Vector3(side * .128f, 1.396f, -.045f)); path.Add(new Vector3(side * .128f, 1.401f, .035f));
                path.Add(Wrap(front, 1.33f, .014f));
                return path;
            }
            if (id == "satchel")
            {
                // From the top of the bag over the right shoulder, across the chest to the left hip and round to the bag.
                var path = new List<Vector3> { new Vector3(.1f, 1.23f, -.17f) };
                path.AddRange(Over(1f, 300f, 64f));
                for (int i = 1; i <= 14; i++) path.Add(Wrap(Mathf.Lerp(64f, 152f, i / 14f), Mathf.Lerp(1.33f, 1.045f, i / 14f), .014f));
                for (int i = 1; i <= 6; i++) path.Add(Wrap(Mathf.Lerp(152f, 222f, i / 6f), Mathf.Lerp(1.045f, 1.06f, i / 6f), .014f));
                path.Add(new Vector3(-.11f, 1.07f, -.17f));
                s.Tube(path.ToArray(), t => .013f, 6, paint);
            }
            else if (id == "rucksack" || id == "travel-pack")
            {
                float bagZ = id == "rucksack" ? -.15f : -.16f;
                foreach (float side in new[]{ -1f, 1f })
                {
                    float Side(float angle) => side > 0 ? angle : 180f - angle;
                    var path = new List<Vector3> { new Vector3(side * .09f, 1.27f, bagZ) };
                    path.AddRange(Over(side, Side(302f), Side(66f)));
                    for (int i = 1; i <= 6; i++) path.Add(Wrap(Side(Mathf.Lerp(66f, 38f, i / 6f)), Mathf.Lerp(1.33f, 1.14f, i / 6f), .014f));
                    for (int i = 1; i <= 5; i++) path.Add(Wrap(Side(Mathf.Lerp(38f, -35f, i / 5f)), 1.12f, .014f));
                    path.Add(new Vector3(side * .12f, 1.1f, bagZ - .03f));
                    s.Tube(path.ToArray(), t => .015f, 6, paint);
                }
                if (id == "travel-pack")
                {
                    var chest = new List<Vector3>();
                    for (int i = 0; i <= 8; i++) chest.Add(Wrap(Mathf.Lerp(120f, 60f, i / 8f), 1.22f, .02f));
                    s.Tube(chest.ToArray(), t => .011f, 5, t => strap);
                    s.Block(Wrap(90f, 1.22f, .026f), new Vector3(.028f, .026f, .01f), Hex("D8B25A", .75f));
                }
            }
            else return null;
            return s.Build("Wear " + id + " strap");
        }

        // ---- The catalogue: every item, its meshes and an icon rendered from them.
        static WardrobeCatalog BuildWardrobeCatalog()
        {
            if (!palette.ContainsKey(CraftMat)) CraftMaterials();
            Directory.CreateDirectory(WardrobeFolder);
            string path = WardrobeFolder + "/Wardrobe.asset";
            var catalog = AssetDatabase.LoadAssetAtPath<WardrobeCatalog>(path);
            if (!catalog) { catalog = ScriptableObject.CreateInstance<WardrobeCatalog>(); AssetDatabase.CreateAsset(catalog, path); }
            var items = new List<WardrobeItem>();
            WardrobeItem Add(string id, string title, Garment garment) { var item = new WardrobeItem { id = id, title = title, garment = garment }; items.Add(item); return item; }

            Add("straw-hat", "Straw hat", Garment.Hat).head = SaveMesh("Wear straw hat", StrawHatMesh());
            Add("knit-cap", "Knitted cap", Garment.Hat).head = SaveMesh("Wear knit cap", KnitCapMesh());
            Add("sun-hat", "Sun hat", Garment.Hat).head = SaveMesh("Wear sun hat", SunHatMesh());
            Add("ranger-cap", "Ranger's cap", Garment.Hat).head = SaveMesh("Wear ranger cap", RangerCapMesh());

            WardrobeItem Face(string id, string title, FaceCover cover, Mesh mesh) { var item = Add(id, title, Garment.Face); item.face = cover; item.head = SaveMesh("Wear " + id, mesh); return item; }
            Face("round-glasses", "Round glasses", FaceCover.Eyes, RoundGlassesMesh("Wear round glasses", Hex("C8A24E", .75f), .046f));
            Face("goggles", "Brass goggles", FaceCover.Eyes, GogglesMesh());
            Face("bandana", "Red bandana", FaceCover.Mouth, BandanaMesh());
            Face("fox-mask", "Fox mask", FaceCover.Whole, FoxMaskMesh());

            Color Plaid(float y, float angle, Color bas, Color dark, Color line)
            {
                float across = Mathf.Sin(angle * Mathf.Deg2Rad * 9f), down = Mathf.Sin(y * 46f);
                Color c = bas;
                if (across > .45f) c = Mix(c, dark, .55f);
                if (down > .45f) c = Mix(c, dark, .55f);
                if (Mathf.Abs(across) < .12f || Mathf.Abs(down) < .1f) c = Mix(c, line, .35f);
                return c;
            }
            var shirts = new[]
            {
                new Shirt { id = "work-shirt", title = "Teal work shirt", rolled = true, pocket = true, sleeve = Hex("3F8F8A", .1f), sleeveDark = Hex("2F706C", .1f),
                    cuff = Hex("58A7A0", .1f), collar = Hex("367E79", .1f), button = Hex("F0E4C6", .3f),
                    cloth = (y, a) => Mix(Hex("3F8F8A", .1f), Hex("48998F", .1f), .5f + .5f * Mathf.Sin(a * .05f)) },
                new Shirt { id = "flannel", title = "Red flannel", striped = true, sleeve = Hex("B9442F", .08f), sleeveDark = Hex("7A2A1F", .08f), cuff = Hex("8E3223", .08f),
                    collar = Hex("9A3726", .08f), button = Hex("5A3A24", .2f), cloth = (y, a) => Plaid(y, a, Hex("B9442F", .08f), Hex("6E241A", .08f), Hex("E8CFA0", .08f)) },
                new Shirt { id = "linen-tunic", title = "Linen tunic", tunic = true, laced = true, sleeve = Hex("EADFC2", .06f), sleeveDark = Hex("D2C4A0", .06f),
                    cuff = Hex("D8C9A5", .06f), collar = Hex("E2D5B4", .06f), button = Hex("7A4E2E", .1f),
                    cloth = (y, a) => y < .8f ? Hex("D2C4A0", .06f) : Mix(Hex("EADFC2", .06f), Hex("E2D5B6", .06f), .5f + .5f * Mathf.Sin(a * .12f)) },
                new Shirt { id = "waistcoat", title = "Green waistcoat", vest = true, sleeve = Hex("F3EFE3", .06f), sleeveDark = Hex("DCD6C6", .06f), cuff = Hex("E6E0D0", .06f),
                    collar = Hex("F6F2E8", .06f), button = Hex("D8B25A", .75f),
                    cloth = (y, a) => y > 1.17f && Mathf.Abs(Mathf.DeltaAngle(a, 90f)) < (y - 1.17f) * 170f ? Hex("F3EFE3", .06f)
                        : Mix(Hex("4F7B3C", .15f), Hex("5C8A47", .15f), .5f + .5f * Mathf.Sin(a * .09f)) },
            };
            foreach (Shirt look in shirts)
            {
                WardrobeItem item = Add(look.id, look.title, Garment.Shirt);
                item.torso = SaveMesh("Wear " + look.id + " shirt", ShirtMesh(look));
                Retire("Wear " + look.id + " torso", "Wear " + look.id + " sleeve", "Wear " + look.id + " forearm");
            }
            var trousers = new[]
            {
                new Trousers { id = "brown-trousers", title = "Brown trousers", cloth = Hex("7A5536", .06f), dark = Hex("63432A", .06f), belt = Hex("4A301F", .2f) },
                new Trousers { id = "denim", title = "Blue work trousers", seams = true, cloth = Hex("4A6891", .06f), dark = Hex("3A5478", .06f), seam = Hex("8FA9C8", .06f), belt = Hex("3E2A1C", .2f) },
                new Trousers { id = "olive", title = "Patched olive trousers", patched = true, cloth = Hex("6E7545", .05f), dark = Hex("575D35", .05f),
                    patch = Hex("B08A55", .05f), belt = Hex("5A3A24", .2f), buckle = Hex("A8A8A0", .7f) },
            };
            foreach (Trousers look in trousers)
            {
                WardrobeItem item = Add(look.id, look.title, Garment.Pants);
                item.hips = SaveMesh("Wear " + look.id + " trousers", TrousersMesh(look));
                Retire("Wear " + look.id + " hips", "Wear " + look.id + " leg", "Wear " + look.id + " shin");
            }
            Add("work-boots", "Work boots", Garment.Shoes).shoe = SaveMesh("Wear work boots", ShoeMesh("work boots", Hex("6B4428", .2f), Hex("3A2A20", .1f), Hex("573520", .2f), .23f, false, true));
            Add("leather-shoes", "Leather shoes", Garment.Shoes).shoe = SaveMesh("Wear leather shoes", ShoeMesh("leather shoes", Hex("4A2E22", .45f), Hex("2A1E18", .1f), Hex("5C3A2A", .5f), 0f, false, false));
            Add("clogs", "Wooden clogs", Garment.Shoes).shoe = SaveMesh("Wear clogs", ShoeMesh("clogs", Hex("D9A765", .25f), Hex("B9864A", .2f), Hex("C0503A", .2f), 0f, true, false));
            Add("rain-boots", "Rain boots", Garment.Shoes).shoe = SaveMesh("Wear rain boots", ShoeMesh("rain boots", Hex("E8B53A", .6f), Hex("3A3430", .2f), Hex("F2CB63", .6f), .31f, false, false));

            Add("leather-gloves", "Leather gloves", Garment.Gloves).hand = SaveMesh("Wear leather gloves", HandMesh("Wear leather gloves", Hex("8A5A35", .25f), Hex("B07A48", .2f), false, false));
            Add("garden-gloves", "Garden gloves", Garment.Gloves).hand = SaveMesh("Wear garden gloves", HandMesh("Wear garden gloves", Hex("6DA55A", .15f), Hex("E7C75A", .15f), false, false));
            Add("mittens", "Knitted mittens", Garment.Gloves).hand = SaveMesh("Wear mittens", HandMesh("Wear mittens", Hex("C14B3C", .05f), Hex("F0E6D2", .05f), true, false));
            catalog.bareHand = SaveMesh("Wear bare hand", HandMesh("Wear bare hand", Hex("F1C39C", .08f), Color.clear, false, true));

            void Bag(string id, string title, int slots, int capacity, float depth)
            {
                WardrobeItem item = Add(id, title, Garment.Bag);
                item.slots = slots; item.capacity = capacity; item.depth = depth;
                item.bag = SaveMesh("Wear " + id, BagMesh(id));
                Mesh strap = StrapMesh(id);
                item.strap = strap ? SaveMesh("Wear " + id + " strap", strap) : null;
            }
            Bag("belt-pouch", "Belt pouch", 6, 50, 0f);
            Bag("satchel", "Satchel", 12, 99, .12f);
            Bag("rucksack", "Rucksack", 18, 150, .2f);
            Bag("travel-pack", "Traveller's pack", 24, 200, .25f);

            // The imported adventurer (AnimatedWanderer) wears the same things: the clothes repaint its own atlas's swatches
            // (8 and 9 tunic and trim, 15 trousers, 19 boots, 21 gloves); hats, glasses, masks and bags are worn as they are.
            var colours = new Dictionary<string, (int cell, string hex)[]>
            {
                ["work-shirt"] = new[]{ (8, "3F8F8A"), (9, "2F706C") }, ["flannel"] = new[]{ (8, "B9442F"), (9, "7A2A1F") },
                ["linen-tunic"] = new[]{ (8, "EADFC2"), (9, "C9B58C") }, ["waistcoat"] = new[]{ (8, "4F7B3C"), (9, "F3EFE3") },
                ["brown-trousers"] = new[]{ (15, "7A5536") }, ["denim"] = new[]{ (15, "4A6891") }, ["olive"] = new[]{ (15, "6E7545") },
                ["work-boots"] = new[]{ (19, "6B4428") }, ["leather-shoes"] = new[]{ (19, "4A2E22") }, ["clogs"] = new[]{ (19, "D9A765") }, ["rain-boots"] = new[]{ (19, "E8B53A") },
                ["leather-gloves"] = new[]{ (21, "8A5A35") }, ["garden-gloves"] = new[]{ (21, "6DA55A") }, ["mittens"] = new[]{ (21, "C14B3C") },
            };
            foreach (WardrobeItem item in items)
                if (colours.TryGetValue(item.id, out var cells))
                {
                    item.puppetCells = System.Array.ConvertAll(cells, c => c.cell);
                    item.puppetColours = System.Array.ConvertAll(cells, c => Hex(c.hex));
                }
            // And the other KayKit characters' hats and outfits, which only it can wear.
            void Kay(string id, string title, Garment garment, params string[] parts)
            {
                WardrobeItem item = Add(id, title, garment);
                item.puppetParts = parts; item.puppetOnly = true;
            }
            Kay("hood", "Green hood", Garment.Hat, "Rogue_Head_Hooded");
            Kay("wizard-hat", "Wizard's hat", Garment.Hat, "Mage_Hat");
            Kay("horned-helm", "Horned helm", Garment.Hat, "Barbarian_Hat");
            Kay("knight-helm", "Knight's helm", Garment.Hat, "Knight_Helmet");
            Kay("ranger-cloak", "Ranger's cloak", Garment.Shirt, "Rogue_Cape");
            Kay("knight-mail", "Knight's mail", Garment.Shirt, "Knight_Body", "Knight_ArmLeft", "Knight_ArmRight", "Knight_Cape");
            Kay("mage-robe", "Mage's robe", Garment.Shirt, "Mage_Body", "Mage_ArmLeft", "Mage_ArmRight", "Mage_Cape");
            Kay("barbarian-furs", "Barbarian's furs", Garment.Shirt, "Barbarian_Body", "Barbarian_ArmLeft", "Barbarian_ArmRight", "Barbarian_Cape");

            catalog.items = items.ToArray();
            BakeWardrobeIcons(catalog);
            EditorUtility.SetDirty(catalog);
            return catalog;
        }

        // The meshes a garment used before it was one skinned piece.
        static void Retire(params string[] names)
        {
            foreach (string name in names)
                if (AssetDatabase.LoadAssetAtPath<Mesh>(Root + "/Meshes/" + name + ".asset")) AssetDatabase.DeleteAsset(Root + "/Meshes/" + name + ".asset");
        }

        // A KayKit piece's picture: its parts (and, for an outfit, the body under a cape) from their own model in the bind
        // pose, baked into plain meshes in the icon's pose.
        static void KayKitIcon(WardrobeItem item, Transform model)
        {
            string first = item.puppetParts[0];
            string source = first == "Rogue_Head_Hooded" ? "RogueHooded" : first.Substring(0, first.IndexOf('_'));
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(KayKitCharacters + "/" + source + ".fbx");
            if (!prefab) return;
            var go = (GameObject)Object.Instantiate(prefab, model, false);
            var shown = new HashSet<string>(item.puppetParts);
            if (item.garment == Garment.Shirt && source == "Rogue") shown.UnionWith(new[]{ "Rogue_Body", "Rogue_ArmLeft", "Rogue_ArmRight" });
            Material skin = StorybookTextured("Wanderer " + AtlasOf(source), Atlas(AtlasOf(source)), Color.white);
            foreach (Renderer r in go.GetComponentsInChildren<Renderer>(true))
            {
                if (!shown.Contains(r.name)) continue;
                Mesh mesh;
                if (r is SkinnedMeshRenderer skinned) { mesh = new Mesh(); skinned.BakeMesh(mesh, true); }
                else mesh = r.GetComponent<MeshFilter>().sharedMesh;
                var piece = new GameObject("Piece", typeof(MeshFilter), typeof(MeshRenderer));
                piece.transform.SetParent(model, false);
                piece.transform.SetPositionAndRotation(r.transform.position, r.transform.rotation);
                piece.transform.localScale = r is SkinnedMeshRenderer ? Vector3.one : r.transform.lossyScale;
                piece.GetComponent<MeshFilter>().sharedMesh = mesh;
                piece.GetComponent<MeshRenderer>().sharedMaterial = skin;
            }
            Object.DestroyImmediate(go);
        }

        static void BakeWardrobeIcons(WardrobeCatalog catalog)
        {
            Directory.CreateDirectory(IconFolder + "/Wardrobe");
            Vector3 look = new Vector3(.6f * Mathf.Cos(25f * Mathf.Deg2Rad), -Mathf.Sin(25f * Mathf.Deg2Rad), .8f * Mathf.Cos(25f * Mathf.Deg2Rad));
            Quaternion view = Quaternion.LookRotation(look, Vector3.up);
            var camera = new GameObject("Icon camera") { hideFlags = HideFlags.HideAndDontSave }.AddComponent<Camera>();
            camera.orthographic = true; camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = Color.clear;
            camera.allowHDR = false; camera.allowMSAA = false; camera.nearClipPlane = .01f; camera.farClipPlane = 20f;
            var data = camera.gameObject.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>(); data.renderPostProcessing = false; data.renderShadows = false;
            camera.transform.rotation = view;
            foreach (WardrobeItem item in catalog.items)
            {
                var model = new GameObject(item.id + " icon model") { hideFlags = HideFlags.HideAndDontSave }.transform;
                // Posed in the icon camera's frame: clothes turned three-quarters towards the viewer, bags from behind.
                Quaternion pose = item.garment switch
                {
                    Garment.Bag => Quaternion.Euler(0, -28f, 0),
                    Garment.Shoes => Quaternion.Euler(0, 118f, 0),
                    Garment.Face => Quaternion.Euler(0, 158f, 0),
                    Garment.Gloves => Quaternion.Euler(-10f, 180f, 0),
                    _ => Quaternion.Euler(0, 150f, 0),
                };
                model.SetPositionAndRotation(IconStudio, view * pose);
                void Piece(Mesh mesh, Vector3 at, Vector3 scale) { if (mesh) MeshObject("Piece", mesh, at, scale, CraftMat, model); }
                if (item.puppetOnly && item.puppetParts != null && item.puppetParts.Length > 0) KayKitIcon(item, model);
                else switch (item.garment)
                {
                    // The skinned shirt and trousers are modelled where they are worn, so they are drawn as they are.
                    case Garment.Shirt: Piece(item.torso, Vector3.zero, Vector3.one); break;
                    case Garment.Pants: Piece(item.hips, Vector3.zero, Vector3.one); break;
                    case Garment.Shoes:
                        foreach (float side in new[]{ -1f, 1f }) Piece(item.shoe, new Vector3(side * LegAxis, KneeY, 0), new Vector3(side, 1f, 1f));
                        break;
                    case Garment.Gloves:
                        foreach (float side in new[]{ -1f, 1f }) Piece(item.hand, new Vector3(side * .1f, 0, 0), new Vector3(side * HandSize, HandSize, HandSize));
                        break;
                    case Garment.Bag: Piece(item.bag, SatchelAt, SatchelScale); break;
                    default: Piece(item.head, Vector3.zero, Vector3.one); break;
                }
                foreach (Renderer renderer in model.GetComponentsInChildren<Renderer>()) renderer.shadowCastingMode = ShadowCastingMode.Off;
                Frame(camera, model);
                SaveIcon(camera, "Wardrobe/" + item.id);
                Object.DestroyImmediate(model.gameObject);
                item.icon = AssetDatabase.LoadAssetAtPath<Sprite>(IconFolder + "/Wardrobe/" + item.id + ".png");
            }
            Object.DestroyImmediate(camera.gameObject);
        }
    }
}
