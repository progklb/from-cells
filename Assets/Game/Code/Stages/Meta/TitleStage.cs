using UnityEngine;
using UnityEngine.InputSystem;

namespace LongMemory
{
    /// <summary>The front door: a dark field, a few drifting organisms, and the title.</summary>
    public sealed class TitleStage : Stage
    {
        RectTransform _ui;
        PoolBackdrop _backdrop;
        Transform[] _drifters;
        bool _leaving;

        protected override void OnBegin()
        {
            Ctx.Rig.Orthographic(10f);
            Ctx.Rig.Pose(new Vector3(0f, 0f, -50f), Quaternion.identity);
            _backdrop = PoolBackdrop.Create(transform, Ctx);

            _ui = Ui.Rect("TitleUi", Ctx.UiRoot).Stretch();
            _ui.SetAsFirstSibling();

            var title = Ui.Label(_ui, "LONG  MEMORY", 112, Palette.Text, TextAnchor.MiddleCenter);
            title.rectTransform.Place(Vector2.one * 0.5f, new Vector2(0f, 110f), new Vector2(1500f, 150f));
            var rule = Ui.Image(_ui, Palette.Accent, null, "Rule");
            rule.rectTransform.Place(Vector2.one * 0.5f, new Vector2(0f, 20f), new Vector2(720f, 2f));
            var tag = Ui.Label(_ui, "Evolution, as remembered by everything you did it to.", 28, Palette.Accent, TextAnchor.MiddleCenter);
            tag.rectTransform.Place(Vector2.one * 0.5f, new Vector2(0f, -28f), new Vector2(1400f, 50f));

            var start = Ui.Button(_ui, "Begin", Leave, 26, Palette.Accent);
            ((RectTransform)start.transform).Place(Vector2.one * 0.5f, new Vector2(0f, -120f), new Vector2(300f, 60f));

            var hint = Ui.Label(_ui, "Enter to begin", 17, Palette.Dim, TextAnchor.MiddleCenter);
            hint.rectTransform.Place(new Vector2(0.5f, 0f), new Vector2(0f, 20f), new Vector2(600f, 28f));

            SpawnDrifters();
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
            Finish();
        }

        void Update()
        {
            _backdrop.Tick(Ctx.Rig.Camera);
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
