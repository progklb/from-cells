using UnityEngine;

namespace LongMemory
{
    /// <summary>
    /// How long a hunter keeps after you. Each hunter is born with its own patience: a few lunges, and a chase
    /// of some seconds. When either runs out, or you stay in water too shallow for it to follow, it gives up
    /// and leaves you alone for a while. So a chase can always be outlasted.
    /// </summary>
    public sealed class HuntPatience
    {
        static JourneySettings Tuning => JourneySettings.Instance;

        readonly int _lunges;
        readonly float _chase;
        int _made;
        float _chased, _stranded, _resting;

        public HuntPatience(System.Random rng)
        {
            var t = Tuning;
            _lunges = rng.Next(Mathf.Max(1, t.Patience.x), Mathf.Max(t.Patience.x, t.Patience.y) + 1);
            _chase = Mathf.Lerp(t.ChaseTime.x, t.ChaseTime.y, (float)rng.NextDouble());
        }

        /// <summary>Lunges it will make before giving up.</summary>
        public int Lunges => _lunges;

        /// <summary>It has given up, and won't chase you until it has rested.</summary>
        public bool Resting => _resting > 0f;

        /// <summary>Called each frame. Chasing: it is after you now. Stranded: you are in water too shallow for it.</summary>
        /// <returns>True on the frame it gives up.</returns>
        public bool Tick(float dt, bool chasing, bool stranded)
        {
            if (_resting > 0f)
            {
                _resting -= dt;
                if (_resting <= 0f) _made = 0;
                return false;
            }
            if (!chasing)
            {
                // Patience comes back slowly while it isn't chasing.
                _chased = Mathf.Max(0f, _chased - dt * 0.5f);
                _stranded = 0f;
                return false;
            }
            _chased += dt;
            _stranded = stranded ? _stranded + dt : 0f;
            return (_chased >= _chase || _stranded >= Tuning.ShallowsPatience) && GiveUp();
        }

        /// <summary>It lunged at you, whether or not the bite landed.</summary>
        /// <returns>True if that was its last.</returns>
        public bool Lunged() => ++_made >= _lunges && GiveUp();

        bool GiveUp()
        {
            _resting = Tuning.GiveUpTime;
            _chased = 0f;
            _stranded = 0f;
            return true;
        }
    }
}
