using UnityEngine;
using UnityEngine.UI;
using Core;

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
        Text _header, _title, _body;
        HoldPrompt _prompt;
        RectTransform _rt;
        Spring _slide;
        float _target, _doneFlash;
        bool _done;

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
            _prompt = HoldPrompt.Create(_rt);
            ((RectTransform)_prompt.transform).Place(new Vector2(0.5f, 1f), new Vector2(0f, -11f), new Vector2(640f, 22f));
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
            _prompt.Show(false);
            _target = 1f;
            _slide.Velocity += 0.5f;
            Sfx.Play(Sound.Note, 0.35f, 1.5f, 0f);
        }

        /// <summary>Replaces the body text in place, e.g. a checklist ticking itself off.</summary>
        public void SetBody(string body)
        {
            if (_body.text != body) _body.text = body;
        }

        /// <summary>Shows or hides "hold any key to continue" in the corner, with its wheel charged this far (0 to 1).</summary>
        public void Prompt(bool on, float progress = 0f)
        {
            _prompt.Show(on);
            _prompt.SetProgress(progress);
        }

        /// <summary>The lesson was learned: flash the border and leave.</summary>
        public void Complete()
        {
            if (_done) return;
            _done = true;
            _doneFlash = 1f;
            Sfx.Play(Sound.Place, 0.45f, 1.3f, 0f);
        }

        public void Hide()
        {
            _target = 0f;
            _prompt.Show(false);
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            _slide.Update(_target, 160f, 18f, dt);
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
                // The prompt fades itself.
                if (g.transform.IsChildOf(_prompt.transform)) continue;
                var c = g.color;
                c.a = g == _panel ? Palette.PanelFill.a * a : a;
                g.color = c;
            }
            gameObject.SetActive(true);
        }
    }
}
