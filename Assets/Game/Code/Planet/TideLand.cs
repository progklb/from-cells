using System.Collections.Generic;
using UnityEngine;

namespace LongMemory
{
    /// <summary>
    /// The ground of the whole journey as one height function: a shallow tidal pool around the start,
    /// rising up-screen to a beach, puddles and dunes, with deep open sea around the rest. The sea level is
    /// zero, so anywhere the ground dips below it is water, puddles included. Plain C#, decided by a seed.
    /// </summary>
    public sealed class TideLand
    {
        /// <summary>A disc of sunlight reaching the floor of the pool.</summary>
        public readonly struct Sunbeam
        {
            public readonly Vector2 Centre;
            public readonly float Radius;
            public Sunbeam(Vector2 centre, float radius) { Centre = centre; Radius = radius; }
        }

        /// <summary>
        /// A rain pool on the beach or dunes, with its own water surface. The ground around it is levelled
        /// into a terrace and a bowl is pressed into the middle, so it sits naturally on any slope.
        /// </summary>
        public readonly struct Puddle
        {
            /// <summary>Share of the radius that holds water; the rest is the levelled terrace.</summary>
            public const float Pool = 0.6f;
            public readonly Vector2 Centre;
            public readonly float Radius, Level, Depth;
            public Puddle(Vector2 centre, float radius, float level, float depth) { Centre = centre; Radius = radius; Level = level; Depth = depth; }
            public float WaterRadius => Radius * Pool;
        }

        /// <summary>The square of ground that exists, in metres on each axis. Nothing goes beyond it.</summary>
        public const float Min = -660f, Max = 740f;

        static JourneySettings Tuning => JourneySettings.Instance;
        static readonly float Root2 = Mathf.Sqrt(2f);

        readonly List<Puddle> _puddles = new List<Puddle>();
        readonly List<Sunbeam> _beams = new List<Sunbeam>();
        readonly float _ox, _oz, _phase;

        public TideLand(int seed)
        {
            var rng = new System.Random(seed);
            _ox = (float)rng.NextDouble() * 900f;
            _oz = (float)rng.NextDouble() * 900f;
            _phase = (float)rng.NextDouble() * 6.28f;
            PlacePuddles(rng);
            PlaceBeams(rng);
            Goal = Surface(FromAxes(Coast(0f) + Tuning.GoalInland, 0f));
        }

        public IReadOnlyList<Sunbeam> Beams => _beams;

        /// <summary>Where the last form lays its eggs: the crest of the dunes, straight up-screen from the start.</summary>
        public Vector3 Goal { get; }

        /// <summary>Distance up-screen, towards the shore.</summary>
        public static float Up(Vector3 p) => (p.x + p.z) / Root2;

        /// <summary>Distance across the screen, left to right.</summary>
        public static float Across(Vector3 p) => (p.x - p.z) / Root2;

        public static Vector3 FromAxes(float up, float across) => new Vector3((up + across) / Root2, 0f, (up - across) / Root2);

        /// <summary>How far up-screen the waterline lies at a point across the screen.</summary>
        public float Coast(float across)
        {
            var t = Tuning;
            float wave = Mathf.Sin(across * 0.011f + _phase) * 0.6f + (Mathf.PerlinNoise(across * 0.02f + _ox, _oz) - 0.5f) * 0.8f;
            return t.ShoreDistance + t.CoastWiggle * wave;
        }

        public float Height(float x, float z) => Puddled(x, z, Bare(x, z));

        public float Height(Vector3 p) => Height(p.x, p.z);

        /// <summary>Whether a point is under water: the sea, or a puddle.</summary>
        public bool IsWater(Vector3 p)
        {
            float h = Height(p.x, p.z);
            return h < 0f || InPuddle(p, h);
        }

        /// <summary>How deep the water is over a point, in metres: 0 on dry ground.</summary>
        public float Depth(Vector3 p)
        {
            float h = Height(p.x, p.z);
            if (h < 0f) return -h;
            var q = new Vector2(p.x, p.z);
            foreach (var pd in _puddles)
                if (h < pd.Level && Vector2.Distance(q, pd.Centre) < pd.WaterRadius) return pd.Level - h;
            return 0f;
        }

        /// <summary>
        /// Whether the water at a point is deep enough for a swimmer of this length. Large hunters keep to deep
        /// water, so the shallows are a refuge for anything small enough to stay in them.
        /// </summary>
        public bool DeepEnough(Vector3 p, float length) => Depth(p) >= length * Tuning.Draught;

        public IReadOnlyList<Puddle> Puddles => _puddles;

        /// <summary>The ground point under a position, at its height.</summary>
        public Vector3 Surface(Vector3 p) => new Vector3(p.x, Height(p.x, p.z), p.z);

        /// <summary>Keeps a point a margin inside the edge of the world.</summary>
        public static Vector3 Contain(Vector3 p, float margin) =>
            new Vector3(Mathf.Clamp(p.x, Min + margin, Max - margin), p.y, Mathf.Clamp(p.z, Min + margin, Max - margin));

        /// <summary>How far a point is inland of the waterline; negative out at sea.</summary>
        public float Inland(Vector3 p) => Up(p) - Coast(Across(p));

        /// <summary>The ground's slope at a point: up-hill direction times steepness.</summary>
        public Vector3 Gradient(Vector3 p, float step)
        {
            float hx = Height(p.x + step, p.z) - Height(p.x - step, p.z);
            float hz = Height(p.x, p.z + step) - Height(p.x, p.z - step);
            return new Vector3(hx, 0f, hz) / (2f * step);
        }

        public bool InSunbeam(Vector3 p, out float strength)
        {
            strength = 0f;
            var q = new Vector2(p.x, p.z);
            foreach (var b in _beams)
            {
                float d = Vector2.Distance(q, b.Centre);
                if (d < b.Radius) strength = Mathf.Max(strength, 1f - d / b.Radius);
            }
            return strength > 0f;
        }

        /// <summary>The ground without puddles. The puddles are pressed into it afterwards.</summary>
        float Bare(float x, float z)
        {
            var t = Tuning;
            var p = new Vector3(x, 0f, z);
            float across = Across(p);
            float inland = Up(p) - Coast(across);

            if (inland < 0f)
            {
                // The pool floor: gentle relief at every scale, ridged reefs, and a drop to the open sea.
                float relief = Fbm(x * 0.03f, z * 0.03f) - 0.5f;
                float reef = 1f - Mathf.Abs(Mathf.PerlinNoise(x * 0.012f + _oz, z * 0.012f + _ox) * 2f - 1f);
                float floor = -t.PoolDepth - relief * t.PoolRelief + Mathf.Pow(reef, 6f) * t.Reefs;
                // Trenches: a network of narrow channels where the floor drops away, and the big hunters live.
                float channel = Mathf.PerlinNoise(x * t.TrenchScale + _oz * 0.7f, z * t.TrenchScale + _ox * 0.7f) * 2f - 1f;
                floor -= Mathf.Pow(1f - Mathf.Abs(channel), 8f) * t.TrenchDepth;
                float r = Mathf.Sqrt(x * x + z * z);
                // The shallows around the start: a warm flat too shallow for anything large to follow you into.
                float flats = 1f - Smooth(t.ShallowsRadius * 0.6f, t.ShallowsRadius, r);
                floor = Mathf.Lerp(floor, -t.ShallowsDepth * (1f + relief * 0.6f), flats);
                floor -= t.OpenSeaDepth * Smooth(t.PoolRadius, t.PoolRadius * 1.35f, r);
                return Mathf.Lerp(floor, 0f, Smooth(-t.ShelfWidth, 0f, inland));
            }

            float dunes = t.DuneHeight * Smooth(t.BeachWidth, t.BeachWidth + t.DuneRise, inland);
            float ripple = (Fbm(x * 0.025f + 40f, z * 0.025f) - 0.5f) * t.DuneRelief * Smooth(0f, t.BeachWidth, inland);
            return inland * t.BeachSlope + dunes + ripple;
        }

        float Puddled(float x, float z, float h)
        {
            var q = new Vector2(x, z);
            foreach (var p in _puddles)
            {
                float d = Vector2.Distance(q, p.Centre) / p.Radius;
                if (d >= 1f) continue;
                // Level a terrace just above the water, then press the bowl into its middle.
                h = Mathf.Lerp(h, p.Level + 0.25f, Smooth(1f, Puddle.Pool, d));
                if (d >= Puddle.Pool) continue;
                float k = 1f - (d / Puddle.Pool) * (d / Puddle.Pool);
                h -= (p.Depth + 0.25f) * k * k;
            }
            return h;
        }

        /// <summary>Whether a point lies under a puddle's water, given the ground height there.</summary>
        bool InPuddle(Vector3 point, float ground)
        {
            var q = new Vector2(point.x, point.z);
            foreach (var p in _puddles)
                if (ground < p.Level && Vector2.Distance(q, p.Centre) < p.WaterRadius) return true;
            return false;
        }

        void PlacePuddles(System.Random rng)
        {
            var t = Tuning;
            float reach = t.BeachWidth + t.DuneRise * 0.8f;
            for (int i = 0; i < t.Puddles; i++)
            {
                // Half of them step up the dunes towards the goal, so the crossing can be made in hops.
                bool path = i % 2 == 0;
                float along = path ? Mathf.Lerp(12f, reach, (i + 0.5f) / t.Puddles) : Range(rng, 10f, reach);
                float across = path ? Range(rng, -40f, 40f) : Range(rng, -220f, 220f);
                Vector3 c = FromAxes(Coast(across) + along, across);
                float radius = Range(rng, t.PuddleRadius * 0.6f, t.PuddleRadius * 1.4f);
                float level = Bare(c.x, c.z);
                _puddles.Add(new Puddle(new Vector2(c.x, c.z), radius, level, Range(rng, 0.8f, 1.6f)));
            }
        }

        void PlaceBeams(System.Random rng)
        {
            var t = Tuning;
            int tries = 0;
            while (_beams.Count < t.Sunbeams && tries++ < t.Sunbeams * 20)
            {
                float a = Range(rng, 0f, Mathf.PI * 2f);
                // Most beams fall near the start, where the small forms live.
                float r = t.SunbeamField * Mathf.Pow((float)rng.NextDouble(), 1.6f);
                var c = new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r);
                if (Bare(c.x, c.z) > -0.5f) continue;
                float radius = t.SunbeamRadius * Mathf.Lerp(0.6f, 1.6f, r / t.SunbeamField) * Range(rng, 0.7f, 1.3f);
                _beams.Add(new Sunbeam(new Vector2(c.x, c.z), radius));
            }
        }

        float Fbm(float x, float z)
        {
            float sum = 0f, amp = 0.5f, norm = 0f;
            for (int i = 0; i < 4; i++)
            {
                sum += Mathf.PerlinNoise(x + _ox, z + _oz) * amp;
                norm += amp;
                x *= 2.1f; z *= 2.1f; amp *= 0.5f;
            }
            return sum / norm;
        }

        static float Smooth(float a, float b, float x) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(a, b, x));

        static float Range(System.Random rng, float a, float b) => a + (float)rng.NextDouble() * (b - a);
    }
}
