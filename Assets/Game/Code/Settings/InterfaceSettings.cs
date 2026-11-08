using Core;
using UnityEngine;

namespace LongMemory
{
    /// <summary>Timings and sizes of the game's own interface: the HUD, field notes and the pause menu.</summary>
    [CreateAssetMenu(menuName = "From Cells/Interface Settings", fileName = "InterfaceSettings")]
    public sealed class InterfaceSettings : SettingsAsset<InterfaceSettings>
    {
        [Header("HUD")]
        [Tooltip("Lines kept in the event log.")]
        public int LogLines = 6;
        [Tooltip("Seconds a big banner (a new size, a discovery) stays up.")]
        public float BannerTime = 3.2f;

        [Header("Pause")]
        [Tooltip("Real seconds for time to ease to a stop.")]
        public float PauseEaseOut = 0.35f;
        [Tooltip("Real seconds for time to ease back in on resume.")]
        public float PauseEaseIn = 0.25f;
    }
}
