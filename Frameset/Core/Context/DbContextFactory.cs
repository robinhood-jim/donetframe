using Frameset.Core.Common;
using Frameset.Core.Exceptions;
using System.Collections.Generic;
using System.Diagnostics;

namespace Frameset.Core.Context
{
    public static class DbContextFactory
    {
        public static readonly string CONTEXTDEFAULTNAME = Constants.DEFAULTDSNAME;
        public static readonly Dictionary<string, IDbContext> contextMap = [];
        private static bool disposed = false;

        public static void Register(IDbContext context)
        {
            Trace.Assert(!string.IsNullOrWhiteSpace(context.GetContextName()), "Context Name must Exists!");
            contextMap.TryAdd(context.GetContextName(), context);
        }
        public static IDbContext GetContext(string contextName = "core")
        {
            if (contextMap.TryGetValue(contextName, out IDbContext? context))
            {
                return context;
            }
            throw new OperationFailedException($"context {contextName} not found!");
        }

        public static void Dispose()
        {
            if (!disposed)
            {
                foreach (var entry in contextMap)
                {
                    entry.Value.Dispose();
                }
                disposed = true;
            }
        }
    }
}
