using UnityEngine;

namespace CozyQuest
{
    [System.Serializable]
    public sealed class ToolSoundSettings
    {
        [Range(0f, 1f)] public float masterVolume = 1f;
        [Range(0f, 1f)] public float swingVolume = .7f;
        [Range(0f, 1f)] public float impactVolume = 1f;
    }

    /// <summary>Tool and felling sounds, all recorded: the swing, an axe biting a trunk with its leaves shaking,
    /// a hoe cutting into soil, and a tree cracking, going over and crashing down. The counts are for the play check.</summary>
    public sealed class VillageToolAudio : MonoBehaviour
    {
        public ToolSoundSettings settings = new ToolSoundSettings();
        public int SwingCount { get; private set; }
        public int ImpactCount { get; private set; }
        public ToolKind LastSwing { get; private set; }
        public ToolKind LastImpact { get; private set; }
        float Master => Mathf.Clamp01(settings.masterVolume);
        float Impact => Master * Mathf.Clamp01(settings.impactVolume);

        public void PlaySwing(ToolKind kind)
        {
            if (kind != ToolKind.Hoe && kind != ToolKind.Axe) return;
            SwingCount++;
            LastSwing = kind;
            // The heavier axe moves more air, so its whoosh sits a little lower.
            VillageSounds.Play(Sfx.Swing, Master * Mathf.Clamp01(settings.swingVolume), kind == ToolKind.Axe ? .9f : 1.05f);
        }
        public void PlayImpact(ToolKind kind)
        {
            if (kind != ToolKind.Hoe && kind != ToolKind.Axe) return;
            ImpactCount++;
            LastImpact = kind;
            if (kind == ToolKind.Axe) { VillageSounds.Play(Sfx.AxeHit, Impact); VillageSounds.Play(Sfx.Leaves, Impact * .35f, .9f); }
            else VillageSounds.Play(Sfx.SoilHit, Impact);
        }
        // The recorded fall opens with the trunk cracking and crashes about 1.3 s in, when the tree lands.
        public void PlayTreeCreak()
        {
            VillageSounds.Play(Sfx.TreeFall, Impact);
            VillageSounds.Play(Sfx.TrunkCreak, Impact * .55f, .8f);
        }
        public void PlayTreeFall() => VillageSounds.Play(Sfx.Leaves, Impact * .9f, .8f);
        public void PlayLogs() => VillageSounds.Play(Sfx.Logs, Impact * .8f);
    }
}
