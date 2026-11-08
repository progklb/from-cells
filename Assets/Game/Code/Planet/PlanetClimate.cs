using System;
using UnityEngine;

namespace LongMemory
{
    public enum Mood { Mild, Bloom, Frost, Scorch }

    /// <summary>
    /// Old Mumu, the planet, is moody. Climate is a pure state machine; stages read it
    /// and the shaders display it. Strain from over-exploiting the planet makes it testier.
    /// </summary>
    public sealed class PlanetClimate
    {
        const float BaseMoodLength = 48f;
        const float BlendSpeed = 0.25f;
        const float StrainShortening = 0.5f;

        const double LeanChance = 0.35;

        readonly System.Random _rng;
        readonly Func<Mood?> _lean;
        float _timer;

        public Mood Current { get; private set; } = Mood.Mild;
        public Mood Previous { get; private set; } = Mood.Mild;
        /// <summary>The last non-mild mood, which species adapt to when an age turns.</summary>
        public Mood LastHarsh { get; private set; } = Mood.Mild;
        /// <summary>0..1 easing from the previous mood to the current one.</summary>
        public float Blend { get; private set; } = 1f;
        /// <summary>0..1 how much the planet is fed up with you.</summary>
        public float Strain { get; private set; }
        public int Shifts { get; private set; }

        public event Action<Mood> Shifted;

        /// <param name="lean">The mood this world keeps drifting back to, read at each shift (the planet can be rerolled), or null.</param>
        public PlanetClimate(System.Random rng, Func<Mood?> lean = null)
        {
            _rng = rng;
            _lean = lean;
            _timer = BaseMoodLength;
        }

        public float MoodLength => BaseMoodLength * (1f - Strain * StrainShortening);

        public float Weight(Mood mood)
        {
            if (Current == Previous) return Current == mood ? 1f : 0f;
            return (Current == mood ? Blend : 0f) + (Previous == mood ? 1f - Blend : 0f);
        }

        public float Frost => Weight(Mood.Frost);
        public float Scorch => Weight(Mood.Scorch);
        public float Lushness => Weight(Mood.Bloom);

        public void AddStrain(float amount) => Strain = Mathf.Clamp01(Strain + amount);

        public void Tick(float dt)
        {
            Blend = Mathf.Min(1f, Blend + dt * BlendSpeed);
            _timer -= dt;
            if (_timer <= 0f) ShiftTo(NextMood());
        }

        public void ShiftTo(Mood mood)
        {
            Previous = Current;
            Current = mood;
            Blend = 0f;
            Shifts++;
            _timer = MoodLength;
            if (mood == Mood.Frost || mood == Mood.Scorch) LastHarsh = mood;
            Shifted?.Invoke(mood);
        }

        /// <summary>Moods never repeat; strained planets lean harsher, and some worlds lean one way of their own.</summary>
        Mood NextMood()
        {
            var lean = _lean?.Invoke();
            if (lean.HasValue && lean.Value != Current && _rng.NextDouble() < LeanChance) return lean.Value;
            Mood next;
            do
            {
                double roll = _rng.NextDouble();
                double harsh = 0.4 + Strain * 0.4;
                if (roll < harsh) next = _rng.NextDouble() < 0.5 ? Mood.Frost : Mood.Scorch;
                else next = _rng.NextDouble() < 0.5 ? Mood.Bloom : Mood.Mild;
            } while (next == Current);
            return next;
        }
    }
}
