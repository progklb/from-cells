using Groundwork.Motion;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Core;

namespace LongMemory
{
    /// <summary>
    /// Escape (or P) during play. Game time eases down to a stop while the world dims behind a panel with
    /// Resume, music and effects volumes, and a way back to the title. The stage stops reading input while
    /// paused; its creatures simply have no time to move in.
    /// Runs before the stages each frame, so an Escape that skips a cutscene is never also a pause.
    /// </summary>
    [DefaultExecutionOrder(-50)]
    public sealed class PauseMenu : MonoBehaviour
    {

        /// <summary>Multiplies the game's timescale: 1 while playing, easing to 0 while paused.</summary>
        public static float TimeFactor { get; private set; } = 1f;
        public static bool IsOpen => _instance != null && _instance._open;

        static PauseMenu _instance;

        RectTransform _rt, _panel;
        CanvasGroup _group;
        Image _backdrop;
        Text _leave, _music, _effects;
        Stage _paused;
        float _shown;
        bool _open, _confirmLeave;

        public static PauseMenu Create(RectTransform canvas)
        {
            var rt = Ui.Rect("PauseMenu", canvas).Stretch();
            var m = rt.gameObject.AddComponent<PauseMenu>();
            m._rt = rt;
            m.Build();
            _instance = m;
            TimeFactor = 1f;
            return m;
        }

        void Build()
        {
            _group = gameObject.AddComponent<CanvasGroup>();
            _backdrop = Ui.Image(_rt, Palette.Void, null, "Backdrop");
            _backdrop.rectTransform.Stretch();
            _backdrop.raycastTarget = true; // while open, clicks belong to the menu, not the world

            _panel = Ui.Panel(_rt).rectTransform;
            // The rounded panel sprite is slightly translucent; a solid backing keeps the world from showing through.
            var backing = Ui.Image(_panel, new Color(0.05f, 0.075f, 0.125f, 1f), null, "Backing");
            backing.rectTransform.Stretch(3f);
            backing.transform.SetAsFirstSibling();
            _panel.Place(new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(460f, 440f));
            var c = new Column(_panel, 428f);
            c.Heading("PAUSED", 15, Palette.Accent);
            c.Heading("Time holds still", 34);
            c.Gap(14f);

            Row(Ui.Button(_panel, "Resume", Close, 22, Palette.Mint), c, 56f);
            c.Gap(18f);
            c.Section("Sound");
            _music = Volume(c, "Music", SoundSettings.Music, v => SoundSettings.Music = v);
            _effects = Volume(c, "Effects", SoundSettings.Effects, v => { SoundSettings.Effects = v; });
            c.Gap(18f);
            var leave = Ui.Button(_panel, "", Leave, 18, Palette.Rose);
            _leave = leave.GetComponentInChildren<Text>();
            Row(leave, c, 48f);

            var hint = Ui.Label(_panel, "Esc to resume", 14, Palette.Dim, TextAnchor.MiddleCenter);
            hint.rectTransform.Place(new Vector2(0.5f, 0f), new Vector2(0f, 14f), new Vector2(400f, 20f));

            _group.alpha = 0f;
            _group.blocksRaycasts = false;
            ShowLeave(false);
        }

        static void Row(Button b, Column c, float height)
        {
            var rt = (RectTransform)b.transform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(0f, -c.Used);
            rt.sizeDelta = new Vector2(428f - 32f, height);
            c.Gap(height + 10f);
        }

        Text Volume(Column c, string name, float value, System.Action<float> set)
        {
            var label = c.Row(name, Percent(value), Palette.Text, 18);
            var slider = Ui.Slider(_panel, value, Palette.Accent, v =>
            {
                set(v);
                label.text = Percent(v);
            });
            var rt = (RectTransform)slider.transform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 1f);
            rt.anchoredPosition = new Vector2(0f, -c.Used);
            rt.sizeDelta = new Vector2(428f - 32f, 22f);
            c.Gap(32f);
            // A tick of the effects so the new volume can be heard; music speaks for itself.
            if (name == "Effects") slider.onValueChanged.AddListener(_ => { if (Time.unscaledTime - _lastTick > 0.12f) { _lastTick = Time.unscaledTime; Sfx.Play(Sound.UiClick); } });
            return label;
        }

        float _lastTick;

        static string Percent(float v) => Mathf.RoundToInt(v * 100f) + "%";

        void Update()
        {
            var kb = Keyboard.current;
            bool toggle = kb != null && (kb.escapeKey.wasPressedThisFrame || kb.pKey.wasPressedThisFrame);
            if (toggle)
            {
                if (_open) Close();
                else TryOpen();
            }

            float dt = Time.unscaledDeltaTime;
            // Time eases out to a stop and back in, a touch quicker on the way back.
            float target = _open ? 0f : 1f;
            var settings = InterfaceSettings.Instance;
            float rate = 1f / Mathf.Max(0.01f, _open ? settings.PauseEaseOut : settings.PauseEaseIn);
            TimeFactor = Mathf.MoveTowards(TimeFactor, target, dt * rate);
            _shown = Mathf.MoveTowards(_shown, _open ? 1f : 0f, dt * 5f);

            float e = Ease.OutCubic(_shown);
            _group.alpha = e;
            _group.blocksRaycasts = _open;
            _backdrop.color = new Color(Palette.Void.r, Palette.Void.g, Palette.Void.b, 0.72f * e);
            _panel.localScale = Vector3.one * Mathf.Lerp(0.94f, 1f, e);
            _panel.anchoredPosition = new Vector2(0f, Mathf.Lerp(-24f, 0f, e));
            // Drawn over the HUD, under the debug panel.
            if (_open) KeepOnTop();
        }

        void KeepOnTop()
        {
            int top = _rt.parent.childCount - 1;
            Transform dev = null;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (DevPanel.Instance != null && DevPanel.Instance.transform.parent == _rt.parent) dev = DevPanel.Instance.transform;
#endif
            if (dev == null)
            {
                if (_rt.GetSiblingIndex() != top) _rt.SetAsLastSibling();
            }
            else if (_rt.GetSiblingIndex() != top - 1 || dev.GetSiblingIndex() != top)
            {
                _rt.SetAsLastSibling();
                dev.SetAsLastSibling();
            }
        }

        void TryOpen()
        {
            var stage = GameRoot.Instance != null ? GameRoot.Instance.CurrentStage : null;
            if (stage == null || !stage.AllowPause) return;
            _open = true;
            _paused = stage;
            // The stage stops reading keys and clicks; its world runs down with the clock.
            stage.enabled = false;
            ShowLeave(false);
            Sfx.Play(Sound.Whoosh, 0.35f, 0.8f, 0f);
        }

        public void Close()
        {
            if (!_open) return;
            _open = false;
            if (_paused != null) _paused.enabled = true;
            _paused = null;
            Sfx.Play(Sound.UiClick);
        }

        /// <summary>Asks once, then abandons the run for the title screen.</summary>
        void Leave()
        {
            if (!_confirmLeave)
            {
                ShowLeave(true);
                return;
            }
            var stage = _paused;
            _open = false;
            _paused = null;
            // The curtain runs on real time; let the world run again behind it.
            TimeFactor = 1f;
            if (stage != null) stage.enabled = true;
            GameRoot.Instance.ReturnToTitle();
        }

        void ShowLeave(bool confirm)
        {
            _confirmLeave = confirm;
            _leave.text = confirm ? "Leave this world? Click again" : "Return to menu";
        }

        void OnDestroy()
        {
            if (_instance == this) _instance = null;
            TimeFactor = 1f;
        }
    }
}
