using System.Collections.Generic;
using UnityEngine;
using Core;

namespace LongMemory
{
    /// <summary>
    /// A school of finlets: small, quick, fish-like life from the deeper pool. They keep together,
    /// scatter from anything large, and are worth chasing. A cell with jaws (or one ramming with
    /// spines) that catches one leaves meat behind.
    /// </summary>
    public sealed class Shoal : PoolFeature
    {
        sealed class Finlet
        {
            public Transform T;
            public Paint P;
            public Vector2 Pos, Vel;
        }

        readonly List<Finlet> _fish = new List<Finlet>();
        Vector2 _goal;
        float _retarget, _size;

        protected override void Build()
        {
            int n = Rng.Next(6, 12);
            _size = 1.3f * Scale;
            Color body = Planet(World, new Color(0.62f, 0.7f, 0.78f), 0.2f);
            for (int i = 0; i < n; i++)
            {
                var (go, p) = Piece("Finlet", Silhouettes.Fish(), Color.Lerp(body, Palette.PaleStone, Range(0f, 0.3f)), Vector2.zero, -2.6f, Vector3.one * _size * Range(0.85f, 1.15f));
                p.Wave(0.12f);
                var f = new Finlet { T = go.transform, P = p, Pos = Center + Ring() * Range(0f, 3f) * Scale };
                go.transform.SetParent(World.Root, true);
                _fish.Add(f);
            }
            _goal = Center;
        }

        public override void Tick(float dt)
        {
            if (_fish.Count == 0)
            {
                Retire();
                return;
            }
            float s = Scale;
            Vector2 center = Vector2.zero, heading = Vector2.zero;
            foreach (var f in _fish) { center += f.Pos; heading += f.Vel; }
            center /= _fish.Count;
            heading /= _fish.Count;
            transform.position = new Vector3(center.x, center.y, 2f);

            _retarget -= dt;
            if (_retarget <= 0f)
            {
                _retarget = Random.Range(3f, 6f);
                _goal = center + Random.insideUnitCircle * 14f * s;
            }

            var threat = World.NearestOrganism(center, 9f * s);
            var player = World.Player;
            for (int i = _fish.Count - 1; i >= 0; i--)
            {
                var f = _fish[i];
                Vector2 steer = (_goal - f.Pos).normalized * 0.6f + (center - f.Pos) * 0.12f / s + heading * 0.08f / s;
                foreach (var o in _fish)
                {
                    if (o == f) continue;
                    Vector2 d = f.Pos - o.Pos;
                    float m = d.magnitude;
                    if (m < _size * 1.1f && m > 0.001f) steer += d / m * (1f - m / (_size * 1.1f)) * 2.5f;
                }
                float top = 5f * s;
                if (threat != null)
                {
                    Vector2 away = f.Pos - threat.Position;
                    float m = away.magnitude;
                    float panic = threat.Radius + 7f * s;
                    if (m < panic)
                    {
                        steer += away / Mathf.Max(0.01f, m) * (1f - m / panic) * 6f;
                        top = 8.5f * s;
                    }
                }
                f.Vel = Vector2.ClampMagnitude(f.Vel + steer * 6f * s * dt, top);
                f.Pos += (f.Vel + World.FlowAt(f.Pos)) * dt;
                if (World.IsBlocked(f.Pos, _size * 0.3f)) f.Vel = -f.Vel * 0.5f;

                f.T.position = new Vector3(f.Pos.x, f.Pos.y, -0.4f);
                if (f.Vel.sqrMagnitude > 0.01f) f.T.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(-f.Vel.y, -f.Vel.x) * Mathf.Rad2Deg);
                f.P.Wave(Mathf.Lerp(0.06f, 0.18f, f.Vel.magnitude / (8.5f * s)));

                if (player != null && Caught(player, f)) Catch(i, player);
            }
        }

        bool Caught(Organism player, Finlet f)
        {
            if ((f.Pos - player.Position).sqrMagnitude > player.Radius * player.Radius * 1.4f) return false;
            return player.Traits.EatsMeat || (player.Ramming && player.Traits.Thorns > 0f);
        }

        void Catch(int index, Organism by)
        {
            var f = _fish[index];
            _fish.RemoveAt(index);
            World.Bursts.Emit(f.Pos, 10, Palette.MeatFood, 4f * Scale, 0.2f * Scale, 0.5f);
            World.SpawnFood(FoodKind.Meat, f.Pos, Scale);
            Sfx.Play(Sound.Chomp, 0.6f, 1.3f);
            by.Body.Snap();
            Object.Destroy(f.T.gameObject);
        }

        void OnDestroy()
        {
            foreach (var f in _fish) if (f.T != null) Object.Destroy(f.T.gameObject);
        }
    }
}
