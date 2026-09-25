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
    // The wanderer: a hand-modelled body whose clothes are swapped part by part, the wardrobe of things to wear,
    // and the tools that ride on the body while they sit in the quick slots.
    public static partial class VillageBuilder
    {
        const string WardrobeFolder = Root + "/Wardrobe";
        // Every part keeps the box it has always had: the rig reads arm lengths from these scales and the play
        // check probes them as solids. The meshes are authored in metres, in model space, and stored in those boxes.
        static readonly Vector3 TunicAt = new Vector3(0, .95f, 0), TunicScale = new Vector3(.6f, .7f, .4f);
        static readonly Vector3 SleeveAt = new Vector3(.31f, 1.08f, 0), SleeveScale = new Vector3(.17f, .34f, .21f);
        static readonly Vector3 ForearmAt = new Vector3(.31f, .74f, .01f), ForearmScale = new Vector3(.14f, .32f, .16f);
        static readonly Vector3 HandAt = new Vector3(.31f, .55f, .02f);
        const float HandSize = .17f, TorsoDepth = .74f, LegAxis = .14f, KneeY = .33f;
        static readonly Vector3 BootAt = new Vector3(.18f, .25f, .045f), BootScale = new Vector3(.23f, .5f, .34f);
        static readonly Vector3 HeadAt = new Vector3(0, 1.53f, 0), HipsAt = new Vector3(0, .58f, 0);
        static readonly Vector3 SatchelAt = new Vector3(0, 1f, -.28f), SatchelScale = new Vector3(.42f, .44f, .22f);
        static readonly Vector3 HeadRadius = new Vector3(.232f, .236f, .222f), HeadCentre = new Vector3(0, .005f, 0);
        static readonly Vector2[] Torso =
        {
            V(0, .61f), V(.252f, .615f), V(.262f, .64f), V(.25f, .72f), V(.246f, .8f), V(.256f, .92f), V(.272f, 1.04f),
            V(.273f, 1.14f), V(.27f, 1.2f), V(.24f, 1.25f), V(.17f, 1.29f), V(.1f, 1.312f), V(0, 1.32f),
        };
        static Vector2 V(float x, float y) => new Vector2(x, y);
        static Matrix4x4 Fit(Vector3 at, Vector3 scale) => Matrix4x4.Scale(new Vector3(1f / scale.x, 1f / scale.y, 1f / scale.z)) * Matrix4x4.Translate(-at);
        static bool Odd(float angle, int sides) => Mathf.RoundToInt(angle * sides / (Mathf.PI * 2f)) % 2 == 1;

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

            Part("Tunic", null, TunicAt, TunicScale);
            Part("Head", SaveMesh("Wanderer head", HeadMesh()), HeadAt, Vector3.one);
            foreach (string worn in new[]{ "Head hat", "Head glasses", "Head mouth", "Head mask" }) Part(worn, null, HeadAt, Vector3.one);
            Part("Hips", null, HipsAt, Vector3.one);
            foreach (float side in new[]{ -1f, 1f })
            {
                // The thigh keeps the old leg box; the shin hangs from the knee and carries the shoe. The left leg is the
                // right one mirrored, so each is drawn a little in from its box, under the hip.
                Part("Boot", null, new Vector3(side * BootAt.x, BootAt.y, BootAt.z), new Vector3(side * BootScale.x, BootScale.y, BootScale.z));
                GameObject shin = Part("Shin", null, new Vector3(side * LegAxis, KneeY, 0), new Vector3(side, 1f, 1f));
                Part("Shoe", null, Vector3.zero, Vector3.one, shin.transform);
            }
            Part("Satchel", null, SatchelAt, SatchelScale);
            Part("Bag strap", null, Vector3.zero, Vector3.one);
            foreach (float side in new[]{ -1f, 1f })
            {
                Part("Sleeve", null, new Vector3(side * SleeveAt.x, SleeveAt.y, SleeveAt.z), SleeveScale);
                Part("Forearm", null, new Vector3(side * ForearmAt.x, ForearmAt.y, ForearmAt.z), ForearmScale);
                Part("Hand", null, new Vector3(side * HandAt.x, HandAt.y, HandAt.z), new Vector3(side * HandSize, HandSize, HandSize));
            }

            var wardrobe = player.GetComponent<Wardrobe>();
            if (!wardrobe) wardrobe = player.gameObject.AddComponent<Wardrobe>();
            wardrobe.catalog = catalog;
            var belt = player.GetComponent<PlayerToolbelt>();
            if (!belt) belt = player.gameObject.AddComponent<PlayerToolbelt>();

            // A long tool rides slung across the back, over the bag, head up behind the right shoulder.
            Quaternion slung = Quaternion.AngleAxis(-30f, Vector3.forward) * Quaternion.AngleAxis(180f, Vector3.up);
            WardrobeItem bag = catalog.Find(wardrobe.bag);
            float depth = bag != null ? bag.depth : .15f;
            GameObject back = Part("Holster back", CarriedTool("Slung hoe", ToolKind.Hoe),
                new Vector3(0, .97f, Wardrobe.BackHolsterZ - depth) - slung * new Vector3(0, .28f, 0), Vector3.one);
            back.transform.localRotation = slung;
            // A short one is pushed through the back of the belt, head at the right hip where the right hand finds it,
            // handle slanting down across the seat and clear of the legs, blade facing out. The axe is as long as the
            // wanderer's legs, so the one on the belt is drawn hatchet-sized and grows to full size as it comes out.
            const float hatchet = .72f;
            Vector3 eye = new Vector3(.22f, .74f, -.2f), slant = new Vector3(-.8f, -.56f, -.05f).normalized;
            Vector3 up = -slant, blade = Vector3.ProjectOnPlane(new Vector3(0, .35f, -1f), up).normalized;
            Quaternion tucked = Quaternion.LookRotation(Vector3.Cross(blade, up), up);
            GameObject waist = Part("Hips axe", CarriedTool("Tucked axe", ToolKind.Axe), eye - tucked * new Vector3(0, .63f * hatchet, 0), Vector3.one * hatchet);
            waist.transform.localRotation = tucked;
            GameObject seeds = Part("Seed pouch", SeedPouchHolster(), Vector3.zero, Vector3.one);
            belt.hoeHolster = back; belt.axeHolster = waist; belt.seedHolster = seeds;
            wardrobe.Apply();
            EditorUtility.SetDirty(wardrobe); EditorUtility.SetDirty(belt);
        }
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
        // The seed pouch hangs at the right hip from a strap over the left shoulder.
        static Mesh SeedPouchHolster()
        {
            var s = new Sculpt();
            Color strap = Hex("A8763F", .15f), edge = Hex("8A5E32", .15f);
            var spine = new List<Vector3> { new Vector3(.2f, .745f, .19f) };
            for (int i = 0; i <= 12; i++) spine.Add(Wrap(Mathf.Lerp(38f, 116f, i / 12f), Mathf.Lerp(.8f, 1.22f, i / 12f), .026f));
            spine.Add(new Vector3(-.155f, 1.29f, .05f)); spine.Add(new Vector3(-.155f, 1.3f, -.04f));
            for (int i = 0; i <= 12; i++) spine.Add(Wrap(Mathf.Lerp(242f, 322f, i / 12f), Mathf.Lerp(1.2f, .8f, i / 12f), .026f));
            for (int i = 1; i <= 4; i++) spine.Add(Wrap(Mathf.Lerp(322f, 392f, i / 4f), .78f, .026f));
            spine.Add(new Vector3(.22f, .745f, .17f));
            s.Tube(spine.ToArray(), t => .013f, 6, t => Odd(t * 80f, 2) ? strap : edge);
            Mesh strapMesh = s.Build("Seed pouch strap"), pouch = SeedPouchMesh(true);
            var mesh = new Mesh();
            mesh.CombineMeshes(new[]
            {
                new CombineInstance { mesh = strapMesh, transform = Matrix4x4.identity },
                new CombineInstance { mesh = pouch, transform = Matrix4x4.TRS(new Vector3(.21f, .6f, .2f), Quaternion.Euler(6f, -20f, -8f), Vector3.one * .5f) },
            }, true, true);
            mesh.RecalculateNormals(); mesh.RecalculateBounds();
            Object.DestroyImmediate(strapMesh); Object.DestroyImmediate(pouch);
            return SaveMesh("Seed pouch on strap", mesh);
        }
        // How far out the torso is at a height, from the shirt's profile.
        static float TorsoRadius(float y)
        {
            for (int i = 1; i < Torso.Length; i++)
                if (y <= Torso[i].y) return Mathf.Lerp(Torso[i - 1].x, Torso[i].x, Mathf.InverseLerp(Torso[i - 1].y, Torso[i].y, y));
            return 0f;
        }
        // A point on the torso, `lift` off it: angle 0 is the right side, 90 the chest, 270 the back.
        static Vector3 Wrap(float angle, float y, float lift)
        {
            float r = TorsoRadius(y) + lift, a = angle * Mathf.Deg2Rad;
            return new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r * TorsoDepth);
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

        // ---- Head: round, rosy-cheeked, with chestnut hair. Hats and face coverings are separate parts on top.
        static Mesh HeadMesh()
        {
            var s = new Sculpt(); var rng = new System.Random(4);
            Color skin = Hex("F1C39C", .08f), shade = Hex("DFA27E", .08f), blush = Hex("F29A86", .08f), lip = Hex("A0503F", .15f);
            Color iris = Hex("2B1E17", .85f), glint = Hex("FFFFFF", .9f), brow = Hex("5A3520", .05f);
            s.Blob(HeadCentre, HeadRadius, 24, 16, rng, d =>
            {
                float cheek = Mathf.Clamp01(1f - Vector2.Distance(new Vector2(Mathf.Abs(d.x), d.y), new Vector2(.52f, -.3f)) / .3f) * Mathf.Clamp01(d.z * 2f);
                return Mix(Mix(skin, shade, Mathf.Clamp01(-d.y - .45f) * .7f), blush, cheek * .6f);
            }, 0f);
            s.Blob(new Vector3(0, -.04f, .212f), new Vector3(.034f, .028f, .03f), 10, 6, rng, d => Mix(skin, blush, .2f), 0f);
            foreach (float side in new[]{ -1f, 1f })
            {
                s.Blob(new Vector3(side * .222f, -.015f, -.01f), new Vector3(.03f, .056f, .042f), 10, 7, rng, d => d.x * side > .3f ? skin : shade, 0f);
                s.Blob(new Vector3(side * .086f, 0f, .196f), new Vector3(.029f, .042f, .02f), 12, 8, rng, d => iris, 0f);
                s.Blob(new Vector3(side * .086f + .011f, .016f, .213f), new Vector3(.009f, .011f, .005f), 6, 4, rng, d => glint, 0f);
                s.Tube(Curve(new Vector3(side * .05f, .07f, .205f), new Vector3(side * .088f, .088f, .208f), new Vector3(side * .125f, .074f, .19f), 5), t => .0085f, 5, t => brow);
            }
            s.Tube(Curve(new Vector3(-.032f, -.1f, .201f), new Vector3(0, -.114f, .206f), new Vector3(.032f, -.1f, .201f), 6), t => .0065f, 5, t => lip);
            // Hair: a shell with a fringe in front, down over the tops of the ears and to the nape behind.
            Color hair = Hex("7B4A2B", .2f), light = Hex("A06839", .2f), dark = Hex("58331D", .15f);
            Shell(s, -180f, 180f, az => 0f,
                az => 98f - 34f * Mathf.Cos(az * Mathf.Deg2Rad) + (Mathf.Abs(az) < 60f ? 7f * Mathf.Abs(Mathf.Sin(az * Mathf.Deg2Rad * 5f)) : 0f),
                36, 9, (az, t) => Mix(Mix(dark, light, .5f + .5f * Mathf.Sin(az * .16f + t * 3f)), dark, t * t * .5f),
                (az, t) => 1.065f + .022f * Mathf.Sin(az * Mathf.Deg2Rad * 7f) * t + .01f * (1f - t));
            return s.Build("Wanderer head");
        }

        // ---- Shirts. cloth(y, angle) paints the torso; angle is 0 at the right side and 90 degrees at the chest.
        sealed class Shirt
        {
            public string id, title;
            public Func<float, float, Color> cloth;
            public Color sleeve, sleeveDark, cuff, collar, button, skin = Hex("F1C39C", .08f);
            public bool rolled, tunic, laced, pocket, striped;
        }
        static Mesh ShirtTorso(Shirt look)
        {
            var s = new Sculpt(); Matrix4x4 fit = Fit(TunicAt, TunicScale); var rng = new System.Random(7);
            Vector2[] profile = look.tunic
                ? new[]{ V(0, .5f), V(.272f, .505f), V(.279f, .54f), V(.262f, .64f) }
                : new[]{ Torso[0], Torso[1], Torso[2] };
            var full = new List<Vector2>(profile);
            for (int i = 3; i < Torso.Length; i++) full.Add(Torso[i]);
            Vector2[] rows = Densify(full.ToArray(), .03f);
            s.At(fit * Matrix4x4.Scale(new Vector3(1, 1, TorsoDepth)));
            s.Lathe(rows, 28, (t, a) => look.cloth(rows[Mathf.RoundToInt(t * (rows.Length - 1))].y, a * Mathf.Rad2Deg));
            s.At(fit);
            foreach (float side in new[]{ -1f, 1f })
                s.Blob(new Vector3(side * .25f, 1.2f, 0), new Vector3(.08f, .062f, .095f), 14, 8, rng, d => look.cloth(1.2f, side > 0 ? 0f : 180f), 0f);
            // Neck, then the collar points folded down over the chest.
            s.Lathe(new[]{ V(.07f, 1.24f), V(.068f, 1.36f), V(0, 1.37f) }, 12, (t, a) => look.skin);
            foreach (float side in new[]{ -1f, 1f })
                s.Leaf(Curve(new Vector3(side * .03f, 1.31f, .075f), new Vector3(side * .07f, 1.28f, .13f), new Vector3(side * .1f, 1.235f, .168f), 5),
                    new Vector3(side * .2f, .5f, 1f), t => .036f * (1f - t * .55f), .15f, (t, e) => e > .8f ? Shade(look.collar, .85f) : look.collar);
            float Front(float x, float y) => TorsoDepth * Mathf.Sqrt(Mathf.Max(0f, TorsoRadius(y) * TorsoRadius(y) - x * x));
            if (look.laced)
            {
                // An open neck laced across with a cord.
                for (int i = 0; i < 3; i++)
                {
                    float y = 1.2f - i * .045f;
                    s.Tube(new[]{ new Vector3(-.03f, y, Front(.03f, y) + .006f), new Vector3(0, y - .012f, Front(0, y) + .01f), new Vector3(.03f, y - .024f, Front(.03f, y) + .006f) },
                        t => .005f, 4, t => look.button);
                }
            }
            else
                for (int i = 0; i < 4; i++)
                {
                    float y = 1.2f - i * .1f;
                    s.Blob(new Vector3(0, y, Front(0, y) + .004f), new Vector3(.013f, .013f, .007f), 8, 5, rng, d => look.button, 0f);
                }
            if (look.pocket)
            {
                float x = -.12f, y = 1.07f, z = Front(x, y), r = TorsoRadius(y);
                float yaw = Mathf.Atan2(x / (r * r), z / (TorsoDepth * TorsoDepth * r * r)) * Mathf.Rad2Deg;
                Quaternion face = Quaternion.Euler(0, yaw, 0);
                Color pocket = look.cloth(y, 110f);
                s.Block(new Vector3(x, y, z + .004f), new Vector3(.09f, .085f, .012f), face, Shade(pocket, .92f));
                s.Block(new Vector3(x, y + .038f, z + .012f), new Vector3(.094f, .03f, .012f), face, Shade(pocket, .8f));
            }
            return s.Build("Wear " + look.id + " torso");
        }
        static Mesh SleeveMesh(Shirt look)
        {
            var s = new Sculpt(); s.At(Fit(SleeveAt, SleeveScale)); var rng = new System.Random(3);
            Color Band(float t) => look.striped ? Mix(look.sleeve, look.sleeveDark, Mathf.Clamp01(Mathf.Sin(t * 22f) * 2f) * .35f) : look.sleeve;
            s.Blob(SleeveAt + new Vector3(0, .1f, 0), new Vector3(.07f, .062f, .075f), 16, 9, rng, d => look.sleeve, 0f);
            s.Tube(new[]{ SleeveAt + new Vector3(0, .12f, 0), SleeveAt + new Vector3(0, -.03f, 0), SleeveAt + new Vector3(0, -.175f, 0) }, t => Mathf.Lerp(.067f, .057f, t), 12, Band);
            return s.Build("Wear " + look.id + " sleeve");
        }
        static Mesh ForearmMesh(Shirt look)
        {
            var s = new Sculpt(); Matrix4x4 fit = Fit(ForearmAt, ForearmScale); s.At(fit); var rng = new System.Random(5);
            Vector3 c = ForearmAt;
            if (look.rolled)
            {
                // Sleeves rolled to the elbow: bare forearm, a fat turned-back cuff.
                s.Blob(c + new Vector3(0, .165f, 0), Vector3.one * .054f, 10, 6, rng, d => look.skin, 0f);
                s.Tube(new[]{ c + new Vector3(0, .16f, 0), c + new Vector3(0, .02f, 0), c + new Vector3(0, -.15f, 0) }, t => Mathf.Lerp(.052f, .042f, t), 10, t => look.skin);
                s.At(fit * Matrix4x4.Translate(c));
                s.Lathe(new[]{ V(.058f, .09f), V(.068f, .1f), V(.07f, .15f), V(.064f, .172f), V(0, .174f) }, 12, (t, a) => t < .3f ? Mix(look.cuff, look.sleeveDark, .3f) : look.cuff);
            }
            else
            {
                s.Blob(c + new Vector3(0, .165f, 0), Vector3.one * .057f, 10, 6, rng, d => look.sleeve, 0f);
                s.Tube(new[]{ c + new Vector3(0, .17f, 0), c + new Vector3(0, .03f, 0), c + new Vector3(0, -.105f, 0) }, t => Mathf.Lerp(.056f, .049f, t), 10, t => look.sleeve);
                s.Tube(new[]{ c + new Vector3(0, -.11f, 0), c + new Vector3(0, -.155f, 0) }, t => .045f, 10, t => look.skin);
                s.At(fit * Matrix4x4.Translate(c));
                s.Lathe(new[]{ V(.05f, -.14f), V(.056f, -.135f), V(.056f, -.098f), V(.049f, -.092f) }, 12, (t, a) => look.cuff);
            }
            return s.Build("Wear " + look.id + " forearm");
        }

        // ---- Hands: a closed fist round the handle line (the handle runs front to back through the centre).
        static Mesh HandMesh(string name, Color main, Color cuff, bool mitten, bool bare)
        {
            var s = new Sculpt(); s.At(Matrix4x4.Scale(Vector3.one / HandSize)); var rng = new System.Random(9);
            Color knuckle = Shade(main, .94f);
            s.Blob(new Vector3(0, -.012f, 0), mitten ? new Vector3(.05f, .062f, .06f) : new Vector3(.046f, .056f, .056f), 14, 10, rng, d => main, 0f);
            if (!mitten)
                for (int k = 0; k < 4; k++)
                    s.Blob(new Vector3(.03f, -.05f, -.03f + k * .02f), new Vector3(.018f, .019f, .012f), 8, 6, rng, d => knuckle, 0f);
            s.Blob(new Vector3(-.024f, -.004f, .043f), new Vector3(.019f, .03f, .02f), 8, 6, rng, d => main, 0f);
            if (!bare)
                s.Lathe(new[]{ V(.046f, .02f), V(.06f, .028f), V(.066f, .07f), V(.056f, .076f), V(0, .077f) }, 12, (t, a) => cuff);
            return s.Build(name);
        }

        // ---- Trousers: the seat and belt on the hips, and one leg, mirrored for the other.
        sealed class Trousers
        {
            public string id, title;
            public Color cloth, dark, seam, belt, buckle = Hex("D8B25A", .75f), patch;
            public bool seams, patched;
        }
        static Mesh HipsMesh(Trousers look)
        {
            var s = new Sculpt();
            s.At(Matrix4x4.Translate(-HipsAt) * Matrix4x4.Scale(new Vector3(1, 1, TorsoDepth)));
            s.Lathe(new[]{ V(0, .42f), V(.17f, .43f), V(.232f, .48f), V(.255f, .55f), V(.258f, .62f), V(.25f, .66f), V(0, .67f) }, 24,
                (t, a) => look.seams && (Odd(a, 24) && Mathf.Abs(Mathf.Cos(a)) > .95f) ? look.seam : look.cloth);
            s.Lathe(new[]{ V(.262f, .598f), V(.271f, .603f), V(.271f, .652f), V(.262f, .657f) }, 24, (t, a) => look.belt);
            s.At(Matrix4x4.Translate(-HipsAt));
            float front = .271f * TorsoDepth;
            s.Block(new Vector3(0, .627f, front + .005f), new Vector3(.07f, .058f, .014f), look.buckle);
            s.Block(new Vector3(0, .627f, front + .009f), new Vector3(.045f, .034f, .012f), look.belt);
            return s.Build("Wear " + look.id + " hips");
        }
        static Mesh LegMesh(Trousers look)
        {
            var s = new Sculpt(); s.At(Fit(BootAt, BootScale) * Matrix4x4.Translate(new Vector3(LegAxis, 0, 0)));
            Vector2[] rows = Densify(new[]{ V(0, .29f), V(.086f, .295f), V(.093f, .33f), V(.095f, .42f), V(.104f, .52f), V(.109f, .6f), V(.1f, .66f), V(0, .67f) }, .04f);
            s.Lathe(rows, 16, (t, a) => look.seams && Mathf.Abs(Mathf.Cos(a)) > .97f ? look.seam : look.cloth);
            return s.Build("Wear " + look.id + " leg");
        }
        // The lower leg, in the shin's own space: the knee at the origin, the trouser hem at the ankle.
        static Mesh ShinMesh(Trousers look)
        {
            var s = new Sculpt(); s.At(Matrix4x4.Translate(new Vector3(0, -KneeY, 0))); var rng = new System.Random(6);
            bool Front(Vector3 d) => d.z > .55f && Mathf.Abs(d.x) < .7f;
            s.Blob(new Vector3(0, KneeY, .004f), new Vector3(.094f, .075f, .098f), 16, 9, rng, d => look.patched && Front(d) ? look.patch : look.cloth, 0f);
            Vector2[] rows = Densify(new[]{ V(0, .13f), V(.087f, .132f), V(.094f, .15f), V(.093f, .19f), V(.088f, .21f), V(.089f, .3f), V(.092f, .34f), V(0, .35f) }, .04f);
            s.Lathe(rows, 16, (t, a) =>
            {
                float y = rows[Mathf.RoundToInt(t * (rows.Length - 1))].y;
                if (y < .2f && y > .13f) return look.dark;
                if (look.patched && y > .26f && Mathf.Abs(Mathf.DeltaAngle(a * Mathf.Rad2Deg, 90f)) < 40f) return look.patch;
                if (look.seams && Mathf.Abs(Mathf.Cos(a)) > .97f) return look.seam;
                return look.cloth;
            });
            return s.Build("Wear " + look.id + " shin");
        }

        // ---- Footwear, in the leg's box, round the same axis.
        static Mesh ShoeMesh(string id, Color upper, Color sole, Color trim, float shaft, bool clog, bool laces)
        {
            Matrix4x4 knee = Matrix4x4.Translate(new Vector3(0, -KneeY, 0));
            var s = new Sculpt(); s.At(knee); var rng = new System.Random(11);
            if (clog)
            {
                s.Pillow(new Vector3(0, .03f, .03f), new Vector3(.068f, .03f, .14f), 3.5f, 16, 8, d => Shade(upper, .82f));
                s.Blob(new Vector3(0, .085f, .04f), new Vector3(.066f, .068f, .135f), 16, 10, rng, d => d.y > .7f ? Shade(upper, 1.08f) : upper, 0f);
                s.Blob(new Vector3(0, .085f, .17f), new Vector3(.03f, .03f, .035f), 8, 6, rng, d => upper, 0f);
                s.Blob(new Vector3(0, .14f, .01f), new Vector3(.058f, .02f, .07f), 10, 6, rng, d => trim, 0f);
            }
            else
            {
                s.Pillow(new Vector3(0, .02f, .03f), new Vector3(.066f, .021f, .132f), 3.5f, 16, 8, d => sole);
                s.Blob(new Vector3(0, .07f, .035f), new Vector3(.062f, .058f, .118f), 16, 10, rng, d => d.z > .72f && d.y < .6f ? trim : upper, 0f);
            }
            if (shaft > .12f)
            {
                s.At(knee);
                s.Lathe(new[]{ V(.066f, .06f), V(.079f, .09f), V(.082f, shaft - .025f), V(.09f, shaft - .012f), V(.09f, shaft), V(.08f, shaft), V(0, shaft - .01f) }, 14,
                    (t, a) => t > .5f && t < .9f ? trim : upper);
            }
            if (laces)
                for (int i = 0; i < 3; i++)
                {
                    float y = .1f + i * .038f;
                    s.Tube(new[]{ new Vector3(-.04f, y, .064f), new Vector3(0, y + .008f, .084f), new Vector3(.04f, y + .016f, .064f) }, t => .0045f, 4, t => Hex("EAD9B5", .1f));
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
            var s = new Sculpt(); s.At(Fit(SatchelAt, SatchelScale)); var rng = new System.Random(21);
            Color leather = Hex("8E5A34", .25f), dark = Hex("6E4226", .25f), brass = Hex("D8B25A", .75f);
            switch (id)
            {
                case "belt-pouch":
                    s.Pillow(new Vector3(-.17f, .6f, .19f), new Vector3(.068f, .062f, .038f), 4f, 16, 10, d => leather);
                    s.Pillow(new Vector3(-.17f, .638f, .226f), new Vector3(.07f, .034f, .008f), 4f, 16, 6, d => dark);
                    s.Blob(new Vector3(-.17f, .622f, .236f), Vector3.one * .01f, 6, 4, rng, d => brass, 0f);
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
                        s.Tube(new[]{ new Vector3(side * .225f, .74f, -.3f), new Vector3(side * .232f, 1.1f, -.31f), new Vector3(side * .225f, 1.46f, -.3f) }, t => .016f, 6, t => wood);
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
            List<Vector3> Over(float side, float back, float front)
            {
                var path = new List<Vector3>();
                for (int i = 0; i <= 3; i++) path.Add(Wrap(Mathf.Lerp(back, back + side * -10f, i / 3f), Mathf.Lerp(1.12f, 1.22f, i / 3f), .016f));
                path.Add(new Vector3(side * .155f, 1.29f, -.05f)); path.Add(new Vector3(side * .155f, 1.3f, .03f));
                path.Add(Wrap(front, 1.22f, .016f));
                return path;
            }
            if (id == "satchel")
            {
                var path = new List<Vector3> { new Vector3(.13f, 1.12f, -.3f) };
                path.AddRange(Over(1f, 300f, 64f));
                for (int i = 1; i <= 14; i++) path.Add(Wrap(Mathf.Lerp(64f, 152f, i / 14f), Mathf.Lerp(1.22f, .8f, i / 14f), .016f));
                for (int i = 1; i <= 6; i++) path.Add(Wrap(Mathf.Lerp(152f, 222f, i / 6f), Mathf.Lerp(.8f, .84f, i / 6f), .016f));
                path.Add(new Vector3(-.14f, .88f, -.3f));
                s.Tube(path.ToArray(), t => .015f, 6, paint);
            }
            else if (id == "rucksack" || id == "travel-pack")
            {
                float bagZ = id == "rucksack" ? -.26f : -.27f;
                foreach (float side in new[]{ -1f, 1f })
                {
                    float Side(float angle) => side > 0 ? angle : 180f - angle;
                    var path = new List<Vector3> { new Vector3(side * .1f, 1.2f, bagZ) };
                    path.AddRange(Over(side, Side(302f), Side(66f)));
                    for (int i = 1; i <= 6; i++) path.Add(Wrap(Side(Mathf.Lerp(66f, 40f, i / 6f)), Mathf.Lerp(1.22f, .88f, i / 6f), .016f));
                    for (int i = 1; i <= 5; i++) path.Add(Wrap(Side(Mathf.Lerp(40f, -35f, i / 5f)), .86f, .016f));
                    path.Add(new Vector3(side * .15f, .84f, bagZ - .03f));
                    s.Tube(path.ToArray(), t => .017f, 6, paint);
                }
                if (id == "travel-pack")
                {
                    var chest = new List<Vector3>();
                    for (int i = 0; i <= 8; i++) chest.Add(Wrap(Mathf.Lerp(122f, 58f, i / 8f), 1.1f, .022f));
                    s.Tube(chest.ToArray(), t => .012f, 5, t => strap);
                    s.Block(Wrap(90f, 1.1f, .03f), new Vector3(.03f, .028f, .01f), Hex("D8B25A", .75f));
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
                    cloth = (y, a) => y < .66f ? Hex("2F706C", .1f) : Mix(Hex("3F8F8A", .1f), Hex("48998F", .1f), .5f + .5f * Mathf.Sin(a * .05f)) },
                new Shirt { id = "flannel", title = "Red flannel", striped = true, sleeve = Hex("B9442F", .08f), sleeveDark = Hex("7A2A1F", .08f), cuff = Hex("8E3223", .08f),
                    collar = Hex("9A3726", .08f), button = Hex("5A3A24", .2f), cloth = (y, a) => Plaid(y, a, Hex("B9442F", .08f), Hex("6E241A", .08f), Hex("E8CFA0", .08f)) },
                new Shirt { id = "linen-tunic", title = "Linen tunic", tunic = true, laced = true, sleeve = Hex("EADFC2", .06f), sleeveDark = Hex("D2C4A0", .06f),
                    cuff = Hex("D8C9A5", .06f), collar = Hex("E2D5B4", .06f), button = Hex("7A4E2E", .1f),
                    cloth = (y, a) => y < .56f ? Hex("D2C4A0", .06f) : Mix(Hex("EADFC2", .06f), Hex("E2D5B6", .06f), .5f + .5f * Mathf.Sin(a * .12f)) },
                new Shirt { id = "waistcoat", title = "Green waistcoat", sleeve = Hex("F3EFE3", .06f), sleeveDark = Hex("DCD6C6", .06f), cuff = Hex("E6E0D0", .06f),
                    collar = Hex("F6F2E8", .06f), button = Hex("D8B25A", .75f),
                    cloth = (y, a) => y > .98f && Mathf.Abs(Mathf.DeltaAngle(a, 90f)) < (y - .98f) * 120f ? Hex("F3EFE3", .06f)
                        : Mix(Hex("4F7B3C", .15f), Hex("5C8A47", .15f), .5f + .5f * Mathf.Sin(a * .09f)) },
            };
            foreach (Shirt look in shirts)
            {
                WardrobeItem item = Add(look.id, look.title, Garment.Shirt);
                item.torso = SaveMesh("Wear " + look.id + " torso", ShirtTorso(look));
                item.sleeve = SaveMesh("Wear " + look.id + " sleeve", SleeveMesh(look));
                item.forearm = SaveMesh("Wear " + look.id + " forearm", ForearmMesh(look));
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
                item.hips = SaveMesh("Wear " + look.id + " hips", HipsMesh(look));
                item.leg = SaveMesh("Wear " + look.id + " leg", LegMesh(look));
                item.shin = SaveMesh("Wear " + look.id + " shin", ShinMesh(look));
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
            Bag("satchel", "Satchel", 12, 99, .15f);
            Bag("rucksack", "Rucksack", 18, 150, .24f);
            Bag("travel-pack", "Traveller's pack", 24, 200, .3f);

            catalog.items = items.ToArray();
            BakeWardrobeIcons(catalog);
            EditorUtility.SetDirty(catalog);
            return catalog;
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
                switch (item.garment)
                {
                    case Garment.Shirt:
                        Piece(item.torso, TunicAt, TunicScale);
                        foreach (float side in new[]{ -1f, 1f })
                        {
                            Piece(item.sleeve, new Vector3(side * SleeveAt.x, SleeveAt.y, 0), SleeveScale);
                            Piece(item.forearm, new Vector3(side * ForearmAt.x, ForearmAt.y, ForearmAt.z), ForearmScale);
                        }
                        break;
                    case Garment.Pants:
                        Piece(item.hips, HipsAt, Vector3.one);
                        foreach (float side in new[]{ -1f, 1f })
                        {
                            Piece(item.leg, new Vector3(side * BootAt.x, BootAt.y, BootAt.z), new Vector3(side * BootScale.x, BootScale.y, BootScale.z));
                            Piece(item.shin, new Vector3(side * LegAxis, KneeY, 0), new Vector3(side, 1f, 1f));
                        }
                        break;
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
