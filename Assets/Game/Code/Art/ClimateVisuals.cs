using UnityEngine;

namespace LongMemory
{
    /// <summary>Pushes the planet's mood into the global shader uniforms, so that the whole world reacts at once.</summary>
    public sealed class ClimateVisuals
    {
        static readonly int Sky = Shader.PropertyToID("_WorldSky");
        static readonly int Ground = Shader.PropertyToID("_WorldGround");
        static readonly int Fog = Shader.PropertyToID("_WorldFog");
        static readonly int Snow = Shader.PropertyToID("_WorldSnow");
        static readonly int Scorch = Shader.PropertyToID("_WorldScorch");
        static readonly int Wind = Shader.PropertyToID("_WorldWind");
        static readonly int FogStart = Shader.PropertyToID("_WorldFogStart");
        static readonly int FogEnd = Shader.PropertyToID("_WorldFogEnd");

        readonly PlanetClimate _climate;
        readonly PlanetIdentity _planet;
        Light _sun;

        public ClimateVisuals(PlanetClimate climate, PlanetIdentity planet = null)
        {
            _climate = climate;
            _planet = planet;
        }

        /// <summary>0 at the pool's surface film, 1 in the deep. Pool colours darken and cool with it.</summary>
        public float PoolDepth { get; set; }

        public Light Sun => _sun;

        public void SetSun(Light sun) => _sun = sun;

        public void SetFogRange(float start, float end)
        {
            Shader.SetGlobalFloat(FogStart, start);
            Shader.SetGlobalFloat(FogEnd, end);
        }

        public Palette.LandColors CurrentLand()
        {
            var a = Palette.Land(_climate.Previous);
            var b = Palette.Land(_climate.Current);
            float k = _climate.Blend;
            var c = new Palette.LandColors
            {
                Sky = Color.Lerp(a.Sky, b.Sky, k), Ground = Color.Lerp(a.Ground, b.Ground, k),
                Fog = Color.Lerp(a.Fog, b.Fog, k), SunTint = Color.Lerp(a.SunTint, b.SunTint, k),
            };
            if (_planet != null)
            {
                Color tint = _planet.Tint;
                c.Sky = Color.Lerp(c.Sky, tint * 0.7f, 0.12f);
                c.Fog = Color.Lerp(c.Fog, tint * 0.1f, 0.2f);
            }
            return c;
        }

        public Palette.PoolColors CurrentPool()
        {
            var a = Palette.Pool(_climate.Previous);
            var b = Palette.Pool(_climate.Current);
            float k = _climate.Blend;
            var c = new Palette.PoolColors
            {
                Deep = Color.Lerp(a.Deep, b.Deep, k), Shallow = Color.Lerp(a.Shallow, b.Shallow, k), Caustic = Color.Lerp(a.Caustic, b.Caustic, k),
            };
            if (_planet != null)
            {
                // Every world has its own cast; it shows most in the grid and the light.
                Color tint = _planet.Tint;
                c.Deep = Color.Lerp(c.Deep, tint * 0.09f, 0.35f);
                c.Shallow = Color.Lerp(c.Shallow, tint * 0.4f, 0.22f);
                c.Caustic = Color.Lerp(c.Caustic, tint, 0.25f);
            }
            // Deeper water: darker, bluer, and the light fades.
            float d = Mathf.Clamp01(PoolDepth);
            c.Deep = Color.Lerp(c.Deep, new Color(0.012f, 0.025f, 0.065f), d * 0.8f);
            c.Shallow = Color.Lerp(c.Shallow, new Color(0.08f, 0.15f, 0.32f), d * 0.6f);
            c.Caustic = Color.Lerp(c.Caustic, new Color(0.25f, 0.45f, 0.9f), d * 0.5f);
            return c;
        }

        public void Apply()
        {
            var land = CurrentLand();
            Shader.SetGlobalColor(Sky, land.Sky);
            Shader.SetGlobalColor(Ground, land.Ground);
            Shader.SetGlobalColor(Fog, land.Fog.linear);
            Shader.SetGlobalFloat(Snow, _climate.Frost);
            Shader.SetGlobalFloat(Scorch, _climate.Scorch);
            Shader.SetGlobalFloat(Wind, 1f + _climate.Frost * 1.2f + _climate.Scorch * 0.4f);
            if (_sun != null)
            {
                _sun.color = land.SunTint;
                _sun.intensity = Mathf.Lerp(1.25f, 1.6f, _climate.Scorch) - _climate.Frost * 0.25f;
            }
        }
    }
}
