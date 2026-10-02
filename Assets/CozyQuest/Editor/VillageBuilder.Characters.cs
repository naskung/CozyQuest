using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;
using Act = CozyQuest.AnimatedWanderer.Act;

namespace CozyQuest.Editor
{
    // The imported CC0 characters (see Documentation/FREE_CHARACTER_ASSETS.md): the wanderer shown as a KayKit adventurer,
    // three villagers made from one KayKit model in different colours and with different things in hand, and a few
    // Quaternius animals and monsters about the village. Materials are the storybook light on each model's own texture
    // or colours; the Animator controllers are built here from the packs' clips.
    public static partial class VillageBuilder
    {
        const string KayKitCharacters = Root + "/Imported/KayKit/Adventurers/Characters", KayKitAccessories = Root + "/Imported/KayKit/Adventurers/Accessories";
        const string QuaterniusFolder = Root + "/Imported/Quaternius", CharactersFolder = Root + "/Characters";
        /// <summary>A KayKit character is about 2.2 units tall with a big head; this makes the wanderer about 1.7 m.</summary>
        const float PuppetScale = .78f;
        const string PlayerModel = "Rogue", VillagerModel = "Rogue";
        // Parts borrowed from the other KayKit characters (they share the Rogue's skeleton), for the wardrobe to show:
        // which character, which part, and whether it is painted from the Rogue's own atlas (so the colours repaint it).
        static readonly (string model, string part)[] BorrowedParts =
        {
            ("RogueHooded", "Rogue_Head_Hooded"),
            ("Knight", "Knight_Helmet"), ("Knight", "Knight_Body"), ("Knight", "Knight_ArmLeft"), ("Knight", "Knight_ArmRight"), ("Knight", "Knight_Cape"),
            ("Mage", "Mage_Hat"), ("Mage", "Mage_Body"), ("Mage", "Mage_ArmLeft"), ("Mage", "Mage_ArmRight"), ("Mage", "Mage_Cape"),
            ("Barbarian", "Barbarian_Hat"), ("Barbarian", "Barbarian_Body"), ("Barbarian", "Barbarian_ArmLeft"), ("Barbarian", "Barbarian_ArmRight"), ("Barbarian", "Barbarian_Cape"),
        };
        static string AtlasOf(string model) => model.StartsWith("Rogue") ? "rogue" : model.ToLowerInvariant();
        const string VillagersGroup = "Villagers", CreaturesGroup = "Imported creatures";
        // What each action plays, and how long the game's own action lasts: the clip is played at the speed that fits it.
        static readonly (Act act, string clip, float seconds)[] WandererActs =
        {
            (Act.Dig, "2H_Melee_Attack_Chop", VillageWalkAnimation.ToolTime),
            (Act.Chop, "2H_Melee_Attack_Slice", VillageWalkAnimation.ToolTime),
            (Act.Swipe, "1H_Melee_Attack_Slice_Horizontal", VillageWalkAnimation.ToolTime),
            (Act.Hammer, "1H_Melee_Attack_Chop", VillageWalkAnimation.ToolTime),
            (Act.Use, "Use_Item", VillageWalkAnimation.PourTime),
            (Act.Cast, "Throw", VillageWalkAnimation.CastTime),
            (Act.PickUp, "PickUp", VillageWalkAnimation.PickupTime),
            (Act.Interact, "Interact", InteractTime),
            // The smith's weapons (Weapons, PlayerCombat): a slash, a stab, a heavy two-handed chop; and a flinch when bitten.
            (Act.Slash, "1H_Melee_Attack_Slice_Diagonal", .55f),
            (Act.Stab, "1H_Melee_Attack_Stab", .62f),
            (Act.Heavy, "2H_Melee_Attack_Chop", .95f),
            (Act.Hurt, "Hit_A", .4f),
            // The weapons' combos (Weapons): every move its own clip of the KayKit adventurers', played in its move's time.
            (Act.SliceAcross, "1H_Melee_Attack_Slice_Horizontal", .55f), (Act.Hack, "1H_Melee_Attack_Chop", .6f), (Act.Bash, "Block_Attack", .55f),
            (Act.Hurl, "Throw", .8f), (Act.Cleave, "2H_Melee_Attack_Slice", .85f), (Act.Spin, "2H_Melee_Attack_Spin", 1f), (Act.Whirl, "2H_Melee_Attack_Spinning", 1.4f),
            (Act.Thrust, "2H_Melee_Attack_Stab", .6f), (Act.DualSlash, "Dualwield_Melee_Attack_Slice", .45f), (Act.DualStab, "Dualwield_Melee_Attack_Stab", .42f),
            (Act.DualChop, "Dualwield_Melee_Attack_Chop", .6f), (Act.PunchA, "Unarmed_Melee_Attack_Punch_A", .42f), (Act.PunchB, "Unarmed_Melee_Attack_Punch_B", .42f),
            (Act.Kick, "Unarmed_Melee_Attack_Kick", .62f), (Act.Shoot, "1H_Ranged_Shoot", .8f), (Act.Loose, "2H_Ranged_Shoot", .75f),
            (Act.Bolt, "Spellcast_Shoot", .7f), (Act.Blast, "Spellcast_Long", 1.1f), (Act.Nova, "Spellcast_Raise", 1f),
        };
        /// <summary>A hand put out to a chest, a door, the well or a station. The game gives this no time of its own, so the
        /// pack's gesture is kept brisk.</summary>
        const float InteractTime = .9f;
        // The villagers' gestures, by the number their VillageNpc asks for.
        static readonly string[] VillagerGestures = { null, "Interact", "Cheer", "Use_Item", "PickUp" };
        // How a villager's right arm is held while they stand or walk with something in that hand, one layer each (their
        // VillageNpc.carryLayer): a tool as the pack's idle holds a weapon, forward at the side with the head level (the walk
        // alone swings it head down behind them), and a cup held up in front, upright (the idle tips it on its side).
        static readonly (string layer, string clip)[] VillagerCarries = { ("Carry tool", "Idle"), ("Carry cup", "Unarmed_Idle") };

        [MenuItem("CozyQuest/Install imported characters")]
        public static void InstallCharactersMenu()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            Scene scene = SceneManager.GetActiveScene();
            if (scene.path != "Assets/Scenes/SampleScene.unity") scene = EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity");
            parent = GameObject.Find("Willowmere Village")?.transform;
            var player = Object.FindAnyObjectByType<VillagePlayer>();
            if (!parent || !player) { Debug.LogError("CozyQuest: no village or wanderer to put the characters in."); return; }
            LoadPalette();
            InstallCharacters(player);
            EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene); AssetDatabase.SaveAssets();
            File.WriteAllText("Library/CozyQuestCharacters.result", "PASS: Imported characters installed.\n");
        }
        [MenuItem("CozyQuest/Wanderer: show the imported character")] static void ShowPuppet() => ShowWandererPuppet(true);
        [MenuItem("CozyQuest/Wanderer: show the hand-made wanderer")] static void ShowHandMade() => ShowWandererPuppet(false);
        static void ShowWandererPuppet(bool show)
        {
            var animated = Object.FindAnyObjectByType<AnimatedWanderer>();
            if (!animated) { Debug.LogWarning("CozyQuest: install the imported characters first."); return; }
            animated.show = show; animated.Apply();
            EditorUtility.SetDirty(animated);
            foreach (Renderer r in animated.handBuilt) if (r) EditorUtility.SetDirty(r);
            foreach (Renderer r in animated.puppetRenderers) if (r) EditorUtility.SetDirty(r);
            EditorSceneManager.MarkSceneDirty(animated.gameObject.scene); EditorSceneManager.SaveScene(animated.gameObject.scene);
        }

        /// <summary>An install step: after the wanderer is built (it rebuilds the puppet each time), before InstallWorld.</summary>
        static void InstallCharacters(VillagePlayer player)
        {
            if (!player || !AssetDatabase.LoadAssetAtPath<GameObject>(CharacterImport.ClipSource)) return;
            Directory.CreateDirectory(CharactersFolder + "/Materials"); Directory.CreateDirectory(CharactersFolder + "/Textures");
            AssetDatabase.Refresh();
            BuildWandererPuppet(player);
            BuildVillagers();
            BuildImportedCreatures();
        }

        // ---- Clips, materials and models.
        static Dictionary<string, AnimationClip> clips;
        static AnimationClip Clip(string name)
        {
            if (clips == null)
            {
                clips = new Dictionary<string, AnimationClip>();
                foreach (Object o in AssetDatabase.LoadAllAssetsAtPath(CharacterImport.ClipSource))
                    if (o is AnimationClip clip && !clip.name.StartsWith("__preview")) clips[clip.name] = clip;
            }
            return clips.TryGetValue(name, out AnimationClip found) ? found : null;
        }
        static Material StorybookTextured(string name, Texture texture, Color tint)
        {
            string path = CharactersFolder + "/Materials/" + name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            Shader shader = Shader.Find("CozyQuest/Storybook textured");
            if (!material) { material = new Material(shader); AssetDatabase.CreateAsset(material, path); }
            material.shader = shader;
            material.SetTexture("_BaseMap", texture);
            material.SetColor("_BaseColor", tint);
            // The same soft wrap and sky rim as the village's own props, a touch of sheen.
            material.SetFloat("_Gloss", .08f); material.SetFloat("_Wrap", .35f); material.SetFloat("_Rim", .12f); material.SetFloat("_Glow", 0f); material.SetFloat("_Seasonal", 0f);
            EditorUtility.SetDirty(material);
            return material;
        }
        static Texture2D Atlas(string character) => AssetDatabase.LoadAssetAtPath<Texture2D>(KayKitCharacters + "/" + character + "_texture.png");
        /// <summary>A copy of a KayKit atlas with some of its 8 x 4 swatches repainted (each keeps its own light-to-dark
        /// shading), so one model can be dressed in other colours.</summary>
        static Texture2D Recolour(string atlas, string name, Dictionary<int, Color> swatches)
        {
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            tex.LoadImage(File.ReadAllBytes(KayKitCharacters + "/" + atlas + "_texture.png"));
            Color32[] px = tex.GetPixels32(); int w = tex.width, h = tex.height;
            foreach (var entry in swatches)
            {
                int col = entry.Key % 8, row = entry.Key / 8;
                int x0 = col * w / 8, x1 = (col + 1) * w / 8, y0 = h - (row + 1) * h / 4, y1 = h - row * h / 4;
                float total = 0f; int n = 0;
                for (int y = y0; y < y1; y++) for (int x = x0; x < x1; x++) { Color32 c = px[y * w + x]; total += (c.r * .3f + c.g * .59f + c.b * .11f) / 255f; n++; }
                float mean = Mathf.Max(total / n, .02f);
                for (int y = y0; y < y1; y++) for (int x = x0; x < x1; x++)
                {
                    Color32 c = px[y * w + x];
                    float shade = Mathf.Clamp((c.r * .3f + c.g * .59f + c.b * .11f) / 255f / mean, .45f, 1.6f);
                    Color o = entry.Value * shade;
                    px[y * w + x] = new Color32((byte)(Mathf.Clamp01(o.r) * 255), (byte)(Mathf.Clamp01(o.g) * 255), (byte)(Mathf.Clamp01(o.b) * 255), c.a);
                }
            }
            tex.SetPixels32(px); tex.Apply();
            string path = CharactersFolder + "/Textures/" + name + ".png";
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.mipmapEnabled = true; importer.filterMode = FilterMode.Bilinear; importer.sRGBTexture = true; importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }
        /// <summary>A KayKit character, unpacked so its weapons can go: only its own body parts (and `keep`) stay, all in one
        /// material, on the portrait layer if asked; its Animator runs `controller`.</summary>
        static GameObject KayKitModel(string model, string name, Transform under, Material material, RuntimeAnimatorController controller, params string[] drop)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(KayKitCharacters + "/" + model + ".fbx");
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            go.name = name;
            go.transform.SetParent(under, false);
            go.transform.localPosition = Vector3.zero; go.transform.localRotation = Quaternion.identity; go.transform.localScale = Vector3.one * PuppetScale;
            string own = model.StartsWith("Rogue") ? "Rogue_" : model + "_";
            var gone = new List<GameObject>();
            foreach (Renderer r in go.GetComponentsInChildren<Renderer>(true))
            {
                if (!r.name.StartsWith(own) || System.Array.IndexOf(drop, r.name) >= 0) { gone.Add(r.gameObject); continue; }
                r.sharedMaterial = material;
                r.shadowCastingMode = ShadowCastingMode.On;
                if (r is SkinnedMeshRenderer skin) { skin.updateWhenOffscreen = false; skin.quality = SkinQuality.Auto; }
            }
            foreach (GameObject g in gone) Object.DestroyImmediate(g);
            var animator = go.GetComponent<Animator>();
            if (!animator) animator = go.AddComponent<Animator>();
            animator.runtimeAnimatorController = controller;
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
            return go;
        }
        static Transform Bone(GameObject model, string name)
        {
            foreach (Transform t in model.GetComponentsInChildren<Transform>(true)) if (t.name == name) return t;
            return null;
        }
        // ---- Animator controllers.
        static AnimatorController NewController(string name)
        {
            Directory.CreateDirectory(CharactersFolder);
            string path = CharactersFolder + "/" + name + ".controller";
            AssetDatabase.DeleteAsset(path);
            return AnimatorController.CreateAnimatorControllerAtPath(path);
        }
        static AnimatorStateTransition Link(AnimatorState from, AnimatorState to, string parameter, bool when, float blend = .12f)
        {
            AnimatorStateTransition t = from.AddTransition(to);
            t.hasExitTime = false; t.duration = blend;
            t.AddCondition(when ? AnimatorConditionMode.If : AnimatorConditionMode.IfNot, 0f, parameter);
            return t;
        }
        /// <summary>The wanderer: stand, walk and run by pace; in the air, seated, fishing; and one state for each action,
        /// entered from anywhere by the Act trigger with its Action number, played at the speed that fits the game's action.</summary>
        static AnimatorController WandererController()
        {
            AnimatorController c = NewController("Wanderer");
            c.AddParameter("Speed", AnimatorControllerParameterType.Float);
            c.AddParameter("Airborne", AnimatorControllerParameterType.Bool);
            c.AddParameter("Seated", AnimatorControllerParameterType.Bool);
            c.AddParameter("Fishing", AnimatorControllerParameterType.Bool);
            c.AddParameter("Action", AnimatorControllerParameterType.Int);
            c.AddParameter("Act", AnimatorControllerParameterType.Trigger);
            AnimatorStateMachine sm = c.layers[0].stateMachine;
            AnimatorState move = c.CreateBlendTreeInController("Move", out BlendTree tree, 0);
            tree.blendType = BlendTreeType.Simple1D; tree.blendParameter = "Speed"; tree.useAutomaticThresholds = false;
            // The game walks at 4.5 m/s and runs at 7.5: a brisk trot, then a run, the feet sped up to keep pace.
            tree.AddChild(Clip("Idle"), 0f);
            tree.AddChild(Clip("Walking_A"), 1.6f);
            tree.AddChild(Clip("Running_A"), 4.5f);
            tree.AddChild(Clip("Running_A"), 7.5f);
            ChildMotion[] kids = tree.children;
            kids[1].timeScale = 1.3f; kids[2].timeScale = 1.15f; kids[3].timeScale = 1.55f;
            tree.children = kids;
            sm.defaultState = move;
            AnimatorState air = sm.AddState("Airborne"); air.motion = Clip("Jump_Idle");
            AnimatorState sit = sm.AddState("Seated"); sit.motion = Clip("Sit_Chair_Idle");
            AnimatorState fish = sm.AddState("Fishing"); fish.motion = Clip("1H_Ranged_Aiming");
            Link(move, air, "Airborne", true, .1f); Link(air, move, "Airborne", false, .1f);
            Link(move, sit, "Seated", true, .25f); Link(sit, move, "Seated", false, .25f);
            Link(move, fish, "Fishing", true, .2f); Link(fish, move, "Fishing", false, .2f);
            foreach (var (act, clipName, seconds) in WandererActs)
            {
                AnimationClip clip = Clip(clipName);
                AnimatorState state = sm.AddState(act.ToString()); state.motion = clip; state.tag = "Action";
                state.speed = clip ? clip.length / seconds : 1f;
                AnimatorStateTransition start = sm.AddAnyStateTransition(state);
                start.hasExitTime = false; start.duration = .05f; start.canTransitionToSelf = true;
                start.AddCondition(AnimatorConditionMode.If, 0f, "Act");
                start.AddCondition(AnimatorConditionMode.Equals, (int)act, "Action");
                AnimatorStateTransition back = state.AddTransition(move);
                back.hasExitTime = true; back.exitTime = .9f; back.duration = .12f;
            }
            EditorUtility.SetDirty(c);
            return c;
        }
        /// <summary>The villagers: stand and walk, sit on the grass, and a few gestures.</summary>
        static AnimatorController VillagerController()
        {
            AnimatorController c = NewController("Villager");
            c.AddParameter("Speed", AnimatorControllerParameterType.Float);
            c.AddParameter("Seated", AnimatorControllerParameterType.Bool);
            c.AddParameter("Gesture", AnimatorControllerParameterType.Int);
            c.AddParameter("Act", AnimatorControllerParameterType.Trigger);
            AnimatorStateMachine sm = c.layers[0].stateMachine;
            AnimatorState move = c.CreateBlendTreeInController("Move", out BlendTree tree, 0);
            tree.blendType = BlendTreeType.Simple1D; tree.blendParameter = "Speed"; tree.useAutomaticThresholds = false;
            tree.AddChild(Clip("Idle"), 0f);
            tree.AddChild(Clip("Walking_A"), 1.3f);
            sm.defaultState = move;
            AnimatorState sit = sm.AddState("Seated"); sit.motion = Clip("Sit_Floor_Idle");
            Link(move, sit, "Seated", true, .3f); Link(sit, move, "Seated", false, .3f);
            AvatarMask arm = CarryingArm();
            foreach (var (layerName, clipName) in VillagerCarries)
            {
                c.AddLayer(layerName);
                AnimatorControllerLayer[] layers = c.layers;
                AnimatorControllerLayer layer = layers[layers.Length - 1];
                layer.avatarMask = arm; layer.defaultWeight = 0f; layer.blendingMode = AnimatorLayerBlendingMode.Override;
                c.layers = layers;
                AnimatorState hold = layer.stateMachine.AddState("Hold"); hold.motion = Clip(clipName);
                layer.stateMachine.defaultState = hold;
            }
            for (int g = 1; g < VillagerGestures.Length; g++)
            {
                AnimatorState state = sm.AddState(VillagerGestures[g]); state.motion = Clip(VillagerGestures[g]);
                AnimatorStateTransition start = move.AddTransition(state);
                start.hasExitTime = false; start.duration = .15f;
                start.AddCondition(AnimatorConditionMode.If, 0f, "Act");
                start.AddCondition(AnimatorConditionMode.Equals, g, "Gesture");
                AnimatorStateTransition back = state.AddTransition(move);
                back.hasExitTime = true; back.exitTime = .9f; back.duration = .2f;
            }
            EditorUtility.SetDirty(c);
            return c;
        }
        /// <summary>The right arm, from the shoulder down, of the villagers' model: what the carry layers move.</summary>
        static AvatarMask CarryingArm()
        {
            string path = CharactersFolder + "/Villager carrying arm.mask";
            AssetDatabase.DeleteAsset(path);
            var model = (GameObject)Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(KayKitCharacters + "/" + VillagerModel + ".fbx"));
            model.hideFlags = HideFlags.HideAndDontSave;
            Transform arm = Bone(model, "upperarm.r");
            Transform[] all = model.GetComponentsInChildren<Transform>(true);
            var mask = new AvatarMask { transformCount = all.Length };
            for (int i = 0; i < all.Length; i++)
            {
                mask.SetTransformPath(i, AnimationUtility.CalculateTransformPath(all[i], model.transform));
                mask.SetTransformActive(i, arm && all[i].IsChildOf(arm));
            }
            Object.DestroyImmediate(model);
            AssetDatabase.CreateAsset(mask, path);
            return mask;
        }
        /// <summary>An animal or monster: its idle, and its walk (or flight) while Moving.</summary>
        static AnimatorController CreatureController(string name, AnimationClip idle, AnimationClip moving)
        {
            AnimatorController c = NewController("Creature " + name);
            c.AddParameter("Moving", AnimatorControllerParameterType.Bool);
            AnimatorStateMachine sm = c.layers[0].stateMachine;
            AnimatorState rest = sm.AddState("Idle"); rest.motion = idle ? idle : moving;
            AnimatorState go = sm.AddState("Moving"); go.motion = moving ? moving : idle;
            sm.defaultState = rest;
            Link(rest, go, "Moving", true, .2f); Link(go, rest, "Moving", false, .25f);
            EditorUtility.SetDirty(c);
            return c;
        }

        // ---- The wanderer, as a KayKit adventurer, dressed from the wardrobe.
        static void BuildWandererPuppet(VillagePlayer player)
        {
            Transform m = player.model;
            Transform stale = m.Find("Wanderer puppet");
            if (stale) Object.DestroyImmediate(stale.gameObject);
            Material own = StorybookTextured("Wanderer rogue", Atlas("rogue"), Color.white);
            GameObject puppet = KayKitModel(PlayerModel, "Wanderer puppet", m, own, WandererController());
            var animator = puppet.GetComponent<Animator>();
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;

            var animated = player.GetComponent<AnimatedWanderer>();
            if (!animated) animated = player.gameObject.AddComponent<AnimatedWanderer>();
            var belt = player.GetComponent<PlayerToolbelt>();
            animated.animator = animator; animated.puppet = puppet.transform;
            animated.rightHand = Bone(puppet, "handslot.r"); animated.chest = Bone(puppet, "chest"); animated.hips = Bone(puppet, "hips");
            // The arms, for reaching over the clips: to where a tool rides, and down to a thing being picked up.
            animated.rightUpper = Bone(puppet, "upperarm.r"); animated.rightFore = Bone(puppet, "lowerarm.r");
            animated.leftUpper = Bone(puppet, "upperarm.l"); animated.leftFore = Bone(puppet, "lowerarm.l"); animated.leftHand = Bone(puppet, "handslot.l");
            animated.spine = Bone(puppet, "spine"); animated.pickupBend = 45f; animated.pickupTwist = 25f; animated.pickupNear = .6f; animated.pickupLean = .4f;
            // Its own parts, and the other characters' heads, hats, bodies, arms and capes on its bones, for the wardrobe.
            var parts = new List<AnimatedWanderer.Part>();
            foreach (Renderer r in puppet.GetComponentsInChildren<Renderer>(true)) parts.Add(new AnimatedWanderer.Part { name = r.name, go = r.gameObject, ownAtlas = true });
            foreach (var (model, part) in BorrowedParts)
            {
                GameObject borrowed = Borrow(puppet, model, part, AtlasOf(model) == "rogue" ? own : StorybookTextured("Wanderer " + AtlasOf(model), Atlas(AtlasOf(model)), Color.white));
                if (borrowed) parts.Add(new AnimatedWanderer.Part { name = part, go = borrowed, ownAtlas = AtlasOf(model) == "rogue" });
            }
            animated.parts = parts.ToArray();
            animated.swatchLight = SwatchLight("rogue");
            // Hats, glasses and masks made for the hand-made head, worn on this one: its head is about 2.4 times as wide.
            Transform head = Bone(puppet, "head");
            Renderer ownHead = parts.Find(p => p.name == AnimatedWanderer.OwnHead)?.go.GetComponent<Renderer>();
            // Measured in the bind pose, from each part's own mesh, whichever way the wanderer was left facing.
            if (head && ownHead is SkinnedMeshRenderer headSkin)
            {
                Bounds b = headSkin.sharedMesh.bounds;
                var wear = new GameObject("Worn on the head").transform;
                wear.SetParent(head, false);
                // Its middle: a little under the middle of the head and hair together, where the hand-made head's middle is.
                wear.position = ownHead.transform.TransformPoint(b.center + Vector3.down * b.size.y * .06f);
                wear.localRotation = Quaternion.identity;
                wear.localScale = Vector3.one * (b.size.x * .5f / HeadRadius.x) * (ownHead.transform.lossyScale.x / head.lossyScale.x);
                MeshFilter Worn(string name, Transform under)
                {
                    var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
                    go.transform.SetParent(under, false);
                    go.GetComponent<MeshRenderer>().sharedMaterial = palette[CraftMat];
                    return go.GetComponent<MeshFilter>();
                }
                animated.hatWear = Worn("Worn hat", wear); animated.eyesWear = Worn("Worn glasses", wear);
                animated.mouthWear = Worn("Worn mouth cover", wear); animated.maskWear = Worn("Worn mask", wear);
                // A bag drawn for the hand-made back, on this broader back; a belt pouch at the front of its left hip.
                Renderer body = parts.Find(p => p.name == "Rogue_Body")?.go.GetComponent<Renderer>();
                float big = 2f;
                if (body is SkinnedMeshRenderer bodySkin && animated.chest)
                {
                    var bag = Worn("Worn bag", animated.chest).transform;
                    Vector3 chestAt = body.transform.InverseTransformPoint(animated.chest.position);
                    Vector3 back = animated.chest.InverseTransformPoint(body.transform.TransformPoint(new Vector3(0f, chestAt.y - .1f, bodySkin.sharedMesh.bounds.min.z + .04f)));
                    bag.localPosition = back + big * (SatchelAt - new Vector3(0f, 1.13f, -.112f));
                    bag.localScale = big * SatchelScale;
                    animated.bagWear = bag.GetComponent<MeshFilter>();
                }
                if (animated.hips)
                {
                    var pouch = Worn("Worn pouch", animated.hips).transform;
                    pouch.localPosition = new Vector3(-.36f, .12f, .3f) + big * (SatchelAt - new Vector3(-.15f, .935f, .1f));
                    pouch.localScale = big * SatchelScale;
                    animated.pouchWear = pouch.GetComponent<MeshFilter>();
                }
            }
            Clip("Idle")?.SampleAnimation(puppet, 0f);
            foreach (Transform t in puppet.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = CharacterWindow.PortraitLayer;
            animated.puppetRenderers = puppet.GetComponentsInChildren<Renderer>(true);
            // Everything the hand-built body draws, but not the tools (held or carried), which the puppet takes over.
            var hidden = new List<Renderer>();
            foreach (Renderer r in m.GetComponentsInChildren<Renderer>(true))
            {
                if (r.transform.IsChildOf(puppet.transform)) continue;
                if (belt && (belt.tool && r.transform.IsChildOf(belt.tool) || Holster(belt.hoeHolster, r) || Holster(belt.axeHolster, r) || Holster(belt.seedHolster, r))) continue;
                hidden.Add(r);
            }
            animated.handBuilt = hidden.ToArray();
            // The hoe across the back, its middle just behind the puppet's chest; the axe through the back of the belt, head at
            // the right hip. Offsets are in the bones' own (scaled) space, so metres are divided by the puppet's scale.
            Quaternion slung = Slung, tucked = Tucked;
            Vector3 back0 = new Vector3(0f, .12f, -.46f), eye = new Vector3(.3f, .18f, -.36f);
            animated.backTurn = slung; animated.backAt = back0 - slung * new Vector3(0, HoeMiddle, 0) / PuppetScale;
            animated.beltTurn = tucked; animated.beltAt = eye - tucked * new Vector3(0, AxeHeadHeight * Hatchet, 0) / PuppetScale;
            // Seated, the hand-built hips rest a hip-height above the root; lift the puppet so its sitting hips meet them.
            AnimationClip sitting = Clip("Sit_Chair_Idle");
            Transform hips = animated.hips;
            if (sitting && hips)
            {
                sitting.SampleAnimation(puppet, 0f);
                float sat = puppet.transform.InverseTransformPoint(hips.position).y * PuppetScale;
                Clip("Idle")?.SampleAnimation(puppet, 0f);
                animated.seatLift = VillageWalkAnimation.HipHeight - VillageWalkAnimation.SeatedHip - sat;
            }
            animated.show = true;
            animated.Apply();
            animated.Dress(player.GetComponent<Wardrobe>());
            EditorUtility.SetDirty(animated);
        }
        /// <summary>Another KayKit character's part put on the puppet: a skinned part bound to the puppet's own bones by name,
        /// or a rigid one (a hat, a cape) on the bone it rode on.</summary>
        static GameObject Borrow(GameObject puppet, string model, string part, Material material)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(KayKitCharacters + "/" + model + ".fbx");
            if (!prefab) return null;
            var source = (GameObject)Object.Instantiate(prefab);
            source.hideFlags = HideFlags.HideAndDontSave;
            var bones = new Dictionary<string, Transform>();
            foreach (Transform t in puppet.GetComponentsInChildren<Transform>(true)) bones[t.name] = t;
            Renderer from = null;
            foreach (Renderer r in source.GetComponentsInChildren<Renderer>(true)) if (r.name == part) from = r;
            GameObject made = null;
            if (from is SkinnedMeshRenderer skin)
            {
                made = new GameObject(part);
                made.transform.SetParent(puppet.transform, false);
                var to = made.AddComponent<SkinnedMeshRenderer>();
                to.sharedMesh = skin.sharedMesh;
                var mapped = new Transform[skin.bones.Length];
                for (int i = 0; i < mapped.Length; i++) mapped[i] = skin.bones[i] && bones.TryGetValue(skin.bones[i].name, out Transform b) ? b : null;
                to.bones = mapped;
                to.rootBone = skin.rootBone && bones.TryGetValue(skin.rootBone.name, out Transform root) ? root : null;
                to.localBounds = skin.localBounds; to.sharedMaterial = material; to.updateWhenOffscreen = false;
            }
            else if (from && from.transform.parent && bones.TryGetValue(from.transform.parent.name, out Transform bone))
            {
                made = new GameObject(part, typeof(MeshFilter), typeof(MeshRenderer));
                made.transform.SetParent(bone, false);
                made.transform.SetLocalPositionAndRotation(from.transform.localPosition, from.transform.localRotation);
                made.transform.localScale = from.transform.localScale;
                made.GetComponent<MeshFilter>().sharedMesh = from.GetComponent<MeshFilter>().sharedMesh;
                made.GetComponent<MeshRenderer>().sharedMaterial = material;
            }
            Object.DestroyImmediate(source);
            return made;
        }
        /// <summary>The mean brightness (linear) of each of an atlas's 8 x 4 swatches, for repainting them in the shader.</summary>
        static float[] SwatchLight(string atlas)
        {
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            tex.LoadImage(File.ReadAllBytes(KayKitCharacters + "/" + atlas + "_texture.png"));
            Color32[] px = tex.GetPixels32(); int w = tex.width, h = tex.height;
            var light = new float[32];
            for (int cell = 0; cell < 32; cell++)
            {
                int col = cell % 8, row = cell / 8, x0 = col * w / 8, x1 = (col + 1) * w / 8, y0 = h - (row + 1) * h / 4, y1 = h - row * h / 4;
                double total = 0; int n = 0;
                for (int y = y0; y < y1; y += 4) for (int x = x0; x < x1; x += 4)
                {
                    Color c = ((Color)px[y * w + x]).linear;
                    total += c.r * .3f + c.g * .59f + c.b * .11f; n++;
                }
                light[cell] = (float)(total / Mathf.Max(n, 1));
            }
            Object.DestroyImmediate(tex);
            return light;
        }
        static bool Holster(GameObject holster, Renderer r) => holster && r.transform.IsChildOf(holster.transform);

        // ---- Three villagers from one model, dressed differently, each with their own thing in hand and their own day.
        static void BuildVillagers()
        {
            Transform group = FreshArt(parent, VillagersGroup);
            AnimatorController controller = VillagerController();
            Color C(string hex) { ColorUtility.TryParseHtmlString("#" + hex, out Color c); return c; }
            // Swatches of the Rogue's atlas: 0 skin, 1 hair, 8 and 9 the tunic and its trim (and cape).
            var looks = new[]
            {
                // What each holds is another KayKit character's own (the Barbarian's mug and axe, the Mage's book), in the hand
                // slot and the exact pose that character holds it in.
                (name: "Baker", swatch: new Dictionary<int, Color> { [1] = C("E3BE6E"), [8] = C("B64B3A"), [9] = C("EFE0BF") }, from: "Barbarian", hold: "Mug", drop: new[]{ "Rogue_Cape" }),
                (name: "Scholar", swatch: new Dictionary<int, Color> { [0] = C("C98A62"), [1] = C("2F2623"), [8] = C("3E5C9C"), [9] = C("D9AC45") }, from: "Mage", hold: "Spellbook", drop: new string[0]),
                (name: "Woodcutter", swatch: new Dictionary<int, Color> { [1] = C("8E3F24"), [8] = C("6B7A3A"), [9] = C("8A5A34") }, from: "Barbarian", hold: "1H_Axe", drop: new[]{ "Rogue_Cape" }),
            };
            foreach (var look in looks)
            {
                Material dress = StorybookTextured("Villager " + look.name, Recolour("rogue", "Villager " + look.name, look.swatch), Color.white);
                var root = new GameObject("Villager " + look.name);
                root.transform.SetParent(group, false);
                GameObject model = KayKitModel(VillagerModel, "Model", root.transform, dress, controller, look.drop);
                GameObject held = Borrow(model, look.from, look.hold, StorybookTextured("Villager " + AtlasOf(look.from), Atlas(AtlasOf(look.from)), Color.white));
                if (held) { held.name = "Held " + look.hold; held.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.On; }
                else Debug.LogError("CozyQuest: " + look.from + " has no " + look.hold + " to lend the " + look.name + ".");
                var npc = root.AddComponent<VillageNpc>();
                npc.animator = model.GetComponent<Animator>();
                switch (look.name)
                {
                    case "Baker":
                        // At the market stall, calling to passers-by, the mug held up.
                        npc.mode = VillageNpc.Mode.Stand; npc.gestures = new[]{ 1, 2, 3 }; npc.carryLayer = 2;
                        root.transform.SetPositionAndRotation(new Vector3(4.3f, 0f, 5.75f), Quaternion.Euler(0f, 200f, 0f));
                        break;
                    case "Scholar":
                        // Reading on the grass by the green, looking out towards the pond.
                        npc.mode = VillageNpc.Mode.Sit; npc.gestures = new int[0];
                        root.transform.SetPositionAndRotation(new Vector3(7.4f, 0f, -4.6f), Quaternion.Euler(0f, 70f, 0f));
                        break;
                    default:
                        // Between the workshop yard and the lane, axe in hand.
                        npc.mode = VillageNpc.Mode.Stroll; npc.gestures = new[]{ 4, 1 }; npc.pace = 1.3f; npc.carryLayer = 1;
                        npc.route = new[]{ new Vector3(-2.6f, 0f, 12.6f), new Vector3(.4f, 0f, 10.6f), new Vector3(2.5f, 0f, 12.2f), new Vector3(-.8f, 0f, 15f) };
                        root.transform.SetPositionAndRotation(npc.route[0], Quaternion.identity);
                        break;
                }
            }
        }

        // ---- Animals and monsters from the Quaternius packs, living about the village.
        static readonly Dictionary<string, Color> QuaterniusColours = new Dictionary<string, Color>
        {
            // The Animal Pack's files carry no colours; these are taken from its preview picture.
            ["Cat/Grey"] = new Color(.29f, .28f, .3f), ["Cat/White"] = new Color(.95f, .93f, .9f), ["Cat/Pink"] = new Color(.92f, .66f, .77f),
            ["Dog/Dog"] = new Color(.55f, .45f, .36f), ["Wolf/Wolf"] = new Color(.85f, .84f, .8f),
            ["Eagle/Wings"] = new Color(.3f, .18f, .12f), ["Eagle/Head"] = new Color(.96f, .95f, .92f), ["Eagle/Beak"] = new Color(.93f, .71f, .24f), ["Eagle/Claws"] = new Color(.93f, .71f, .24f),
        };
        static void BuildImportedCreatures()
        {
            Transform group = FreshArt(parent, CreaturesGroup);
            // name, file, where, scale, idle clip, moving clip, roam, pace, flies
            var specs = new (string name, string file, Vector3 at, float scale, string idle, string moving, float roam, float pace, bool flies)[]
            {
                ("Cat", "Animals/Cat", new Vector3(-2.6f, 0f, 4.3f), .065f, "Idle", "Walking", 1.2f, .5f, false),
                ("Dog", "Animals/Dog", new Vector3(1.2f, 0f, 13.8f), .075f, "Idle", "Walking", 2f, .9f, false),
                ("Wolf", "Animals/Wolf", new Vector3(-15f, 0f, 22.2f), .1f, "Idle", "Walking", 1.5f, .7f, false),
                ("Eagle", "Animals/Eagle", new Vector3(4f, 9f, 24f), .11f, "Idle", "Flying", 7f, 3f, true),
                ("Slime", "Monsters/Slime", new Vector3(10.8f, 0f, 14.2f), .2f, "Slime_Idle", "Slime_Walk", 1.2f, .4f, false),
            };
            foreach (var spec in specs)
            {
                string path = QuaterniusFolder + "/" + spec.file + ".fbx";
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (!prefab) continue;
                AnimationClip idle = null, moving = null;
                foreach (Object o in AssetDatabase.LoadAllAssetsAtPath(path))
                    if (o is AnimationClip clip && !clip.name.StartsWith("__preview"))
                    {
                        if (clip.name.EndsWith("|" + spec.idle) && (!idle || clip.name.Contains("Armature"))) idle = clip;
                        if (clip.name.EndsWith("|" + spec.moving)) moving = clip;
                    }
                var root = new GameObject(spec.name);
                root.transform.SetParent(group, false);
                Vector3 at = spec.at;
                if (!spec.flies) at.y = HighlandHeight(at.x, at.z);
                root.transform.SetPositionAndRotation(at, Quaternion.Euler(0f, (spec.at.x * 37f) % 360f, 0f));
                var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                go.name = "Model";
                go.transform.SetParent(root.transform, false);
                go.transform.localPosition = Vector3.zero; go.transform.localScale = Vector3.one * spec.scale;
                // Face the model down +z (these packs point their heads along x): turn it by where its head is.
                Transform head = null;
                foreach (Transform t in go.GetComponentsInChildren<Transform>(true)) if (t.name.ToLowerInvariant().Contains("head")) { head = t; break; }
                if (head && !spec.flies)
                {
                    Vector3 toward = go.transform.InverseTransformPoint(head.position); toward.y = 0f;
                    if (toward.sqrMagnitude > 1e-4f) go.transform.localRotation = Quaternion.Euler(0f, -Mathf.Atan2(toward.x, toward.z) * Mathf.Rad2Deg, 0f);
                }
                foreach (Renderer r in go.GetComponentsInChildren<Renderer>(true))
                {
                    var materials = r.sharedMaterials;
                    for (int i = 0; i < materials.Length; i++)
                    {
                        string key = spec.name + "/" + (materials[i] ? materials[i].name : "");
                        Color colour = QuaterniusColours.TryGetValue(key, out Color painted) ? painted
                            : materials[i] && materials[i].HasProperty("_BaseColor") ? materials[i].GetColor("_BaseColor") : Color.grey;
                        materials[i] = StorybookTextured("Creature " + key.Replace('/', ' '), null, colour);
                    }
                    r.sharedMaterials = materials;
                    if (r is SkinnedMeshRenderer skin) skin.updateWhenOffscreen = false;
                }
                var animator = go.GetComponent<Animator>();
                if (!animator) animator = go.AddComponent<Animator>();
                animator.runtimeAnimatorController = CreatureController(spec.name, idle, moving);
                animator.applyRootMotion = false; animator.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
                var creature = root.AddComponent<AmbientCreature>();
                creature.animator = animator; creature.roam = spec.roam; creature.pace = spec.pace; creature.flies = spec.flies;
            }
        }
    }
}
