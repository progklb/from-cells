using System.Collections.Generic;
using UnityEngine;

namespace LongMemory
{
    /// <summary>The few flat, vertex-faded shapes the journey draws its light and shade with.</summary>
    public static class TideMeshes
    {
        static readonly Dictionary<string, Mesh> Cache = new Dictionary<string, Mesh>();

        static Mesh Cached(string key, System.Func<Mesh> make)
        {
            if (!Cache.TryGetValue(key, out var m) || m == null) Cache[key] = m = make();
            return m;
        }

        /// <summary>A flat disc of radius 1 on the ground plane, solid at the centre and clear at the rim.</summary>
        public static Mesh Disc() => Cached("disc", () => Fan(24, 1f, 0f));

        /// <summary>A flat disc of radius 1, evenly solid with a soft rim, for shadows.</summary>
        public static Mesh Blot() => Cached("blot", () => Fan(24, 1f, 0.5f));

        /// <summary>A thin flat ring of radius 1 on the ground plane.</summary>
        public static Mesh Ring() => Cached("ring", () =>
        {
            const int sides = 48;
            var verts = new List<Vector3>();
            var colours = new List<Color>();
            var tris = new List<int>();
            for (int i = 0; i <= sides; i++)
            {
                float a = i / (float)sides * Mathf.PI * 2f;
                var d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                verts.Add(d * 0.94f); colours.Add(new Color(1f, 1f, 1f, 0f));
                verts.Add(d); colours.Add(Color.white);
                if (i == sides) continue;
                int k = i * 2;
                tris.AddRange(new[] { k, k + 2, k + 1, k + 1, k + 2, k + 3 });
            }
            return Build("Ring", verts, colours, tris);
        });

        /// <summary>An open cylinder of radius 1 from y 0 to 1, glowing at its base and fading out towards the top.</summary>
        public static Mesh Shaft() => Cached("shaft", () =>
        {
            const int sides = 10;
            var verts = new List<Vector3>();
            var colours = new List<Color>();
            var tris = new List<int>();
            for (int i = 0; i <= sides; i++)
            {
                float a = i / (float)sides * Mathf.PI * 2f;
                var d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                verts.Add(d); colours.Add(Color.white);
                verts.Add(d + Vector3.up); colours.Add(new Color(1f, 1f, 1f, 0f));
                if (i == sides) continue;
                int k = i * 2;
                tris.AddRange(new[] { k, k + 1, k + 2, k + 2, k + 1, k + 3 });
            }
            return Build("Shaft", verts, colours, tris);
        });

        /// <summary>A flat arrowhead on the ground plane, one unit long, pointing along +Z.</summary>
        public static Mesh Chevron() => Cached("chevron", () =>
        {
            var verts = new List<Vector3> { new Vector3(0f, 0f, 0.5f), new Vector3(0.45f, 0f, -0.5f), new Vector3(0f, 0f, -0.15f), new Vector3(-0.45f, 0f, -0.5f) };
            var colours = new List<Color> { Color.white, new Color(1f, 1f, 1f, 0.2f), new Color(1f, 1f, 1f, 0.6f), new Color(1f, 1f, 1f, 0.2f) };
            return Build("Chevron", verts, colours, new List<int> { 0, 1, 2, 0, 2, 3 });
        });

        static Mesh Fan(int sides, float centre, float rim)
        {
            var verts = new List<Vector3> { Vector3.zero };
            var colours = new List<Color> { new Color(1f, 1f, 1f, centre) };
            var tris = new List<int>();
            for (int i = 0; i <= sides; i++)
            {
                float a = i / (float)sides * Mathf.PI * 2f;
                verts.Add(new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)));
                colours.Add(new Color(1f, 1f, 1f, rim));
                if (i < sides) { tris.Add(0); tris.Add(i + 2); tris.Add(i + 1); }
            }
            return Build("Fan", verts, colours, tris);
        }

        static Mesh Build(string name, List<Vector3> verts, List<Color> colours, List<int> tris)
        {
            var mesh = new Mesh { name = name };
            mesh.SetVertices(verts);
            mesh.SetColors(colours);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
