using System;

namespace Frameset.Core.Exceptions
{
    public class DaoException : Exception
    {
        public DaoException(string message) : base(message)
        {

        }
        public DaoException(string message, Exception innerClass) : base(message, innerClass)
        {

        }
    }
}
