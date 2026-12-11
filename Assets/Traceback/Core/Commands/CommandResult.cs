using System.Collections.Generic;

namespace Traceback.Core
{
    public sealed class CommandResult
    {
        public CommandResult(bool ok, ErrorCode error, RunState state, IReadOnlyList<GameEvent> events)
        {
            Ok = ok;
            Error = error;
            State = state;
            Events = events ?? new List<GameEvent>();
        }

        public bool Ok { get; }

        public ErrorCode Error { get; }

        public RunState State { get; }

        public IReadOnlyList<GameEvent> Events { get; }

        public static CommandResult Success(RunState state, IReadOnlyList<GameEvent> events)
        {
            return new CommandResult(true, ErrorCode.None, state, events);
        }

        public static CommandResult Fail(ErrorCode error, RunState state)
        {
            return new CommandResult(false, error, state, new List<GameEvent>());
        }
    }
}
