using Frameset.Core.Common;
using System;
using System.Collections.Generic;


namespace Frameset.Core.Dao
{
    public class DbConnectInfo
    {
        public Constants.DbType Kind { get; set; }

        public required string Host { get; init; }

        public int Port { get; init; }

        public string? Database { get; init; }
        public string UserName { get; init; } = string.Empty;
        public string Password { get; init; } = string.Empty;
        public int PoolMinSize
        {
            get; set;
        }
        public int PoolMaxSize
        {
            get; set;
        }

        public Dictionary<string, object> Options { get; init; } = new(StringComparer.OrdinalIgnoreCase);

    }
}
