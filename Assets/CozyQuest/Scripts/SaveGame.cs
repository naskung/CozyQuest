using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CozyQuest
{
    /// <summary>Everything that changes as you play, in one file. Slot 0 is written each morning after sleeping; slots
    /// 1 to 3 are saved by hand from Settings. Loading reloads the village as it was built, then puts the saved state
    /// back over it: the date and time, where the wanderer stands, what they carry and wear, the meadow (cut grass,
    /// every plot and its crop, water and fertiliser), the kitchen garden, felled trees and things left on the ground.
    /// Out in the streamed world only the player's changes are kept (the day each chunk tree was felled or rock broken,
    /// by id); the chunks themselves grow from their seeds. Version 3 added those; older saves load with none. Version 5
    /// added what each furnishing holds and is doing, the homestead's shared state and the wanderer's buffs. Version 6 added
    /// the wanderer's health, food, water and rest, the berry bushes picked out in the world, and the logs and lumps of
    /// stone lying where trees and rocks broke up; an older save starts with the bars full.</summary>
    public static class SaveGame
    {
        public const int Slots = 4, AutoSlot = 0, Version = 6;
        static SaveData pending;
        public static event Action Saved;
        public static string Folder => Path.Combine(Application.persistentDataPath, "Saves");
        public static string PathOf(int slot) => Path.Combine(Folder, "slot" + slot + ".json");
        public static bool Exists(int slot) => File.Exists(PathOf(slot));
        /// <summary>Set by the checks, so they never write over Manas's saves.</summary>
        public static string TestFolder;
        static string Resolve(int slot) => string.IsNullOrEmpty(TestFolder) ? PathOf(slot) : Path.Combine(TestFolder, "slot" + slot + ".json");

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() { pending = null; Saved = null; SceneManager.sceneLoaded -= Loaded; SceneManager.sceneLoaded += Loaded; }

        public static SaveData Read(int slot)
        {
            string path = Resolve(slot);
            if (!File.Exists(path)) return null;
            try { return JsonUtility.FromJson<SaveData>(File.ReadAllText(path)); }
            catch (Exception e) { Debug.LogWarning("CozyQuest: could not read " + path + ": " + e.Message); return null; }
        }
        public static bool Has(int slot) => File.Exists(Resolve(slot));
        /// <summary>One line about a slot for the Settings list: the date and time in the village, and when it was saved.</summary>
        public static string Summary(int slot)
        {
            SaveData data = Read(slot);
            if (data == null) return Lang.T("save.empty");
            string clock = ((int)(data.minutes / 60f)).ToString("00") + ":" + ((int)(data.minutes % 60f) / 10 * 10).ToString("00");
            return Lang.F("clock.date", VillageHud.SeasonName((Season)data.season), data.day, data.year) + "  ·  " + clock + "  ·  " + data.saved;
        }

        public static bool Save(int slot)
        {
            SaveData data = Capture();
            if (data == null) return false;
            string path = Resolve(slot);
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllText(path, JsonUtility.ToJson(data, true));
            Saved?.Invoke();
            return true;
        }
        /// <summary>Reloads the village and puts this slot's state back. False when the slot is empty or unreadable.</summary>
        public static bool Load(int slot)
        {
            SaveData data = Read(slot);
            if (data == null) return false;
            pending = data;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex >= 0 ? SceneManager.GetActiveScene().name : "SampleScene");
            return true;
        }
        /// <summary>Starts again from the first morning.</summary>
        public static void NewGame() { pending = null; SceneManager.LoadScene(SceneManager.GetActiveScene().name); }
        static void Loaded(Scene scene, LoadSceneMode mode)
        {
            if (pending == null) return;
            var go = new GameObject("Save loader");
            go.AddComponent<Loader>().data = pending;
            pending = null;
        }
        // Waits for every component in the fresh village to wake, then puts the save back.
        sealed class Loader : MonoBehaviour
        {
            public SaveData data;
            IEnumerator Start() { yield return null; Apply(data); Destroy(gameObject); }
        }

        // ---- What is saved.
        public static SaveData Capture()
        {
            var player = UnityEngine.Object.FindAnyObjectByType<VillagePlayer>();
            if (!player) return null;
            var data = new SaveData { version = Version, saved = DateTime.Now.ToString("yyyy-MM-dd HH:mm") };
            VillageClock clock = VillageClock.Active;
            if (clock) { data.day = clock.Day; data.season = (int)clock.Season; data.year = clock.Year; data.minutes = clock.TimeOfDay; }
            data.position = player.transform.position;
            data.facing = player.model ? player.model.eulerAngles.y : 0f;
            PlayerWallet wallet = player.Wallet ? player.Wallet : player.GetComponent<PlayerWallet>();
            if (wallet) data.coins = wallet.Coins;
            PlayerBag bag = player.Bag;
            if (bag) foreach (string key in bag.Kinds) { data.bag.Add(key); data.counts.Add(bag.Count(key)); }
            var belt = player.GetComponent<PlayerToolbelt>();
            if (belt)
            {
                foreach (ToolStack stack in belt.items) data.quick.Add(SavedStack.From(stack));
                foreach (ToolStack stack in belt.backpackItems) data.backpack.Add(SavedStack.From(stack));
                data.selected = belt.SelectedSlot;
            }
            var wardrobe = player.GetComponent<Wardrobe>();
            if (wardrobe) data.worn = new[]{ wardrobe.hat, wardrobe.eyes, wardrobe.mouth, wardrobe.mask, wardrobe.shirt, wardrobe.pants, wardrobe.shoes, wardrobe.gloves, wardrobe.bag };
            MeadowFarming field = belt ? belt.field : UnityEngine.Object.FindAnyObjectByType<MeadowFarming>();
            if (field)
            {
                data.cleared.AddRange(field.ClearedSquares);
                data.plotsUsed = field.Used;
                for (int i = 0; i < field.Used && i < field.plots.Length; i++) data.plots.Add(SavedPlot.From(field.plots[i]));
            }
            foreach (FarmPlot bed in UnityEngine.Object.FindObjectsByType<FarmPlot>(FindObjectsSortMode.None))
                if (!bed.needsWater && bed.gameObject.activeInHierarchy) data.beds.Add(SavedPlot.From(bed));
            foreach (ChoppableTree tree in UnityEngine.Object.FindObjectsByType<ChoppableTree>(FindObjectsSortMode.None))
                if (tree.IsStump)
                {
                    data.stumps.Add(tree.transform.position); data.stumpDays.Add(tree.FelledOn); data.stumpIds.Add(PersistentWorldId.Of(tree));
                    data.stumpDug.Add(tree.Cleared ? 2 : tree.DugOut ? 1 : 0);
                }
            // The village's own rocks; a chunk's rocks are among the world changes below.
            foreach (BreakableRock rock in UnityEngine.Object.FindObjectsByType<BreakableRock>(FindObjectsSortMode.None))
                if (rock.Broken && !rock.GetComponent<ChunkResource>()) { data.rocks.Add(rock.transform.position); data.rockDays.Add(rock.BrokenOn); data.rockIds.Add(PersistentWorldId.Of(rock)); }
            if (WorldStreamer.Active) { WorldStreamer.Active.Saved(data.worldIds, data.worldDays); WorldStreamer.Active.SavedDigs(data.worldDug, data.worldCleared); data.worldLayout = WorldStreamer.LayoutVersion; }
            if (BuildWorld.Active)
            {
                data.blocks = BuildWorld.Active.Saved();
                data.hasHome = BuildWorld.Active.HasHome;
                data.homeCell = BuildWorld.Active.HomeCell;
            }
            if (FurnitureWorld.Active) { data.furnishings = FurnitureWorld.Active.Saved(); data.homestead = FurnitureWorld.Active.home; }
            player.TryGetComponent(out PlayerBuffs buffs);
            if (buffs) data.buffs = buffs.Saved();
            if (player.TryGetComponent(out PlayerVitals vitals)) data.vitals = vitals.Saved();
            MarketOrders market = MarketOrders.Active;
            if (market) { data.marketCompleted = market.Completed; data.marketItem = market.RequiredItem; data.marketCrop = market.RequiresCrop; data.marketAmount = market.Amount; data.marketReward = market.Reward; }
            var rod = player.GetComponent<FishingRod>();
            if (rod) data.bait = rod.bait;
            if (Wildlife.Active) data.seen.AddRange(Wildlife.Active.Seen);
            if (WildMonsters.Active) data.monstersSeen.AddRange(WildMonsters.Active.Seen);
            if (belt) foreach (var pair in belt.Dug) data.dug.Add(new Vector3Int(pair.Key.x, pair.Key.y, pair.Value));
            if (GroundItems.Active)
                foreach (GroundItem thing in GroundItems.Active.GetComponentsInChildren<GroundItem>())
                    if (thing.gameObject.activeInHierarchy && thing.Resting) data.ground.Add(SavedGround.From(thing));
            var hud = UnityEngine.Object.FindAnyObjectByType<VillageHud>();
            if (hud && hud.Visited != null) data.visited = (bool[])hud.Visited.Clone();
            return data;
        }
        public static void Apply(SaveData data)
        {
            if (data == null) return;
            var player = UnityEngine.Object.FindAnyObjectByType<VillagePlayer>();
            if (!player) return;
            VillageClock.Active?.Set(data.day, (Season)data.season, data.year, data.minutes);
            // The world's changes and the cut grass go back before the wanderer is put down, so the chunks round
            // them are grown as they were left.
            var belt = player.GetComponent<PlayerToolbelt>();
            MeadowFarming field = belt ? belt.field : UnityEngine.Object.FindAnyObjectByType<MeadowFarming>();
            if (WorldStreamer.Active) { WorldStreamer.Active.Restore(data.worldIds, data.worldDays, data.worldLayout); WorldStreamer.Active.RestoreDigs(data.worldDug, data.worldCleared, data.worldLayout); }
            if (field) field.RestoreGround(data.cleared);
            player.TeleportTo(data.position);
            if (player.model) player.model.rotation = Quaternion.Euler(0f, data.facing, 0f);
            PlayerWallet wallet = player.Wallet ? player.Wallet : player.GetComponent<PlayerWallet>();
            if (wallet) wallet.Set(data.version >= 2 ? data.coins : PlayerWallet.StartingCoins);
            var wardrobe = player.GetComponent<Wardrobe>();
            if (wardrobe && data.worn != null && data.worn.Length == 9)
            {
                wardrobe.hat = data.worn[0]; wardrobe.eyes = data.worn[1]; wardrobe.mouth = data.worn[2]; wardrobe.mask = data.worn[3];
                wardrobe.shirt = data.worn[4]; wardrobe.pants = data.worn[5]; wardrobe.shoes = data.worn[6]; wardrobe.gloves = data.worn[7]; wardrobe.bag = data.worn[8];
                wardrobe.Apply();
            }
            PlayerBag bag = player.Bag;
            if (bag)
            {
                bag.Quiet = true;
                bag.Clear(); for (int i = 0; i < data.bag.Count && i < data.counts.Count; i++) bag.Add(data.bag[i], data.counts[i]);
                bag.Quiet = false;
            }
            if (belt) belt.Restore(data.quick.ConvertAll(s => s.ToStack()).ToArray(), data.backpack.ConvertAll(s => s.ToStack()).ToArray(), data.selected);
            if (field)
            {
                // A homestead can have more plots than the village starts with.
                field.Reserve(data.plots.Count);
                for (int i = 0; i < data.plots.Count && i < field.plots.Length; i++)
                {
                    FarmPlot plot = field.plots[i];
                    plot.transform.position = data.plots[i].position;
                    plot.gameObject.SetActive(true);
                    data.plots[i].Put(plot);
                }
                field.RestorePlots(Mathf.Min(data.plots.Count, field.plots.Length));
            }
            var beds = UnityEngine.Object.FindObjectsByType<FarmPlot>(FindObjectsSortMode.None);
            foreach (SavedPlot saved in data.beds)
                foreach (FarmPlot bed in beds)
                    if (!bed.needsWater && Vector3.Distance(bed.transform.position, saved.position) < .05f) { saved.Put(bed); break; }
            var trees = UnityEngine.Object.FindObjectsByType<ChoppableTree>(FindObjectsSortMode.None);
            for (int i = 0; i < data.stumps.Count; i++)
            {
                ChoppableTree tree = FindById(trees, i < data.stumpIds.Count ? data.stumpIds[i] : null);
                if (!tree) foreach (ChoppableTree candidate in trees)
                    if (Vector3.Distance(Flat(candidate.transform.position), Flat(data.stumps[i])) < .1f) { tree = candidate; break; }
                if (tree) tree.MakeStump(i < data.stumpDays.Count ? data.stumpDays[i] : -1, i < data.stumpDug.Count ? data.stumpDug[i] : 0);
            }
            var rocks = Array.FindAll(UnityEngine.Object.FindObjectsByType<BreakableRock>(FindObjectsSortMode.None), r => !r.GetComponent<ChunkResource>());
            for (int i = 0; i < data.rocks.Count; i++)
            {
                BreakableRock rock = FindById(rocks, i < data.rockIds.Count ? data.rockIds[i] : null);
                if (!rock) foreach (BreakableRock candidate in rocks)
                    if (Vector3.Distance(Flat(candidate.transform.position), Flat(data.rocks[i])) < .1f) { rock = candidate; break; }
                if (rock) rock.Break(i < data.rockDays.Count ? data.rockDays[i] : 0);
            }
            if (BuildWorld.Active) { BuildWorld.Active.Restore(data.blocks); BuildWorld.Active.RestoreHome(data.hasHome, data.homeCell); }
            if (data.version >= 5 && data.homestead != null) FurnitureWorld.Ensure().home = data.homestead;
            if (data.version >= 4 && data.furnishings != null) FurnitureWorld.Ensure().Restore(data.furnishings);
            if (player.TryGetComponent(out PlayerBuffs kept)) kept.Restore(data.version >= 5 ? data.buffs : null);
            if (player.TryGetComponent(out PlayerVitals vitals)) vitals.Restore(data.version >= 6 ? data.vitals : null);
            MarketOrders market = MarketOrders.Active;
            if (market && data.version >= 2) market.Restore(data.marketCompleted, data.marketItem, data.marketCrop, data.marketAmount, data.marketReward);
            var rod = player.GetComponent<FishingRod>();
            if (rod && !string.IsNullOrEmpty(data.bait)) rod.bait = data.bait;
            if (Wildlife.Active) Wildlife.Active.Restore(data.seen);
            if (WildMonsters.Active) WildMonsters.Active.RestoreSeen(data.monstersSeen);
            if (belt) belt.RestoreDug(data.dug);
            if (GroundItems.Active) foreach (SavedGround thing in data.ground) GroundItems.Active.Place(thing);
            var hud = UnityEngine.Object.FindAnyObjectByType<VillageHud>();
            if (hud && data.visited != null) hud.Restore(data.visited);
            player.GetComponent<PlayerToolbelt>()?.Notify(Lang.T("save.loaded"));
        }
        static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);
        static T FindById<T>(IEnumerable<T> things, string id) where T : Component
        {
            if (string.IsNullOrEmpty(id)) return null;
            foreach (T thing in things) if (PersistentWorldId.Of(thing) == id) return thing;
            return null;
        }
    }

    [Serializable]
    public sealed class SaveData
    {
        public int version;
        public string saved;
        public int day = 1, season, year = 1;
        public float minutes = VillageClock.Dawn;
        public Vector3 position;
        public float facing;
        public int coins = PlayerWallet.StartingCoins;
        public List<string> bag = new List<string>();
        public List<int> counts = new List<int>();
        public List<SavedStack> quick = new List<SavedStack>(), backpack = new List<SavedStack>();
        public int selected = -1;
        public string[] worn;
        public List<Vector4> cleared = new List<Vector4>();
        public int plotsUsed;
        public List<SavedPlot> plots = new List<SavedPlot>(), beds = new List<SavedPlot>();
        public List<Vector3> stumps = new List<Vector3>();
        public List<int> stumpDays = new List<int>();
        public List<string> stumpIds = new List<string>();
        [Tooltip("For each stump: 0 standing, 1 dug out with the shovel (back on its day), 2 dug out inside a homestead's claim (gone for good).")]
        public List<int> stumpDug = new List<int>();
        public List<Vector3> rocks = new List<Vector3>();
        public List<int> rockDays = new List<int>();
        public List<string> rockIds = new List<string>();
        public List<SavedBlock> blocks = new List<SavedBlock>();
        [Tooltip("Version 4: crafted furnishings placed anywhere in loaded world space; version 5 adds what each holds and is doing.")]
        public List<SavedFurniture> furnishings = new List<SavedFurniture>();
        [Tooltip("Version 5: savings, the expedition chests' store, packed trunks, the letter, the quest board, the dig spot.")]
        public HomesteadState homestead;
        [Tooltip("Version 5: village minutes left of each buff (well fed, rested, fresh, lucky, sharp).")]
        public float[] buffs;
        [Tooltip("Version 6: health, food, water and rest, each 0 to 100.")]
        public float[] vitals;
        public bool hasHome;
        public Vector3Int homeCell;
        public int marketCompleted;
        public string marketItem;
        public bool marketCrop;
        public int marketAmount, marketReward;
        public string bait;
        [Tooltip("Every kind of creature seen so far.")] public List<string> seen = new List<string>();
        [Tooltip("Every kind of the wide lands' monsters met so far (MonsterKinds ids).")] public List<string> monstersSeen = new List<string>();
        [Tooltip("Squares dug with the shovel: x, z, and the day.")] public List<Vector3Int> dug = new List<Vector3Int>();
        public List<SavedGround> ground = new List<SavedGround>();
        public bool[] visited;
        [Tooltip("Version 3: what the player changed out in the streamed world. Each id is a chunk and a tree, rock or (version 6) " +
            "berry bush in it (chunk_2_-1/tree_40); with it, the day it was felled, broken or picked. Kept only until it has grown back.")]
        public List<string> worldIds = new List<string>();
        public List<int> worldDays = new List<int>();
        [Tooltip("How the chunks were grown when this was saved (WorldStreamer.LayoutVersion).")] public int worldLayout = WorldStreamer.LayoutVersion;
        [Tooltip("Felled trees out in the world whose stumps were dug out (gone till they grow back on their day).")]
        public List<string> worldDug = new List<string>();
        [Tooltip("Trees out in the world dug out inside a homestead's claim: they never grow back.")]
        public List<string> worldCleared = new List<string>();
    }
    [Serializable]
    public sealed class SavedStack
    {
        public bool empty;
        public ToolKind kind;
        public int amount;
        public string crop;
        public FertiliserMix mix;
        public static SavedStack From(ToolStack stack) => stack == null ? new SavedStack { empty = true }
            : new SavedStack { kind = stack.kind, amount = stack.amount, crop = stack.crop, mix = stack.mix };
        public ToolStack ToStack() => empty ? null : new ToolStack { kind = kind, amount = amount, crop = crop, mix = mix };
    }
    [Serializable]
    public sealed class SavedPlot
    {
        public Vector3 position;
        public bool sown;
        public string crop;
        public float growth, moisture, dry, grown;
        public FertiliserMix fertiliser;
        public static SavedPlot From(FarmPlot plot)
        {
            plot.Saved(out bool sown, out float growth, out float wet, out FertiliserMix mix, out float dry, out float grown);
            return new SavedPlot { position = plot.transform.position, sown = sown, crop = plot.CropId, growth = growth, moisture = wet, fertiliser = mix, dry = dry, grown = grown };
        }
        public void Put(FarmPlot plot) => plot.Restore(sown, crop, growth, moisture, fertiliser, dry, grown);
    }
    [Serializable]
    public sealed class SavedGround
    {
        public bool tool;
        public ToolKind kind;
        public string item, crop;
        public FertiliserMix mix;
        public int amount;
        public Vector3 position;
        public float turn;
        [Tooltip("Version 6: a log or a lump of rock (GroundItem.look), gathered by walking over it.")] public string look;
        public bool gather;
        public static SavedGround From(GroundItem thing) => new SavedGround
        {
            tool = thing.isTool, kind = thing.tool, item = thing.item, crop = thing.crop, mix = thing.mix, amount = thing.amount,
            position = thing.transform.position, turn = thing.transform.eulerAngles.y, look = thing.look, gather = thing.gather,
        };
    }
}
