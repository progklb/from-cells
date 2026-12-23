using System;
using Groundwork.Motion;
using UnityEngine;
using UnityEngine.UI;
using Core;

namespace LongMemory
{
    /// <summary>The stage transition: the screen goes to void, a title card reads, and the world returns.</summary>
    public sealed class Curtain : MonoBehaviour
    {
        static float FadeTime => InterfaceSettings.Instance.FadeTime;
        static float CardTime => InterfaceSettings.Instance.CardTime;

        Image _veil, _line;
        Text _title, _sub;
        Action _swap;
        float _time, _hold;
        bool _swapped;

        public bool Busy { get; private set; }

        public void Build()
        {
            var rt = (RectTransform)transform;
            rt.Stretch();
            _veil = Ui.Image(rt, Palette.Void, null, "Veil");
            _veil.rectTransform.Stretch();
            _title = Ui.Label(rt, "", 64, Palette.Text, TextAnchor.MiddleCenter);
            _title.rectTransform.Place(Vector2.one * 0.5f, new Vector2(0f, 50f), new Vector2(1500f, 100f));
            _line = Ui.Image(rt, Palette.Accent, null, "Rule");
            _line.rectTransform.Place(Vector2.one * 0.5f, Vector2.zero, new Vector2(0f, 2f));
            _sub = Ui.Label(rt, "", 24, new Color(0.78f, 0.82f, 0.87f), TextAnchor.MiddleCenter);
            _sub.rectTransform.Place(Vector2.one * 0.5f, new Vector2(0f, -50f), new Vector2(1100f, 90f));
            gameObject.SetActive(false);
        }

        public void Play(bool hasCard, string title, string subtitle, Action swap)
        {
            transform.SetAsLastSibling();
            _swap = swap;
            _title.text = title.ToUpperInvariant();
            _sub.text = subtitle;
            _hold = hasCard ? CardTime : 0.1f;
            _time = 0f;
            _swapped = false;
            Busy = true;
            gameObject.SetActive(true);
            SetCard(0f, 0f);
            _veil.color = new Color(_veil.color.r, _veil.color.g, _veil.color.b, 0f);
            Sfx.Play(Sound.Whoosh, 0.6f, 1f, 0f);
        }

        void SetCard(float alpha, float lineWidth)
        {
            _title.color = new Color(_title.color.r, _title.color.g, _title.color.b, alpha);
            _sub.color = new Color(_sub.color.r, _sub.color.g, _sub.color.b, alpha);
            _line.rectTransform.sizeDelta = new Vector2(lineWidth, 2f);
        }

        void Update()
        {
            _time += Time.unscaledDeltaTime;
            float veil;
            if (_time < FadeTime) veil = _time / FadeTime;
            else if (_time < FadeTime + _hold)
            {
                veil = 1f;
                if (!_swapped)
                {
                    _swapped = true;
                    _swap?.Invoke();
                }
                float inHold = _time - FadeTime;
                bool hasCard = _hold > 1f;
                SetCard(hasCard ? Mathf.Clamp01(Mathf.Min(inHold * 2.5f, (_hold - inHold) * 2.5f)) : 0f,
                        hasCard ? 720f * Ease.OutCubic(Mathf.Min(1f, inHold * 0.8f)) : 0f);
            }
            else
            {
                float n = (_time - FadeTime - _hold) / FadeTime;
                veil = 1f - n;
                SetCard(0f, 0f);
                if (n >= 1f)
                {
                    Busy = false;
                    gameObject.SetActive(false);
                    return;
                }
            }
            _veil.color = new Color(_veil.color.r, _veil.color.g, _veil.color.b, Mathf.Clamp01(veil));
        }
    }
}
