using UnityEngine;
using UnityEngine.UI;

namespace Core
{
    /// <summary>
    /// A colour closing in from the edges of the screen: clear in the middle, thick at the borders.
    /// Created as the first child of its root, so it sits under every panel and tints only the world.
    /// </summary>
    public static class EdgeTint
    {
        const int Size = 128;
        static Sprite _sprite;

        public static Image Create(RectTransform root, Color color)
        {
            var image = Ui.Image(root, color, Falloff(), "EdgeTint");
            image.rectTransform.Stretch();
            image.raycastTarget = false;
            image.transform.SetAsFirstSibling();
            return image;
        }

        /// <summary>A soft ring: transparent in the middle, rising to opaque at the corners.</summary>
        static Sprite Falloff()
        {
            if (_sprite != null) return _sprite;
            var tex = new Texture2D(Size, Size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "EdgeTint" };
            var pixels = new Color32[Size * Size];
            for (int y = 0; y < Size; y++)
            for (int x = 0; x < Size; x++)
            {
                float dx = (x + 0.5f) / Size * 2f - 1f, dy = (y + 0.5f) / Size * 2f - 1f;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                float a = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.35f, 1.25f, d));
                pixels[y * Size + x] = new Color32(255, 255, 255, (byte)(a * 255f));
            }
            tex.SetPixels32(pixels);
            tex.Apply();
            _sprite = Sprite.Create(tex, new Rect(0, 0, Size, Size), new Vector2(0.5f, 0.5f));
            return _sprite;
        }
    }
}
