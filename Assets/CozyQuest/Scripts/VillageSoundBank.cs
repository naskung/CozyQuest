using System;
using UnityEngine;

namespace CozyQuest
{
    /// <summary>What is under the wanderer's feet, for footsteps.</summary>
    public enum Surface { Grass, Stone, Masonry, Wood, Soil, Gravel }
    /// <summary>Every action in the village that makes a sound.</summary>
    public enum Sfx { Swing, AxeHit, SoilHit, Leaves, TrunkCreak, TreeFall, Logs, Harvest, Sow, DoorOpen, DoorClose, BagOpen, BagRustle, Equip, Land, Jump, Bump, Pour, Fill }

    /// <summary>All recorded sounds the village plays, each with a few takes, a level and a pitch spread.
    /// The clips are CC0 field recordings; their sources are listed in Assets/CozyQuest/Imported/*/README.md.</summary>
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
        [Header("Garden")]
        public Sound harvest = new Sound(), sow = new Sound();
        [Tooltip("Water running from the can's rose onto soil.")] public Sound pour = new Sound();
        [Tooltip("The can filling from the well's bucket.")] public Sound fill = new Sound();
        [Header("House and satchel")]
        public Sound doorOpen = new Sound(), doorClose = new Sound(), bagOpen = new Sound(), bagRustle = new Sound(), equip = new Sound();
        [Header("Body")]
        public Sound land = new Sound(), jump = new Sound(), bump = new Sound();
        [Header("Wildlife")]
        [Tooltip("Short calls played from individual perched and ground songbirds.")] public Sound songbird = new Sound();
        [Tooltip("Pond-side croaks, used only by frogs and toads after dusk.")] public Sound frog = new Sound();
        [Tooltip("Rare, distant calls from a roaming fox.")] public Sound fox = new Sound();
        [Tooltip("A rare owl call from a nocturnal bird.")] public Sound owl = new Sound();
        [Tooltip("A brief wing rush when a nearby bird is startled.")] public Sound wings = new Sound();
        [Header("Ambience")]
        public AudioClip meadow;
        [Range(0f, 1f)] public float meadowVolume = .45f;
        public AudioClip breeze;
        [Range(0f, 1f)] public float breezeVolume = .3f;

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
            Sfx.Land => land, Sfx.Jump => jump, Sfx.Pour => pour, Sfx.Fill => fill, _ => bump,
        };
    }
}
