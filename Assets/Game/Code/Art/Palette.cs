using UnityEngine;
using Core;

namespace LongMemory
{
    /// <summary>The game's colour story: a dark void, matte natural tones, and sparing light.</summary>
    public static class Palette
    {
        // Interface: owned by the Core UI theme, so the toolkit and the game share one set of values.
        public static Color Void => UiTheme.Instance.Backdrop;
        public static Color PanelFill => UiTheme.Instance.Panel;
        public static Color Hairline => UiTheme.Instance.Hairline;
        public static Color Text => UiTheme.Instance.Text;
        public static Color Dim => UiTheme.Instance.Dim;
        public static Color Accent => UiTheme.Instance.Accent;

        // Light.
        public static readonly Color Mint = new Color(0.25f, 0.88f, 0.62f);
        public static readonly Color Amber = new Color(0.95f, 0.62f, 0.3f);
        public static readonly Color Rose = new Color(1f, 0.36f, 0.45f);
        public static readonly Color Violet = new Color(0.62f, 0.45f, 0.95f);

        // Matter.
        public static readonly Color Sage = new Color(0.56f, 0.69f, 0.38f);
        public static readonly Color Forest = new Color(0.31f, 0.52f, 0.35f);
        public static readonly Color Sand = new Color(0.85f, 0.76f, 0.6f);
        public static readonly Color Stone = new Color(0.66f, 0.6f, 0.62f);
        public static readonly Color PaleStone = new Color(0.85f, 0.8f, 0.77f);
        public static readonly Color Terracotta = new Color(0.72f, 0.48f, 0.38f);
        public static readonly Color Lake = new Color(0.3f, 0.55f, 0.72f);
        public static readonly Color PlantFood = new Color(0.56f, 0.76f, 0.38f);
        public static readonly Color MeatFood = new Color(0.82f, 0.38f, 0.36f);
        public static readonly Color MineralFood = new Color(0.72f, 0.84f, 0.92f);
        public static readonly Color LumenFood = new Color(0.72f, 0.56f, 1f);

        public static Color ForNutrient(Nutrient n)
        {
            switch (n)
            {
                case Nutrient.Sugar: return PlantFood;
                case Nutrient.Protein: return MeatFood;
                case Nutrient.Mineral: return MineralFood;
                default: return LumenFood;
            }
        }

        /// <summary>Colours the player can give their lineage.</summary>
        public static readonly Color[] Paints =
        {
            new Color(0.36f, 0.68f, 0.62f), new Color(0.72f, 0.48f, 0.38f), new Color(0.82f, 0.66f, 0.42f),
            new Color(0.48f, 0.56f, 0.72f), new Color(0.56f, 0.69f, 0.38f), new Color(0.64f, 0.5f, 0.62f),
            new Color(0.8f, 0.36f, 0.4f), new Color(0.85f, 0.8f, 0.77f),
        };

        public struct PoolColors { public Color Deep, Shallow, Caustic; }
        public struct LandColors { public Color Sky, Ground, Fog, SunTint; }

        public static PoolColors Pool(Mood mood)
        {
            switch (mood)
            {
                case Mood.Frost: return new PoolColors { Deep = new Color(0.05f, 0.075f, 0.13f), Shallow = new Color(0.3f, 0.42f, 0.56f), Caustic = new Color(0.7f, 0.85f, 1f) };
                case Mood.Scorch: return new PoolColors { Deep = new Color(0.085f, 0.05f, 0.055f), Shallow = new Color(0.46f, 0.26f, 0.16f), Caustic = new Color(1f, 0.6f, 0.25f) };
                case Mood.Bloom: return new PoolColors { Deep = new Color(0.035f, 0.075f, 0.075f), Shallow = new Color(0.18f, 0.4f, 0.28f), Caustic = new Color(0.5f, 0.95f, 0.55f) };
                default: return new PoolColors { Deep = new Color(0.035f, 0.05f, 0.09f), Shallow = new Color(0.17f, 0.28f, 0.4f), Caustic = new Color(0.35f, 0.85f, 0.88f) };
            }
        }

        public static LandColors Land(Mood mood)
        {
            switch (mood)
            {
                case Mood.Frost: return new LandColors { Sky = new Color(0.46f, 0.52f, 0.62f), Ground = new Color(0.2f, 0.23f, 0.3f), Fog = new Color(0.05f, 0.07f, 0.12f), SunTint = new Color(0.82f, 0.88f, 1f) };
                case Mood.Scorch: return new LandColors { Sky = new Color(0.56f, 0.42f, 0.34f), Ground = new Color(0.26f, 0.17f, 0.15f), Fog = new Color(0.09f, 0.055f, 0.06f), SunTint = new Color(1f, 0.82f, 0.62f) };
                case Mood.Bloom: return new LandColors { Sky = new Color(0.5f, 0.6f, 0.52f), Ground = new Color(0.22f, 0.27f, 0.22f), Fog = new Color(0.035f, 0.07f, 0.075f), SunTint = new Color(1f, 0.97f, 0.84f) };
                default: return new LandColors { Sky = new Color(0.46f, 0.52f, 0.58f), Ground = new Color(0.22f, 0.22f, 0.26f), Fog = new Color(0.035f, 0.05f, 0.09f), SunTint = new Color(1f, 0.95f, 0.86f) };
            }
        }

        public static Color ForMood(Mood mood)
        {
            switch (mood)
            {
                case Mood.Frost: return new Color(0.62f, 0.8f, 1f);
                case Mood.Scorch: return Amber;
                case Mood.Bloom: return Mint;
                default: return Text;
            }
        }

        public static Color ForAttitude(Attitude a)
        {
            switch (a)
            {
                case Attitude.Vendetta: return Rose;
                case Attitude.Grudge: return Amber;
                case Attitude.Friendly: return Mint;
                case Attitude.Allied: return Accent;
                default: return Dim;
            }
        }

        public static Color Darken(Color c, float k) => new Color(c.r * k, c.g * k, c.b * k, c.a);
    }
}
