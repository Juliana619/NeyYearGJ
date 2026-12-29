using System;
using UnityEngine;

namespace NewYearHustle
{
    public sealed class GameAudioSettings : ScriptableObject
    {
        public const string ResourcePath = "Audio/AudioManager";

        [Serializable]
        private struct ClipLevel
        {
            [SerializeField] internal AudioClip clip;
            [SerializeField, Range(0, 2)] internal float gain;
        }

        [SerializeField] private ClipLevel[] effects = Array.Empty<ClipLevel>();
        [SerializeField] private ClipLevel[] music = Array.Empty<ClipLevel>();

        internal float EffectGain(AudioClip clip) => FindGain(effects, clip);
        internal float MusicGain(AudioClip clip) => FindGain(music, clip);

        private static float FindGain(ClipLevel[] levels, AudioClip clip)
        {
            if (clip != null)
            {
                foreach (ClipLevel level in levels)
                {
                    if (level.clip == clip)
                        return Mathf.Clamp(level.gain, 0, 2);
                }
            }

            return 1f;
        }
    }
}
