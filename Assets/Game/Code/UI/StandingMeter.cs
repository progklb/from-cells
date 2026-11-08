using UnityEngine;
using UnityEngine.UI;
using Core;

namespace LongMemory
{
    /// <summary>
    /// A small gauge above the hint bar that answers "is this working?" whenever the player changes how
    /// a species sees them: who it was, their attitude now, how far that attitude is towards the next
    /// warmer one, and the change just made ("+7%"). It fades out when nothing has happened for a while.
    /// </summary>
    public sealed class StandingMeter : MonoBehaviour
    {
        const float Width = 420f;
        /// <summary>Seconds the meter stays up after the last change.</summary>
        static float Linger => InterfaceSettings.Instance.MeterLinger;

        RectTransform _rt;
        CanvasGroup _group;
        Image _panel, _track, _fill, _swatch;
        Text _name, _change, _caption;
        float _shown, _since = 1e6f, _pop, _gauge, _gaugeTarget;
        Color _changeColor;

        public static StandingMeter Create(RectTransform root)
        {
            var rt = Ui.Rect("StandingMeter", root);
            rt.Place(new Vector2(0.5f, 0f), new Vector2(0f, 128f), new Vector2(Width, 74f));
            var m = rt.gameObject.AddComponent<StandingMeter>();
            m._rt = rt;
            m._group = rt.gameObject.AddComponent<CanvasGroup>();
            m._group.blocksRaycasts = false;
            m.Build();
            m.Apply();
            return m;
        }

        void Build()
        {
            _panel = Ui.Panel(_rt);
            _panel.rectTransform.Stretch();
            _swatch = Ui.Image(_rt, Color.white, Ui.Rounded, "Swatch");
            _swatch.rectTransform.Place(new Vector2(0f, 1f), new Vector2(16f, -15f), new Vector2(14f, 14f));
            _name = Ui.Label(_rt, "", 18, Palette.Text, TextAnchor.MiddleLeft);
            _name.rectTransform.Place(new Vector2(0f, 1f), new Vector2(38f, -8f), new Vector2(Width - 140f, 28f));
            _change = Ui.Label(_rt, "", 22, Palette.Mint, TextAnchor.MiddleRight, Ui.Mono);
            _change.rectTransform.Place(new Vector2(1f, 1f), new Vector2(-16f, -8f), new Vector2(110f, 28f));
            _track = Ui.Image(_rt, new Color(0.13f, 0.18f, 0.27f), Ui.Rounded, "Track");
            _track.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0f, -40f), new Vector2(Width - 32f, 8f));
            _fill = Ui.Image(_track.transform, Palette.Mint, Ui.Rounded, "Fill");
            _caption = Ui.Label(_rt, "", 14, Palette.Dim, TextAnchor.MiddleLeft);
            _caption.rectTransform.Place(new Vector2(0f, 1f), new Vector2(16f, -52f), new Vector2(Width - 32f, 18f));
        }

        /// <summary>Shows what just happened between the player and this species. before is its kinship before the change.</summary>
        public void Show(Species s, float before)
        {
            float share = Species.BandShare(before, s.Kinship);
            bool warmer = share >= 0f;
            var was = Species.AttitudeAt(before);
            var now = s.Attitude;

            _swatch.color = s.Genome.Primary;
            _name.text = $"{s.Name}  <color=#{Hex(Palette.Dim)}>·</color>  <color=#{Hex(Tint(now))}>{Name(now)}</color>";
            int percent = Mathf.Max(1, Mathf.RoundToInt(Mathf.Abs(share) * 100f));
            _changeColor = warmer ? Palette.Mint : Palette.Rose;
            _change.text = (warmer ? "+" : "−") + percent + "%";
            _fill.color = Tint(now);

            // Crossing into a new attitude is the moment worth marking.
            if (now != was)
                _caption.text = now > was ? $"Now {Name(now)} towards your line." : $"Now {Name(now)}. They will remember.";
            else if (s.Next.HasValue)
                _caption.text = $"{Mathf.RoundToInt(s.BandProgress * 100f)}% of the way to {Name(s.Next.Value)}";
            else
                _caption.text = "Allied with your line.";

            _gaugeTarget = s.BandProgress;
            // A new attitude starts its own gauge from the bottom.
            if (now != was) _gauge = now > was ? 0f : 1f;
            _since = 0f;
            _pop = 1f;
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            _since += dt;
            _shown = Mathf.MoveTowards(_shown, _since < Linger ? 1f : 0f, dt * (_since < Linger ? 6f : 1.5f));
            _pop = Mathf.MoveTowards(_pop, 0f, dt * 2.5f);
            _gauge = Mathf.Lerp(_gauge, _gaugeTarget, 1f - Mathf.Exp(-dt * 8f));
            var fill = _fill.rectTransform;
            fill.anchorMin = Vector2.zero;
            fill.anchorMax = new Vector2(Mathf.Clamp(_gauge, 0.04f, 1f), 1f);
            fill.offsetMin = fill.offsetMax = Vector2.zero;
            _change.transform.localScale = Vector3.one * (1f + _pop * 0.35f);
            Apply();
        }

        // A canvas group fades everything together, rich-text colours included.
        void Apply()
        {
            _group.alpha = _shown;
            _change.color = _changeColor;
        }

        public static string Name(Attitude a) => a.ToString().ToLowerInvariant();

        public static Color Tint(Attitude a)
        {
            switch (a)
            {
                case Attitude.Vendetta: return Palette.Rose;
                case Attitude.Grudge: return Color.Lerp(Palette.Rose, Palette.Amber, 0.4f);
                case Attitude.Wary: return Palette.Amber;
                default: return Palette.Mint;
            }
        }

        static string Hex(Color c) => ColorUtility.ToHtmlStringRGB(c);
    }
}
