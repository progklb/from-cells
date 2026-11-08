using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Core;

namespace LongMemory
{
    /// <summary>
    /// The small top-down instrument view: the terrain as a texture, with live markers on it.
    /// Left click or drag asks to look somewhere; right click asks to send the selection there.
    /// </summary>
    public sealed class OverviewMap : MonoBehaviour, IPointerDownHandler, IDragHandler
    {
        const int Resolution = 120;

        readonly List<Image> _markers = new List<Image>();
        RectTransform _area;
        int _used;

        public event Action<Vector3> LookRequested;
        public event Action<Vector3> OrderRequested;

        public static OverviewMap Create(Transform parent, WorldField field, float size)
        {
            var rt = Ui.Rect("Overview", parent);
            rt.sizeDelta = Vector2.one * size;
            var map = rt.gameObject.AddComponent<OverviewMap>();
            map._area = rt;

            var tex = new Texture2D(Resolution, Resolution, TextureFormat.RGB24, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            for (int z = 0; z < Resolution; z++)
            for (int x = 0; x < Resolution; x++)
            {
                float wx = (x + 0.5f) / Resolution * WorldField.Half * 2f - WorldField.Half;
                float wz = (z + 0.5f) / Resolution * WorldField.Half * 2f - WorldField.Half;
                float h = field.Height(wx, wz);
                Color c = field.IsWater(wx, wz) ? Palette.Darken(Palette.Lake, 0.45f)
                    : field.IsGrass(wx, wz) ? Palette.Darken(Palette.Sage, 0.5f)
                    : h < 2f ? Palette.Darken(Palette.Sand, 0.5f) : Palette.Darken(Palette.Stone, 0.5f);
                tex.SetPixel(x, z, c);
            }
            tex.Apply();

            var image = rt.gameObject.AddComponent<RawImage>();
            image.texture = tex;
            return map;
        }

        public void OnPointerDown(PointerEventData e)
        {
            if (e.button == PointerEventData.InputButton.Left) LookRequested?.Invoke(ToWorld(e));
            else if (e.button == PointerEventData.InputButton.Right) OrderRequested?.Invoke(ToWorld(e));
        }

        public void OnDrag(PointerEventData e)
        {
            if (e.button == PointerEventData.InputButton.Left) LookRequested?.Invoke(ToWorld(e));
        }

        /// <summary>The world point under the pointer. Height is left at zero for the caller to fill in.</summary>
        Vector3 ToWorld(PointerEventData e)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(_area, e.position, e.pressEventCamera, out Vector2 local);
            Vector2 n = Rect.PointToNormalized(_area.rect, local);
            return new Vector3((n.x - 0.5f) * WorldField.Half * 2f, 0f, (n.y - 0.5f) * WorldField.Half * 2f);
        }

        /// <summary>Start of a frame's markers. Unused markers from last frame get hidden in End.</summary>
        public void Begin() => _used = 0;

        public void Mark(Vector3 world, Color color, float size = 5f)
        {
            if (_used >= _markers.Count)
            {
                var m = Ui.Image(_area, color, null, "Marker");
                m.rectTransform.anchorMin = m.rectTransform.anchorMax = m.rectTransform.pivot = Vector2.one * 0.5f;
                _markers.Add(m);
            }
            var img = _markers[_used++];
            img.gameObject.SetActive(true);
            img.color = color;
            float scale = _area.sizeDelta.x / (WorldField.Half * 2f);
            img.rectTransform.anchoredPosition = new Vector2(world.x, world.z) * scale;
            img.rectTransform.sizeDelta = Vector2.one * size;
        }

        public void End()
        {
            for (int i = _used; i < _markers.Count; i++) _markers[i].gameObject.SetActive(false);
        }

        void OnDestroy()
        {
            var raw = GetComponent<RawImage>();
            if (raw != null && raw.texture != null) Destroy(raw.texture);
        }
    }
}
