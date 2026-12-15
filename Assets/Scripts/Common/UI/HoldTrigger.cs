using System;

namespace REmind.Common.UI
{
    /// <summary>Fires once after a key stays down long enough; a new press is needed to fire again.</summary>
    public sealed class HoldTrigger
    {
        private readonly float seconds;
        private float held;
        // Set after firing or cancelling, so a key that stays down does nothing more.
        private bool waitingForRelease;

        public HoldTrigger(float seconds)
        {
            if (seconds <= 0f) throw new ArgumentOutOfRangeException(nameof(seconds));
            this.seconds = seconds;
        }

        /// <summary>0 when idle, rising to 1 while the key is held.</summary>
        public float Progress => waitingForRelease ? 0f : Math.Min(1f, held / seconds);

        /// <summary>Call every frame. True on the one frame the hold completes.</summary>
        public bool Tick(bool down, float deltaSeconds)
        {
            if (!down)
            {
                held = 0f;
                waitingForRelease = false;
                return false;
            }
            if (waitingForRelease) return false;
            held += deltaSeconds;
            if (held < seconds) return false;
            held = 0f;
            waitingForRelease = true;
            return true;
        }

        /// <summary>Drops the current hold (pause, focus loss, screen change).</summary>
        public void Cancel()
        {
            held = 0f;
            waitingForRelease = true;
        }
    }
}
