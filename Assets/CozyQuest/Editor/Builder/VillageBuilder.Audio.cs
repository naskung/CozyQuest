using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CozyQuest.Editor
{
    // The village's sound: a bank of recorded CC0 takes for every action and surface, the service on the
    // wanderer that plays them, and a map of what the ground is made of so footsteps match it.
    public static partial class VillageBuilder
    {
        const string SoundBankPath = Root + "/Audio/Village sounds.asset", Recordings = Root + "/Imported/Freesound", KenneyAudio = Root + "/Imported/Kenney",
            GameArtAudio = Root + "/Imported/OpenGameArt";
        /// <summary>A folder's sets of takes (its manifest.json; none when it has none).</summary>
        static Manifest ManifestOf(string folder) =>
            File.Exists(folder + "/manifest.json") ? JsonUtility.FromJson<Manifest>(File.ReadAllText(folder + "/manifest.json")) : new Manifest { sets = new ManifestSet[0] };
        /// <summary>One sound of the bank: a set's takes from a folder's Audio/, imported, at a level and a pitch spread.</summary>
        static VillageSoundBank.Sound Takes(Manifest manifest, string folder, string name, float volume, float low, float high)
        {
            var clips = new List<AudioClip>();
            foreach (string file in manifest.Files(name))
            {
                string path = folder + "/Audio/" + file;
                ImportAudio(path, false);
                var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
                if (clip) clips.Add(clip);
            }
            return new VillageSoundBank.Sound { clips = clips.ToArray(), volume = volume, pitch = new Vector2(low, high) };
        }

        [MenuItem("CozyQuest/Rebuild sounds")]
        public static void RebuildSounds()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            Scene scene = EditorCommon.OpenVillageScene();
            parent = GameObject.Find("Willowmere Village")?.transform;
            var player = Object.FindAnyObjectByType<VillagePlayer>();
            if (!parent || !player) return;
            BuildAudio(player);
            EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene); AssetDatabase.SaveAssets();
            File.WriteAllText("Library/CozyQuestAudio.result", "PASS: sound bank, sound service and ground surfaces rebuilt.\n");
            Debug.Log("CozyQuest: sounds rebuilt.");
        }
        static void BuildAudio(VillagePlayer player)
        {
            if (!player) return;
            var sounds = player.GetComponent<VillageSounds>();
            if (!sounds) sounds = player.gameObject.AddComponent<VillageSounds>();
            sounds.bank = SoundBank();
            EditorUtility.SetDirty(sounds);
            BuildGround(parent.GetComponentInChildren<MeadowFarming>(true));
        }
        static VillageSoundBank SoundBank()
        {
            Directory.CreateDirectory(Root + "/Audio");
            var bank = AssetDatabase.LoadAssetAtPath<VillageSoundBank>(SoundBankPath);
            if (!bank) { bank = ScriptableObject.CreateInstance<VillageSoundBank>(); AssetDatabase.CreateAsset(bank, SoundBankPath); }
            Manifest manifest = ManifestOf(Recordings);
            VillageSoundBank.Sound Set(string name, float volume, float low, float high) => Takes(manifest, Recordings, name, volume, low, high);
            // The takes are levelled by loudness when they are cut, so these set the mix: one place for all of it.
            bank.grass = Set("Step grass", .9f, .92f, 1.08f); bank.stone = Set("Step stone", .85f, .94f, 1.06f);
            bank.masonry = Set("Step masonry", .85f, .94f, 1.06f); bank.wood = Set("Step wood", .9f, .94f, 1.06f);
            bank.soil = Set("Step soil", .9f, .92f, 1.06f); bank.gravel = Set("Step gravel", .85f, .94f, 1.06f);
            bank.swing = Set("Swing", .6f, .9f, 1.1f); bank.axeHit = Set("Axe hit", .9f, .95f, 1.05f); bank.soilHit = Set("Soil hit", .85f, .92f, 1.06f);
            bank.leaves = Set("Leaves", .6f, .85f, 1.1f); bank.trunkCreak = Set("Trunk creak", .5f, .88f, 1f);
            bank.treeFall = Set("Tree fall", 1f, .97f, 1.03f); bank.logs = Set("Logs", .7f, .95f, 1.08f);
            bank.harvest = Set("Harvest", .85f, .9f, 1.1f); bank.sow = Set("Sow", .8f, .95f, 1.08f);
            bank.pour = Set("Pour", .7f, .94f, 1.06f); bank.fill = Set("Fill", .75f, .95f, 1.05f);
            bank.doorOpen = Set("Door open", .7f, .95f, 1.05f); bank.doorClose = Set("Door close", .7f, .95f, 1.05f);
            bank.bagOpen = Set("Bag open", .7f, .95f, 1.05f); bank.bagRustle = Set("Bag rustle", .6f, .95f, 1.1f);
            bank.land = Set("Land", .75f, .9f, 1.05f);
            bank.jump = Set("Bag rustle", .35f, 1.1f, 1.25f); bank.bump = Set("Land", .5f, .78f, .9f);
            bank.songbird = Set("Wildlife songbird", .65f, .94f, 1.06f);
            bank.frog = Set("Wildlife frog", .65f, .92f, 1.05f);
            bank.fox = Set("Wildlife fox", .5f, .94f, 1.04f);
            bank.owl = Set("Wildlife owl", .55f, .94f, 1.05f);
            bank.wings = Set("Wildlife wings", .5f, .92f, 1.08f);
            bank.meadowVolume = .45f; bank.breezeVolume = .3f;
            // Kenney's CC0 packs: impacts, interface, coins and handling sounds, by set in their own manifest.
            Manifest kenney = ManifestOf(KenneyAudio), gameArt = ManifestOf(GameArtAudio);
            VillageSoundBank.Sound Kn(string name, float volume, float low = .95f, float high = 1.06f) => Takes(kenney, KenneyAudio, name, volume, low, high);
            // OpenGameArt's CC0 packs (rubberduck's RPG, creature and hit sounds): blades, spells and the creatures' voices.
            VillageSoundBank.Sound Oga(string name, float volume, float low = .95f, float high = 1.06f) => Takes(gameArt, GameArtAudio, name, volume, low, high);
            VillageSoundBank.Sound Both(VillageSoundBank.Sound a, VillageSoundBank.Sound b)
            {
                var clips = new List<AudioClip>(a.clips); clips.AddRange(b.clips);
                return new VillageSoundBank.Sound { clips = clips.ToArray(), volume = a.volume, pitch = a.pitch };
            }
            AudioClip Loop(string name, bool stream = false)
            {
                string[] files = manifest.Files(name);
                if (files.Length == 0) return null;
                string path = Recordings + "/Audio/" + files[0];
                ImportAudio(path, stream);
                return AssetDatabase.LoadAssetAtPath<AudioClip>(path);
            }
            // Tools, rocks and the pond.
            bank.pickStone = Kn("Kenney mining", .8f, .92f, 1.08f); bank.rockBreak = Set("Rock break", .85f, .92f, 1.05f);
            bank.hammer = Set("Hammer", .75f, .95f, 1.08f); bank.build = Both(Kn("Kenney plank", .7f, .92f, 1.06f), Kn("Kenney wood heavy", .7f));
            bank.cast = Set("Cast", .6f, .95f, 1.05f); bank.reel = Set("Reel", .45f, .95f, 1.08f); bank.plop = Set("Plop", .6f, .9f, 1.1f); bank.splash = Set("Splash", .7f, .95f, 1.05f);
            bank.eat = Set("Eat", .7f, .95f, 1.08f); bank.drink = Set("Drink", .6f, .95f, 1.05f);
            // The homestead.
            bank.placeFurniture = Kn("Kenney wood heavy", .75f, .9f, 1.02f);
            bank.chestOpen = Set("Chest open", .7f, .95f, 1.05f); bank.chestClose = Set("Chest close", .7f, .95f, 1.05f); bank.drawer = Set("Drawer", .6f, .95f, 1.06f);
            bank.putIn = Both(Kn("Kenney leather", .6f, .92f, 1.1f), Kn("Kenney cloth", .6f)); bank.coins = Both(Set("Coins", .65f, .95f, 1.08f), Kn("Kenney coins", .65f));
            bank.ding = Set("Ding", .5f, .98f, 1.04f); bank.click = Kn("Kenney click", .45f, .96f, 1.06f); bank.page = Kn("Kenney page", .6f); bank.book = Kn("Kenney book", .6f);
            bank.map = Set("Map", .6f, .95f, 1.05f); bank.write = Set("Write", .6f, .95f, 1.05f);
            bank.ignite = Set("Ignite", .6f, .95f, 1.05f); bank.snuff = Set("Snuff", .5f, .95f, 1.05f); bank.lamp = Set("Lamp", .55f, .95f, 1.05f);
            bank.ovenDoor = Set("Oven door", .6f, .95f, 1.05f); bank.anvil = Set("Anvil", .7f, .95f, 1.05f); bank.chisel = Kn("Kenney metal", .5f, .9f, 1.1f);
            bank.knife = Kn("Kenney knife", .6f); bank.glass = Kn("Kenney glass", .5f); bank.pot = Kn("Kenney pot", .5f); bank.latch = Kn("Kenney latch", .55f);
            bank.creak = Both(Set("Creak", .5f, .92f, 1.05f), Kn("Kenney creak", .5f)); bank.bath = Set("Bath", .6f, .95f, 1.05f);
            bank.bell = Set("Bell", .8f, .98f, 1.02f); bank.handBell = Set("Hand bell", .6f, .98f, 1.02f); bank.chime = Set("Chime", .5f, .96f, 1.04f);
            bank.clockChime = Set("Clock chime", .55f, .99f, 1.01f); bank.mail = Set("Mail", .6f, .95f, 1.05f); bank.sparkle = Set("Sparkle", .5f, .98f, 1.02f);
            bank.hen = Set("Hen", .55f, .95f, 1.08f); bank.rooster = Set("Rooster", .6f, .97f, 1.03f); bank.sheep = Set("Sheep", .55f, .95f, 1.06f); bank.goat = Set("Goat", .55f, .95f, 1.06f);
            // Fighting (2026-10-08): the weapons' swings and blows, shots and where they land, the wanderer hurt, the creatures'
            // voices. Each weapon names its own (Weapons: WeaponType.swing, .hit, .pitch); each creature finds its own (Monster.Voice).
            bank.swingBlade = Oga("Swing blade", .55f, .94f, 1.08f); bank.hitBlade = Oga("Hit blade", .75f, .92f, 1.08f);
            bank.hitBlunt = Kn("Kenney punch heavy", .85f, .85f, 1f); bank.punch = Kn("Kenney punch", .75f, .95f, 1.1f);
            bank.clang = Oga("Clang", .55f, .94f, 1.06f);
            bank.bowShot = Set("Bow shot", .7f, .95f, 1.06f); bank.crossbowShot = Set("Crossbow shot", .7f, .95f, 1.05f); bank.arrowHit = Set("Arrow hit", .7f, .92f, 1.08f);
            bank.magicCast = Oga("Magic cast", .55f, .95f, 1.08f); bank.magicHit = Oga("Magic hit", .6f, .92f, 1.06f);
            bank.hurt = Kn("Kenney body", .8f, .9f, 1.05f);
            bank.slimeHurt = Oga("Slime hurt", .65f, .92f, 1.1f); bank.slimeDie = Oga("Slime die", .7f, .92f, 1.05f);
            bank.boneHurt = Set("Bone rattle", .6f, .92f, 1.08f); bank.boneDie = Set("Bones fall", .7f, .95f, 1.05f);
            bank.squeak = Both(Set("Bat squeak", .5f, .95f, 1.1f), Oga("Squeak", .5f));
            bank.monsterHurt = Oga("Monster hurt", .6f, .94f, 1.06f); bank.monsterDie = Oga("Monster die", .65f, .95f, 1.04f); bank.monsterGrowl = Oga("Monster growl", .5f, .94f, 1.06f);
            // More of the wild.
            bank.crow = Set("Wildlife crow", .5f, .95f, 1.05f); bank.dove = Set("Wildlife dove", .5f, .96f, 1.04f); bank.woodpecker = Set("Wildlife woodpecker", .55f, .96f, 1.04f);
            bank.duck = Set("Wildlife duck", .55f, .95f, 1.06f); bank.squirrel = Set("Wildlife squirrel", .45f, .95f, 1.08f); bank.cicada = Set("Wildlife cicada", .4f, .96f, 1.04f);
            bank.cricket = Set("Wildlife cricket", .4f, .95f, 1.05f); bank.bee = Set("Wildlife bee", .35f, .92f, 1.1f); bank.fish = Set("Wildlife fish", .5f, .92f, 1.08f);
            // Stations at work, and the rest that runs.
            bank.fireLoop = Loop("Loop fire"); bank.sizzleLoop = Loop("Loop sizzle"); bank.boilLoop = Loop("Loop boil"); bank.sawLoop = Loop("Loop saw");
            bank.chiselLoop = Loop("Loop chisel"); bank.anvilLoop = Loop("Loop anvil"); bank.loomLoop = Loop("Loop loom"); bank.spinningLoop = Loop("Loop spinning");
            bank.millLoop = Loop("Loop mill"); bank.churnLoop = Loop("Loop churn"); bank.chopLoop = Loop("Loop chop"); bank.beesLoop = Loop("Loop bees");
            bank.fountainLoop = Loop("Loop fountain"); bank.musicBoxLoop = Loop("Loop music box"); bank.clockLoop = Loop("Loop clock"); bank.swingLoop = Loop("Loop swing");
            bank.waterfallLoop = Loop("Loop waterfall");
            bank.night = Loop("Ambience night", true); bank.nightVolume = .4f;
            var equip = new List<AudioClip>();
            foreach (string name in new[]{ "beltHandle1", "beltHandle2" })
            {
                string path = Root + "/Imported/Kenney/Audio/" + name + ".ogg";
                ImportAudio(path, false);
                var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path); if (clip) equip.Add(clip);
            }
            bank.equip = new VillageSoundBank.Sound { clips = equip.ToArray(), volume = .5f, pitch = new Vector2(.95f, 1.08f) };
            foreach (string loop in new[]{ "Ambience meadow 01.ogg", "Ambience breeze 01.ogg" }) ImportAudio(Recordings + "/Audio/" + loop, true);
            bank.meadow = AssetDatabase.LoadAssetAtPath<AudioClip>(Recordings + "/Audio/Ambience meadow 01.ogg");
            bank.breeze = AssetDatabase.LoadAssetAtPath<AudioClip>(Recordings + "/Audio/Ambience breeze 01.ogg");
            EditorUtility.SetDirty(bank);
            return bank;
        }
        [System.Serializable] sealed class ManifestSet { public string name; public string[] files; }
        [System.Serializable] sealed class Manifest
        {
            public ManifestSet[] sets;
            public string[] Files(string name) { foreach (var set in sets) if (set.name == name) return set.files; return System.Array.Empty<string>(); }
        }
        // Short effects load decompressed so they start instantly; the long ambience beds stream.
        static void ImportAudio(string path, bool stream)
        {
            if (!(AssetImporter.GetAtPath(path) is AudioImporter importer)) return;
            var settings = importer.defaultSampleSettings;
            var wanted = stream ? AudioClipLoadType.Streaming : AudioClipLoadType.DecompressOnLoad;
            if (settings.loadType == wanted && importer.forceToMono == !stream) return;
            settings.loadType = wanted; settings.compressionFormat = AudioCompressionFormat.Vorbis; settings.quality = stream ? .55f : .75f;
            importer.defaultSampleSettings = settings; importer.forceToMono = !stream; importer.loadInBackground = stream;
            importer.SaveAndReimport();
        }
        // What the floor is made of. Later patches win, so a floor listed after its footing sounds like the floor.
        static void BuildGround(MeadowFarming field)
        {
            Transform node = parent.Find("Ground surfaces");
            if (!node) node = Node("Ground surfaces", Vector3.zero, parent);
            var ground = node.GetComponent<VillageGround>();
            if (!ground) ground = node.gameObject.AddComponent<VillageGround>();
            var patches = new List<VillageGround.Patch>();
            void Add(Surface surface, Vector3 centre, Vector2 half, float yaw = 0f) => patches.Add(new VillageGround.Patch { surface = surface, centre = centre, half = half, yaw = yaw });
            // The top of a part: its drawn box, or its collider where only the collider is left (the crafted cottage draws
            // over the old boxes and keeps their colliders).
            void Top(Surface surface, Transform part, float grow)
            {
                Renderer renderer = part.GetComponent<Renderer>(); Collider collider = part.GetComponent<Collider>();
                if (!renderer && !collider) return;
                Bounds b = renderer ? renderer.bounds : collider.bounds;
                Add(surface, new Vector3(b.center.x, b.max.y, b.center.z), new Vector2(b.extents.x + grow, b.extents.z + grow));
            }
            Transform Find(string path) => parent.Find(path);
            // Each piece of path lies along its own direction, so its patch turns with it; its grassy verge is left out.
            Transform lanes = Find("Stone lanes");
            if (lanes) foreach (MeshFilter piece in lanes.GetComponentsInChildren<MeshFilter>())
            {
                if (!piece.sharedMesh) continue;
                Bounds local = piece.sharedMesh.bounds;
                Vector3 centre = piece.transform.TransformPoint(local.center);
                Add(Surface.Stone, new Vector3(centre.x, piece.transform.position.y + local.max.y, centre.z),
                    new Vector2(Mathf.Max(.2f, local.extents.x - .3f), local.extents.z + .06f), piece.transform.eulerAngles.y);
            }
            Transform garden = Find("Kitchen garden");
            if (garden) foreach (Transform bed in garden) if (bed.name == "Raised bed") Add(Surface.Soil, bed.position + Vector3.up * .24f, new Vector2(1.08f, 1.46f), bed.eulerAngles.y);
            Add(Surface.Soil, new Vector3(-7.5f, 0f, -14.5f), new Vector2(3.2f, 2.1f));
            Transform well = Find("Village details/Village well");
            if (well) Add(Surface.Masonry, well.position + Vector3.up * .3f, new Vector2(.9f, .9f));
            Transform cottage = Find("Timber cottage");
            if (cottage)
            {
                foreach (string masonry in new[]{ "Stone footing", "Front step" })
                {
                    Transform part = cottage.Find(masonry);
                    if (part) Top(Surface.Masonry, part, .02f);
                }
                Transform floor = cottage.Find("Wooden floor");
                if (floor) Top(Surface.Wood, floor, .02f);
            }
            Transform shop = Find(HomesteadGroup + "/Workshop/Workshop floor");
            if (shop) Add(Surface.Wood, shop.position + Vector3.up * WorkshopFloor, new Vector2(WorkshopWidth * .5f, WorkshopDepth * .5f));
            Transform bridge = Find(HomesteadGroup + "/Footbridge");
            if (bridge) Add(Surface.Wood, bridge.position + Vector3.up * BridgeRise * .6f, new Vector2((BridgeTo - BridgeFrom).magnitude * .5f + .1f, BridgeWidth * .5f), bridge.eulerAngles.y);
            Transform threshold = Find("Old forest mine/Mine threshold");
            if (threshold) Top(Surface.Gravel, threshold, .1f);
            ground.patches = patches.ToArray();
            ground.field = field;
            EditorUtility.SetDirty(ground);
        }
    }
}
