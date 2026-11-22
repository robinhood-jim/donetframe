using System;

namespace Frameset.Core.Utils
{
    public static class DateTimeUtils
    {
        public static long GetCurrentTimestamp()
        {
            return DateTimeOffset.Now.ToUnixTimeMilliseconds();
        }
    }
}
