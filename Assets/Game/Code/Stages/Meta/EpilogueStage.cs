using System.Text;
using UnityEngine;
using Core;

namespace LongMemory
{
    /// <summary>The planet reads your record back to you, with your past forms on display.</summary>
    public sealed class EpilogueStage : Stage
    {
        RectTransform _ui;
        PoolBackdrop _backdrop;

        protected override void OnBegin()
        {
            Ctx.Rig.Orthographic(10f);
            Ctx.Rig.Pose(new Vector3(0f, 0f, -50f), Quaternion.identity);
            _backdrop = PoolBackdrop.Create(transform, Ctx);

            _ui = Ui.Rect("EpilogueUi", Ctx.UiRoot).Stretch();
            _ui.SetAsFirstSibling();

            var panel = Ui.Panel(_ui);
            panel.rectTransform.Place(new Vector2(1f, 0.5f), new Vector2(-40f, 0f), new Vector2(980f, 1000f));
            var c = new Column(panel.transform, 940f, 20f);
            c.Heading("THE RECORD", 15, Palette.Accent);
            c.Heading("What you did with the place", 40);

            var l = Session.Lineage;
            c.Section("Lineage");
            c.Row("Generations", l.Generation.ToString());
            c.Row("Deaths", l.Deaths.ToString(), Palette.Rose);
            c.Row("Kills", l.Kills.ToString(), Palette.Amber);
            c.Row("Friendships", l.Friendships.ToString(), Palette.Mint);
            c.Body(Lineage.Describe(l.Instinct), 1);

            c.Section("Species");
            foreach (var s in Session.Species.All)
            {
                string state = s.Extinct ? "extinct" : s.Attitude.ToString().ToLowerInvariant();
                c.Row($"{s.Name}  (you ate {s.EatenByYou})", state, s.Extinct ? Palette.Dim : Palette.ForAttitude(s.Attitude));
            }

            c.Section("Chronicle");
            var sb = new StringBuilder();
            var log = Session.Chronicle.Entries;
            for (int i = Mathf.Max(0, log.Count - 10); i < log.Count; i++) sb.Append(log[i]).Append('\n');
            c.Body(sb.ToString(), 11, 18);

            var again = Ui.Button(panel.transform, "Start a new world", Finish, 22, Palette.Accent);
            ((RectTransform)again.transform).Place(new Vector2(0.5f, 0f), new Vector2(0f, 20f), new Vector2(340f, 56f));

            var coda = Ui.Label(_ui, "Civilization and the stars are a later age.", 22, Palette.Dim, TextAnchor.MiddleLeft);
            coda.rectTransform.Place(new Vector2(0f, 0f), new Vector2(40f, 40f), new Vector2(700f, 40f));

            ShowForms();
        }

        void ShowForms()
        {
            var forms = Session.Lineage.Forms;
            for (int i = 0; i < forms.Count; i++)
            {
                var host = new GameObject("Form").transform;
                host.SetParent(transform, false);
                host.position = new Vector3(-11f, 4f - i * 6f, 0f);
                host.localScale = Vector3.one * 1.8f;
                CellBody.Create(host, forms[i], false);
            }
        }

        void Update() => _backdrop.Tick(Ctx.Rig.Camera);

        void OnDestroy()
        {
            if (_ui != null) Destroy(_ui.gameObject);
        }
    }
}
