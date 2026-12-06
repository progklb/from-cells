using System.Collections;
using System.Collections.Generic;
using Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace LongMemory
{
    /// <summary>
    /// The tide: one continuous chapter, seen through one isometric camera, in which a single creature grows
    /// from a cell in a tidal pool to something that walks up the beach to lay its eggs on the dunes. The loop
    /// is the genome editor's: eat to gather nutrients, discover genes by living, and spend both in the editor
    /// on parts and on growing, so every upgrade is the player's choice. Orchestrates the world, the player,
    /// the life around it, the gulls, the editor and the camera.
    /// </summary>
    public sealed partial class JourneyStage : Stage, ITideLessons, IDevControls
    {
        static JourneySettings Tuning => JourneySettings.Instance;

        PoolGuide _guide;
        FieldNote _note;
        /// <summary>Genes found since they were last looked at in the editor, shown there as new.</summary>
        readonly HashSet<PartKind> _fresh = new HashSet<PartKind>();
        readonly HashSet<Nutrient> _tasted = new HashSet<Nutrient>();
        Vector3 _lastPosition;
        float _travelled, _timeScale = 1f, _huskRetry;
        bool _labOpened, _huskTaken, _dashed, _snapped, _hunterGaveUp, _firstHuskWanted;
        int _moodShifts;
        TideLand _land;
        TideWorld _world;
        SizeLadder _ladder;
        TideDiscovery _discovery;
        Wanderer _player;
        Wilds _wilds;
        Gulls _gulls;
        IsoCamera _camera;
        Bursts _bursts;
        TideLab _lab;
        Transform _pointer;
        readonly Trail _trail = new Trail();
        bool _ending, _ashoreOnce, _warnedShore, _toldGrow;
        float _shoreHintCool;

        public override bool AllowPause => !_ending && _lab == null;

        protected override void OnBegin()
        {
            if (Tuning.Sizes.Count == 0 || Tuning.Bodies.Count == 0)
            {
                Debug.LogError("JourneySettings needs sizes and bodies. Run From Cells > Create Default Life Forms.");
                Finish();
                return;
            }
            _land = new TideLand(Session.WorldSeed);
            _world = TideWorld.Create(transform, _land, Session.WorldSeed);
            _ladder = new SizeLadder(Tuning.Sizes);
            _discovery = new TideDiscovery(Session.Lineage, new System.Random(Session.WorldSeed + 7));
            _bursts = Bursts.Create(transform, Materials.Shard);
            Session.Nutrients = new NutrientBag(3);
            Metamorphosis.EnsureMouth(Session.Player);

            _player = Wanderer.Create(transform, _ladder, Kit(), _land, Ctx.Rig.Camera, Vector3.zero);
            _player.Wear(Session.Player);
            _wilds = Wilds.Create(transform, _land, Session.Species, _player, Session.WorldSeed + 1);
            _gulls = Gulls.Create(transform, _player, _land);
            _camera = new IsoCamera(Ctx.Rig, Ctx.Visuals, _player.Position, _ladder.Size * Tuning.ViewInBodies * 0.35f);
            var (pointer, _) = Sculpt.Make("Pointer", transform, TideMeshes.Chevron(), Materials.Glow, new Color(Palette.Amber.r, Palette.Amber.g, Palette.Amber.b, 0.55f));
            _pointer = pointer.transform;

            _ladder.Grew += OnGrew;
            _player.Hurt += OnHurt;
            _player.Died += OnDied;
            _player.Revived += OnRevived;
            _player.Dashed += OnDashed;
            _player.Snapped += OnSnapped;
            _wilds.AteMote += OnAteMote;
            _wilds.AteCreature += OnAteCreature;
            _wilds.Killed += OnKilled;
            _wilds.Bit += OnBitten;
            _wilds.Fed += OnHunterFed;
            _wilds.GaveUp += OnGaveUp;
            _wilds.Found += OnFound;
            _wilds.Lost += kind => _discovery.Release(kind);
            _wilds.Clanged += d => { Sfx.Play(Sound.Thud, 0.6f); Ctx.Rig.Shake(0.15f); };
            _gulls.Spotted += () => { Sfx.Play(Sound.Whoosh, 0.5f, 0.7f); Ctx.Hud.SetHint("A shadow. Move."); };
            _gulls.Struck += OnGullStrike;
            Session.Climate.Shifted += OnMoodShift;
            Session.Lineage.Discovered += OnDiscovered;

            var hud = Ctx.Hud;
            hud.ShowVitals(true);
            hud.UseNutrients(true);
            // With the field notes on, the HUD fills in as each idea is introduced, and hunters wait.
            hud.SetRevealed(Guidance ? HudPart.None : AllHud);
            _wilds.HuntersWelcome = !Guidance;
            _note = FieldNote.Create(Ctx.UiRoot);
            _note.transform.SetAsFirstSibling();
            _guide = new PoolGuide(_note, hud);
            TideLessons.Teach(_guide, this);
            _lastPosition = _player.Position;
            ShowSize();
            hud.Log($"Life begins in a tidal pool on {Session.Planet.Name}.");
            Session.Chronicle.Write($"Life began in a tidal pool on {Session.Planet.Name}.");
        }

        void OnDestroy()
        {
            _camera?.Release();
            Ctx?.Rig.SetTimeScale(1f);
            _trail.Dispose();
            if (Session == null) return;
            Session.Climate.Shifted -= OnMoodShift;
            Session.Lineage.Discovered -= OnDiscovered;
        }

        void Update()
        {
            if (_land == null) return;
            TickReadingTime();
            _note.gameObject.SetActive(_lab == null && !_ending);
            if (_lab != null)
            {
                // The editor holds the world still and drives the camera itself.
                _world.Tick(_camera.Focus, _camera.View, Ctx.Visuals.CurrentPool());
                return;
            }
            // Notes are paced in real time.
            if (!_ending) _guide.Tick(Time.unscaledDeltaTime, NoteInput.Read());
            float dt = Time.deltaTime;
            var climate = Session.Climate;
            climate.Tick(dt);
            _player.Frost = climate.Frost;
            _player.Scorch = climate.Scorch;
            _player.Tick(dt);
            if (!_ending)
            {
                _wilds.Tick(dt, _camera.View);
                _gulls.Tick(dt);
                _camera.Follow(dt, _player.Position, _player.Velocity, _ladder.Size * SightScale());
                Watch(dt);
                Explore(dt);
                WatchTheShore(dt);
                _trail.Record(_player.Position, _ladder.Size * 1.5f, TrailColour(Session.Player));
                PointHome();
                var kb = Keyboard.current;
                if (kb != null && kb.tabKey.wasPressedThisFrame && _player.Alive && !PauseMenu.IsOpen) OpenLab();
            }
            _world.Tick(_camera.Focus, _camera.View, Ctx.Visuals.CurrentPool());
            UpdateHud();
        }

        /// <summary>What the current genome lets the body do at its current size.</summary>
        TideKit Kit() => TideKit.Of(Session.Player, Session.PlayerTraits, _ladder.Current, Tuning.LegsToWalk);

        /// <summary>Called after any change to the genome or the size.</summary>
        void Refit()
        {
            _player.Kit = Kit();
            ShowSize();
        }

        /// <summary>
        /// Without eyes the body senses only what is close, and the camera closes in. The first pair of eyes
        /// opens up the view; each pair after that widens it a little more.
        /// </summary>
        float SightScale()
        {
            int pairs = Session.Player.Count(PartKind.Eyespot) / 2;
            return pairs == 0 ? Tuning.BlindView : 1f + (pairs - 1) * Tuning.SightView;
        }

        /// <summary>
        /// While a new field note is up the tide eases down to a crawl, until the player says they've read it
        /// (see <see cref="PoolGuide"/>), then eases back up.
        /// </summary>
        void TickReadingTime()
        {
            bool reading = _guide.Reading && _lab == null && !_ending && _player.Alive;
            float target = reading ? Tuning.ReadingTimeScale : 1f;
            float rate = reading ? 5f : 2.5f;
            _timeScale = Mathf.Lerp(_timeScale, target, 1f - Mathf.Exp(-Time.unscaledDeltaTime * rate));
            if (Mathf.Abs(_timeScale - target) < 0.01f) _timeScale = target;
            Ctx.Rig.SetTimeScale(_timeScale);
        }

        // ---- The editor --------------------------------------------------------------------------

        void OpenLab()
        {
            Ctx.Rig.SetDanger(0f);
            _toldGrow = true;
            _labOpened = true;
            _wilds.Show(false);
            _lab = TideLab.Open(transform, Ctx, _player, _ladder, _camera, _bursts, _fresh, Refit, () =>
            {
                _lab = null;
                _wilds.Show(true);
                _player.Body.Punch(1f);
                _wilds.Startle(_player.Position, _ladder.Size * 6f);
                Sfx.Play(Sound.Hatch, 0.6f);
                ShowSize();
            });
        }

        void OnGrew(int index)
        {
            var size = _ladder.Current;
            Session.Lineage.Generation++;
            Ctx.Rig.Pulse(1f);
            Ctx.Rig.Shake(0.4f);
            _camera.Kick(1.2f);
            _bursts.Emit(_player.Centre, 50, Session.Player.Primary, _ladder.Size * 3f, _ladder.Size * 0.2f, 1f, false);
            _bursts.Emit(_player.Centre, 30, Palette.Accent, _ladder.Size * 5f, _ladder.Size * 0.1f, 0.7f, true);
            Sfx.Play(Sound.Levelup, 0.9f);
            Ctx.Hud.Banner(size.Title, size.Epithet);
            Ctx.Hud.Log($"The line grows: {size.Title.ToLowerInvariant()}.");
            Session.Chronicle.Write($"Generation {Session.Lineage.Generation}: the line grew to the size of {size.Title.ToLowerInvariant()}.");
            _toldGrow = false;
        }

        void OnDiscovered(PartKind kind)
        {
            var info = PartCatalog.Info(kind);
            string name = _ladder.Current.Jointed ? info.CreatureName : info.CellName;
            _fresh.Add(kind);
            Ctx.Hud.Log($"Discovered: {name}. Tab to evolve.");
            Ctx.Hud.Float(_player.Centre, name, Palette.Amber, 26, 1.6f);
            _bursts.Rise(_player.Centre, 14, Palette.Amber, Vector3.up * _ladder.Size * 2f, _ladder.Size * 0.12f, 1.2f);
            Sfx.Play(Sound.Sparkle, 0.8f);
            string what = string.IsNullOrEmpty(info.TideBlurb) ? info.Blurb : info.TideBlurb;
            _guide.Announce(new Lesson
            {
                Header = "Adaptation discovered",
                Accent = Palette.Amber,
                Title = name,
                Body = $"{what} Built from {info.PoolCost.ToRichText()}. TAB opens the genome editor.",
                MinTime = 4.5f,
            });
        }

        // ---- Finding genes -----------------------------------------------------------------------

        /// <summary>Crossing new water turns up husks, once the hunters are about; sitting still finds nothing.</summary>
        void Explore(float dt)
        {
            var pos = _player.Position;
            float step = Flat(pos - _lastPosition).magnitude;
            _lastPosition = pos;
            if (!_player.Alive || step > _ladder.Size * 20f) return;
            _travelled += step / _ladder.Size;
            _discovery.Travel(pos, _ladder.Size);

            _huskRetry -= dt;
            if (_huskRetry > 0f) return;
            if (_firstHuskWanted)
            {
                _huskRetry = 0.5f;
                if (LayHusk(true)) _firstHuskWanted = false;
            }
            else if (_wilds.HuntersWelcome && _discovery.HuskDue)
            {
                _huskRetry = 1f;
                if (LayHusk(false)) Ctx.Hud.Log("Something pale glints in the deep water: the husk of an older line.");
            }
        }

        bool LayHusk(bool nearby)
        {
            var kind = _discovery.NextHusk();
            if (!kind.HasValue) return true;
            if (_wilds.PlaceHusk(kind.Value, _camera.View, nearby)) return true;
            _discovery.Release(kind.Value);
            return false;
        }

        void OnFound(PartKind kind, bool husk, Vector3 at)
        {
            if (husk) _huskTaken = true;
            Ctx.Rig.Pulse(0.5f);
            _bursts.Emit(at, 30, Palette.Amber, _ladder.Size * 3f, _ladder.Size * 0.12f, 0.8f, true);
            _player.Body.Punch(0.8f);
            if (_discovery.Collect(kind))
            {
                // A husk is a body's remains: it gives back what its gene costs, so the gene can be built at once.
                if (husk)
                {
                    var price = PartCatalog.Info(kind).PoolCost;
                    Session.Nutrients += price;
                    Ctx.Hud.Float(at, $"+{price.ToRichText(names: false)}", Palette.Amber, 20);
                }
                return;
            }
            // Already known: what the gene was built from is still worth something.
            Gain(Nutrient.Lumen, 2, at);
            Sfx.Play(Sound.Pop, 0.5f);
        }

        /// <summary>What a killed creature leaves behind, if anything. Hunters always carry a gene worth having.</summary>
        void DropGene(Denizen d)
        {
            var t = Tuning;
            float chance = d.Kind == Denizen.Role.Hunter ? t.HunterDrop : d.Kind == Denizen.Role.Peer ? t.PeerDrop : t.PreyDrop;
            var kind = _discovery.DropFrom(d.Species?.Genome, chance, d.Kind == Denizen.Role.Hunter);
            if (!kind.HasValue) return;
            // Left a little to one side of the kill, so it is seen before it is taken.
            var away = Flat(d.Centre - _player.Position);
            var at = d.Centre + (away.sqrMagnitude > 0.0001f ? away.normalized : Vector3.forward) * _ladder.Size * 0.9f;
            _wilds.Drop(kind.Value, at);
            Sfx.Play(Sound.Sparkle, 0.5f, 1.3f);
        }

        void OnGaveUp(Denizen d)
        {
            _hunterGaveUp = true;
            var to = Flat(d.transform.position - _player.Position);
            if (to.magnitude < _camera.View * 1.4f) Ctx.Hud.Float(d.Centre, "gave up", Palette.Dim, 18, 1f);
        }

        // ---- Feeding and harm --------------------------------------------------------------------

        void Gain(Nutrient n, int amount, Vector3 at)
        {
            var bag = Session.Nutrients;
            bag[n] += amount;
            Session.Nutrients = bag;
            Ctx.Hud.Float(at, $"+{amount} {NutrientBag.Name(n)}", Palette.ForNutrient(n), n == Nutrient.Protein ? 26 : 20);
        }

        void OnAteMote(Vector3 at, Nutrient n, Color colour)
        {
            Gain(n, 1, at);
            _tasted.Add(n);
            if (n != Nutrient.Mineral) Session.Lineage.PlantsEaten++;
            _player.Body.Punch(0.25f);
            _bursts.Emit(at, 5, colour, _ladder.Size * 1.5f, _ladder.Size * 0.12f, 0.35f, false);
            Sfx.Play(n == Nutrient.Mineral ? Sound.Step : Sound.Pop, 0.3f, Pitch() * 1.2f);
        }

        void OnAteCreature(Denizen d)
        {
            int protein = SizeRules.Meal(_player.Size, d.Size);
            Gain(Nutrient.Protein, protein, d.Centre);
            Session.Lineage.MeatEaten++;
            Session.Lineage.Kills++;
            if (d.Species != null) Session.Species.RecordKill(d.Species);
            DropGene(d);
            _player.Body.Punch(0.6f);
            _bursts.Emit(d.Centre, 14, d.Colour, d.Size * 3f, d.Size * 0.25f, 0.5f, false);
            Ctx.Rig.HitStop(0.035f);
            Ctx.Rig.Shake(0.08f);
            Sfx.Play(Sound.Chomp, 0.6f, Pitch());
        }

        void OnKilled(Denizen d)
        {
            Session.Lineage.Kills++;
            if (d.Species != null) Session.Species.RecordKill(d.Species);
            DropGene(d);
            _bursts.Emit(d.Centre, 14, d.Colour, d.Size * 3f, d.Size * 0.25f, 0.5f, false);
            Sfx.Play(Sound.Thud, 0.5f, Pitch());
        }

        void OnHunterFed(Denizen hunter, Vector3 at)
        {
            _bursts.Emit(at, 10, Palette.MeatFood, hunter.Size * 2f, hunter.Size * 0.15f, 0.5f, false);
            var to = at - _player.Position;
            to.y = 0f;
            if (to.magnitude < _camera.View * 1.6f) Sfx.Play(Sound.Chomp, 0.4f, 0.7f);
        }

        void OnBitten(Denizen d)
        {
            if (!_player.Bite(Tuning.BiteDamage, d.Centre)) return;
            // Hit and run: a hunter that has bitten backs off, which gives the bitten a moment to flee.
            d.Frighten(1.6f);
            var kit = _player.Kit;
            if (kit.HasSpines)
            {
                d.Health -= Tuning.SpineDamage * kit.Traits.Thorns / 7f;
                d.Knock((d.transform.position - _player.Position).normalized * d.Size * 3f, 1f);
                d.Frighten(4f);
                _bursts.Emit(d.Centre, 8, Session.Player.Secondary, d.Size * 2f, d.Size * 0.15f, 0.4f, false);
                Sfx.Play(Sound.Sparkle, 0.5f, 0.8f);
            }
        }

        void OnHurt(Vector3 from)
        {
            Sfx.Play(Sound.Hurt, 0.7f, Pitch());
            Ctx.Rig.Shake(0.3f);
            Ctx.Rig.HitStop(0.06f);
            _bursts.Emit(_player.Centre, 10, Palette.Rose, _ladder.Size * 2.5f, _ladder.Size * 0.18f, 0.45f, false);
        }

        void OnDied()
        {
            Session.Lineage.Deaths++;
            Session.Lineage.Generation++;
            Session.Nutrients = Session.Nutrients.Scaled(1f - Tuning.DeathNutrientLoss);
            _bursts.Emit(_player.Centre, 40, Session.Player.Primary, _ladder.Size * 4f, _ladder.Size * 0.3f, 0.9f, false);
            Ctx.Rig.Shake(0.6f);
            Ctx.Rig.Pulse(0.5f);
            Sfx.Play(Sound.Death, 0.8f);
            Ctx.Hud.Log($"Torn apart, and some of what you held is lost. Generation {Session.Lineage.Generation} carries on.");
        }

        void OnRevived()
        {
            // Pulling yourself together clears a little space, so a death never becomes a loop.
            _wilds.Startle(_player.Position, _ladder.Size * 14f);
            _bursts.Emit(_player.Centre, 20, Session.Player.Primary, _ladder.Size * 3f, _ladder.Size * 0.15f, 0.6f, false);
            Sfx.Play(Sound.Hatch, 0.5f);
        }

        void OnDashed()
        {
            _dashed = true;
            Sfx.Play(Sound.Dash, 0.5f, Pitch());
            _bursts.Emit(_player.Centre - _player.Forward * _ladder.Size * 0.5f, 8, Palette.Accent, _ladder.Size * 1.5f, _ladder.Size * 0.1f, 0.3f, false);
            var kit = _player.Kit;
            if (!kit.HasVenom) return;
            // A gland empties as the body bolts, leaving a cloud where it was.
            float radius = Tuning.VenomRadius * _ladder.Size;
            _wilds.Poison(_player.Centre, radius, Tuning.VenomDamage * kit.Traits.Venom / 6f);
            _bursts.Emit(_player.Centre, 24, Palette.Violet, radius * 1.2f, _ladder.Size * 0.2f, 0.9f, false);
        }

        void OnSnapped(Vector3 at, Vector3 dir)
        {
            _snapped = true;
            Sfx.Play(Sound.Whoosh, 0.6f, 1.3f);
            float jaws = Mathf.Max(1f, Session.PlayerTraits.Bite / 10f);
            _wilds.Strike(at, dir, Tuning.SnapReach * _ladder.Size, Tuning.SnapDamage * jaws);
        }

        void OnGullStrike(Vector3 at, float reach)
        {
            Sfx.Play(Sound.Thud, 0.8f, 0.8f);
            Ctx.Rig.Shake(0.35f);
            _bursts.Emit(at, 18, Palette.Sand, reach * 3f, reach * 0.2f, 0.6f, false);
            var to = _player.Position - at;
            to.y = 0f;
            if (to.magnitude < reach) _player.Bite(Tuning.GullDamage, at);
            Ctx.Hud.SetHint(BaseHint());
        }

        void OnMoodShift(Mood mood)
        {
            _moodShifts++;
            Ctx.Hud.Log($"The planet turns {mood.ToString().ToLowerInvariant()}.");
        }

        /// <summary>Sunlight on the body, and the moment there is enough held to grow.</summary>
        void Watch(float dt)
        {
            if (!_player.Alive) return;
            if (_player.Basking > 0f && Random.value < dt * 6f)
                _bursts.Rise(_player.Centre, 1, Palette.LumenFood, Vector3.up * _ladder.Size, _ladder.Size * 0.12f, 1f);
            // With the field notes on, they introduce growing themselves once the editor is known.
            if (!_toldGrow && (!Guidance || _labOpened) && _ladder.CanGrow(Session.Nutrients))
            {
                _toldGrow = true;
                Ctx.Hud.Log($"Enough held to grow to {_ladder.Next.Title.ToLowerInvariant()}. Tab to evolve.");
                Ctx.Hud.SetHint("You can afford to grow. Tab opens the genome editor.");
                Sfx.Play(Sound.Note, 0.5f);
            }
        }

        // ---- The shore ---------------------------------------------------------------------------

        void WatchTheShore(float dt)
        {
            _shoreHintCool -= dt;
            if (!_player.InWater && !_ashoreOnce)
            {
                _ashoreOnce = true;
                Ctx.Hud.Banner("Ashore", "The air is thin, and it dries you");
                Ctx.Hud.Log("The line walks out of the sea.");
                Session.Chronicle.Write($"Generation {Session.Lineage.Generation} walked out of the sea.");
                Ctx.Rig.Pulse(0.6f);
                Sfx.Play(Sound.Horn, 0.6f);
            }
            var kit = _player.Kit;
            if (!kit.CanWalk && _shoreHintCool <= 0f && NearLand(_player.Position, _ladder.Size * 1.2f))
            {
                _shoreHintCool = 8f;
                string why = kit.WhyNotAshore(_ladder.Current, Tuning.LegsToWalk);
                Ctx.Hud.SetHint($"The water ends here. {why}");
                if (!_warnedShore) Ctx.Hud.Log($"The water ends here. Not yet. {why}");
                _warnedShore = true;
            }
            if (kit.CanWalk && !_ending && Flat(_player.Position - _land.Goal).magnitude < Tuning.GoalRadius) StartCoroutine(Ending());
        }

        bool NearLand(Vector3 p, float r) =>
            !_land.IsWater(p + Vector3.right * r) || !_land.IsWater(p - Vector3.right * r) ||
            !_land.IsWater(p + Vector3.forward * r) || !_land.IsWater(p - Vector3.forward * r);

        /// <summary>Once the body can walk, a faint arrowhead at its feet points to the cairn.</summary>
        void PointHome()
        {
            bool show = _player.Kit.CanWalk && _player.Alive;
            _pointer.gameObject.SetActive(show);
            if (!show) return;
            var to = Flat(_land.Goal - _player.Position);
            if (to.sqrMagnitude < 1f) return;
            float size = _ladder.Size;
            _pointer.position = _player.Position + to.normalized * size * 1.1f + Vector3.up * size * 0.05f;
            _pointer.rotation = Quaternion.LookRotation(to.normalized);
            _pointer.localScale = Vector3.one * size * (0.4f + Mathf.Sin(Time.time * 4f) * 0.04f);
        }

        // ---- The end -----------------------------------------------------------------------------

        IEnumerator Ending()
        {
            _ending = true;
            _player.Held = true;
            _pointer.gameObject.SetActive(false);
            Ctx.Hud.SetHint("");
            Sfx.Play(Sound.Hatch, 0.9f);
            LayEggs();
            Ctx.Hud.Banner("Above the tideline", "Eggs in the warm sand");
            Ctx.Hud.Log("Eggs laid on the dunes, above the reach of the sea.");
            Session.Chronicle.Write($"Generation {Session.Lineage.Generation} laid its eggs above the tideline.");

            var line = new GameObject("Trail");
            line.transform.SetParent(transform, false);
            line.AddComponent<MeshFilter>();
            line.AddComponent<MeshRenderer>().sharedMaterial = Materials.Glow;

            float from = _camera.View;
            var start = _camera.Focus;
            var centre = Vector3.Lerp(_trail.Centre, _land.Goal, 0.3f);
            float time = Tuning.EndingTime;
            for (float t = 0f; t < time; t += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((t - 1.5f) / (time - 2.5f)));
                float view = Mathf.Lerp(from, Tuning.EndingView, k);
                _camera.Frame(Time.deltaTime, Vector3.Lerp(start, centre, k), view, 30f);
                line.GetComponent<MeshFilter>().sharedMesh = _trail.Draw(view * 0.012f, view * 0.01f, Mathf.Clamp01((t - 2f) / (time - 3f)));
                if (t > 2.5f && t - Time.deltaTime <= 2.5f)
                    Ctx.Hud.Banner("The long way up", $"{_ladder.Index + 1} sizes, {Session.Player.Parts.Count} genes, {Session.Lineage.Generation} generations");
                yield return null;
            }
            // Let the whole journey sit on screen until the player is ready to read the record.
            Ctx.Hud.SetHint("Space to carry on");
            for (float t = 0f; t < 30f; t += Time.unscaledDeltaTime)
            {
                var kb = Keyboard.current;
                if (t > 1f && kb != null && (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame)) break;
                yield return null;
            }
            Ctx.Hud.SetHint("");
            Finish();
        }

        void LayEggs()
        {
            var at = _player.Position;
            float size = _ladder.Size;
            for (int i = 0; i < 9; i++)
            {
                var off = Quaternion.Euler(0f, i * 40f + Random.Range(-10f, 10f), 0f) * Vector3.forward * size * Random.Range(0.4f, 1.1f);
                var (egg, paint) = Sculpt.Make("Egg", transform, Mesh3D.Ball(), Materials.Creature, Color.Lerp(Palette.PaleStone, Session.Player.Secondary, 0.3f), true);
                egg.transform.position = _land.Surface(at + off) + Vector3.up * size * 0.1f;
                egg.transform.localScale = new Vector3(0.18f, 0.15f, 0.22f) * size;
                paint.Glow(Palette.Amber * 0.15f);
                egg.AddComponent<PopIn>().Duration = 0.3f + i * 0.08f;
            }
            _bursts.Rise(at, 30, Palette.Amber, Vector3.up * size * 2f, size * 0.15f, 2f);
            Ctx.Rig.Pulse(0.8f);
        }

        // ---- HUD ---------------------------------------------------------------------------------

        void ShowSize()
        {
            var size = _ladder.Current;
            var hud = Ctx.Hud;
            hud.SetStage(_ladder.Index + 1, size.Title, size.Blurb);
            hud.SetCaption(size.Epithet);
            hud.SetVitalNames("Vigor", _player.Kit.CanWalk ? "To the dunes" : _ladder.IsFinal ? "Fully grown" : "Next size");
            // The editor has its own line of help at the foot of the screen.
            hud.SetHint(_lab == null ? BaseHint() : "");
        }

        /// <summary>The controls this body has, as a line at the foot of the screen.</summary>
        string BaseHint()
        {
            var kit = _player.Kit;
            var hint = "WASD or hold the left mouse button to move  ·  Tab: genome editor";
            if (kit.CanDash) hint += "  ·  Space: dash";
            if (kit.CanSnap) hint += "  ·  Right mouse or F: snap";
            return hint;
        }

        void UpdateHud()
        {
            var hud = Ctx.Hud;
            hud.SetVigor(_player.Vigor);
            if (_player.Kit.CanWalk)
            {
                float inland = Mathf.Max(0f, _land.Inland(_player.Position));
                hud.SetAwakening(inland / Mathf.Max(1f, Tuning.GoalInland));
            }
            else hud.SetAwakening(_ladder.Readiness(Session.Nutrients));
            Ctx.Rig.SetDanger(Mathf.Clamp01(1f - _player.Vigor * 1.6f));
        }

        float Pitch() => Mathf.Lerp(1.35f, 0.7f, _ladder.Index / Mathf.Max(1f, _ladder.Count - 1f));

        const HudPart AllHud = HudPart.Summary | HudPart.Vigor | HudPart.Growth | HudPart.Wallet | HudPart.Readouts | HudPart.Log | HudPart.Hint;

        // ---- What the field notes ask about (ITideLessons) ---------------------------------------

        public bool Guidance => Session.Guidance;
        public bool Calm => _player.Alive && _lab == null && !_ending;
        public float Travelled => _travelled;
        public bool Tasted(Nutrient n) => _tasted.Contains(n);
        public bool HuskTaken => _huskTaken;
        public bool LabOpened => _labOpened;
        public bool HunterNear => _wilds.HunterChasing;
        public bool HunterGaveUp => _hunterGaveUp;
        public bool DropNear => _wilds.RelicNear(_camera.View * 1.2f, false);
        public bool CanAffordGrowth => _ladder.CanGrow(Session.Nutrients);
        public bool HasJets => _player.Kit.CanDash;
        public bool Dashed => _dashed;
        public bool CanSnap => _player.Kit.CanSnap;
        public bool Snapped => _snapped;
        public int MoodShifts => _moodShifts;

        public void OfferFoods()
        {
            foreach (var n in new[] { Nutrient.Sugar, Nutrient.Mineral, Nutrient.Lumen })
                if (!Tasted(n)) _wilds.Offer(n, 4, _camera.View);
        }

        public void PlaceFirstHusk() => _firstHuskWanted = true;

        public void WelcomeHunters() => _wilds.HuntersWelcome = true;

        /// <summary>The trail is drawn in a saturated version of the body's own colour.</summary>
        static Color TrailColour(Genome genome)
        {
            Color.RGBToHSV(genome.Primary, out float h, out float s, out _);
            return Color.HSVToRGB(h, Mathf.Max(s, 0.65f), 1f);
        }

        static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);
    }
}
