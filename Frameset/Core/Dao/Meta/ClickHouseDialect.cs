using ClickHouse.Client.ADO;
using ClickHouse.Client.ADO.Adapters;
using ClickHouse.Client.ADO.Parameters;
using ClickHouse.Client.Copy;
using Frameset.Core.Common;
using Frameset.Core.Dao.Utils;
using Frameset.Core.Query;
using Microsoft.IdentityModel.Tokens;
using Serilog;
using Serilog.Events;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Common;
using System.Text;
using System.Threading;

namespace Frameset.Core.Dao.Meta
{
    public class ClickHouseDialect : AbstractSqlDialect
    {
        public ClickHouseDialect()
        {
        }

        public override DbParameter WrapParameterDefine(string column, DbType type)
        {
            ClickHouseDbParameter parameter = new ClickHouseDbParameter();
            parameter.ParameterName = column;
            parameter.DbType = type;
            return parameter;
        }

        public override string GetConnectionString(DbConnectInfo info)
        {
            ClickHouseConnectionStringBuilder builder = new();
            builder.Add("Server", info.Host);
            builder.Add("Port", info.Port);
            builder.Add("Username", info.UserName);
            if (!string.IsNullOrWhiteSpace(info.Password))
                builder.Add("Password", info.Password);
            if (info.Database != null && !string.IsNullOrWhiteSpace(info.Database))
                builder.Add("Database", info.Database);
            AppendPoolingCfg(info, builder);
            AppendOptions(info, builder);
            return builder.ConnectionString;
        }
        public override string GeneratePageSql(string baseSql, PageQuery query)
        {
            if (query.PageSize != 0)
            {
                Tuple<int, int> startEnd = GetStartEndRecord(query);
                StringBuilder builder = new StringBuilder(baseSql.Trim());
                long records = startEnd.Item2 - startEnd.Item1;
                builder.Append(" limit " + startEnd.Item1 + "," + startEnd.Item2);
                if (Log.IsEnabled(LogEventLevel.Debug))
                {
                    Log.Debug("page sql=" + builder);
                }

                return builder.ToString();
            }
            else
            {
                return GetNoPageSql(baseSql, query);
            }
        }
        public override long BatchInsert<V>(IAdoDao dao, DbConnection connection, IEnumerable<V> models, CancellationToken token, int batchSize = 10000)
        {
            List<FieldContent> fields = EntityReflectUtils.GetFieldsContent(typeof(V));
            EntityContent entityContent = EntityReflectUtils.GetEntityInfo(typeof(V));
            long flushRow = 0;
            using (var bulkCopy = new ClickHouseBulkCopy((ClickHouseConnection)connection))
            {
                bulkCopy.BatchSize = batchSize;
                var dataReader = new EnumerableDataReader<V>(dao, connection, entityContent, fields, models);
                bulkCopy.WriteToServerAsync(dataReader, token).RunSynchronously();
                flushRow = bulkCopy.RowsWritten;
            }
            return flushRow;
        }

        public override DbCommand GetDbCommand(DbConnection connection, string sql)
        {
            ClickHouseCommand command = new ClickHouseCommand((ClickHouseConnection)connection);
            if (!sql.IsNullOrEmpty())
            {
                command.CommandText = sql;
            }
            return command;
        }
        public override DbCommand GetDbCommand(DbConnection connection, string sql, DbTransaction transaction)
        {
            ClickHouseCommand command = new ClickHouseCommand((ClickHouseConnection)connection);
            command.Transaction = transaction;
            if (!sql.IsNullOrEmpty())
            {
                command.CommandText = sql;
            }
            return command;
        }
        public override DbCommand GetDbCommand(DbConnection connection)
        {
            return new ClickHouseCommand((ClickHouseConnection)connection);
        }

        public override DbConnection GetDbConnection(string connectStr)
        {
            return new ClickHouseConnection(connectStr);
        }

        public override DbParameter WrapParameter(int pos, object value)
        {
            ClickHouseDbParameter parameter = new ClickHouseDbParameter();
            parameter.ParameterName = "@" + Convert.ToString(pos);
            parameter.Value = value;
            return parameter;
        }

        public override DbParameter WrapParameter(string column, object value)
        {
            ClickHouseDbParameter parameter = new ClickHouseDbParameter();
            parameter.ParameterName = column;
            parameter.Value = value;
            return parameter;
        }
        public override bool SupportAutoIncrement()
        {
            return false;
        }
        public override bool SupportSequence()
        {
            return false;
        }

        public override Constants.DbType GetDbType()
        {
            return Constants.DbType.ClickHouse;
        }

        public override DbDataAdapter GetDataAdapter()
        {
            return new ClickHouseDataAdapter();
        }
    }
}
