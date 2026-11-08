using UnityEngine;
using Core;

namespace LongMemory
{
    public enum Tool { None, Spear, Flute, Basket }

    /// <summary>Idle means free to pick up a default job. Hold means stay here until told otherwise.</summary>
    public enum OrderKind { Idle, Move, Hold, Return, Gather, Attack, Serenade }

    /// <summary>One member of a tribe: a walking genome with a job and perhaps something in hand.</summary>
    public sealed class TribeUnit : MonoBehaviour
    {
        static float BaseSpeed => FireSettings.Instance.WalkSpeed;
        const float TurnRate = 7f;
        const float Scale = 0.85f;
        const float BadgeHeight = 2.4f;
        const float BadgeSizePerDistance = 0.016f;

        public TribeCamp Camp { get; private set; }
        public CreatureRig Rig { get; private set; }
        public Traits Traits { get; private set; }
        public Tool Tool { get; private set; }
        public float Vigor, MaxVigor;
        public float AttackTimer;
        public Vector3 Position { get; private set; }
        public Vector3 Facing = Vector3.forward;

        public OrderKind Order;
        public Vector3 Destination;
        public Browse GatherTarget;
        public TribeUnit Target;
        public TribeCamp TargetCamp;
        public bool Carrying;

        IGround _ground;
        Transform _toolProp, _badge;
        Vector3 _velocity;

        public bool Alive => Vigor > 0f;
        public bool IsPlayers => Camp.IsPlayer;

        public static TribeUnit Spawn(Transform parent, TribeCamp camp, Genome genome, Traits traits, IGround ground, Vector3 at)
        {
            var go = new GameObject(camp.IsPlayer ? "Kin" : camp.Species.Name);
            go.transform.SetParent(parent, false);
            var u = go.AddComponent<TribeUnit>();
            u.Camp = camp;
            u.Traits = traits;
            u._ground = ground;
            u.Position = at;
            u.Facing = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f) * Vector3.forward;
            u.Rig = CreatureRig.Create(go.transform, genome, ground, Scale, at, u.Facing);
            u.MaxVigor = u.Vigor = 40f;
            return u;
        }

        public void GiveTool(Tool tool)
        {
            Tool = tool;
            if (_toolProp != null) Destroy(_toolProp.gameObject);
            _toolProp = null;
            BuildBadge(tool);
            if (tool == Tool.None) return;

            _toolProp = new GameObject(tool.ToString()).transform;
            _toolProp.SetParent(transform, false);
            switch (tool)
            {
                case Tool.Spear:
                    Prop(Mesh3D.Limb(), Palette.Terracotta, Vector3.zero, new Vector3(0.07f, 2f, 0.07f));
                    Prop(Mesh3D.Cone(), Palette.PaleStone, new Vector3(0f, 2f, 0f), new Vector3(0.18f, 0.45f, 0.18f));
                    break;
                case Tool.Flute:
                    Prop(Mesh3D.Limb(), Palette.Sand, Vector3.zero, new Vector3(0.08f, 1.1f, 0.08f));
                    var (gem, paint) = Sculpt.Make("Gem", _toolProp, Mesh3D.Ball(), Materials.Flat, Palette.Accent);
                    gem.At(new Vector3(0f, 1.15f, 0f), Vector3.one * 0.1f);
                    paint.Glow(Palette.Accent);
                    break;
                case Tool.Basket:
                    Prop(Mesh3D.Box(), Palette.Terracotta, new Vector3(0f, 0.18f, 0f), new Vector3(0.6f, 0.36f, 0.6f));
                    Prop(Mesh3D.Box(), Palette.Sand, new Vector3(0f, 0.38f, 0f), new Vector3(0.5f, 0.06f, 0.5f));
                    break;
            }
        }

        /// <summary>A small glowing marker over the head, different in shape and colour for each tool.</summary>
        void BuildBadge(Tool tool)
        {
            if (_badge != null) Destroy(_badge.gameObject);
            _badge = null;
            if (tool == Tool.None) return;

            Mesh mesh = tool == Tool.Spear ? Mesh3D.Cone() : tool == Tool.Flute ? Mesh3D.Ball() : Mesh3D.Box();
            Color color = tool == Tool.Spear ? Palette.Rose : tool == Tool.Flute ? Palette.Accent : Palette.Amber;
            var (go, paint) = Sculpt.Make("ToolBadge", transform, mesh, Materials.Flat, color);
            paint.Glow(color * 0.6f);
            _badge = go.transform;
        }

        /// <summary>Keeps the badge the same size on screen, however far the camera has pulled back.</summary>
        public void SizeBadge(Vector3 eye)
        {
            if (_badge != null) _badge.localScale = Vector3.one * (Vector3.Distance(eye, Position) * BadgeSizePerDistance);
        }

        void Prop(Mesh mesh, Color color, Vector3 pos, Vector3 scale)
        {
            var (go, _) = Sculpt.Make("Prop", _toolProp, mesh, Materials.Flat, color, castShadow: true);
            go.At(pos, scale);
        }

        /// <summary>Walks toward a point, stopping within the given distance. Returns true on arrival.</summary>
        public bool MoveToward(Vector3 point, float stopAt, float speedFactor, float dt)
        {
            Vector3 to = point - Position;
            to.y = 0f;
            float dist = to.magnitude;
            Vector3 desired = dist > stopAt ? to / dist * (BaseSpeed * Traits.Speed * speedFactor) : Vector3.zero;
            _velocity = Vector3.MoveTowards(_velocity, desired, 20f * dt);
            return dist <= stopAt;
        }

        public void Stop(float dt) => _velocity = Vector3.MoveTowards(_velocity, Vector3.zero, 20f * dt);

        public void FaceToward(Vector3 point)
        {
            Vector3 to = point - Position;
            to.y = 0f;
            if (to.sqrMagnitude > 0.01f) Facing = to.normalized;
        }

        /// <summary>Applies queued motion and poses the body. Always runs once per frame.</summary>
        public void Pose(float dt)
        {
            Vector3 p = WorldField.Clamp(Position + _velocity * dt);
            p.y = _ground.Height(p.x, p.z);
            Position = p;
            Vector3 flat = new Vector3(_velocity.x, 0f, _velocity.z);
            if (flat.sqrMagnitude > 0.05f) Facing = Vector3.Slerp(Facing, flat.normalized, 1f - Mathf.Exp(-dt * TurnRate)).normalized;
            Rig.Drive(p, Facing, flat.magnitude, 0f, dt);
            if (_badge != null) _badge.position = p + Vector3.up * BadgeHeight;

            if (_toolProp != null)
            {
                var f = Rig.Sample(Tool == Tool.Basket ? 0.55f : 0.28f);
                bool onBack = Tool == Tool.Basket;
                Vector3 at = onBack ? f.Center + f.Up * f.Radius * 0.9f : f.Center + f.Right * f.Radius * 1.1f - f.Up * f.Radius * 0.2f;
                _toolProp.position = at;
                _toolProp.rotation = onBack ? Quaternion.LookRotation(f.Forward, f.Up) : Quaternion.LookRotation(f.Up, (Vector3.up + f.Forward * 0.25f).normalized);
            }
        }

        public void Nudge(Vector3 offset) => Position += offset;

        public void TakeHit(float amount)
        {
            Vigor -= amount * (1f - Traits.Armor);
            Rig.Flash();
        }

        public void Heal(float amount) => Vigor = Mathf.Min(MaxVigor, Vigor + amount);
    }
}
