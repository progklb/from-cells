using System;
using System.Collections.Generic;
using Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace LongMemory
{
    /// <summary>
    /// The genome editor, opened in place in the tide. The world holds still, the camera closes in on the
    /// body where it is, and the player places parts on it directly: left click to attach the chosen gene,
    /// right click to take a part off. Nutrients pay for parts and for growing to the next size, which gives
    /// the body room for more genes. A field guide entry describes the creature as it is being made, and
    /// leaving with changes not yet committed asks whether to keep them.
    /// </summary>
    public sealed class TideLab : MonoBehaviour
    {
        static JourneySettings Tuning => JourneySettings.Instance;

        GameContext _ctx;
        EvolutionLab _lab;
        LabScreen _screen;
        Wanderer _player;
        SizeLadder _ladder;
        IsoCamera _camera;
        Bursts _bursts;
        Transform _ghost;
        Text _growTitle, _growCost, _entry, _askBill;
        Button _growButton;
        GameObject _ask;
        Action _refit;
        Action _onDone;
        bool _closed;

        public static TideLab Open(Transform parent, GameContext ctx, Wanderer player, SizeLadder ladder, IsoCamera camera, Bursts bursts,
            ICollection<PartKind> fresh, Action refit, Action onDone)
        {
            var go = new GameObject("TideLab");
            go.transform.SetParent(parent, false);
            var lab = go.AddComponent<TideLab>();
            lab._ctx = ctx;
            lab._player = player;
            lab._ladder = ladder;
            lab._camera = camera;
            lab._bursts = bursts;
            lab._refit = refit;
            lab._onDone = onDone;
            lab.Build(fresh);
            return lab;
        }

        void Build(ICollection<PartKind> fresh)
        {
            var session = _ctx.Session;
            _lab = new EvolutionLab(session, new NutrientPricing(session), _ladder.Current.GeneRoom, session.Lineage.Knows);
            _lab.Changed += OnChanged;

            _ctx.Hud.ShowVitals(false);
            _ctx.Hud.SetHint("");
            _screen = LabScreen.Create(_ctx.UiRoot, _lab, _ladder.Current.Title,
                "Select a gene, click the body to attach it  ·  right-click a part to remove it  ·  Tab or Esc to leave",
                i => _ladder.Current.Jointed ? i.CreatureName : i.CellName,
                blurb: i => string.IsNullOrEmpty(i.TideBlurb) ? i.Blurb : i.TideBlurb,
                clue: _ => "Found in old husks, or left by creatures that carry it.",
                fresh: fresh);
            _screen.transform.SetAsFirstSibling();
            _screen.Done += Close;
            BuildGrowPanel();
            BuildEntry();

            var (ghost, paint) = Sculpt.Make("Ghost", transform, Mesh3D.Ball(), Materials.Creature, Palette.Amber);
            paint.Glow(Palette.Amber);
            _ghost = ghost.transform;
            _ghost.gameObject.SetActive(false);

            // Turn the body side on to the camera, so both flanks and the back are in view.
            _player.Face(Flat(_ctx.Rig.Camera.transform.right));
            Sfx.Play(Sound.Levelup, 0.5f);
            RefreshGrow();
            RefreshEntry();
        }

        // ---- Panels ------------------------------------------------------------------------------

        /// <summary>The growth panel: what the next size is, what it costs, and the button that buys it.</summary>
        void BuildGrowPanel()
        {
            var panel = Ui.Panel(_screen.transform);
            panel.raycastTarget = true;
            panel.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0f, -16f), new Vector2(560f, 128f));
            var heading = Ui.Label(panel.transform, "GROWTH", 15, Palette.Accent);
            heading.rectTransform.Place(new Vector2(0f, 1f), new Vector2(16f, -12f), new Vector2(300f, 22f));
            _growTitle = Ui.Label(panel.transform, "", 22, Palette.Text);
            _growTitle.rectTransform.Place(new Vector2(0f, 1f), new Vector2(16f, -38f), new Vector2(330f, 30f));
            _growCost = Ui.Label(panel.transform, "", 18, Palette.Mint, TextAnchor.UpperLeft, Ui.Mono);
            _growCost.rectTransform.Place(new Vector2(0f, 1f), new Vector2(16f, -74f), new Vector2(330f, 44f));
            _growButton = Ui.Button(panel.transform, "Grow", Grow, 22, Palette.Mint);
            ((RectTransform)_growButton.transform).Place(new Vector2(1f, 0.5f), new Vector2(-16f, 0f), new Vector2(170f, 64f));
        }

        /// <summary>The field guide's entry for the creature, at the foot of the screen between the panels.</summary>
        void BuildEntry()
        {
            var panel = Ui.Panel(_screen.transform);
            panel.raycastTarget = true;
            panel.rectTransform.Place(new Vector2(0.5f, 0f), new Vector2(40f, 52f), new Vector2(1060f, 176f));
            var heading = Ui.Label(panel.transform, "FIELD GUIDE", 15, Palette.Accent);
            heading.rectTransform.Place(new Vector2(0f, 1f), new Vector2(18f, -12f), new Vector2(300f, 22f));
            _entry = Ui.Label(panel.transform, "", 18, Ui.Theme.Body);
            _entry.rectTransform.Place(new Vector2(0f, 1f), new Vector2(18f, -38f), new Vector2(1024f, 130f));
        }

        void RefreshEntry() => _entry.text = FieldEntry.Describe(_lab.Genome, _ladder.Current, Tuning.LegsToWalk);

        void RefreshGrow()
        {
            var next = _ladder.Next;
            if (next == null)
            {
                _growTitle.text = $"{_ladder.Current.Title}: fully grown";
                _growCost.text = "";
                _growButton.gameObject.SetActive(false);
                return;
            }
            _growTitle.text = $"{_ladder.Current.Title}  →  {next.Title}";
            _growCost.text = $"{next.GrowCost.ToRichText(_ctx.Session.Nutrients, names: false)}\n<size=15><color=#{Hex(Palette.Dim)}>room for {next.GeneRoom} genes{(next.Jointed && !_ladder.Current.Jointed ? ", jointed" : "")}</color></size>";
            bool afford = CanGrow();
            _growButton.interactable = afford;
            _growButton.GetComponentInChildren<Text>().color = afford ? Palette.Mint : Palette.Dim;
        }

        /// <summary>Growing is paid at once, so it must leave enough to pay for the changes already made.</summary>
        bool CanGrow()
        {
            var session = _ctx.Session;
            if (!_ladder.CanGrow(session.Nutrients)) return false;
            var held = session.Nutrients;
            session.Nutrients = held - _ladder.Next.GrowCost;
            bool ok = _lab.Pricing.CanPay(_lab.Bill);
            session.Nutrients = held;
            return ok;
        }

        void Grow()
        {
            if (!CanGrow())
            {
                Sfx.Play(Sound.Fail);
                return;
            }
            var held = _ctx.Session.Nutrients;
            _ladder.Grow(ref held);
            _ctx.Session.Nutrients = held;
            _lab.Resize(_ladder.Current.GeneRoom);
            _screen.SetTitle(_ladder.Current.Title);
            _player.Face(Flat(_ctx.Rig.Camera.transform.right));
        }

        void OnChanged()
        {
            Metamorphosis.EnsureMouth(_ctx.Session.Player);
            var old = _player.Wear(_ctx.Session.Player);
            if (old != null) Destroy(old.gameObject);
            _refit?.Invoke();
            _player.Body.Punch(0.6f);
            RefreshGrow();
            RefreshEntry();
        }

        // ---- Leaving -----------------------------------------------------------------------------

        /// <summary>Leaving with nothing changed just closes. Otherwise it asks whether to keep the changes.</summary>
        void Leave()
        {
            if (_lab.IsEdited) Ask();
            else Close();
        }

        void Ask()
        {
            if (_ask != null) return;
            _ghost.gameObject.SetActive(false);
            var shade = Ui.Image(_ctx.UiRoot, new Color(0f, 0f, 0f, 0.45f), null, "Ask");
            shade.raycastTarget = true;
            shade.rectTransform.Stretch();
            _ask = shade.gameObject;
            var panel = Ui.Panel(shade.transform);
            panel.raycastTarget = true;
            panel.rectTransform.Place(new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(560f, 250f));
            var heading = Ui.Label(panel.transform, "UNCOMMITTED CHANGES", 15, Palette.Amber);
            heading.rectTransform.Place(new Vector2(0f, 1f), new Vector2(22f, -18f), new Vector2(500f, 22f));
            var title = Ui.Label(panel.transform, "Keep the changes to your genome?", 26, Palette.Text);
            title.rectTransform.Place(new Vector2(0f, 1f), new Vector2(22f, -46f), new Vector2(520f, 36f));
            var bill = _lab.Bill;
            _askBill = Ui.Label(panel.transform, bill.IsEmpty ? "They cost nothing." : $"They cost {_lab.Pricing.BillText(bill)}.", 18, Ui.Theme.Body);
            _askBill.rectTransform.Place(new Vector2(0f, 1f), new Vector2(22f, -92f), new Vector2(520f, 30f));

            var keep = Ui.Button(panel.transform, "Commit", Commit, 22, Palette.Mint);
            ((RectTransform)keep.transform).Place(new Vector2(0f, 0f), new Vector2(22f, 22f), new Vector2(160f, 58f));
            keep.transform.GetChild(0).GetComponent<Image>().color = Palette.Mint;
            var discard = Ui.Button(panel.transform, "Discard", Discard, 22, Palette.Rose);
            ((RectTransform)discard.transform).Place(new Vector2(0.5f, 0f), new Vector2(0f, 22f), new Vector2(160f, 58f));
            var stay = Ui.Button(panel.transform, "Keep editing", Stay, 20);
            ((RectTransform)stay.transform).Place(new Vector2(1f, 0f), new Vector2(-22f, 22f), new Vector2(160f, 58f));
            var keys = Ui.Label(panel.transform, "Enter: commit  ·  Esc: keep editing", 14, Palette.Dim, TextAnchor.UpperCenter);
            keys.rectTransform.Place(new Vector2(0.5f, 0f), new Vector2(0f, 92f), new Vector2(520f, 20f));
            Sfx.Play(Sound.Note, 0.5f);
        }

        void Commit()
        {
            _lab.Commit();
            Close();
        }

        /// <summary>Puts the body back as it was. Growth already paid for stays.</summary>
        void Discard()
        {
            _lab.Revert();
            Close();
        }

        void Stay()
        {
            if (_ask != null) Destroy(_ask);
            _ask = null;
        }

        void Close()
        {
            if (_closed) return;
            _closed = true;
            if (_ask != null) Destroy(_ask);
            _lab.Changed -= OnChanged;
            Metamorphosis.EnsureMouth(_ctx.Session.Player);
            var old = _player.Wear(_ctx.Session.Player);
            if (old != null) Destroy(old.gameObject);
            _refit?.Invoke();
            if (_screen != null) Destroy(_screen.gameObject);
            Destroy(gameObject);
            _ctx.Hud.ShowVitals(true);
            _onDone?.Invoke();
        }

        // ---- Placing -----------------------------------------------------------------------------

        void Update()
        {
            if (_closed) return;
            float dt = Time.unscaledDeltaTime;
            _player.Idle(dt);
            _camera.Frame(dt, _player.Centre, _player.Size * Tuning.EditorView, 8f);
            RefreshGrow();

            var kb = Keyboard.current;
            if (_ask != null)
            {
                if (kb == null) return;
                if (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame || kb.tabKey.wasPressedThisFrame) Commit();
                else if (kb.escapeKey.wasPressedThisFrame) Stay();
                return;
            }
            if (kb != null && (kb.tabKey.wasPressedThisFrame || kb.escapeKey.wasPressedThisFrame))
            {
                Leave();
                return;
            }

            var mouse = Mouse.current;
            if (mouse == null) return;
            var body = _player.Body;
            Vector3 local = default;
            bool overBody = !Ui.PointerOverUi && Pick(mouse, body, out local);
            bool hasPick = _screen.Selected.HasValue;
            _ghost.gameObject.SetActive(hasPick && overBody);
            if (!overBody) return;

            var (along, lift, side) = body.Locate(local);
            if (hasPick)
            {
                var kind = _screen.Selected.Value;
                var gene = GeneFor(kind, along, lift);
                var (at, _) = body.Surface(gene.Along, gene.Lift, gene.Mirrored ? side : 0);
                _ghost.position = body.transform.TransformPoint(at);
                _ghost.localScale = Vector3.one * _player.Size * 0.04f * (1f + Mathf.Sin(Time.unscaledTime * 8f) * 0.15f);
                if (mouse.leftButton.wasPressedThisFrame) Place(gene, _ghost.position);
            }
            if (mouse.rightButton.wasPressedThisFrame) RemoveNearest(along, lift);
        }

        /// <summary>Where the pointer meets the body, in the body's own space, if it is on or near it.</summary>
        bool Pick(Mouse mouse, ITideBody body, out Vector3 local)
        {
            local = default;
            var ray = _ctx.Rig.Camera.ScreenPointToRay(mouse.position.ReadValue());
            var plane = new Plane(Vector3.up, body.transform.position + Vector3.up * _player.Size * body.PickHeight);
            if (!plane.Raycast(ray, out float d)) return false;
            local = body.transform.InverseTransformPoint(ray.GetPoint(d));
            float along = Mathf.Clamp01(0.5f - local.z);
            return Mathf.Abs(local.z) < 0.62f && Mathf.Abs(local.x) < body.HalfWidth(along) + 0.15f;
        }

        /// <summary>
        /// Reads a click as a gene. The nose and tail take one part on the midline; paired parts grow on both
        /// flanks; single parts elsewhere sit on the back.
        /// </summary>
        static PartGene GeneFor(PartKind kind, float along, float lift)
        {
            bool paired = PartCatalog.Info(kind).Paired;
            bool end = along < 0.08f || along > 0.92f;
            if (end && !paired) return new PartGene(kind, along < 0.5f ? 0f : 1f, 0f, 1f, false);
            if (!paired) return new PartGene(kind, along, 1f, 1f, false);
            return new PartGene(kind, Mathf.Clamp(along, 0.08f, 0.92f), lift, 1f, true);
        }

        void Place(PartGene gene, Vector3 at)
        {
            if (_lab.TryAdd(gene))
            {
                Sfx.Play(Sound.Place);
                _bursts.Emit(at, 12, Palette.Mint, _player.Size * 0.8f, _player.Size * 0.05f, 0.5f, false);
                if (!_lab.CanAfford(gene.Kind)) _screen.ClearSelection();
            }
            else Sfx.Play(Sound.Fail);
        }

        void RemoveNearest(float along, float lift)
        {
            var parts = _lab.Genome.Parts;
            int best = -1;
            float bestD = 0.16f;
            for (int i = 0; i < parts.Count; i++)
            {
                float d = Mathf.Abs(parts[i].Along - along) + Mathf.Abs(parts[i].Lift - lift) * 0.05f;
                if (d < bestD) { bestD = d; best = i; }
            }
            if (best < 0) return;
            _lab.RemoveAt(best);
            Sfx.Play(Sound.Remove);
        }

        static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);
        static string Hex(Color c) => ColorUtility.ToHtmlStringRGB(c);
    }
}
