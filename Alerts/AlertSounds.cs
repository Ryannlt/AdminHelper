using DarkTonic.MasterAudio;
using UnityEngine;

namespace AdminHelper
{
    internal static class AlertSounds
    {
        private const float QuietSeconds = 0.5f;
        private const float Percent = 100f;

        private static float _nextTime;

        public static void Play()
        {
            string group = GroupOf(Settings.AlertSound.Value);
            if (Time.unscaledTime < _nextTime) return;
            if (MasterAudio.SafeInstance == null || MasterAudio.GrabGroup(group, false) == null) return;

            _nextTime = Time.unscaledTime + QuietSeconds;
            MasterAudio.PlaySoundAndForget(group, Mathf.Clamp01(Settings.AlertVolume.Value / Percent));
        }

        public static void Load()
        {
            MasterAudioGroup group = (MasterAudio.SafeInstance == null) ? null : MasterAudio.GrabGroup(GroupOf(Settings.AlertSound.Value), false);
            if (group == null || group.groupVariations == null) return;

            for (int i = 0; i < group.groupVariations.Count; i++)
            {
                AudioSource source = group.groupVariations[i].VarAudio;
                if (source != null && source.clip != null) source.clip.LoadAudioData();
            }
        }

        public static string NameOf(AlertSound sound)
        {
            return (sound == AlertSound.DrumRoll) ? "Drum roll" : "Squad notification";
        }

        private static string GroupOf(AlertSound sound)
        {
            return (sound == AlertSound.DrumRoll) ? "Audio Cue - Capture Point Owner Change" : "Audio Cue - Squads - Squad Notification";
        }
    }
}
