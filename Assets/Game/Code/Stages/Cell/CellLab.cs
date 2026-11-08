using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using Core;

namespace LongMemory
{
    /// <summary>
    /// The pool's editor surface: a big wobbling preview of your cell.
    /// Choose a part from the palette, click on the membrane to place it, right-click to remove.
    /// </summary>
    public sealed class CellLab : MonoBehaviour
    {
        static readonly Vector3 Spot = new Vector3(0f, -5000f, 0f);
        const float PreviewScale = 3.3f;

        GameContext _ctx;
        EvolutionLab _lab;
        LabScreen _screen;
        CellBody _preview;
        Bursts _bursts;
        Transform _ghost;
        System.Action _onDone;
        int _capacity;

        public static CellLab Open(Transform parent, GameContext ctx, Bursts bursts, int capacity, System.Action onDone)
        {
            var go = new GameObject("CellLab");
            go.transform.SetParent(parent, false);
            var lab = go.AddComponent<CellLab>();
            lab._ctx = ctx;
            lab._bursts = bursts;
            lab._onDone = onDone;
            lab._capacity = capacity;
            lab.Build();
            return lab;
        }

        void Build()
        {
            var lineage = _ctx.Session.Lineage;
            _lab = new EvolutionLab(_ctx.Session, new NutrientPricing(_ctx.Session), _capacity, lineage.Knows);
            transform.position = Spot;
            transform.localScale = Vector3.one * PreviewScale;
            _preview = CellBody.Create(transform, _ctx.Session.Player, false);
            // Parts are placed against the unbent shape, so the preview holds still.
            _preview.Flexible = false;
            _lab.Changed += OnChanged;

            _ctx.Hud.ShowVitals(false);
            _screen = LabScreen.Create(_ctx.UiRoot, _lab, "The Pool", "Select a gene, click the membrane to attach it  ·  right-click a part to remove it", i => i.CellName);
            _screen.transform.SetAsFirstSibling();
            _screen.Done += Close;

            var (ghost, paint) = Sculpt.Make("Ghost", transform, Mesh2D.Glow(), Materials.Cell, new Color(1f, 0.9f, 0.4f, 0.8f));
            paint.Wobble(0f);
            _ghost = ghost.transform;
            _ghost.localScale = Vector3.one * 0.25f;
            _ghost.gameObject.SetActive(false);

            _ctx.Rig.Orthographic(8f);
            _ctx.Rig.Pose(Spot + new Vector3(0f, 0f, -50f), Quaternion.identity);
            Sfx.Play(Sound.Levelup, 0.5f);
        }

        void OnChanged()
        {
            _preview.Rebuild(_ctx.Session.Player, false);
            _preview.Jelly.Punch(0.8f);
        }

        void Update()
        {
            var mouse = Mouse.current;
            if (mouse == null) return;

            Vector2 screen = mouse.position.ReadValue();
            Vector2 world = _ctx.Rig.Camera.ScreenToWorldPoint(screen);
            Vector2 local = transform.InverseTransformPoint(world);
            _preview.Animate(Time.deltaTime, 0.35f, (world - (Vector2)transform.position).normalized);

            bool overUi = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
            bool overBody = !overUi && local.magnitude < 2.6f;
            bool hasPick = _screen.Selected.HasValue;
            _ghost.gameObject.SetActive(hasPick && overBody);
            if (!overBody) return;

            float along = _preview.AlongFromPoint(local, out float side);
            if (hasPick)
            {
                Vector2 rim = _preview.RimPoint(along, side);
                _ghost.localPosition = new Vector3(rim.x, rim.y, -0.2f);
                if (mouse.leftButton.wasPressedThisFrame) Place(along, rim);
            }
            if (mouse.rightButton.wasPressedThisFrame) RemoveNearest(along, side);
        }

        void Place(float along, Vector2 rim)
        {
            var kind = _screen.Selected.Value;
            bool axial = along < 0.08f || along > 0.92f || kind == PartKind.Toxin || kind == PartKind.Lure || kind == PartKind.Jet;
            float snapped = axial && along < 0.08f ? 0f : axial && along > 0.92f ? 1f : along;
            var gene = new PartGene(kind, snapped, axial ? 1f : 0f, 1f, !axial);
            if (_lab.TryAdd(gene))
            {
                Sfx.Play(Sound.Place);
                _bursts.Emit(transform.TransformPoint(rim), 12, Palette.Mint, 6f, 0.3f, 0.5f);
                _ctx.Rig.Shake(0.12f);
                if (!_lab.CanAfford(kind)) _screen.ClearSelection();
            }
            else Sfx.Play(Sound.Fail);
        }

        void RemoveNearest(float along, float side)
        {
            var parts = _lab.Genome.Parts;
            int best = -1;
            float bestD = 0.16f;
            for (int i = 0; i < parts.Count; i++)
            {
                float d = Mathf.Abs(parts[i].Along - along);
                if (d < bestD)
                {
                    bestD = d;
                    best = i;
                }
            }
            if (best < 0) return;
            _lab.RemoveAt(best);
            Sfx.Play(Sound.Remove);
            _ctx.Rig.Shake(0.08f);
        }

        void Close()
        {
            Metamorphosis.EnsureMouth(_ctx.Session.Player);
            _lab.Changed -= OnChanged;
            Destroy(_screen.gameObject);
            Destroy(gameObject);
            _onDone?.Invoke();
        }
    }
}
