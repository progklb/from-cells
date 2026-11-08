using System;
using UnityEngine;

namespace LongMemory
{
    /// <summary>A self-contained chapter of the game. Owns everything beneath its own transform.</summary>
    public abstract class Stage : MonoBehaviour
    {
        protected GameContext Ctx { get; private set; }
        protected GameSession Session => Ctx.Session;

        public event Action Finished;

        public void Begin(GameContext ctx)
        {
            Ctx = ctx;
            OnBegin();
        }

        protected abstract void OnBegin();

        protected void Finish() => Finished?.Invoke();

        /// <summary>Whether the pause menu may open now. Only the playable chapters allow it, and not mid-cutscene.</summary>
        public virtual bool AllowPause => false;

        /// <summary>Lets dev tools skip ahead. Stages may override to leave state sensible.</summary>
        public virtual void DevComplete() => Finish();
    }
}
