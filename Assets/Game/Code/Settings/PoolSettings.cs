using Core;
using UnityEngine;

namespace LongMemory
{
    /// <summary>
    /// The pool's balance: its size tiers (with the formations each tier grows) and the numbers behind
    /// hunger, danger and the camera. Biomes then reshape the formations per world.
    /// </summary>
    [CreateAssetMenu(menuName = "From Cells/Pool Settings", fileName = "PoolSettings")]
    public sealed class PoolSettings : SettingsAsset<PoolSettings>
    {
        [Header("Size tiers, smallest first")]
        public PoolTier[] Tiers =
        {
            new PoolTier
            {
                Numeral = "I", Name = "The film", Scale = 1f, Need = 24, Capacity = 4, Arrival = "A thin film of life on warm water.",
                Odds = new PoolOdds { Rock = 0.55f, Algae = 0.8f, Husk = 0.07f, Lumen = 0.12f },
            },
            new PoolTier
            {
                Numeral = "II", Name = "The shallows", Scale = 1.6f, Need = 38, Capacity = 6, Arrival = "The shallows. Larger cells, plant life, the first currents.",
                Odds = new PoolOdds { Rock = 0.7f, Ice = 0.15f, Kelp = 0.45f, Algae = 0.68f, Current = 0.33f, Husk = 0.09f, Lumen = 0.5f },
            },
            new PoolTier
            {
                Numeral = "III", Name = "The kelp", Scale = 2.5f, Need = 52, Capacity = 9, Arrival = "The kelp. Drifting bells sting whatever brushes them.",
                Odds = new PoolOdds { Rock = 0.85f, Ice = 0.15f, Kelp = 1.3f, Algae = 0.56f, Current = 0.41f, Eddy = 0.12f, Husk = 0.11f, Jelly = 0.25f, Lumen = 0.5f, Shoal = 0.35f },
            },
            new PoolTier
            {
                Numeral = "IV", Name = "The deep", Scale = 3.6f, Need = 66, Capacity = 12, Arrival = "The deep. Heat rises from vents, and very large things move past.",
                Odds = new PoolOdds { Rock = 1f, Ice = 0.15f, Kelp = 0.75f, Algae = 0.44f, Vent = 0.35f, Current = 0.49f, Eddy = 0.12f, Husk = 0.13f, Jelly = 0.5f, Lumen = 0.5f, Shoal = 0.65f },
            },
        };

        [Header("Vitals")]
        [Tooltip("Vigor lost per second just by being alive.")]
        public float HungerDrain = 0.55f;
        [Tooltip("Vigor lost per second at full exposure to frost or scorch.")]
        public float ClimateDrain = 1.3f;
        [Tooltip("Vigor each dash costs.")]
        public float DashCost = 3f;
        [Tooltip("Seconds before a new generation hatches after a death.")]
        public float RespawnDelay = 1.7f;
        [Tooltip("Seconds of protection after hatching.")]
        public float HatchGrace = 3f;

        [Header("Wild life")]
        [Tooltip("Multiplies the bite and thorns of wild cells against yours.")]
        public float WildDamage = 0.45f;
        [Tooltip("Loose food the pool keeps around you at the first size.")]
        public int FoodTarget = 120;
        [Tooltip("Wild cells around you at the first size, and how many more each size adds.")]
        public int WildTarget = 13, WildPerTier = 2;
        [Tooltip("Seconds of play between the first peace signal and the hunter scene: time to try signalling more.")]
        public float WitnessDelay = 20f;

        [Header("Signalling peace")]
        public float PulseCooldown = 2.2f;
        public float PulseRange = 7f;

        [Header("Camera")]
        public float CameraBaseSize = 9f;
        public float MinViewZoom = 0.6f, MaxViewZoom = 2.4f;
        [Tooltip("How much each wheel notch zooms.")]
        public float ZoomStep = 1.12f;
        [Tooltip("Game speed while a field note is being read.")]
        public float ReadingTimeScale = 0.1f;
    }
}
