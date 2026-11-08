using UnityEngine;
using UnityEngine.InputSystem;
using Core;

namespace LongMemory
{
    public interface ICellBrain
    {
        CellIntent Think(Organism self, PoolWorld world, float dt);
    }

    /// <summary>WASD or held mouse button, whichever is more convenient.</summary>
    public sealed class PlayerCellBrain : ICellBrain
    {
        readonly Camera _camera;
        public PlayerCellBrain(Camera camera) => _camera = camera;

        public CellIntent Think(Organism self, PoolWorld world, float dt)
        {
            var i = new CellIntent();
            var kb = Keyboard.current;
            if (kb != null)
            {
                float x = (kb.dKey.isPressed || kb.rightArrowKey.isPressed ? 1f : 0f) - (kb.aKey.isPressed || kb.leftArrowKey.isPressed ? 1f : 0f);
                float y = (kb.wKey.isPressed || kb.upArrowKey.isPressed ? 1f : 0f) - (kb.sKey.isPressed || kb.downArrowKey.isPressed ? 1f : 0f);
                i.Move = new Vector2(x, y);
                i.Dash = kb.leftShiftKey.wasPressedThisFrame || kb.rightShiftKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame;
            }

            var mouse = Mouse.current;
            if (mouse != null)
            {
                Vector2 world2 = _camera.ScreenToWorldPoint(mouse.position.ReadValue());
                Vector2 toMouse = world2 - self.Position;
                i.Look = toMouse.normalized;
                if (mouse.leftButton.isPressed && toMouse.sqrMagnitude > 0.2f && !Ui.PointerOverUi) i.Move = toMouse.normalized;
            }
            return i;
        }
    }

    /// <summary>
    /// Wild cell behaviour. Reads the species' memory of the player, so the same
    /// species that ignored you at the start may hunt you on sight by the end.
    /// </summary>
    public sealed class WildCellBrain : ICellBrain
    {
        const float ScanInterval = 0.35f;
        static float BaseSight => PoolSettings.Instance.WildSight;
        /// <summary>Hunters with no quarrel with you only notice easy prey that gets close.</summary>
        static float UnprovokedSight => PoolSettings.Instance.UnprovokedSight;

        Organism _target;
        Food _forage;
        Vector2 _threat, _wander;
        float _scan, _wanderTimer;
        bool _fleeing;

        public CellIntent Think(Organism self, PoolWorld world, float dt)
        {
            _scan -= dt;
            if (_scan <= 0f)
            {
                _scan = ScanInterval * Random.Range(0.8f, 1.2f);
                Scan(self, world);
            }

            var i = new CellIntent();
            Vector2 p = self.Position;

            if (_fleeing)
            {
                i.Move = (p - _threat).normalized;
                i.Look = -i.Move;
                i.Dash = self.Vigor < self.MaxVigor * 0.5f && Random.value < dt * 0.6f;
            }
            else if (_target != null && self.Calm <= 0f)
            {
                Vector2 to = _target.Position - p;
                i.Move = to.normalized;
                i.Look = i.Move;
                i.Dash = to.magnitude < 5f * world.Scale && Random.value < dt * 0.5f;
            }
            else if (_forage != null)
            {
                i.Move = (_forage.Position - p).normalized * 0.75f;
                i.Look = i.Move;
            }
            else
            {
                _wanderTimer -= dt;
                if (_wanderTimer <= 0f)
                {
                    _wanderTimer = Random.Range(1.2f, 3.5f);
                    _wander = Random.insideUnitCircle.normalized * 0.5f;
                }
                i.Move = _wander;
                i.Look = _wander.normalized;
            }

            // Allies drift back towards the player when idle.
            if (self.Species.IsAlly && _target == null && world.Player != null)
            {
                Vector2 toPlayer = world.Player.Position - p;
                if (toPlayer.magnitude > 5f * world.Scale) i.Move = toPlayer.normalized;
            }
            return i;
        }

        void Scan(Organism self, PoolWorld world)
        {
            float sight = BaseSight * self.Traits.Sight * world.Scale;
            bool armed = self.Traits.Bite > 0f || self.Traits.Thorns > 0f;
            _fleeing = false;
            _target = null;
            float best = float.MaxValue;

            foreach (var other in world.Organisms)
            {
                if (other == self || other == null) continue;
                float d = Vector2.Distance(self.Position, other.Position);
                if (d > sight) continue;

                if (other.IsPlayer)
                {
                    bool grudge = self.Species.Attitude <= Attitude.Grudge;
                    bool wants = grudge || (other.Radius < self.Radius && d < sight * UnprovokedSight);
                    if (self.Species.IsHostile && armed && self.Traits.EatsMeat && self.Calm <= 0f && wants && d < best)
                    {
                        best = d;
                        _target = other;
                    }
                    else if (self.Species.IsHostile && !self.Traits.EatsMeat && d < sight * 0.5f)
                    {
                        _fleeing = true;
                        _threat = other.Position;
                    }
                    continue;
                }

                if (other.Species == self.Species) continue;

                // Allies help out by going for whoever is hostile towards the player.
                if (self.Species.IsAlly && other.Species.IsHostile && self.Traits.Bite > 0f && d < best)
                {
                    best = d;
                    _target = other;
                }
                else if (self.Species.Niche == Niche.Grazer && other.Species.Niche == Niche.Hunter && d < sight * 0.55f)
                {
                    _fleeing = true;
                    _threat = other.Position;
                }
                else if (self.Species.Niche == Niche.Hunter && other.Radius < self.Radius * 0.95f && d < best)
                {
                    best = d;
                    _target = other;
                }
            }

            // Everyone gives the stinging bells a wide berth.
            var jelly = world.NearestJelly(self.Position, sight * 0.45f);
            if (jelly != null && _target == null)
            {
                _fleeing = true;
                _threat = jelly.Position;
            }

            _forage = _target == null && !_fleeing ? world.NearestFood(self, sight * 0.8f) : null;
        }
    }
}

namespace LongMemory
{
    /// <summary>For cutscenes: a cell that does nothing at all.</summary>
    public sealed class StillBrain : ICellBrain
    {
        public CellIntent Think(Organism self, PoolWorld world, float dt) => new CellIntent { Look = self.Forward };
    }

    /// <summary>A scripted predator: chases one prey, then eats what it leaves.</summary>
    public sealed class StalkerBrain : ICellBrain
    {
        readonly Organism _prey;

        public StalkerBrain(Organism prey) => _prey = prey;

        public CellIntent Think(Organism self, PoolWorld world, float dt)
        {
            var i = new CellIntent();
            if (_prey != null)
            {
                Vector2 to = _prey.Position - self.Position;
                i.Move = to.normalized;
                i.Look = i.Move;
                i.Dash = to.magnitude < 6f * world.Scale && Random.value < dt * 1.5f;
                return i;
            }
            var food = world.NearestFood(self, 14f * world.Scale);
            if (food != null) i.Move = (food.Position - self.Position).normalized * 0.6f;
            i.Look = i.Move.sqrMagnitude > 0.01f ? i.Move : self.Forward;
            return i;
        }
    }

    /// <summary>A scripted grazer: drifts, and bolts too late when the predator closes in.</summary>
    public sealed class GrazingPreyBrain : ICellBrain
    {
        readonly Organism _hunter;
        Vector2 _wander;
        float _turn;

        public GrazingPreyBrain(Organism hunter) => _hunter = hunter;

        public CellIntent Think(Organism self, PoolWorld world, float dt)
        {
            var i = new CellIntent();
            _turn -= dt;
            if (_turn <= 0f)
            {
                _turn = Random.Range(1f, 2f);
                _wander = Random.insideUnitCircle.normalized * 0.35f;
            }
            i.Move = _wander;
            if (_hunter != null)
            {
                Vector2 away = self.Position - _hunter.Position;
                if (away.magnitude < 7f * world.Scale) i.Move = away.normalized * 0.55f;
            }
            i.Look = i.Move.sqrMagnitude > 0.001f ? i.Move.normalized : self.Forward;
            return i;
        }
    }
}
