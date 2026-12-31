using Frameset.Core.Common;
using Frameset.Core.Dao.Utils;
using Frameset.Core.FileSystem;
using Frameset.Core.Query;
using Microsoft.IdentityModel.Tokens;
using Oracle.ManagedDataAccess.Client;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Common;
using System.Diagnostics;
using System.Text;
using System.Threading;


namespace Frameset.Core.Dao.Meta
{
    public class OracleDialect : AbstractSqlDialect
    {
        internal OracleDialect()
        {

        }
        public override string GetConnectionString(DbConnectInfo info)
        {
            OracleConnectionStringBuilder builder = new OracleConnectionStringBuilder();
            if (info.Host.StartsWith('('))
                builder.Add("Data Source", info.Host);
            else if (info.Port != 0 && !string.IsNullOrWhiteSpace(info.Database))
            {
                builder.Add("Data Source", $"{info.Host}:{info.Port}/{info.Database}");
            }
            else if (!string.IsNullOrWhiteSpace(info.Database))
            {
                builder.Add("Data Source", $"{info.Host}/{info.Database}");
            }
            else
            {
                builder.Add("Data Source", info.Host);
            }
            builder.Add("User ID", info.UserName);
            if (!string.IsNullOrWhiteSpace(info.Password))
                builder.Add("Password", info.Password);
            AppendPoolingCfg(info, builder);
            AppendOptions(info, builder);
            return builder.ConnectionString;
        }

        public override DbParameter WrapParameterDefine(string column, DbType type)
        {
            return new OracleParameter(column, WrapDbType(type));
        }

        internal OracleDbType WrapDbType(DbType type)
        {
            return type switch
            {
                DbType.AnsiString => OracleDbType.Varchar2,
                DbType.Binary => OracleDbType.Blob,
                DbType.Byte => OracleDbType.Byte,
                DbType.Boolean => OracleDbType.Boolean,
                DbType.Currency => OracleDbType.Decimal,
                DbType.Date => OracleDbType.Date,
                DbType.DateTime => OracleDbType.TimeStamp,
                DbType.Decimal => OracleDbType.Decimal,
                DbType.Double => OracleDbType.Double,
                DbType.Guid => OracleDbType.Varchar2,
                DbType.Int16 => OracleDbType.Int16,
                DbType.Int32 => OracleDbType.Int32,
                DbType.Int64 => OracleDbType.Int64,
                DbType.Object => OracleDbType.Blob,
                DbType.SByte => OracleDbType.Blob,
                DbType.Single => OracleDbType.Single,
                DbType.String => OracleDbType.Varchar2,
                DbType.Time => OracleDbType.Date,
                DbType.UInt16 => OracleDbType.Int16,
                DbType.UInt32 => OracleDbType.Int32,
                DbType.UInt64 => OracleDbType.Int64,
                DbType.VarNumeric => OracleDbType.Decimal,
                DbType.AnsiStringFixedLength => OracleDbType.Char,
                DbType.StringFixedLength => OracleDbType.Char,
                DbType.Xml => OracleDbType.XmlType,
                DbType.DateTime2 => OracleDbType.TimeStamp,
                DbType.DateTimeOffset => OracleDbType.TimeStamp,
                _ => throw new ArgumentOutOfRangeException(nameof(type), type, null)
            };
        }

        public override DbParameter WrapProcedureCursor(string column)
        {
            OracleParameter parameter = new OracleParameter(column, OracleDbType.RefCursor);
            return parameter;
        }


        public override string AppendAutoIncrement()
        {
            throw new NotSupportedException("oracle not support increment");
        }
        public override string GetVarcharFormat(FieldContent content)
        {
            return "VARCHAR2(" + content.Length + ")";
        }
        public override string GenerateSequenceFunc(string sequenceName)
        {
            return sequenceName + ".nexval";
        }
        public override string AppendSequence(string sequenceName)
        {
            return ";selece " + sequenceName + ".CURRVAL from dual";
        }
        public override string GetSqlCurrentSequenceValue(string sequenceName)
        {
            return "selece " + sequenceName + ".CURRVAL from dual";
        }
        public override string GetSqlNextSequenceValue(string sequenceName)
        {
            return "selece " + sequenceName + ".NEXTVAL from dual";
        }
        public override long QuerySequenceValue(IAdoDao dao, DbConnection connection, string sequenceName)
        {
            string executeSql = GetSqlCurrentSequenceValue(sequenceName);
            using (OracleCommand command = new OracleCommand(executeSql, (OracleConnection)connection))
            {
                return Convert.ToInt64(command.ExecuteScalar());
            }
        }
        public override long BatchInsert<V>(IAdoDao dao, DbConnection connection, IEnumerable<V> models, CancellationToken token, int batchSize = 10000)
        {
            List<FieldContent> fields = EntityReflectUtils.GetFieldsContent(typeof(V));
            EntityContent entityContent = EntityReflectUtils.GetEntityInfo(typeof(V));

            using (OracleBulkCopy copy = new OracleBulkCopy((OracleConnection)connection, OracleBulkCopyOptions.UseInternalTransaction))
            {
                copy.DestinationSchemaName = entityContent.Schema;
                copy.DestinationTableName = entityContent.TableName;

                var reader = new EnumerableDataReader<V>(dao, connection, entityContent, fields, models);
                copy.BatchSize = batchSize;
                copy.WriteToServer(reader);
                return 0;
            }
        }

        public override long BatchInsert(IAdoDao dao, DbConnection connection, string schema, string tableName, List<DataSetColumnMeta> metas, IEnumerable<Dictionary<string, object>> models,
            CancellationToken token, int batchSize = 10000)
        {
            using (OracleBulkCopy copy = new OracleBulkCopy((OracleConnection)connection, OracleBulkCopyOptions.UseInternalTransaction))
            {
                copy.DestinationSchemaName = schema;
                copy.DestinationTableName = tableName;

                var reader = new EnumerableDataReader<Dictionary<string, object>>(dao, connection, metas, schema, tableName, models);
                copy.BatchSize = batchSize;
                copy.WriteToServer(reader);
                return 0;
            }
        }

        public override DbConnection GetDbConnection(string connectStr)
        {
            return new OracleConnection(connectStr);
        }
        public override DbCommand GetDbCommand(DbConnection connection, string sql)
        {
            return new OracleCommand(sql, (OracleConnection)connection);
        }
        public override DbCommand GetDbCommand(DbConnection connection, string sql, DbTransaction transaction)
        {
            OracleCommand command = new OracleCommand(sql, (OracleConnection)connection);
            command.Transaction = (OracleTransaction)transaction;
            return command;
        }
        public override DbCommand GetDbCommand(DbConnection connection)
        {
            return new OracleCommand()
            {
                Connection = (OracleConnection)connection
            };
        }
        public override DbParameter WrapParameter(int pos, object value)
        {
            return new OracleParameter(":" + Convert.ToString(pos), value);
        }
        public override DbParameter WrapParameter(string column, object value)
        {
            return new OracleParameter(column, value);
        }
        public override string GeneratePageSql(string baseSql, PageQuery query)
        {
            if (query.PageSize > 0)
            {
                bool forUpdate = baseSql.ToLower().EndsWith("for update");
                Tuple<int, int> startEnds = GetStartEndRecord(query);
                StringBuilder pagingSelect = new StringBuilder();
                string rawsql = baseSql.Trim();
                bool hasOffset = startEnds.Item1 > 0;
                if (forUpdate)
                {
                    rawsql = rawsql.Substring(0, rawsql.Length - 11);
                }
                if (hasOffset)
                {
                    pagingSelect.Append("select * from ( select row_.*, rownum rownum_ from ( ");
                }
                else
                {
                    pagingSelect.Append("select * from ( ");
                }
                pagingSelect.Append(rawsql);
                long tonums = startEnds.Item2;
                if (hasOffset)
                {
                    pagingSelect.Append(" ) row_ ) where rownum_ <= ").Append(tonums).Append(" and rownum_ > ").Append(startEnds.Item1);
                }
                else
                {
                    pagingSelect.Append(" ) where rownum <= ").Append(query.PageSize);
                }
                if (forUpdate)
                {
                    pagingSelect.Append(" for update");
                }
                return pagingSelect.ToString();
            }
            else
            {
                return GetNoPageSql(baseSql, query);
            }
        }
        public override void AppendAdditionalScript(StringBuilder builder, Dictionary<string, object>? paramMap)
        {
            if (paramMap != null && !paramMap.IsNullOrEmpty())
            {

                paramMap.TryGetValue("tablespace", out object? tableSapce);
                if (tableSapce != null && !tableSapce.ToString().IsNullOrEmpty())
                {
                    builder.Append(" TABLESPACE ").Append(tableSapce.ToString());
                }
                paramMap.TryGetValue("storageConfig", out object? storageMap);
                if (storageMap != null)
                {
                    builder.Append(" storage (\n");
                    Dictionary<string, string>? storageCfgMap = storageMap as Dictionary<string, string>;
                    Trace.Assert(storageCfgMap != null);
                    foreach (var entry in storageCfgMap)
                    {
                        builder.Append(entry.Key).Append(' ').Append(entry.Value).Append('\n');
                    }
                    builder.Append(')');
                }
            }
        }
        public override bool SupportAutoIncrement()
        {
            return false;
        }
        public override bool SupportSequence()
        {
            return true;
        }

        public override Constants.DbType GetDbType()
        {
            return Constants.DbType.Oracle;
        }

        public override DbDataAdapter GetDataAdapter()
        {
            return new OracleDataAdapter();
        }
    }

}
