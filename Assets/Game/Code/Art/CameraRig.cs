using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Core;

namespace LongMemory
{
    /// <summary>The single camera: stages tell it where to look, and anything can ask it to shake.</summary>
    public sealed class CameraRig : MonoBehaviour
    {
        public Camera Camera { get; private set; }

        float _trauma;
        float _pulse;
        float _hitStop;
        Vector3 _pose;
        Quaternion _rotation = Quaternion.identity;
        ChromaticAberration _aberration;
        LensDistortion _lens;
        Vignette _vignette;
        float _vignetteBase = 0.2f;

        public static CameraRig Create(Transform parent)
        {
            var go = new GameObject("CameraRig");
            go.transform.SetParent(parent, false);
            var rig = go.AddComponent<CameraRig>();
            rig.Build();
            return rig;
        }

        void Build()
        {
            Camera = gameObject.AddComponent<Camera>();
            Camera.clearFlags = CameraClearFlags.SolidColor;
            Camera.backgroundColor = Palette.Void;
            gameObject.AddComponent<AudioListener>();
            gameObject.tag = "MainCamera";
            var urp = gameObject.AddComponent<UniversalAdditionalCameraData>();
            urp.renderPostProcessing = true;
            urp.antialiasing = AntialiasingMode.FastApproximateAntialiasing;
            BuildPostProcessing();
        }

        void BuildPostProcessing()
        {
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            var bloom = profile.Add<Bloom>(true);
            bloom.intensity.Override(0.45f);
            bloom.threshold.Override(1.05f);
            bloom.scatter.Override(0.55f);
            _vignette = profile.Add<Vignette>(true);
            _vignette.intensity.Override(_vignetteBase);
            _vignette.smoothness.Override(0.5f);
            _aberration = profile.Add<ChromaticAberration>(true);
            _aberration.intensity.Override(0f);
            _lens = profile.Add<LensDistortion>(true);
            _lens.intensity.Override(0f);
            var adjust = profile.Add<ColorAdjustments>(true);
            adjust.saturation.Override(0f);
            adjust.contrast.Override(4f);

            var volume = gameObject.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 10f;
            volume.sharedProfile = profile;
        }

        public void Orthographic(float size)
        {
            Camera.orthographic = true;
            Camera.orthographicSize = size;
            Camera.nearClipPlane = 0.1f;
            Camera.farClipPlane = 200f;
        }

        public void Perspective(float fov)
        {
            Camera.orthographic = false;
            Camera.fieldOfView = fov;
            Camera.nearClipPlane = 0.2f;
            Camera.farClipPlane = 600f;
        }

        /// <summary>Set the un-shaken camera pose; stages call this every frame.</summary>
        public void Pose(Vector3 position, Quaternion rotation)
        {
            _pose = position;
            _rotation = rotation;
        }

        public void Shake(float amount) => _trauma = Mathf.Clamp01(_trauma + amount);

        /// <summary>A short screen-warp and colour fringe, for big impacts and evolution moments.</summary>
        public void Pulse(float amount) => _pulse = Mathf.Max(_pulse, amount);

        /// <summary>Freezes the world for a few frames so hits feel weighty.</summary>
        public void HitStop(float seconds) => _hitStop = Mathf.Max(_hitStop, seconds);

        public void SetDanger(float danger) => _vignetteBase = Mathf.Lerp(0.2f, 0.45f, danger);

        void LateUpdate()
        {
            float dt = Time.unscaledDeltaTime;
            float t = Time.unscaledTime;

            if (_hitStop > 0f) _hitStop -= dt;
            Time.timeScale = (_hitStop > 0f ? 0.05f : TimeScaleWhenRunning) * DevSettings.Speed * PauseMenu.TimeFactor;

            _trauma = Mathf.Max(0f, _trauma - dt * 1.6f);
            _pulse = Mathf.Max(0f, _pulse - dt * 2.2f);

            float shake = _trauma * _trauma;
            float mag = Camera.orthographic ? Camera.orthographicSize * 0.05f : 0.6f;
            Vector3 offset = new Vector3(Mathf.PerlinNoise(t * 23f, 1f) - 0.5f, Mathf.PerlinNoise(t * 23f, 9f) - 0.5f, 0f) * 2f * shake * mag;
            float roll = (Mathf.PerlinNoise(t * 19f, 5f) - 0.5f) * shake * 6f;
            transform.SetPositionAndRotation(_pose + _rotation * offset, _rotation * Quaternion.Euler(0f, 0f, roll));

            _aberration.intensity.value = Mathf.Clamp01(_pulse * 0.9f + shake * 0.5f);
            _lens.intensity.value = Mathf.Clamp(-_pulse * 0.35f, -0.6f, 0f);
            _vignette.intensity.value = Mathf.MoveTowards(_vignette.intensity.value, _vignetteBase, dt);
        }

        /// <summary>The timescale to restore after hit-stop.</summary>
        public float TimeScaleWhenRunning { get; set; } = 1f;

        /// <summary>Sets the running timescale (e.g. slow motion while a note is read). A hit-stop in progress keeps its freeze and restores to this.</summary>
        public void SetTimeScale(float scale)
        {
            TimeScaleWhenRunning = scale;
            if (_hitStop <= 0f) Time.timeScale = scale * DevSettings.Speed * PauseMenu.TimeFactor;
        }
    }
}
