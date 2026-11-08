using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Core
{
    /// <summary>
    /// A debug view of how bodies are built: anything can add lines and joints during the frame, and they
    /// are drawn over the scene, through the bodies, after the camera renders. Off unless
    /// <see cref="Enabled"/> is set; bodies check <see cref="On"/> before doing any work.
    /// </summary>
    public static class SkeletonOverlay
    {
        /// <summary>Colours with a meaning, shared by the pool and the land so the two read alike.</summary>
        public static readonly Color Bone = new Color(0.33f, 0.85f, 0.88f, 0.95f);
        public static readonly Color Rest = new Color(0.52f, 0.59f, 0.68f, 0.55f);
        public static readonly Color Limb = new Color(0.95f, 0.62f, 0.3f, 0.95f);
        public static readonly Color Anchor = new Color(0.25f, 0.88f, 0.62f, 0.85f);
        public static readonly Color Tip = new Color(1f, 0.36f, 0.45f, 0.95f);
        public static readonly Color Chain = new Color(0.62f, 0.45f, 0.95f, 0.95f);

        struct Segment
        {
            public Vector3 A, B;
            public Color C;
        }

        /// <summary>Line width in screen pixels.</summary>
        const float Thickness = 2.5f;

        static readonly List<Segment> _lines = new List<Segment>();
        static Material _material;
        static bool _hooked;

        /// <summary>Switches the overlay on; usually from a debug panel.</summary>
        public static bool Enabled { get; set; }

        public static bool On => Enabled;

        public static void Line(Vector3 a, Vector3 b, Color color)
        {
            if (!On) return;
            Hook();
            _lines.Add(new Segment { A = a, B = b, C = color });
        }

        /// <summary>A small joint marker: a diamond facing the camera plane given by right and up.</summary>
        public static void Joint(Vector3 p, float size, Color color, Vector3 right, Vector3 up)
        {
            Vector3 r = right * size, u = up * size;
            Line(p + r, p + u, color);
            Line(p + u, p - r, color);
            Line(p - r, p - u, color);
            Line(p - u, p + r, color);
        }

        /// <summary>A joint for the flat pool, which is viewed straight down the z axis.</summary>
        public static void Joint2D(Vector3 p, float size, Color color) => Joint(p, size, color, Vector3.right, Vector3.up);

        /// <summary>A joint for the land: a small 3D cross that reads from any angle.</summary>
        public static void Joint3D(Vector3 p, float size, Color color)
        {
            Line(p - Vector3.right * size, p + Vector3.right * size, color);
            Line(p - Vector3.up * size, p + Vector3.up * size, color);
            Line(p - Vector3.forward * size, p + Vector3.forward * size, color);
        }

        public static void Polyline(IList<Vector3> points, Color color)
        {
            for (int i = 1; i < points.Count; i++) Line(points[i - 1], points[i], color);
        }

        static void Hook()
        {
            if (_hooked) return;
            _hooked = true;
            RenderPipelineManager.endCameraRendering += Draw;
        }

        static void Draw(ScriptableRenderContext context, Camera camera)
        {
            if (camera.cameraType != CameraType.Game) return;
            if (!On || _lines.Count == 0)
            {
                _lines.Clear();
                return;
            }
            if (_material == null)
            {
                _material = new Material(Shader.Find("Hidden/Internal-Colored")) { hideFlags = HideFlags.HideAndDontSave };
                _material.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
                _material.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
                _material.SetInt("_Cull", (int)CullMode.Off);
                _material.SetInt("_ZWrite", 0);
                // Always on top: the point is to see through the flesh.
                _material.SetInt("_ZTest", (int)CompareFunction.Always);
            }
            // GL lines are a single pixel; draw each as a thin strip facing the camera so it reads at any
            // distance. Points go into view space, and the strip is widened there by a constant pixel size.
            var view = camera.worldToCameraMatrix;
            float pixel = camera.orthographic
                ? camera.orthographicSize * 2f / camera.pixelHeight
                : 2f * Mathf.Tan(camera.fieldOfView * 0.5f * Mathf.Deg2Rad) / camera.pixelHeight;
            GL.PushMatrix();
            GL.LoadProjectionMatrix(camera.projectionMatrix);
            GL.modelview = Matrix4x4.identity;
            _material.SetPass(0);
            GL.Begin(GL.QUADS);
            foreach (var s in _lines)
            {
                Vector3 a = view.MultiplyPoint3x4(s.A), b = view.MultiplyPoint3x4(s.B);
                Vector2 d = new Vector2(b.x - a.x, b.y - a.y);
                if (d.sqrMagnitude < 1e-12f) continue;
                d.Normalize();
                Vector3 n = new Vector3(-d.y, d.x, 0f) * (Thickness * 0.5f);
                // In perspective a pixel covers more of the world further away (view space looks down -z).
                Vector3 na = n * pixel * (camera.orthographic ? 1f : -a.z);
                Vector3 nb = n * pixel * (camera.orthographic ? 1f : -b.z);
                GL.Color(s.C);
                GL.Vertex(a - na);
                GL.Vertex(a + na);
                GL.Vertex(b + nb);
                GL.Vertex(b - nb);
            }
            GL.End();
            GL.PopMatrix();
            // Bodies add their lines afresh every frame.
            _lines.Clear();
        }
    }
}
