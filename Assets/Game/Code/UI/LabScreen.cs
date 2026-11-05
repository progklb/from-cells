using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.UI;

namespace Gloop
{
    /// <summary>
    /// The genome editor's chrome: part palette, paints, body shaping, live stats.
    /// It shows the same lab in every stage; the placement surface is supplied by the stage.
    /// </summary>
    public sealed class LabScreen : MonoBehaviour
    {
        readonly Dictionary<PartKind, Image> _buttons = new Dictionary<PartKind, Image>();
        readonly Dictionary<PartKind, Text> _labels = new Dictionary<PartKind, Text>();
        EvolutionLab _lab;
        Func<PartInfo, string> _naming;
        Text _gloopText, _statsText, _tipText;
        Spring _gloopPop;
        int _shownGloop = -1;
        bool _paintSecondary;

        public PartKind? Selected { get; private set; }

        public event Action Done;

        /// <summary>Creates the screen as a child of the given root.</summary>
        public static LabScreen Create(RectTransform root, EvolutionLab lab, string title, string tip, Func<PartInfo, string> naming)
        {
            var rt = Ui.Rect("LabScreen", root).Stretch();
            var s = rt.gameObject.AddComponent<LabScreen>();
            s._lab = lab;
            s._naming = naming;
            s.Build(title, tip);
            lab.Changed += s.Refresh;
            s.Refresh();
            return s;
        }

        void OnDestroy()
        {
            if (_lab != null) _lab.Changed -= Refresh;
        }

        void Build(string title, string tip)
        {
            var heading = Ui.Label(transform, title, 54, Palette.Sun);
            heading.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0f, -20f), new Vector2(900f, 70f));

            _gloopText = Ui.Label(transform, "", 42, Palette.Gloop);
            _gloopText.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0f, -88f), new Vector2(500f, 60f));

            _tipText = Ui.Label(transform, tip, 24);
            _tipText.rectTransform.Place(new Vector2(0.5f, 0f), new Vector2(0f, 26f), new Vector2(1000f, 80f));

            BuildPalette();
            BuildSidebar();
        }

        void BuildPalette()
        {
            var panel = Ui.Panel(transform, new Color(0.03f, 0.03f, 0.08f, 0.7f));
            panel.rectTransform.Place(new Vector2(0f, 0.5f), new Vector2(20f, 0f), new Vector2(350f, 930f));
            float y = -16f;
            foreach (var kind in PartCatalog.All)
            {
                var info = PartCatalog.Info(kind);
                PartKind k = kind;
                var button = Ui.Button(panel.transform, "", new Color(0.2f, 0.22f, 0.32f), () => Select(k));
                var rt = (RectTransform)button.transform;
                rt.Place(new Vector2(0.5f, 1f), new Vector2(0f, y), new Vector2(322f, 82f));
                _buttons[kind] = button.GetComponent<Image>();
                var label = button.GetComponentInChildren<Text>();
                label.alignment = TextAnchor.MiddleLeft;
                label.fontSize = 22;
                label.rectTransform.Stretch(12f);
                _labels[kind] = label;
                y -= 90f;
            }
        }

        void BuildSidebar()
        {
            var panel = Ui.Panel(transform, new Color(0.03f, 0.03f, 0.08f, 0.7f));
            panel.rectTransform.Place(new Vector2(1f, 0.5f), new Vector2(-20f, 0f), new Vector2(340f, 930f));

            _statsText = Ui.Label(panel.transform, "", 23, null, TextAnchor.UpperLeft);
            _statsText.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0f, -16f), new Vector2(304f, 340f));

            var paintLabel = Ui.Label(panel.transform, "PAINT  (click twice for accent)", 18);
            paintLabel.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0f, -384f), new Vector2(320f, 30f));
            for (int i = 0; i < Palette.Paints.Length; i++)
            {
                Color c = Palette.Paints[i];
                var b = Ui.Button(panel.transform, "", c, () => PaintWith(c));
                float x = -114f + (i % 4) * 76f;
                float row = i / 4;
                ((RectTransform)b.transform).Place(new Vector2(0.5f, 1f), new Vector2(x, -420f - row * 70f), new Vector2(62f, 62f));
                ((RectTransform)b.transform).pivot = new Vector2(0.5f, 1f);
            }

            var shape = Ui.Label(panel.transform, $"SHAPE  ({EvolutionLab.ReshapeCost} gloop)", 18);
            shape.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0f, -570f), new Vector2(320f, 30f));
            Shape(panel, "Longer", -78f, -606f, () => _lab.Stretch(0.15f));
            Shape(panel, "Shorter", 78f, -606f, () => _lab.Stretch(-0.15f));
            Shape(panel, "Plumper", -78f, -668f, () => _lab.Fatten(0.1f));
            Shape(panel, "Slimmer", 78f, -668f, () => _lab.Fatten(-0.1f));

            var done = Ui.Button(panel.transform, "HATCH!", new Color(0.3f, 0.75f, 0.42f), () => Done?.Invoke(), 40);
            ((RectTransform)done.transform).Place(new Vector2(0.5f, 0f), new Vector2(0f, 24f), new Vector2(300f, 120f));
        }

        void Shape(Image panel, string text, float x, float y, Action act)
        {
            var b = Ui.Button(panel.transform, text, new Color(0.25f, 0.3f, 0.42f), act, 22);
            var rt = (RectTransform)b.transform;
            rt.Place(new Vector2(0.5f, 1f), new Vector2(x, y), new Vector2(148f, 54f));
            rt.pivot = new Vector2(0.5f, 1f);
        }

        void Select(PartKind kind)
        {
            Selected = Selected == kind ? (PartKind?)null : kind;
            Refresh();
        }

        public void ClearSelection()
        {
            Selected = null;
            Refresh();
        }

        void PaintWith(Color c)
        {
            if (_paintSecondary) _lab.Paint(_lab.Genome.Primary, c);
            else _lab.Paint(c, _lab.Genome.Secondary);
            _paintSecondary = !_paintSecondary;
        }

        void Refresh()
        {
            foreach (var kind in PartCatalog.All)
            {
                var info = PartCatalog.Info(kind);
                bool afford = _lab.CanAfford(kind) && !_lab.IsFull;
                _buttons[kind].color = Selected == kind ? new Color(0.95f, 0.65f, 0.22f) : afford ? new Color(0.2f, 0.24f, 0.36f) : new Color(0.14f, 0.13f, 0.18f);
                string costColor = afford ? "#9dff80" : "#ff7a7a";
                _labels[kind].text = $"<b>{_naming(info)}</b>  <color={costColor}>{info.Cost}</color>\n<size=16>{info.Blurb}</size>";
            }
            _statsText.text = DescribeTraits();
        }

        string DescribeTraits()
        {
            var t = _lab.Genome.ComputeTraits();
            var sb = new StringBuilder("<b>THIS BODY</b>\n<size=20>");
            Stat(sb, "Speed", t.Speed * 50f);
            Stat(sb, "Bite", t.Bite);
            Stat(sb, "Thorns", t.Thorns);
            Stat(sb, "Armor", t.Armor * 100f);
            Stat(sb, "Sight", t.Sight * 50f);
            Stat(sb, "Charm", t.Charm * 100f);
            Stat(sb, "Venom", t.Venom);
            Stat(sb, "Frost guard", t.FrostGuard * 100f);
            Stat(sb, "Heat guard", t.HeatGuard * 100f);
            sb.Append("\nEats: ").Append(t.EatsPlants ? "plants " : "").Append(t.EatsMeat ? "meat" : "").Append(!t.EatsPlants && !t.EatsMeat ? "NOTHING (uh oh)" : "");
            sb.Append($"\nGenes: {_lab.Genome.Parts.Count}/{Genome.MaxParts}</size>");
            return sb.ToString();
        }

        static void Stat(StringBuilder sb, string name, float v) => sb.Append(name).Append(": <b>").Append(Mathf.RoundToInt(v)).Append("</b>\n");

        void Update()
        {
            if (_shownGloop != _lab.Gloop)
            {
                _shownGloop = _lab.Gloop;
                _gloopText.text = $"{_shownGloop} gloop to spend";
                _gloopPop.Velocity += 2f;
            }
            _gloopPop.Update(0f, 300f, 16f, Time.unscaledDeltaTime);
            _gloopText.transform.localScale = Vector3.one * (1f + _gloopPop.Value * 0.4f);
        }
    }
}
