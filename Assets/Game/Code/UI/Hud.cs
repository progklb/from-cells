using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace LongMemory
{
    /// <summary>The instrument panels: stage summary, vitals, planet and species readouts, event log.</summary>
    public sealed class Hud : MonoBehaviour
    {
        const int LogLines = 6;
        static readonly string[] StageTabs = { "1  Pool", "2  Shore", "3  Fire" };

        sealed class Floater
        {
            public Text Label;
            public Vector3 World;
            public float Age, Life;
        }

        readonly List<Floater> _floaters = new List<Floater>();
        readonly List<string> _log = new List<string>();
        readonly List<(Text name, Text state)> _speciesRows = new List<(Text, Text)>();
        readonly List<(Image fill, Image border, Text label)> _tabs = new List<(Image, Image, Text)>();

        RectTransform _root, _vigorFill, _awakeFill, _strainFill;
        GameObject _summary, _readouts, _logPanel, _tabStrip, _hintBack;
        Text _stageIndex, _title, _subtitle, _description, _biomass, _instinct, _mood, _shifts, _logText, _hint, _vigorValue, _awakeValue;
        Text _vigorName, _awakeName;
        CameraRig _rig;
        GameSession _session;
        Spring _biomassPop;
        float _readoutTimer;
        int _shownBiomass = -1;

        public void Build(RectTransform canvas, CameraRig rig)
        {
            _rig = rig;
            _root = (RectTransform)transform;
            _root.Stretch();
            BuildSummary();
            BuildReadouts();
            BuildLog();
            BuildTabs();

            var hintBack = Ui.Image(_root, new Color(Palette.Void.r, Palette.Void.g, Palette.Void.b, 0.72f), Ui.Rounded, "HintBack");
            hintBack.rectTransform.Place(new Vector2(0.5f, 0f), new Vector2(0f, 4f), new Vector2(780f, 30f));
            _hint = Ui.Label(_root, "", 17, new Color(0.72f, 0.77f, 0.83f), TextAnchor.MiddleCenter);
            _hint.rectTransform.Place(new Vector2(0.5f, 0f), new Vector2(0f, 6f), new Vector2(1100f, 26f));
            _hintBack = hintBack.gameObject;
            ShowVitals(false);
        }

        void BuildSummary()
        {
            var panel = Ui.Panel(_root);
            panel.rectTransform.Place(new Vector2(0f, 1f), new Vector2(16f, -16f), new Vector2(460f, 390f));
            _summary = panel.gameObject;
            var c = new Column(panel.transform, 428f);
            _stageIndex = c.Heading("", 15, Palette.Accent);
            _title = c.Heading("", 36);
            _subtitle = c.Heading("", 19, Palette.Accent);
            _description = c.Body("", 4);
            c.Section("Vitals");
            _vigorValue = c.Row("Vigor", out _vigorName);
            _vigorFill = c.Gauge(Palette.Mint);
            _awakeValue = c.Row("Awakening", out _awakeName);
            _awakeFill = c.Gauge(Palette.Amber);
            _biomass = c.Row("Biomass", "0", Palette.Mint, 20);
        }

        void BuildReadouts()
        {
            var panel = Ui.Panel(_root);
            panel.rectTransform.Place(new Vector2(1f, 1f), new Vector2(-16f, -16f), new Vector2(350f, 340f));
            _readouts = panel.gameObject;
            var c = new Column(panel.transform, 318f);
            c.Section("Planet");
            _mood = c.Row("Mood");
            _shifts = c.Row("Climate shifts");
            c.Row("Strain");
            _strainFill = c.Gauge(Palette.Rose);
            _instinct = c.Row("Lineage instinct");
            c.Section("They remember");
            for (int i = 0; i < 5; i++)
            {
                var value = c.Row("", out Text rowName);
                _speciesRows.Add((rowName, value));
            }
        }

        void BuildLog()
        {
            var panel = Ui.Panel(_root);
            panel.rectTransform.Place(new Vector2(1f, 0f), new Vector2(-16f, 16f), new Vector2(560f, 208f));
            _logPanel = panel.gameObject;
            var c = new Column(panel.transform, 528f, 10f);
            c.Section("Event log");
            _logText = c.Body("", LogLines, 15);
            _logText.font = Ui.Mono;
        }

        void BuildTabs()
        {
            var strip = Ui.Rect("Tabs", _root).Place(new Vector2(0.5f, 0f), new Vector2(0f, 38f), new Vector2(570f, 36f));
            _tabStrip = strip.gameObject;
            for (int i = 0; i < StageTabs.Length; i++)
            {
                var bg = Ui.Panel(strip, new Color(0.055f, 0.08f, 0.135f, 0.92f));
                bg.rectTransform.Place(new Vector2(0f, 0f), new Vector2(i * 192f, 0f), new Vector2(184f, 36f));
                var label = Ui.Label(bg.transform, StageTabs[i], 18, Palette.Dim, TextAnchor.MiddleCenter);
                label.rectTransform.Stretch();
                _tabs.Add((bg, bg.transform.GetChild(0).GetComponent<Image>(), label));
            }
        }

        public void Attach(GameSession session)
        {
            if (_session != null) _session.Species.Remarked -= Log;
            _session = session;
            _session.Species.Remarked += Log;
            _log.Clear();
            RefreshLog();
        }

        public void ShowVitals(bool show)
        {
            _summary.SetActive(show);
            _readouts.SetActive(show);
            _logPanel.SetActive(show);
            _tabStrip.SetActive(show);
            _hintBack.SetActive(show);
        }

        public void ResetForStage()
        {
            _hint.text = "";
            ShowVitals(false);
        }

        /// <summary>Sets the stage card. index is 1-based.</summary>
        public void SetStage(int index, string title, string description)
        {
            _stageIndex.text = $"EVOLUTION  ·  {index:00} / {StageTabs.Length:00}";
            _title.text = title;
            _description.text = description;
            for (int i = 0; i < _tabs.Count; i++)
            {
                bool active = i == index - 1;
                _tabs[i].border.color = active ? Palette.Accent : Palette.Hairline;
                _tabs[i].label.color = active ? Palette.Accent : Palette.Dim;
            }
        }

        public void SetVigor(float value)
        {
            Ui.SetBar(_vigorFill, value);
            _vigorFill.GetComponent<Image>().color = value < 0.3f ? Palette.Rose : Palette.Mint;
            _vigorValue.text = $"{Mathf.RoundToInt(Mathf.Clamp01(value) * 100f)}%";
        }

        public void SetAwakening(float value)
        {
            Ui.SetBar(_awakeFill, value);
            _awakeValue.text = $"{Mathf.RoundToInt(Mathf.Clamp01(value) * 100f)}%";
        }

        public void SetVitalNames(string vigor, string awakening)
        {
            _vigorName.text = vigor;
            _awakeName.text = awakening;
        }

        public void SetHint(string hint) => _hint.text = hint;

        public void SetCaption(string caption) => _subtitle.text = caption;

        /// <summary>Appends a timestamped line to the event log.</summary>
        public void Log(string line)
        {
            _log.Add($"<color=#{ColorUtility.ToHtmlStringRGB(Palette.Dim)}>{Time.timeSinceLevelLoad.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture),6}s</color>  {line}");
            if (_log.Count > LogLines) _log.RemoveAt(0);
            RefreshLog();
        }

        void RefreshLog() => _logText.text = string.Join("\n", _log);

        /// <summary>A small number that lifts off a point in the world.</summary>
        public void Float(Vector3 world, string text, Color color, int size = 22)
        {
            var label = Ui.Label(_root, text, size, color, TextAnchor.MiddleCenter, Ui.Mono);
            label.rectTransform.anchorMin = label.rectTransform.anchorMax = Vector2.zero;
            label.rectTransform.pivot = Vector2.one * 0.5f;
            label.rectTransform.sizeDelta = new Vector2(420f, 40f);
            _floaters.Add(new Floater { Label = label, World = world, Life = 0.8f });
        }

        void Update()
        {
            UpdateFloaters();
            if (_session == null || !_summary.activeSelf) return;
            UpdateBiomass();
            _readoutTimer -= Time.unscaledDeltaTime;
            if (_readoutTimer <= 0f)
            {
                _readoutTimer = 0.3f;
                RefreshReadouts();
            }
        }

        void UpdateBiomass()
        {
            if (_shownBiomass != _session.Biomass)
            {
                _shownBiomass = _session.Biomass;
                _biomass.text = _shownBiomass.ToString();
                _biomassPop.Velocity += 1.2f;
            }
            _biomassPop.Update(0f, 300f, 18f, Time.unscaledDeltaTime);
            _biomass.transform.localScale = Vector3.one * (1f + _biomassPop.Value * 0.3f);
        }

        void RefreshReadouts()
        {
            var climate = _session.Climate;
            _mood.text = climate.Current.ToString().ToUpperInvariant();
            _mood.color = Palette.ForMood(climate.Current);
            _shifts.text = climate.Shifts.ToString();
            Ui.SetBar(_strainFill, climate.Strain);
            _instinct.text = _session.Lineage.Instinct.ToString();

            var all = _session.Species.All;
            for (int i = 0; i < _speciesRows.Count && i < all.Count; i++)
            {
                var s = all[i];
                _speciesRows[i].name.text = s.Name;
                _speciesRows[i].state.text = s.Extinct ? "extinct" : s.Attitude.ToString().ToLowerInvariant();
                _speciesRows[i].state.color = s.Extinct ? new Color(0.35f, 0.38f, 0.44f) : Palette.ForAttitude(s.Attitude);
            }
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
                rt.position = screen + Vector3.up * (Ease.OutCubic(n) * 46f);
                rt.localScale = Vector3.one * Ease.OutBack(Mathf.Min(1f, n * 6f));
                var c = f.Label.color;
                c.a = 1f - Mathf.Clamp01((n - 0.55f) / 0.45f);
                f.Label.color = c;
                f.Label.enabled = screen.z > 0f;
            }
        }
    }
}
