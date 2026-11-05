using UnityEngine;

namespace Gloop
{
    /// <summary>The whole game's colour story lives here, keyed by the planet's mood.</summary>
    public static class Palette
    {
        public static readonly Color Ink = new Color(0.09f, 0.06f, 0.14f);
        public static readonly Color Cream = new Color(1f, 0.96f, 0.86f);
        public static readonly Color Gloop = new Color(0.55f, 1f, 0.45f);
        public static readonly Color Danger = new Color(1f, 0.32f, 0.36f);
        public static readonly Color Friend = new Color(1f, 0.55f, 0.75f);
        public static readonly Color Sun = new Color(1f, 0.82f, 0.32f);
        public static readonly Color PlantFood = new Color(0.45f, 0.92f, 0.38f);
        public static readonly Color MeatFood = new Color(1f, 0.42f, 0.42f);

        /// <summary>Colours the player can paint their lineage with.</summary>
        public static readonly Color[] Paints =
        {
            new Color(0.40f, 0.86f, 0.70f), new Color(0.98f, 0.45f, 0.55f), new Color(1f, 0.70f, 0.28f),
            new Color(0.58f, 0.50f, 0.98f), new Color(0.35f, 0.70f, 1f), new Color(0.72f, 0.90f, 0.32f),
            new Color(0.95f, 0.50f, 0.90f), new Color(0.95f, 0.92f, 0.82f),
        };

        public struct PoolColors { public Color Deep, Shallow, Caustic; }
        public struct LandColors { public Color Sky, Ground, Fog, SunTint; }

        public static PoolColors Pool(Mood mood)
        {
            switch (mood)
            {
                case Mood.Frost: return new PoolColors { Deep = new Color(0.12f, 0.2f, 0.38f), Shallow = new Color(0.32f, 0.5f, 0.68f), Caustic = new Color(0.85f, 0.95f, 1f) };
                case Mood.Scorch: return new PoolColors { Deep = new Color(0.25f, 0.08f, 0.1f), Shallow = new Color(0.55f, 0.24f, 0.12f), Caustic = new Color(1f, 0.7f, 0.25f) };
                case Mood.Bloom: return new PoolColors { Deep = new Color(0.05f, 0.24f, 0.18f), Shallow = new Color(0.15f, 0.5f, 0.3f), Caustic = new Color(0.75f, 1f, 0.5f) };
                default: return new PoolColors { Deep = new Color(0.04f, 0.15f, 0.25f), Shallow = new Color(0.07f, 0.34f, 0.4f), Caustic = new Color(0.42f, 0.95f, 0.88f) };
            }
        }

        public static LandColors Land(Mood mood)
        {
            switch (mood)
            {
                case Mood.Frost: return new LandColors { Sky = new Color(0.62f, 0.76f, 0.95f), Ground = new Color(0.35f, 0.38f, 0.5f), Fog = new Color(0.82f, 0.88f, 0.96f), SunTint = new Color(0.85f, 0.92f, 1f) };
                case Mood.Scorch: return new LandColors { Sky = new Color(1f, 0.68f, 0.38f), Ground = new Color(0.45f, 0.25f, 0.2f), Fog = new Color(1f, 0.74f, 0.5f), SunTint = new Color(1f, 0.82f, 0.6f) };
                case Mood.Bloom: return new LandColors { Sky = new Color(0.55f, 0.92f, 0.9f), Ground = new Color(0.35f, 0.42f, 0.3f), Fog = new Color(0.8f, 0.97f, 0.82f), SunTint = new Color(1f, 0.98f, 0.82f) };
                default: return new LandColors { Sky = new Color(0.5f, 0.78f, 0.98f), Ground = new Color(0.33f, 0.33f, 0.38f), Fog = new Color(0.78f, 0.9f, 0.96f), SunTint = new Color(1f, 0.95f, 0.85f) };
            }
        }

        public static Color ForAttitude(Attitude a)
        {
            switch (a)
            {
                case Attitude.Vendetta: return new Color(0.9f, 0.1f, 0.2f);
                case Attitude.Grudge: return new Color(1f, 0.5f, 0.3f);
                case Attitude.Friendly: return new Color(0.7f, 0.95f, 0.6f);
                case Attitude.Allied: return Friend;
                default: return new Color(0.75f, 0.75f, 0.8f);
            }
        }

        public static Color Darken(Color c, float k) => new Color(c.r * k, c.g * k, c.b * k, c.a);
    }
}
