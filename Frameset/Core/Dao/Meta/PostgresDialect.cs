using Frameset.Core.Common;
using Frameset.Core.Dao.Utils;
using Frameset.Core.FileSystem;
using Frameset.Core.Query;
using Microsoft.IdentityModel.Tokens;
using Npgsql;
using NpgsqlTypes;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Common;
using System.Linq;
using System.Text;
using System.Threading;


namespace Frameset.Core.Dao.Meta
{
    public class PostgresDialect : AbstractSqlDialect
    {
        public override string GenerateSequenceFunc(string sequenceName)
        {
            return "nextval('" + sequenceName + "')";
        }
        public override string AppendSequence(string sequenceName)
        {
            return ";select nextval('" + sequenceName + "')";
        }
        public override string GetSqlCurrentSequenceValue(string sequenceName)
        {
            return "select nextval('" + sequenceName + "')";
        }
        public override string GetSqlNextSequenceValue(string sequenceName)
        {
            return "selece currval('" + sequenceName + "')";
        }
        public override string AppendAutoIncrement()
        {
            return "GENERATED ALWAYS AS IDENTITY";
        }
        public override string GetLongFormat(FieldContent content)
        {
            return "int8";
        }
        public override DbParameter WrapProcedureCursor(string column)
        {
            return new NpgsqlParameter(column, NpgsqlDbType.Refcursor);
        }

        public override DbParameter WrapParameterDefine(string column, DbType type)
        {
            return new NpgsqlParameter(column, WrapDbType(type));
        }
        internal NpgsqlDbType WrapDbType(DbType type)
        {
            return type switch
            {
                DbType.AnsiString => NpgsqlDbType.Varchar,
                DbType.Binary => NpgsqlDbType.Bytea,
                DbType.Byte => NpgsqlDbType.Bit,
                DbType.Boolean => NpgsqlDbType.Boolean,
                DbType.Currency => NpgsqlDbType.Money,
                DbType.Date => NpgsqlDbType.Date,
                DbType.DateTime => NpgsqlDbType.Timestamp,
                DbType.Decimal => NpgsqlDbType.Numeric,
                DbType.Double => NpgsqlDbType.Double,
                DbType.Guid => NpgsqlDbType.Varchar,
                DbType.Int16 => NpgsqlDbType.Smallint,
                DbType.Int32 => NpgsqlDbType.Integer,
                DbType.Int64 => NpgsqlDbType.Bigint,
                DbType.Object => NpgsqlDbType.Bytea,
                DbType.SByte => NpgsqlDbType.Bytea,
                DbType.Single => NpgsqlDbType.Numeric,
                DbType.String => NpgsqlDbType.Varchar,
                DbType.Time => NpgsqlDbType.Time,
                DbType.UInt16 => NpgsqlDbType.Smallint,
                DbType.UInt32 => NpgsqlDbType.Integer,
                DbType.UInt64 => NpgsqlDbType.Bigint,
                DbType.VarNumeric => NpgsqlDbType.Numeric,
                DbType.AnsiStringFixedLength => NpgsqlDbType.Char,
                DbType.StringFixedLength => NpgsqlDbType.Char,
                DbType.Xml => NpgsqlDbType.Xml,
                DbType.DateTime2 => NpgsqlDbType.Timestamp,
                DbType.DateTimeOffset => NpgsqlDbType.Timestamp,
                _ => throw new ArgumentOutOfRangeException(nameof(type), type, null)
            };
        }

        public override string GetConnectionString(DbConnectInfo info)
        {
            NpgsqlConnectionStringBuilder builder = new NpgsqlConnectionStringBuilder();
            builder.Add("Host", info.Host);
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
        public override List<ColumnMeta> GetMeta(DataTable table)
        {
            List<ColumnMeta> retList = [];
            foreach (DataRow row in table.Rows)
            {
                ColumnMeta meta = new();
                string? columnName = row["COLUMN_NAME"].ToString();
                if (!string.IsNullOrWhiteSpace(columnName))
                {
                    meta.ColumnName = columnName;
                }
                string? dataType = row["DATA_TYPE"].ToString();
                if (!string.IsNullOrWhiteSpace(dataType))
                {
                    meta.DataType = dataType;
                }
                meta.Nullable = !string.Equals("NO", row["IS_NULLABLE"].ToString(), StringComparison.OrdinalIgnoreCase);

                retList.Add(meta);
            }
            return retList;
        }
        public override string GetDefaultScheam()
        {
            return "public";
        }
        public override void AppendPoolingCfg(DbConnectInfo info, DbConnectionStringBuilder builder)
        {
            if (info.PoolMaxSize > 0 || info.PoolMinSize > 0)
            {
                builder.Add("Pooling", true);
                if (info.PoolMinSize > 0)
                {
                    builder.Add("Minimum Pool Size", info.PoolMinSize);
                }
                if (info.PoolMaxSize > 0)
                {
                    builder.Add("Maximum Pool Size", info.PoolMaxSize);
                }
            }
        }
        public override long QuerySequenceValue(IAdoDao dao, DbConnection connection, string sequenceName)
        {
            string executeSql = GetSqlCurrentSequenceValue(sequenceName);
            using (NpgsqlCommand command = new NpgsqlCommand(executeSql, (NpgsqlConnection)connection))
            {
                return Convert.ToInt64(command.ExecuteScalar());
            }
        }
        public override long BatchInsert<V>(IAdoDao dao, DbConnection connection, IEnumerable<V> models, CancellationToken token, int batchSize = 10000)
        {
            List<FieldContent> fields = (List<FieldContent>)EntityReflectUtils.GetFieldsContent(typeof(V));
            EntityContent entityContent = EntityReflectUtils.GetEntityInfo(typeof(V));
            string copySql = GenerateCopySql(typeof(V));
            IEnumerable<FieldContent> selectFields = fields.TakeWhile(x => !string.IsNullOrWhiteSpace(x.SequenceName));
            FieldContent? seqeunceField = !selectFields.IsNullOrEmpty() ? selectFields.First() : null;
            long seqCurrent = 0;
            if (seqeunceField != null)
            {
                seqCurrent = QuerySequenceValue(dao, connection, seqeunceField.SequenceName);
            }
            using var writer = ((NpgsqlConnection)connection).BeginBinaryImport(copySql);
            foreach (V model in models)
            {
                if (token.CanBeCanceled)
                {
                    if (writer != null)
                    {
                        writer.Dispose();
                    }
                    return -1;
                }
                writer.StartRow();
                foreach (FieldContent content in fields)
                {

                    if (!content.IfIncrement)
                    {
                        if (!string.IsNullOrWhiteSpace(content.SequenceName))
                        {
                            seqCurrent++;
                            writer.Write(seqCurrent, NpgsqlDbType.Bigint);
                        }
                        else
                        {
                            object? value = content.Getter(model);
                            if (value != null)
                            {
                                FillValue(writer, value, content.DataType);
                            }
                            else
                            {
                                Console.WriteLine("encount null at " + content.FieldName);
                                writer.WriteNull();
                            }
                        }
                    }

                }
            }
            long updateRows = (long)writer.Complete();
            //alter sequence after batch
            if (seqeunceField != null)
            {
                string updateSequcenSql = "ALTER SEQUENCE " + seqeunceField.SequenceName + " RESTART WITH " + seqCurrent;
                ExecuteNoQuery(connection, updateSequcenSql);
            }
            return updateRows;
        }
        public override DbConnection GetDbConnection(string connectStr)
        {
            return new NpgsqlConnection(connectStr);
        }
        public override DbCommand GetDbCommand(DbConnection connection, string sql)
        {
            return new NpgsqlCommand(sql, (NpgsqlConnection)connection);
        }
        public override DbCommand GetDbCommand(DbConnection connection, string sql, DbTransaction transaction)
        {
            return new NpgsqlCommand(sql, (NpgsqlConnection)connection, (NpgsqlTransaction)transaction);
        }
        public override DbCommand GetDbCommand(DbConnection connection)
        {
            return new NpgsqlCommand()
            {
                Connection = (NpgsqlConnection)connection
            };
        }
        public override DbParameter WrapParameter(int pos, object value)
        {
            return new NpgsqlParameter("@" + Convert.ToString(pos), value);
        }
        public override DbParameter WrapParameter(string column, object value)
        {
            return new NpgsqlParameter(column, value);
        }
        public override string GeneratePageSql(string baseSql, PageQuery query)
        {
            if (query.PageSize != 0)
            {
                Tuple<int, int> startEnd = GetStartEndRecord(query);
                StringBuilder builder = new StringBuilder(baseSql.Trim());
                long records = startEnd.Item2 - startEnd.Item1;
                builder.Append(" limit " + startEnd.Item2 + " offset " + startEnd.Item1);
                return builder.ToString();
            }
            else
            {
                return GetNoPageSql(baseSql, query);
            }
        }
        public override bool SupportSequence()
        {
            return true;
        }
        internal string GenerateCopySql(Type modelType)
        {
            List<FieldContent> fields = EntityReflectUtils.GetFieldsContent(modelType);
            EntityContent entityContent = EntityReflectUtils.GetEntityInfo(modelType);
            StringBuilder builder = new();
            builder.Append("COPY ").Append(entityContent.GetTableName());
            StringBuilder fieldBuilder = new();
            foreach (FieldContent content in fields)
            {
                if (!content.IfIncrement)
                {
                    fieldBuilder.Append(content.FieldName).Append(',');
                }
            }
            fieldBuilder.Remove(fieldBuilder.Length - 1, 1);
            builder.Append('(').Append(fieldBuilder).Append(")  FROM STDIN BINARY");
            return builder.ToString();
        }
        internal string GenerateCopySql(string tableName, List<DataSetColumnMeta> metas)
        {

            StringBuilder builder = new();
            builder.Append("COPY ").Append(tableName);
            StringBuilder fieldBuilder = new();
            foreach (DataSetColumnMeta content in metas)
            {
                if (!content.Increment)
                {
                    fieldBuilder.Append(content.ColumnCode).Append(',');
                }
            }
            fieldBuilder.Remove(fieldBuilder.Length - 1, 1);
            builder.Append('(').Append(fieldBuilder).Append(")  FROM STDIN (FORMAT BINARY)");
            return builder.ToString();
        }
        internal void FillValue(NpgsqlBinaryImporter writer, object value, Constants.MetaType metaType)
        {
            switch (metaType)
            {
                case Constants.MetaType.LONG:
                    writer.Write(value, NpgsqlDbType.Bigint);
                    break;
                case Constants.MetaType.INTEGER:
                    writer.Write(value, NpgsqlDbType.Integer);
                    break;
                case Constants.MetaType.DOUBLE:
                    writer.Write(value, NpgsqlDbType.Double);
                    break;
                case Constants.MetaType.FLOAT:
                    writer.Write(value, NpgsqlDbType.Numeric);
                    break;
                case Constants.MetaType.DATE:
                    writer.Write(value, NpgsqlDbType.Date);
                    break;
                case Constants.MetaType.TIMESTAMP:
                    writer.Write(value, NpgsqlDbType.Timestamp);
                    break;
                case Constants.MetaType.STRING:
                    writer.Write(value, NpgsqlDbType.Varchar);
                    break;
                case Constants.MetaType.SHORT:
                    writer.Write(value, NpgsqlDbType.Smallint);
                    break;

            }

        }

        public override Constants.DbType GetDbType()
        {
            return Constants.DbType.Postgres;
        }

        public override DbDataAdapter GetDataAdapter()
        {
            return new NpgsqlDataAdapter();
        }
    }
}
