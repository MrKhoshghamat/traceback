namespace Traceback.Core
{
    public sealed class LoadResult
    {
        public LoadResult(LoadError error, RunState state, bool fromBackup)
        {
            Error = error;
            State = error == LoadError.None ? state : null;
            FromBackup = fromBackup;
        }

        public LoadError Error { get; }

        // Null unless Error is None.
        public RunState State { get; }

        public bool FromBackup { get; }
    }
}
