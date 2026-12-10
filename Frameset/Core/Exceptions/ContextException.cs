using System;

namespace Frameset.Core.Exceptions
{
    public class ContextException : Exception
    {
        public ContextException(string message) : base(message)
        {

        }
        public ContextException(string message, Exception innerClass) : base(message, innerClass)
        {

        }
    }
}
