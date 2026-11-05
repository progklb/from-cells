using System.Text;
using UnityEngine;

namespace Gloop
{
    /// <summary>The planet reads your record back to you, with your past forms on parade.</summary>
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

            var title = Ui.Label(_ui, "THE RECORD", 76, Palette.Sun);
            title.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0f, -28f), new Vector2(900f, 90f));

            var body = Ui.Label(_ui, Compose(), 25, null, TextAnchor.UpperLeft);
            body.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(380f, -130f), new Vector2(980f, 720f));

            var again = Ui.Button(_ui, "START A NEW WORLD", new Color(0.3f, 0.75f, 0.42f), Finish, 30);
            ((RectTransform)again.transform).Place(new Vector2(0.5f, 0f), new Vector2(0f, 30f), new Vector2(460f, 90f));

            ShowForms();
            Ctx.Hud.Mumu.Say("So. That's what you did with the place. I'll remember it.");
        }

        string Compose()
        {
            var l = Session.Lineage;
            var sb = new StringBuilder();
            sb.Append($"<b>{l.Generation} generations.</b>  {l.Deaths} deaths.  {l.Kills} kills.  {l.Friendships} friendships.\n");
            sb.Append($"<b>{Lineage.Describe(l.Instinct)}</b>\n\n");
            foreach (var s in Session.Species.All)
            {
                string state = s.Extinct ? "EXTINCT, thanks to you" : s.Attitude.ToString();
                sb.Append($"The {s.Name}: {state}. You ate {s.EatenByYou}.\n");
            }
            sb.Append("\n<i>From the chronicle:</i>\n");
            var log = Session.Chronicle.Entries;
            for (int i = Mathf.Max(0, log.Count - 8); i < log.Count; i++) sb.Append("  ").Append(log[i]).Append('\n');
            sb.Append("\n<b>Civilization and the stars are still ahead, in a later age.</b>");
            return sb.ToString();
        }

        void ShowForms()
        {
            var forms = Session.Lineage.Forms;
            for (int i = 0; i < forms.Count; i++)
            {
                var host = new GameObject("Form").transform;
                host.SetParent(transform, false);
                host.position = new Vector3(-12.5f, 4f - i * 5.5f, 0f);
                host.localScale = Vector3.one * 1.6f;
                CellBody.Create(host, forms[i], hostile: false);
            }
        }

        void Update() => _backdrop.Tick(Ctx.Rig.Camera);

        void OnDestroy()
        {
            if (_ui != null) Destroy(_ui.gameObject);
        }
    }
}
