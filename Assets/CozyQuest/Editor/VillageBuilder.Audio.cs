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
        const string SoundBankPath = Root + "/Audio/Village sounds.asset", Recordings = Root + "/Imported/Freesound";

        [MenuItem("CozyQuest/Rebuild sounds")]
        public static void RebuildSounds()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            Scene scene = SceneManager.GetActiveScene();
            if (scene.path != "Assets/Scenes/SampleScene.unity") scene = EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity");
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
            var manifest = JsonUtility.FromJson<Manifest>(File.ReadAllText(Recordings + "/manifest.json"));
            VillageSoundBank.Sound Set(string name, float volume, float low, float high)
            {
                var clips = new List<AudioClip>();
                foreach (string file in manifest.Files(name))
                {
                    string path = Recordings + "/Audio/" + file;
                    ImportAudio(path, false);
                    var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
                    if (clip) clips.Add(clip);
                }
                return new VillageSoundBank.Sound { clips = clips.ToArray(), volume = volume, pitch = new Vector2(low, high) };
            }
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
            void Top(Surface surface, Renderer renderer, float grow)
            {
                Bounds b = renderer.bounds;
                Add(surface, new Vector3(b.center.x, b.max.y, b.center.z), new Vector2(b.extents.x + grow, b.extents.z + grow));
            }
            Transform Find(string path) => parent.Find(path);
            Transform lanes = Find("Stone lanes");
            if (lanes) foreach (Renderer stone in lanes.GetComponentsInChildren<Renderer>()) Top(Surface.Stone, stone, .06f);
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
                    if (part) Top(Surface.Masonry, part.GetComponent<Renderer>(), .02f);
                }
                Transform floor = cottage.Find("Wooden floor");
                if (floor) Top(Surface.Wood, floor.GetComponent<Renderer>(), .02f);
            }
            Transform threshold = Find("Old forest mine/Mine threshold");
            if (threshold) Top(Surface.Gravel, threshold.GetComponent<Renderer>(), .1f);
            ground.patches = patches.ToArray();
            ground.field = field;
            EditorUtility.SetDirty(ground);
        }
    }
}
