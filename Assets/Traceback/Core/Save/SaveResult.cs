namespace Traceback.Core
{
    public sealed class SaveResult
    {
        private SaveResult(bool ok, string error)
        {
            Ok = ok;
            Error = error;
        }

        public bool Ok { get; }

        // Null when Ok.
        public string Error { get; }

        public static SaveResult Success()
        {
            return new SaveResult(true, null);
        }

        public static SaveResult Failure(string error)
        {
            return new SaveResult(false, error ?? "Unknown save error");
        }
    }
}
