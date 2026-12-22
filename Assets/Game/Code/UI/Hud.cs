using System.Collections.Generic;
using Groundwork.Motion;
using UnityEngine;
using UnityEngine.UI;
using Core;

namespace LongMemory
{
    /// <summary>The instrument panels: stage summary, vitals, planet and species readouts, event log.</summary>
    public sealed class Hud : MonoBehaviour
    {
        static InterfaceSettings Settings => InterfaceSettings.Instance;

        sealed class Floater
        {
            public Text Label;
            public Vector3 World;
            public float Age, Life;
        }

        readonly List<Floater> _floaters = new List<Floater>();
        readonly List<string> _log = new List<string>();
        readonly List<(Text name, Text state)> _speciesRows = new List<(Text, Text)>();

        RectTransform _root, _vigorFill, _awakeFill, _strainFill;
        GameObject _summary, _readouts, _logPanel, _hintBack;
        Text _stageIndex, _title, _subtitle, _description, _biomass, _instinct, _mood, _shifts, _logText, _hint, _vigorValue, _awakeValue;
        Text _vigorName, _awakeName, _walletName, _bannerTitle, _bannerSub;
        HudPart _revealed = HudPart.All;
        bool _vitals, _nutrientMode;
        NutrientBag _shownNutrients;
        float _bannerAge = 99f;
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

            var hintBack = Ui.Image(_root, new Color(Palette.Void.r, Palette.Void.g, Palette.Void.b, 0.72f), Ui.Rounded, "HintBack");
            hintBack.rectTransform.Place(new Vector2(0.5f, 0f), new Vector2(0f, 4f), new Vector2(780f, 30f));
            _hint = Ui.Label(_root, "", 17, new Color(0.72f, 0.77f, 0.83f), TextAnchor.MiddleCenter);
            _hint.rectTransform.Place(new Vector2(0.5f, 0f), new Vector2(0f, 6f), new Vector2(1100f, 26f));
            _hintBack = hintBack.gameObject;
            BuildBanner();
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
            _biomass = c.Row("Biomass", out _walletName, "0", Palette.Mint, 20);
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
            _logText = c.Body("", Settings.LogLines, 15);
            _logText.font = Ui.Mono;
        }

        void BuildBanner()
        {
            var holder = Ui.Rect("Banner", _root).Place(new Vector2(0.5f, 0.5f), new Vector2(0f, 170f), new Vector2(1200f, 160f));
            _bannerTitle = Ui.Label(holder, "", 76, Palette.Text, TextAnchor.MiddleCenter);
            _bannerTitle.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0f, 26f), new Vector2(1200f, 100f));
            _bannerSub = Ui.Label(holder, "", 24, Palette.Accent, TextAnchor.MiddleCenter);
            _bannerSub.rectTransform.Place(new Vector2(0.5f, 0.5f), new Vector2(0f, -44f), new Vector2(1200f, 40f));
            holder.gameObject.SetActive(false);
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
            _vitals = show;
            ApplyReveal();
        }

        /// <summary>Which parts of the HUD the player has been introduced to. Stages other than the pool show everything.</summary>
        public HudPart Revealed => _revealed;

        public void SetRevealed(HudPart parts)
        {
            _revealed = parts;
            ApplyReveal();
        }

        /// <summary>Introduces more of the HUD, with a small pop so the eye goes there.</summary>
        public void Reveal(HudPart parts)
        {
            var fresh = parts & ~_revealed;
            if (fresh == HudPart.None) return;
            _revealed |= parts;
            ApplyReveal();
            Sfx.Play(Sound.Sparkle, 0.35f, 1.4f);
            foreach (var go in Group(fresh)) if (go != null) go.AddComponent<UiPop>();
        }

        void ApplyReveal()
        {
            foreach (HudPart part in new[] { HudPart.Summary, HudPart.Vigor, HudPart.Growth, HudPart.Wallet, HudPart.Readouts, HudPart.Log, HudPart.Hint })
            {
                bool on = _vitals && (_revealed & part) != 0;
                foreach (var go in Group(part)) if (go != null) go.SetActive(on);
            }
        }

        IEnumerable<GameObject> Group(HudPart parts)
        {
            if ((parts & HudPart.Summary) != 0) yield return _summary;
            if ((parts & HudPart.Vigor) != 0) { yield return _vigorName.gameObject; yield return _vigorValue.gameObject; yield return _vigorFill.parent.gameObject; }
            if ((parts & HudPart.Growth) != 0) { yield return _awakeName.gameObject; yield return _awakeValue.gameObject; yield return _awakeFill.parent.gameObject; }
            if ((parts & HudPart.Wallet) != 0) { yield return _walletName.gameObject; yield return _biomass.gameObject; }
            if ((parts & HudPart.Readouts) != 0) yield return _readouts;
            if ((parts & HudPart.Log) != 0) yield return _logPanel;
            if ((parts & HudPart.Hint) != 0) yield return _hintBack;
        }

        /// <summary>In the pool the wallet shows nutrients instead of biomass.</summary>
        public void UseNutrients(bool on)
        {
            _nutrientMode = on;
            _walletName.text = on ? "Nutrients" : "Biomass";
            _shownBiomass = -1;
            _shownNutrients = new NutrientBag(-1);
        }

        /// <summary>A large centred title that fades in and out, for growth and other big moments.</summary>
        public void Banner(string title, string subtitle)
        {
            _bannerTitle.text = title;
            _bannerSub.text = subtitle;
            _bannerAge = 0f;
            _bannerTitle.transform.parent.gameObject.SetActive(true);
        }

        void UpdateBanner()
        {
            if (_bannerAge >= Settings.BannerTime) return;
            _bannerAge += Time.unscaledDeltaTime;
            float n = _bannerAge / Settings.BannerTime;
            float a = Mathf.Clamp01(Mathf.Min(n * 6f, (1f - n) * 3f));
            _bannerTitle.color = new Color(Palette.Text.r, Palette.Text.g, Palette.Text.b, a);
            _bannerSub.color = new Color(Palette.Accent.r, Palette.Accent.g, Palette.Accent.b, a);
            _bannerTitle.transform.localScale = Vector3.one * (0.9f + 0.1f * Ease.OutBack(Mathf.Min(1f, n * 4f)) + n * 0.04f);
            if (n >= 1f) _bannerTitle.transform.parent.gameObject.SetActive(false);
        }

        public void ResetForStage()
        {
            _hint.text = "";
            _revealed = HudPart.All;
            UseNutrients(false);
            SetVitalNames("Vigor", "Awakening");
            ShowVitals(false);
        }

        /// <summary>Sets the stage card. index is 1-based.</summary>
        public void SetStage(int index, string title, string description)
        {
            // Only the chapter you are in: no tally of how many lie ahead, so each one arrives unannounced.
            _stageIndex.text = $"EVOLUTION  ·  {index:00}";
            _title.text = title;
            _description.text = description;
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
            if (_log.Count > Settings.LogLines) _log.RemoveAt(0);
            RefreshLog();
        }

        void RefreshLog() => _logText.text = string.Join("\n", _log);

        /// <summary>A small number that lifts off a point in the world.</summary>
        public void Float(Vector3 world, string text, Color color, int size = 22, float life = 0.8f)
        {
            var label = Ui.Label(_root, text, size, color, TextAnchor.MiddleCenter, Ui.Mono);
            label.rectTransform.anchorMin = label.rectTransform.anchorMax = Vector2.zero;
            label.rectTransform.pivot = Vector2.one * 0.5f;
            label.rectTransform.sizeDelta = new Vector2(420f, 40f);
            _floaters.Add(new Floater { Label = label, World = world, Life = life });
        }

        void Update()
        {
            UpdateFloaters();
            UpdateBanner();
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
            if (_nutrientMode)
            {
                var held = _session.Nutrients;
                if (!held.Equals(_shownNutrients))
                {
                    _shownNutrients = held;
                    var pricing = new NutrientPricing(_session);
                    _biomass.text = pricing.WalletText(GeneBill.Empty);
                    _biomassPop.Velocity += 1.2f;
                }
            }
            else if (_shownBiomass != _session.Biomass)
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
            for (int i = 0; i < _speciesRows.Count; i++)
            {
                // Some worlds have fewer species than rows; the spare rows stay empty.
                if (i >= all.Count)
                {
                    _speciesRows[i].name.text = _speciesRows[i].state.text = "";
                    continue;
                }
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

namespace LongMemory
{
    /// <summary>Pieces of the HUD that can be introduced one at a time.</summary>
    [System.Flags]
    public enum HudPart
    {
        None = 0,
        Summary = 1,
        Vigor = 2,
        Growth = 4,
        Wallet = 8,
        Readouts = 16,
        Log = 32,
        Hint = 128,
        All = 255,
    }

    /// <summary>A one-off overshoot pop, for drawing the eye to something that just appeared.</summary>
    public sealed class UiPop : MonoBehaviour
    {
        float _t;
        Vector3 _base;

        void Awake() => _base = transform.localScale == Vector3.zero ? Vector3.one : transform.localScale;

        void Update()
        {
            _t += Time.unscaledDeltaTime / 0.45f;
            transform.localScale = _base * Mathf.LerpUnclamped(0.85f, 1f, Ease.OutBack(_t));
            if (_t < 1f) return;
            transform.localScale = _base;
            Destroy(this);
        }
    }
}
