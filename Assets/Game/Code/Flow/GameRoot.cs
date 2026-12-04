using UnityEngine;
using UnityEngine.InputSystem;
using Core;

namespace LongMemory
{
    /// <summary>
    /// Composition root and stage sequencer. The scene contains only this component;
    /// the entire game is assembled from code and procedural assets.
    /// </summary>
    public sealed class GameRoot : MonoBehaviour
    {
        enum StageId { Title, Genesis, Cell, Creature, Tribe, Journey, Epilogue }

        /// <summary>The chapters in order. The tide replaces the pool, the shore and the fire when it is enabled.</summary>
        static StageId[] Sequence => JourneySettings.Instance.Enabled
            ? new[] { StageId.Title, StageId.Genesis, StageId.Journey, StageId.Epilogue }
            : new[] { StageId.Title, StageId.Genesis, StageId.Cell, StageId.Creature, StageId.Tribe, StageId.Epilogue };

        public static GameRoot Instance { get; private set; }

        GameContext _ctx;
        Stage _stage;
        StageId _current;
        Curtain _curtain;
        Light _sun;

        public Stage CurrentStage => _stage;

        void Awake()
        {
            Instance = this;
            Application.runInBackground = true;
            Application.targetFrameRate = 60;

            var rig = CameraRig.Create(transform);
            Sfx.Create(transform);
            var music = MusicBox.Create(transform);

            _sun = new GameObject("Sun").AddComponent<Light>();
            _sun.transform.SetParent(transform);
            _sun.type = LightType.Directional;
            _sun.shadows = LightShadows.Soft;
            _sun.shadowStrength = 0.75f;
            _sun.transform.rotation = Quaternion.Euler(52f, -35f, 0f);

            Ui.ClickSound = () => Sfx.Play(Sound.UiClick);
            var canvas = Ui.CreateCanvas(transform);
            var hud = Ui.Rect("Hud", canvas).gameObject.AddComponent<Hud>();
            hud.Build(canvas, rig);
            _curtain = Ui.Rect("Curtain", canvas).gameObject.AddComponent<Curtain>();
            _curtain.Build();
            PauseMenu.Create(canvas);
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            DevPanel.Create(canvas);
#endif

            _ctx = new GameContext { Rig = rig, Hud = hud, UiRoot = canvas };
            NewSession(music);
            Enter(StageId.Title);
        }

        void NewSession(MusicBox music)
        {
            _ctx.Session = new GameSession(System.Environment.TickCount);
            _ctx.Visuals = new ClimateVisuals(_ctx.Session.Climate, _ctx.Session.Planet);
            _ctx.Visuals.SetSun(_sun);
            _ctx.Hud.Attach(_ctx.Session);
            music.Follow(_ctx.Session.Climate);
        }

        void Update()
        {
            _ctx.Visuals.Apply();
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (Keyboard.current != null && Keyboard.current.f9Key.wasPressedThisFrame) DevSkip();
#endif
        }

        /// <summary>Completes the current stage immediately. Dev-only shortcut for testing the flow.</summary>
        public void DevSkip()
        {
            if (_stage != null && !_curtain.Busy) _stage.DevComplete();
        }

        /// <summary>Abandons the current run and goes back to the title screen, through the curtain.</summary>
        public void ReturnToTitle()
        {
            if (_stage == null || _curtain.Busy || _current == StageId.Title) return;
            _curtain.Play(false, "", "", () =>
            {
                _ctx.Hud.ResetForStage();
                Destroy(_stage.gameObject);
                _stage = null;
                NewSession(GetComponentInChildren<MusicBox>());
                Enter(StageId.Title);
            });
        }

        void Enter(StageId id)
        {
            _current = id;
            var go = new GameObject(id + "Stage");
            go.transform.SetParent(transform, false);
            switch (id)
            {
                case StageId.Title: _stage = go.AddComponent<TitleStage>(); break;
                case StageId.Genesis: _stage = go.AddComponent<GenesisStage>(); break;
                case StageId.Cell: _stage = go.AddComponent<CellStage>(); break;
                case StageId.Creature: _stage = go.AddComponent<CreatureStage>(); break;
                case StageId.Tribe: _stage = go.AddComponent<TribeStage>(); break;
                case StageId.Journey: _stage = go.AddComponent<JourneyStage>(); break;
                default: _stage = go.AddComponent<EpilogueStage>(); break;
            }
            _stage.Finished += Advance;
            _stage.Begin(_ctx);
        }

        void Advance()
        {
            var order = Sequence;
            int at = System.Array.IndexOf(order, _current);
            var next = at < 0 || at + 1 >= order.Length ? StageId.Title : order[at + 1];
            // The planet can be rerolled on the title screen; its life is settled once you leave it.
            if (_current == StageId.Title) _ctx.Session.SettleWorld();
            string heading = CardTitle(next);
            _curtain.Play(heading.Length > 0, heading, TurnAge(next), () =>
            {
                _ctx.Hud.ResetForStage();
                Destroy(_stage.gameObject);
                _stage = null;
                if (next == StageId.Title) NewSession(GetComponentInChildren<MusicBox>());
                Enter(next);
            });
        }

        /// <summary>Between land stages the whole world ages. Returns narration for the title card.</summary>
        string TurnAge(StageId next)
        {
            if (next == StageId.Creature || next == StageId.Tribe) return _ctx.Session.TurnOfTheAge();
            if (next == StageId.Journey) return $"A tidal pool on {_ctx.Session.Planet.Name}, warm and shallow. Something small is about to begin the long way up.";
            return next == StageId.Cell ? $"A warm, shallow pool on {_ctx.Session.Planet.Name}. Nothing here has any reason to remember you yet." : "";
        }

        static string CardTitle(StageId id)
        {
            switch (id)
            {
                case StageId.Cell: return "The Pool";
                case StageId.Creature: return "The Shore";
                case StageId.Tribe: return "The Fire";
                case StageId.Journey: return "The Tide";
                case StageId.Epilogue: return "The Record";
                default: return "";
            }
        }
    }
}
