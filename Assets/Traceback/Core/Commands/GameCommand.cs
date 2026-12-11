namespace Traceback.Core
{
    public abstract class GameCommand
    {
        protected GameCommand(int expectedRevision)
        {
            ExpectedRevision = expectedRevision;
        }

        public int ExpectedRevision { get; }
    }

    public sealed class SelectNode : GameCommand
    {
        public SelectNode(int expectedRevision, string nodeId)
            : base(expectedRevision)
        {
            NodeId = nodeId;
        }

        public string NodeId { get; }
    }

    public sealed class PlayCard : GameCommand
    {
        public PlayCard(int expectedRevision, int instanceId)
            : base(expectedRevision)
        {
            InstanceId = instanceId;
        }

        public int InstanceId { get; }
    }

    public sealed class EndTurn : GameCommand
    {
        public EndTurn(int expectedRevision)
            : base(expectedRevision)
        {
        }
    }

    public sealed class ChooseReward : GameCommand
    {
        public ChooseReward(int expectedRevision, int index)
            : base(expectedRevision)
        {
            Index = index;
        }

        public int Index { get; }
    }

    public sealed class SkipReward : GameCommand
    {
        public SkipReward(int expectedRevision)
            : base(expectedRevision)
        {
        }
    }

    public sealed class MarkTutorialSeen : GameCommand
    {
        public MarkTutorialSeen(int expectedRevision)
            : base(expectedRevision)
        {
        }
    }
}
