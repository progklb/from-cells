using System;
using System.Collections.Generic;
using UnityEngine;
using Core;

namespace LongMemory
{
    /// <summary>
    /// Makes every change in how a species sees you visible in the pool. When a friend call (or a kill)
    /// shifts a lineage, every member of it on screen is ringed, the nearest one shows the change ("+7%"),
    /// and the <see cref="StandingMeter"/> says where that leaves you. Changes in one frame (a call that
    /// reaches three cells of one species) are added together and shown once.
    /// </summary>
    public sealed class StandingFeedback : IDisposable
    {
        readonly SpeciesRegistry _species;
        readonly PoolWorld _world;
        readonly Transform _parent;
        readonly Hud _hud;
        readonly StandingMeter _meter;
        readonly Func<Vector2, bool> _onScreen;
        /// <summary>Species changed this frame, with their kinship before the first change.</summary>
        readonly Dictionary<Species, float> _pending = new Dictionary<Species, float>();

        public StandingFeedback(SpeciesRegistry species, PoolWorld world, Transform parent, Hud hud, StandingMeter meter, Func<Vector2, bool> onScreen)
        {
            _species = species;
            _world = world;
            _parent = parent;
            _hud = hud;
            _meter = meter;
            _onScreen = onScreen;
            _species.Shifted += OnShifted;
        }

        public void Dispose() => _species.Shifted -= OnShifted;

        void OnShifted(Species s, float before)
        {
            if (!_pending.ContainsKey(s)) _pending[s] = before;
        }

        /// <summary>Shows this frame's changes. Call once a frame, after anything that can change kinship.</summary>
        public void Flush(Vector2 player)
        {
            if (_pending.Count == 0) return;
            Species biggest = null;
            float most = 0f;
            foreach (var kv in _pending)
            {
                var s = kv.Key;
                float share = Species.BandShare(kv.Value, s.Kinship);
                if (Mathf.Approximately(share, 0f)) continue;
                Mark(s, share, player);
                if (Mathf.Abs(share) > most)
                {
                    most = Mathf.Abs(share);
                    biggest = s;
                }
            }
            if (biggest != null) _meter.Show(biggest, _pending[biggest]);
            _pending.Clear();
        }

        /// <summary>Rings every member of the lineage in view, and floats the change over the nearest.</summary>
        void Mark(Species s, float share, Vector2 player)
        {
            Color color = share > 0f ? Palette.Mint : Palette.Rose;
            Organism nearest = null;
            float best = float.MaxValue;
            foreach (var o in _world.Organisms)
            {
                if (o == null || o.IsPlayer || o.Species != s || !_onScreen(o.Position)) continue;
                ExpandingRing.Spawn(_parent, o.Position, o.Radius * 2.2f, color);
                o.Body.Jelly.Punch(0.35f);
                float d = Vector2.Distance(o.Position, player);
                if (d < best)
                {
                    best = d;
                    nearest = o;
                }
            }
            int percent = Mathf.Max(1, Mathf.RoundToInt(Mathf.Abs(share) * 100f));
            string text = $"{(share > 0f ? "+" : "−")}{percent}% {s.Name}";
            Vector2 at = nearest != null ? nearest.Position + Vector2.up * nearest.Radius * 1.6f : player + Vector2.up * 2f * _world.Scale;
            _hud.Float(at, text, color, 22, 1.8f);
        }
    }
}
