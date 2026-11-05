using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.UI;

namespace Gloop
{
    /// <summary>Shared in-game overlay: vitals, memory list, Old Mumu, floating text, and hints.</summary>
    public sealed class Hud : MonoBehaviour
    {
        sealed class Floater
        {
            public Text Label;
            public Vector3 World;
            public float Age, Life;
        }

        readonly List<Floater> _floaters = new List<Floater>();
        RectTransform _vigorFill, _awakeFill, _vitals;
        Text _gloopText, _memoryText, _hintText, _awakeLabel, _generationText;
        GameObject _memoryPanel;
        MumuFace _mumu;
        CameraRig _rig;
        GameSession _session;
        RectTransform _root;
        Spring _gloopPop;
        float _memoryTimer;
        int _shownGloop = -1;

        public MumuFace Mumu => _mumu;

        public void Build(RectTransform canvas, CameraRig rig)
        {
            _rig = rig;
            _root = (RectTransform)transform;
            _root.Stretch();

            var mumuRect = Ui.Rect("Mumu", _root).Place(new Vector2(0f, 1f), new Vector2(24f, -24f), new Vector2(130f, 130f));
            mumuRect.pivot = new Vector2(0.5f, 0.5f);
            mumuRect.anchoredPosition = new Vector2(89f, -89f);
            _mumu = mumuRect.gameObject.AddComponent<MumuFace>();
            _mumu.Build();

            _vitals = Ui.Rect("Vitals", _root).Place(new Vector2(0f, 0f), new Vector2(28f, 28f), new Vector2(520f, 140f));

            var vigorBar = Ui.Bar(_vitals, new Color(0, 0, 0, 0.55f), Palette.Danger, out _vigorFill);
            vigorBar.rectTransform.Place(new Vector2(0f, 0f), new Vector2(0f, 0f), new Vector2(380f, 36f));
            Label(vigorBar.transform, "VIGOR", 18);

            var awakeBar = Ui.Bar(_vitals, new Color(0, 0, 0, 0.55f), Palette.Sun, out _awakeFill);
            awakeBar.rectTransform.Place(new Vector2(0f, 0f), new Vector2(0f, 44f), new Vector2(380f, 28f));
            _awakeLabel = Label(awakeBar.transform, "AWAKENING", 16);

            _gloopText = Ui.Label(_vitals, "0", 44, Palette.Gloop, TextAnchor.MiddleLeft);
            _gloopText.rectTransform.Place(new Vector2(0f, 0f), new Vector2(392f, -6f), new Vector2(180f, 80f));
            _generationText = Ui.Label(_vitals, "", 20, Palette.Cream, TextAnchor.MiddleLeft);
            _generationText.rectTransform.Place(new Vector2(0f, 0f), new Vector2(2f, 78f), new Vector2(520f, 30f));

            var panel = Ui.Panel(_root, new Color(0, 0, 0, 0.45f));
            panel.rectTransform.Place(new Vector2(1f, 1f), new Vector2(-24f, -24f), new Vector2(330f, 220f));
            _memoryPanel = panel.gameObject;
            _memoryText = Ui.Label(panel.transform, "", 22, null, TextAnchor.UpperLeft);
            _memoryText.rectTransform.Stretch(16f);

            _hintText = Ui.Label(_root, "", 24);
            _hintText.rectTransform.Place(new Vector2(0.5f, 0f), new Vector2(0f, 26f), new Vector2(1000f, 80f));
            ShowVitals(false);
        }

        static Text Label(Transform parent, string text, int size)
        {
            var l = Ui.Label(parent, text, size);
            l.rectTransform.Stretch();
            return l;
        }

        public void Attach(GameSession session)
        {
            if (_session != null) _session.Species.Remarked -= OnRemark;
            _session = session;
            _session.Species.Remarked += OnRemark;
            _mumu.Follow(session.Climate);
        }

        void OnRemark(string line) => _mumu.Say(line);

        public void ShowVitals(bool show)
        {
            _vitals.gameObject.SetActive(show);
            _memoryPanel.SetActive(show);
        }

        public void ResetForStage()
        {
            _mumu.Hush();
            _hintText.text = "";
            ShowVitals(false);
        }

        public void SetVigor(float value) => Ui.SetBar(_vigorFill, value);

        public void SetAwakening(float value, string label = "AWAKENING")
        {
            Ui.SetBar(_awakeFill, value);
            _awakeLabel.text = label;
        }

        public void SetHint(string hint) => _hintText.text = hint;

        public void SetCaption(string caption) => _generationText.text = caption;

        /// <summary>Text that pops up in the world and floats off.</summary>
        public void Float(Vector3 world, string text, Color color, int size = 30)
        {
            var label = Ui.Label(_root, text, size, color);
            label.rectTransform.anchorMin = label.rectTransform.anchorMax = Vector2.zero;
            label.rectTransform.pivot = Vector2.one * 0.5f;
            label.rectTransform.sizeDelta = new Vector2(420f, 60f);
            _floaters.Add(new Floater { Label = label, World = world, Life = 0.9f });
        }

        void Update()
        {
            UpdateFloaters();
            if (_session == null || !_vitals.gameObject.activeSelf) return;
            UpdateGloop();
            _memoryTimer -= Time.unscaledDeltaTime;
            if (_memoryTimer <= 0f)
            {
                _memoryTimer = 0.4f;
                RefreshMemory();
            }
        }

        void UpdateGloop()
        {
            if (_shownGloop != _session.Gloop)
            {
                _shownGloop = _session.Gloop;
                _gloopText.text = $"{_shownGloop} <size=22>gloop</size>";
                _gloopPop.Velocity += 2.4f;
            }
            _gloopPop.Update(0f, 300f, 16f, Time.unscaledDeltaTime);
            _gloopText.transform.localScale = Vector3.one * (1f + _gloopPop.Value * 0.5f);
        }

        void RefreshMemory()
        {
            var sb = new StringBuilder("<b>THEY REMEMBER</b>\n");
            foreach (var s in _session.Species.All)
            {
                string hex = ColorUtility.ToHtmlStringRGB(s.Extinct ? new Color(0.45f, 0.45f, 0.5f) : Palette.ForAttitude(s.Attitude));
                string state = s.Extinct ? "extinct" : s.Attitude.ToString().ToLowerInvariant();
                sb.Append("<size=20>").Append(s.Name).Append("</size>  <color=#").Append(hex).Append("><size=17>").Append(state).Append("</size></color>\n");
            }
            _memoryText.text = sb.ToString();
        }

        void UpdateFloaters()
        {
            var cam = _rig.Camera;
            for (int i = _floaters.Count - 1; i >= 0; i--)
            {
                var f = _floaters[i];
                f.Age += Time.unscaledDeltaTime;
                float n = f.Age / f.Life;
                if (n >= 1f)
                {
                    Destroy(f.Label.gameObject);
                    _floaters.RemoveAt(i);
                    continue;
                }
                Vector3 screen = cam.WorldToScreenPoint(f.World);
                var rt = f.Label.rectTransform;
                rt.position = screen + Vector3.up * (Ease.OutCubic(n) * 70f);
                rt.localScale = Vector3.one * Ease.OutBack(Mathf.Min(1f, n * 5f));
                var c = f.Label.color;
                c.a = 1f - Mathf.Clamp01((n - 0.6f) / 0.4f);
                f.Label.color = c;
                // Behind-camera text should simply vanish.
                f.Label.enabled = screen.z > 0f;
            }
        }
    }
}
