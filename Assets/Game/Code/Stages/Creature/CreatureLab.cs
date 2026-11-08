using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using Core;

namespace LongMemory
{
    /// <summary>
    /// The land editor. Your animal walks on an endless grid while you work on it, so every
    /// change is judged in motion. Click to attach, right-click to remove, scroll to sculpt girth.
    /// </summary>
    public sealed class CreatureLab : MonoBehaviour
    {
        const float SpotZ = 6000f;
        const float WalkSpeed = 1.5f;
        const float RemoveReach = 0.14f;

        GameContext _ctx;
        EvolutionLab _lab;
        LabScreen _screen;
        CreatureRig _rig;
        Bursts _bursts;
        Transform _ghost;
        IGround _floor;
        Vector3 _pos;
        float _yaw = 215f, _pitch = 14f, _distance = 7f;
        System.Action _onDone;

        public static CreatureLab Open(Transform parent, GameContext ctx, Bursts bursts, string title, System.Action onDone)
        {
            var go = new GameObject("CreatureLab");
            go.transform.SetParent(parent, false);
            var lab = go.AddComponent<CreatureLab>();
            lab._ctx = ctx;
            lab._bursts = bursts;
            lab._onDone = onDone;
            lab.Build(title);
            return lab;
        }

        void Build(string title)
        {
            _lab = new EvolutionLab(_ctx.Session, knows: _ctx.Session.Lineage.Knows);
            _lab.Changed += OnChanged;
            _floor = new FlatGround(0f);
            _pos = new Vector3(0f, 0f, SpotZ);
            _rig = CreatureRig.Create(transform, _ctx.Session.Player, _floor, 1.3f, _pos, Vector3.forward);

            var grid = Scenery.BuildVoid(transform, -0.02f);
            grid.position = new Vector3(0f, -0.02f, SpotZ);

            _ctx.Hud.ShowVitals(false);
            _screen = LabScreen.Create(_ctx.UiRoot, _lab, title, "Select a gene, click the body to attach it  ·  right-click removes  ·  scroll sculpts girth  ·  hold RMB and drag to orbit", i => i.CreatureName, hideUnknown: true);
            _screen.transform.SetAsFirstSibling();
            _screen.Done += Close;

            var (ghost, _) = Sculpt.Make("Ghost", transform, Mesh3D.Ball(), Materials.Flat, Palette.Accent);
            ghost.GetComponent<MeshRenderer>().SetPropertyBlock(GlowBlock(Palette.Accent));
            ghost.transform.localScale = Vector3.one * 0.12f;
            _ghost = ghost.transform;
            _ghost.gameObject.SetActive(false);

            _ctx.Rig.Perspective(38f);
            Sfx.Play(Sound.Levelup, 0.4f);
        }

        static MaterialPropertyBlock GlowBlock(Color c)
        {
            var b = new MaterialPropertyBlock();
            b.SetColor("_Glow", c);
            return b;
        }

        void OnChanged()
        {
            _rig.Rebuild(_ctx.Session.Player, _floor, 1.3f, _pos, Vector3.forward);
            _rig.Punch(1.6f);
        }

        void Update()
        {
            float dt = Time.deltaTime;
            _pos += Vector3.forward * (WalkSpeed * dt);
            _rig.Drive(_pos, Vector3.forward, WalkSpeed, 0f, dt);
            HandleCamera();
            HandlePicking();
        }

        void HandleCamera()
        {
            var mouse = Mouse.current;
            if (mouse != null)
            {
                if (mouse.rightButton.isPressed)
                {
                    Vector2 d = mouse.delta.ReadValue();
                    _yaw += d.x * 0.3f;
                    _pitch = Mathf.Clamp(_pitch - d.y * 0.2f, -5f, 70f);
                }
            }
            var mid = _rig.Sample(0.5f).Center;
            Quaternion rot = Quaternion.Euler(_pitch, _yaw, 0f);
            _ctx.Rig.Pose(mid - rot * Vector3.forward * _distance, rot);
        }

        void HandlePicking()
        {
            var mouse = Mouse.current;
            if (mouse == null) return;
            Ray ray = _ctx.Rig.Camera.ScreenPointToRay(mouse.position.ReadValue());
            bool overUi = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
            bool hit = _rig.Pick(ray, out float along, out float side, out float lift, out Vector3 point) && !overUi;
            bool hasPick = _screen.Selected.HasValue;
            _ghost.gameObject.SetActive(hit && hasPick);
            if (!hit) return;
            _ghost.position = point;

            float scroll = mouse.scroll.ReadValue().y;
            if (Mathf.Abs(scroll) > 0.01f)
            {
                _lab.FattenAt(along, Mathf.Sign(scroll) * 0.06f);
                Sfx.Play(Sound.UiClick, 0.5f);
            }

            if (hasPick && mouse.leftButton.wasPressedThisFrame) Place(along, lift, point);
            if (mouse.rightButton.wasPressedThisFrame) RemoveNearest(along);
        }

        /// <summary>Attaches the selected gene at a body coordinate. Public so that it can be tested.</summary>
        public void Place(float along, float lift, Vector3 point)
        {
            var kind = _screen.Selected.Value;
            bool end = along < 0.06f || along > 0.94f;
            bool dorsal = kind == PartKind.Toxin || kind == PartKind.Lure || lift > 0.85f;
            float snapped = end ? (along < 0.5f ? 0f : 1f) : along;
            var gene = new PartGene(kind, snapped, lift, 1f, !end && !dorsal);
            if (_lab.TryAdd(gene))
            {
                Sfx.Play(Sound.Place);
                _bursts.Emit(point, 12, Palette.Accent, 3f, 0.1f, 0.5f, planar: false);
                _ctx.Rig.Shake(0.06f);
                if (!_lab.CanAfford(kind)) _screen.ClearSelection();
            }
            else Sfx.Play(Sound.Fail);
        }

        void RemoveNearest(float along)
        {
            var parts = _lab.Genome.Parts;
            int best = -1;
            float bestD = RemoveReach;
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
