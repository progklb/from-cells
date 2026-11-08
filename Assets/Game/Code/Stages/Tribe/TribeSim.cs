using System;
using System.Collections.Generic;
using UnityEngine;
using Core;

namespace LongMemory
{
    /// <summary>The tribal age's rules: gathering, raids, serenades, and how a rivalry finally ends.</summary>
    public sealed class TribeSim
    {
        public static int FoodPerBasket => FireSettings.Instance.FoodPerBasket;
        public static int FoodPerHands => FireSettings.Instance.FoodPerHands;
        static float AttackRange => FireSettings.Instance.AttackRange;
        static float AttackCooldown => FireSettings.Instance.AttackCooldown;
        static float AggroRange => FireSettings.Instance.AggroRange;
        static float DefendRange => FireSettings.Instance.DefendRange;
        static float SerenadeRange => FireSettings.Instance.SerenadeRange;
        static float SerenadeRate => FireSettings.Instance.SerenadeRate;
        static float SiegeDamage => FireSettings.Instance.SiegeDamage;
        static float FireHeal => FireSettings.Instance.FireHeal;
        static float ClimateDrain => FireSettings.Instance.ClimateDrain;
        const float SeparationPush = 5f;
        static float CampOrderRadius => FireSettings.Instance.CampOrderRadius;
        static float HomeArrival => FireSettings.Instance.HomeArrival;
        static int GiftFood => FireSettings.Instance.GiftFood;

        readonly List<TribeUnit> _all = new List<TribeUnit>();
        readonly List<TribeCamp> _rivals = new List<TribeCamp>();
        readonly List<Browse> _browse = new List<Browse>();
        readonly GameSession _session;
        readonly Hud _hud;
        readonly CameraRig _rig;
        readonly Bursts _bursts;
        readonly Transform _unitRoot;
        readonly WorldField _field;

        public TribeCamp Home { get; }
        public int Food;
        public IReadOnlyList<TribeUnit> Units => _all;
        public IReadOnlyList<TribeCamp> Rivals => _rivals;
        public IReadOnlyList<Browse> Browse => _browse;

        /// <summary>Raised when your camp falls.</summary>
        public event Action HomeFell;
        /// <summary>Raised when a rival camp reaches an ending, one way or another.</summary>
        public event Action<TribeCamp> RivalResolved;

        public TribeSim(GameSession session, WorldField field, TribeCamp home, Hud hud, CameraRig rig, Bursts bursts, Transform unitRoot)
        {
            _session = session;
            _field = field;
            Home = home;
            _hud = hud;
            _rig = rig;
            _bursts = bursts;
            _unitRoot = unitRoot;
        }

        public void AddRival(TribeCamp camp) => _rivals.Add(camp);
        public void AddBrowse(Browse b) => _browse.Add(b);
        public bool AllResolved => _rivals.TrueForAll(c => c.State != CampState.Active);

        public TribeUnit SpawnUnit(TribeCamp camp, Genome genome, Traits traits)
        {
            var c = UnityEngine.Random.insideUnitCircle.normalized * UnityEngine.Random.Range(6f, 9f);
            Vector3 at = camp.Position + new Vector3(c.x, 0f, c.y);
            var u = TribeUnit.Spawn(_unitRoot, camp, genome, traits, _field, at);
            camp.Units.Add(u);
            _all.Add(u);
            return u;
        }

        // ---- Orders ---------------------------------------------------------------------

        /// <summary>Context command for a group: what happens depends on what's there and what they hold.</summary>
        public void Command(IEnumerable<TribeUnit> group, Vector3 point)
        {
            TribeCamp camp = CampNear(point);
            bool toFire = camp == null && Flat(Home.Position, point) < CampOrderRadius;
            Browse bush = camp == null && !toFire ? BrowseNear(point) : null;
            foreach (var u in group)
            {
                if (u == null || !u.Alive) continue;
                u.Target = null;
                u.TargetCamp = null;
                u.GatherTarget = null;
                if (toFire) u.Order = OrderKind.Return;
                else if (camp != null)
                {
                    u.TargetCamp = camp;
                    u.Order = u.Tool == Tool.Flute ? OrderKind.Serenade : OrderKind.Attack;
                }
                else if (bush != null)
                {
                    u.GatherTarget = bush;
                    u.Order = OrderKind.Gather;
                }
                else
                {
                    u.Destination = point;
                    u.Order = OrderKind.Move;
                }
            }
        }

        TribeCamp CampNear(Vector3 point)
        {
            foreach (var c in _rivals)
                if (c.State == CampState.Active && Flat(c.Position, point) < CampOrderRadius) return c;
            return null;
        }

        /// <summary>How many of your kin are currently assigned to a camp, for the panel.</summary>
        public (int flutes, int fighters) Committed(TribeCamp camp)
        {
            int flutes = 0, fighters = 0;
            foreach (var u in Home.Units)
            {
                if (u.TargetCamp != camp) continue;
                if (u.Order == OrderKind.Serenade) flutes++;
                else if (u.Order == OrderKind.Attack) fighters++;
            }
            return (flutes, fighters);
        }

        /// <summary>How many of your kin hold a given tool. Tool.None counts empty hands.</summary>
        public int Holding(Tool tool)
        {
            int count = 0;
            foreach (var u in Home.Units) if (u.Tool == tool) count++;
            return count;
        }

        Browse BrowseNear(Vector3 point)
        {
            Browse best = null;
            float bestD = 6f;
            foreach (var b in _browse)
            {
                float d = Flat(b.Position, point);
                if (d < bestD)
                {
                    bestD = d;
                    best = b;
                }
            }
            return best;
        }

        // ---- Simulation -----------------------------------------------------------------

        public void Tick(float dt)
        {
            var climate = _session.Climate;
            float regrow = 1f + climate.Lushness * 1.5f - climate.Frost * 0.7f - climate.Scorch * 0.6f;
            foreach (var b in _browse) b.Tick(dt, regrow);

            for (int i = 0; i < _all.Count; i++)
            {
                var u = _all[i];
                u.AttackTimer -= dt;
                if (u.IsPlayers) ThinkKin(u, dt);
                else ThinkRival(u, dt);
                ApplyClimate(u, dt);
                u.Pose(dt);
            }
            Separate(dt);
            foreach (var c in _rivals) TickCamp(c, dt);
            Reap();
            CheckHome();
        }

        void ThinkKin(TribeUnit u, float dt)
        {
            float slow = SlowFor(u);
            // A fighter with nothing to do looks after anything hostile close by.
            if (u.Tool == Tool.Spear && (u.Order == OrderKind.Idle || u.Order == OrderKind.Hold))
            {
                var near = NearestEnemy(u, AggroRange);
                if (near != null)
                {
                    u.Target = near;
                    u.Order = OrderKind.Attack;
                }
            }

            switch (u.Order)
            {
                case OrderKind.Move:
                    if (u.MoveToward(u.Destination, 1.5f, slow, dt)) u.Order = OrderKind.Hold;
                    break;
                case OrderKind.Return:
                    if (u.MoveToward(Home.Position, HomeArrival, slow, dt)) u.Order = OrderKind.Idle;
                    break;
                case OrderKind.Idle:
                    TakeDefaultJob(u, dt);
                    break;
                case OrderKind.Gather:
                    Gather(u, slow, dt);
                    break;
                case OrderKind.Attack:
                    Fight(u, slow, dt);
                    break;
                case OrderKind.Serenade:
                    Serenade(u, slow, dt);
                    break;
                default:
                    u.Stop(dt);
                    break;
            }
        }

        /// <summary>Spears guard the fire. Everyone else feeds the tribe until given something better to do.</summary>
        void TakeDefaultJob(TribeUnit u, float dt)
        {
            if (u.Tool != Tool.Spear)
            {
                u.Order = OrderKind.Gather;
                return;
            }
            if (Flat(u.Position, Home.Position) > TribeCamp.WarmRadius) u.Order = OrderKind.Return;
            else u.Stop(dt);
        }

        /// <summary>A kin whose job is finished walks home; a rival goes back to milling about.</summary>
        void EndMission(TribeUnit u)
        {
            u.Target = null;
            u.TargetCamp = null;
            u.Order = u.IsPlayers ? OrderKind.Return : OrderKind.Idle;
        }

        void Gather(TribeUnit u, float slow, float dt)
        {
            if (u.Carrying)
            {
                if (!u.MoveToward(Home.Position, 4f, slow, dt)) return;
                u.Carrying = false;
                int food = u.Tool == Tool.Basket ? FoodPerBasket : FoodPerHands;
                Food += food;
                _hud.Float(Home.Position + Vector3.up * 3f, "+" + food, Palette.Mint);
                Sfx.Play(Sound.Pop, 0.3f);
                return;
            }
            if (u.GatherTarget == null || !u.GatherTarget.Ripe) u.GatherTarget = NearestRipe(u.Position);
            if (u.GatherTarget == null)
            {
                u.Stop(dt);
                return;
            }
            if (!u.MoveToward(u.GatherTarget.Position, 2.2f, slow, dt)) return;
            u.GatherTarget.Strip();
            _bursts.Emit(u.GatherTarget.Position + Vector3.up, 6, Palette.PlantFood, 3f, 0.09f, 0.4f, planar: false);
            u.Rig.Snap();
            u.Carrying = true;
            u.GatherTarget = null;
        }

        Browse NearestRipe(Vector3 from)
        {
            Browse best = null;
            float bestD = float.MaxValue;
            foreach (var b in _browse)
            {
                if (!b.Ripe || IsDefended(b.Position)) continue;
                float d = (b.Position - from).sqrMagnitude;
                if (d < bestD)
                {
                    bestD = d;
                    best = b;
                }
            }
            return best;
        }

        /// <summary>Whether a point lies inside the ground a wary or hostile settlement patrols.</summary>
        bool IsDefended(Vector3 point)
        {
            foreach (var c in _rivals)
                if (c.State == CampState.Active && c.Species.Attitude < Attitude.Friendly && Flat(c.Position, point) < DefendRange) return true;
            return false;
        }

        void Fight(TribeUnit u, float slow, float dt)
        {
            if (u.Target == null || !u.Target.Alive || !AreEnemies(u, u.Target))
            {
                u.Target = NearestEnemy(u, AggroRange);
                if (u.Target == null && u.TargetCamp == null)
                {
                    EndMission(u);
                    return;
                }
            }

            if (u.Target != null)
            {
                if (u.MoveToward(u.Target.Position, AttackRange, slow, dt))
                {
                    u.FaceToward(u.Target.Position);
                    Strike(u, u.Target);
                }
                return;
            }

            // No defenders in reach: lay into the settlement itself.
            var camp = u.TargetCamp;
            if (camp.State != CampState.Active && camp != Home)
            {
                EndMission(u);
                return;
            }
            if (!u.MoveToward(camp.Position, 7f, slow, dt)) return;
            u.FaceToward(camp.Position);
            if (u.AttackTimer > 0f) return;
            u.AttackTimer = AttackCooldown;
            u.Rig.Snap();
            float damage = SiegeDamage * (u.Tool == Tool.Spear ? 2f : 1f);
            camp.Integrity -= damage;
            _bursts.Emit(camp.Position + Vector3.up * 2f + UnityEngine.Random.insideUnitSphere * 3f, 5, Palette.Stone, 4f, 0.14f, 0.5f, planar: false);
            if (u.IsPlayers || camp == Home) Sfx.Play(Sound.Thud, 0.4f);
            if (camp != Home && camp.Integrity <= 0f) Conquer(camp);
        }

        void Strike(TribeUnit attacker, TribeUnit target)
        {
            if (attacker.AttackTimer > 0f) return;
            attacker.AttackTimer = AttackCooldown;
            attacker.Rig.Snap();
            attacker.Rig.Punch(1.2f);

            float tool = attacker.Tool == Tool.Spear ? 11f : 3f;
            float damage = tool + attacker.Traits.Bite * 0.45f + attacker.Traits.Thorns * 0.15f;
            if (!attacker.IsPlayers) damage *= 0.75f;
            target.TakeHit(damage);

            Vector3 at = target.Position + Vector3.up;
            _bursts.Emit(at, 6, Palette.Rose, 5f, 0.1f, 0.4f, planar: false);
            if (attacker.IsPlayers || target.IsPlayers)
            {
                _hud.Float(at, Mathf.RoundToInt(damage).ToString(), target.IsPlayers ? Palette.Rose : Palette.Text, 18);
                Sfx.Play(Sound.Chomp, 0.5f);
                _rig.Shake(0.05f);
            }
        }

        void Serenade(TribeUnit u, float slow, float dt)
        {
            var camp = u.TargetCamp;
            if (camp == null || camp.State != CampState.Active)
            {
                EndMission(u);
                return;
            }
            if (!u.MoveToward(camp.Position, SerenadeRange * 0.7f, slow, dt)) return;
            u.FaceToward(camp.Position);
            float charm = 1f + u.Traits.Charm;
            _session.Species.RecordKindnessQuietly(camp.Species, SerenadeRate * charm * dt);
            if (UnityEngine.Random.value < dt * 0.9f)
            {
                _bursts.Rise(u.Position + Vector3.up * 1.5f, 1, Palette.Accent, Vector3.up * 2f, 0.1f);
                Sfx.Play(Sound.Note, 0.18f, new[] { 0.75f, 1f, 1.335f, 1.5f }[UnityEngine.Random.Range(0, 4)], 0f);
            }
            if (camp.Species.Attitude >= Attitude.Allied) Ally(camp);
        }

        void ThinkRival(TribeUnit u, float dt)
        {
            var camp = u.Camp;
            if (camp.State != CampState.Active)
            {
                u.Stop(dt);
                return;
            }
            float slow = SlowFor(u);

            if (u.Order == OrderKind.Attack)
            {
                Fight(u, slow, dt);
                return;
            }

            // Defend the camp against whoever comes close armed, if they aren't friends.
            if (camp.Species.Attitude < Attitude.Friendly)
            {
                var threat = NearestThreat(u, AggroRange);
                if (threat != null && Flat(threat.Position, camp.Position) < DefendRange)
                {
                    u.Target = threat;
                    if (u.MoveToward(threat.Position, AttackRange, slow, dt))
                    {
                        u.FaceToward(threat.Position);
                        Strike(u, threat);
                    }
                    return;
                }
            }

            // Otherwise they mill about at home.
            if (u.Order != OrderKind.Move || u.MoveToward(u.Destination, 1.5f, slow * 0.5f, dt))
            {
                if (UnityEngine.Random.value < dt * 0.25f)
                {
                    var c = UnityEngine.Random.insideUnitCircle * 11f;
                    u.Destination = camp.Position + new Vector3(c.x, 0f, c.y);
                    u.Order = OrderKind.Move;
                }
                else u.Stop(dt);
            }
        }

        /// <summary>Who a settlement defends against: anyone at all if it hates you, otherwise only the armed.</summary>
        TribeUnit NearestThreat(TribeUnit u, float range)
        {
            var near = NearestEnemy(u, range);
            if (near == null || u.Camp.Species.IsHostile || near.Tool == Tool.Spear) return near;
            TribeUnit best = null;
            float bestD = range;
            foreach (var other in _all)
            {
                if (!other.Alive || other.Tool != Tool.Spear || !AreEnemies(u, other)) continue;
                float d = Flat(u.Position, other.Position);
                if (d < bestD)
                {
                    bestD = d;
                    best = other;
                }
            }
            return best;
        }

        TribeUnit NearestEnemy(TribeUnit u, float range)
        {
            TribeUnit best = null;
            float bestD = range;
            foreach (var other in _all)
            {
                if (!other.Alive || !AreEnemies(u, other)) continue;
                float d = Flat(u.Position, other.Position);
                if (d < bestD)
                {
                    bestD = d;
                    best = other;
                }
            }
            return best;
        }

        static bool AreEnemies(TribeUnit a, TribeUnit b)
        {
            if (a.Camp == b.Camp || a.IsPlayers == b.IsPlayers) return false;
            var rival = a.IsPlayers ? b.Camp : a.Camp;
            if (rival.State != CampState.Active) return false;
            // Peaceful camps only count as enemies to whoever is actually raiding them.
            if (rival.Species.Attitude >= Attitude.Friendly) return false;
            return true;
        }

        void TickCamp(TribeCamp camp, float dt)
        {
            if (camp.State != CampState.Active) return;
            var attitude = camp.Species.Attitude;

            if (attitude >= Attitude.Friendly)
            {
                camp.GiftTimer -= dt;
                if (camp.GiftTimer <= 0f)
                {
                    camp.GiftTimer = 45f;
                    Food += GiftFood;
                    _hud.Log($"{camp.Species.Name} send a gift of food.");
                    _hud.Float(Home.Position + Vector3.up * 3f, "+" + GiftFood, Palette.Accent);
                }
                return;
            }

            if (!camp.Species.IsHostile) return;
            camp.RaidTimer -= dt;
            if (camp.RaidTimer > 0f) return;
            camp.RaidTimer = attitude == Attitude.Vendetta ? 50f : 80f;
            Raid(camp);
        }

        void Raid(TribeCamp camp)
        {
            int sent = 0;
            int size = camp.Species.Attitude == Attitude.Vendetta ? 4 : 3;
            foreach (var u in camp.Units)
            {
                if (!u.Alive || sent >= size) continue;
                u.Order = OrderKind.Attack;
                u.TargetCamp = Home;
                u.Target = null;
                sent++;
            }
            if (sent == 0) return;
            _hud.Log($"RAID. {camp.Species.Name} march on your camp.");
            _session.Chronicle.Write($"The {camp.Species.Name} raided your camp.");
            Sfx.Play(Sound.Horn, 0.8f, 1f, 0f);
            _rig.Pulse(0.25f);
        }

        public void Conquer(TribeCamp camp)
        {
            camp.State = CampState.Conquered;
            camp.Extinguish();
            _session.Lineage.Kills += 3;
            for (int i = 0; i < 3; i++) _session.Species.RecordKill(camp.Species);
            _hud.Log($"{camp.Species.Name}: settlement destroyed.");
            _session.Chronicle.Write($"You burned the {camp.Species.Name} settlement.");
            Food += 40;
            foreach (var u in camp.Units) if (u.Alive) u.Vigor = 0f;
            Sfx.Play(Sound.Death, 0.9f, 0.7f);
            _rig.Shake(0.5f);
            _rig.Pulse(0.5f);
            RivalResolved?.Invoke(camp);
        }

        public void Ally(TribeCamp camp)
        {
            camp.State = CampState.Allied;
            _hud.Log($"{camp.Species.Name}: alliance sworn.");
            _session.Chronicle.Write($"The {camp.Species.Name} joined you in peace.");
            Food += 25;
            _bursts.Rise(camp.Position + Vector3.up * 2f, 40, Palette.Mint, Vector3.up * 3f, 0.2f, 1.6f);
            Sfx.Play(Sound.Levelup, 0.9f);
            RivalResolved?.Invoke(camp);
        }

        float SlowFor(TribeUnit u) => 1f - _session.Climate.Frost * 0.35f * Mathf.Clamp01(1f - u.Traits.FrostGuard);

        void ApplyClimate(TribeUnit u, float dt)
        {
            float atFire = Flat(u.Position, u.Camp.Position);
            if (atFire < TribeCamp.WarmRadius)
            {
                u.Heal(FireHeal * dt);
                return;
            }
            var climate = _session.Climate;
            float exposure = climate.Frost * Mathf.Clamp01(1f - u.Traits.FrostGuard) + climate.Scorch * Mathf.Clamp01(1f - u.Traits.HeatGuard);
            u.Vigor -= exposure * ClimateDrain * dt;
        }

        void Separate(float dt)
        {
            for (int i = 0; i < _all.Count; i++)
            for (int j = i + 1; j < _all.Count; j++)
            {
                Vector3 d = _all[j].Position - _all[i].Position;
                d.y = 0f;
                float mag = d.magnitude;
                const float min = 1.5f;
                if (mag >= min || mag < 0.001f) continue;
                Vector3 push = d / mag * (min - mag) * SeparationPush * dt * 0.5f;
                _all[i].Nudge(-push);
                _all[j].Nudge(push);
            }
        }

        void Reap()
        {
            for (int i = _all.Count - 1; i >= 0; i--)
            {
                var u = _all[i];
                if (u.Alive) continue;
                _bursts.Emit(u.Position + Vector3.up, 16, u.IsPlayers ? _session.Player.Primary : u.Camp.Species.Genome.Primary, 6f, 0.13f, 0.7f, planar: false);
                if (u.IsPlayers) _hud.Log("One of your kin has died.");
                u.Camp.Units.Remove(u);
                _all.RemoveAt(i);
                UnityEngine.Object.Destroy(u.gameObject);
            }
        }

        void CheckHome()
        {
            if (Home.Integrity > 0f) return;
            Home.Integrity = TribeCamp.MaxIntegrity;
            foreach (var c in _rivals) c.RaidTimer = 90f;
            foreach (var u in _all)
            {
                if (u.IsPlayers || u.Order != OrderKind.Attack) continue;
                u.Order = OrderKind.Idle;
                u.TargetCamp = null;
                u.Target = null;
            }
            HomeFell?.Invoke();
        }

        static float Flat(Vector3 a, Vector3 b)
        {
            a.y = b.y = 0f;
            return Vector3.Distance(a, b);
        }
    }
}
