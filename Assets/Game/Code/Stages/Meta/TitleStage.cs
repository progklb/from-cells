using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Core;

namespace LongMemory
{
    /// <summary>The front door: a dark field, a few drifting organisms, your planet, and the title.</summary>
    public sealed class TitleStage : Stage
    {
        RectTransform _ui;
        PoolBackdrop _backdrop;
        Transform[] _drifters;
        GlobeImpostor _globe;
        InputField _name;
        Text _blurb, _guidance;
        System.Random _rerolls;
        bool _leaving;

        protected override void OnBegin()
        {
            Ctx.Rig.Orthographic(10f);
            Ctx.Rig.Pose(new Vector3(0f, 0f, -50f), Quaternion.identity);
            _backdrop = PoolBackdrop.Create(transform, Ctx);
            _backdrop.Giants = false;
            _rerolls = new System.Random(System.Environment.TickCount ^ 0x2545f491);

            _ui = Ui.Rect("TitleUi", Ctx.UiRoot).Stretch();
            _ui.SetAsFirstSibling();

            var title = Ui.Label(_ui, "FROM  CELLS", 112, Palette.Text, TextAnchor.MiddleCenter);
            title.rectTransform.Place(Vector2.one * 0.5f, new Vector2(0f, 330f), new Vector2(1500f, 150f));
            var rule = Ui.Image(_ui, Palette.Accent, null, "Rule");
            rule.rectTransform.Place(Vector2.one * 0.5f, new Vector2(0f, 252f), new Vector2(720f, 2f));
            var tag = Ui.Label(_ui, "Evolution, as remembered by everything you did it to.", 28, Palette.Accent, TextAnchor.MiddleCenter);
            tag.rectTransform.Place(Vector2.one * 0.5f, new Vector2(0f, 206f), new Vector2(1400f, 50f));

            // The planet: a small globe in the world, with its name beneath it.
            _globe = GlobeImpostor.Create(transform, Session.Planet, 2.1f);
            _globe.transform.position = new Vector3(0f, -0.3f, -1f);
            _globe.SunDirection = new Vector3(-0.7f, 0.5f, -0.6f);

            var label = Ui.Label(_ui, "YOUR WORLD", 15, Palette.Accent, TextAnchor.MiddleCenter);
            label.rectTransform.Place(Vector2.one * 0.5f, new Vector2(0f, -150f), new Vector2(600f, 22f));
            _name = Ui.Input(_ui, Session.Planet.Name, 30, OnRenamed);
            ((RectTransform)_name.transform).Place(Vector2.one * 0.5f, new Vector2(-34f, -194f), new Vector2(440f, 54f));
            var reroll = Ui.Button(_ui, "New", Reroll, 18, Palette.Accent);
            ((RectTransform)reroll.transform).Place(Vector2.one * 0.5f, new Vector2(232f, -194f), new Vector2(84f, 54f));
            _blurb = Ui.Label(_ui, "", 18, Palette.Dim, TextAnchor.MiddleCenter);
            _blurb.rectTransform.Place(Vector2.one * 0.5f, new Vector2(0f, -240f), new Vector2(1000f, 28f));

            var start = Ui.Button(_ui, "Begin", Leave, 26, Palette.Accent);
            ((RectTransform)start.transform).Place(Vector2.one * 0.5f, new Vector2(0f, -310f), new Vector2(300f, 60f));
            var guidance = Ui.Button(_ui, "", ToggleGuidance, 17, Palette.Dim);
            ((RectTransform)guidance.transform).Place(Vector2.one * 0.5f, new Vector2(0f, -372f), new Vector2(300f, 40f));
            _guidance = guidance.GetComponentInChildren<Text>();

            var hint = Ui.Label(_ui, "Name your world, or take the one you're given  ·  Enter to begin", 17, Palette.Dim, TextAnchor.MiddleCenter);
            hint.rectTransform.Place(new Vector2(0.5f, 0f), new Vector2(0f, 20f), new Vector2(900f, 28f));

            RefreshPlanet();
            SpawnDrifters();
        }

        void OnRenamed(string name)
        {
            string trimmed = name.Trim();
            if (trimmed.Length > 0) Session.Planet.Name = trimmed;
        }

        void Reroll()
        {
            Session.Planet.Reroll(_rerolls);
            _name.text = Session.Planet.Name;
            RefreshPlanet();
            Ctx.Rig.Pulse(0.25f);
        }

        void ToggleGuidance()
        {
            Session.Guidance = !Session.Guidance;
            RefreshPlanet();
        }

        void RefreshPlanet()
        {
            _blurb.text = Session.Planet.BiomeBlurb;
            _blurb.color = Color.Lerp(Palette.Dim, Session.Planet.Tint, 0.5f);
            _guidance.text = Session.Guidance ? "Field notes: on" : "Field notes: off";
        }

        void SpawnDrifters()
        {
            var species = Session.Species.All;
            _drifters = new Transform[species.Count];
            for (int i = 0; i < species.Count; i++)
            {
                var host = new GameObject("Drifter").transform;
                host.SetParent(transform, false);
                float side = i % 2 == 0 ? -1f : 1f;
                host.position = new Vector3(side * Random.Range(8f, 15f), Random.Range(-7.5f, 7.5f), i * -0.1f);
                host.localScale = Vector3.one * Random.Range(0.8f, 1.5f);
                host.rotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
                CellBody.Create(host, species[i].Genome, false);
                _drifters[i] = host;
            }
        }

        void Leave()
        {
            if (_leaving) return;
            _leaving = true;
            OnRenamed(_name.text);
            Finish();
        }

        void Update()
        {
            _backdrop.Tick(Ctx.Rig.Camera);
            _globe.Spin = Time.time * 6f;
            foreach (var d in _drifters)
            {
                d.Rotate(0f, 0f, Time.deltaTime * 8f);
                d.position += d.right * Time.deltaTime * 0.35f;
                d.GetComponentInChildren<CellBody>().Animate(Time.deltaTime, 0.3f, d.right);
            }
            if (Keyboard.current != null && Keyboard.current.enterKey.wasPressedThisFrame) Leave();
        }

        void OnDestroy()
        {
            if (_ui != null) Destroy(_ui.gameObject);
        }
    }
}
