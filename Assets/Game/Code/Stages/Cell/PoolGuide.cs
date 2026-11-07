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
        public Color? Accent;
        /// <summary>HUD parts introduced when the lesson appears.</summary>
        public HudPart Reveal;
        /// <summary>When this lesson may appear. Null means as soon as it's next.</summary>
        public Func<bool> Ready;
        /// <summary>When the player has done it. Null means it completes after MinTime.</summary>
        public Func<bool> Learned;
        public float MinTime = 4f, MaxTime = 30f;
        public Action Shown;
    }

    /// <summary>
    /// Introduces the pool one idea at a time, in the order the player meets them. Lessons wait until
    /// they are relevant (the vent lesson waits for a vent), and the HUD fills in as each idea arrives.
    /// </summary>
    public sealed class PoolGuide
    {
        readonly FieldNote _note;
        readonly Hud _hud;
        readonly List<Lesson> _pending = new List<Lesson>();
        readonly List<Lesson> _urgent = new List<Lesson>();
        Lesson _current;
        float _time;
        int _number;

        public PoolGuide(FieldNote note, Hud hud)
        {
            _note = note;
            _hud = hud;
        }

        public bool Busy => _current != null;
        public int Taught => _number;

        /// <summary>Queues a lesson for when it becomes relevant.</summary>
        public void Add(Lesson lesson) => _pending.Add(lesson);

        /// <summary>Queues a notice that should be shown next, ahead of ordinary lessons (e.g. a discovery).</summary>
        public void Announce(Lesson lesson) => _urgent.Add(lesson);

        public void Tick(float dt)
        {
            if (_current != null)
            {
                _time += dt;
                bool learned = _current.Learned == null || _current.Learned();
                if (_time >= _current.MinTime && learned) _note.Complete();
                else if (_time >= _current.MaxTime) _note.Hide();
                // Urgent notices cut a lingering lesson short.
                else if (_urgent.Count > 0 && _time >= 2.5f) _note.Hide();
                if (_note.Hidden && _time > 0.5f) _current = null;
                return;
            }
            var next = Take(_urgent) ?? Take(_pending);
            if (next == null) return;
            _current = next;
            _time = 0f;
            if (next.Reveal != HudPart.None) _hud.Reveal(next.Reveal);
            string header = next.Header == "Field note" ? $"Field note {++_number:00}" : next.Header;
            _note.Show(header, next.Title, next.Body, next.Accent);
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
