using UnityEngine;
using UnityEngine.InputSystem;

namespace LongMemory
{
    /// <summary>The first chapter: eat, grow, make enemies, and eventually find the shore.</summary>
    public sealed class CellStage : Stage
    {
        const int AwakeningGoal = 90;
        const int StartingBiomass = 15;
        const float PulseCooldown = 2.2f;
        const float PulseRange = 7f;
        const float HungerDrain = 0.55f;
        const float ClimateDrain = 1.3f;
        const float CameraBaseSize = 9f;
        const float RespawnDelay = 1.7f;
        const float DashCost = 3f;
        const float WildDamage = 0.45f;
        const float HatchGrace = 3f;
        const float MinViewZoom = 0.6f, MaxViewZoom = 2.4f, ZoomStep = 1.12f;
        const float MaxFoodCrowding = 3f, MaxWildCrowding = 1.6f;

        PoolWorld _world;
        Organism _player;
        PoolBackdrop _backdrop;
        Bursts _bursts;
        ShoreBeacon _shore;
        CellLab _lab;
        Transform _life;
        int _earned;
        float _pulseTimer, _foodTimer, _wildTimer, _respawn, _zoom = CameraBaseSize, _viewZoom = 1f, _hintTimer;
        int _hintStep;
        bool _dead, _finished;
        Vector2 _camera;
        int _zOrder;

        protected override void OnBegin()
        {
            Ctx.Rig.Orthographic(CameraBaseSize);
            Ctx.Hud.ShowVitals(true);
            Session.Biomass = StartingBiomass;

            _backdrop = PoolBackdrop.Create(transform, Ctx);
            _bursts = Bursts.Create(transform);
            _life = new GameObject("Life").transform;
            _life.SetParent(transform, false);

            _world = new PoolWorld(_life, Session, _bursts, Ctx.Hud, Ctx.Rig);
            _world.BiomassEarned += OnBiomassEarned;
            _world.PlayerDied += OnPlayerDied;

            SpawnPlayer(Vector2.zero);
            for (int i = 0; i < 90; i++) _world.SpawnFood(FoodKind.Plant, Random.insideUnitCircle * 30f, 1f);
            for (int i = 0; i < 7; i++) SpawnWild(Random.insideUnitCircle.normalized * Random.Range(17f, 28f));

            Session.Climate.Shifted += OnMoodShift;
            Ctx.Hud.SetStage(1, "The Pool", "Feed, grow, and spend biomass on your genome. Whatever you do to a species here, its descendants will remember.");
            Ctx.Hud.Log("Primordial pool. First generation hatched.");
        }

        void OnDestroy()
        {
            if (Session != null) Session.Climate.Shifted -= OnMoodShift;
        }

        void OnMoodShift(Mood mood)
        {
            Ctx.Hud.Log(PlanetLog.ForMood(mood, Session.Rng));
            Sfx.Play(Sound.Shift, 0.8f, 1f, 0f);
            Ctx.Rig.Shake(0.25f);
            Ctx.Rig.Pulse(0.5f);
        }

        // ---- Spawning -------------------------------------------------------------------

        void SpawnPlayer(Vector2 at)
        {
            float radius = PlayerRadius();
            _player = Organism.Spawn(_life, Session.Player, null, Session.PlayerTraits, radius, new PlayerCellBrain(Ctx.Rig.Camera), at, -2f);
            _player.MaxVigor = _player.Vigor = 70f + 50f * radius;
            _player.Grace = HatchGrace;
            _world.Player = _player;
            _world.Add(_player);
        }

        float PlayerRadius() => 1f + Mathf.Clamp01(_earned / (float)AwakeningGoal) * 0.8f;

        void SpawnWild(Vector2 at)
        {
            float progress = Mathf.Clamp01(_earned / (float)AwakeningGoal);
            var niche = Random.value < Mathf.Lerp(0.2f, 0.42f, progress) ? Niche.Hunter : Niche.Grazer;
            var species = Session.Species.Pick(Session.Rng, s => s.Niche == niche) ?? Session.Species.Pick(Session.Rng);
            if (species == null) return;
            bool hunter = species.Niche == Niche.Hunter;
            float reference = PlayerRadius();
            float radius = reference * (hunter ? Random.Range(0.8f, 1.5f) : Random.Range(0.45f, 1.05f));
            var traits = species.Genome.ComputeTraits();
            // Wild cells are weaker than their paper stats; your grudges make them meaner.
            float fury = species.Attitude <= Attitude.Grudge ? 1.25f : 1f;
            traits.Speed *= (hunter ? 0.6f : 0.55f) * fury;
            traits.Bite *= WildDamage * fury;
            traits.Thorns *= WildDamage * fury;
            var o = Organism.Spawn(_life, species.Genome, species, traits, radius, new WildCellBrain(), at, (_zOrder++ % 40) * -0.02f);
            _world.Add(o);
        }

        // ---- Game loop ------------------------------------------------------------------

        void Update()
        {
            Session.Climate.Tick(Time.deltaTime);
            _backdrop.Tick(Ctx.Rig.Camera);
            if (_lab != null || _finished) return;

            float dt = Time.deltaTime;
            _world.Tick(dt, SlowFor);
            HandleSpawning(dt);
            if (_dead) TickRespawn(dt);
            else TickPlayer(dt);
            // Tab may have just opened the lab, which now owns the camera and the HUD.
            if (_lab != null) return;
            UpdateCamera(dt);
            UpdateHud(dt);
            if (_shore != null && !_dead) TickShore();
        }

        float SlowFor(Organism o) => 1f - Session.Climate.Frost * 0.4f * Mathf.Clamp01(1f - o.Traits.FrostGuard);

        void TickPlayer(float dt)
        {
            var kb = Keyboard.current;
            var climate = Session.Climate;
            float exposure = climate.Frost * Mathf.Clamp01(1f - _player.Traits.FrostGuard) + climate.Scorch * Mathf.Clamp01(1f - _player.Traits.HeatGuard);
            _player.Vigor -= (HungerDrain + exposure * ClimateDrain) * dt;
            Ctx.Rig.SetDanger(1f - Mathf.Clamp01(_player.Vigor / (_player.MaxVigor * 0.35f)));
            if (exposure > 0.5f && Random.value < dt * 3f) ExposureFx();

            if (_player.DashedThisFrame) _player.Vigor -= DashCost;

            _pulseTimer -= dt;
            if (kb != null)
            {
                if (kb.eKey.wasPressedThisFrame && _pulseTimer <= 0f) Pulse();
                if (kb.tabKey.wasPressedThisFrame) OpenLab();
            }

            // The body grows smoothly as your line awakens.
            float r = Mathf.MoveTowards(_player.Radius, PlayerRadius(), dt * 0.2f);
            _player.SetRadius(r);
        }

        void ExposureFx()
        {
            Color c = Session.Climate.Frost > 0.5f ? new Color(0.8f, 0.92f, 1f) : new Color(1f, 0.6f, 0.25f);
            _bursts.Emit(_player.Position + Random.insideUnitCircle * _player.Radius, 1, c, 1f, 0.16f, 0.6f);
        }

        void Pulse()
        {
            _pulseTimer = PulseCooldown;
            var charm = _player.Traits.Charm;
            float range = PulseRange * (1f + charm);
            ExpandingRing.Spawn(transform, _player.Position, range, Palette.Accent);
            _player.Body.Jelly.Punch(0.9f);
            Sfx.Play(Sound.Pulse, 0.8f);
            Ctx.Rig.Shake(0.08f);

            float kindness = 0.035f + charm * 0.05f;
            foreach (var o in _world.Organisms)
            {
                if (o == _player || Vector2.Distance(o.Position, _player.Position) > range) continue;
                o.Calm = 2f + charm * 2f;
                o.Body.Jelly.Punch(0.5f);
                _bursts.Rise(o.Position, 3, Palette.Accent, Vector3.up * 2f, 0.28f * o.Radius);
                Session.Species.RecordKindness(o.Species, kindness);
                if (o.Pulsed) continue;
                o.Pulsed = true;
                OnBiomassEarned(1);
                Ctx.Hud.Float(o.Position, "+1", Palette.Accent);
            }
        }

        void HandleSpawning(float dt)
        {
            Vector2 c = _camera;
            float aspect = Ctx.Rig.Camera.aspect;
            float ring = _zoom * Mathf.Sqrt(1f + aspect * aspect) + 3f;
            _world.Cull(c, ring + 22f);

            var climate = Session.Climate;
            float crowding = Mathf.Max(1f, _viewZoom);
            int foodTarget = Mathf.RoundToInt(130f * Mathf.Min(crowding * crowding, MaxFoodCrowding) * (1f + climate.Lushness * 0.9f - climate.Frost * 0.35f - climate.Scorch * 0.35f));
            _foodTimer -= dt;
            if (_foodTimer <= 0f && _world.Foods.Count < foodTarget)
            {
                _foodTimer = 0.05f;
                // Food grows at its usual distance from you, even when zooming out has put that on screen.
                _world.SpawnFood(FoodKind.Plant, c + Random.insideUnitCircle.normalized * Random.Range(ring / crowding, ring + 12f), 1f);
            }

            int wildTarget = Mathf.RoundToInt((13f + _earned / (float)AwakeningGoal * 6f) * Mathf.Min(crowding, MaxWildCrowding));
            _wildTimer -= dt;
            if (_wildTimer <= 0f && _world.CountWild() < wildTarget)
            {
                _wildTimer = 0.5f;
                SpawnWild(c + Random.insideUnitCircle.normalized * (ring + Random.Range(0f, 10f)));
            }
        }

        void UpdateCamera(float dt)
        {
            Vector2 target = _player != null ? _player.Position + _player.Velocity * 0.25f : _camera;
            _camera = Vector2.Lerp(_camera, target, 1f - Mathf.Exp(-dt * 5f));
            float sight = _player != null ? _player.Traits.Sight : 1f;
            float radius = _player != null ? _player.Radius : 1f;
            HandleZoomInput();
            _zoom = Mathf.Lerp(_zoom, CameraBaseSize * sight * Mathf.Lerp(1f, 1.45f, (radius - 1f) / 0.8f) * _viewZoom, 1f - Mathf.Exp(-dt * 6f));
            Ctx.Rig.Camera.orthographicSize = _zoom;
            Ctx.Rig.Pose(new Vector3(_camera.x, _camera.y, -50f), Quaternion.identity);
        }

        /// <summary>The wheel scales the view on top of sight and size, so the Ocellus still widens what you can see.</summary>
        void HandleZoomInput()
        {
            var mouse = Mouse.current;
            if (mouse == null) return;
            float scroll = mouse.scroll.ReadValue().y;
            if (Mathf.Abs(scroll) < 0.01f) return;
            float step = scroll > 0f ? 1f / ZoomStep : ZoomStep;
            _viewZoom = Mathf.Clamp(_viewZoom * step, MinViewZoom, MaxViewZoom);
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
            if (_shore != null) { hud.SetHint("Shore detected. Follow the marker to leave the pool."); return; }
            switch (_hintStep++ % 4)
            {
                case 0: hud.SetHint("WASD or hold LMB to swim  ·  eat what your mouth can eat"); break;
                case 1: hud.SetHint("TAB opens the genome editor  ·  wheel zooms"); break;
                case 2: hud.SetHint("SPACE dash  ·  E signal peace (species remember this too)"); break;
                default: hud.SetHint("Fill Awakening to reveal the shore"); break;
            }
        }

        void OnBiomassEarned(int amount)
        {
            int before = _earned;
            Session.Biomass += amount;
            _earned += amount;

            if (before < AwakeningGoal / 2 && _earned >= AwakeningGoal / 2)
                Ctx.Hud.Log("Lineage nearing the limits of the pool.");
            if (_shore == null && _earned >= AwakeningGoal) RevealShore();
        }

        void RevealShore()
        {
            var at = _player.Position + Random.insideUnitCircle.normalized * 16f;
            _shore = ShoreBeacon.Spawn(transform, at);
            Ctx.Hud.Log("Shore detected. Crossing is irreversible.");
            Sfx.Play(Sound.Levelup, 1f);
            Ctx.Rig.Pulse(0.7f);
            _hintTimer = 0f;
        }

        void TickShore()
        {
            _shore.PointFrom(_player.Position);
            if (Vector2.Distance(_player.Position, _shore.transform.position) > _player.Radius + 2f) return;
            _finished = true;
            Ctx.Rig.Pulse(1f);
            Finish();
        }

        // ---- Death is a generation ------------------------------------------------------

        void OnPlayerDied(Organism o)
        {
            var lineage = Session.Lineage;
            lineage.Deaths++;
            lineage.Generation++;
            Species killer = o.LastAttacker != null ? o.LastAttacker.Species : null;
            if (killer != null) Session.Chronicle.Write($"{killer.Name} consumed generation {lineage.Generation - 1}.");
            Ctx.Hud.Log(PlanetLog.ForDeath(lineage.Generation));

            Session.Biomass = Mathf.RoundToInt(Session.Biomass * 0.75f);
            Sfx.Play(Sound.Death);
            Ctx.Rig.Shake(0.7f);
            Ctx.Rig.Pulse(0.9f);
            _respawnAt = o.Position;
            _world.Remove(o);
            Destroy(o.gameObject);
            _player = null;
            _world.Player = null;
            _dead = true;
            _respawn = RespawnDelay;
        }

        Vector2 _respawnAt;

        void TickRespawn(float dt)
        {
            _respawn -= dt;
            if (_respawn > 0f) return;
            _dead = false;
            SpawnPlayer(_respawnAt);
            _player.transform.gameObject.AddComponent<PopIn>();
            _player.Calm = 1f;
            _bursts.Emit(_respawnAt, 20, Palette.Amber, 6f, 0.3f, 0.7f);
            Sfx.Play(Sound.Hatch);
        }

        // ---- Lab ------------------------------------------------------------------------

        void OpenLab()
        {
            Ctx.Rig.SetDanger(0f);
            Ctx.Hud.SetHint("");
            _lab = CellLab.Open(transform, Ctx, _bursts, () =>
            {
                _lab = null;
                _player.Rebuild(Session.Player, Session.PlayerTraits);
                _player.Body.Jelly.Punch(1f);
                Ctx.Rig.Orthographic(_zoom);
                Ctx.Hud.ShowVitals(true);
                _hintTimer = 0f;
                Sfx.Play(Sound.Hatch);
            });
        }

        public override void DevComplete()
        {
            if (_lab != null) return;
            _finished = true;
            Finish();
        }
    }

    /// <summary>A soft ring of expanding light. Kindness, made visible.</summary>
    public sealed class ExpandingRing : MonoBehaviour
    {
        const float Life = 0.6f;
        Paint _paint;
        Color _color;
        float _range, _age;

        public static void Spawn(Transform parent, Vector2 at, float range, Color color)
        {
            var mesh = Mesh2D.Cached("ring", () =>
            {
                var outer = Mesh2D.Ellipse(1f, 1f, 48);
                return new Mesh2D().Stroke(outer, -0.012f, Color.white, 0f).Build("Ring");
            });
            var (go, paint) = Sculpt.Make("Ring", parent, mesh, Materials.Cell, color);
            paint.Wobble(0f);
            go.transform.position = new Vector3(at.x, at.y, -3f);
            var r = go.AddComponent<ExpandingRing>();
            r._paint = paint;
            r._color = color;
            r._range = range;
        }

        void Update()
        {
            _age += Time.deltaTime;
            float n = _age / Life;
            if (n >= 1f)
            {
                Destroy(gameObject);
                return;
            }
            transform.localScale = Vector3.one * _range * Ease.OutCubic(n);
            _paint.Tint(new Color(_color.r, _color.g, _color.b, (1f - n) * 0.9f));
        }
    }

    /// <summary>The way out of the pool: a huge pulsing glow, and an arrow that orbits the player.</summary>
    public sealed class ShoreBeacon : MonoBehaviour
    {
        Transform _arrow;
        Paint _glow;

        public static ShoreBeacon Spawn(Transform parent, Vector2 at)
        {
            var (go, paint) = Sculpt.Make("Shore", parent, Mesh2D.Glow(), Materials.Cell, new Color(1f, 0.85f, 0.35f, 0.75f));
            go.transform.position = new Vector3(at.x, at.y, -1f);
            paint.Wobble(0.04f);
            var b = go.AddComponent<ShoreBeacon>();
            b._glow = paint;
            var (arrow, ap) = Sculpt.Make("Arrow", parent, CellPartMeshes.Spike(), Materials.Cell, Palette.Amber);
            ap.Wobble(0f);
            arrow.transform.localScale = Vector3.one * 1.3f;
            b._arrow = arrow.transform;
            return b;
        }

        public void PointFrom(Vector2 from)
        {
            Vector2 to = (Vector2)transform.position - from;
            float dist = to.magnitude;
            _arrow.gameObject.SetActive(dist > 8f);
            Vector2 dir = to / Mathf.Max(0.01f, dist);
            _arrow.position = new Vector3(from.x + dir.x * 5f, from.y + dir.y * 5f, -4f);
            _arrow.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);
        }

        void Update()
        {
            float s = 3.2f + Mathf.Sin(Time.time * 3f) * 0.4f;
            transform.localScale = Vector3.one * s;
            _glow.Glow(new Color(0.5f, 0.4f, 0.1f) * (0.6f + 0.4f * Mathf.Sin(Time.time * 3f)));
        }
    }
}
