using Frameset.Core.Common;
using Frameset.Core.Dao.Utils;
using Frameset.Core.FileSystem;
using Frameset.Core.Query;
using IBM.Data.Db2;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Common;
using System.Text;
using System.Threading;

namespace Frameset.Core.Dao.Meta
{
    public class DB2Dialect : AbstractSqlDialect
    {
        public override string GenerateSequenceFunc(string sequenceName)
        {
            return "NEXT VALUE FOR " + sequenceName;
        }
        public override string AppendSequence(string sequenceName)
        {
            return ";SELECT PREVIOUS VALUE FOR " + sequenceName + " FROM SYSIBM.SYSDUMMY1";
        }
        public override string GetSqlCurrentSequenceValue(string sequenceName)
        {
            return "SELECT PREVIOUS VALUE FOR " + sequenceName + " FROM SYSIBM.SYSDUMMY1";
        }
        public override string GetSqlNextSequenceValue(string sequenceName)
        {
            return "SELECT NEXT VALUE FOR " + sequenceName + " FROM SYSIBM.SYSDUMMY1";
        }
        public override DbParameter WrapProcedureCursor(string column)
        {
            return new DB2Parameter(column, DB2Type.Cursor);
        }
        public override DbParameter WrapParameterDefine(string column, DbType type)
        {
            return new DB2Parameter(column, WrapType(type));
        }
        internal DB2Type WrapType(DbType type)
        {
            DB2Type type1 = DB2Type.Invalid;
            type1 = type switch
            {
                DbType.AnsiString => DB2Type.VarChar,
                DbType.String => DB2Type.VarChar,
                DbType.Binary => DB2Type.Binary,
                DbType.Byte => DB2Type.Byte,
                DbType.Boolean => DB2Type.Boolean,
                DbType.Currency => DB2Type.Decimal,
                DbType.Date => DB2Type.Date,
                DbType.DateTime => DB2Type.DateTime,
                DbType.Decimal => DB2Type.Decimal,
                DbType.Double => DB2Type.Double,
                DbType.Guid => DB2Type.VarChar,
                DbType.Int16 => DB2Type.SmallInt,
                DbType.Int32 => DB2Type.Integer,
                DbType.Int64 => DB2Type.BigInt,
                DbType.Object => DB2Type.Blob,
                DbType.SByte => DB2Type.Blob,
                DbType.Single => DB2Type.Float,
                DbType.Time => DB2Type.Time,
                DbType.UInt16 => DB2Type.SmallInt,
                DbType.UInt32 => DB2Type.Integer,
                DbType.UInt64 => DB2Type.BigInt,
                DbType.VarNumeric => DB2Type.Numeric,
                DbType.AnsiStringFixedLength => DB2Type.Char,
                DbType.StringFixedLength => DB2Type.Char,
                DbType.Xml => DB2Type.Xml,
                DbType.DateTime2 => DB2Type.DateTime,
                DbType.DateTimeOffset => DB2Type.DateTime,
                _ => throw new ArgumentOutOfRangeException(nameof(type), type, null)
            };
            return type1;
        }
        public override string GetConnectionString(DbConnectInfo info)
        {
            DB2ConnectionStringBuilder builder = new();
            string server = info.Port == 0 ? $"{info.Host}:{GetDefaultPort(GetDbType())}" : $"{info.Host}:{info.Port}";
            builder.Add("Server", server);
            builder.Add("UID", info.UserName);
            if (!string.IsNullOrWhiteSpace(info.Password))
                builder.Add("PWD", info.Password);
            if (!string.IsNullOrWhiteSpace(info.Database))
                builder.Add("Database", info.Database);
            AppendPoolingCfg(info, builder);
            return builder.ConnectionString;
        }
        public override string GetDefaultScheam()
        {
            return "dbo";
        }
        public override long QuerySequenceValue(IAdoDao dao, DbConnection connection, string sequenceName)
        {
            string executeSql = GetSqlCurrentSequenceValue(sequenceName);
            using (DB2Command command = new DB2Command(executeSql, (DB2Connection)connection))
            {
                return Convert.ToInt64(command.ExecuteScalar());
            }
        }
        internal DB2Dialect()
        {
        }
        public override long BatchInsert<V>(IAdoDao dao, DbConnection connection, IEnumerable<V> models, CancellationToken token, int batchSize = 10000)
        {
            List<FieldContent> fields = EntityReflectUtils.GetFieldsContent(typeof(V));
            EntityContent entityContent = EntityReflectUtils.GetEntityInfo(typeof(V));
            long count = 0;
            using (DB2BulkCopy copy = new DB2BulkCopy((DB2Connection)connection, DB2BulkCopyOptions.Default))
            {
                copy.DestinationTableName = entityContent.TableName;
                var dataReader = new EnumerableDataReader<V>(dao, connection, entityContent, fields, models);
                copy.WriteToServer(dataReader);
                return count;
            }
        }

        public override long BatchInsert(IAdoDao dao, DbConnection connection, string schema, string tableName, List<DataSetColumnMeta> metas, IEnumerable<Dictionary<string, object>> models,
            CancellationToken token, int batchSize = 10000)
        {
            using (DB2BulkCopy copy = new DB2BulkCopy((DB2Connection)connection, DB2BulkCopyOptions.Default))
            {
                copy.DestinationTableName = tableName;
                var dataReader =
                    new EnumerableDataReader<Dictionary<string, object>>(dao, connection, metas, schema, tableName,
                        models);
                copy.WriteToServer(dataReader);
                return 0;
            }

        }

        public override DbConnection GetDbConnection(string connectStr)
        {
            return new DB2Connection(connectStr);
        }
        public override DbCommand GetDbCommand(DbConnection connection)
        {
            DB2Command command = new DB2Command();
            command.Connection = (DB2Connection)connection;
            return command;
        }
        public override DbCommand GetDbCommand(DbConnection connection, string sql)
        {
            return new DB2Command(sql, (DB2Connection)connection);

        }
        public override DbCommand GetDbCommand(DbConnection connection, string sql, DbTransaction transaction)
        {
            return new DB2Command(sql, (DB2Connection)connection, (DB2Transaction)transaction);

        }
        public override DbParameter WrapParameter(int pos, object value)
        {
            return new DB2Parameter(":" + Convert.ToString(pos), value);
        }
        public override DbParameter WrapParameter(string column, object value)
        {
            return new DB2Parameter(column, value);
        }
        public override string GeneratePageSql(string baseSql, PageQuery query)
        {
            if (query.PageSize > 0)
            {
                Tuple<int, int> startEnds = GetStartEndRecord(query);
                StringBuilder pagingSelect = GetPageSqlByRowNumber(baseSql, query);
                pagingSelect.Append("where rownum <= ").Append(startEnds.Item2).Append(" and rownum > ").Append(startEnds.Item1).Append(" with ur");

                return pagingSelect.ToString();
            }
            else
            {
                return GetNoPageSql(baseSql, query);
            }
        }
        public override Constants.DbType GetDbType()
        {
            return Constants.DbType.DB2;
        }

        public override string GetTruncateTableStatement(string tableName)
        {
            return Constants.ALTER_TABLE + tableName + " ACTIVATE NOT LOGGED INITIALLY WITH EMPTY TABLE";
        }

        public override DbDataAdapter GetDataAdapter()
        {
            return new DB2DataAdapter();
        }
    }
}
