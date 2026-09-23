using System;
using UnityEngine;

namespace CozyQuest
{
    [Serializable]
    public sealed class FootstepSoundSettings
    {
        [Range(0f, 1f), Tooltip("Overall footstep loudness. Zero mutes footsteps.")]
        public float masterVolume = .8f;
        [Range(0f, 1f)] public float walkingVolume = .22f;
        [Range(0f, 1f)] public float runningVolume = .28f;
    }

    /// <summary>Recorded footsteps for whatever is underfoot: grass, stone, masonry, wood, soil or gravel.
    /// Running lands a touch heavier and lower; a take is never repeated twice in a row.</summary>
    public sealed class VillageFootstepAudio
    {
        readonly FootstepSoundSettings settings;
        public VillageFootstepAudio(FootstepSoundSettings settings) { this.settings = settings ?? new FootstepSoundSettings(); }
        public void Play(float runAmount, Surface surface, float weight = 1f)
        {
            VillageSoundBank bank = VillageSounds.Bank;
            if (!bank) return;
            runAmount = Mathf.Clamp01(runAmount);
            float gain = Mathf.Clamp01(settings.masterVolume) * Mathf.Lerp(Mathf.Clamp01(settings.walkingVolume), Mathf.Clamp01(settings.runningVolume), runAmount);
            VillageSounds.Play(bank.Step(surface), gain * 1.5f * weight, 1f - runAmount * .04f);
        }
    }
}
