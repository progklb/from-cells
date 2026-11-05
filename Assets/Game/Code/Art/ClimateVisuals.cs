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
        Light _sun;

        public ClimateVisuals(PlanetClimate climate) => _climate = climate;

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
            return new Palette.LandColors
            {
                Sky = Color.Lerp(a.Sky, b.Sky, k), Ground = Color.Lerp(a.Ground, b.Ground, k),
                Fog = Color.Lerp(a.Fog, b.Fog, k), SunTint = Color.Lerp(a.SunTint, b.SunTint, k),
            };
        }

        public Palette.PoolColors CurrentPool()
        {
            var a = Palette.Pool(_climate.Previous);
            var b = Palette.Pool(_climate.Current);
            float k = _climate.Blend;
            return new Palette.PoolColors
            {
                Deep = Color.Lerp(a.Deep, b.Deep, k), Shallow = Color.Lerp(a.Shallow, b.Shallow, k), Caustic = Color.Lerp(a.Caustic, b.Caustic, k),
            };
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
