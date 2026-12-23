using System.Collections.Generic;
using Groundwork.Motion;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Core;

namespace LongMemory
{
    /// <summary>
    /// The opening. A lifeless planet turns beside its sun. Something on a long orbit crosses the sun's
    /// face, falls towards the planet and strikes it; debris rains down, and the camera follows it in.
    /// The pool stage picks up from the debris landing in the water. Space skips.
    /// </summary>
    public sealed class GenesisStage : Stage
    {
        const float PlanetRadius = 10f;
        const float ImpactAt = 7f, ShowerEnd = 11.2f, End = 13.6f;
        const int StarCount = 320, ShowerCount = 46;

        static readonly Vector3 SunPos = new Vector3(-310f, 70f, 40f);
        static readonly Vector3 CamWide = new Vector3(30f, 0f, -40f);
        static readonly Vector3 CamPlanet = new Vector3(14f, 6f, -48f);

        sealed class Meteor
        {
            public Transform T;
            public Vector3 From, To;
            public float Start, Duration;
            public bool Hit;
        }

        readonly List<Transform> _billboards = new List<Transform>();
        readonly List<Meteor> _meteors = new List<Meteor>();
        GlobeImpostor _globe;
        Transform _asteroid, _flash;
        Paint _flashPaint;
        Bursts _bursts;
        Letterbox _bars;
        Image _whiteout;
        Text _skip;
        Vector3 _impactNormal, _impactPoint, _asteroidFrom;
        float _time;
        int _caption = -1;
        bool _impacted, _done;

        protected override void OnBegin()
        {
            Ctx.Rig.Perspective(36f);
            Ctx.Hud.ShowVitals(false);
            _bursts = Bursts.Create(transform, Materials.Shard);
            _impactNormal = new Vector3(-0.62f, 0.38f, -0.68f).normalized;
            _impactPoint = _impactNormal * PlanetRadius;
            _asteroidFrom = CamWide + (SunPos - CamWide) * 0.42f;

            BuildStars();
            BuildSun();
            _globe = GlobeImpostor.Create(transform, Session.Planet, PlanetRadius);
            _globe.Facing = Ctx.Rig.Camera;
            _globe.SunDirection = SunPos.normalized;
            _asteroid = Billboard("Asteroid", Mesh2D.Gem(7), new Color(0.24f, 0.21f, 0.2f), Vector3.one * 0.9f).t;
            var (flash, fp) = Billboard("Flash", Mesh2D.Glow(), new Color(1f, 0.8f, 0.55f, 0f), Vector3.one);
            _flash = flash;
            _flashPaint = fp;
            BuildShower();

            _bars = Letterbox.Create(Ctx.UiRoot);
            _bars.transform.SetAsFirstSibling();
            _bars.Open();
            _whiteout = Ui.Image(Ctx.UiRoot, new Color(1f, 1f, 1f, 0f), null, "Whiteout");
            _whiteout.rectTransform.Stretch();
            _whiteout.transform.SetAsFirstSibling();
            _skip = Ui.Label(Ctx.UiRoot, "Space to skip", 16, Palette.Dim, TextAnchor.LowerRight);
            _skip.rectTransform.Place(new Vector2(1f, 0f), new Vector2(-24f, 18f), new Vector2(300f, 24f));
        }

        void OnDestroy()
        {
            if (_bars != null) Destroy(_bars.gameObject);
            if (_whiteout != null) Destroy(_whiteout.gameObject);
            if (_skip != null) Destroy(_skip.gameObject);
        }

        // ---- Construction -----------------------------------------------------------------

        (Transform t, Paint p) Billboard(string name, Mesh mesh, Color tint, Vector3 scale)
        {
            var (go, paint) = Sculpt.Make(name, transform, mesh, Materials.Cell, tint);
            paint.Wobble(0f);
            go.transform.localScale = scale;
            _billboards.Add(go.transform);
            return (go.transform, paint);
        }

        void BuildStars()
        {
            var rng = new System.Random(Session.Planet.Name.GetHashCode());
            for (int i = 0; i < StarCount; i++)
            {
                Vector3 dir = new Vector3((float)rng.NextDouble() * 2f - 1f, (float)rng.NextDouble() * 2f - 1f, (float)rng.NextDouble() * 2f - 1f).normalized;
                float bright = Mathf.Pow((float)rng.NextDouble(), 3f);
                var (t, p) = Billboard("Star", Mesh2D.Gem(4), new Color(0.75f, 0.82f, 1f, 0.35f + bright * 0.65f), Vector3.one * (0.6f + bright * 1.6f));
                t.position = dir * 420f;
                if (bright > 0.6f) p.Glow(new Color(0.6f, 0.7f, 1f) * bright);
            }
        }

        void BuildSun()
        {
            var (corona, cp) = Billboard("Corona", Mesh2D.Glow(), new Color(1f, 0.82f, 0.6f, 0.32f), Vector3.one * 60f);
            corona.position = SunPos * 1.01f;
            var (disc, dp) = Billboard("Sun", Mesh2D.Gem(20), new Color(1f, 0.95f, 0.85f), Vector3.one * 12f);
            disc.position = SunPos;
            dp.Glow(new Color(3f, 2.4f, 1.6f));
        }

        void BuildShower()
        {
            var rng = new System.Random(7);
            for (int i = 0; i < ShowerCount; i++)
            {
                // Each meteor falls from above the impact region to a point on the surface near it.
                Vector3 jitter = new Vector3((float)rng.NextDouble() - 0.5f, (float)rng.NextDouble() - 0.5f, (float)rng.NextDouble() - 0.5f) * 0.5f;
                Vector3 n = (_impactNormal + jitter).normalized;
                Vector3 to = n * PlanetRadius;
                Vector3 from = to + (n * 0.6f + Vector3.up * 0.5f + jitter).normalized * Mathf.Lerp(12f, 22f, (float)rng.NextDouble());
                var (t, p) = Billboard("Meteor", Mesh2D.Gem(5), new Color(1f, 0.7f, 0.4f), Vector3.one * 0.14f);
                p.Glow(new Color(1.4f, 0.6f, 0.2f));
                t.gameObject.SetActive(false);
                _meteors.Add(new Meteor
                {
                    T = t, From = from, To = to,
                    Start = ImpactAt + 0.6f + (float)rng.NextDouble() * (ShowerEnd - ImpactAt - 1.4f),
                    Duration = Mathf.Lerp(0.7f, 1.3f, (float)rng.NextDouble()),
                });
            }
        }

        // ---- Timeline ---------------------------------------------------------------------

        void Update()
        {
            if (_done) return;
            float dt = Time.deltaTime;
            _time += dt;
            var kb = Keyboard.current;
            if (kb != null && (kb.spaceKey.wasPressedThisFrame || kb.escapeKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame)) Leave();

            _globe.Spin = _time * 4f;
            UpdateCamera();
            UpdateAsteroid(dt);
            UpdateShower(dt);
            UpdateCaptions();
            FaceCamera();
            for (int i = 0; i < _globe.Scars.Count; i++)
            {
                var (n, heat) = _globe.Scars[i];
                _globe.Scars[i] = (n, Mathf.Max(0.25f, heat - dt * 0.2f));
            }

            float white = Mathf.Clamp01((_time - (End - 1.4f)) / 1.2f);
            Color tint = Color.Lerp(Session.Planet.Tint, Color.white, 0.6f);
            _whiteout.color = new Color(tint.r, tint.g, tint.b, white * white);
            if (_time >= End) Leave();
        }

        void Leave()
        {
            if (_done) return;
            _done = true;
            Finish();
        }

        void UpdateCamera()
        {
            Vector3 pos, look;
            float t = _time;
            Vector3 asteroid = _asteroid.position;
            if (t < 3.4f)
            {
                // Looking sunward; the view drifts after the object as it crosses the disc.
                float k = Mathf.SmoothStep(0f, 1f, t / 3.4f);
                pos = CamWide + new Vector3(0f, k * 2f, -k * 3f);
                look = Vector3.Lerp(SunPos, asteroid, 0.15f + k * 0.4f);
            }
            else if (t < ImpactAt)
            {
                float k = Mathf.SmoothStep(0f, 1f, (t - 3.4f) / (ImpactAt - 3.4f - 0.6f));
                pos = Vector3.Lerp(CamWide + new Vector3(0f, 2f, -3f), CamPlanet, k);
                look = Vector3.Lerp(Vector3.Lerp(SunPos, asteroid, 0.55f), new Vector3(-3f, 2f, 0f), k);
            }
            else
            {
                // Push in towards the impact, then dive through the atmosphere.
                float k = Mathf.SmoothStep(0f, 1f, (t - ImpactAt) / (End - ImpactAt));
                Vector3 above = _impactPoint + (_impactNormal * 0.8f + new Vector3(0.5f, 0.2f, -0.5f)).normalized * 26f;
                Vector3 close = _impactPoint + _impactNormal * 2.2f + new Vector3(0.6f, 0.8f, -0.4f);
                pos = k < 0.6f ? Vector3.Lerp(CamPlanet, above, Mathf.SmoothStep(0f, 1f, k / 0.6f)) : Vector3.Lerp(above, close, Mathf.SmoothStep(0f, 1f, (k - 0.6f) / 0.4f));
                look = Vector3.Lerp(new Vector3(-3f, 2f, 0f), _impactPoint, Mathf.SmoothStep(0f, 1f, k * 1.6f));
            }
            Ctx.Rig.Pose(pos, Quaternion.LookRotation(look - pos, Vector3.up));
        }

        Vector3 AsteroidAt(float n)
        {
            // A gentle curve, bending in as the planet's gravity takes it.
            Vector3 mid = Vector3.Lerp(_asteroidFrom, _impactPoint, 0.5f) + new Vector3(10f, 18f, -20f);
            float u = 1f - n;
            return u * u * _asteroidFrom + 2f * u * n * mid + n * n * _impactPoint;
        }

        void UpdateAsteroid(float dt)
        {
            if (_impacted)
            {
                float since = _time - ImpactAt;
                float s = PlanetRadius * (0.25f + Ease.OutCubic(Mathf.Clamp01(since / 1.4f)) * 0.9f);
                _flash.position = _impactPoint + _impactNormal * 0.5f;
                _flash.localScale = Vector3.one * s;
                _flashPaint.Tint(new Color(1f, 0.85f, 0.65f, 0.85f * Mathf.Pow(Mathf.Clamp01(1f - since / 1.6f), 2f)));
                _flashPaint.Glow(new Color(2f, 1.2f, 0.6f) * Mathf.Clamp01(1f - since / 1.2f));
                return;
            }
            float n = Mathf.Clamp01(_time / ImpactAt);
            float eased = n * n * (1.6f - 0.6f * n);
            Vector3 p = AsteroidAt(eased);
            _asteroid.position = p;
            _asteroid.localScale = Vector3.one * Mathf.Lerp(1.6f, 0.9f, n);
            _bursts.Emit(p, 2, new Color(1f, 0.6f, 0.3f, 0.8f), 0.6f, Mathf.Lerp(1.6f, 0.5f, n), 1.6f, planar: false);
            if (_time > 1.2f && _time - dt <= 1.2f) Sfx.Play(Sound.Whoosh, 0.7f, 0.6f, 0f);
            if (n >= 1f) Impact();
        }

        void Impact()
        {
            _impacted = true;
            _asteroid.gameObject.SetActive(false);
            _globe.Scars.Add((_impactNormal, 1f));
            _bursts.Emit(_impactPoint, 80, new Color(1f, 0.65f, 0.3f), 9f, 0.9f, 2.4f, planar: false);
            _bursts.Emit(_impactPoint, 40, new Color(0.5f, 0.45f, 0.42f), 5f, 1.4f, 3f, planar: false);
            Ctx.Rig.Shake(0.9f);
            Ctx.Rig.Pulse(1f);
            Sfx.Play(Sound.Thud, 1f, 0.35f, 0f);
            Sfx.Play(Sound.Death, 0.6f, 0.4f, 0f);
            Sfx.Play(Sound.Shift, 0.9f, 0.8f, 0f);
        }

        void UpdateShower(float dt)
        {
            foreach (var m in _meteors)
            {
                if (m.Hit || _time < m.Start) continue;
                float n = (_time - m.Start) / m.Duration;
                m.T.gameObject.SetActive(true);
                if (n >= 1f)
                {
                    m.Hit = true;
                    m.T.gameObject.SetActive(false);
                    _globe.Scars.Add((m.To.normalized, 0.55f));
                    _bursts.Emit(m.To, 6, new Color(1f, 0.7f, 0.35f), 2f, 0.5f, 0.8f, planar: false);
                    if (Random.value < 0.4f) Sfx.Play(Sound.Thud, 0.25f, Random.Range(0.9f, 1.4f));
                    continue;
                }
                Vector3 p = Vector3.Lerp(m.From, m.To, n * n);
                m.T.position = p;
                _bursts.Emit(p, 1, new Color(1f, 0.65f, 0.35f, 0.8f), 0.1f, 0.28f, 0.5f, planar: false);
            }
        }

        void UpdateCaptions()
        {
            string planet = Session.Planet.Name.ToUpperInvariant();
            (float at, string line)[] script =
            {
                (0.6f, $"{planet}  ·  catalogue entry: no life recorded."),
                (4.2f, "An object on a long, cold orbit."),
                (ImpactAt + 0.3f, "Impact."),
                (ImpactAt + 2.2f, "The debris carries what this world was missing."),
            };
            int next = _caption + 1;
            if (next < script.Length && _time >= script[next].at)
            {
                _caption = next;
                _bars.Caption(script[next].line);
            }
        }

        void FaceCamera()
        {
            var cam = Ctx.Rig.Camera.transform;
            foreach (var b in _billboards)
                if (b.gameObject.activeSelf) b.rotation = Quaternion.LookRotation(b.position - cam.position, cam.up);
        }
    }
}
