using Core;
using UnityEngine;

namespace LongMemory
{
    /// <summary>
    /// Every colour the game paints with, apart from the interface's own (those live in the Core
    /// <see cref="UiTheme"/>). Code reads these through <see cref="Palette"/>.
    /// </summary>
    [CreateAssetMenu(menuName = "From Cells/Game Palette", fileName = "GamePalette")]
    public sealed class GamePalette : SettingsAsset<GamePalette>
    {
        [Header("Light")]
        public Color Mint = new Color(0.25f, 0.88f, 0.62f);
        public Color Amber = new Color(0.95f, 0.62f, 0.3f);
        public Color Rose = new Color(1f, 0.36f, 0.45f);
        public Color Violet = new Color(0.62f, 0.45f, 0.95f);
        [Tooltip("The label colour of the Frost mood.")]
        public Color Frost = new Color(0.62f, 0.8f, 1f);

        [Header("Matter")]
        public Color Sage = new Color(0.56f, 0.69f, 0.38f);
        public Color Forest = new Color(0.31f, 0.52f, 0.35f);
        public Color Sand = new Color(0.85f, 0.76f, 0.6f);
        public Color Stone = new Color(0.66f, 0.6f, 0.62f);
        public Color PaleStone = new Color(0.85f, 0.8f, 0.77f);
        public Color Terracotta = new Color(0.72f, 0.48f, 0.38f);
        public Color Lake = new Color(0.3f, 0.55f, 0.72f);

        [Header("The tide")]
        [Tooltip("Sand on the floor of the tidal pool, before the water darkens it.")]
        public Color TideFloor = new Color(0.42f, 0.4f, 0.33f);
        [Tooltip("Algae patches on the pool floor.")]
        public Color TideAlgae = new Color(0.28f, 0.4f, 0.3f);
        [Tooltip("The floor of the open sea beyond the pool.")]
        public Color TideAbyss = new Color(0.05f, 0.07f, 0.1f);
        [Tooltip("The colour of the sunbeams reaching the pool floor. JourneySettings sets how bright they are.")]
        public Color TideSunlight = new Color(0.98f, 0.86f, 0.62f);
        [Tooltip("Sand at the waterline, still wet.")]
        public Color WetSand = new Color(0.55f, 0.5f, 0.4f);

        [Header("Food, by nutrient")]
        public Color PlantFood = new Color(0.56f, 0.76f, 0.38f);
        public Color MeatFood = new Color(0.82f, 0.38f, 0.36f);
        public Color MineralFood = new Color(0.72f, 0.84f, 0.92f);
        public Color LumenFood = new Color(0.72f, 0.56f, 1f);

        [Header("Pigments the player can give their lineage")]
        public Color[] Paints =
        {
            new Color(0.36f, 0.68f, 0.62f), new Color(0.72f, 0.48f, 0.38f), new Color(0.82f, 0.66f, 0.42f),
            new Color(0.48f, 0.56f, 0.72f), new Color(0.56f, 0.69f, 0.38f), new Color(0.64f, 0.5f, 0.62f),
            new Color(0.8f, 0.36f, 0.4f), new Color(0.85f, 0.8f, 0.77f),
        };

        [Header("Pool water, by mood")]
        public Palette.PoolColors MildPool = new Palette.PoolColors { Deep = new Color(0.035f, 0.05f, 0.09f), Shallow = new Color(0.17f, 0.28f, 0.4f), Caustic = new Color(0.35f, 0.85f, 0.88f) };
        public Palette.PoolColors BloomPool = new Palette.PoolColors { Deep = new Color(0.035f, 0.075f, 0.075f), Shallow = new Color(0.18f, 0.4f, 0.28f), Caustic = new Color(0.5f, 0.95f, 0.55f) };
        public Palette.PoolColors FrostPool = new Palette.PoolColors { Deep = new Color(0.05f, 0.075f, 0.13f), Shallow = new Color(0.3f, 0.42f, 0.56f), Caustic = new Color(0.7f, 0.85f, 1f) };
        public Palette.PoolColors ScorchPool = new Palette.PoolColors { Deep = new Color(0.085f, 0.05f, 0.055f), Shallow = new Color(0.46f, 0.26f, 0.16f), Caustic = new Color(1f, 0.6f, 0.25f) };

        [Header("Land, by mood")]
        public Palette.LandColors MildLand = new Palette.LandColors { Sky = new Color(0.46f, 0.52f, 0.58f), Ground = new Color(0.22f, 0.22f, 0.26f), Fog = new Color(0.035f, 0.05f, 0.09f), SunTint = new Color(1f, 0.95f, 0.86f) };
        public Palette.LandColors BloomLand = new Palette.LandColors { Sky = new Color(0.5f, 0.6f, 0.52f), Ground = new Color(0.22f, 0.27f, 0.22f), Fog = new Color(0.035f, 0.07f, 0.075f), SunTint = new Color(1f, 0.97f, 0.84f) };
        public Palette.LandColors FrostLand = new Palette.LandColors { Sky = new Color(0.46f, 0.52f, 0.62f), Ground = new Color(0.2f, 0.23f, 0.3f), Fog = new Color(0.05f, 0.07f, 0.12f), SunTint = new Color(0.82f, 0.88f, 1f) };
        public Palette.LandColors ScorchLand = new Palette.LandColors { Sky = new Color(0.56f, 0.42f, 0.34f), Ground = new Color(0.26f, 0.17f, 0.15f), Fog = new Color(0.09f, 0.055f, 0.06f), SunTint = new Color(1f, 0.82f, 0.62f) };
    }
}
