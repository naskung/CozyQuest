using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;
using Object = UnityEngine.Object;
using A = CozyQuest.TownActivity;

namespace CozyQuest.Editor
{
    // The townsfolk (2026-09-28): twenty-five people of Willowmere's town, each the villagers' KayKit model (CC0) dressed in
    // colours of their own, some with another KayKit character's head, a hood or a helmet, and something in hand, and each
    // with a day of their own (Townsfolk, TownLife). Their places are the town's (VillageBuilder.Town.cs).
    public static partial class VillageBuilder
    {
        /// <summary>Their controller: standing, walking and running; sitting on the ground and on a bench; hammering,
        /// digging, chopping and sweeping in a loop; four gestures; and the two carrying layers of the villagers'.</summary>
        static AnimatorController TownsfolkController()
        {
            AnimatorController c = NewController("Townsfolk");
            c.AddParameter("Speed", AnimatorControllerParameterType.Float);
            c.AddParameter("Pose", AnimatorControllerParameterType.Int);
            c.AddParameter("Gesture", AnimatorControllerParameterType.Int);
            c.AddParameter("Act", AnimatorControllerParameterType.Trigger);
            AnimatorStateMachine sm = c.layers[0].stateMachine;
            AnimatorState move = c.CreateBlendTreeInController("Move", out BlendTree tree, 0);
            tree.blendType = BlendTreeType.Simple1D; tree.blendParameter = "Speed"; tree.useAutomaticThresholds = false;
            tree.AddChild(Clip("Idle"), 0f);
            tree.AddChild(Clip("Walking_A"), 1.25f);
            tree.AddChild(Clip("Running_A"), 3.2f);
            sm.defaultState = move;
            foreach (var (pose, clip, loop) in new[]{ (Townsfolk.SitFloor, "Sit_Floor_Idle", false), (Townsfolk.SitChair, "Sit_Chair_Idle", false), (Townsfolk.Hammering, "1H_Melee_Attack_Chop", true),
                (Townsfolk.Digging, "2H_Melee_Attack_Chop", true), (Townsfolk.Chopping, "2H_Melee_Attack_Slice", true), (Townsfolk.Sweeping, "Use_Item", true) })
            {
                AnimatorState state = sm.AddState(clip); state.motion = Clip(clip);
                AnimatorStateTransition into = sm.AddAnyStateTransition(state);
                into.hasExitTime = false; into.duration = .25f; into.canTransitionToSelf = false;
                into.AddCondition(AnimatorConditionMode.Equals, pose, "Pose");
                AnimatorStateTransition back = state.AddTransition(move);
                back.hasExitTime = false; back.duration = .25f;
                back.AddCondition(AnimatorConditionMode.Equals, Townsfolk.Upright, "Pose");
                if (loop)
                {
                    // The work clips play once each; this starts each one again, with a breath between.
                    AnimatorStateTransition again = state.AddTransition(state);
                    again.hasExitTime = true; again.exitTime = .98f; again.duration = .08f;
                }
            }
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

        /// <summary>One of the townsfolk: who they are, where they live, how they look, what they carry and their day.</summary>
        sealed class Folk
        {
            public string id, job, home;
            public bool child;
            public string tunic, trim, hair = "6B3A22", skin;
            public string head, hat, hold, holdFrom;
            public bool lantern;
            public TownStop[] day;
            public string[] rounds;
        }

        static int BuildTownsfolk(TownLife life, Transform town, System.Func<System.Func<string, int>, List<Folk>> cast = null)
        {
            Transform group = Node("Townsfolk", Vector3.zero, town);
            // The hamlets' folk share the vale's controller: making it afresh would leave everyone built before without one.
            AnimatorController shared = life.primary ? null : AssetDatabase.LoadAssetAtPath<AnimatorController>(CharactersFolder + "/Townsfolk.controller");
            AnimatorController controller = shared ? shared : TownsfolkController();
            Directory.CreateDirectory(CharactersFolder + "/Textures");
            var index = new Dictionary<string, int>();
            for (int i = 0; i < life.spots.Length; i++) index[life.spots[i].name] = i;
            int Spot(string name)
            {
                if (index.TryGetValue(name, out int i)) return i;
                Debug.LogError("CozyQuest: a townsfolk's day names a place the town has not: " + name);
                return 0;
            }
            Color C(string hex) { ColorUtility.TryParseHtmlString("#" + hex, out Color c); return c; }
            var blocks = AssetDatabase.LoadAssetAtPath<BlockCatalog>(BlockCatalogPath);
            int made = 0;
            foreach (Folk f in (cast ?? TownFolk)(Spot))
            {
                var swatch = new Dictionary<int, Color> { [1] = C(f.hair), [8] = C(f.tunic), [9] = C(f.trim) };
                if (f.skin != null) swatch[0] = C(f.skin);
                Material dress = StorybookTextured("Townsfolk " + f.id, Recolour("rogue", "Townsfolk " + f.id, swatch), Color.white);
                var root = new GameObject("Townsfolk " + f.id);
                root.transform.SetParent(group, false);
                var drop = new List<string> { "Rogue_Cape" };
                if (f.head != null) drop.Add("Rogue_Head");
                GameObject model = KayKitModel(VillagerModel, "Model", root.transform, dress, controller, drop.ToArray());
                if (f.child) model.transform.localScale = Vector3.one * PuppetScale * .72f;
                Material Own(string character) => AtlasOf(character) == "rogue" ? dress : StorybookTextured("Townsfolk " + AtlasOf(character), Atlas(AtlasOf(character)), Color.white);
                string ModelOf(string part) => part.StartsWith("Rogue_") ? "RogueHooded" : part.Substring(0, part.IndexOf('_'));
                foreach (string part in new[]{ f.head, f.hat })
                {
                    if (part == null) continue;
                    GameObject worn = Borrow(model, ModelOf(part), part, Own(ModelOf(part)));
                    if (worn && worn.GetComponent<Renderer>()) worn.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.On;
                    else Debug.LogWarning("CozyQuest: " + ModelOf(part) + " has no " + part + " for " + f.id);
                }
                int carry = 0;
                if (f.hold != null)
                {
                    GameObject held = Borrow(model, f.holdFrom, f.hold, Own(f.holdFrom));
                    if (held) { held.name = "Held " + f.hold; held.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.On; carry = f.hold == "Mug" ? 2 : 1; }
                }
                if (f.lantern && blocks)
                {
                    // The watch's lantern, hung from the hand, alight.
                    Transform hand = Bone(model, "handslot.r");
                    var lantern = new GameObject("Held lantern", typeof(MeshFilter), typeof(MeshRenderer));
                    lantern.transform.SetParent(hand, false);
                    lantern.GetComponent<MeshFilter>().sharedMesh = blocks.Find("hanging_lantern").mesh;
                    lantern.GetComponent<MeshRenderer>().sharedMaterial = palette[CraftMat];
                    float scale = .5f;
                    lantern.transform.localScale = Vector3.one * (scale / hand.lossyScale.x);
                    lantern.transform.rotation = Quaternion.identity;
                    lantern.transform.position = hand.position + Vector3.down * .98f * scale;
                    var glow = new GameObject("Lantern light", typeof(Light));
                    glow.transform.SetParent(lantern.transform, false); glow.transform.localPosition = new Vector3(0f, .52f, 0f);
                    Light light = glow.GetComponent<Light>(); light.type = LightType.Point; light.color = new Color(1f, .8f, .5f); light.range = 5f; light.intensity = 1f; light.shadows = LightShadows.None;
                    carry = 2;
                }
                var folk = root.AddComponent<Townsfolk>();
                folk.id = f.id; folk.job = f.job; folk.animator = model.GetComponent<Animator>(); folk.child = f.child; folk.life = life;
                folk.height = f.child ? 1.25f : 1.75f; folk.pace = f.child ? 1.5f : f.job == "elder" ? .95f : 1.25f; folk.carryLayer = carry;
                folk.day = f.day;
                folk.rounds = f.rounds != null ? System.Array.ConvertAll(f.rounds, Spot) : new int[0];
                var talk = root.AddComponent<SphereCollider>(); talk.isTrigger = true; talk.radius = .55f; talk.center = new Vector3(0f, .9f, 0f);
                TownSpot home = life.spots[Spot("door:" + f.home)];
                root.transform.SetPositionAndRotation(home.at, Quaternion.Euler(0f, home.yaw, 0f));
                made++;
            }
            TownBubbleUi();
            return made;
        }

        static TownStop S(float hour, int spot, A act, float chance = 1f, int alt = -1, A altAct = A.Inside, TownDays days = TownDays.Every) =>
            new TownStop { hour = hour, spot = spot, act = act, chance = chance, altSpot = alt, altAct = altAct, days = days };

        /// <summary>Everyone, and their days. Each day's last part carries on over midnight until its first.</summary>
        static List<Folk> TownFolk(System.Func<string, int> P)
        {
            const TownDays Market = TownDays.MarketDay, Plain = TownDays.NotMarketDay;
            int D(string lot) => P("door:" + lot);
            int Y(string lot) => P("yard:" + lot);
            return new List<Folk>
            {
                new Folk { id = "rosa", job = "innkeeper", home = "inn", tunic = "C4623F", trim = "EFE0BF", hair = "6B3A22", hold = "Mug", holdFrom = "Barbarian",
                    day = new[]{ S(6.3f, Y("inn"), A.Sweep), S(7f, D("inn"), A.Inside), S(11.5f, Y("inn"), A.Stand, .6f), S(12.3f, D("inn"), A.Inside), S(16.8f, Y("inn"), A.Stand, .7f), S(17.6f, D("inn"), A.Inside) } },
                new Folk { id = "tomas", job = "cook", home = "house_n3", tunic = "EDE2C4", trim = "7D4038", hair = "2F2623", hold = "Knife", holdFrom = "Rogue",
                    day = new[]{ S(6.4f, D("inn"), A.Inside), S(10f, P("inn woodpile"), A.Chop, .7f), S(10.8f, D("inn"), A.Inside), S(15f, P("ring C1"), A.Chat, .5f), S(15.7f, D("inn"), A.Inside), S(21.8f, D("house_n3"), A.Inside) } },
                new Folk { id = "greta", job = "baker", home = "bakery", tunic = "E8D8B0", trim = "C07B4F", hair = "E3BE6E",
                    day = new[]{ S(5.4f, D("bakery"), A.Inside), S(8f, P("bakery counter"), A.Tend), S(12f, D("bakery"), A.Inside), S(13f, P("bakery counter"), A.Tend),
                        S(16.6f, P("ring A2"), A.Chat, .8f, D("bakery"), A.Inside), S(20.3f, D("bakery"), A.Inside) } },
                new Folk { id = "pip", job = "apprentice", home = "house_n4", tunic = "D9A441", trim = "8A5A34", hair = "8E3F24",
                    day = new[]{ S(6.2f, D("bakery"), A.Inside), S(9.5f, Y("store"), A.Stand), S(10f, Y("inn"), A.Stand), S(10.5f, D("bakery"), A.Inside), S(14f, Y("bakery"), A.Sweep),
                        S(15f, D("bakery"), A.Inside), S(16.8f, P("ring B5"), A.Chat), S(19.2f, D("house_n4"), A.Inside) } },
                new Folk { id = "bram", job = "smith", home = "house_w1", tunic = "4B3932", trim = "6E4A2C", hair = "1E1A18", skin = "C98A62", head = "Barbarian_Head", hold = "1H_Axe", holdFrom = "Barbarian",
                    day = new[]{ S(6.6f, Y("house_w1"), A.Stand), S(7.3f, P("anvil"), A.Hammer), S(10f, P("forge"), A.Tend), S(10.6f, P("anvil"), A.Hammer),
                        S(12f, D("inn"), A.Inside, .5f, D("house_w1"), A.Inside), S(13f, P("anvil"), A.Hammer), S(15.5f, P("forge"), A.Tend), S(16f, P("anvil"), A.Hammer),
                        S(17.6f, P("ring C2"), A.Chat, .75f, P("bench sq4a"), A.SitBench), S(19.3f, D("inn"), A.Inside, .5f, D("house_w1"), A.Inside), S(21.4f, D("house_w1"), A.Inside) } },
                new Folk { id = "ivy", job = "storekeeper", home = "store", tunic = "5E7F6A", trim = "E8D4A8", hair = "3A2A20",
                    day = new[]{ S(6.8f, Y("store"), A.Sweep), S(7.5f, P("store counter"), A.Tend), S(12f, D("store"), A.Inside), S(13f, P("store counter"), A.Tend),
                        S(17.5f, P("bench sq2a"), A.SitBench, .6f, P("ring B1"), A.Chat), S(19.4f, D("store"), A.Inside) } },
                new Folk { id = "hale", job = "mayor", home = "house_n1", tunic = "3E5C9C", trim = "D9AC45", hair = "D8D0C0", head = "Mage_Head", hold = "Spellbook", holdFrom = "Mage",
                    day = new[]{ S(7.2f, Y("house_n1"), A.Stand), S(8.2f, D("town_hall"), A.Inside), S(10.8f, P("notice board"), A.Stand), S(11.3f, D("town_hall"), A.Inside),
                        S(12.3f, D("inn"), A.Inside), S(13.3f, D("town_hall"), A.Inside), S(16.4f, P("ring A1"), A.Chat, .8f, P("bench sq3a"), A.SitBench),
                        S(18.5f, D("inn"), A.Inside, .5f, D("house_n1"), A.Inside), S(21f, D("house_n1"), A.Inside) } },
                new Folk { id = "nell", job = "teacher", home = "house_n2", tunic = "8E4A3C", trim = "EDE2C4", hair = "2F2623", hold = "Spellbook", holdFrom = "Mage",
                    day = new[]{ S(7.3f, Y("house_n2"), A.Stand), S(8.4f, P("pavilion"), A.Read), S(11.8f, D("house_n2"), A.Inside), S(13f, P("pavilion"), A.Read),
                        S(15.2f, P("ring A3"), A.Chat, .7f, P("bench park1a"), A.SitBench), S(17.2f, D("house_n2"), A.Inside, .6f, P("bench sq3b"), A.SitBench), S(20f, D("house_n2"), A.Inside) } },
                new Folk { id = "finn", job = "child", home = "house_n2", child = true, tunic = "E2553A", trim = "EDE2C4", hair = "2F2623",
                    day = new[]{ S(7.6f, Y("house_n2"), A.Stand), S(8.5f, P("park play"), A.Play), S(11.9f, D("house_n2"), A.Inside), S(13.2f, P("square play"), A.Play),
                        S(16f, P("park play"), A.Play, .6f, P("square play"), A.Play), S(18.4f, D("house_n2"), A.Inside) } },
                new Folk { id = "sam", job = "child", home = "house_e3", child = true, tunic = "93B4F2", trim = "F2E8CF", hair = "E3BE6E",
                    day = new[]{ S(7.5f, Y("house_e3"), A.Stand), S(8.5f, P("park play"), A.Play), S(12f, D("house_e3"), A.Inside), S(13.1f, P("park play"), A.Play, .5f, P("square play"), A.Play),
                        S(16f, P("square play"), A.Play), S(18.5f, D("house_e3"), A.Inside) } },
                new Folk { id = "tilly", job = "child", home = "house_e4", child = true, tunic = "FFD95C", trim = "C8563E", hair = "8E3F24",
                    day = new[]{ S(7.8f, Y("house_e4"), A.Stand), S(8.6f, P("park play"), A.Play), S(12.1f, D("house_e4"), A.Inside), S(13.3f, P("square play"), A.Play),
                        S(16.2f, P("park play"), A.Play, .5f, P("square play"), A.Play), S(18.3f, D("house_e4"), A.Inside) } },
                new Folk { id = "otto", job = "farmer", home = "house_s4", tunic = "6B7A3A", trim = "8A5A34", hair = "8E3F24", skin = "D9A882",
                    day = new[]{ S(5.8f, Y("house_s4"), A.Stand), S(6.4f, P("field 1 a"), A.Dig), S(9.5f, P("trough"), A.Tend), S(10.2f, P("field 1 b"), A.Dig), S(12f, D("house_s4"), A.Inside),
                        S(13f, P("field 1 a"), A.Dig), S(17f, P("ring C3"), A.Chat, .5f, D("inn"), A.Inside), S(19.4f, D("house_s4"), A.Inside) } },
                new Folk { id = "wren", job = "farmer", home = "house_e6", tunic = "A0703F", trim = "5E7F6A", hair = "E3BE6E", head = "Rogue_Head_Hooded",
                    day = new[]{ S(6f, P("field 2 a"), A.Dig), S(12f, P("farm bench a"), A.SitBench), S(12.8f, P("field 2 b"), A.Dig), S(15.5f, P("orchard"), A.Tend, .6f, P("field 2 a"), A.Dig),
                        S(17f, D("house_e6"), A.Inside, .5f, P("ring B2"), A.Chat), S(20f, D("house_e6"), A.Inside) } },
                new Folk { id = "fern", job = "gardener", home = "house_w3", tunic = "7FA86A", trim = "5A3A26", hair = "C98A62",
                    day = new[]{ S(7f, P("bed sq1"), A.Dig), S(9f, P("bed park1"), A.Dig), S(11.4f, P("well"), A.Tend), S(12f, D("house_w3"), A.Inside), S(13f, P("bed park2"), A.Dig),
                        S(15f, P("bed sq2"), A.Dig), S(17f, P("bench park2a"), A.SitBench, .7f, P("bench sq4b"), A.SitBench), S(19f, D("house_w3"), A.Inside) } },
                new Folk { id = "cedric", job = "carpenter", home = "house_e1", tunic = "9C7A52", trim = "4B3932", hair = "5A3A26", head = "Knight_Head", hold = "1H_Axe", holdFrom = "Barbarian",
                    day = new[]{ S(7f, P("barn woodpile"), A.Chop), S(11.5f, Y("house_e1"), A.Stand), S(12f, D("house_e1"), A.Inside), S(13f, P("barn woodpile"), A.Chop), S(16f, Y("store"), A.Stand),
                        S(16.6f, P("ring C4"), A.Chat), S(19f, D("inn"), A.Inside, .6f, D("house_e1"), A.Inside), S(21.5f, D("house_e1"), A.Inside) } },
                new Folk { id = "lina", job = "fruitseller", home = "house_w2", tunic = "E2553A", trim = "FFD95C", hair = "6B3A22",
                    day = new[]{ S(7.3f, P("stall 1"), A.Tend, 1f, -1, A.Inside, Market), S(7.5f, P("field 1 c"), A.Dig, 1f, -1, A.Inside, Plain), S(12f, D("house_w2"), A.Inside),
                        S(13f, P("stall 1"), A.Tend, 1f, -1, A.Inside, Market), S(13f, P("field 1 c"), A.Dig, 1f, -1, A.Inside, Plain), S(17f, P("ring B3"), A.Chat), S(19.5f, D("house_w2"), A.Inside) } },
                new Folk { id = "dora", job = "florist", home = "house_e2", tunic = "F58FAE", trim = "FFFBEE", hair = "C98A62",
                    day = new[]{ S(7.3f, P("stall 2"), A.Tend, 1f, -1, A.Inside, Market), S(7.8f, P("bed park2"), A.Dig, 1f, -1, A.Inside, Plain), S(10.5f, D("house_e2"), A.Inside, 1f, -1, A.Inside, Plain),
                        S(12f, D("house_e2"), A.Inside), S(13f, P("stall 2"), A.Tend, 1f, -1, A.Inside, Market), S(13f, P("bench sq4a"), A.SitBench, 1f, -1, A.Inside, Plain),
                        S(16.3f, P("ring A4"), A.Chat), S(19f, D("house_e2"), A.Inside) } },
                new Folk { id = "gus", job = "fisher", home = "house_s1", tunic = "4C8C88", trim = "D9BF8A", hair = "8A8F96", head = "Rogue_Head_Hooded",
                    day = new[]{ S(5f, P("dock end"), A.Fish), S(11f, D("house_s1"), A.Inside), S(13.5f, P("dock end"), A.Fish, .6f, P("bench park3a"), A.SitBench),
                        S(18.3f, D("inn"), A.Inside, .5f, D("house_s1"), A.Inside), S(21f, D("house_s1"), A.Inside) } },
                new Folk { id = "abel", job = "elder", home = "house_s2", tunic = "5A3A26", trim = "C9A15A", hair = "D8D0C0", head = "Mage_Head", hold = "2H_Staff", holdFrom = "Mage",
                    day = new[]{ S(8f, P("bench park1a"), A.SitBench), S(11f, Y("house_s2"), A.Stand), S(11.6f, D("house_s2"), A.Inside), S(14f, P("bench sq1a"), A.SitBench), S(17.5f, D("house_s2"), A.Inside) } },
                new Folk { id = "mabel", job = "elder", home = "house_s2", tunic = "9E594B", trim = "EDE2C4", hair = "E8E0D0",
                    day = new[]{ S(8.2f, Y("house_s2"), A.Sweep), S(8.8f, P("bench park1b"), A.SitBench), S(11.2f, D("house_s2"), A.Inside), S(14.1f, P("bench sq1b"), A.SitBench), S(17.4f, D("house_s2"), A.Inside) } },
                new Folk { id = "quill", job = "watchman", home = "house_w4", tunic = "34383D", trim = "8A8F96", hair = "5A3A26", hat = "Knight_Helmet", lantern = true,
                    rounds = new[]{ "round 1", "round 2", "round 3", "round 4", "round 5", "round 6" },
                    day = new[]{ S(0f, P("round 1"), A.Patrol), S(6f, D("house_w4"), A.Inside), S(14.5f, Y("house_w4"), A.Stand), S(15.2f, D("inn"), A.Inside), S(17.5f, P("bench park3b"), A.SitBench),
                        S(19.8f, P("round 1"), A.Patrol) } },
                new Folk { id = "juniper", job = "herbalist", home = "house_w5", tunic = "4E883A", trim = "B9A3D6", hair = "E8E0D0", head = "Rogue_Head_Hooded", hold = "Spellbook_open", holdFrom = "Mage",
                    day = new[]{ S(7f, P("herb meadow"), A.Dig), S(11.3f, D("house_w5"), A.Inside), S(14f, P("herb meadow 2"), A.Dig), S(16.8f, Y("house_w5"), A.Sweep), S(17.6f, D("house_w5"), A.Inside) } },
                new Folk { id = "hugo", job = "merchant", home = "inn", tunic = "6F8FA6", trim = "C8563E", hair = "1E1A18",
                    day = new[]{ S(7.8f, D("inn"), A.Inside), S(8.6f, P("village green"), A.Stand), S(12.4f, D("inn"), A.Inside), S(14f, P("stall 3"), A.Tend, 1f, -1, A.Inside, Market),
                        S(14f, P("bench sq2b"), A.SitBench, 1f, -1, A.Inside, Plain), S(17.4f, P("ring B6"), A.Chat), S(19f, D("inn"), A.Inside) } },
                new Folk { id = "clara", job = "laundress", home = "house_e5", tunic = "B9A3D6", trim = "FFFBEE", hair = "8E3F24",
                    day = new[]{ S(6.8f, P("well"), A.Tend), S(8.4f, Y("house_e5"), A.Sweep), S(9.2f, D("house_e5"), A.Inside), S(10.3f, P("well"), A.Tend), S(11.2f, D("house_e5"), A.Inside),
                        S(15f, P("ring B4"), A.Chat), S(18f, D("house_e5"), A.Inside) } },
                new Folk { id = "olive", job = "painter", home = "house_s3", tunic = "D9BF8A", trim = "3E5C9C", hair = "6B3A22",
                    day = new[]{ S(8.5f, Y("house_s3"), A.Stand), S(9f, P("bench park3a"), A.SitBench), S(12f, D("house_s3"), A.Inside), S(14f, P("bench park2b"), A.SitBench),
                        S(17.5f, D("inn"), A.Inside, .4f, D("house_s3"), A.Inside), S(20f, D("house_s3"), A.Inside) } },
            };
        }

        // ---- The bubble a townsfolk speaks in: a small card over their head, under every window.
        static void TownBubbleUi()
        {
            var hud = Object.FindAnyObjectByType<VillageHud>();
            if (!hud) return;
            Replace(hud, "Town bubble");
            RectTransform card = Panel("Town bubble", hud.transform, new Vector2(.5f, .5f), new Vector2(.5f, .5f), Vector2.zero, new Vector2(250, 60));
            Skin(card, "Card", 2.4f);
            var fade = card.gameObject.AddComponent<CanvasGroup>(); fade.blocksRaycasts = false; fade.interactable = false;
            Text text = Label("Line", card, "", Vector2.zero, Vector2.zero, 12, FontStyle.Normal);
            Stretch(text.rectTransform, 11f);
            text.alignment = TextAnchor.MiddleCenter; text.color = Ink; text.supportRichText = true;
            text.horizontalOverflow = HorizontalWrapMode.Wrap; text.verticalOverflow = VerticalWrapMode.Overflow; text.lineSpacing = 1.05f;
            card.gameObject.SetActive(false);
            Transform hotbar = hud.transform.Find("Hotbar");
            if (hotbar) card.SetSiblingIndex(hotbar.GetSiblingIndex() + 1);
            var bubble = hud.GetComponent<TownBubble>() ?? hud.gameObject.AddComponent<TownBubble>();
            bubble.card = card; bubble.text = text; bubble.fade = fade;
            EditorUtility.SetDirty(bubble);
        }

        // ---- The town's places on the map (M), after the village's own.
        static readonly (string key, Vector3 at)[] TownPlaces =
        {
            ("place.town_square", new Vector3(0f, 0f, -52f)), ("place.inn", new Vector3(-8f, 0f, -40.5f)), ("place.bakery", new Vector3(8f, 0f, -40.5f)),
            ("place.smithy", new Vector3(-19f, 0f, -46.5f)), ("place.town_hall", new Vector3(-8f, 0f, -64f)), ("place.park", new Vector3(-22f, 0f, -77f)), ("place.farm", new Vector3(20f, 0f, -86f)),
        };
        static void TownPins()
        {
            var hud = Object.FindAnyObjectByType<VillageHud>();
            var map = hud ? hud.GetComponent<WorldMap>() : null;
            if (!map || !map.fullImage) return;
            Transform town = parent.Find(TownGroup);
            var pins = new List<RectTransform>(); var places = new List<Transform>(); var keys = new List<string>();
            for (int i = 0; i < map.pins.Length && i < map.places.Length && i < map.placeKeys.Length; i++)
            {
                bool ours = System.Array.Exists(TownPlaces, t => t.key == map.placeKeys[i]);
                if (ours) { if (map.pins[i]) Object.DestroyImmediate(map.pins[i].gameObject); continue; }
                pins.Add(map.pins[i]); places.Add(map.places[i]); keys.Add(map.placeKeys[i]);
            }
            Color tint = ColorHex("B5543C");
            foreach (var (key, at) in TownPlaces)
            {
                Transform anchor = Node("Map anchor " + key, at, town);
                Image pin = Picture("Pin " + key, map.fullImage.transform, new Vector2(.5f, .5f), Vector2.zero, new Vector2(16, 16));
                pin.sprite = Ui("Map pin"); pin.color = tint;
                Text label = Label("Label", pin.transform, "", Vector2.zero, new Vector2(150, 20), 12, FontStyle.Bold);
                label.rectTransform.anchorMin = label.rectTransform.anchorMax = new Vector2(.5f, 0f); label.rectTransform.pivot = new Vector2(.5f, 1f);
                label.rectTransform.anchoredPosition = new Vector2(0, -2); label.alignment = TextAnchor.UpperCenter; label.color = Ink; Halo(label);
                pins.Add(pin.rectTransform); places.Add(anchor); keys.Add(key);
            }
            map.pins = pins.ToArray(); map.places = places.ToArray(); map.placeKeys = keys.ToArray();
            EditorUtility.SetDirty(map);
        }
    }
}
