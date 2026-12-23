using UnityEngine;
using Core;
using Groundwork.Geometry;
using Groundwork.Geometry.Unity;

namespace LongMemory
{
    /// <summary>Anything an animal can stand on.</summary>
    public interface IGround
    {
        float Height(float x, float z);
    }

    /// <summary>The level floor of the genome editor.</summary>
    public sealed class FlatGround : IGround
    {
        readonly float _level;
        public FlatGround(float level) => _level = level;
        public float Height(float x, float z) => _level;
    }

    /// <summary>
    /// The planet's surface: a finite terraced slab that hangs in the void, with a sea to the south.
    /// Visible terraces are quantised; walking uses a bilinear blend so feet don't pop.
    /// </summary>
    public sealed class WorldField : IGround
    {
        public const int Cells = 120;
        public const float CellSize = 2f;
        public const float Half = Cells * CellSize * 0.5f;
        public const float Terrace = 0.7f;
        const float SkirtDepth = 10f;
        const float SandLine = 1.2f;
        public const float GrassLine = 11f;
        const float PeakLine = 15f;

        readonly float[,] _heights = new float[Cells, Cells];
        readonly Vector2 _offset;

        /// <summary>
        /// Sea level; the terrain below it is the lake bed. Sits halfway between two terraces,
        /// because terraces are multiples of Terrace and a shared plane would z-fight.
        /// </summary>
        public float WaterLevel => -Terrace * 0.5f;

        public WorldField(int seed)
        {
            var rng = new System.Random(seed);
            _offset = new Vector2((float)rng.NextDouble() * 900f, (float)rng.NextDouble() * 900f);
            for (int z = 0; z < Cells; z++)
            for (int x = 0; x < Cells; x++)
            {
                float raw = RawHeight(CellCenter(x), CellCenter(z));
                _heights[x, z] = Mathf.Round(raw / Terrace) * Terrace;
            }
        }

        static float CellCenter(int i) => (i + 0.5f) * CellSize - Half;

        float RawHeight(float wx, float wz)
        {
            float n = Noise(wx, wz, 0.012f) * 14f + Noise(wx + 80f, wz, 0.035f) * 5f + Noise(wx, wz + 40f, 0.09f) * 1.2f - 8f;
            // Tilt the land up out of the southern sea.
            float tilt = Mathf.SmoothStep(-1f, 1f, (wz + Half) / (Half * 1.1f)) * 7f - 3.5f;
            float h = n + tilt + 1.5f;
            // Ridges are steeper than valleys, which reads better once terraced.
            return h > 2f ? 2f + (h - 2f) * 1.5f : h;
        }

        float Noise(float x, float z, float scale) => Mathf.PerlinNoise(_offset.x + x * scale + 500f, _offset.y + z * scale + 500f);

        public float Height(float x, float z)
        {
            float gx = Mathf.Clamp((x + Half) / CellSize - 0.5f, 0f, Cells - 1.001f);
            float gz = Mathf.Clamp((z + Half) / CellSize - 0.5f, 0f, Cells - 1.001f);
            int ix = (int)gx, iz = (int)gz;
            float fx = gx - ix, fz = gz - iz;
            float a = Mathf.Lerp(_heights[ix, iz], _heights[ix + 1, iz], fx);
            float b = Mathf.Lerp(_heights[ix, iz + 1], _heights[ix + 1, iz + 1], fx);
            return Mathf.Max(Mathf.Lerp(a, b, fz), WaterLevel - 0.5f);
        }

        public bool IsWater(float x, float z) => Height(x, z) < WaterLevel - 0.1f;
        public bool IsGrass(float x, float z) => BiomeAt(x, z) == Biome.Grass;

        public static bool InBounds(float x, float z, float margin = 4f) =>
            Mathf.Abs(x) < Half - margin && Mathf.Abs(z) < Half - margin;

        public static Vector3 Clamp(Vector3 p, float margin = 4f)
        {
            p.x = Mathf.Clamp(p.x, -Half + margin, Half - margin);
            p.z = Mathf.Clamp(p.z, -Half + margin, Half - margin);
            return p;
        }

        /// <summary>Finds the land closest to the sea along the map's centre line, for arrivals.</summary>
        public Vector3 FindShore()
        {
            for (float z = -Half + 6f; z < Half - 6f; z += 2f)
            {
                if (Height(0f, z) >= WaterLevel + 0.6f) return new Vector3(0f, Height(0f, z), z + 2f);
            }
            return Vector3.zero;
        }

        enum Biome { Bed, Sand, Grass, Stone, Peak }

        Biome BiomeAt(float x, float z)
        {
            float h = Height(x, z);
            if (h < WaterLevel) return Biome.Bed;
            if (h < SandLine) return Biome.Sand;
            if (h < GrassLine) return Biome.Grass;
            return h < PeakLine ? Biome.Stone : Biome.Peak;
        }

        Color ColorAt(int x, int z)
        {
            float wx = CellCenter(x), wz = CellCenter(z);
            float h = _heights[x, z];
            float patch = Noise(wx + 300f, wz + 300f, 0.05f);
            float jitter = (Noise(wx, wz, 0.9f) - 0.5f) * 0.05f;
            Color c;
            if (h < WaterLevel) c = Color.Lerp(Palette.Sand, Palette.Lake, 0.45f);
            else if (h < SandLine) c = Palette.Sand;
            else if (h < GrassLine) c = Color.Lerp(Palette.Sage, Palette.Forest, Mathf.Clamp01((patch - 0.5f) * 1.6f));
            else if (h < PeakLine) c = Palette.Stone;
            else c = Palette.PaleStone;
            return new Color(c.r + jitter, c.g + jitter, c.b + jitter);
        }

        public Mesh BuildMesh()
        {
            var batch = new MeshBatch();
            float half = CellSize * 0.5f;
            for (int z = 0; z < Cells; z++)
            for (int x = 0; x < Cells; x++)
            {
                float h = _heights[x, z];
                Color c = ColorAt(x, z);
                Vector3 p = new Vector3(CellCenter(x), h, CellCenter(z));
                batch.AddQuadUp(p, half, c);
                Color wall = Palette.Darken(Color.Lerp(c, Palette.Terracotta, 0.5f), 0.82f);
                Side(batch, p, half, x + 1 < Cells ? _heights[x + 1, z] : -SkirtDepth, Vector3.right, wall);
                Side(batch, p, half, x > 0 ? _heights[x - 1, z] : -SkirtDepth, Vector3.left, wall);
                Side(batch, p, half, z + 1 < Cells ? _heights[x, z + 1] : -SkirtDepth, Vector3.forward, wall);
                Side(batch, p, half, z > 0 ? _heights[x, z - 1] : -SkirtDepth, Vector3.back, wall);
            }
            return batch.Build().ToMesh("Terrain");
        }

        static void Side(MeshBatch batch, Vector3 top, float half, float neighbor, Vector3 dir, Color color)
        {
            float drop = top.y - neighbor;
            if (drop <= 0f) return;
            Vector3 edge = top + dir * half;
            Vector3 along = new Vector3(dir.z, 0f, -dir.x) * half;
            batch.AddWall(edge - along, edge + along, drop, dir, color);
        }
    }
}
