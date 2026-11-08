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

        [Tooltip("Seconds the standing meter stays up after a species' attitude shifts.")]
        public float MeterLinger = 4f;

        [Header("Field notes")]
        [Tooltip("Real seconds of quiet between one note leaving and the next arriving.")]
        public float NoteGap = 4f;
        [Tooltip("The same, when the next note is urgent (a threat, a death).")]
        public float UrgentGap = 1.5f;

        [Header("Transitions")]
        [Tooltip("Seconds the curtain takes to fade between chapters.")]
        public float FadeTime = 0.5f;
        [Tooltip("Seconds a chapter's title card stays up.")]
        public float CardTime = 3.6f;

        [Header("Pause")]
        [Tooltip("Real seconds for time to ease to a stop.")]
        public float PauseEaseOut = 0.35f;
        [Tooltip("Real seconds for time to ease back in on resume.")]
        public float PauseEaseIn = 0.25f;
    }
}
