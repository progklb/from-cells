using System.Collections.Generic;
using UnityEngine;
using Core;
using Groundwork.Sound.Unity;

namespace LongMemory
{
    public enum Sound { Pop, Chomp, Slurp, Hurt, Thud, Dash, Pulse, Levelup, Death, Hatch, Place, Remove, UiClick, Step, Whoosh, Note, Fail, Sparkle, Shift, Horn }

    /// <summary>
    /// Renders the sound bank's recipes on startup and plays them through a small voice pool. In play mode,
    /// editing a recipe in the <see cref="SoundBank"/> renders it again and plays it.
    /// </summary>
    public sealed class Sfx : MonoBehaviour
    {
        const int Voices = 16;

        readonly Dictionary<Sound, AudioClip> _clips = new Dictionary<Sound, AudioClip>();
        readonly Dictionary<Sound, string> _rendered = new Dictionary<Sound, string>();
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
            if (Instance == null || !Instance._clips.TryGetValue(sound, out var clip)) return;
            var v = Instance._voices[Instance._next = (Instance._next + 1) % Voices];
            v.clip = clip;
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
            RenderChanged();
            SoundBank.Edited += OnBankEdited;
        }

        void OnDestroy() => SoundBank.Edited -= OnBankEdited;

        /// <summary>Renders every recipe that is new or has changed since it was last rendered. Returns what changed.</summary>
        List<Sound> RenderChanged()
        {
            var changed = new List<Sound>();
            foreach (var effect in SoundBank.Instance.Effects)
            {
                if (effect.Recipe == null) continue;
                string recipe = JsonUtility.ToJson(effect.Recipe);
                if (_rendered.TryGetValue(effect.Sound, out var was) && was == recipe) continue;
                _clips[effect.Sound] = effect.Recipe.ToClip(effect.Sound.ToString());
                _rendered[effect.Sound] = recipe;
                changed.Add(effect.Sound);
            }
            return changed;
        }

        // Tuning by ear: whatever was just edited is heard straight away.
        void OnBankEdited()
        {
            foreach (var sound in RenderChanged()) Play(sound, 1f, 1f, 0f);
        }
    }

    /// <summary>
    /// Generative ambience: a pad drone plus sparse bell notes on a scale. The mood of the planet picks
    /// the key and the tempo. Instruments, scale and moods come from the <see cref="SoundBank"/>.
    /// </summary>
    public sealed class MusicBox : MonoBehaviour
    {
        readonly List<AudioSource> _bells = new List<AudioSource>();
        AudioClip _bell;
        AudioSource _pad;
        PlanetClimate _climate;
        string _bellRecipe, _padRecipe;
        float _timer;
        int _bellIndex;
        int _lastDegree = 3;

        static SoundBank Bank => SoundBank.Instance;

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
            for (int i = 0; i < 6; i++)
            {
                var s = gameObject.AddComponent<AudioSource>();
                s.playOnAwake = false;
                _bells.Add(s);
            }
            _pad = gameObject.AddComponent<AudioSource>();
            _pad.loop = true;
            RenderInstruments();
            SoundBank.Edited += RenderInstruments;
        }

        void OnDestroy() => SoundBank.Edited -= RenderInstruments;

        void RenderInstruments()
        {
            string bell = JsonUtility.ToJson(Bank.Bell), pad = JsonUtility.ToJson(Bank.Pad);
            if (bell != _bellRecipe)
            {
                _bell = Bank.Bell.ToClip("Bell");
                _bellRecipe = bell;
            }
            if (pad != _padRecipe)
            {
                _pad.clip = Bank.Pad.ToClip("Pad");
                _padRecipe = pad;
                _pad.Play();
            }
        }

        void Update()
        {
            var bank = Bank;
            _pad.volume = bank.PadVolume * SoundSettings.Music;
            _timer -= Time.unscaledDeltaTime;
            if (_timer > 0f || bank.Scale.Length == 0) return;

            var mood = bank.For(_climate?.Current ?? Mood.Mild);
            _timer = mood.Gap * Random.Range(0.6f, 1.8f);

            _lastDegree = Mathf.Clamp(_lastDegree + Random.Range(-2, 3), 0, bank.Scale.Length - 1);
            var v = _bells[_bellIndex = (_bellIndex + 1) % _bells.Count];
            v.clip = _bell;
            v.pitch = Mathf.Pow(2f, (mood.Root + bank.Scale[_lastDegree]) / 12f);
            v.volume = Random.Range(bank.BellVolumeMin, bank.BellVolumeMax) * SoundSettings.Music;
            v.Play();
            _pad.pitch = Mathf.MoveTowards(_pad.pitch, Mathf.Pow(2f, mood.Root / 12f), 0.05f);
        }
    }
}
