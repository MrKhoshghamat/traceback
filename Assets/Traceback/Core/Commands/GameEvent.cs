namespace Traceback.Core
{
    public sealed class GameEvent
    {
        public GameEvent(EventKind kind, string subject, int amount, int value)
        {
            Kind = kind;
            Subject = subject;
            Amount = amount;
            Value = value;
        }

        public EventKind Kind { get; }

        public string Subject { get; }

        public int Amount { get; }

        public int Value { get; }

        public override string ToString()
        {
            return Kind + "|" + Subject + "|" + Amount + "|" + Value;
        }
    }
}
