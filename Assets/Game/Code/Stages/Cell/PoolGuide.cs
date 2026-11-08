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
        /// <summary>Recomputed every frame while shown, e.g. a checklist. Overrides Body.</summary>
        public Func<string> LiveBody;
        public Color? Accent;
        /// <summary>HUD parts introduced when the lesson appears.</summary>
        public HudPart Reveal;
        /// <summary>When this lesson may appear. Null means as soon as it's next.</summary>
        public Func<bool> Ready;
        /// <summary>When the player has done it. Null means it completes after MinTime.</summary>
        public Func<bool> Learned;
        /// <summary>Seconds of real time the note stays at least, and at most.</summary>
        public float MinTime = 4f, MaxTime = 30f;
        /// <summary>A task the player must do: stays up until learned, and nothing cuts it short.</summary>
        public bool Persistent;
        public Action Shown;
        /// <summary>Raised when the lesson is learned (not when it merely times out).</summary>
        public Action Completed;

        public string CurrentBody => LiveBody != null ? LiveBody() : Body;

        /// <summary>Real seconds a reader needs for this note: the pool slows down for that long.</summary>
        public float ReadTime
        {
            get
            {
                int words = CountWords(Title) + CountWords(CurrentBody);
                return Mathf.Clamp(1.6f + words * 0.22f, 3f, 8f);
            }
        }

        static int CountWords(string s)
        {
            if (string.IsNullOrEmpty(s)) return 0;
            int n = 0;
            bool inWord = false, inTag = false;
            foreach (char c in s)
            {
                if (c == '<') inTag = true;
                else if (c == '>') { inTag = false; continue; }
                if (inTag) continue;
                bool letter = !char.IsWhiteSpace(c);
                if (letter && !inWord) n++;
                inWord = letter;
            }
            return n;
        }
    }

    /// <summary>
    /// Introduces the pool one idea at a time, in the order the player meets them. Lessons wait until
    /// they are relevant (the vent lesson waits for a vent), and the HUD fills in as each idea arrives.
    /// Notes are paced in real time with a breather between them, and while a new note is being read
    /// the stage slows the pool (see <see cref="Reading"/>).
    /// </summary>
    public sealed class PoolGuide
    {
        /// <summary>Real seconds of quiet between one note leaving and the next arriving.</summary>
        const float Gap = 4f, UrgentGap = 1.5f;

        readonly FieldNote _note;
        readonly Hud _hud;
        readonly List<Lesson> _pending = new List<Lesson>();
        readonly List<Lesson> _urgent = new List<Lesson>();
        Lesson _current;
        float _time, _readTime, _quiet = 1f;
        int _number;
        bool _completed;

        public PoolGuide(FieldNote note, Hud hud)
        {
            _note = note;
            _hud = hud;
        }

        public bool Busy => _current != null;
        public int Taught => _number;
        /// <summary>A note has just arrived and is still being read.</summary>
        public bool Reading => _current != null && !_completed && _time < _readTime;

        /// <summary>Queues a lesson for when it becomes relevant.</summary>
        public void Add(Lesson lesson) => _pending.Add(lesson);

        /// <summary>Queues a notice that should be shown next, ahead of ordinary lessons (e.g. a discovery).</summary>
        public void Announce(Lesson lesson) => _urgent.Add(lesson);

        /// <summary>Advances the guide. Pass real (unscaled) time: the guide paces reading, not play.</summary>
        public void Tick(float dt)
        {
            if (_current != null)
            {
                TickCurrent(dt);
                return;
            }
            _quiet -= dt;
            bool urgent = _urgent.Count > 0;
            if (_quiet > (urgent ? Gap - UrgentGap : 0f)) return;
            var next = Take(_urgent) ?? Take(_pending);
            if (next != null) Begin(next);
        }

        void TickCurrent(float dt)
        {
            _time += dt;
            if (_current.LiveBody != null) _note.SetBody(_current.LiveBody());
            bool learned = _current.Learned == null || _current.Learned();
            // Never tick a note off before it has been read.
            if (!_completed && _time >= Mathf.Max(_current.MinTime, _readTime) && learned)
            {
                _completed = true;
                _note.Complete();
                _current.Completed?.Invoke();
            }
            else if (!_completed && !_current.Persistent)
            {
                if (_time >= _current.MaxTime) _note.Hide();
                // A waiting notice may cut a lingering lesson short, but only once it has been read.
                else if (_urgent.Count > 0 && _time >= Mathf.Max(_readTime, _current.MinTime)) _note.Hide();
            }
            if (_note.Hidden && _time > 0.5f)
            {
                _current = null;
                _quiet = Gap;
            }
        }

        void Begin(Lesson next)
        {
            _current = next;
            _time = 0f;
            _completed = false;
            _readTime = next.ReadTime;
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
