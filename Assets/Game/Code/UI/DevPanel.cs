using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Core;

namespace LongMemory
{
    /// <summary>
    /// Lays out debug controls top to bottom: headings, live readouts, steppers, and buttons two to a row.
    /// Every button and toggle is also registered by label, so tools and tests can press it by name.
    /// </summary>
    public sealed class DevMenu
    {
        public const float Width = 440f;
        const float Pad = 14f, Gap = 6f, RowHeight = 30f;

        readonly RectTransform _content;
        readonly List<Action> _refresh = new List<Action>();
        readonly Dictionary<string, Action> _actions = new Dictionary<string, Action>(StringComparer.OrdinalIgnoreCase);
        float _y = Pad;
        int _column;

        public DevMenu(RectTransform content) => _content = content;

        public float Height => _y + (_column > 0 ? RowHeight + Gap : 0f) + Pad;
        public IEnumerable<string> Labels => _actions.Keys;

        /// <summary>Presses the control with this label. Returns false if there's none.</summary>
        public bool Run(string label)
        {
            if (!_actions.TryGetValue(label, out var a)) return false;
            a();
            return true;
        }

        public void Refresh()
        {
            foreach (var r in _refresh) r();
        }

        public void Header(string text)
        {
            EndRow();
            if (_y > Pad) _y += 8f;
            var t = Ui.Label(_content, text.ToUpperInvariant(), 13, Palette.Accent);
            Place(t.rectTransform, 0f, Width - Pad * 2f, 18f);
            _y += 22f;
        }

        /// <summary>A line of text that updates every frame.</summary>
        public void Readout(Func<string> text)
        {
            EndRow();
            var t = Ui.Label(_content, text(), 14, new Color(0.78f, 0.82f, 0.87f), TextAnchor.UpperLeft, Ui.Mono);
            Place(t.rectTransform, 0f, Width - Pad * 2f, 20f);
            _refresh.Add(() => t.text = text());
            _y += 22f;
        }

        public void Button(string label, Action run)
        {
            var b = Ui.Button(_content, label, run, 15);
            PlaceHalf(b.GetComponent<RectTransform>());
            _actions[label] = run;
        }

        public void Toggle(string label, Func<bool> get, Action<bool> set)
        {
            Text text = null;
            var b = Ui.Button(_content, label, () => set(!get()), 15);
            text = b.GetComponentInChildren<Text>();
            PlaceHalf(b.GetComponent<RectTransform>());
            _actions[label] = () => set(!get());
            void Show()
            {
                bool on = get();
                text.text = $"{label}: {(on ? "ON" : "off")}";
                text.color = on ? Palette.Mint : Palette.Text;
            }
            Show();
            _refresh.Add(Show);
        }

        /// <summary>A label, a live value, and buttons that change it by each step.</summary>
        public void Stepper(string label, Func<string> value, Action<int> change, params int[] steps)
        {
            EndRow();
            if (steps.Length == 0) steps = new[] { -10, -1, 1, 10 };
            var name = Ui.Label(_content, label, 15, Palette.Text, TextAnchor.MiddleLeft);
            Place(name.rectTransform, 0f, 110f, RowHeight);
            var shown = Ui.Label(_content, value(), 15, Palette.Amber, TextAnchor.MiddleRight, Ui.Mono);
            Place(shown.rectTransform, 110f, 70f, RowHeight);
            _refresh.Add(() => shown.text = value());

            float x = 192f, w = (Width - Pad * 2f - x - Gap * (steps.Length - 1)) / steps.Length;
            foreach (int s in steps)
            {
                int step = s;
                string text = (step > 0 ? "+" : "") + step;
                var b = Ui.Button(_content, text, () => change(step), 14);
                Place(b.GetComponent<RectTransform>(), x, w, RowHeight);
                _actions[$"{label} {text}"] = () => change(step);
                x += w + Gap;
            }
            _y += RowHeight + Gap;
        }

        /// <summary>One row of mutually exclusive choices, e.g. game speed.</summary>
        public void Choice(string label, string[] options, Func<int> get, Action<int> set)
        {
            EndRow();
            var name = Ui.Label(_content, label, 15, Palette.Text, TextAnchor.MiddleLeft);
            Place(name.rectTransform, 0f, 110f, RowHeight);
            float x = 110f, w = (Width - Pad * 2f - x - Gap * (options.Length - 1)) / options.Length;
            for (int i = 0; i < options.Length; i++)
            {
                int index = i;
                var b = Ui.Button(_content, options[i], () => set(index), 14);
                var text = b.GetComponentInChildren<Text>();
                Place(b.GetComponent<RectTransform>(), x, w, RowHeight);
                _actions[$"{label} {options[i]}"] = () => set(index);
                _refresh.Add(() => text.color = get() == index ? Palette.Mint : Palette.Text);
                x += w + Gap;
            }
            _y += RowHeight + Gap;
        }

        void PlaceHalf(RectTransform rt)
        {
            float w = (Width - Pad * 2f - Gap) / 2f;
            Place(rt, _column * (w + Gap), w, RowHeight);
            if (++_column == 2) EndRow();
        }

        void EndRow()
        {
            if (_column == 0) return;
            _column = 0;
            _y += RowHeight + Gap;
        }

        void Place(RectTransform rt, float x, float w, float h)
        {
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0f, 1f);
            rt.sizeDelta = new Vector2(w, h);
            rt.anchoredPosition = new Vector2(Pad + x, -_y);
        }
    }

    /// <summary>
    /// The debug panel, toggled with the backquote key. It always offers the global switches (god mode,
    /// infinite resources, game speed, next stage); a stage that implements <see cref="IDevControls"/>
    /// adds its own section below. Only present in the Editor and development builds.
    /// </summary>
    public sealed class DevPanel : MonoBehaviour
    {
        static readonly float[] Speeds = { 0.25f, 0.5f, 1f, 2f, 4f };

        public static DevPanel Instance { get; private set; }

        RectTransform _rt;
        DevMenu _menu;
        Stage _builtFor;
        bool _built, _open;
        float _fps = 60f;

        public bool Open => _open;

        public static DevPanel Create(RectTransform canvas)
        {
            var rt = Ui.Rect("DevPanel", canvas).Stretch();
            var p = rt.gameObject.AddComponent<DevPanel>();
            p._rt = rt;
            Instance = p;
            rt.gameObject.SetActive(true);
            p.SetOpen(false);
            return p;
        }

        void Update()
        {
            _fps = Mathf.Lerp(_fps, 1f / Mathf.Max(0.0001f, Time.unscaledDeltaTime), 0.05f);
            var kb = Keyboard.current;
            if (kb != null && kb.backquoteKey.wasPressedThisFrame) SetOpen(!_open);

            var stage = GameRoot.Instance != null ? GameRoot.Instance.CurrentStage : null;
            (stage as IDevControls)?.DevSustain();
            if (!_open) return;
            // Stages add their own UI as they go; keep the panel drawn over all of it.
            if (_rt.GetSiblingIndex() != _rt.parent.childCount - 1) _rt.SetAsLastSibling();
            if (!_built || stage != _builtFor) Rebuild(stage);
            _menu.Refresh();
        }

        public void SetOpen(bool open)
        {
            _open = open;
            // The panel stays active (it listens for the key); only its content is shown or hidden.
            foreach (Transform child in _rt) child.gameObject.SetActive(open);
            if (open) _rt.SetAsLastSibling();
        }

        /// <summary>Presses a control by label, as if clicked. For tests and tools; works with the panel closed.</summary>
        public bool Run(string label)
        {
            var stage = GameRoot.Instance.CurrentStage;
            if (!_built || stage != _builtFor) Rebuild(stage);
            return _menu.Run(label);
        }

        /// <summary>Every control label currently on offer, separated by " | ".</summary>
        public string Controls()
        {
            var stage = GameRoot.Instance.CurrentStage;
            if (!_built || stage != _builtFor) Rebuild(stage);
            return string.Join(" | ", _menu.Labels);
        }

        void Rebuild(Stage stage)
        {
            foreach (Transform child in _rt) Destroy(child.gameObject);
            _builtFor = stage;
            _built = true;

            var panel = Ui.Panel(_rt, new Color(0.03f, 0.05f, 0.09f, 0.985f));
            panel.raycastTarget = true; // clicks in the gaps belong to the panel, not the world
            var content = panel.rectTransform;
            // The rounded panel sprite is slightly translucent; a solid backing keeps the HUD from showing through.
            var backing = Ui.Image(content, new Color(0.03f, 0.05f, 0.09f, 1f), null, "Backing");
            backing.rectTransform.Stretch(3f);
            backing.transform.SetAsFirstSibling();
            _menu = new DevMenu(content);

            _menu.Header("Debug  ·  ` to close");
            _menu.Readout(() => $"{(stage != null ? stage.GetType().Name.Replace("Stage", "") : "-"),-9} {_fps,4:0} fps  time ×{Time.timeScale:0.00}");
            _menu.Toggle("God mode", () => DevSettings.God, v => DevSettings.God = v);
            _menu.Toggle("Infinite", () => DevSettings.Infinite, v => DevSettings.Infinite = v);
            _menu.Toggle("Skeletons", () => DevSettings.Skeletons, v => DevSettings.Skeletons = v);
            _menu.Choice("Speed", new[] { "¼", "½", "1", "2", "4" }, () => Array.IndexOf(Speeds, DevSettings.Speed), i => DevSettings.Speed = Speeds[i]);
            _menu.Button("Next stage", () => GameRoot.Instance.DevSkip());
            _menu.Button("Close panel", () => SetOpen(false));

            if (stage is IDevControls controls) controls.BuildDevMenu(_menu);

            float h = _menu.Height;
            content.Place(new Vector2(1f, 1f), new Vector2(-16f, -16f), new Vector2(DevMenu.Width, h));
            content.gameObject.SetActive(_open);
        }
    }
}
