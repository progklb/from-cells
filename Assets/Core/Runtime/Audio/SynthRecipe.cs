using System;
using System.Collections.Generic;
using UnityEngine;

namespace Core
{
    /// <summary>
    /// A sound described in plain terms, rendered by <see cref="Synth"/>: a length, and one or more layers
    /// mixed together. Each layer is a waveform at a pitch that can slide or step, shaped by a volume
    /// envelope, with optional wobble and flutter.
    /// </summary>
    [Serializable]
    public sealed class SynthRecipe
    {
        [Tooltip("Length of the sound in seconds.")]
        public float Seconds = 0.2f;
        public List<SynthLayer> Layers = new List<SynthLayer> { new SynthLayer() };

        public AudioClip Render(string name) => Synth.Render(name, Seconds, Sample);

        /// <summary>The mixed value at time t (seconds), n being t as a share of the length.</summary>
        public float Sample(float t, float n)
        {
            float sum = 0f;
            foreach (var layer in Layers) sum += layer.Sample(t, n);
            return sum;
        }
    }

    public enum SynthWave
    {
        Sine,
        Triangle,
        Square,
        /// <summary>White noise; pitch is ignored.</summary>
        Noise,
        /// <summary>A struck bar with its own decay; the envelope is usually left at Hold.</summary>
        Mallet,
    }

    public enum PitchSlide
    {
        /// <summary>Slides evenly from start to end.</summary>
        Even,
        /// <summary>Starts slowly and speeds up towards the end pitch.</summary>
        Accelerating,
    }

    public enum SynthEnvelope
    {
        /// <summary>Full volume throughout.</summary>
        Hold,
        /// <summary>A quick rise over Attack, then a fall; a higher Power falls faster.</summary>
        Pluck,
        /// <summary>Rises to the middle and falls away again; Power below 1 makes it fuller.</summary>
        Swell,
    }

    [Serializable]
    public sealed class SynthLayer
    {
        public SynthWave Wave = SynthWave.Sine;
        [Tooltip("Loudness of this layer, 0 to 1.")]
        public float Level = 0.5f;

        [Header("Pitch")]
        [Tooltip("Pitch at the start, in Hz (440 is the A above middle C).")]
        public float StartHz = 440f;
        [Tooltip("Pitch at the end, in Hz. The same as Start for a steady note.")]
        public float EndHz = 440f;
        public PitchSlide Slide = PitchSlide.Even;
        [Tooltip("If set, the sound plays these pitches in turn, in equal parts, instead of sliding.")]
        public float[] Steps = new float[0];
        [Tooltip("Pitch wobble: how far the pitch swings, in Hz...")]
        public float VibratoHz;
        [Tooltip("...and how many times a second.")]
        public float VibratoRate;
        [Tooltip("A wobble in time rather than pitch, in seconds; makes a liquid, warbling sound...")]
        public float Warble;
        [Tooltip("...and how many times a second.")]
        public float WarbleRate;

        [Header("Volume")]
        public SynthEnvelope Envelope = SynthEnvelope.Pluck;
        [Tooltip("Pluck only: the share of the sound spent rising to full volume.")]
        [Range(0f, 1f)] public float Attack = 0.02f;
        [Tooltip("How sharply the volume falls (Pluck) or how full the swell is (Swell, where 1 is a plain arch).")]
        public float Power = 2f;
        [Tooltip("Also fade steadily to silence over the whole sound.")]
        public bool FadeOut;
        [Tooltip("Flutter: volume swings around this level...")]
        public float FlutterCentre = 1f;
        [Tooltip("...by this much (negative turns it upside down)...")]
        public float FlutterDepth;
        [Tooltip("...this many times a second...")]
        public float FlutterRate;
        [Tooltip("...as a smooth wave, or an on/off chop.")]
        public bool FlutterChops;

        public float Sample(float t, float n)
        {
            float hz;
            if (Steps != null && Steps.Length > 0) hz = Steps[Mathf.Min(Steps.Length - 1, (int)(n * Steps.Length))];
            else hz = Mathf.Lerp(StartHz, EndHz, Slide == PitchSlide.Accelerating ? n * n : n);
            if (VibratoHz != 0f) hz += VibratoHz * Synth.Sine(t, VibratoRate);
            float tt = Warble != 0f ? t + Warble * Synth.Sine(t, WarbleRate) : t;

            float v;
            switch (Wave)
            {
                case SynthWave.Triangle: v = Synth.Tri(tt, hz); break;
                case SynthWave.Square: v = Synth.Square(tt, hz); break;
                case SynthWave.Noise: v = Synth.Noise(); break;
                case SynthWave.Mallet: v = Synth.Mallet(tt, n, hz); break;
                default: v = Synth.Sine(tt, hz); break;
            }

            float gain = Level;
            switch (Envelope)
            {
                case SynthEnvelope.Pluck: gain *= Synth.Env(n, Attack, Power); break;
                case SynthEnvelope.Swell: gain *= Power == 1f ? Mathf.Sin(n * Mathf.PI) : Mathf.Pow(Mathf.Sin(n * Mathf.PI), Power); break;
            }
            if (FadeOut) gain *= 1f - n;
            if (FlutterDepth != 0f) gain *= FlutterCentre + FlutterDepth * (FlutterChops ? Synth.Square(t, FlutterRate) : Synth.Sine(t, FlutterRate));
            else if (FlutterCentre != 1f) gain *= FlutterCentre;
            return v * gain;
        }
    }
}
