using System;
using UnityEngine;

namespace CozyQuest
{
    /// <summary>What is under the wanderer's feet, for footsteps.</summary>
    public enum Surface { Grass, Stone, Masonry, Wood, Soil, Gravel }
    /// <summary>Every action in the village that makes a sound.</summary>
    public enum Sfx
    {
        Swing, AxeHit, SoilHit, Leaves, TrunkCreak, TreeFall, Logs, Harvest, Sow, DoorOpen, DoorClose, BagOpen, BagRustle, Equip, Land, Jump, Bump, Pour, Fill,
        // The homestead: placing and using furniture, its stations, and what they make.
        PlaceFurniture, ChestOpen, ChestClose, Drawer, PutIn, Coins, Ding, Click, Page, Book, Map, Write, Eat, Drink, Ignite, Snuff, Lamp, OvenDoor,
        Anvil, Chisel, Hammer, Knife, Glass, Pot, Latch, Creak, Bath, Bell, HandBell, Chime, ClockChime, Mail, Sparkle, Hen, Rooster, Sheep, Goat,
        // Tools, the pond and the rocks.
        Cast, Reel, Plop, Splash, RockBreak, PickStone, Build,
        // Fighting (2026-10-08): each weapon's swing and blow (WeaponType.swing, .hit), shots and where they land, the wanderer
        // hurt, and the creatures' voices (Monster.Voice). Appended only.
        SwingBlade, HitBlade, HitBlunt, Punch, Clang, BowShot, CrossbowShot, ArrowHit, MagicCast, MagicHit, Hurt,
        SlimeHurt, SlimeDie, BoneHurt, BoneDie, Squeak, MonsterHurt, MonsterDie, MonsterGrowl,
    }

    /// <summary>All recorded sounds the village plays, each with a few takes, a level and a pitch spread.
    /// The clips are CC0 recordings; their sources are listed in Assets/CozyQuest/Imported/*/README.md.</summary>
    [CreateAssetMenu(menuName = "CozyQuest/Sound bank")]
    public sealed class VillageSoundBank : ScriptableObject
    {
        [Serializable]
        public sealed class Sound
        {
            public AudioClip[] clips = Array.Empty<AudioClip>();
            [Range(0f, 1f)] public float volume = .7f;
            [Tooltip("Each play picks a pitch in this range, so repeats never sound identical.")]
            public Vector2 pitch = new Vector2(.94f, 1.06f);
            public bool Empty => clips == null || clips.Length == 0;
        }
        [Header("Footsteps")]
        public Sound grass = new Sound(), stone = new Sound(), masonry = new Sound(), wood = new Sound(), soil = new Sound(), gravel = new Sound();
        [Header("Tools and trees")]
        public Sound swing = new Sound(), axeHit = new Sound(), soilHit = new Sound(), leaves = new Sound(), trunkCreak = new Sound(), treeFall = new Sound(), logs = new Sound();
        public Sound pickStone = new Sound(), rockBreak = new Sound(), hammer = new Sound(), build = new Sound();
        [Header("Garden")]
        public Sound harvest = new Sound(), sow = new Sound();
        [Tooltip("Water running from the can's rose onto soil.")] public Sound pour = new Sound();
        [Tooltip("The can filling from the well's bucket.")] public Sound fill = new Sound();
        [Header("The pond")]
        public Sound cast = new Sound(), reel = new Sound(), plop = new Sound(), splash = new Sound();
        [Header("House and satchel")]
        public Sound doorOpen = new Sound(), doorClose = new Sound(), bagOpen = new Sound(), bagRustle = new Sound(), equip = new Sound();
        [Header("Body")]
        public Sound land = new Sound(), jump = new Sound(), bump = new Sound(), eat = new Sound(), drink = new Sound();
        [Header("Homestead")]
        public Sound placeFurniture = new Sound(), chestOpen = new Sound(), chestClose = new Sound(), drawer = new Sound(), putIn = new Sound(), coins = new Sound(),
            ding = new Sound(), click = new Sound(), page = new Sound(), book = new Sound(), map = new Sound(), write = new Sound(), ignite = new Sound(), snuff = new Sound(),
            lamp = new Sound(), ovenDoor = new Sound(), anvil = new Sound(), chisel = new Sound(), knife = new Sound(), glass = new Sound(), pot = new Sound(),
            latch = new Sound(), creak = new Sound(), bath = new Sound(), bell = new Sound(), handBell = new Sound(), chime = new Sound(), clockChime = new Sound(),
            mail = new Sound(), sparkle = new Sound(), hen = new Sound(), rooster = new Sound(), sheep = new Sound(), goat = new Sound();
        [Header("Fighting")]
        [Tooltip("A blade cutting the air (swords, daggers, axes).")] public Sound swingBlade = new Sound();
        [Tooltip("A blade landing on a creature.")] public Sound hitBlade = new Sound();
        [Tooltip("A heavy blunt blow (the war hammer), and a fist's.")] public Sound hitBlunt = new Sound(), punch = new Sound();
        [Tooltip("Metal on bone or armour.")] public Sound clang = new Sound();
        public Sound bowShot = new Sound(), crossbowShot = new Sound(), arrowHit = new Sound(), magicCast = new Sound(), magicHit = new Sound();
        [Tooltip("The wanderer struck by a creature.")] public Sound hurt = new Sound();
        [Tooltip("The creatures' voices: slimes, bones, small flyers, and the rest (pitched by size).")]
        public Sound slimeHurt = new Sound(), slimeDie = new Sound(), boneHurt = new Sound(), boneDie = new Sound(), squeak = new Sound(),
            monsterHurt = new Sound(), monsterDie = new Sound(), monsterGrowl = new Sound();
        [Header("Wildlife")]
        [Tooltip("Short calls played from individual perched and ground songbirds.")] public Sound songbird = new Sound();
        [Tooltip("Pond-side croaks, used only by frogs and toads after dusk.")] public Sound frog = new Sound();
        [Tooltip("Rare, distant calls from a roaming fox.")] public Sound fox = new Sound();
        [Tooltip("A rare owl call from a nocturnal bird.")] public Sound owl = new Sound();
        [Tooltip("A brief wing rush when a nearby bird is startled.")] public Sound wings = new Sound();
        [Tooltip("Crows, magpies and jays.")] public Sound crow = new Sound();
        [Tooltip("Wood pigeons and turtle doves cooing.")] public Sound dove = new Sound();
        public Sound woodpecker = new Sound(), duck = new Sound(), squirrel = new Sound(), cicada = new Sound(), cricket = new Sound(), bee = new Sound();
        [Tooltip("A fish jumping in the pond.")] public Sound fish = new Sound();
        [Header("Loops (a station at work, a fountain, bees…)")]
        public AudioClip fireLoop, sizzleLoop, boilLoop, sawLoop, chiselLoop, anvilLoop, loomLoop, spinningLoop, millLoop, churnLoop, chopLoop, beesLoop, fountainLoop, musicBoxLoop, clockLoop, swingLoop, waterfallLoop;
        [Header("Ambience")]
        public AudioClip meadow;
        [Range(0f, 1f)] public float meadowVolume = .45f;
        public AudioClip breeze;
        [Range(0f, 1f)] public float breezeVolume = .3f;
        [Tooltip("Crickets after dark, in place of the daytime meadow.")] public AudioClip night;
        [Range(0f, 1f)] public float nightVolume = .4f;

        public Sound Step(Surface surface) => surface switch
        {
            Surface.Stone => stone, Surface.Masonry => masonry, Surface.Wood => wood,
            Surface.Soil => soil, Surface.Gravel => gravel, _ => grass,
        };
        public Sound Get(Sfx sfx) => sfx switch
        {
            Sfx.Swing => swing, Sfx.AxeHit => axeHit, Sfx.SoilHit => soilHit, Sfx.Leaves => leaves, Sfx.TrunkCreak => trunkCreak,
            Sfx.TreeFall => treeFall, Sfx.Logs => logs, Sfx.Harvest => harvest, Sfx.Sow => sow, Sfx.DoorOpen => doorOpen,
            Sfx.DoorClose => doorClose, Sfx.BagOpen => bagOpen, Sfx.BagRustle => bagRustle, Sfx.Equip => equip,
            Sfx.Land => land, Sfx.Jump => jump, Sfx.Pour => pour, Sfx.Fill => fill,
            Sfx.PlaceFurniture => placeFurniture, Sfx.ChestOpen => chestOpen, Sfx.ChestClose => chestClose, Sfx.Drawer => drawer, Sfx.PutIn => putIn,
            Sfx.Coins => coins, Sfx.Ding => ding, Sfx.Click => click, Sfx.Page => page, Sfx.Book => book, Sfx.Map => map, Sfx.Write => write,
            Sfx.Eat => eat, Sfx.Drink => drink, Sfx.Ignite => ignite, Sfx.Snuff => snuff, Sfx.Lamp => lamp, Sfx.OvenDoor => ovenDoor, Sfx.Anvil => anvil,
            Sfx.Chisel => chisel, Sfx.Hammer => hammer, Sfx.Knife => knife, Sfx.Glass => glass, Sfx.Pot => pot, Sfx.Latch => latch, Sfx.Creak => creak,
            Sfx.Bath => bath, Sfx.Bell => bell, Sfx.HandBell => handBell, Sfx.Chime => chime, Sfx.ClockChime => clockChime, Sfx.Mail => mail,
            Sfx.Sparkle => sparkle, Sfx.Hen => hen, Sfx.Rooster => rooster, Sfx.Sheep => sheep, Sfx.Goat => goat,
            Sfx.Cast => cast, Sfx.Reel => reel, Sfx.Plop => plop, Sfx.Splash => splash, Sfx.RockBreak => rockBreak, Sfx.PickStone => pickStone, Sfx.Build => build,
            Sfx.SwingBlade => swingBlade, Sfx.HitBlade => hitBlade, Sfx.HitBlunt => hitBlunt, Sfx.Punch => punch, Sfx.Clang => clang,
            Sfx.BowShot => bowShot, Sfx.CrossbowShot => crossbowShot, Sfx.ArrowHit => arrowHit, Sfx.MagicCast => magicCast, Sfx.MagicHit => magicHit,
            Sfx.Hurt => hurt, Sfx.SlimeHurt => slimeHurt, Sfx.SlimeDie => slimeDie, Sfx.BoneHurt => boneHurt, Sfx.BoneDie => boneDie,
            Sfx.Squeak => squeak, Sfx.MonsterHurt => monsterHurt, Sfx.MonsterDie => monsterDie, Sfx.MonsterGrowl => monsterGrowl,
            _ => bump,
        };
        public AudioClip Loop(LoopSound loop) => loop switch
        {
            LoopSound.Fire => fireLoop, LoopSound.Sizzle => sizzleLoop, LoopSound.Boil => boilLoop, LoopSound.Saw => sawLoop, LoopSound.Chisel => chiselLoop,
            LoopSound.Anvil => anvilLoop, LoopSound.Loom => loomLoop, LoopSound.Spinning => spinningLoop, LoopSound.Mill => millLoop, LoopSound.Churn => churnLoop,
            LoopSound.Chop => chopLoop, LoopSound.Bees => beesLoop, LoopSound.Fountain => fountainLoop, LoopSound.MusicBox => musicBoxLoop,
            LoopSound.Clock => clockLoop, LoopSound.Swing => swingLoop, LoopSound.Waterfall => waterfallLoop, _ => null,
        };
    }
}
