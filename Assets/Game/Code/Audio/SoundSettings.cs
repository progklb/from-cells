using UnityEngine;

namespace LongMemory
{
    /// <summary>The player's music and effects volumes, 0 to 1, remembered between sessions.</summary>
    public static class SoundSettings
    {
        const string MusicKey = "volume.music", EffectsKey = "volume.effects";

        static float? _music, _effects;

        public static float Music
        {
            get => _music ??= PlayerPrefs.GetFloat(MusicKey, 0.8f);
            set { _music = Mathf.Clamp01(value); PlayerPrefs.SetFloat(MusicKey, _music.Value); }
        }

        public static float Effects
        {
            get => _effects ??= PlayerPrefs.GetFloat(EffectsKey, 0.8f);
            set { _effects = Mathf.Clamp01(value); PlayerPrefs.SetFloat(EffectsKey, _effects.Value); }
        }
    }
}
