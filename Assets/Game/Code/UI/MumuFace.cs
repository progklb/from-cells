using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Gloop
{
    /// <summary>Old Mumu herself: a wobbling planet with feelings and a speech bubble.</summary>
    public sealed class MumuFace : MonoBehaviour
    {
        const float CharsPerSecond = 42f;
        const float LineHold = 3.4f;

        readonly Queue<string> _queue = new Queue<string>();
        readonly List<Image> _lands = new List<Image>();
        readonly List<Vector2> _landHomes = new List<Vector2>();
        Image _body, _mouth, _browL, _browR;
        RectTransform _pupilL, _pupilR, _eyeL, _eyeR, _bubble;
        Text _bubbleText;
        PlanetClimate _climate;
        string _line = "";
        float _shown, _hold, _blink = 2f;
        Spring _speak;
        Spring _bubblePop;

        public void Build()
        {
            var root = (RectTransform)transform;
            _body = Ui.Image(root, Color.white, Ui.Circle, "Body");
            _body.rectTransform.Stretch();

            AddLand(new Vector2(-34f, 34f), new Vector2(46f, 30f));
            AddLand(new Vector2(40f, 42f), new Vector2(28f, 20f));
            AddLand(new Vector2(36f, -44f), new Vector2(40f, 22f));
            AddLand(new Vector2(-44f, -36f), new Vector2(24f, 18f));

            _eyeL = Eye(new Vector2(-24f, 12f), out _pupilL);
            _eyeR = Eye(new Vector2(24f, 12f), out _pupilR);
            _browL = Ui.Image(root, Palette.Ink, Ui.Rounded, "Brow");
            _browL.rectTransform.Place(Vector2.one * 0.5f, new Vector2(-24f, 36f), new Vector2(32f, 7f));
            _browR = Ui.Image(root, Palette.Ink, Ui.Rounded, "Brow");
            _browR.rectTransform.Place(Vector2.one * 0.5f, new Vector2(24f, 36f), new Vector2(32f, 7f));
            _browL.rectTransform.pivot = _browR.rectTransform.pivot = Vector2.one * 0.5f;
            _mouth = Ui.Image(root, Palette.Ink, Ui.Rounded, "Mouth");
            _mouth.rectTransform.Place(Vector2.one * 0.5f, new Vector2(0f, -24f), new Vector2(30f, 10f));
            _mouth.rectTransform.pivot = Vector2.one * 0.5f;

            var bubble = Ui.Panel(root, new Color(1f, 0.97f, 0.9f, 0.98f));
            _bubble = bubble.rectTransform;
            _bubble.anchorMin = _bubble.anchorMax = new Vector2(1f, 0.5f);
            _bubble.pivot = new Vector2(0f, 0.5f);
            _bubble.anchoredPosition = new Vector2(16f, 0f);
            _bubble.sizeDelta = new Vector2(600f, 104f);
            _bubbleText = Ui.Label(_bubble, "", 24, Palette.Ink, TextAnchor.MiddleLeft, false);
            _bubbleText.rectTransform.Stretch(18f);
            _bubble.localScale = Vector3.zero;
        }

        public void Follow(PlanetClimate climate) => _climate = climate;

        public void Say(string line)
        {
            if (_queue.Count < 4) _queue.Enqueue(line);
        }

        public void Hush()
        {
            _queue.Clear();
            _line = "";
            _hold = 0f;
        }

        void AddLand(Vector2 pos, Vector2 size)
        {
            var img = Ui.Image(transform, Color.white, Ui.Circle, "Land");
            img.rectTransform.Place(Vector2.one * 0.5f, pos, size);
            img.rectTransform.pivot = Vector2.one * 0.5f;
            _lands.Add(img);
            _landHomes.Add(pos);
        }

        RectTransform Eye(Vector2 pos, out RectTransform pupil)
        {
            var e = Ui.Image(transform, Color.white, Ui.Circle, "Eye");
            e.rectTransform.Place(Vector2.one * 0.5f, pos, new Vector2(38f, 38f));
            e.rectTransform.pivot = Vector2.one * 0.5f;
            var p = Ui.Image(e.transform, Palette.Ink, Ui.Circle, "Pupil");
            pupil = p.rectTransform.Place(Vector2.one * 0.5f, Vector2.zero, new Vector2(18f, 18f));
            pupil.pivot = Vector2.one * 0.5f;
            return e.rectTransform;
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            float t = Time.unscaledTime;
            AdvanceSpeech(dt);
            AnimateFace(dt, t);
            ApplyMood(dt);
        }

        void AdvanceSpeech(float dt)
        {
            if (_line.Length == 0)
            {
                if (_queue.Count == 0)
                {
                    _bubblePop.Update(0f, 200f, 18f, dt);
                    _bubble.localScale = Vector3.one * Mathf.Max(0f, _bubblePop.Value);
                    return;
                }
                _line = _queue.Dequeue();
                _shown = 0f;
                _hold = LineHold;
                _bubblePop.Velocity += 6f;
            }

            _bubblePop.Update(1f, 200f, 14f, dt);
            _bubble.localScale = Vector3.one * Mathf.Max(0f, _bubblePop.Value);

            int before = (int)_shown;
            _shown = Mathf.Min(_shown + dt * CharsPerSecond, _line.Length);
            _bubbleText.text = _line.Substring(0, (int)_shown);
            if ((int)_shown != before && before % 3 == 0)
            {
                Sfx.Play(Sound.UiClick, 0.15f, 0.5f, 0.15f);
                _speak.Velocity += 2.5f;
            }

            if (_shown >= _line.Length)
            {
                _hold -= dt;
                if (_hold <= 0f) _line = "";
            }
        }

        void AnimateFace(float dt, float t)
        {
            _speak.Update(0f, 200f, 12f, dt);
            float wobble = Mathf.Sin(t * 2.1f) * 0.02f;
            transform.localScale = new Vector3(1f + wobble - _speak.Value * 0.3f, 1f - wobble + _speak.Value * 0.3f, 1f);
            transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 0.9f) * 4f);
            _bubble.localRotation = Quaternion.Inverse(transform.localRotation);
            for (int i = 0; i < _lands.Count; i++)
                _lands[i].rectTransform.anchoredPosition = _landHomes[i] + new Vector2(Mathf.Sin(t * 0.7f + i), Mathf.Cos(t * 0.5f + i)) * 4f;

            Vector2 look = new Vector2(Mathf.Sin(t * 0.6f), Mathf.Sin(t * 0.37f)) * 7f;
            _pupilL.anchoredPosition = _pupilR.anchoredPosition = look;

            _blink -= dt;
            float lid = _blink < 0f ? 0.1f : 1f;
            if (_blink < -0.12f) _blink = Random.Range(2f, 5f);
            _eyeL.localScale = _eyeR.localScale = new Vector3(1f, lid, 1f);

            float mouthOpen = Mathf.Clamp01(Mathf.Abs(_speak.Value) * 3f);
            _mouth.rectTransform.sizeDelta = new Vector2(30f - mouthOpen * 6f, 9f + mouthOpen * 22f);
        }

        void ApplyMood(float dt)
        {
            Mood mood = _climate?.Current ?? Mood.Mild;
            Color sea, land;
            float browTilt, browHeight;
            switch (mood)
            {
                case Mood.Frost: sea = new Color(0.55f, 0.75f, 0.98f); land = Color.white; browTilt = 14f; browHeight = 38f; break;
                case Mood.Scorch: sea = new Color(1f, 0.5f, 0.25f); land = new Color(0.65f, 0.25f, 0.2f); browTilt = -22f; browHeight = 30f; break;
                case Mood.Bloom: sea = new Color(0.35f, 0.9f, 0.75f); land = new Color(0.55f, 1f, 0.4f); browTilt = 10f; browHeight = 42f; break;
                default: sea = new Color(0.3f, 0.7f, 0.92f); land = new Color(0.5f, 0.85f, 0.45f); browTilt = 0f; browHeight = 36f; break;
            }
            float k = Mathf.Clamp01(dt * 3f);
            _body.color = Color.Lerp(_body.color, sea, k);
            foreach (var l in _lands) l.color = Color.Lerp(l.color, land, k);
            SetBrow(_browL.rectTransform, -24f, browHeight, -browTilt, k);
            SetBrow(_browR.rectTransform, 24f, browHeight, browTilt, k);
        }

        static void SetBrow(RectTransform brow, float x, float y, float tilt, float k)
        {
            brow.anchoredPosition = Vector2.Lerp(brow.anchoredPosition, new Vector2(x, y), k);
            brow.localRotation = Quaternion.Slerp(brow.localRotation, Quaternion.Euler(0f, 0f, tilt), k);
        }
    }
}
