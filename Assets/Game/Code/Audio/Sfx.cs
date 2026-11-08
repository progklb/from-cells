using System.Collections.Generic;
using UnityEngine;
using Core;

namespace LongMemory
{
    public enum Sound { Pop, Chomp, Slurp, Hurt, Thud, Dash, Pulse, Levelup, Death, Hatch, Place, Remove, UiClick, Step, Whoosh, Note, Fail, Sparkle, Shift, Horn }

    /// <summary>Synthesizes the sound bank on startup and plays it through a small voice pool.</summary>
    public sealed class Sfx : MonoBehaviour
    {
        const int Voices = 16;

        readonly Dictionary<Sound, AudioClip> _clips = new Dictionary<Sound, AudioClip>();
        AudioSource[] _voices;
        int _next;

        public static Sfx Instance { get; private set; }

        public static Sfx Create(Transform parent)
        {
            var go = new GameObject("Sfx");
            go.transform.SetParent(parent, false);
            var s = go.AddComponent<Sfx>();
            s.Build();
            return Instance = s;
        }

        /// <summary>Play from anywhere; pitch gets slight random variation so repeats don't grate.</summary>
        public static void Play(Sound sound, float volume = 1f, float pitch = 1f, float variance = 0.08f)
        {
            if (Instance == null) return;
            var v = Instance._voices[Instance._next = (Instance._next + 1) % Voices];
            v.clip = Instance._clips[sound];
            v.volume = volume * SoundSettings.Effects;
            v.pitch = pitch * (1f + Random.Range(-variance, variance));
            v.Play();
        }

        void Build()
        {
            _voices = new AudioSource[Voices];
            for (int i = 0; i < Voices; i++)
            {
                _voices[i] = gameObject.AddComponent<AudioSource>();
                _voices[i].playOnAwake = false;
                _voices[i].spatialBlend = 0f;
            }

            Bake(Sound.Pop, 0.12f, (t, n) => Synth.Sine(t, Mathf.Lerp(420f, 980f, n)) * Synth.Env(n, 0.05f) * 0.6f);
            Bake(Sound.Chomp, 0.16f, (t, n) => (Synth.Noise() * 0.5f + Synth.Square(t, Mathf.Lerp(220f, 70f, n)) * 0.4f) * Synth.Env(n, 0.01f, 3f));
            Bake(Sound.Slurp, 0.24f, (t, n) => Synth.Tri(t + 0.01f * Synth.Sine(t, 26f), Mathf.Lerp(260f, 760f, n * n)) * Synth.Env(n, 0.1f, 1.4f) * 0.5f);
            Bake(Sound.Hurt, 0.25f, (t, n) => (Synth.Square(t, Mathf.Lerp(310f, 110f, n)) * 0.3f + Synth.Noise() * 0.25f) * Synth.Env(n, 0.01f, 2f));
            Bake(Sound.Thud, 0.2f, (t, n) => Synth.Sine(t, Mathf.Lerp(130f, 42f, n)) * Synth.Env(n, 0.01f, 2f));
            Bake(Sound.Dash, 0.3f, (t, n) => (Synth.Noise() * 0.4f * Mathf.Sin(n * Mathf.PI)) + Synth.Sine(t, Mathf.Lerp(180f, 620f, n)) * 0.25f * Synth.Env(n));
            Bake(Sound.Pulse, 0.55f, (t, n) => (Synth.Sine(t, 523f) + Synth.Sine(t, 659f) * 0.7f + Synth.Sine(t, 784f) * 0.5f) * Synth.Env(n, 0.04f, 2f) * 0.3f);
            Bake(Sound.Levelup, 0.7f, (t, n) => { float hz = n < 0.25f ? 523f : n < 0.5f ? 659f : n < 0.75f ? 784f : 1047f; return Synth.Tri(t, hz) * Synth.Env(n, 0.01f, 0.7f) * 0.45f; });
            Bake(Sound.Death, 0.8f, (t, n) => (Synth.Tri(t, Mathf.Lerp(420f, 60f, n)) * 0.5f + Synth.Noise() * 0.1f * (1f - n)) * Synth.Env(n, 0.02f, 1.2f));
            Bake(Sound.Hatch, 0.45f, (t, n) => Synth.Sine(t, Mathf.Lerp(240f, 1100f, n * n)) * Synth.Env(n, 0.03f, 1.1f) * 0.5f);
            Bake(Sound.Place, 0.16f, (t, n) => Synth.Sine(t, Mathf.Lerp(600f, 300f, n)) * Synth.Env(n, 0.01f, 2f) * 0.6f + Synth.Sine(t, 1200f) * 0.1f * (1f - n));
            Bake(Sound.Remove, 0.18f, (t, n) => Synth.Tri(t, Mathf.Lerp(420f, 160f, n)) * Synth.Env(n, 0.01f, 2f) * 0.5f);
            Bake(Sound.UiClick, 0.05f, (t, n) => Synth.Sine(t, 1200f) * Synth.Env(n, 0.05f, 2f) * 0.4f);
            Bake(Sound.Step, 0.08f, (t, n) => (Synth.Sine(t, Mathf.Lerp(150f, 70f, n)) * 0.7f + Synth.Noise() * 0.25f) * Synth.Env(n, 0.02f, 3f));
            Bake(Sound.Whoosh, 0.9f, (t, n) => Synth.Noise() * 0.28f * Mathf.Sin(n * Mathf.PI) + Synth.Sine(t, Mathf.Lerp(90f, 340f, n)) * 0.2f * Mathf.Sin(n * Mathf.PI));
            Bake(Sound.Note, 0.45f, (t, n) => Synth.Mallet(t, n, 440f) * 0.7f);
            Bake(Sound.Fail, 0.4f, (t, n) => (Synth.Square(t, n < 0.5f ? 196f : 165f)) * Synth.Env(n, 0.01f, 0.8f) * 0.25f);
            Bake(Sound.Sparkle, 0.5f, (t, n) => (Synth.Sine(t, 1760f) * 0.3f + Synth.Sine(t, 2637f) * 0.2f) * Synth.Env(n, 0.01f, 3f) * (0.6f + 0.4f * Synth.Square(t, 18f)));
            Bake(Sound.Shift, 1.6f, (t, n) => (Synth.Sine(t, 73f) * 0.5f + Synth.Sine(t, 110f + 3f * Synth.Sine(t, 0.8f)) * 0.3f + Synth.Noise() * 0.05f) * Mathf.Sin(n * Mathf.PI));
            Bake(Sound.Horn, 0.8f, (t, n) => (Synth.Tri(t, 147f) * 0.5f + Synth.Tri(t, 220f) * 0.35f) * Mathf.Pow(Mathf.Sin(n * Mathf.PI), 0.4f) * 0.7f);
        }

        void Bake(Sound sound, float seconds, System.Func<float, float, float> fn) =>
            _clips[sound] = Synth.Render(sound.ToString(), seconds, fn);
    }

    /// <summary>
    /// Generative ambience: a pad drone plus sparse mallet notes on a pentatonic scale.
    /// The mood of the planet picks the key and the tempo.
    /// </summary>
    public sealed class MusicBox : MonoBehaviour
    {
        static readonly float[] Scale = { 0f, 2f, 4f, 7f, 9f, 12f, 14f, 16f };
        const float PadVolume = 0.16f;

        readonly List<AudioSource> _bells = new List<AudioSource>();
        AudioClip _bell;
        AudioSource _pad;
        PlanetClimate _climate;
        float _timer;
        int _bellIndex;
        int _lastDegree = 3;

        public static MusicBox Create(Transform parent)
        {
            var go = new GameObject("MusicBox");
            go.transform.SetParent(parent, false);
            var m = go.AddComponent<MusicBox>();
            m.Build();
            return m;
        }

        public void Follow(PlanetClimate climate) => _climate = climate;

        void Build()
        {
            _bell = Synth.Render("Bell", 2.4f, (t, n) => Synth.Mallet(t, n, 261.63f));
            for (int i = 0; i < 6; i++)
            {
                var s = gameObject.AddComponent<AudioSource>();
                s.playOnAwake = false;
                s.volume = 0.2f;
                _bells.Add(s);
            }

            var pad = Synth.Render("Pad", 8f, (t, n) =>
            {
                // Loopable: every partial is a whole number of cycles over 8 seconds.
                float slow = 0.6f + 0.4f * Synth.Sine(t, 0.25f);
                return (Synth.Sine(t, 65.25f) * 0.4f + Synth.Sine(t, 98f) * 0.3f * slow + Synth.Sine(t, 130.5f) * 0.18f * (1f - slow * 0.5f)) * 0.8f;
            });
            _pad = gameObject.AddComponent<AudioSource>();
            _pad.clip = pad;
            _pad.loop = true;
            _pad.volume = PadVolume * SoundSettings.Music;
            _pad.Play();
        }

        void Update()
        {
            _pad.volume = PadVolume * SoundSettings.Music;
            _timer -= Time.unscaledDeltaTime;
            if (_timer > 0f) return;

            Mood mood = _climate?.Current ?? Mood.Mild;
            float root;
            float gap;
            switch (mood)
            {
                case Mood.Frost: root = -3f; gap = 1.5f; break;
                case Mood.Scorch: root = 1f; gap = 0.7f; break;
                case Mood.Bloom: root = 5f; gap = 0.55f; break;
                default: root = 0f; gap = 1f; break;
            }
            _timer = gap * Random.Range(0.6f, 1.8f);

            _lastDegree = Mathf.Clamp(_lastDegree + Random.Range(-2, 3), 0, Scale.Length - 1);
            var v = _bells[_bellIndex = (_bellIndex + 1) % _bells.Count];
            v.clip = _bell;
            v.pitch = Mathf.Pow(2f, (root + Scale[_lastDegree]) / 12f);
            v.volume = Random.Range(0.08f, 0.2f) * SoundSettings.Music;
            v.Play();
            _pad.pitch = Mathf.MoveTowards(_pad.pitch, Mathf.Pow(2f, root / 12f), 0.05f);
        }
    }
}
