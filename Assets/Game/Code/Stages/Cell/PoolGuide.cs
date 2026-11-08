using System;
using System.Collections.Generic;
using UnityEngine;

namespace LongMemory
{
    /// <summary>One thing the pool teaches.</summary>
    public sealed class Lesson
    {
        public string Header = "Field note";
        public string Title, Body;
        /// <summary>Recomputed every frame while shown. Overrides Body.</summary>
        public Func<string> LiveBody;
        public Color? Accent;
        /// <summary>HUD parts introduced when the lesson appears.</summary>
        public HudPart Reveal;
        /// <summary>When this lesson may appear. Null means as soon as it's next.</summary>
        public Func<bool> Ready;
        /// <summary>When the player has done it. Null means it completes once read.</summary>
        public Func<bool> Learned;
        /// <summary>Real seconds the note stays up at least, counted from when it appears.</summary>
        public float MinTime = 4f;
        /// <summary>Real seconds a note that hasn't been learned stays up after it has been read.</summary>
        public float MaxTime = 30f;
        /// <summary>A task the player must do: stays up until learned, and nothing cuts it short.</summary>
        public bool Persistent;
        public Action Shown;
        /// <summary>Raised when the lesson is learned (not when it merely times out).</summary>
        public Action Completed;

        public string CurrentBody => LiveBody != null ? LiveBody() : Body;
    }

    /// <summary>
    /// Introduces the pool one idea at a time, in the order the player meets them. Lessons wait until
    /// they are relevant (the vent lesson waits for a vent), and the HUD fills in as each idea arrives.
    ///
    /// A new note holds the pool in slow motion (see <see cref="Reading"/>) for as long as the player
    /// likes. After a short lock-out, holding any key or button for a second (a wheel charges) means
    /// "read", and play resumes. The lock-out and the hold stop a stray click from dismissing a note unseen.
    /// </summary>
    public sealed class PoolGuide
    {
        /// <summary>Real seconds of quiet between one note leaving and the next arriving.</summary>
        const float Gap = 4f, UrgentGap = 1.5f;
        /// <summary>Real seconds after a note appears during which input doesn't count as having read it.</summary>
        public const float LockOut = 1.5f;
        /// <summary>Real seconds a key must be held to confirm a note has been read.</summary>
        public const float HoldTime = 1f;

        readonly FieldNote _note;
        readonly Hud _hud;
        readonly List<Lesson> _pending = new List<Lesson>();
        readonly List<Lesson> _urgent = new List<Lesson>();
        Lesson _current;
        float _time, _sinceRead, _quiet = 1f;
        int _number;
        float _hold;
        bool _read, _completed, _armed;

        public PoolGuide(FieldNote note, Hud hud)
        {
            _note = note;
            _hud = hud;
        }

        public bool Busy => _current != null;
        public int Taught => _number;
        /// <summary>A note is up and the player hasn't yet said they've read it.</summary>
        public bool Reading => _current != null && !_read;

        /// <summary>Queues a lesson for when it becomes relevant.</summary>
        public void Add(Lesson lesson) => _pending.Add(lesson);

        /// <summary>Queues a notice that should be shown next, ahead of ordinary lessons (e.g. a discovery).</summary>
        public void Announce(Lesson lesson) => _urgent.Add(lesson);

        /// <summary>Drops every note, shown or waiting. For skipping the tutorial.</summary>
        public void Clear()
        {
            _pending.Clear();
            _urgent.Clear();
            if (_current != null) _note.Hide();
            _current = null;
            _quiet = Gap;
        }

        /// <summary>
        /// Advances the guide. Pass real (unscaled) time and the player's keys and buttons: after the
        /// lock-out, holding one for <see cref="HoldTime"/> means they've read the note.
        /// </summary>
        public void Tick(float dt, NoteInput input)
        {
            if (_current != null)
            {
                TickCurrent(dt, input);
                return;
            }
            _quiet -= dt;
            bool urgent = _urgent.Count > 0;
            if (_quiet > (urgent ? Gap - UrgentGap : 0f)) return;
            var next = Take(_urgent) ?? Take(_pending);
            if (next != null) Begin(next);
        }

        void TickCurrent(float dt, NoteInput input)
        {
            _time += dt;
            if (_current.LiveBody != null) _note.SetBody(_current.LiveBody());
            if (!_read)
            {
                if (_time < LockOut) return;
                _note.Prompt(true);
                if (!TickHold(dt, input)) return;
                _read = true;
                _note.Prompt(false);
            }
            _sinceRead += dt;

            bool learned = _current.Learned == null || _current.Learned();
            if (!_completed && _time >= _current.MinTime && learned)
            {
                _completed = true;
                _note.Complete();
                _current.Completed?.Invoke();
            }
            else if (!_completed && !_current.Persistent)
            {
                if (_sinceRead >= _current.MaxTime) _note.Hide();
                // A waiting notice may cut a lingering lesson short.
                else if (_urgent.Count > 0 && _time >= _current.MinTime) _note.Hide();
            }
            if (_note.Hidden && _sinceRead > 0.5f)
            {
                _current = null;
                _quiet = Gap;
            }
        }

        /// <summary>
        /// Charges the wheel while a key or button is held, and drains it when let go. Only a press made
        /// after the lock-out starts a hold, so a key already down when the note arrived (steering, say)
        /// doesn't dismiss it. Returns true once the hold has lasted <see cref="HoldTime"/>.
        /// </summary>
        bool TickHold(float dt, NoteInput input)
        {
            if (input.Pressed) _armed = true;
            if (!input.Held) _armed = false;
            _hold = _armed ? _hold + dt : Mathf.Max(0f, _hold - dt * 3f);
            _note.SetHold(_hold / HoldTime);
            return _hold >= HoldTime;
        }

        void Begin(Lesson next)
        {
            _current = next;
            _hold = 0f;
            _armed = false;
            _time = _sinceRead = 0f;
            _read = _completed = false;
            if (next.Reveal != HudPart.None) _hud.Reveal(next.Reveal);
            string header = next.Header == "Field note" ? $"Field note {++_number:00}" : next.Header;
            _note.Show(header, next.Title, next.CurrentBody, next.Accent);
            next.Shown?.Invoke();
        }

        static Lesson Take(List<Lesson> list)
        {
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i].Ready != null && !list[i].Ready()) continue;
                var l = list[i];
                list.RemoveAt(i);
                return l;
            }
            return null;
        }
    }
}

namespace LongMemory
{
    /// <summary>The player's keys and mouse buttons this frame, as the field notes need them.</summary>
    public readonly struct NoteInput
    {
        /// <summary>A key or button went down this frame (even while another was already held).</summary>
        public readonly bool Pressed;
        /// <summary>Any key or button is down.</summary>
        public readonly bool Held;

        public NoteInput(bool pressed, bool held)
        {
            Pressed = pressed;
            Held = held;
        }

        public static NoteInput None => new NoteInput(false, false);

        public static NoteInput Read()
        {
            var kb = UnityEngine.InputSystem.Keyboard.current;
            var mouse = UnityEngine.InputSystem.Mouse.current;
            bool pressed = false, held = false;
            if (kb != null)
            {
                held = kb.anyKey.isPressed;
                // anyKey only reports the first key down; a new key while steering counts as a press too.
                if (held) foreach (var k in kb.allKeys) if (k != null && k.wasPressedThisFrame) { pressed = true; break; }
            }
            if (mouse != null)
            {
                held |= mouse.leftButton.isPressed || mouse.rightButton.isPressed;
                pressed |= mouse.leftButton.wasPressedThisFrame || mouse.rightButton.wasPressedThisFrame;
            }
            return new NoteInput(pressed, held);
        }
    }
}
