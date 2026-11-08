using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Core;

namespace LongMemory
{
    /// <summary>
    /// The way you make peace: a species sounds its call, and you answer it note for note. Each species
    /// has its own call, derived from its seed, and the more they resent you the longer it gets.
    /// </summary>
    public sealed class SignalExchange : MonoBehaviour
    {
        static float NoteGap => ShoreSettings.Instance.NoteGap;
        static float AnswerTime => ShoreSettings.Instance.AnswerTime;
        static readonly float[] Pitches = { 0.75f, 1f, 1.335f };
        static readonly string[] Keys = { "1", "2", "3" };

        enum Phase { Calling, Answering }

        Species _species;
        int[] _call;
        int _index, _answered;
        float _timer;
        Phase _phase;
        Image[] _pips;
        Text _status;
        Creature _partner;
        Action<bool> _done;

        public static SignalExchange Begin(RectTransform ui, Species species, Creature partner, float charm, Action<bool> done)
        {
            var panel = Ui.Panel(ui);
            panel.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0f, -240f), new Vector2(520f, 170f));
            var s = panel.gameObject.AddComponent<SignalExchange>();
            s._species = species;
            s._partner = partner;
            s._done = done;
            s.Build(panel.transform, charm);
            return s;
        }

        /// <summary>The call length follows the relationship; charm can shorten it.</summary>
        public static int CallLength(Attitude attitude, float charm)
        {
            int n;
            switch (attitude)
            {
                case Attitude.Vendetta: n = 7; break;
                case Attitude.Grudge: n = 6; break;
                case Attitude.Wary: n = 4; break;
                default: n = 3; break;
            }
            return Mathf.Max(3, n - Mathf.FloorToInt(charm * 2f));
        }

        void Build(Transform panel, float charm)
        {
            int length = CallLength(_species.Attitude, charm);
            var rng = new System.Random(_species.Seed);
            _call = new int[length];
            for (int i = 0; i < length; i++) _call[i] = rng.Next(Pitches.Length);

            var c = new Column(panel, 488f);
            c.Section($"Signal exchange  ·  {_species.Name}");
            _status = c.Body("Listen.", 1, 20);
            _pips = new Image[length];
            float start = -(length - 1) * 44f * 0.5f;
            for (int i = 0; i < length; i++)
            {
                _pips[i] = Ui.Image(panel, Palette.Hairline, Ui.Rounded, "Pip");
                _pips[i].rectTransform.Place(new Vector2(0.5f, 0f), new Vector2(start + i * 44f, 20f), new Vector2(36f, 36f));
                _pips[i].rectTransform.pivot = new Vector2(0.5f, 0f);
            }
            _timer = 0.5f;
        }

        void Update()
        {
            if (_partner == null || _partner.Vigor <= 0f)
            {
                Close(false);
                return;
            }
            _partner.Calm = 1f;
            if (_phase == Phase.Calling) TickCall();
            else TickAnswer();
        }

        void TickCall()
        {
            _timer -= Time.deltaTime;
            if (_timer > 0f) return;
            if (_index >= _call.Length)
            {
                _phase = Phase.Answering;
                _timer = AnswerTime;
                foreach (var p in _pips) p.color = Palette.Hairline;
                _status.text = "Answer:  1 low   2 mid   3 high";
                return;
            }
            Sound(_call[_index]);
            _pips[_index].color = Palette.Amber;
            _partner.Rig.Punch(1f);
            _index++;
            _timer = NoteGap;
        }

        void TickAnswer()
        {
            _timer -= Time.deltaTime;
            if (_timer <= 0f)
            {
                Fail();
                return;
            }
            var kb = Keyboard.current;
            if (kb == null) return;
            if (kb.digit1Key.wasPressedThisFrame) Answer(0);
            if (kb.digit2Key.wasPressedThisFrame) Answer(1);
            if (kb.digit3Key.wasPressedThisFrame) Answer(2);
        }

        /// <summary>Plays one answering note. Public so that automated tests can drive it.</summary>
        public void Answer(int note)
        {
            if (_phase != Phase.Answering) return;
            Sound(note);
            if (note != _call[_answered])
            {
                Fail();
                return;
            }
            _pips[_answered].color = Palette.Mint;
            _answered++;
            _timer = AnswerTime;
            if (_answered >= _call.Length) Close(true);
        }

        /// <summary>The expected note at this point of the answer, for tests.</summary>
        public int ExpectedNote => _answered < _call.Length ? _call[_answered] : -1;
        public bool IsAnswering => _phase == Phase.Answering;

        void Fail()
        {
            _pips[Mathf.Min(_answered, _pips.Length - 1)].color = Palette.Rose;
            Sfx.Play(LongMemory.Sound.Fail, 0.6f);
            Close(false);
        }

        static void Sound(int note) => Sfx.Play(LongMemory.Sound.Note, 0.8f, Pitches[note], 0f);

        void Close(bool success)
        {
            _done?.Invoke(success);
            Destroy(gameObject);
        }
    }
}
