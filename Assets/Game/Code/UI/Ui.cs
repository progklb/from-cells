using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace Gloop
{
    /// <summary>Code-first uGUI toolkit. All sprites are generated, nothing lives in assets.</summary>
    public static class Ui
    {
        static Font _font;
        static Sprite _rounded, _circle;

        public static Font Font => _font ? _font : _font = Font.CreateDynamicFontFromOSFont(new[] { "Trebuchet MS", "Verdana", "Arial" }, 32);

        public static Sprite Rounded => _rounded ? _rounded : _rounded = MakeRounded(64, 22);
        public static Sprite Circle => _circle ? _circle : _circle = MakeCircle(128);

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
            if (sprite == Rounded) img.type = UnityEngine.UI.Image.Type.Sliced;
            return img;
        }

        public static Image Panel(Transform parent, Color color) => Image(parent, color, Rounded, "Panel");

        public static Text Label(Transform parent, string text, int size = 28, Color? color = null, TextAnchor align = TextAnchor.MiddleCenter, bool shadow = true)
        {
            var rt = Rect("Label", parent);
            var t = rt.gameObject.AddComponent<Text>();
            t.font = Font;
            t.text = text;
            t.fontSize = size;
            t.color = color ?? Palette.Cream;
            t.alignment = align;
            t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            t.supportRichText = true;
            if (shadow)
            {
                var s = rt.gameObject.AddComponent<Shadow>();
                s.effectColor = new Color(Palette.Ink.r, Palette.Ink.g, Palette.Ink.b, 0.8f);
                s.effectDistance = new Vector2(2f, -3f);
            }
            return t;
        }

        public static Button Button(Transform parent, string text, Color color, Action onClick, int fontSize = 26)
        {
            var bg = Panel(parent, color);
            bg.name = "Button";
            bg.raycastTarget = true;
            var label = Label(bg.transform, text, fontSize);
            label.rectTransform.Stretch(6f);
            var b = bg.gameObject.AddComponent<Button>();
            b.transition = Selectable.Transition.None;
            b.onClick.AddListener(() =>
            {
                Sfx.Play(Sound.UiClick);
                onClick?.Invoke();
            });
            bg.gameObject.AddComponent<UiBounce>();
            return b;
        }

        public static Image Bar(Transform parent, Color back, Color fill, out RectTransform fillRect)
        {
            var bg = Panel(parent, back);
            var f = Panel(bg.transform, fill);
            fillRect = f.rectTransform;
            fillRect.anchorMin = Vector2.zero;
            fillRect.anchorMax = Vector2.one;
            fillRect.offsetMin = new Vector2(4f, 4f);
            fillRect.offsetMax = new Vector2(-4f, -4f);
            return bg;
        }

        public static void SetBar(RectTransform fill, float value) =>
            fill.anchorMax = new Vector2(Mathf.Clamp01(value), 1f);

        static Sprite MakeCircle(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            float r = size * 0.5f;
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(r, r));
                tex.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(r - d)));
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), Vector2.one * 0.5f, 100f);
        }

        static Sprite MakeRounded(int size, int radius)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dx = Mathf.Max(radius - x - 0.5f, x + 0.5f - (size - radius), 0f);
                float dy = Mathf.Max(radius - y - 0.5f, y + 0.5f - (size - radius), 0f);
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                tex.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(radius - d)));
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), Vector2.one * 0.5f, 100f, 0, SpriteMeshType.FullRect, new Vector4(radius, radius, radius, radius));
        }
    }

    /// <summary>Makes any UI element squish under the pointer.</summary>
    public sealed class UiBounce : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler
    {
        Spring _scale = new Spring { Value = 1f };
        float _target = 1f;

        public void OnPointerEnter(PointerEventData e) { _target = 1.06f; _scale.Velocity += 2.5f; }
        public void OnPointerExit(PointerEventData e) => _target = 1f;
        public void OnPointerDown(PointerEventData e) => _scale.Velocity -= 4f;

        void Update()
        {
            _scale.Update(_target, 260f, 16f, Time.unscaledDeltaTime);
            transform.localScale = Vector3.one * _scale.Value;
        }
    }
}
