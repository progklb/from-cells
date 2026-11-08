using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using Core;

namespace LongMemory
{
    /// <summary>The second chapter: walk out of the sea, and meet everything you've done so far.</summary>
    public sealed partial class CreatureStage : Stage, IDevControls
    {
        static int AwakeningGoal => ShoreSettings.Instance.AwakeningGoal;
        static int BiomassGift => ShoreSettings.Instance.BiomassGift;
        static int WildTarget => ShoreSettings.Instance.WildTarget;
        static int MaxCompanions => ShoreSettings.Instance.MaxCompanions;
        static int MaxFossils => ShoreSettings.Instance.MaxFossils;
        static float SpawnNear => ShoreSettings.Instance.SpawnNear;
        static float SpawnFar => ShoreSettings.Instance.SpawnFar;
        static float CullRange => ShoreSettings.Instance.CullRange;
        static float NestRange => ShoreSettings.Instance.NestRange;
        static float CallRange => ShoreSettings.Instance.CallRange;
        static float ClimateDrain => ShoreSettings.Instance.ClimateDrain;
        static float HungerDrain => ShoreSettings.Instance.HungerDrain;
        static float RespawnDelay => ShoreSettings.Instance.RespawnDelay;
        static float WildSpeed => ShoreSettings.Instance.WildSpeed;

        readonly HashSet<Species> _recognised = new HashSet<Species>();
        LandWorld _world;
        WorldField _field;
        Bursts _bursts;
        Transform _life, _void;
        Creature _player;
        Nest _nest;
        CreatureLab _lab;
        SignalExchange _signal;
        int _earned, _companions, _hintStep;
        float _yaw = 0f, _pitch = 32f, _distance = 13f, _spawnTimer, _hintTimer, _respawn;
        bool _dead, _finished, _revealed;
        Vector3 _cameraFocus, _lastDeath;

        public SignalExchange Signal => _signal;
        public Creature Player => _player;

        protected override void OnBegin()
        {
            Ctx.Rig.Perspective(50f);
            Ctx.Visuals.SetFogRange(70f, 190f);
            Ctx.Hud.ShowVitals(true);
            Ctx.Hud.SetStage(2, "The Shore", "Your line walks out of the sea. The species you met in the pool have evolved too, and they know who you are.");
            Session.Biomass += BiomassGift;

            int seed = Session.Rng.Next();
            Session.WorldSeed = seed;
            _field = new WorldField(seed);
            Scenery.Build(transform, _field, seed);
            _void = Scenery.BuildVoid(transform, -9f);
            _bursts = Bursts.Create(transform, Materials.Shard);
            _life = new GameObject("Life").transform;
            _life.SetParent(transform, false);

            _world = new LandWorld(_life, Session, _field, _bursts, Ctx.Hud, Ctx.Rig);
            _world.BiomassEarned += OnBiomassEarned;
            _world.PlayerDied += OnPlayerDied;

            Vector3 shore = _field.FindShore();
            Session.Homeland = shore + Vector3.forward * 14f;
            Session.Homeland = new Vector3(Session.Homeland.x, _field.Height(Session.Homeland.x, Session.Homeland.z), Session.Homeland.z);
            _nest = Nest.Spawn(_life, Session.Homeland);
            SpawnPlayer(shore + Vector3.forward * 4f);
            _cameraFocus = _player.Position;

            SpawnBrowse(seed);
            SpawnFossils();
            for (int i = 0; i < 8; i++) SpawnHerd();

            Session.Climate.Shifted += OnMoodShift;
            Ctx.Hud.Log("First landfall. Your line breathes air.");
            if (_player.Rig.Legless) Ctx.Hud.Log("No limbs: your line slithers. Evolve Leg Pairs at the nest.");
        }

        void OnDestroy()
        {
            if (Session != null) Session.Climate.Shifted -= OnMoodShift;
            if (_signal != null) Destroy(_signal.gameObject);
        }

        void OnMoodShift(Mood mood)
        {
            Ctx.Hud.Log(PlanetLog.ForMood(mood, Session.Rng));
            Sfx.Play(Sound.Shift, 0.8f, 1f, 0f);
            Ctx.Rig.Shake(0.2f);
            Ctx.Rig.Pulse(0.35f);
        }

        // ---- Spawning -------------------------------------------------------------------

        void SpawnPlayer(Vector3 at)
        {
            _player = Creature.Spawn(_life, Session.Player, null, Session.PlayerTraits, 1f, _field, at, new PlayerCreatureBrain(Ctx.Rig.Camera));
            _player.MaxVigor = _player.Vigor = 130f;
            _player.Grace = 3f;
            _player.Facing = Vector3.forward;
            _player.Rig.FootPlanted += OnPlayerFoot;
            _world.Player = _player;
            _world.Add(_player);
        }

        void OnPlayerFoot(Vector3 at)
        {
            _bursts.Emit(at + Vector3.up * 0.1f, 2, Palette.Stone, 1.2f, 0.07f, 0.35f, planar: false);
            Sfx.Play(Sound.Step, 0.22f, 1f, 0.2f);
        }

        void SpawnBrowse(int seed)
        {
            var rng = new System.Random(seed + 1);
            for (int i = 0; i < 220; i++)
            {
                float x = (float)(rng.NextDouble() * 2 - 1) * (WorldField.Half - 6f);
                float z = (float)(rng.NextDouble() * 2 - 1) * (WorldField.Half - 6f);
                if (!_field.IsGrass(x, z) || rng.NextDouble() > 0.6) continue;
                _world.AddBrowse(Browse.Spawn(_life, new Vector3(x, _field.Height(x, z), z)));
            }
        }

        /// <summary>
        /// Your dead lie in the rock, and so does anyone you drove extinct. Further inland lie older forms,
        /// one for each adaptation the line never found in the water.
        /// </summary>
        void SpawnFossils()
        {
            var rng = new System.Random(Session.WorldSeed + 2);
            int generations = Mathf.Min(Session.Lineage.Deaths, MaxFossils);
            for (int i = 0; i < generations; i++)
                PlaceFossil(rng, $"generation {i + 1} of your own line.");
            foreach (var s in Session.Species.All)
                if (s.Extinct) PlaceFossil(rng, $"{s.Name}, extinct. You ate the last one.");
            int unknown = PartCatalog.All.Length - Session.Lineage.Known.Count;
            for (int i = 0; i < unknown; i++)
                PlaceFossil(rng, "a form older than your line.", ancient: true);
        }

        void PlaceFossil(System.Random rng, string epitaph, bool ancient = false)
        {
            // Ancient forms lie further out, so finding them means exploring; if the land is too
            // narrow for that, the second half of the tries fall back to the nearer ground.
            for (int tries = 0; tries < 60; tries++)
            {
                bool far = ancient && tries < 30;
                float x = Session.Homeland.x + (float)(rng.NextDouble() * 2 - 1) * (far ? 90f : 70f);
                float z = Session.Homeland.z + Mathf.Lerp(far ? 30f : 0f, far ? 115f : 90f, (float)rng.NextDouble());
                if (_field.IsWater(x, z) || !WorldField.InBounds(x, z)) continue;
                _world.AddFossil(Fossil.Spawn(_life, new Vector3(x, _field.Height(x, z), z), epitaph, ancient));
                return;
            }
        }

        void SpawnHerd()
        {
            var species = Session.Species.Pick(Session.Rng);
            if (species == null) return;
            Vector3 center = _player != null ? _player.Position : Vector3.zero;
            var c = Random.insideUnitCircle.normalized * Random.Range(SpawnNear, SpawnFar);
            Vector3 at = WorldField.Clamp(center + new Vector3(c.x, 0f, c.y));
            if (_field.IsWater(at.x, at.z)) return;

            bool hunter = species.Niche == Niche.Hunter;
            int count = hunter ? Random.Range(1, 3) : Random.Range(2, 5);
            for (int i = 0; i < count; i++)
            {
                var d = Random.insideUnitCircle * 5f;
                Vector3 p = WorldField.Clamp(at + new Vector3(d.x, 0f, d.y));
                float size = hunter ? Random.Range(1f, 1.45f) : Random.Range(0.65f, 1.05f);
                var traits = species.Genome.ComputeTraits();
                traits.Speed *= WildSpeed * (species.Attitude <= Attitude.Grudge ? 1.2f : 1f);
                _world.Add(Creature.Spawn(_life, species.Genome, species, traits, size, _field, p, new WildCreatureBrain()));
            }
        }

        // ---- Game loop ------------------------------------------------------------------

        void Update()
        {
            float dt = Time.deltaTime;
            Session.Climate.Tick(dt);
            Ctx.Rig.Camera.backgroundColor = Ctx.Visuals.CurrentLand().Fog.linear;
            if (_lab != null || _finished) return;

            _world.Tick(dt, SlowFor, RegrowRate());
            HandleSpawning(dt);
            if (_dead) TickRespawn(dt);
            else TickPlayer(dt);
            UpdateCamera(dt);
            UpdateHud(dt);
        }

        float SlowFor(Creature c) => 1f - Session.Climate.Frost * 0.35f * Mathf.Clamp01(1f - c.Traits.FrostGuard);

        float RegrowRate()
        {
            var climate = Session.Climate;
            return 1f + climate.Lushness * 2f - climate.Frost * 0.7f - climate.Scorch * 0.7f;
        }

        void TickPlayer(float dt)
        {
            var climate = Session.Climate;
            float exposure = climate.Frost * Mathf.Clamp01(1f - _player.Traits.FrostGuard) + climate.Scorch * Mathf.Clamp01(1f - _player.Traits.HeatGuard);
            _player.Vigor -= (HungerDrain + exposure * ClimateDrain) * dt;
            Ctx.Rig.SetDanger(1f - Mathf.Clamp01(_player.Vigor / (_player.MaxVigor * 0.35f)));

            NoticeSpecies();

            var kb = Keyboard.current;
            bool nearNest = Flat(_player.Position, _nest.Position) < NestRange;
            if (nearNest) _player.Heal(5f * dt);
            if (kb != null)
            {
                if (kb.rKey.wasPressedThisFrame) TryCall();
                if (kb.tabKey.wasPressedThisFrame && nearNest) OpenLab();
            }
            if (_revealed && nearNest) Complete();
        }

        void Complete()
        {
            _finished = true;
            Ctx.Rig.Pulse(0.8f);
            Finish();
        }

        /// <summary>The first time you meet a species, the log reports how it remembers you.</summary>
        void NoticeSpecies()
        {
            foreach (var c in _world.Creatures)
            {
                if (c.IsPlayer || _recognised.Contains(c.Species)) continue;
                if (Flat(c.Position, _player.Position) > 30f) continue;
                _recognised.Add(c.Species);
                Ctx.Hud.Log(DescribeMeeting(c.Species));
            }
        }

        static string DescribeMeeting(Species s)
        {
            switch (s.Attitude)
            {
                case Attitude.Vendetta: return $"{s.Name} sighted. They remember the pool. They attack on sight.";
                case Attitude.Grudge: return $"{s.Name} sighted. Inherited grudge: you ate {s.EatenByYou} of their ancestors.";
                case Attitude.Friendly: return $"{s.Name} sighted. They recognise your signal.";
                case Attitude.Allied: return $"{s.Name} sighted. Old allies.";
                default: return $"{s.Name} sighted. No history between you.";
            }
        }

        /// <summary>Starts a signal exchange with the nearest animal in range.</summary>
        public void TryCall()
        {
            if (_signal != null) return;
            Creature best = null;
            float bestD = CallRange;
            foreach (var c in _world.Creatures)
            {
                if (c.IsPlayer || c.IsCompanion) continue;
                float d = Flat(c.Position, _player.Position);
                if (d < bestD)
                {
                    bestD = d;
                    best = c;
                }
            }
            if (best == null)
            {
                Sfx.Play(Sound.Fail, 0.3f);
                return;
            }
            var partner = best;
            _signal = SignalExchange.Begin(Ctx.UiRoot, partner.Species, partner, _player.Traits.Charm, ok => OnSignalDone(partner, ok));
        }

        void OnSignalDone(Creature partner, bool success)
        {
            _signal = null;
            if (partner == null) return;
            if (!success)
            {
                partner.Species.Adjust(-0.03f);
                Ctx.Hud.Log($"{partner.Species.Name}: exchange failed.");
                return;
            }
            Session.Species.RecordKindness(partner.Species, 0.22f + _player.Traits.Charm * 0.1f);
            Sfx.Play(Sound.Pulse, 0.8f);
            _bursts.Rise(partner.Position + Vector3.up, 8, Palette.Accent, Vector3.up * 2f, 0.12f);
            partner.Rig.Punch(1.5f);
            OnBiomassEarned(6, false);
            Ctx.Hud.Float(partner.Position + Vector3.up * 2f, "+6", Palette.Accent);
            if (partner.Species.Attitude >= Attitude.Friendly && _companions < MaxCompanions)
            {
                partner.IsCompanion = true;
                _companions++;
                Ctx.Hud.Log($"A {partner.Species.Name} joins you.");
            }
        }

        void HandleSpawning(float dt)
        {
            Vector3 center = _player != null ? _player.Position : _lastDeath;
            _world.Cull(center, CullRange);
            _spawnTimer -= dt;
            if (_spawnTimer > 0f) return;
            _spawnTimer = 1.5f;
            if (_world.CountWild() < WildTarget) SpawnHerd();
        }

        void UpdateCamera(float dt)
        {
            var mouse = Mouse.current;
            if (mouse != null)
            {
                if (mouse.rightButton.isPressed)
                {
                    Vector2 d = mouse.delta.ReadValue();
                    _yaw += d.x * 0.25f;
                    _pitch = Mathf.Clamp(_pitch - d.y * 0.18f, 12f, 72f);
                }
                float scroll = mouse.scroll.ReadValue().y;
                if (Mathf.Abs(scroll) > 0.01f) _distance = Mathf.Clamp(_distance - Mathf.Sign(scroll) * 1.2f, 6f, 34f);
            }

            Vector3 target = _player != null ? _player.Position + Vector3.up * 1.2f : _cameraFocus;
            _cameraFocus = Vector3.Lerp(_cameraFocus, target, 1f - Mathf.Exp(-dt * 7f));
            Quaternion rot = Quaternion.Euler(_pitch, _yaw, 0f);
            Vector3 pos = _cameraFocus - rot * Vector3.forward * _distance;
            pos.y = Mathf.Max(pos.y, _field.Height(pos.x, pos.z) + 1f);
            Ctx.Rig.Pose(pos, rot);
            _void.position = new Vector3(pos.x, -9f, pos.z);
        }

        void UpdateHud(float dt)
        {
            var hud = Ctx.Hud;
            hud.SetVigor(_player != null ? _player.Vigor / _player.MaxVigor : 0f);
            hud.SetAwakening(_earned / (float)AwakeningGoal);
            hud.SetCaption($"Generation {Session.Lineage.Generation}");

            _hintTimer -= dt;
            if (_hintTimer > 0f) return;
            _hintTimer = 7f;
            if (_revealed) { hud.SetHint("A spark. Return to the nest marker to gather your kin."); return; }
            switch (_hintStep++ % 4)
            {
                case 0: hud.SetHint("WASD move  ·  LMB attack  ·  SPACE jump  ·  RMB orbit  ·  wheel zoom"); break;
                case 1: hud.SetHint("R answers a nearby animal's call (species remember this)"); break;
                case 2: hud.SetHint("TAB at the nest marker opens the genome editor"); break;
                default: hud.SetHint("Feed, fight, make peace, and find fossils to fill Awakening"); break;
            }
        }

        void OnBiomassEarned(int amount, bool plant)
        {
            Session.Biomass += amount;
            _earned += amount;
            if (!_revealed && _earned >= AwakeningGoal)
            {
                _revealed = true;
                _hintTimer = 0f;
                Ctx.Hud.Log("Awareness threshold crossed. Return to the nest.");
                Sfx.Play(Sound.Levelup);
                Ctx.Rig.Pulse(0.6f);
            }
        }

        // ---- Death ----------------------------------------------------------------------

        void OnPlayerDied(Creature c)
        {
            var lineage = Session.Lineage;
            lineage.Deaths++;
            lineage.Generation++;
            string killer = c.LastAttacker != null && c.LastAttacker.Species != null ? c.LastAttacker.Species.Name : "exposure";
            Session.Chronicle.Write($"Generation {lineage.Generation - 1} lost to {killer}.");
            Ctx.Hud.Log($"Generation {lineage.Generation - 1} lost to {killer}. The line continues.");
            _world.AddFossil(Fossil.Spawn(_life, c.Position, $"generation {lineage.Generation - 1}, killed by {killer}."));

            Session.Biomass = Mathf.RoundToInt(Session.Biomass * 0.75f);
            Sfx.Play(Sound.Death);
            Ctx.Rig.Shake(0.6f);
            Ctx.Rig.Pulse(0.7f);
            _lastDeath = c.Position;
            _cameraFocus = c.Position;
            _world.Remove(c);
            Destroy(c.gameObject);
            _player = null;
            _world.Player = null;
            _dead = true;
            _respawn = RespawnDelay;
        }

        void TickRespawn(float dt)
        {
            _respawn -= dt;
            if (_respawn > 0f) return;
            _dead = false;
            SpawnPlayer(_nest.Position + Vector3.forward * 4f);
            _bursts.Emit(_player.Position + Vector3.up, 20, Palette.Accent, 6f, 0.14f, 0.7f, planar: false);
            Sfx.Play(Sound.Hatch);
        }

        void OpenLab()
        {
            Ctx.Rig.SetDanger(0f);
            Ctx.Hud.SetHint("");
            _lab = CreatureLab.Open(transform, Ctx, _bursts, "The Shore", () =>
            {
                _lab = null;
                Ctx.Rig.Perspective(50f);
                Ctx.Hud.ShowVitals(true);
                _player.Rebuild(Session.Player, Session.PlayerTraits);
                _player.Rig.Punch(2f);
                _hintTimer = 0f;
                Sfx.Play(Sound.Hatch);
            });
        }

        public override bool AllowPause => !_finished && _lab == null && _signal == null;

        public override void DevComplete()
        {
            if (_lab != null) return;
            _finished = true;
            Finish();
        }

        static float Flat(Vector3 a, Vector3 b)
        {
            a.y = b.y = 0f;
            return Vector3.Distance(a, b);
        }
    }
}
