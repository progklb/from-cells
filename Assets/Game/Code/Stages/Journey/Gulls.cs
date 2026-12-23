using System;
using Core;
using Groundwork.Motion;
using UnityEngine;
using Groundwork.Geometry;
using Groundwork.Geometry.Unity;

namespace LongMemory
{
    /// <summary>
    /// The sky's answer to anything that leaves the water. While the player is on land, a gull's shadow
    /// finds it, closes in with a lag you can outrun, and the bird drops onto the spot.
    /// </summary>
    public sealed class Gulls : MonoBehaviour
    {
        enum Phase { Waiting, Stalking, Diving, Leaving }

        static JourneySettings Tuning => JourneySettings.Instance;

        Wanderer _player;
        TideLand _land;
        Transform _shadow, _bird;
        Paint _shadowPaint;
        Phase _phase;
        float _timer, _t, _reach, _size;
        Vector3 _spot, _away;

        /// <summary>A gull's shadow has found the player.</summary>
        public event Action Spotted;
        /// <summary>A gull has struck the ground at a point.</summary>
        public event Action<Vector3, float> Struck;

        public static Gulls Create(Transform parent, Wanderer player, TideLand land)
        {
            var go = new GameObject("Gulls");
            go.transform.SetParent(parent, false);
            var g = go.AddComponent<Gulls>();
            g._player = player;
            g._land = land;
            g.Build();
            return g;
        }

        void Build()
        {
            var (shadow, paint) = Sculpt.Make("Shadow", transform, TideMeshes.Blot(), Materials.Shade, new Color(0.02f, 0.03f, 0.05f, 0f));
            _shadow = shadow.transform;
            _shadowPaint = paint;

            _bird = new GameObject("Gull").transform;
            _bird.SetParent(transform, false);
            var batch = new MeshBatch();
            Color white = Color.Lerp(Palette.PaleStone, Color.white, 0.5f), tip = new Color(0.16f, 0.17f, 0.19f);
            batch.AddBox(Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(0.22f, 0.18f, 0.9f)), white);
            for (int s = -1; s <= 1; s += 2)
            {
                var wing = Quaternion.Euler(0f, 0f, s * -14f);
                batch.AddBox(Matrix4x4.TRS(new Vector3(s * 0.62f, 0.12f, 0.05f), wing, new Vector3(1.1f, 0.04f, 0.34f)), white);
                batch.AddBox(Matrix4x4.TRS(new Vector3(s * 1.25f, 0.28f, 0f), wing, new Vector3(0.3f, 0.04f, 0.26f)), tip);
            }
            batch.AddBox(Matrix4x4.TRS(new Vector3(0f, 0f, 0.5f), Quaternion.identity, new Vector3(0.08f, 0.06f, 0.2f)), Palette.Amber);
            Sculpt.Make("Shape", _bird, batch.Build().ToMesh("Gull"), Materials.Flat, Color.white, true);
            _bird.gameObject.SetActive(false);
            _timer = Tuning.GullInterval * 0.6f;
        }

        public void Tick(float dt)
        {
            bool exposed = _player.Alive && !_player.InWater && _player.Kit.CanWalk;
            if (!exposed && _phase == Phase.Stalking) Leave();

            switch (_phase)
            {
                case Phase.Waiting:
                    if (exposed) _timer -= dt;
                    if (_timer <= 0f) Stalk();
                    break;
                case Phase.Stalking:
                    _t += dt;
                    var target = _player.Position + _player.Velocity * 0.35f;
                    _spot = Vector3.Lerp(_spot, target, 1f - Mathf.Exp(-dt * 2.4f));
                    float n = _t / Tuning.GullWarning;
                    ShowShadow(Mathf.Lerp(2.6f, 1f, n), Mathf.Lerp(0.15f, 0.55f, n));
                    if (n >= 1f) Dive();
                    break;
                case Phase.Diving:
                    _t += dt / 0.22f;
                    _bird.position = _spot + Vector3.up * (1f - Ease.OutCubic(_t)) * _size * 14f;
                    ShowShadow(1f, 0.6f);
                    if (_t >= 1f)
                    {
                        Struck?.Invoke(_spot, _reach);
                        _phase = Phase.Leaving;
                        _t = 0f;
                        _away = new Vector3(UnityEngine.Random.Range(-1f, 1f), 0f, UnityEngine.Random.Range(-1f, 1f)).normalized;
                    }
                    break;
                case Phase.Leaving:
                    _t += dt / 1.1f;
                    _bird.position = _spot + (Vector3.up * 1.4f + _away) * Ease.OutCubic(_t) * _size * 16f;
                    _bird.rotation = Quaternion.LookRotation(_away + Vector3.up * 0.6f);
                    ShowShadow(1f + _t, 0.6f * (1f - _t));
                    if (_t >= 1f) Leave();
                    break;
            }
        }

        void Stalk()
        {
            _phase = Phase.Stalking;
            _t = 0f;
            _size = _player.Size;
            _reach = Tuning.GullReach * _size;
            var side = Quaternion.Euler(0f, UnityEngine.Random.Range(0f, 360f), 0f) * Vector3.forward;
            _spot = _player.Position + side * _size * 6f;
            _shadow.gameObject.SetActive(true);
            Spotted?.Invoke();
        }

        void Dive()
        {
            _phase = Phase.Diving;
            _t = 0f;
            _bird.gameObject.SetActive(true);
            _bird.localScale = Vector3.one * _size * 1.6f;
            _bird.rotation = Quaternion.Euler(70f, UnityEngine.Random.Range(0f, 360f), 0f);
        }

        void Leave()
        {
            _phase = Phase.Waiting;
            _timer = Tuning.GullInterval * UnityEngine.Random.Range(0.75f, 1.25f);
            _shadow.gameObject.SetActive(false);
            _bird.gameObject.SetActive(false);
        }

        void ShowShadow(float scale, float alpha)
        {
            _shadow.position = _land.Surface(_spot) + Vector3.up * _size * 0.05f;
            _shadow.localScale = new Vector3(_reach * scale, 1f, _reach * scale);
            _shadowPaint.Tint(new Color(0.02f, 0.03f, 0.05f, alpha));
        }
    }
}
