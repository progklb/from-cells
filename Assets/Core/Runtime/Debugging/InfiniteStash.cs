namespace Core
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

        /// <summary>Call every frame with the current state of the switch.</summary>
        public void Sustain(bool on, System.Func<T> read, System.Action<T> write, System.Func<T, T> topUp)
        {
            if (on)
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
