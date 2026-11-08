using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace LongMemory
{
    /// <summary>
    /// The first chapter. You hatch from a meteorite fragment, feed, and grow through four size tiers,
    /// each deeper and stranger than the last. Parts are built from the nutrients you absorb, and the
    /// parts themselves have to be discovered. Fill the last tier and the shore appears.
    /// </summary>
    public sealed partial class CellStage : Stage, IPoolLessons, IDevControls
    {
        const float PulseCooldown = 2.2f;
        const float PulseRange = 7f;
        const float HungerDrain = 0.55f;
        /// <summary>Seconds left in which a dash still cracks frozen food it passes.</summary>
        float _iceBreak;
        UnityEngine.UI.Image _murk;
        const float ClimateDrain = 1.3f;
        const float CameraBaseSize = 9f;
        const float RespawnDelay = 1.7f;
        const float DashCost = 3f;
        const float WildDamage = 0.45f;
        const float HatchGrace = 3f;
        /// <summary>Real play between the first peace signal and the hunter scene: time to try signalling more.</summary>
        const float WitnessDelay = 20f;
        const float MinViewZoom = 0.6f, MaxViewZoom = 2.4f, ZoomStep = 1.12f;
        const float MaxFoodCrowding = 3f, MaxWildCrowding = 1.6f;
        /// <summary>How slow the pool runs while a new field note is read.</summary>
        const float ReadingTimeScale = 0.1f;

        PoolWorld _world;
        PoolTerrain _terrain;
        PoolGrowth _growth;
        PoolGuide _guide;
        DiscoveryWatch _discovery;
        FieldNote _note;
        Letterbox _bars;
        HatchSequence _hatch;
        WitnessScene _scene;
        Organism _player;
        PoolBackdrop _backdrop;
        Bursts _bursts;
        ShoreBeacon _shore;
        CellLab _lab;
        StandingMeter _standingMeter;
        StandingFeedback _standing;
        Transform _life;
        Spring _scale;
        readonly List<PartKind> _unannounced = new List<PartKind>();

        float _pulseTimer, _foodTimer, _wildTimer, _respawn, _zoom = CameraBaseSize, _viewZoom = 1f, _hintTimer, _witnessTimer = -1f, _timeScale = 1f;
        int _hintStep, _zOrder;
        bool _dead, _finished, _witnessed, _terrainSeeded;
        Vector2 _camera, _respawnAt, _lastPos;

        // Things the field notes wait for.
        float _travelled;
        int _eaten, _moodShifts;
        bool _pulsed, _befriended, _labOpened, _dashed;
        readonly HashSet<Nutrient> _tasted = new HashSet<Nutrient>();

        bool Guided => Session.Guidance;
        bool CanEvolve => !Guided || _witnessed;
        /// <summary>
        /// While the line is still learning to feed and befriend, no hunters turn up on their own. The
        /// witness scene is the first one the player meets.
        /// </summary>
        bool Sheltered => Guided && !_witnessed;
        float TierScale => PoolGrowth.Tiers[_growth.Index].Scale;

        protected override void OnBegin()
        {
            Ctx.Rig.Orthographic(CameraBaseSize);
            Ctx.Hud.ShowVitals(true);
            Ctx.Hud.UseNutrients(true);
            Ctx.Hud.SetVitalNames("Vigor", "Growth");
            Ctx.Hud.SetRevealed(Guided ? HudPart.None : HudPart.All);
            Session.Nutrients = new NutrientBag(4);

            _growth = new PoolGrowth();
            _growth.Grew += OnGrew;
            _growth.Matured += RevealShore;
            _scale.Value = 1f;

            _backdrop = PoolBackdrop.Create(transform, Ctx);
            _bursts = Bursts.Create(transform);
            _life = new GameObject("Life").transform;
            _life.SetParent(transform, false);

            _world = new PoolWorld(_life, Session, _bursts, Ctx.Hud, Ctx.Rig);
            _world.PlayerAte += OnPlayerAte;
            _world.PlayerDied += OnPlayerDied;
            _world.PlayerWounded += OnPlayerWounded;

            _discovery = new DiscoveryWatch(Session.Lineage, Session.Rng);
            Session.Lineage.Discovered += OnDiscovered;
            Session.Species.Befriended += OnBefriended;
            Session.Climate.Shifted += OnMoodShift;

            _terrain = new PoolTerrain(_world, Session.Rng.Next(), Session.Planet.Biome) { Sanctuary = Vector2.zero };
            _terrain.HuskPlaced += h => h.Touched += OnHusk;

            _standingMeter = StandingMeter.Create(Ctx.UiRoot);
            _standingMeter.transform.SetAsFirstSibling();
            _standing = new StandingFeedback(Session.Species, _world, transform, Ctx.Hud, _standingMeter, OnScreen);
            _note = FieldNote.Create(Ctx.UiRoot);
            _note.transform.SetAsFirstSibling();
            _bars = Letterbox.Create(Ctx.UiRoot);
            _bars.transform.SetAsFirstSibling();
            // Silty water closes in around you, in the planet's own murky colour.
            if (Biome.Sight < 1f)
            {
                Color silt = Color.Lerp(new Color(0.12f, 0.1f, 0.07f), Session.Planet.Tint * 0.35f, 0.4f);
                silt.a = Mathf.Clamp01(0.92f * (1f - Biome.Sight) / 0.35f);
                _murk = Murk.Create(Ctx.UiRoot, silt);
            }
            _guide = new PoolGuide(_note, Ctx.Hud);
            PoolLessons.Teach(_guide, this);

            for (int i = 0; i < 70; i++) _world.SpawnFood(FoodKind.Plant, Random.insideUnitCircle.normalized * Random.Range(9f, 30f), 1f);
            for (int i = 0; i < 6; i++) SpawnWild(Random.insideUnitCircle.normalized * Random.Range(20f, 30f));

            _hatch = new HatchSequence(_world, Ctx.Rig, _bursts, Vector2.zero, OnHatched);
            _camera = Vector2.zero;
            _zoom = CameraBaseSize * 1.4f;

            Ctx.Hud.SetStage(1, "The Pool", $"{Session.Planet.Name}. {Session.Planet.BiomeBlurb} Whatever you do to a species here, its descendants will remember.");
            Ctx.Hud.Log($"Impact debris settling on {Session.Planet.Name}.");
        }

        void OnDestroy()
        {
            if (Session == null) return;
            if (Ctx != null && Ctx.Rig != null) Ctx.Rig.SetTimeScale(1f);
            Session.Climate.Shifted -= OnMoodShift;
            Session.Lineage.Discovered -= OnDiscovered;
            Session.Species.Befriended -= OnBefriended;
            _standing?.Dispose();
            if (_standingMeter != null) Destroy(_standingMeter.gameObject);
            if (_note != null) Destroy(_note.gameObject);
            if (_bars != null) Destroy(_bars.gameObject);
            if (_murk != null) Destroy(_murk.gameObject);
        }

        void OnMoodShift(Mood mood)
        {
            _moodShifts++;
            Ctx.Hud.Log(PlanetLog.ForMood(mood, Session.Rng));
            Sfx.Play(Sound.Shift, 0.8f, 1f, 0f);
            Ctx.Rig.Shake(0.25f);
            Ctx.Rig.Pulse(0.5f);
        }

        // ---- Spawning -------------------------------------------------------------------

        void OnHatched(Vector2 at)
        {
            _hatch = null;
            SpawnPlayer(at);
            _player.gameObject.AddComponent<PopIn>();
            _player.Body.Jelly.Punch(1.2f);
            _lastPos = at;
            Sfx.Play(Sound.Hatch);
            Ctx.Hud.Log("First generation hatched.");
            _hintTimer = 0f;
        }

        void SpawnPlayer(Vector2 at)
        {
            float radius = PlayerRadius();
            _player = Organism.Spawn(_life, Session.Player, null, Session.PlayerTraits, radius, new PlayerCellBrain(Ctx.Rig.Camera), at, -2f, _world.Scale);
            _player.MaxVigor = _player.Vigor = 70f + 50f * (radius / _world.Scale);
            _player.Grace = HatchGrace;
            _world.Player = _player;
            _world.Add(_player);
        }

        /// <summary>You fill out a little within a tier, and jump in size between tiers.</summary>
        float PlayerRadius() => _world.Scale * (1f + 0.18f * _growth.Fill);

        /// <summary>How this planet's pool is balanced: richer or leaner, calmer or more crowded.</summary>
        BiomeProfile Biome => Session.Planet.Profile;

        Organism SpawnWild(Vector2 at, Species species = null, float? radiusOverride = null)
        {
            float progress = (_growth.Index + _growth.Fill) / PoolGrowth.Tiers.Length;
            float hunters = Mathf.Min(0.7f, Mathf.Lerp(0.2f, 0.42f, progress) * Biome.Hunters);
            var niche = !Sheltered && Random.value < hunters ? Niche.Hunter : Niche.Grazer;
            // A species asked for by name (the witness scene, the debug panel) always comes; otherwise respect the shelter.
            species = species
                ?? Session.Species.Pick(Session.Rng, s => s.Niche == niche)
                ?? Session.Species.Pick(Session.Rng, s => !Sheltered || s.Niche != Niche.Hunter);
            if (species == null) return null;
            bool hunter = species.Niche == Niche.Hunter;
            float reference = PlayerRadius();
            float radius = radiusOverride ?? reference * (hunter ? Random.Range(0.8f, 1.5f) : Random.Range(0.45f, 1.05f));
            // From the shallows on, some grazers are left-overs from a smaller world: easy food.
            if (!radiusOverride.HasValue && !hunter && _growth.Index >= 1 && Random.value < 0.25f) radius = reference * Random.Range(0.28f, 0.45f);
            var traits = species.Genome.ComputeTraits();
            // Wild cells are weaker than their paper stats; your grudges make them meaner.
            float fury = species.Attitude <= Attitude.Grudge ? 1.25f : 1f;
            traits.Speed *= (hunter ? 0.6f : 0.55f) * fury;
            traits.Bite *= WildDamage * fury;
            traits.Thorns *= WildDamage * fury;
            var o = Organism.Spawn(_life, species.Genome, species, traits, radius, new WildCellBrain(), at, (_zOrder++ % 40) * -0.02f, _world.Scale);
            _world.Add(o);
            return o;
        }

        bool OnScreen(Vector2 at)
        {
            var v = Ctx.Rig.Camera.WorldToViewportPoint(at);
            return v.x > -0.05f && v.x < 1.05f && v.y > -0.05f && v.y < 1.05f;
        }

        /// <summary>After everything this frame that could change how a species sees you.</summary>
        void LateUpdate() => _standing?.Flush(_player != null ? _player.Position : _camera);

        // ---- Game loop ------------------------------------------------------------------

        void Update()
        {
            Session.Climate.Tick(Time.deltaTime);
            _backdrop.Tick(Ctx.Rig.Camera);
            TickReadingTime();
            if (_lab != null || _finished) return;

            float dt = Time.deltaTime;
            TickScale(dt);
            _world.Tick(dt, SlowFor);
            HandleSpawning(dt);
            bool notesVisible = _scene == null && _hatch == null;
            _note.gameObject.SetActive(notesVisible);
            // Notes are paced in real time, and wait while a cutscene has the screen.
            if (notesVisible) _guide.Tick(Time.unscaledDeltaTime, NoteInput.Read());

            if (_hatch != null) TickHatch(dt);
            else if (_dead) TickRespawn(dt);
            else if (_scene != null) TickScene(dt);
            else TickPlayer(dt);
            // Tab may have just opened the lab, which now owns the camera and the HUD.
            if (_lab != null) return;
            TickWitnessTimer(dt);
            UpdateCamera(dt);
            UpdateHud(dt);
            if (_shore != null && !_dead && _player != null) TickShore();
        }

        /// <summary>
        /// While a new note is up the pool eases down to a crawl and stays there until the player
        /// presses something (after a short lock-out), then eases back up.
        /// </summary>
        void TickReadingTime()
        {
            bool reading = _guide.Reading && _lab == null && !_finished && _scene == null && _hatch == null && !_dead;
            float target = reading ? ReadingTimeScale : 1f;
            float rate = reading ? 5f : 2.5f;
            _timeScale = Mathf.Lerp(_timeScale, target, 1f - Mathf.Exp(-Time.unscaledDeltaTime * rate));
            if (Mathf.Abs(_timeScale - target) < 0.01f) _timeScale = target;
            Ctx.Rig.SetTimeScale(_timeScale);
        }

        float SlowFor(Organism o) => 1f - Session.Climate.Frost * 0.4f * Mathf.Clamp01(1f - o.Traits.FrostGuard);

        /// <summary>World scale follows the tier on a spring, so growing has a little overshoot to it.</summary>
        void TickScale(float dt)
        {
            _scale.Update(TierScale, 55f, 8f, dt);
            _world.Scale = Mathf.Max(0.5f, _scale.Value);
            _backdrop.Scale = _world.Scale;
            Ctx.Visuals.PoolDepth = Mathf.MoveTowards(Ctx.Visuals.PoolDepth, _growth.Index / (float)(PoolGrowth.Tiers.Length - 1), dt * 0.3f);
            _backdrop.Depth = Ctx.Visuals.PoolDepth;
            _backdrop.Tier = _growth.Index;
        }

        void TickHatch(float dt)
        {
            _hatch.Tick(dt);
            if (_hatch != null && AnyKeyPressed()) _hatch.Skip();
        }

        static bool AnyKeyPressed()
        {
            var kb = Keyboard.current;
            var mouse = Mouse.current;
            return (kb != null && (kb.spaceKey.wasPressedThisFrame || kb.escapeKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame))
                || (mouse != null && mouse.leftButton.wasPressedThisFrame);
        }

        void TickPlayer(float dt)
        {
            var kb = Keyboard.current;
            var climate = Session.Climate;
            float frost = climate.Frost * Mathf.Clamp01(1f - _player.Traits.FrostGuard);
            float exposure = frost + climate.Scorch * Mathf.Clamp01(1f - _player.Traits.HeatGuard);
            // Some waters eat at you directly; armour turns most of it aside. Living there wears on the planet too.
            float corrosion = Biome.Corrosion * Mathf.Clamp01(1f - _player.Traits.Armor * 1.5f);
            _player.Vigor -= (HungerDrain + exposure * ClimateDrain + corrosion) * dt;
            if (Biome.Strain > 0f) climate.AddStrain(Biome.Strain * dt);
            if (corrosion > 0.1f && Random.value < dt * corrosion * 2f) _bursts.Rise(_player.Position + Random.insideUnitCircle * _player.Radius, 1, Session.Planet.Tint, Vector3.up * _world.Scale, 0.12f * _player.Radius);
            _discovery.Endure(frost, dt);
            Ctx.Rig.SetDanger(1f - Mathf.Clamp01(_player.Vigor / (_player.MaxVigor * 0.35f)));
            if (exposure > 0.5f && Random.value < dt * 3f) ExposureFx();

            if (_player.DashedThisFrame)
            {
                _player.Vigor -= DashCost;
                _iceBreak = 0.4f;
                _dashed = true;
            }

            if (_iceBreak > 0f)
            {
                _iceBreak -= dt;
                _world.CrackIce(_player.Position, _player.Radius * 2.5f);
            }

            _travelled += Vector2.Distance(_player.Position, _lastPos) / _world.Scale;
            _lastPos = _player.Position;

            _pulseTimer -= dt;
            if (kb != null)
            {
                if (kb.eKey.wasPressedThisFrame && _pulseTimer <= 0f) Pulse();
                if (kb.tabKey.wasPressedThisFrame && CanEvolve) OpenLab();
            }

            // The body grows smoothly as you feed, and jumps when the world scale does.
            _player.SetRadius(Mathf.MoveTowards(_player.Radius, PlayerRadius(), dt * 0.25f * _world.Scale + Mathf.Abs(_scale.Velocity) * dt));
            float rel = _player.Radius / _world.Scale;
            float max = 70f + 50f * rel;
            if (max > _player.MaxVigor) _player.Vigor += max - _player.MaxVigor;
            _player.MaxVigor = max;
        }

        void ExposureFx()
        {
            Color c = Session.Climate.Frost > 0.5f ? new Color(0.8f, 0.92f, 1f) : new Color(1f, 0.6f, 0.25f);
            _bursts.Emit(_player.Position + Random.insideUnitCircle * _player.Radius, 1, c, 1f, 0.16f * _world.Scale, 0.6f);
        }

        void Pulse()
        {
            _pulseTimer = PulseCooldown;
            _pulsed = true;
            var charm = _player.Traits.Charm;
            float range = PulseRange * (1f + charm) * _world.Scale;
            ExpandingRing.Spawn(transform, _player.Position, range, Palette.Accent);
            _player.Body.Jelly.Punch(0.9f);
            Sfx.Play(Sound.Pulse, 0.8f);
            Ctx.Rig.Shake(0.08f);

            float kindness = 0.035f + charm * 0.05f;
            foreach (var o in _world.Organisms)
            {
                if (o == _player || Vector2.Distance(o.Position, _player.Position) > range) continue;
                _befriended = true;
                o.Calm = 2f + charm * 2f;
                o.Body.Jelly.Punch(0.5f);
                _bursts.Rise(o.Position, 3, Palette.Accent, Vector3.up * 2f * _world.Scale, 0.28f * o.Radius);
                Session.Species.RecordKindness(o.Species, kindness);
                if (o.Pulsed) continue;
                o.Pulsed = true;
                // A first kindness is answered with a little shared lumen.
                Gain(Nutrient.Lumen, 1, o.Position);
            }
        }

        void HandleSpawning(float dt)
        {
            Vector2 c = _camera;
            var cam = Ctx.Rig.Camera;
            float aspect = cam.aspect;
            float ring = _zoom * Mathf.Sqrt(1f + aspect * aspect) + 3f * _world.Scale;
            _world.Focus = c;
            _world.ActiveRange = ring + 22f * _world.Scale;
            _world.Cull(c, _world.ActiveRange);

            // The layout around the view. The first pass may fill the screen; later ones grow in off-screen.
            _terrain.Update(c, new Vector2(_zoom * aspect, _zoom), _growth.Index, TierScale, !_terrainSeeded);
            _terrainSeeded = true;

            var climate = Session.Climate;
            float crowding = Mathf.Max(1f, _viewZoom);
            // Loose food thins out as you grow; deeper water feeds you from its plants, rock and vents instead.
            float loose = 1f - _growth.Index * 0.14f;
            int foodTarget = Mathf.RoundToInt(120f * Biome.Food * loose * Mathf.Min(crowding * crowding, MaxFoodCrowding) * (1f + climate.Lushness * 0.9f - climate.Frost * 0.35f - climate.Scorch * 0.35f));
            _foodTimer -= dt;
            if (_foodTimer <= 0f && _world.Foods.Count < foodTarget)
            {
                _foodTimer = 0.05f;
                // Food grows at its usual distance from you, even when zooming out has put that on screen.
                Vector2 at = c + Random.insideUnitCircle.normalized * Random.Range(ring / crowding, ring + 12f * _world.Scale);
                float roll = Random.value;
                // While the line is still learning its foods, the rarer ones turn up more often.
                bool learning = Guided && !_witnessed;
                float mineral = (learning ? 0.09f : 0.06f) * Biome.Minerals;
                float lumen = (_growth.Index >= 1 ? 0.06f : learning ? 0.04f : 0.015f) * Biome.Lumen;
                var kind = roll < mineral ? FoodKind.Mineral : roll < mineral + lumen ? FoodKind.Lumen : FoodKind.Plant;
                var food = _world.SpawnFood(kind, at, TierScale);
                // In an ice-locked pool most of it arrives frozen, though never while the line is still learning to eat.
                if (food != null && !learning && Random.value < Biome.Frozen) food.Freeze();
            }

            int wildTarget = Mathf.RoundToInt((13f + _growth.Index * 2f) * Biome.Crowd * Mathf.Min(crowding, MaxWildCrowding));
            _wildTimer -= dt;
            if (_wildTimer <= 0f && _world.CountWild() < wildTarget)
            {
                _wildTimer = 0.5f;
                SpawnWild(c + Random.insideUnitCircle.normalized * (ring + Random.Range(0f, 10f) * _world.Scale));
            }
        }

        void UpdateCamera(float dt)
        {
            Vector2 target = _player != null ? _player.Position + _player.Velocity * 0.25f : _camera;
            float focusZoom = 1f;
            if (_hatch != null)
            {
                target = _hatch.Focus;
                focusZoom = 1.35f;
            }
            if (_scene != null)
            {
                target = _scene.Focus;
                focusZoom = Mathf.Lerp(1f, 1.15f, _scene.Weight);
            }
            _camera = Vector2.Lerp(_camera, target, 1f - Mathf.Exp(-dt * (_scene != null ? 3f : 5f)));
            float sight = _player != null ? _player.Traits.Sight : 1f;
            float radius = _player != null ? _player.Radius : PlayerRadius();
            HandleZoomInput();
            _zoom = Mathf.Lerp(_zoom, CameraBaseSize * sight * Biome.Sight * radius * _viewZoom * focusZoom, 1f - Mathf.Exp(-dt * 6f));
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
            hud.SetAwakening(_growth.Fill);
            var tier = _growth.Current;
            hud.SetCaption($"Size {tier.Numeral} · {tier.Name} · generation {Session.Lineage.Generation}");

            _hintTimer -= dt;
            if ((hud.Revealed & HudPart.Hint) == 0)
            {
                hud.SetHint("");
                return;
            }
            if (_hintTimer > 0f) return;
            _hintTimer = 7f;
            if (_shore != null) { hud.SetHint("Shore detected. Follow the marker to leave the pool."); return; }
            var hints = new List<string> { "WASD or hold LMB to swim  ·  wheel zooms" };
            if (CanEvolve) hints.Add($"TAB genome editor  ·  room for {tier.Capacity} genes at this size");
            if (_player != null && _player.Traits.CanDash) hints.Add("SHIFT dash: ram with spines, break ice, escape");
            hints.Add("E signal peace (species remember this too)");
            hints.Add(_growth.IsFinal ? "Fill growth to find the shore" : "Fill growth to outgrow this part of the pool");
            hud.SetHint(hints[_hintStep++ % hints.Count]);
        }

        // ---- Feeding, growth, discovery -------------------------------------------------

        void OnPlayerAte(Food food)
        {
            _eaten++;
            if (_tasted.Add(food.Nutrient) && _tasted.Count > 1)
            {
                // A first taste of something new.
                Sfx.Play(Sound.Sparkle, 0.6f, 1.2f);
                ExpandingRing.Spawn(transform, food.Position, 3f * _world.Scale, Palette.ForNutrient(food.Nutrient));
            }
            if (food.Kind == FoodKind.Plant) Session.Lineage.PlantsEaten++;
            if (food.Kind == FoodKind.Meat) Session.Lineage.MeatEaten++;
            _discovery.Ate(food);
            Gain(food.Nutrient, 1, food.Position);
        }

        void Gain(Nutrient n, int amount, Vector2 at)
        {
            var bag = Session.Nutrients;
            bag[n] += amount;
            Session.Nutrients = bag;
            Ctx.Hud.Float(at, $"+{amount} {NutrientBag.Name(n)}", Palette.ForNutrient(n), n == Nutrient.Protein ? 30 : 24);
            _growth.Add(PoolGrowth.Worth(n) * amount);
        }

        /// <summary>The juicy part: the world freezes for a beat, everything rings, and you are bigger.</summary>
        void OnGrew(int index)
        {
            var tier = PoolGrowth.Tiers[index];
            Ctx.Rig.HitStop(0.14f);
            Ctx.Rig.Shake(0.55f);
            Ctx.Rig.Pulse(1f);
            Sfx.Play(Sound.Levelup, 1f, 0.8f, 0f);
            Sfx.Play(Sound.Hatch, 0.8f, 0.6f, 0f);
            _scale.Velocity += 2.5f;
            if (_player != null)
            {
                _player.Body.Jelly.Punch(1.6f);
                ExpandingRing.Spawn(transform, _player.Position, 6f * tier.Scale, Palette.Amber);
                ExpandingRing.Spawn(transform, _player.Position, 10f * tier.Scale, Palette.Accent);
                _bursts.Emit(_player.Position, 40, Palette.Amber, 10f * tier.Scale, 0.3f * tier.Scale, 0.9f);
                _player.Heal(_player.MaxVigor);
            }
            Ctx.Hud.Banner($"SIZE  {tier.Numeral}", tier.Name.ToUpperInvariant());
            Ctx.Hud.Log(tier.Arrival);
            _discovery.Grew(index);
            // With field notes, the witness scene waits for the player to have tasted the pool and
            // signalled peace (see PoolLessons). Without them it simply happens here.
            if (index == 1 && !Guided) _discovery.Witnessed();
            _hintTimer = 0f;
        }

        void OnPlayerWounded(WoundKind kind, Organism by) => _discovery.Wounded(kind);

        void OnBefriended(Species s) => _discovery.Befriended();

        void OnHusk(AncestralHusk husk)
        {
            var learned = _discovery.Husk();
            Sfx.Play(Sound.Sparkle, 0.8f, 0.8f);
            Ctx.Rig.Pulse(0.4f);
            // The husk's remaining stores pass to you.
            var gift = NutrientBag.All[Random.Range(0, NutrientBag.All.Length)];
            Gain(gift, 3, husk.transform.position);
            Ctx.Hud.Log(learned.HasValue
                ? $"Ancestral husk. It once carried {WithArticle(PartCatalog.Info(learned.Value).CellName)}."
                : "Ancestral husk. Nothing in it your line doesn't already know.");
        }

        static string WithArticle(string noun) => ("AEIOU".IndexOf(char.ToUpperInvariant(noun[0])) >= 0 ? "an " : "a ") + noun;

        void OnDiscovered(PartKind kind)
        {
            if (_devQuiet)
            {
                Ctx.Hud.Log($"DISCOVERY. {PartCatalog.Info(kind).CellName}.");
                return;
            }
            if (!CanEvolve)
            {
                // Before the player knows bodies can change, discoveries wait to be announced together.
                _unannounced.Add(kind);
                return;
            }
            if (Guided && !_labOpened)
            {
                // "Your body can change" lists everything known so far; no separate card until the editor has been seen.
                Ctx.Hud.Log($"DISCOVERY. {PartCatalog.Info(kind).CellName}.");
                return;
            }
            Announce(kind);
        }

        void Announce(PartKind kind)
        {
            var info = PartCatalog.Info(kind);
            Ctx.Hud.Log($"DISCOVERY. {info.CellName}.");
            Sfx.Play(Sound.Sparkle, 0.7f);
            _guide.Announce(new Lesson
            {
                Header = "Adaptation discovered",
                Accent = Palette.Amber,
                Title = info.CellName,
                Body = $"{info.Blurb} Built from {info.PoolCost.ToRichText()}.",
                MinTime = 4.5f,
            });
        }

        // ---- The witness scene ------------------------------------------------------------

        void TickWitnessTimer(float dt)
        {
            if (_witnessTimer < 0f || _dead || _player == null) return;
            _witnessTimer -= dt;
            if (_witnessTimer > 0f) return;
            _witnessTimer = -1f;
            _scene = WitnessScene.Stage(_world, _bars, (s, r, at) => SpawnWild(at, s, r), OnWitnessed);
            if (_scene == null)
            {
                OnWitnessed();
                return;
            }
            _player.Brain = new StillBrain();
            _player.Grace = 999f;
            Ctx.Hud.SetHint("");
        }

        void TickScene(float dt)
        {
            _scene.Tick(dt, _player.Position, NoteInput.Read());
            if (_scene != null && !_scene.Done && Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) _scene.Skip();
        }

        void OnWitnessed()
        {
            _scene = null;
            if (_player != null)
            {
                _player.Brain = new PlayerCellBrain(Ctx.Rig.Camera);
                _player.Grace = 1f;
            }
            // Mandibles join whatever the line learned before it knew it could change. They're all
            // listed in one note ("Your body can change"), not a card each.
            _discovery.Witnessed();
            _witnessed = true;
            Sfx.Play(Sound.Sparkle, 0.7f);
            foreach (var k in _unannounced) Ctx.Hud.Log($"DISCOVERY. {PartCatalog.Info(k).CellName}.");
            _unannounced.Clear();
            _hintTimer = 0f;
        }

        // ---- Shore ------------------------------------------------------------------------

        void RevealShore()
        {
            if (_player == null) return;
            var at = _player.Position + Random.insideUnitCircle.normalized * 16f * _world.Scale;
            _shore = ShoreBeacon.Spawn(transform, at, _world.Scale);
            Ctx.Hud.Log("Shore detected. Crossing is irreversible.");
            Ctx.Hud.Banner("THE SHORE", "Your line has outgrown the water");
            Sfx.Play(Sound.Levelup, 1f);
            Ctx.Rig.Pulse(0.7f);
            _hintTimer = 0f;
            _guide.Announce(new Lesson
            {
                Title = "The shore",
                Body = "Follow the marker. Once you cross, the pool is behind your line for good: spend what nutrients you can first.",
                Reveal = HudPart.All,
                MinTime = 8f,
            });
        }

        void TickShore()
        {
            _shore.PointFrom(_player.Position);
            if (Vector2.Distance(_player.Position, _shore.transform.position) > _player.Radius + 2f * _world.Scale) return;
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

            Session.Nutrients = Session.Nutrients.Scaled(0.75f);
            _growth.Setback(0.3f);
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
            if (_scene != null) _scene.Skip();
        }

        void TickRespawn(float dt)
        {
            _respawn -= dt;
            if (_respawn > 0f) return;
            _dead = false;
            SpawnPlayer(_respawnAt);
            _lastPos = _respawnAt;
            _player.transform.gameObject.AddComponent<PopIn>();
            _player.Calm = 1f;
            _bursts.Emit(_respawnAt, 20, Palette.Amber, 6f * _world.Scale, 0.3f * _world.Scale, 0.7f);
            Sfx.Play(Sound.Hatch);
        }

        // ---- Lab ------------------------------------------------------------------------

        void OpenLab()
        {
            _labOpened = true;
            Ctx.Rig.SetDanger(0f);
            Ctx.Hud.SetHint("");
            _note.gameObject.SetActive(false);
            _lab = CellLab.Open(transform, Ctx, _bursts, _growth.Current.Capacity, () =>
            {
                _lab = null;
                _note.gameObject.SetActive(true);
                _player.Rebuild(Session.Player, Session.PlayerTraits);
                _player.Body.Jelly.Punch(1f);
                Ctx.Rig.Orthographic(_zoom);
                Ctx.Hud.ShowVitals(true);
                _hintTimer = 0f;
                Sfx.Play(Sound.Hatch);
            });
        }

        public override bool AllowPause => !_finished && _lab == null && _scene == null && _hatch == null;

        public override void DevComplete()
        {
            if (_lab != null) return;
            _finished = true;
            Finish();
        }

        // ---- What the field notes can ask about ---------------------------------------------

        public bool Hatched => _hatch == null;
        public float Travelled => _travelled;
        public int Eaten => _eaten;
        public bool Pulsed => _pulsed;
        public bool Befriended => _befriended;
        public bool Tasted(Nutrient n) => _tasted.Contains(n);

        public int NewPartsKnown
        {
            get
            {
                int n = 0;
                foreach (var k in Session.Lineage.Known)
                    if (System.Array.IndexOf(PartCatalog.Innate, k) < 0) n++;
                return n;
            }
        }

        public void RequestWitness()
        {
            if (_witnessed || _scene != null || _witnessTimer >= 0f) return;
            _witnessTimer = WitnessDelay;
        }

        /// <summary>Scatters the foods the line hasn't tasted just beyond the edge of the view, ahead of it.</summary>
        public void OfferFoods()
        {
            if (_player == null) return;
            float aspect = Ctx.Rig.Camera.aspect;
            Vector2 heading = _player.Velocity.sqrMagnitude > 0.5f ? _player.Velocity.normalized : Random.insideUnitCircle.normalized;
            float edge = _zoom * Mathf.Min(aspect, 1.6f) * 1.05f;

            Vector2 Spot(float turn)
            {
                Vector2 dir = Quaternion.Euler(0f, 0f, turn) * heading;
                Vector2 at = _player.Position + dir * edge;
                for (int i = 0; i < 6 && _world.IsBlocked(at, 2f * _world.Scale); i++) at += dir * 3f * _world.Scale;
                return at;
            }

            if (!Tasted(Nutrient.Mineral))
            {
                Vector2 at = Spot(-35f);
                for (int i = 0; i < 6; i++) _world.SpawnFood(FoodKind.Mineral, at + Random.insideUnitCircle * 2.5f * _world.Scale, TierScale);
            }
            if (!Tasted(Nutrient.Lumen))
            {
                Vector2 at = Spot(35f);
                for (int i = 0; i < 5; i++) _world.SpawnFood(FoodKind.Lumen, at + Random.insideUnitCircle * 3f * _world.Scale, TierScale);
            }
        }
        public bool LabOpened => _labOpened;
        public bool Dashed => _dashed;
        public bool Witnessed => _witnessed;
        public bool InCutscene => _scene != null || _hatch != null || _witnessTimer >= 0f;
        public int MoodShifts => _moodShifts;
        public Mood Mood => Session.Climate.Current;
        public int Capacity => _growth.Current.Capacity;
        public bool KnowsJets => Session.Lineage.Knows(PartKind.Jet);
        public bool HasJets => _player != null && _player.Traits.CanDash;
        public float VigorFraction => _player != null ? _player.Vigor / _player.MaxVigor : 1f;
        public bool Guidance => Guided;

        public bool OtherInView => _player != null && _world.NearestOrganismOther(_player, _zoom * 0.9f) != null;
        public bool InCurrent => _player != null && _world.FlowAt(_player.Position).magnitude > 1.2f * _world.Scale;
        public bool NearVent => _player != null && Near<ThermalVent>(12f);
        public bool NearJelly => _player != null && _world.NearestJelly(_player.Position, _zoom * 0.8f) != null;
        public bool NearIce => _player != null && Near<IceSpire>(14f);
        public bool NearHusk => _player != null && Near<AncestralHusk>(16f);

        bool Near<T>(float range) where T : PoolFeature
        {
            float r = range * _world.Scale;
            foreach (var f in _world.Features)
                if (f is T && Vector2.Distance(f.transform.position, _player.Position) < r) return true;
            return false;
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
        float _scale = 1f;

        public static ShoreBeacon Spawn(Transform parent, Vector2 at, float scale)
        {
            var (go, paint) = Sculpt.Make("Shore", parent, Mesh2D.Glow(), Materials.Cell, new Color(1f, 0.85f, 0.35f, 0.75f));
            go.transform.position = new Vector3(at.x, at.y, -1f);
            paint.Wobble(0.04f);
            var b = go.AddComponent<ShoreBeacon>();
            b._glow = paint;
            b._scale = scale;
            var (arrow, ap) = Sculpt.Make("Arrow", parent, CellPartMeshes.Spike(), Materials.Cell, Palette.Amber);
            ap.Wobble(0f);
            arrow.transform.localScale = Vector3.one * 1.3f * scale;
            b._arrow = arrow.transform;
            return b;
        }

        public void PointFrom(Vector2 from)
        {
            Vector2 to = (Vector2)transform.position - from;
            float dist = to.magnitude;
            _arrow.gameObject.SetActive(dist > 8f * _scale);
            Vector2 dir = to / Mathf.Max(0.01f, dist);
            _arrow.position = new Vector3(from.x + dir.x * 5f * _scale, from.y + dir.y * 5f * _scale, -4f);
            _arrow.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);
        }

        void Update()
        {
            float s = (3.2f + Mathf.Sin(Time.time * 3f) * 0.4f) * _scale;
            transform.localScale = Vector3.one * s;
            _glow.Glow(new Color(0.5f, 0.4f, 0.1f) * (0.6f + 0.4f * Mathf.Sin(Time.time * 3f)));
        }
    }
}
