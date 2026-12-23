using System.Collections.Generic;
using Groundwork.Geometry;
using Groundwork.Geometry.Unity;
using UnityEngine;

namespace Core
{
    /// <summary>
    /// Makes and shares the flat, faceted meshes of the 2D stages. The weight of each part, in uv.x, is how
    /// much the shader lets it drift.
    /// </summary>
    public static class Mesh2D
    {
        /// <summary>The shader displaces vertices, so culling needs some slack.</summary>
        const float DriftSlack = 1f;

        static readonly Dictionary<string, Mesh> Cache = new Dictionary<string, Mesh>();

        /// <summary>Makes a mesh the first time a key is asked for, and shares it from then on.</summary>
        public static Mesh Cached(string key, System.Func<Mesh> make)
        {
            if (!Cache.TryGetValue(key, out var m) || m == null) Cache[key] = m = make();
            return m;
        }

        /// <summary>Finishes a shape as a mesh that the drifting shader can use.</summary>
        public static Mesh ToDriftingMesh(this ShapeBatch shape, string name) => shape.Build().ToMesh(name, DriftSlack);

        public static Vector2[] Ellipse(float rx, float ry, int segments = 16) => Outlines.Ellipse(rx, ry, segments).ToUnity();

        /// <summary>A tapered strip along +x, base at the origin.</summary>
        public static Vector2[] Taper(float length, float baseWidth, float tipWidth, int segments = 10) =>
            Outlines.Taper(length, baseWidth, tipWidth, segments).ToUnity();

        /// <summary>A faceted polygon with a given number of sides, radius 1.</summary>
        public static Mesh Gem(int sides = 7) => Cached("gem" + sides, () =>
            new ShapeBatch().Facets(Ellipse(1f, 1f, sides), Vector2.zero).ToDriftingMesh("Gem"));

        /// <summary>An evenly lit polygon, radius 1.</summary>
        public static Mesh Disc() => Cached("disc", () =>
            new ShapeBatch().Facets(Ellipse(1f, 1f, 12), Vector2.zero, 1f, 1f, 0f).ToDriftingMesh("Disc"));

        /// <summary>A polygon fading to transparent at its rim. Used for faint halos and clouds.</summary>
        public static Mesh Glow() => Cached("glow", () =>
            new ShapeBatch().Halo(Ellipse(1f, 1f, 24), Vector2.zero).ToDriftingMesh("Glow"));
    }
}
