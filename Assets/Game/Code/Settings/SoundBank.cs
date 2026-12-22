using System;
using System.Collections.Generic;
using Core;
using Groundwork.Sound;
using UnityEngine;

namespace LongMemory
{
    /// <summary>
    /// Every sound effect as a synth recipe, and the generative music's instruments, scale and moods.
    /// In play mode, editing a recipe re-renders it and plays it, so changes can be heard at once.
    /// </summary>
    [CreateAssetMenu(menuName = "From Cells/Sound Bank", fileName = "SoundBank")]
    public sealed class SoundBank : SettingsAsset<SoundBank>
    {
        [Serializable]
        public sealed class Effect
        {
            [Tooltip("Filled in from the sound; only here to label the list.")]
            public string Name;
            public Sound Sound;
            public SynthRecipe Recipe = new SynthRecipe();
        }

        [Serializable]
        public struct MoodMusic
        {
            [Tooltip("Key, in semitones above or below the mild key.")]
            public float Root;
            [Tooltip("Average seconds between notes (each gap varies from 0.6 to 1.8 times this).")]
            public float Gap;
        }

        [Header("Effects")]
        public List<Effect> Effects = new List<Effect>();

        [Header("Music: instruments")]
        [Tooltip("The bell that plays the melody, rendered at middle C and pitched to each note.")]
        public SynthRecipe Bell = new SynthRecipe();
        [Tooltip("The drone underneath. Loops: keep every pitch a whole number of cycles over its length.")]
        public SynthRecipe Pad = new SynthRecipe();
        [Tooltip("Volume of the drone, before the player's music volume.")]
        public float PadVolume = 0.16f;
        [Tooltip("Each bell note's volume is picked between these, before the player's music volume.")]
        public float BellVolumeMin = 0.08f, BellVolumeMax = 0.2f;

        [Header("Music: notes")]
        [Tooltip("The scale the melody walks, in semitones above the key.")]
        public float[] Scale = { 0f, 2f, 4f, 7f, 9f, 12f, 14f, 16f };
        public MoodMusic Mild = new MoodMusic { Root = 0f, Gap = 1f };
        public MoodMusic Bloom = new MoodMusic { Root = 5f, Gap = 0.55f };
        public MoodMusic Frost = new MoodMusic { Root = -3f, Gap = 1.5f };
        public MoodMusic Scorch = new MoodMusic { Root = 1f, Gap = 0.7f };

        /// <summary>Raised in play mode when the asset is edited, so the sounds can be rendered again.</summary>
        public static event Action Edited;

        public SynthRecipe Recipe(Sound sound)
        {
            foreach (var e in Effects) if (e.Sound == sound) return e.Recipe;
            return null;
        }

        public MoodMusic For(Mood mood)
        {
            switch (mood)
            {
                case Mood.Frost: return Frost;
                case Mood.Scorch: return Scorch;
                case Mood.Bloom: return Bloom;
                default: return Mild;
            }
        }

        void OnValidate()
        {
            foreach (var e in Effects) e.Name = e.Sound.ToString();
            if (Application.isPlaying) Edited?.Invoke();
        }
    }
}
