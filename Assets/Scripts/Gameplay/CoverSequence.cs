namespace REmind.Gameplay
{
    /// <summary>
    /// Order of a covered scene change: In, load under the cover, Out.
    /// Kept free of Unity so "nothing is revealed or started early" can be tested.
    /// </summary>
    public sealed class CoverSequence
    {
        public enum Phase { Idle, In, Hold, Out }
        public enum Step { None, StartLoad, StartOut, Finished }

        private float minimumHoldSeconds;
        private float held;

        public Phase Current { get; private set; }

        public void Begin(float minimumHoldSeconds)
        {
            this.minimumHoldSeconds = minimumHoldSeconds;
            held = 0f;
            Current = Phase.In;
        }

        /// <param name="animationDone">The In or Out of the current phase has finished.</param>
        /// <param name="destinationReady">The new scene is loaded and ready to be shown.</param>
        public Step Tick(float deltaSeconds, bool animationDone, bool destinationReady)
        {
            switch (Current)
            {
                case Phase.In:
                    if (!animationDone) return Step.None;
                    Current = Phase.Hold;
                    return Step.StartLoad;
                case Phase.Hold:
                    // The minimum is counted from the moment the screen is covered.
                    held += deltaSeconds;
                    if (!destinationReady || held < minimumHoldSeconds) return Step.None;
                    Current = Phase.Out;
                    return Step.StartOut;
                case Phase.Out:
                    if (!animationDone) return Step.None;
                    Current = Phase.Idle;
                    return Step.Finished;
                default:
                    return Step.None;
            }
        }
    }
}
