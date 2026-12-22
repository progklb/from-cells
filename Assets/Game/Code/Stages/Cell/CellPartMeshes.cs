using UnityEngine;
using Core;
using Groundwork.Geometry;
using Groundwork.Geometry.Unity;

namespace LongMemory
{
    /// <summary>The 2D expression of every gene: small faceted shapes with +x pointing away from the body.</summary>
    public static class CellPartMeshes
    {
        const float Rim = 0.02f;
        static readonly Color RimShade = new Color(1f, 1f, 1f, 0.9f);

        static Mesh Shape(string key, Vector2[] outline, Vector2 center) => Mesh2D.Cached(key, () =>
            new ShapeBatch().Facets(outline, center, 0.6f, 1f, 0.2f).Stroke(outline, Rim, RimShade, 0.2f).ToDriftingMesh(key));

        public static Mesh Taper(string key, float length, float baseWidth, float tipWidth) =>
            Shape("taper" + key, Mesh2D.Taper(length, baseWidth, tipWidth), new Vector2(length * 0.3f, 0f));

        public static Mesh Spike() => Shape("spike", new[] { new Vector2(-0.05f, 0.17f), new Vector2(0.74f, 0f), new Vector2(-0.05f, -0.17f) }, new Vector2(0.15f, 0f));

        public static Mesh Mandible() => Shape("mandible", new[] { new Vector2(0f, -0.04f), new Vector2(0.34f, 0.03f), new Vector2(0.66f, -0.08f), new Vector2(0.42f, 0.22f), new Vector2(0.1f, 0.26f), new Vector2(-0.04f, 0.14f) }, new Vector2(0.2f, 0.12f));

        public static Mesh FilterMouth() => Shape("filter", new[] { new Vector2(-0.06f, 0.34f), new Vector2(0.14f, 0.26f), new Vector2(0.2f, 0f), new Vector2(0.14f, -0.26f), new Vector2(-0.06f, -0.34f) }, new Vector2(0.02f, 0f));

        /// <summary>A short flared funnel, wide end outward.</summary>
        public static Mesh Nozzle() => Shape("nozzle", new[] { new Vector2(0f, 0.06f), new Vector2(0.2f, 0.12f), new Vector2(0.2f, -0.12f), new Vector2(0f, -0.06f) }, new Vector2(0.08f, 0f));

        public static Mesh Plate() => Shape("plate", new[] { new Vector2(-0.08f, 0.42f), new Vector2(0.1f, 0.34f), new Vector2(0.16f, 0f), new Vector2(0.1f, -0.34f), new Vector2(-0.08f, -0.42f) }, new Vector2(0.02f, 0f));

        /// <summary>A comb of fine hairs, for cilia and insulation.</summary>
        public static Mesh Hairs(string key, int count, float spread, float length) => Mesh2D.Cached(key, () =>
        {
            var m = new ShapeBatch();
            for (int i = 0; i < count; i++)
            {
                float y = count == 1 ? 0f : Mathf.Lerp(-spread, spread, i / (float)(count - 1));
                float tilt = y * 0.6f;
                var hair = new[] { new Vector2(0f, -0.022f), new Vector2(length, 0f), new Vector2(0f, 0.022f) };
                for (int j = 0; j < hair.Length; j++)
                {
                    var p = hair[j];
                    hair[j] = new Vector2(p.x * Mathf.Cos(tilt) - p.y * Mathf.Sin(tilt), y + p.x * Mathf.Sin(tilt) + p.y * Mathf.Cos(tilt));
                }
                m.Facets(hair, new Vector2(length * 0.25f * Mathf.Cos(tilt), y + length * 0.25f * Mathf.Sin(tilt)), 0.8f, 1f, 0f);
            }
            return m.ToDriftingMesh(key);
        });
    }
}
