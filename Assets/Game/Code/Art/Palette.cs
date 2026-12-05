using Core;
using UnityEngine;

namespace LongMemory
{
    /// <summary>
    /// The game's colour story: a dark void, matte natural tones, and sparing light. The values live in
    /// two assets, the Core <see cref="UiTheme"/> for the interface and the <see cref="GamePalette"/> for
    /// everything else, and are read on every use so Inspector edits show at once.
    /// </summary>
    public static class Palette
    {
        static UiTheme Theme => UiTheme.Instance;
        static GamePalette Game => GamePalette.Instance;

        // Interface.
        public static Color Void => Theme.Backdrop;
        public static Color PanelFill => Theme.Panel;
        public static Color Hairline => Theme.Hairline;
        public static Color Text => Theme.Text;
        public static Color Dim => Theme.Dim;
        public static Color Accent => Theme.Accent;

        // Light.
        public static Color Mint => Game.Mint;
        public static Color Amber => Game.Amber;
        public static Color Rose => Game.Rose;
        public static Color Violet => Game.Violet;

        // Matter.
        public static Color Sage => Game.Sage;
        public static Color Forest => Game.Forest;
        public static Color Sand => Game.Sand;
        public static Color Stone => Game.Stone;
        public static Color PaleStone => Game.PaleStone;
        public static Color Terracotta => Game.Terracotta;
        public static Color Lake => Game.Lake;

        // The tide.
        public static Color TideFloor => Game.TideFloor;
        public static Color TideAlgae => Game.TideAlgae;
        public static Color TideAbyss => Game.TideAbyss;
        public static Color TideSunlight => Game.TideSunlight;
        public static Color WetSand => Game.WetSand;
        public static Color PlantFood => Game.PlantFood;
        public static Color MeatFood => Game.MeatFood;
        public static Color MineralFood => Game.MineralFood;
        public static Color LumenFood => Game.LumenFood;

        /// <summary>Colours the player can give their lineage.</summary>
        public static Color[] Paints => Game.Paints;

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

        [System.Serializable] public struct PoolColors { public Color Deep, Shallow, Caustic; }
        [System.Serializable] public struct LandColors { public Color Sky, Ground, Fog, SunTint; }

        public static PoolColors Pool(Mood mood)
        {
            switch (mood)
            {
                case Mood.Frost: return Game.FrostPool;
                case Mood.Scorch: return Game.ScorchPool;
                case Mood.Bloom: return Game.BloomPool;
                default: return Game.MildPool;
            }
        }

        public static LandColors Land(Mood mood)
        {
            switch (mood)
            {
                case Mood.Frost: return Game.FrostLand;
                case Mood.Scorch: return Game.ScorchLand;
                case Mood.Bloom: return Game.BloomLand;
                default: return Game.MildLand;
            }
        }

        public static Color ForMood(Mood mood)
        {
            switch (mood)
            {
                case Mood.Frost: return Game.Frost;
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
