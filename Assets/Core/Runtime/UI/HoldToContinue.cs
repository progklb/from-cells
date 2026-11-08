using UnityEngine;
using UnityEngine.UI;

namespace Core
{
    /// <summary>The player's keys and mouse buttons this frame, as hold-to-continue needs them.</summary>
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

    /// <summary>
    /// "Hold any key to continue". Nothing counts for a short lock-out after the text appears; then a
    /// fresh press must be held for a second. Releasing drains the charge. A key already down when the
    /// text arrived (steering, say) doesn't count, so nothing is dismissed unread by accident.
    /// </summary>
    public sealed class HoldToContinue
    {
        /// <summary>Real seconds after the text appears during which input doesn't count (from the theme).</summary>
        public static float LockOut => UiTheme.Instance.HoldLockOut;
        /// <summary>Real seconds a key must be held (from the theme).</summary>
        public static float HoldTime => UiTheme.Instance.HoldTime;

        float _time, _hold;
        bool _armed;

        /// <summary>The lock-out has passed: show the prompt.</summary>
        public bool Ready => _time >= LockOut;
        /// <summary>How far the hold has charged, 0 to 1.</summary>
        public float Progress => Mathf.Clamp01(_hold / HoldTime);
        public bool Complete => _hold >= HoldTime;

        public void Reset()
        {
            _time = _hold = 0f;
            _armed = false;
        }

        /// <summary>Advance by real (unscaled) time. Returns true once the hold is complete.</summary>
        public bool Tick(float dt, NoteInput input)
        {
            _time += dt;
            if (!Ready || Complete) return Complete;
            if (input.Pressed) _armed = true;
            if (!input.Held) _armed = false;
            _hold = _armed ? _hold + dt : Mathf.Max(0f, _hold - dt * 3f);
            return Complete;
        }
    }

    /// <summary>The quiet "hold any key to continue" label with its charging wheel, right-aligned in its rect.</summary>
    public sealed class HoldPrompt : MonoBehaviour
    {
        const float Wheel = 20f;

        CanvasGroup _group;
        Image _wheel;
        float _alpha;
        bool _visible;

        /// <summary>A size of 0 takes the theme's prompt size.</summary>
        public static HoldPrompt Create(Transform parent, int size = 0, Color? color = null)
        {
            var rt = Ui.Rect("HoldPrompt", parent);
            var p = rt.gameObject.AddComponent<HoldPrompt>();
            p._group = rt.gameObject.AddComponent<CanvasGroup>();
            p._group.blocksRaycasts = false;
            p.Build(rt, size > 0 ? size : Ui.Theme.PromptSize, color ?? Ui.Theme.Accent);
            return p;
        }

        void Build(RectTransform rt, int size, Color color)
        {
            var label = Ui.Label(rt, Ui.Theme.HoldPromptText, size, color, TextAnchor.MiddleRight);
            label.rectTransform.anchorMin = Vector2.zero;
            label.rectTransform.anchorMax = Vector2.one;
            label.rectTransform.offsetMin = Vector2.zero;
            label.rectTransform.offsetMax = new Vector2(-(Wheel + 8f), 0f);
            var track = Ui.Image(rt, Ui.Theme.Hairline, Ui.Ring, "WheelTrack");
            track.rectTransform.Place(new Vector2(1f, 0.5f), Vector2.zero, new Vector2(Wheel, Wheel));
            track.rectTransform.pivot = new Vector2(1f, 0.5f);
            _wheel = Ui.Image(track.transform, Ui.Theme.Positive, Ui.Ring, "Wheel");
            _wheel.rectTransform.Stretch();
            _wheel.type = Image.Type.Filled;
            _wheel.fillMethod = Image.FillMethod.Radial360;
            _wheel.fillOrigin = (int)Image.Origin360.Top;
            _wheel.fillClockwise = true;
            _wheel.fillAmount = 0f;
            _group.alpha = 0f;
        }

        public void Show(bool visible)
        {
            _visible = visible;
            if (!visible) _wheel.fillAmount = 0f;
        }

        public void SetProgress(float progress) => _wheel.fillAmount = Mathf.Clamp01(progress);

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            _alpha = Mathf.MoveTowards(_alpha, _visible ? 1f : 0f, dt * 3f);
            // It pulses gently until a hold starts, then stays lit while the wheel charges.
            float pulse = _wheel.fillAmount > 0f ? 1f : 0.7f + 0.3f * Mathf.Sin(Time.unscaledTime * 3f);
            _group.alpha = _alpha * pulse;
        }
    }
}
