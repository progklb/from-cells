using Core;
using Groundwork.Motion;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace LongMemory
{
    /// <summary>
    /// The one way of seeing the journey: an orthographic camera at a fixed isometric angle that follows
    /// the player and frames it at a constant number of body lengths, so the view breathes outward each
    /// time the body grows. Shadows and fog are stretched to fit the current view.
    /// </summary>
    public sealed class IsoCamera
    {
        static JourneySettings Tuning => JourneySettings.Instance;

        readonly CameraRig _rig;
        readonly ClimateVisuals _visuals;
        readonly float _restoreShadows = -1f;
        Vector3 _focus;
        Spring _view;
        float _zoom = 1f;

        public IsoCamera(CameraRig rig, ClimateVisuals visuals, Vector3 focus, float view)
        {
            _rig = rig;
            _visuals = visuals;
            _focus = focus;
            _view.Value = view;
            if (GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset urp) _restoreShadows = urp.shadowDistance;
            Apply();
        }

        /// <summary>The half-height of the view, in metres.</summary>
        public float View => _view.Value;

        public Vector3 Focus => _focus;

        public Quaternion Rotation => Quaternion.Euler(Tuning.Pitch, Tuning.Yaw, 0f);

        /// <summary>Follows a target with a little lead, at a view sized for the given body length.</summary>
        public void Follow(float dt, Vector3 target, Vector3 velocity, float bodyLength, bool allowZoom = true)
        {
            var mouse = Mouse.current;
            if (allowZoom && mouse != null && !PauseMenu.IsOpen)
            {
                float scroll = mouse.scroll.ReadValue().y;
                if (Mathf.Abs(scroll) > 0.01f) _zoom = Mathf.Clamp(_zoom * (scroll > 0f ? 0.9f : 1.1f), Tuning.ZoomRange.x, Tuning.ZoomRange.y);
            }
            float natural = bodyLength * Tuning.ViewInBodies * _zoom;
            Frame(dt, target + velocity * Tuning.Lookahead, natural, 5f);
        }

        /// <summary>Moves towards a focus and view directly, for cutscenes.</summary>
        public void Frame(float dt, Vector3 focus, float view, float follow)
        {
            float s = Tuning.ZoomStiffness;
            _view.Update(view, s * s * 0.5f, s * 0.9f, dt);
            _view.Value = Mathf.Max(0.2f, _view.Value);
            _focus = Vector3.Lerp(_focus, focus, 1f - Mathf.Exp(-dt * follow));
            Apply();
        }

        /// <summary>Kicks the view outward, as a body bursts into its next form.</summary>
        public void Kick(float share) => _view.Velocity += _view.Value * share;

        void Apply()
        {
            float view = _view.Value;
            var rot = Rotation;
            float distance = 200f + view * 4f;
            _rig.Orthographic(view);
            _rig.Camera.nearClipPlane = 1f;
            _rig.Camera.farClipPlane = distance + view * 10f + 200f;
            _rig.Pose(_focus - rot * Vector3.forward * distance, rot);
            _visuals.SetFogRange(distance + view * 2.5f, distance + view * 7f);
            if (GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset urp) urp.shadowDistance = distance + view * 4f;
        }

        /// <summary>Puts the project's shadow distance back as it was. Call when the journey ends.</summary>
        public void Release()
        {
            if (_restoreShadows > 0f && GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset urp) urp.shadowDistance = _restoreShadows;
        }
    }
}
