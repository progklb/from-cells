using Core;

namespace LongMemory
{
    /// <summary>
    /// Debug switches that outlive a stage. Stages read them through <see cref="IDevControls.DevSustain"/>;
    /// the camera rig applies <see cref="Speed"/> to the timescale.
    /// </summary>
    public static class DevSettings
    {
        /// <summary>The player takes no damage and never tires.</summary>
        public static bool God;
        /// <summary>The stage's currency is kept topped up.</summary>
        public static bool Infinite;
        /// <summary>Multiplies the game's timescale, on top of hit-stop and slow motion.</summary>
        public static float Speed = 1f;
        /// <summary>Draw every body's skeleton over the game (see <see cref="SkeletonOverlay"/>).</summary>
        public static bool Skeletons { get => Core.SkeletonOverlay.Enabled; set => Core.SkeletonOverlay.Enabled = value; }

        /// <summary>What "infinite" tops a currency up to.</summary>
        public const int Plenty = 999;
    }

    /// <summary>A stage that offers its own controls in the debug panel.</summary>
    public interface IDevControls
    {
        /// <summary>Adds this stage's section to the panel.</summary>
        void BuildDevMenu(DevMenu menu);

        /// <summary>Called every frame, panel open or not: apply god mode and infinite resources.</summary>
        void DevSustain();
    }
}

