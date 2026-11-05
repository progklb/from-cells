using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Gloop
{
    /// <summary>The front door. Old Mumu's face, huge, and letters that won't sit still.</summary>
    public sealed class TitleStage : Stage
    {
        const string TitleText = "GRUDGE & GLOOP";

        RectTransform[] _letters;
        RectTransform _ui;
        PoolBackdrop _backdrop;
        float _time;
        bool _leaving;

        protected override void OnBegin()
        {
            Ctx.Rig.Orthographic(10f);
            Ctx.Rig.Pose(new Vector3(0f, 0f, -50f), Quaternion.identity);
            _backdrop = PoolBackdrop.Create(transform, Ctx);

            _ui = Ui.Rect("TitleUi", Ctx.UiRoot).Stretch();
            _ui.SetAsFirstSibling();
            BuildTitle();

            var tag = Ui.Label(_ui, "A game about evolution, and about a planet that keeps receipts.", 32);
            tag.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0f, -60f), new Vector2(1400f, 60f));
            tag.rectTransform.pivot = Vector2.one * 0.5f;

            var start = Ui.Button(_ui, "CRAWL OUT OF THE SOUP", new Color(0.3f, 0.75f, 0.42f), Leave, 34);
            ((RectTransform)start.transform).Place(new Vector2(0.5f, 0.5f), new Vector2(0f, -180f), new Vector2(560f, 100f));
            ((RectTransform)start.transform).pivot = Vector2.one * 0.5f;

            Ctx.Hud.Mumu.Say("Oh! Hello. I'm Old Mumu. I'm the planet. Do try not to upset me.");
        }

        void BuildTitle()
        {
            _letters = new RectTransform[TitleText.Length];
            const float spacing = 88f;
            float x = -(TitleText.Length - 1) * spacing * 0.5f;
            for (int i = 0; i < TitleText.Length; i++)
            {
                var l = Ui.Label(_ui, TitleText[i].ToString(), 124, Color.HSVToRGB(0.3f + i * 0.045f, 0.55f, 1f));
                l.fontStyle = FontStyle.Bold;
                l.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(x + i * spacing, 170f), new Vector2(120f, 180f));
                l.rectTransform.pivot = Vector2.one * 0.5f;
                _letters[i] = l.rectTransform;
            }
        }

        void Leave()
        {
            if (_leaving) return;
            _leaving = true;
            Finish();
        }

        void Update()
        {
            _time += Time.unscaledDeltaTime;
            for (int i = 0; i < _letters.Length; i++)
            {
                float t = _time * 2.2f + i * 0.5f;
                _letters[i].localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t) * 5f);
                _letters[i].localScale = new Vector3(1f + Mathf.Sin(t * 1.3f) * 0.07f, 1f - Mathf.Sin(t * 1.3f) * 0.07f, 1f);
                _letters[i].anchoredPosition = new Vector2(_letters[i].anchoredPosition.x, 170f + Mathf.Sin(t) * 12f);
            }
            _backdrop.Tick(Ctx.Rig.Camera);

            if (Keyboard.current != null && Keyboard.current.enterKey.wasPressedThisFrame) Leave();
        }

        void OnDestroy()
        {
            if (_ui != null) Destroy(_ui.gameObject);
        }
    }
}
