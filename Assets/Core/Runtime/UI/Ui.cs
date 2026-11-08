using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace Core
{
    /// <summary>Code-first uGUI toolkit in the instrument-panel style. All sprites are generated.</summary>
    public static class Ui
    {
        static Font _sans, _mono;
        static Sprite _rounded, _border, _ring;

        public static Font Sans => _sans ? _sans : _sans = Font.CreateDynamicFontFromOSFont(Theme.SansFonts, 32);
        public static Font Mono => _mono ? _mono : _mono = Font.CreateDynamicFontFromOSFont(Theme.MonoFonts, 32);

        /// <summary>The current theme. Read on every use, so Inspector edits show on the next widget built.</summary>
        public static UiTheme Theme => UiTheme.Instance;

        /// <summary>Played on every button click; the game supplies its own sound.</summary>
        public static Action ClickSound { get; set; }

        public static Sprite Rounded => _rounded ? _rounded : _rounded = MakeRounded(32, 8, 0f);
        public static Sprite Border => _border ? _border : _border = MakeRounded(32, 8, 2f);
        public static Sprite Ring => _ring ? _ring : _ring = MakeRing(64, 7f);

        public static RectTransform CreateCanvas(Transform parent)
        {
            var go = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            go.transform.SetParent(parent, false);
            go.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            var es = new GameObject("EventSystem", typeof(EventSystem));
            es.transform.SetParent(parent, false);
            es.AddComponent<InputSystemUIInputModule>().AssignDefaultActions();
            return (RectTransform)go.transform;
        }

        /// <summary>The pointer is over a clickable UI element, so the click belongs to the UI, not the world.</summary>
        public static bool PointerOverUi => EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();

        public static RectTransform Rect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        /// <summary>Anchor to a screen corner/edge with a pixel offset and size.</summary>
        public static RectTransform Place(this RectTransform rt, Vector2 anchor, Vector2 position, Vector2 size)
        {
            rt.anchorMin = rt.anchorMax = rt.pivot = anchor;
            rt.anchoredPosition = position;
            rt.sizeDelta = size;
            return rt;
        }

        public static RectTransform Stretch(this RectTransform rt, float inset = 0f)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(inset, inset);
            rt.offsetMax = new Vector2(-inset, -inset);
            return rt;
        }

        public static Image Image(Transform parent, Color color, Sprite sprite = null, string name = "Image")
        {
            var rt = Rect(name, parent);
            var img = rt.gameObject.AddComponent<Image>();
            img.color = color;
            img.sprite = sprite;
            img.raycastTarget = false;
            if (sprite == Rounded || sprite == Border) img.type = UnityEngine.UI.Image.Type.Sliced;
            return img;
        }

        /// <summary>A dark translucent panel with a hairline border.</summary>
        public static Image Panel(Transform parent, Color? fill = null, Color? border = null)
        {
            var bg = Image(parent, fill ?? Theme.Panel, Rounded, "Panel");
            var line = Image(bg.transform, border ?? Theme.Hairline, Border, "Border");
            line.rectTransform.Stretch();
            return bg;
        }

        /// <summary>A text label. A size of 0 takes the theme's label size; every size is scaled by the theme.</summary>
        public static Text Label(Transform parent, string text, int size = 0, Color? color = null, TextAnchor align = TextAnchor.UpperLeft, Font font = null)
        {
            var rt = Rect("Label", parent);
            var t = rt.gameObject.AddComponent<Text>();
            t.font = font ?? Sans;
            t.text = text;
            t.fontSize = Theme.Scaled(size > 0 ? size : Theme.LabelSize);
            t.color = color ?? Theme.Text;
            t.alignment = align;
            t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.supportRichText = true;
            return t;
        }

        public static Button Button(Transform parent, string text, Action onClick, int fontSize = 0, Color? textColor = null)
        {
            var bg = Panel(parent, Theme.Control);
            bg.name = "Button";
            bg.raycastTarget = true;
            var label = Label(bg.transform, text, fontSize > 0 ? fontSize : Theme.ButtonSize, textColor, TextAnchor.MiddleCenter);
            label.rectTransform.Stretch(6f);
            var b = bg.gameObject.AddComponent<Button>();
            b.transition = Selectable.Transition.None;
            b.onClick.AddListener(() =>
            {
                ClickSound?.Invoke();
                onClick?.Invoke();
            });
            bg.gameObject.AddComponent<UiHover>();
            return b;
        }

        /// <summary>A single-line text field in the panel style.</summary>
        public static InputField Input(Transform parent, string text, int fontSize, Action<string> onChanged)
        {
            var bg = Panel(parent, Theme.Control);
            bg.name = "Input";
            bg.raycastTarget = true;
            var label = Label(bg.transform, "", fontSize, Theme.Text, TextAnchor.MiddleCenter);
            label.rectTransform.Stretch(8f);
            label.supportRichText = false;
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            var field = bg.gameObject.AddComponent<InputField>();
            field.transition = Selectable.Transition.None;
            field.textComponent = label;
            field.characterLimit = 22;
            field.lineType = InputField.LineType.SingleLine;
            field.caretColor = Theme.Accent;
            field.selectionColor = new Color(Theme.Accent.r, Theme.Accent.g, Theme.Accent.b, 0.3f);
            field.text = text;
            field.onValueChanged.AddListener(v => onChanged?.Invoke(v));
            return field;
        }

        /// <summary>A draggable 0 to 1 slider: a thin track, a coloured fill, and a diamond handle.</summary>
        public static Slider Slider(Transform parent, float value, Color fill, Action<float> onChanged)
        {
            var root = Rect("Slider", parent);
            var hit = root.gameObject.AddComponent<Image>();
            hit.color = Color.clear; // the whole row is grabbable, not just the thin track
            var track = Image(root, Theme.Track, Rounded, "Track");
            track.rectTransform.anchorMin = new Vector2(0f, 0.5f);
            track.rectTransform.anchorMax = new Vector2(1f, 0.5f);
            track.rectTransform.sizeDelta = new Vector2(0f, 6f);

            var fillArea = Rect("Fill Area", root);
            fillArea.anchorMin = new Vector2(0f, 0.5f);
            fillArea.anchorMax = new Vector2(1f, 0.5f);
            fillArea.sizeDelta = new Vector2(0f, 6f);
            var f = Image(fillArea, fill, Rounded, "Fill");
            f.rectTransform.sizeDelta = Vector2.zero;

            var handleArea = Rect("Handle Area", root).Stretch();
            handleArea.offsetMin = new Vector2(9f, 0f);
            handleArea.offsetMax = new Vector2(-9f, 0f);
            var handle = Image(handleArea, fill, null, "Handle");
            handle.rectTransform.sizeDelta = new Vector2(14f, 14f);
            handle.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);

            var s = root.gameObject.AddComponent<Slider>();
            s.transition = Selectable.Transition.None;
            s.fillRect = f.rectTransform;
            s.handleRect = handle.rectTransform;
            s.targetGraphic = handle;
            s.direction = UnityEngine.UI.Slider.Direction.LeftToRight;
            s.minValue = 0f;
            s.maxValue = 1f;
            s.value = value;
            s.onValueChanged.AddListener(v => onChanged?.Invoke(v));
            return s;
        }

        /// <summary>Thin track with a coloured fill, in the manner of a gauge.</summary>
        public static RectTransform Bar(Transform parent, Color fill)
        {
            var track = Image(parent, Theme.Track, Rounded, "Track");
            var f = Image(track.transform, fill, Rounded, "Fill");
            var fillRect = f.rectTransform;
            fillRect.anchorMin = Vector2.zero;
            fillRect.anchorMax = new Vector2(0f, 1f);
            fillRect.offsetMin = fillRect.offsetMax = Vector2.zero;
            return fillRect;
        }

        public static void SetBar(RectTransform fill, float value)
        {
            fill.anchorMax = new Vector2(Mathf.Clamp01(value), 1f);
            fill.offsetMin = fill.offsetMax = Vector2.zero;
        }

        /// <summary>A thin anti-aliased ring, for radial fills such as a hold-to-confirm wheel.</summary>
        static Sprite MakeRing(int size, float thickness)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            float outer = size * 0.5f - 1f, inner = outer - thickness, c = size * 0.5f;
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = Mathf.Sqrt((x + 0.5f - c) * (x + 0.5f - c) + (y + 0.5f - c) * (y + 0.5f - c));
                float a = Mathf.Clamp01(outer - d + 0.5f) * Mathf.Clamp01(d - inner + 0.5f);
                tex.SetPixel(x, y, new Color(1, 1, 1, a));
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), Vector2.one * 0.5f, 100f);
        }

        static Sprite MakeRounded(int size, int radius, float borderWidth)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dx = Mathf.Max(radius - x - 0.5f, x + 0.5f - (size - radius), 0f);
                float dy = Mathf.Max(radius - y - 0.5f, y + 0.5f - (size - radius), 0f);
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                float inside = Mathf.Clamp01(radius - d);
                if (borderWidth > 0f)
                {
                    // Distance to the nearest edge, so that the straight sides get a line too.
                    float edge = Mathf.Min(Mathf.Min(x + 0.5f, size - x - 0.5f), Mathf.Min(y + 0.5f, size - y - 0.5f));
                    float depth = dx > 0f && dy > 0f ? radius - d : edge;
                    inside *= Mathf.Clamp01(borderWidth - depth + 0.5f);
                }
                tex.SetPixel(x, y, new Color(1, 1, 1, inside));
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), Vector2.one * 0.5f, 100f, 0, SpriteMeshType.FullRect, new Vector4(radius, radius, radius, radius));
        }
    }

    /// <summary>Simple top-down layout for a panel: section headers, rows, gauges, and body text.</summary>
    public sealed class Column
    {
        readonly Transform _parent;
        readonly float _width;
        float _y;

        public Column(Transform parent, float width, float padding = 16f)
        {
            _parent = parent;
            _width = width;
            _y = -padding;
        }

        public float Used => -_y;

        public void Gap(float amount) => _y -= amount;

        public Text Heading(string text, int size, Color? color = null)
        {
            float h = size * 1.35f;
            var l = Ui.Label(_parent, text, size, color);
            l.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0f, _y), new Vector2(_width, h));
            _y -= h;
            return l;
        }

        /// <summary>Wrapped paragraph; the caller says how many lines to reserve.</summary>
        public Text Body(string text, int lines = 3, int size = 0, Color? color = null)
        {
            if (size <= 0) size = Ui.Theme.BodySize;
            float h = size * 1.3f * lines;
            var l = Ui.Label(_parent, text, size, color ?? Ui.Theme.Body);
            l.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0f, _y), new Vector2(_width, h));
            _y -= h + 4f;
            return l;
        }

        /// <summary>Teal small-caps section label sitting on a hairline.</summary>
        public void Section(string text)
        {
            _y -= 6f;
            var l = Ui.Label(_parent, text.ToUpperInvariant(), Ui.Theme.SectionSize, Ui.Theme.Accent);
            l.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0f, _y), new Vector2(_width, 22f));
            _y -= 23f;
            var rule = Ui.Image(_parent, Ui.Theme.Hairline, null, "Rule");
            rule.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0f, _y), new Vector2(_width, 1f));
            _y -= 6f;
        }

        /// <summary>Dim label on the left, monospaced value on the right. Returns the value text.</summary>
        public Text Row(string label, string value = "", Color? valueColor = null, int size = 0) => Row(label, out _, value, valueColor, size);

        public Text Row(string label, out Text name, string value = "", Color? valueColor = null, int size = 0)
        {
            if (size <= 0) size = Ui.Theme.RowSize;
            float h = size * 1.3f;
            var l = Ui.Label(_parent, label, size, Ui.Theme.Dim, TextAnchor.MiddleLeft);
            l.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0f, _y), new Vector2(_width, h));
            name = l;
            var v = Ui.Label(_parent, value, size, valueColor, TextAnchor.MiddleRight, Ui.Mono);
            v.rectTransform.Place(new Vector2(0.5f, 1f), new Vector2(0f, _y), new Vector2(_width, h));
            _y -= h + 1f;
            return v;
        }

        public RectTransform Gauge(Color color, float height = 9f)
        {
            var fill = Ui.Bar(_parent, color);
            var track = (RectTransform)fill.parent;
            track.Place(new Vector2(0.5f, 1f), new Vector2(0f, _y - 1f), new Vector2(_width, height));
            _y -= height + 8f;
            return fill;
        }

        public Button Button(string text, Action onClick, float height = 42f, int size = 0, Color? textColor = null)
        {
            var b = Ui.Button(_parent, text, onClick, size, textColor);
            ((RectTransform)b.transform).Place(new Vector2(0.5f, 1f), new Vector2(0f, _y), new Vector2(_width, height));
            _y -= height + 6f;
            return b;
        }
    }

    /// <summary>A quiet hover response: a slight lift of the fill and a springy press.</summary>
    public sealed class UiHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler
    {
        Spring _scale = new Spring { Value = 1f };
        float _target = 1f;

        public void OnPointerEnter(PointerEventData e) => _target = Ui.Theme.HoverScale;
        public void OnPointerExit(PointerEventData e) => _target = 1f;
        public void OnPointerDown(PointerEventData e) => _scale.Velocity -= 1.6f;

        void Update()
        {
            _scale.Update(_target, 300f, 20f, Time.unscaledDeltaTime);
            transform.localScale = Vector3.one * _scale.Value;
        }
    }
}
