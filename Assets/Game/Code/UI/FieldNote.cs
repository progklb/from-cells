using UnityEngine;
using UnityEngine.UI;

namespace LongMemory
{
    /// <summary>
    /// A small card at the top of the screen that teaches one thing at a time. It slides in, waits
    /// until the lesson is done, ticks itself off, and slides away. It never blocks play.
    /// </summary>
    public sealed class FieldNote : MonoBehaviour
    {
        const float SlideTime = 0.35f;

        Image _panel, _border;
        Text _header, _title, _body, _prompt;
        Image _wheelTrack, _wheel;
        RectTransform _rt;
        Spring _slide;
        float _target, _doneFlash, _promptAlpha;
        bool _done, _prompting;

        public bool Showing => _target > 0.5f;
        public bool Hidden => _target < 0.5f && _slide.Value < 0.02f;

        public static FieldNote Create(RectTransform root)
        {
            var rt = Ui.Rect("FieldNote", root);
            rt.Place(new Vector2(0.5f, 1f), new Vector2(0f, -16f), new Vector2(680f, 162f));
            var n = rt.gameObject.AddComponent<FieldNote>();
            n._rt = rt;
            n.Build();
            return n;
        }

        void Build()
        {
            _panel = Ui.Panel(_rt);
            _panel.rectTransform.Stretch();
            _border = _panel.transform.GetChild(0).GetComponent<Image>();
            _header = Ui.Label(_rt, "", 15, Palette.Accent);
            _header.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0f, -12f), new Vector2(640f, 22f));
            _title = Ui.Label(_rt, "", 26, Palette.Text);
            _title.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0f, -34f), new Vector2(640f, 36f));
            _body = Ui.Label(_rt, "", 18, new Color(0.78f, 0.82f, 0.87f));
            _body.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0f, -72f), new Vector2(640f, 84f));
            _prompt = Ui.Label(_rt, "hold any key to continue", 13, Palette.Accent, TextAnchor.UpperRight);
            _prompt.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(-14f, -12f), new Vector2(612f, 20f));
            // The wheel beside the prompt charges while a key is held and the note is released when it closes.
            _wheelTrack = Ui.Image(_rt, Palette.Hairline, Ui.Ring, "WheelTrack");
            _wheelTrack.rectTransform.Place(new Vector2(1f, 1f), new Vector2(-14f, -11f), new Vector2(20f, 20f));
            _wheel = Ui.Image(_wheelTrack.transform, Palette.Mint, Ui.Ring, "Wheel");
            _wheel.rectTransform.Stretch();
            _wheel.type = Image.Type.Filled;
            _wheel.fillMethod = Image.FillMethod.Radial360;
            _wheel.fillOrigin = (int)Image.Origin360.Top;
            _wheel.fillClockwise = true;
            _wheel.fillAmount = 0f;
            Apply();
        }

        /// <summary>Shows a note. accent colours the header, e.g. amber for discoveries.</summary>
        public void Show(string header, string title, string body, Color? accent = null)
        {
            _header.text = header.ToUpperInvariant();
            _header.color = accent ?? Palette.Accent;
            _title.text = title;
            _body.text = body;
            _border.color = Palette.Hairline;
            _done = false;
            _prompting = false;
            _promptAlpha = 0f;
            _wheel.fillAmount = 0f;
            _target = 1f;
            _slide.Velocity += 0.5f;
            Sfx.Play(Sound.Note, 0.35f, 1.5f, 0f);
        }

        /// <summary>Replaces the body text in place, e.g. a checklist ticking itself off.</summary>
        public void SetBody(string body)
        {
            if (_body.text != body) _body.text = body;
        }

        /// <summary>Shows or hides the quiet "hold any key to continue" and its wheel in the corner.</summary>
        public void Prompt(bool on) => _prompting = on;

        /// <summary>How far the hold-to-continue wheel has charged, 0 to 1.</summary>
        public void SetHold(float progress) => _wheel.fillAmount = Mathf.Clamp01(progress);

        /// <summary>The lesson was learned: flash the border and leave.</summary>
        public void Complete()
        {
            if (_done) return;
            _done = true;
            _doneFlash = 1f;
            Sfx.Play(Sound.Place, 0.45f, 1.3f, 0f);
        }

        public void Hide() => _target = 0f;

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            _slide.Update(_target, 160f, 18f, dt);
            _promptAlpha = Mathf.MoveTowards(_promptAlpha, _prompting ? 1f : 0f, dt * 3f);
            if (_done)
            {
                _doneFlash = Mathf.Max(0f, _doneFlash - dt * 1.2f);
                _border.color = Color.Lerp(Palette.Hairline, Palette.Mint, _doneFlash);
                if (_doneFlash <= 0.25f) _target = 0f;
            }
            Apply();
        }

        void Apply()
        {
            float v = Mathf.Clamp(_slide.Value, 0f, 1.2f);
            _rt.anchoredPosition = new Vector2(0f, -16f + (1f - v) * 170f);
            float a = Mathf.Clamp01(v);
            foreach (var g in GetComponentsInChildren<Graphic>())
            {
                var c = g.color;
                c.a = g == _panel ? Palette.PanelFill.a * a
                    // The prompt pulses until a hold starts, then stays lit while the wheel charges.
                    : g == _prompt ? a * _promptAlpha * (_wheel.fillAmount > 0f ? 0.9f : 0.55f + 0.25f * Mathf.Sin(Time.unscaledTime * 3f))
                    : g == _wheelTrack ? a * _promptAlpha * 0.8f
                    : g == _wheel ? a * _promptAlpha
                    : a;
                g.color = c;
            }
            gameObject.SetActive(true);
        }
    }
}
