namespace Traceback.Presentation
{
    public sealed class ContinueStatus
    {
        public ContinueStatus(bool available, string reasonKey)
        {
            Available = available;
            ReasonKey = available ? null : reasonKey;
        }

        public bool Available { get; }

        // Null when Available.
        public string ReasonKey { get; }
    }
}
