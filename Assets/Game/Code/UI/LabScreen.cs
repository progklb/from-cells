using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Core;

namespace LongMemory
{
    /// <summary>
    /// The genome editor's panels: gene list, pigments, body shaping, live traits.
    /// It shows the same lab in every stage; the placement surface is supplied by the stage.
    /// </summary>
    public sealed class LabScreen : MonoBehaviour
    {
        readonly Dictionary<PartKind, (Image border, Text name, Text cost)> _rows = new Dictionary<PartKind, (Image, Text, Text)>();
        EvolutionLab _lab;
        Func<PartInfo, string> _naming;
        Text _title, _walletName, _biomassText, _bill, _speed, _bite, _thorns, _armor, _sight, _charm, _venom, _frost, _heat, _diet, _genes;
        bool _pigmentAccent, _hideUnknown;

        public PartKind? Selected { get; private set; }

        public event Action Done;

        /// <summary>Creates the screen as a child of the given root.</summary>
        /// <param name="hideUnknown">Leave undiscovered genes out entirely, rather than showing a clue to each.</param>
        public static LabScreen Create(RectTransform root, EvolutionLab lab, string title, string tip, Func<PartInfo, string> naming, bool hideUnknown = false)
        {
            var rt = Ui.Rect("LabScreen", root).Stretch();
            var s = rt.gameObject.AddComponent<LabScreen>();
            s._lab = lab;
            s._naming = naming;
            s._hideUnknown = hideUnknown;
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
            var hint = Ui.Label(transform, tip, 17, Palette.Dim, TextAnchor.MiddleCenter);
            hint.rectTransform.Place(new Vector2(0.5f, 0f), new Vector2(0f, 14f), new Vector2(1100f, 28f));
            BuildGeneList(title);
            BuildSidebar();
        }

        void BuildGeneList(string title)
        {
            var panel = Ui.Panel(transform);
            panel.raycastTarget = true;
            panel.rectTransform.Place(new Vector2(0f, 0.5f), new Vector2(16f, 0f), new Vector2(430f, 1040f));
            var c = new Column(panel.transform, 398f);
            c.Heading("GENOME EDITOR", 15, Palette.Accent);
            _title = c.Heading(title, 34);
            _biomassText = c.Row(_lab.Pricing.WalletLabel, out _walletName, "", Palette.Mint, 20);
            _bill = c.Row("Changes cost", "", Palette.Amber, 18);
            c.Section("Genes");
            foreach (var kind in PartCatalog.All)
            {
                if (_hideUnknown && !_lab.IsKnown(kind)) continue;
                PartKind k = kind;
                var button = c.Button("", () => Select(k), 68f);
                var rt = button.transform;
                var name = button.GetComponentInChildren<Text>();
                name.alignment = TextAnchor.UpperLeft;
                name.rectTransform.Stretch(10f);
                var cost = Ui.Label(rt, "", 18, Palette.Mint, TextAnchor.UpperRight, Ui.Mono);
                cost.rectTransform.Stretch(10f);
                _rows[kind] = (button.transform.GetChild(0).GetComponent<Image>(), name, cost);
            }
        }

        void BuildSidebar()
        {
            var panel = Ui.Panel(transform);
            panel.raycastTarget = true;
            panel.rectTransform.Place(new Vector2(1f, 0.5f), new Vector2(-16f, 0f), new Vector2(350f, 1040f));
            var c = new Column(panel.transform, 318f);
            c.Section("Traits");
            _speed = c.Row("Speed");
            _bite = c.Row("Bite");
            _thorns = c.Row("Thorns");
            _armor = c.Row("Armor");
            _sight = c.Row("Sight");
            _charm = c.Row("Charm");
            _venom = c.Row("Venom");
            _frost = c.Row("Frost tolerance");
            _heat = c.Row("Heat tolerance");
            _diet = c.Row("Diet");
            _genes = c.Row("Genes");

            c.Section("Pigment (alternates body / accent)");
            float top = c.Used;
            for (int i = 0; i < Palette.Paints.Length; i++)
            {
                Color color = Palette.Paints[i];
                var swatch = Ui.Image(panel.transform, color, Ui.Rounded, "Swatch");
                swatch.raycastTarget = true;
                var b = swatch.gameObject.AddComponent<Button>();
                b.transition = Selectable.Transition.None;
                b.onClick.AddListener(() => { Sfx.Play(Sound.UiClick); PaintWith(color); });
                swatch.gameObject.AddComponent<UiHover>();
                swatch.rectTransform.Place(new Vector2(0f, 1f), new Vector2(16f + (i % 4) * 80f, -top - (i / 4) * 52f), new Vector2(72f, 44f));
            }
            c.Gap(112f);

            c.Section($"Shape ({_lab.Pricing.ReshapeText})");
            c.Button("Elongate", () => _lab.Stretch(0.15f));
            c.Button("Shorten", () => _lab.Stretch(-0.15f));
            c.Button("Thicken", () => _lab.Fatten(0.1f));
            c.Button("Thin", () => _lab.Fatten(-0.1f));

            var undo = Ui.Button(panel.transform, "Undo all changes", () => _lab.Revert(), 18);
            ((RectTransform)undo.transform).Place(new Vector2(0.5f, 0f), new Vector2(0f, 90f), new Vector2(318f, 44f));

            var done = Ui.Button(panel.transform, "Commit genome", Commit, 24, Palette.Mint);
            ((RectTransform)done.transform).Place(new Vector2(0.5f, 0f), new Vector2(0f, 16f), new Vector2(318f, 64f));
            done.transform.GetChild(0).GetComponent<Image>().color = Palette.Mint;
        }

        /// <summary>Pays for the changes and closes. Until now every edit was only a preview.</summary>
        void Commit()
        {
            _lab.Commit();
            Done?.Invoke();
        }

        void Select(PartKind kind)
        {
            if (!_lab.IsKnown(kind))
            {
                Sfx.Play(Sound.Fail, 0.5f);
                return;
            }
            Selected = Selected == kind ? (PartKind?)null : kind;
            Refresh();
        }

        /// <summary>Renames the editor, as when the body grows into a new size while it is open.</summary>
        public void SetTitle(string title) => _title.text = title;

        public void ClearSelection()
        {
            Selected = null;
            Refresh();
        }

        void PaintWith(Color c)
        {
            if (_pigmentAccent) _lab.Paint(_lab.Genome.Primary, c);
            else _lab.Paint(c, _lab.Genome.Secondary);
            _pigmentAccent = !_pigmentAccent;
        }

        void Refresh()
        {
            var bill = _lab.Bill;
            foreach (var kind in PartCatalog.All)
            {
                var info = PartCatalog.Info(kind);
                if (!_rows.TryGetValue(kind, out var row)) continue;
                var (border, name, cost) = row;
                if (!_lab.IsKnown(kind))
                {
                    // Undiscovered genes show only a clue, never their name or stats.
                    border.color = new Color(Palette.Hairline.r, Palette.Hairline.g, Palette.Hairline.b, 0.45f);
                    name.text = $"<color=#{Hex(Palette.Dim)}>Undiscovered</color>\n<size=15><color=#{Hex(Palette.Dim)}><i>{info.Clue}</i></color></size>";
                    cost.text = "";
                    continue;
                }
                bool afford = _lab.CanAfford(kind) && !_lab.IsFull;
                border.color = Selected == kind ? Palette.Accent : Palette.Hairline;
                name.text = $"<color=#{Hex(afford ? Palette.Text : Palette.Dim)}>{_naming(info)}</color>\n<size=15><color=#{Hex(Palette.Dim)}>{info.Blurb}</color></size>";
                cost.text = _lab.Pricing.PriceText(kind, bill);
                cost.color = afford ? Palette.Mint : Palette.Rose;
            }

            var t = _lab.Genome.ComputeTraits();
            _speed.text = Whole(t.Speed * 50f);
            _bite.text = Whole(t.Bite);
            _thorns.text = Whole(t.Thorns);
            _armor.text = Whole(t.Armor * 100f) + "%";
            _sight.text = Whole(t.Sight * 50f);
            _charm.text = Whole(t.Charm * 100f);
            _venom.text = Whole(t.Venom);
            _frost.text = Whole(t.FrostGuard * 100f) + "%";
            _heat.text = Whole(t.HeatGuard * 100f) + "%";
            _diet.text = t.EatsPlants && t.EatsMeat ? "omnivore" : t.EatsPlants ? "plants" : t.EatsMeat ? "meat" : "none";
            _diet.color = !t.EatsPlants && !t.EatsMeat ? Palette.Rose : Palette.Text;
            _genes.text = $"{_lab.Genome.Parts.Count} / {_lab.Capacity}";
            // The wallet shows what will be left once the changes are paid for.
            _biomassText.text = _lab.Pricing.WalletText(bill);
            _bill.text = bill.IsEmpty ? "nothing yet" : _lab.Pricing.BillText(bill);
            _walletName.text = bill.IsEmpty ? _lab.Pricing.WalletLabel : "Left after commit";
        }

        static string Whole(float v) => Mathf.RoundToInt(v).ToString();
        static string Hex(Color c) => ColorUtility.ToHtmlStringRGB(c);
    }
}
