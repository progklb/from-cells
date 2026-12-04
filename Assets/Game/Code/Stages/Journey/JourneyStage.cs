using System.Collections;
using Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace LongMemory
{
    /// <summary>
    /// The tide: one continuous chapter, seen through one isometric camera, in which a single creature
    /// grows from a cell in a tidal pool through plankton, krill and shrimp to a crawler that walks up
    /// the beach to lay its eggs on the dunes. The world does not cut away between forms; it widens.
    /// Orchestrates the world, the player, the life around it, the gulls and the camera.
    /// </summary>
    public sealed partial class JourneyStage : Stage, IDevControls
    {
        static JourneySettings Tuning => JourneySettings.Instance;

        TideLand _land;
        TideWorld _world;
        LifeCycle _life;
        Wanderer _player;
        Wilds _wilds;
        Gulls _gulls;
        IsoCamera _camera;
        Bursts _bursts;
        Transform _pointer;
        readonly Trail _trail = new Trail();
        bool _changing, _ending, _ashoreOnce, _warnedShore;
        float _shoreHintCool;

        public override bool AllowPause => !_ending;

        protected override void OnBegin()
        {
            if (Tuning.Forms.Count == 0)
            {
                Debug.LogError("JourneySettings has no forms. Run From Cells > Create Default Life Forms.");
                Finish();
                return;
            }
            _land = new TideLand(Session.WorldSeed);
            _world = TideWorld.Create(transform, _land, Session.WorldSeed);
            _life = new LifeCycle(Tuning.Forms);
            _bursts = Bursts.Create(transform, Materials.Shard);

            _player = Wanderer.Create(transform, _life, _land, Ctx.Rig.Camera, Vector3.zero);
            _wilds = Wilds.Create(transform, _land, Session.Species, _player, _life, Session.WorldSeed + 1);
            _gulls = Gulls.Create(transform, _player, _land);
            _camera = new IsoCamera(Ctx.Rig, Ctx.Visuals, _player.Position, _life.Size * Tuning.ViewInBodies * 0.35f);
            var (pointer, _) = Sculpt.Make("Pointer", transform, TideMeshes.Chevron(), Materials.Glow, new Color(Palette.Amber.r, Palette.Amber.g, Palette.Amber.b, 0.55f));
            _pointer = pointer.transform;

            _life.Ripened += OnRipened;
            _player.Hurt += OnHurt;
            _player.Died += OnDied;
            _player.Revived += OnRevived;
            _player.Dashed += OnDashed;
            _player.Snapped += OnSnapped;
            _wilds.AteMote += OnAteMote;
            _wilds.AteCreature += OnAteCreature;
            _wilds.Bit += OnBitten;
            _wilds.Clanged += d => { Sfx.Play(Sound.Thud, 0.6f); Ctx.Rig.Shake(0.15f); };
            _gulls.Spotted += () => { Sfx.Play(Sound.Whoosh, 0.5f, 0.7f); Ctx.Hud.SetHint("A shadow. Move."); };
            _gulls.Struck += OnGullStrike;
            Session.Climate.Shifted += OnMoodShift;

            var hud = Ctx.Hud;
            hud.ShowVitals(true);
            hud.SetRevealed(HudPart.Summary | HudPart.Vigor | HudPart.Growth | HudPart.Readouts | HudPart.Log | HudPart.Hint);
            hud.SetVitalNames("Vigor", "Growth");
            ShowForm();
            hud.Log($"Life begins in a tidal pool on {Session.Planet.Name}.");
            Session.Chronicle.Write($"Life began in a tidal pool on {Session.Planet.Name}.");
        }

        void OnDestroy()
        {
            _camera?.Release();
            _trail.Dispose();
            if (Session != null) Session.Climate.Shifted -= OnMoodShift;
        }

        void Update()
        {
            if (_land == null) return;
            float dt = Time.deltaTime;
            Session.Climate.Tick(dt);
            _player.Tick(dt);
            if (!_ending)
            {
                _wilds.Tick(dt, _camera.View);
                _gulls.Tick(dt);
                _camera.Follow(dt, _player.Position, _player.Velocity, _life.Size);
                Bask(dt);
                WatchTheShore(dt);
                _trail.Record(_player.Position, _life.Size * 1.5f, TrailColour(_life.Form));
                PointHome();
            }
            _world.Tick(_camera.Focus, _camera.View, Ctx.Visuals.CurrentPool());
            UpdateHud();
        }

        // ---- Feeding and harm --------------------------------------------------------------------

        void OnAteMote(Vector3 at, float growth, Color colour)
        {
            _life.Feed(growth);
            Session.Lineage.PlantsEaten++;
            _player.Body.Punch(0.25f);
            _bursts.Emit(at, 5, colour, _life.Size * 1.5f, _life.Size * 0.12f, 0.35f, false);
            Sfx.Play(Sound.Pop, 0.3f, Pitch() * 1.2f);
        }

        void OnAteCreature(Denizen d)
        {
            float growth = SizeRules.Meal(_player.Size, d.Size);
            _life.Feed(growth);
            Session.Lineage.MeatEaten++;
            Session.Lineage.Kills++;
            if (d.Species != null) Session.Species.RecordKill(d.Species);
            _player.Body.Punch(0.6f);
            _bursts.Emit(d.Centre, 14, d.Colour, d.Size * 3f, d.Size * 0.25f, 0.5f, false);
            Ctx.Hud.Float(d.Centre, $"+{growth:0}", Palette.Mint, 20);
            Ctx.Rig.HitStop(0.035f);
            Ctx.Rig.Shake(0.08f);
            Sfx.Play(Sound.Chomp, 0.6f, Pitch());
        }

        void OnBitten(Denizen d)
        {
            if (!_player.Bite(Tuning.BiteDamage, d.Centre)) return;
            // Hit and run: a hunter that has bitten backs off, which gives the bitten a moment to flee.
            d.Frighten(1.6f);
            if (_life.Has(Knack.Spines))
            {
                d.Health -= Tuning.SpineDamage;
                d.Knock((d.transform.position - _player.Position).normalized * d.Size * 3f, 1f);
                d.Frighten(4f);
                _bursts.Emit(d.Centre, 8, _life.Form.Accent, d.Size * 2f, d.Size * 0.15f, 0.4f, false);
                Sfx.Play(Sound.Sparkle, 0.5f, 0.8f);
            }
        }

        void OnHurt(Vector3 from)
        {
            Sfx.Play(Sound.Hurt, 0.7f, Pitch());
            Ctx.Rig.Shake(0.3f);
            Ctx.Rig.HitStop(0.06f);
            _bursts.Emit(_player.Centre, 10, Palette.Rose, _life.Size * 2.5f, _life.Size * 0.18f, 0.45f, false);
        }

        void OnDied()
        {
            Session.Lineage.Deaths++;
            Session.Lineage.Generation++;
            _life.Lose(Tuning.DeathGrowthLoss);
            _bursts.Emit(_player.Centre, 40, _life.Form.Body, _life.Size * 4f, _life.Size * 0.3f, 0.9f, false);
            Ctx.Rig.Shake(0.6f);
            Ctx.Rig.Pulse(0.5f);
            Sfx.Play(Sound.Death, 0.8f);
            Ctx.Hud.Log($"Torn apart. Generation {Session.Lineage.Generation} carries on.");
        }

        void OnRevived()
        {
            // Pulling yourself together clears a little space, so a death never becomes a loop.
            _wilds.Startle(_player.Position, _life.Size * 14f);
            _bursts.Emit(_player.Centre, 20, _life.Form.Body, _life.Size * 3f, _life.Size * 0.15f, 0.6f, false);
            Sfx.Play(Sound.Hatch, 0.5f);
        }

        void OnDashed()
        {
            Sfx.Play(Sound.Dash, 0.5f, Pitch());
            _bursts.Emit(_player.Centre - _player.Forward * _life.Size * 0.5f, 8, Palette.Accent, _life.Size * 1.5f, _life.Size * 0.1f, 0.3f, false);
        }

        void OnSnapped(Vector3 at, Vector3 dir)
        {
            Sfx.Play(Sound.Whoosh, 0.6f, 1.3f);
            _wilds.Strike(at, dir, Tuning.SnapReach * _life.Size, Tuning.SnapDamage);
        }

        void OnGullStrike(Vector3 at, float reach)
        {
            Sfx.Play(Sound.Thud, 0.8f, 0.8f);
            Ctx.Rig.Shake(0.35f);
            _bursts.Emit(at, 18, Palette.Sand, reach * 3f, reach * 0.2f, 0.6f, false);
            var to = _player.Position - at;
            to.y = 0f;
            if (to.magnitude < reach) _player.Bite(Tuning.GullDamage, at);
            Ctx.Hud.SetHint(_life.Form.Hint);
        }

        void Bask(float dt)
        {
            if (_player.Basking <= 0f || _changing) return;
            _life.Feed(Tuning.BaskGrowth * _player.Basking * dt);
            if (Random.value < dt * 6f)
                _bursts.Rise(_player.Centre, 1, Palette.LumenFood, Vector3.up * _life.Size, _life.Size * 0.12f, 1f);
        }

        void OnMoodShift(Mood mood) => Ctx.Hud.Log($"The planet turns {mood.ToString().ToLowerInvariant()}.");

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
            if (!_life.Form.CanWalk && _shoreHintCool <= 0f && NearLand(_player.Position, _life.Size * 1.2f))
            {
                _shoreHintCool = 8f;
                if (!_warnedShore) Ctx.Hud.Log("The water ends here. Not yet.");
                _warnedShore = true;
            }
            if (_life.IsFinal && !_ending && Flat(_player.Position - _land.Goal).magnitude < Tuning.GoalRadius) StartCoroutine(Ending());
        }

        bool NearLand(Vector3 p, float r) =>
            !_land.IsWater(p + Vector3.right * r) || !_land.IsWater(p - Vector3.right * r) ||
            !_land.IsWater(p + Vector3.forward * r) || !_land.IsWater(p - Vector3.forward * r);

        /// <summary>Once the body can walk, a faint arrowhead at its feet points to the cairn.</summary>
        void PointHome()
        {
            bool show = _life.IsFinal && _player.Alive;
            _pointer.gameObject.SetActive(show);
            if (!show) return;
            var to = Flat(_land.Goal - _player.Position);
            if (to.sqrMagnitude < 1f) return;
            float size = _life.Size;
            _pointer.position = _player.Position + to.normalized * size * 1.1f + Vector3.up * size * 0.05f;
            _pointer.rotation = Quaternion.LookRotation(to.normalized);
            _pointer.localScale = Vector3.one * size * (0.4f + Mathf.Sin(Time.time * 4f) * 0.04f);
        }

        // ---- Changing form -----------------------------------------------------------------------

        void OnRipened()
        {
            if (_changing || _ending) return;
            StartCoroutine(Metamorphosis());
        }

        IEnumerator Metamorphosis()
        {
            _changing = true;
            Ctx.Hud.SetHint("Something is changing.");
            Sfx.Play(Sound.Shift, 0.6f);
            // A beat of warning: the body shivers and glows while the world slows around it.
            for (float t = 0f; t < 0.9f; t += Time.unscaledDeltaTime)
            {
                Ctx.Rig.SetTimeScale(Mathf.Lerp(1f, 0.3f, t / 0.9f));
                _player.Body.Flash(0.3f + Mathf.PingPong(t * 4f, 0.5f));
                if (Random.value < 0.5f) _bursts.Rise(_player.Centre, 1, _life.Next.Body, Vector3.up * _life.Size * 2f, _life.Size * 0.15f, 0.8f);
                yield return null;
            }

            var from = _life.Form;
            _life.Advance();
            var old = _player.Wear(_life.Form);
            if (old != null) StartCoroutine(Dissolve(old));
            _player.Body.Punch(1.2f);
            _player.Body.Flash(1f);
            _player.Mend(1f);

            Ctx.Rig.HitStop(0.12f);
            Ctx.Rig.Pulse(1f);
            Ctx.Rig.Shake(0.5f);
            _camera.Kick(1.6f);
            _bursts.Emit(_player.Centre, 50, _life.Form.Body, _life.Size * 5f, _life.Size * 0.25f, 1f, false);
            _bursts.Emit(_player.Centre, 30, Palette.Accent, _life.Size * 8f, _life.Size * 0.12f, 0.7f, true);
            _wilds.Startle(_player.Position, _life.Size * 6f);
            Sfx.Play(Sound.Levelup, 0.9f);

            Session.Lineage.Generation++;
            Ctx.Hud.Banner(_life.Form.Title, _life.Form.Epithet);
            Ctx.Hud.Log($"{from.Title} becomes {_life.Form.Title}.");
            Session.Chronicle.Write($"Generation {Session.Lineage.Generation}: the line became {_life.Form.Title.ToLowerInvariant()}.");
            ShowForm();

            for (float t = 0f; t < 0.8f; t += Time.unscaledDeltaTime)
            {
                Ctx.Rig.SetTimeScale(Mathf.Lerp(0.3f, 1f, t / 0.8f));
                yield return null;
            }
            Ctx.Rig.SetTimeScale(1f);
            _changing = false;
        }

        IEnumerator Dissolve(FormBody old)
        {
            var start = old.transform.localScale;
            for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / 0.35f)
            {
                if (old == null) yield break;
                old.transform.localScale = start * (1f - Ease.OutCubic(t));
                yield return null;
            }
            if (old != null) Destroy(old.gameObject);
        }

        void ShowForm()
        {
            var f = _life.Form;
            Ctx.Hud.SetStage(_life.Index + 1, f.Title, f.Blurb);
            Ctx.Hud.SetCaption(f.Epithet);
            Ctx.Hud.SetVitalNames("Vigor", _life.IsFinal ? "To the dunes" : "Growth");
            Ctx.Hud.SetHint(f.Hint);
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
                if (t > 2.5f && t - Time.deltaTime <= 2.5f) Ctx.Hud.Banner("The long way up", $"{_life.Count} bodies, {Session.Lineage.Generation} generations");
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
            for (int i = 0; i < 9; i++)
            {
                var off = Quaternion.Euler(0f, i * 40f + Random.Range(-10f, 10f), 0f) * Vector3.forward * _life.Size * Random.Range(0.4f, 1.1f);
                var (egg, paint) = Sculpt.Make("Egg", transform, Mesh3D.Ball(), Materials.Creature, Color.Lerp(Palette.PaleStone, Color.white, 0.4f), true);
                egg.transform.position = _land.Surface(at + off) + Vector3.up * _life.Size * 0.1f;
                egg.transform.localScale = new Vector3(0.18f, 0.15f, 0.22f) * _life.Size;
                paint.Glow(Palette.Amber * 0.15f);
                egg.AddComponent<PopIn>().Duration = 0.3f + i * 0.08f;
            }
            _bursts.Rise(at, 30, Palette.Amber, Vector3.up * _life.Size * 2f, _life.Size * 0.15f, 2f);
            Ctx.Rig.Pulse(0.8f);
        }

        // ---- HUD ---------------------------------------------------------------------------------

        void UpdateHud()
        {
            var hud = Ctx.Hud;
            hud.SetVigor(_player.Vigor);
            if (_life.IsFinal)
            {
                float inland = Mathf.Max(0f, _land.Inland(_player.Position));
                hud.SetAwakening(inland / Mathf.Max(1f, Tuning.GoalInland));
            }
            else hud.SetAwakening(_life.Progress);
            Ctx.Rig.SetDanger(Mathf.Clamp01(1f - _player.Vigor * 1.6f));
        }

        float Pitch() => Mathf.Lerp(1.35f, 0.7f, _life.Index / Mathf.Max(1f, _life.Count - 1f));

        /// <summary>Each form draws its stretch of the trail in a saturated version of its own colour.</summary>
        static Color TrailColour(LifeForm form)
        {
            Color.RGBToHSV(form.Body, out float h, out float s, out _);
            return Color.HSVToRGB(h, Mathf.Max(s, 0.65f), 1f);
        }

        static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);
    }
}
