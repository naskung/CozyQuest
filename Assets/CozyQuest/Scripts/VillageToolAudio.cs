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
            if (kind is ToolKind.Seeds or ToolKind.WateringCan or ToolKind.Fertiliser or ToolKind.FishingRod or ToolKind.Lantern) return;
            SwingCount++;
            LastSwing = kind;
            // The heavier axe moves more air, so its whoosh sits a little lower; the light sickle a little higher.
            VillageSounds.Play(Sfx.Swing, Master * Mathf.Clamp01(settings.swingVolume) * (kind == ToolKind.Sickle ? .7f : 1f),
                kind == ToolKind.Axe ? .9f : kind == ToolKind.Sickle ? 1.3f : 1.05f);
        }
        public void PlayImpact(ToolKind kind)
        {
            if (kind is ToolKind.Seeds or ToolKind.Fertiliser or ToolKind.FishingRod or ToolKind.Lantern or ToolKind.BugNet) return;
            ImpactCount++;
            LastImpact = kind;
            if (kind == ToolKind.Axe) { VillageSounds.Play(Sfx.AxeHit, Impact); VillageSounds.Play(Sfx.Leaves, Impact * .35f, .9f); }
            // The hammer knocks: a higher, shorter crack of wood, or of stone.
            else if (kind == ToolKind.Hammer) VillageSounds.Play(Sfx.AxeHit, Impact * .8f, 1.35f);
            // The pickaxe rings on stone: the chop pitched right up, and a knock.
            else if (kind == ToolKind.Pickaxe) { VillageSounds.Play(Sfx.AxeHit, Impact * .85f, 1.7f); VillageSounds.Play(Sfx.Bump, Impact * .4f, 1.4f); }
            // Grass parting: a pluck and a rustle, pitched up for the thin stalks.
            // The can is not a strike: water running from the rose onto the soil.
            else if (kind == ToolKind.WateringCan) VillageSounds.Play(Sfx.Pour, Impact * .8f);
            else if (kind == ToolKind.Sickle) { VillageSounds.Play(Sfx.Harvest, Impact * .7f, 1.2f); VillageSounds.Play(Sfx.Leaves, Impact * .5f, 1.35f); }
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
