using System.Collections.Generic;
using UnityEngine;

namespace Gloop
{
    /// <summary>The 2D expression of every gene: small soft shapes with +x pointing away from the body.</summary>
    public static class CellPartMeshes
    {
        static readonly Color Shade = new Color(0.86f, 0.86f, 0.9f);

        public static Mesh Taper(string key, float length, float baseWidth, float tipWidth) => Mesh2D.Cached("taper" + key, () =>
        {
            var o = Mesh2D.Taper(length, baseWidth, tipWidth);
            return new Mesh2D().Fan(o, new Vector2(length * 0.2f, 0f), Color.white, Shade, 0f, 0.2f).Stroke(o, Vector2.zero, 0.03f, Mesh2D.OutlineShade, 0.2f).Build(key);
        });

        public static Mesh Spike() => Mesh2D.Cached("spike", () =>
        {
            var o = new[] { new Vector2(-0.05f, 0.18f), new Vector2(0.72f, 0f), new Vector2(-0.05f, -0.18f) };
            return new Mesh2D().Fan(o, new Vector2(0.1f, 0f), Color.white, Shade, 0f, 0f).Stroke(o, Vector2.zero, 0.04f, Mesh2D.OutlineShade, 0f).Build("Spike");
        });

        public static Mesh Mandible() => Mesh2D.Cached("mandible", () =>
        {
            var pts = new List<Vector2> { new Vector2(0f, -0.05f), new Vector2(0.22f, 0.04f), new Vector2(0.46f, 0.06f), new Vector2(0.62f, -0.06f), new Vector2(0.4f, 0.22f), new Vector2(0.12f, 0.28f), new Vector2(-0.04f, 0.18f) };
            return new Mesh2D().Fan(pts, new Vector2(0.2f, 0.14f), Color.white, Shade, 0f, 0f).Stroke(pts, Vector2.zero, 0.035f, Mesh2D.OutlineShade, 0f).Build("Mandible");
        });

        public static Mesh SieveMouth() => Mesh2D.Cached("sieve", () =>
        {
            var o = Mesh2D.Ellipse(0.2f, 0.34f, 20);
            return new Mesh2D().Fan(o, new Vector2(0.04f, 0f), new Color(0.2f, 0.17f, 0.25f), Color.white, 0f, 0.2f).Stroke(o, Vector2.zero, 0.04f, Mesh2D.OutlineShade, 0.2f).Build("Sieve");
        });

        public static Mesh ShellPlate() => Mesh2D.Cached("shell", () =>
        {
            var o = Mesh2D.Ellipse(0.17f, 0.46f, 18);
            return new Mesh2D().Fan(o, Vector2.zero, Color.white, new Color(0.7f, 0.7f, 0.74f), 0f, 0.1f).Stroke(o, Vector2.zero, 0.04f, Mesh2D.OutlineShade, 0.1f).Build("Shell");
        });

        /// <summary>A comb of little hairs, for cilia and fuzz.</summary>
        public static Mesh Hairs(string key, int count, float spread, float length) => Mesh2D.Cached(key, () =>
        {
            var m = new Mesh2D();
            for (int i = 0; i < count; i++)
            {
                float y = count == 1 ? 0f : Mathf.Lerp(-spread, spread, i / (float)(count - 1));
                float tilt = y * 0.7f;
                var hair = Mesh2D.Taper(length, 0.045f, 0.012f, 6);
                for (int j = 0; j < hair.Length; j++)
                {
                    var p = hair[j];
                    hair[j] = new Vector2(p.x * Mathf.Cos(tilt) - p.y * Mathf.Sin(tilt), y + p.x * Mathf.Sin(tilt) + p.y * Mathf.Cos(tilt));
                }
                m.Fan(hair, new Vector2(length * 0.25f * Mathf.Cos(tilt), y + length * 0.25f * Mathf.Sin(tilt)), Color.white, Shade, 0f, 0f);
            }
            return m.Build(key);
        });
    }
}
