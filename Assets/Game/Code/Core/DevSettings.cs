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
        public static bool Skeletons;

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

namespace LongMemory
{
    /// <summary>
    /// Infinite resources for one currency, undone cleanly: when the switch goes on, the current amount is
    /// put aside; while on, the amount is kept topped up; when it goes off, the amount set aside comes back.
    /// Whatever was bought in the meantime is kept.
    /// </summary>
    public sealed class InfiniteStash<T>
    {
        bool _active;
        T _saved;

        /// <summary>Call every frame from a stage's DevSustain.</summary>
        public void Sustain(System.Func<T> read, System.Action<T> write, System.Func<T, T> topUp)
        {
            if (DevSettings.Infinite)
            {
                if (!_active)
                {
                    _saved = read();
                    _active = true;
                }
                write(topUp(read()));
            }
            else if (_active)
            {
                write(_saved);
                _active = false;
            }
        }
    }
}
