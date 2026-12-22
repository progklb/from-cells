using System.Collections.Generic;
using Groundwork.Geometry;
using Groundwork.Geometry.Unity;
using UnityEngine;

namespace Core
{
    /// <summary>Shares one copy of each low-poly solid that every 3D organism and prop is built from.</summary>
    public static class Mesh3D
    {
        static readonly Dictionary<string, Mesh> Cache = new Dictionary<string, Mesh>();

        static Mesh Cached(string name, System.Func<MeshData> make)
        {
            if (!Cache.TryGetValue(name, out var m) || m == null) Cache[name] = m = make().ToMesh(name);
            return m;
        }

        /// <summary>A coarse sphere of radius 1; the flat shader turns its quads into facets.</summary>
        public static Mesh Ball() => Cached("Ball", Solids.Ball);

        /// <summary>A cone, base at the origin, tip at +Y (length 1, base radius 0.5).</summary>
        public static Mesh Cone() => Cached("Cone", Solids.Cone);

        /// <summary>A limb segment from origin to +Y (length 1), slightly thicker at the root.</summary>
        public static Mesh Limb() => Cached("Limb", Solids.Limb);

        /// <summary>A unit cube centred on the origin.</summary>
        public static Mesh Box() => Cached("Box", Solids.Box);
    }
}
