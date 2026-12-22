using System;
using System.Collections.Generic;
using Groundwork.Motion;
using UnityEngine;
using Core;

namespace LongMemory
{
    /// <summary>
    /// The moment the player learns that bodies change. Play pauses for you (not for the pool), the
    /// camera drifts to a larger hunter taking a grazer, and three lines of caption make the point. Each
    /// caption stays until the player holds a key to continue (see <see cref="HoldToContinue"/>), and the
    /// camera only returns once the last has been read.
    /// Afterwards the hunter is an ordinary wild cell again.
    /// </summary>
    public sealed class WitnessScene
    {
        enum Step { Approach, Hunt, Feeding, Return, Done }

        static float ApproachTime => PoolSettings.Instance.ApproachTime;
        static float HuntLimit => PoolSettings.Instance.HuntLimit;
        static float FeedTime => PoolSettings.Instance.FeedTime;
        static float ReturnTime => PoolSettings.Instance.ReturnTime;

        readonly PoolWorld _world;
        readonly Letterbox _bars;
        readonly Organism _hunter, _prey;
        readonly Action _finished;
        readonly Queue<string> _captions = new Queue<string>();
        readonly HoldToContinue _hold = new HoldToContinue();
        /// <summary>A caption is on screen and hasn't been read yet.</summary>
        bool _waiting;
        Step _step;
        float _time;

        public bool Done => _step == Step.Done;
        /// <summary>Where the camera should look, and how much of the camera's time is the scene's (0..1).</summary>
        public Vector2 Focus { get; private set; }
        public float Weight { get; private set; }
        public string HunterName => _hunter != null ? _hunter.Species.Name : "A hunter";

        WitnessScene(PoolWorld world, Letterbox bars, Organism hunter, Organism prey, Action finished)
        {
            _world = world;
            _bars = bars;
            _hunter = hunter;
            _prey = prey;
            _finished = finished;
        }

        /// <summary>
        /// Sets up the scene some way off from the player. spawn(species, radius, at) makes a wild cell.
        /// Returns null if the pool has no hunter and grazer to cast.
        /// </summary>
        public static WitnessScene Stage(PoolWorld world, Letterbox bars, Func<Species, float, Vector2, Organism> spawn, Action finished)
        {
            var player = world.Player;
            var registry = world.Session.Species;
            var hunterSpecies = registry.Pick(world.Session.Rng, s => s.Niche == Niche.Hunter && s.Genome.Has(PartKind.Jaw));
            var preySpecies = registry.Pick(world.Session.Rng, s => s.Niche == Niche.Grazer);
            if (player == null || hunterSpecies == null || preySpecies == null) return null;

            float s = world.Scale;
            Vector2 site = player.Position;
            for (int attempt = 0; attempt < 12; attempt++)
            {
                Vector2 dir = UnityEngine.Random.insideUnitCircle.normalized;
                site = player.Position + dir * 17f * s;
                if (!world.IsBlocked(site, 8f * s)) break;
            }
            Vector2 side = UnityEngine.Random.insideUnitCircle.normalized;
            var prey = spawn(preySpecies, player.Radius * 0.7f, site - side * 2f * s);
            var hunter = spawn(hunterSpecies, player.Radius * 1.7f, site + side * 7f * s);
            prey.Scripted = hunter.Scripted = true;
            prey.MaxVigor = prey.Vigor = 6f;
            hunter.Brain = new StalkerBrain(prey);
            prey.Brain = new GrazingPreyBrain(hunter);

            var scene = new WitnessScene(world, bars, hunter, prey, finished);
            scene.Focus = player.Position;
            bars.Open();
            scene.Say("Something larger is feeding.");
            return scene;
        }

        /// <summary>Queues a caption. It shows once the one before it has been read.</summary>
        void Say(string text)
        {
            _captions.Enqueue(text);
            if (!_waiting) ShowNext();
        }

        void ShowNext()
        {
            _waiting = _captions.Count > 0;
            _bars.Prompt(false);
            if (!_waiting) return;
            _bars.Caption(_captions.Dequeue());
            _hold.Reset();
        }

        /// <summary>Holds the current caption until the player has held a key for it. Runs on real time.</summary>
        void TickCaptions(float realDt, NoteInput input)
        {
            if (!_waiting) return;
            bool read = _hold.Tick(realDt, input);
            _bars.Prompt(_hold.Ready && !read, _hold.Progress);
            if (read) ShowNext();
        }

        /// <summary>dt is game time, which drives the action; captions wait on real time and the player's input.</summary>
        public void Tick(float dt, Vector2 playerPos, NoteInput input)
        {
            TickCaptions(Time.unscaledDeltaTime, input);
            _time += dt;
            Vector2 action = _hunter != null ? (_prey != null ? (_hunter.Position + _prey.Position) * 0.5f : _hunter.Position) : Focus;

            switch (_step)
            {
                case Step.Approach:
                    Weight = Ease.OutCubic(_time / ApproachTime);
                    if (_time >= ApproachTime) Next(Step.Hunt);
                    break;
                case Step.Hunt:
                    Weight = 1f;
                    if (_prey == null || _prey.Vigor <= 0f)
                    {
                        Say($"{HunterName} grew mandibles. Once, its line was as simple as yours.");
                        Say("What a body takes in, it can become.");
                        Next(Step.Feeding);
                    }
                    else if (_time > HuntLimit)
                    {
                        // The script must end: the prey gives out.
                        _prey.LastAttacker = _hunter;
                        _prey.Vigor = 0f;
                    }
                    break;
                case Step.Feeding:
                    Weight = 1f;
                    // The hunter feeds for as long as the player is reading.
                    if (_time >= FeedTime && !_waiting && _captions.Count == 0) Next(Step.Return);
                    break;
                case Step.Return:
                    Weight = 1f - Ease.OutCubic(_time / ReturnTime);
                    if (_time >= ReturnTime)
                    {
                        Next(Step.Done);
                        Release();
                        _finished?.Invoke();
                    }
                    break;
            }
            Focus = Vector2.Lerp(playerPos, action, Weight);
        }

        void Next(Step step)
        {
            _step = step;
            _time = 0f;
            if (step == Step.Return) _bars.Close();
        }

        void Release()
        {
            if (_hunter != null)
            {
                _hunter.Scripted = false;
                _hunter.Brain = new WildCellBrain();
                // Fed and uninterested: it leaves the player alone for a while.
                _hunter.Calm = 20f;
            }
            if (_prey != null)
            {
                _prey.Scripted = false;
                _prey.Brain = new WildCellBrain();
            }
        }

        /// <summary>Ends the scene at once, e.g. when the player skips it.</summary>
        public void Skip()
        {
            if (Done) return;
            _bars.Close();
            Release();
            _step = Step.Done;
            Weight = 0f;
            _finished?.Invoke();
        }
    }
}
