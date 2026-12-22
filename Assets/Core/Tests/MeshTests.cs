using NUnit.Framework;
using UnityEngine;
using Groundwork.Geometry;
using Groundwork.Geometry.Unity;

namespace Core.Tests
{
    /// <summary>Checks the batched primitives are closed and face outward, so back-face culling never hides them.</summary>
    public sealed class MeshTests
    {
        [Test]
        public void EveryFaceOfAStoneFacesOutward()
        {
            var batch = new MeshBatch();
            batch.AddStone(Matrix4x4.TRS(Vector3.zero, Quaternion.Euler(10f, 30f, -8f), new Vector3(2f, 0.6f, 1.3f)), Color.white);
            var mesh = batch.Build().ToMesh("Stone");
            var v = mesh.vertices;
            var t = mesh.triangles;
            Assert.AreEqual(6 * 2 + 8, t.Length / 3, "six squares as two triangles each, and eight corner triangles");
            for (int i = 0; i < t.Length; i += 3)
            {
                Vector3 a = v[t[i]], b = v[t[i + 1]], c = v[t[i + 2]];
                Vector3 facing = Vector3.Cross(b - a, c - a);
                Assert.Greater(Vector3.Dot(facing, (a + b + c) / 3f), 0f, $"triangle {i / 3} faces inward");
            }
            Object.DestroyImmediate(mesh);
        }
    }
}
