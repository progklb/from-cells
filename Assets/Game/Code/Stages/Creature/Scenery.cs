using UnityEngine;
using Core;
using Groundwork.Geometry;
using Groundwork.Geometry.Unity;

namespace LongMemory
{
    /// <summary>Static dressing for the land stages: forests and rocks in one batched mesh, plus the void.</summary>
    public static class Scenery
    {
        public static void Build(Transform parent, WorldField field, int seed)
        {
            var (terrain, _) = Sculpt.Make("Terrain", parent, field.BuildMesh(), Materials.Flat, Color.white, castShadow: true);

            var water = BuildWater(parent, field);
            water.name = "Water";

            var batch = new MeshBatch();
            var rng = new System.Random(seed);
            const int attempts = 1500;
            for (int i = 0; i < attempts; i++)
            {
                float x = Range(rng, -WorldField.Half + 3f, WorldField.Half - 3f);
                float z = Range(rng, -WorldField.Half + 3f, WorldField.Half - 3f);
                float h = field.Height(x, z);
                float forest = Mathf.PerlinNoise(x * 0.03f + seed % 97, z * 0.03f + 11f);
                if (field.IsGrass(x, z))
                {
                    if (forest > 0.5f && rng.NextDouble() < (forest - 0.5f) * 3f) AddTree(batch, rng, new Vector3(x, h, z));
                }
                else if (h >= WorldField.GrassLine && rng.NextDouble() < 0.12)
                {
                    AddRock(batch, rng, new Vector3(x, h, z));
                }
            }
            Sculpt.Make("Forest", parent, batch.Build().ToMesh("Forest"), Materials.Flat, Color.white, castShadow: true);
        }

        /// <summary>The dark grid beneath the world's edge. Returned so that it can follow the camera.</summary>
        public static Transform BuildVoid(Transform parent, float y)
        {
            var mesh = new Mesh { name = "VoidQuad" };
            mesh.vertices = new[] { new Vector3(-1, 0, -1), new Vector3(-1, 0, 1), new Vector3(1, 0, 1), new Vector3(1, 0, -1) };
            mesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 2000f);
            var (go, _) = Sculpt.Make("Void", parent, mesh, Materials.New("LongMemory/VoidGrid"), Color.white);
            go.transform.position = new Vector3(0f, y, 0f);
            go.transform.localScale = new Vector3(900f, 1f, 900f);
            return go.transform;
        }

        static GameObject BuildWater(Transform parent, WorldField field)
        {
            var mesh = new Mesh { name = "WaterQuad" };
            float h = WorldField.Half;
            mesh.vertices = new[] { new Vector3(-h, 0, -h), new Vector3(-h, 0, h), new Vector3(h, 0, h), new Vector3(h, 0, -h) };
            mesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            mesh.RecalculateBounds();
            var (go, _) = Sculpt.Make("Water", parent, mesh, Materials.New("LongMemory/Water"), Color.white);
            go.transform.position = new Vector3(0f, field.WaterLevel, 0f);
            return go;
        }

        static void AddTree(MeshBatch batch, System.Random rng, Vector3 p)
        {
            float s = Range(rng, 0.8f, 1.5f);
            Color leaf = Color.Lerp(Palette.Forest, Palette.Sage, Range(rng, 0f, 0.35f));
            batch.AddBox(Matrix4x4.TRS(p + Vector3.up * 1f * s, Quaternion.identity, new Vector3(0.35f, 2f, 0.35f) * s), Palette.Terracotta);
            Quaternion yaw = Quaternion.Euler(0f, Range(rng, 0f, 90f), 0f);
            batch.AddBox(Matrix4x4.TRS(p + Vector3.up * 2.4f * s, yaw, new Vector3(1.9f, 1.1f, 1.9f) * s), leaf);
            batch.AddBox(Matrix4x4.TRS(p + Vector3.up * 3.3f * s, yaw, new Vector3(1.2f, 0.9f, 1.2f) * s), Color.Lerp(leaf, Palette.Sage, 0.25f));
        }

        static void AddRock(MeshBatch batch, System.Random rng, Vector3 p)
        {
            float s = Range(rng, 0.5f, 1.4f);
            Quaternion rot = Quaternion.Euler(Range(rng, -10f, 10f), Range(rng, 0f, 90f), Range(rng, -10f, 10f));
            batch.AddBox(Matrix4x4.TRS(p + Vector3.up * 0.3f * s, rot, new Vector3(1.2f, 0.8f, 1f) * s), Palette.PaleStone);
        }

        static float Range(System.Random rng, float a, float b) => a + (b - a) * (float)rng.NextDouble();
    }
}
