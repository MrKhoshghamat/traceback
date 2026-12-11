using System;

namespace Traceback.Core
{
    public sealed class ContentException : Exception
    {
        public ContentException(string message) : base(message)
        {
        }
    }
}
