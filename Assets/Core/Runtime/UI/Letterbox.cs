using Groundwork.Motion;
using UnityEngine;
using UnityEngine.UI;

namespace Core
{
    /// <summary>Cinema bars with a caption line. Used whenever the game takes the camera away from the player.</summary>
    public sealed class Letterbox : MonoBehaviour
    {

        RectTransform _top, _bottom;
        Text _caption;
        HoldPrompt _prompt;
        Spring _open;
        float _target, _captionAlpha, _captionTarget;

        public static Letterbox Create(RectTransform root)
        {
            var rt = Ui.Rect("Letterbox", root).Stretch();
            var l = rt.gameObject.AddComponent<Letterbox>();
            l.Build(rt);
            return l;
        }

        void Build(RectTransform rt)
        {
            _top = Bar(rt, new Vector2(0.5f, 1f));
            _bottom = Bar(rt, new Vector2(0.5f, 0f));
            _caption = Ui.Label(rt, "", Ui.Theme.CaptionSize, Ui.Theme.Text, TextAnchor.MiddleCenter);
            _caption.rectTransform.Place(new Vector2(0.5f, 0f), new Vector2(0f, 40f), new Vector2(1500f, 56f));
            _prompt = HoldPrompt.Create(rt, 15);
            ((RectTransform)_prompt.transform).Place(new Vector2(1f, 0f), new Vector2(-40f, 16f), new Vector2(400f, 24f));
            Apply();
        }

        static RectTransform Bar(RectTransform parent, Vector2 anchor)
        {
            var img = Ui.Image(parent, Ui.Theme.Backdrop, null, "Bar");
            img.raycastTarget = true;
            var r = img.rectTransform;
            r.anchorMin = new Vector2(0f, anchor.y);
            r.anchorMax = new Vector2(1f, anchor.y);
            r.pivot = anchor;
            r.sizeDelta = new Vector2(0f, Ui.Theme.LetterboxHeight);
            return r;
        }

        public void Open() => _target = 1f;
        public void Close()
        {
            _target = 0f;
            _captionTarget = 0f;
            _prompt.Show(false);
        }

        /// <summary>Shows or hides "hold any key to continue" in the bottom bar, with its wheel charged this far.</summary>
        public void Prompt(bool on, float progress = 0f)
        {
            _prompt.Show(on);
            _prompt.SetProgress(progress);
        }

        public bool Closed => _target < 0.5f && _open.Value < 0.02f;

        public void Caption(string text)
        {
            _caption.text = text;
            _captionAlpha = 0f;
            _captionTarget = 1f;
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            _open.Update(_target, 60f, 14f, dt);
            _captionAlpha = Mathf.MoveTowards(_captionAlpha, _captionTarget, dt * 2f);
            Apply();
        }

        void Apply()
        {
            float v = Mathf.Clamp01(_open.Value);
            _top.anchoredPosition = new Vector2(0f, (1f - v) * Ui.Theme.LetterboxHeight);
            _bottom.anchoredPosition = new Vector2(0f, -(1f - v) * Ui.Theme.LetterboxHeight);
            var text = Ui.Theme.Text;
            _caption.color = new Color(text.r, text.g, text.b, _captionAlpha * v);
        }
    }
}
