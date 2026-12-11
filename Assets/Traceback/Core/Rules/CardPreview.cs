namespace Traceback.Core
{
    public sealed class CardPreview
    {
        internal CardPreview(bool playable, ErrorCode error, int cost, int traceBefore, int traceAfter, bool wouldLockdown)
        {
            Playable = playable;
            Error = error;
            Cost = cost;
            TraceBefore = traceBefore;
            TraceAfter = traceAfter;
            WouldLockdown = wouldLockdown;
        }

        public bool Playable { get; }

        public ErrorCode Error { get; }

        public int Cost { get; }

        public int TraceBefore { get; }

        public int TraceAfter { get; }

        public bool WouldLockdown { get; }
    }
}
