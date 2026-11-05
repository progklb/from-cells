using System;
using UnityEngine;
using UnityEngine.UI;

namespace Gloop
{
    /// <summary>The stage transition: gloop floods the screen, a title card appears, then drains away.</summary>
    public sealed class Curtain : MonoBehaviour
    {
        const float FloodTime = 0.7f;
        const float CardTime = 3.4f;

        Image _blob;
        Text _title, _sub;
        Action _swap;
        float _time;
        float _hold;
        bool _swapped;

        public bool Busy { get; private set; }

        public void Build()
        {
            var rt = (RectTransform)transform;
            rt.Stretch();
            _blob = Ui.Image(rt, Palette.Ink, Ui.Circle, "Blob");
            _blob.rectTransform.anchorMin = _blob.rectTransform.anchorMax = _blob.rectTransform.pivot = Vector2.one * 0.5f;
            _title = Ui.Label(rt, "", 92, Palette.Sun);
            _title.rectTransform.Place(Vector2.one * 0.5f, new Vector2(0f, 60f), new Vector2(1500f, 150f));
            _title.rectTransform.pivot = Vector2.one * 0.5f;
            _sub = Ui.Label(rt, "", 30);
            _sub.rectTransform.Place(Vector2.one * 0.5f, new Vector2(0f, -60f), new Vector2(1200f, 140f));
            _sub.rectTransform.pivot = Vector2.one * 0.5f;
            gameObject.SetActive(false);
        }

        public void Play(bool hasCard, string title, string subtitle, Action swap)
        {
            transform.SetAsLastSibling();
            _swap = swap;
            _title.text = title;
            _sub.text = subtitle;
            _hold = hasCard ? CardTime : 0.15f;
            _time = 0f;
            _swapped = false;
            Busy = true;
            gameObject.SetActive(true);
            SetCard(0f);
            Sfx.Play(Sound.Whoosh, 0.8f, 1f, 0f);
        }

        void SetCard(float alpha)
        {
            _title.color = new Color(_title.color.r, _title.color.g, _title.color.b, alpha);
            _sub.color = new Color(_sub.color.r, _sub.color.g, _sub.color.b, alpha);
        }

        void Update()
        {
            _time += Time.unscaledDeltaTime;
            float t = Time.unscaledTime;
            float coverSize = Mathf.Max(Screen.width, Screen.height) * 2.6f * (1920f / Mathf.Max(1, Screen.width));
            float k;

            if (_time < FloodTime) k = Ease.OutCubic(_time / FloodTime);
            else if (_time < FloodTime + _hold)
            {
                k = 1f;
                if (!_swapped)
                {
                    _swapped = true;
                    _swap?.Invoke();
                }
                float inHold = _time - FloodTime;
                SetCard(Mathf.Clamp01(Mathf.Min(inHold * 3f, (_hold - inHold) * 3f)));
                _title.transform.localScale = Vector3.one * (1f + Mathf.Sin(t * 3f) * 0.015f);
            }
            else
            {
                float n = (_time - FloodTime - _hold) / FloodTime;
                k = 1f - Ease.OutCubic(n);
                SetCard(0f);
                if (n >= 1f)
                {
                    Busy = false;
                    gameObject.SetActive(false);
                    return;
                }
            }

            float wobble = 1f + Mathf.Sin(t * 9f) * 0.02f * (1f - k);
            _blob.rectTransform.sizeDelta = new Vector2(coverSize * wobble, coverSize / wobble) * k;
        }
    }
}
