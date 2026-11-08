using Core;
using UnityEngine;

namespace LongMemory
{
    /// <summary>How species remember you: where attitudes change, and what a kill costs.</summary>
    [CreateAssetMenu(menuName = "From Cells/Species Settings", fileName = "SpeciesSettings")]
    public sealed class SpeciesSettings : SettingsAsset<SpeciesSettings>
    {
        [Header("Attitudes (kinship runs from -1 to 1)")]
        [Tooltip("Kinship at which a species turns friendly.")]
        public float FriendlyAt = 0.25f;
        [Tooltip("Kinship at which a species becomes an ally.")]
        public float AlliedAt = 0.7f;

        [Header("What a kill does")]
        [Tooltip("Kinship lost by the species you kill from.")]
        public float KillKinship = -0.12f;
        [Tooltip("Share of the species' population each kill removes. At zero, it is extinct.")]
        public float KillPopulation = 0.035f;
        [Tooltip("Kinship every other species loses when they hear of it.")]
        public float KinshipSpreadToOthers = -0.01f;
    }
}
