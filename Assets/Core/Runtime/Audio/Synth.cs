using System;
using UnityEngine;

namespace Core
{
    /// <summary>Tiny offline synthesizer: every sound in the game is computed from these few functions.</summary>
    public static class Synth
    {
        public const int SampleRate = 44100;

        /// <summary>sample(t, normalisedT) returns a raw sample.</summary>
        public static AudioClip Render(string name, float seconds, Func<float, float, float> sample)
        {
            int n = Mathf.CeilToInt(seconds * SampleRate);
            var data = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SampleRate;
                data[i] = Mathf.Clamp(sample(t, i / (float)n), -1f, 1f);
            }
            var clip = AudioClip.Create(name, n, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        public static float Sine(float t, float hz) => Mathf.Sin(t * hz * Mathf.PI * 2f);
        public static float Tri(float t, float hz) => Mathf.PingPong(t * hz * 4f, 2f) - 1f;
        public static float Square(float t, float hz) => Sine(t, hz) >= 0f ? 1f : -1f;

        /// <summary>Attack/decay envelope over normalised time.</summary>
        public static float Env(float n, float attack = 0.02f, float power = 2f) =>
            n < attack ? n / attack : Mathf.Pow(1f - (n - attack) / (1f - attack), power);

        static System.Random NoiseRng = new System.Random(7);

        /// <summary>Restarts the noise sequence, so a sound with noise in it can be rendered identically twice.</summary>
        public static void SeedNoise(int seed) => NoiseRng = new System.Random(seed);
        public static float Noise() => (float)NoiseRng.NextDouble() * 2f - 1f;

        /// <summary>Soft mallet-like note used by the music box and by species calls.</summary>
        public static float Mallet(float t, float n, float hz) =>
            (Sine(t, hz) * 0.75f + Sine(t, hz * 2.01f) * 0.2f + Sine(t, hz * 3.98f) * 0.08f * (1f - n)) * Env(n, 0.01f, 2.6f);
    }
}
