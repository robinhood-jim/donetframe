using Frameset.Core.Common;
using Frameset.Core.Dao.Utils;
using Frameset.Core.Exceptions;
using Frameset.Core.FileSystem;
using Frameset.Core.Query;
using MySqlConnector;
using Serilog;
using Serilog.Events;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Common;
using System.Diagnostics;
using System.Text;
using System.Threading;


namespace Frameset.Core.Dao.Meta
{
    public class MySqlDialect : AbstractSqlDialect
    {
        internal MySqlDialect()
        {

        }
        public override string AppendKeyHolder()
        {
            return ";SELECT LAST_INSERT_ID() as Id";
        }
        public override string AppendAutoIncrement()
        {
            return "AUTO_INCREMENT";
        }
        public override string GetConnectionString(DbConnectInfo info)
        {
            MySqlConnectionStringBuilder builder = new();
            builder.Add("Server", info.Host);
            builder.Add("Port", info.Port);
            builder.Add("User ID", info.UserName);
            if (!string.IsNullOrWhiteSpace(info.Password))
                builder.Add("Password", info.Password);
            if (info.Database != null && !string.IsNullOrWhiteSpace(info.Database))
                builder.Add("Database", info.Database);
            AppendPoolingCfg(info, builder);
            AppendOptions(info, builder);
            return builder.ConnectionString;
        }

        public override DbParameter WrapParameterDefine(string column, DbType type)
        {
            return new MySqlParameter(column, WrapDbType(type));
        }

        internal MySqlDbType WrapDbType(DbType type)
        {
            return type switch
            {
                DbType.AnsiString => MySqlDbType.VarChar,
                DbType.Binary => MySqlDbType.Binary,
                DbType.Byte => MySqlDbType.Bit,
                DbType.Boolean => MySqlDbType.Bool,
                DbType.Currency => MySqlDbType.Decimal,
                DbType.Date => MySqlDbType.Date,
                DbType.DateTime => MySqlDbType.DateTime,
                DbType.Decimal => MySqlDbType.Decimal,
                DbType.Double => MySqlDbType.Double,
                DbType.Guid => MySqlDbType.Guid,
                DbType.Int16 => MySqlDbType.Int16,
                DbType.Int32 => MySqlDbType.Int32,
                DbType.Int64 => MySqlDbType.Int64,
                DbType.Object => MySqlDbType.Blob,
                DbType.SByte => MySqlDbType.Blob,
                DbType.Single => MySqlDbType.Float,
                DbType.String => MySqlDbType.VarChar,
                DbType.Time => MySqlDbType.Time,
                DbType.UInt16 => MySqlDbType.UInt16,
                DbType.UInt32 => MySqlDbType.UInt32,
                DbType.UInt64 => MySqlDbType.UInt64,
                DbType.VarNumeric => MySqlDbType.Decimal,
                DbType.AnsiStringFixedLength => MySqlDbType.String,
                DbType.StringFixedLength => MySqlDbType.String,
                DbType.Xml => MySqlDbType.Text,
                DbType.DateTime2 => MySqlDbType.DateTime,
                DbType.DateTimeOffset => MySqlDbType.DateTime,
                _ => throw new ArgumentOutOfRangeException(nameof(type), type, null)
            };
        }

        public override DbParameter? WrapProcedureCursor(string column)
        {
            return null;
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

                string? columnType = row["COLUMN_TYPE"]?.ToString();
                if (!string.IsNullOrWhiteSpace(columnType))
                {
                    meta.ColumnType = columnType;
                    if (columnType.Contains('('))
                    {
                        int pos = columnType.IndexOf('(');
                        int endpos = columnType.IndexOf(')');
                        var remain = columnType.Substring(pos + 1, endpos - pos - 1);
                        if (remain.Contains(','))
                        {
                            var sepInt = remain.Split(',');
                            if (sepInt.Length >= 2)
                            {
                                meta.Scale = Convert.ToInt32(sepInt[0]);
                                meta.Percise = Convert.ToInt32(sepInt[1]);
                            }
                        }
                        else
                        {
                            meta.Length = Convert.ToInt32(remain);
                        }
                    }
                }
                meta.Nullable = !string.Equals("NO", row["IS_NULLABLE"].ToString(), StringComparison.OrdinalIgnoreCase);
                if (row["EXTRA"] != DBNull.Value)
                {
                    if (string.Equals("auto_increment", row["EXTRA"].ToString(), StringComparison.OrdinalIgnoreCase))
                    {
                        meta.IncrementTag = true;
                    }
                }
                if (row["COLUMN_KEY"] != DBNull.Value)
                {
                    if (string.Equals("PRI", row["COLUMN_KEY"].ToString(), StringComparison.OrdinalIgnoreCase))
                    {
                        meta.PrimaryTag = true;
                    }
                }
                if (row["COLUMN_COMMENT"] != DBNull.Value)
                {
                    string? comment = row["COLUMN_COMMENT"].ToString();
                    if (!string.IsNullOrWhiteSpace(comment))
                    {
                        meta.Comment = comment;
                    }
                }
                retList.Add(meta);
            }
            return retList;
        }
        public override long BatchInsert<V>(IAdoDao dao, DbConnection connection, IEnumerable<V> models, CancellationToken token, int batchSize = 10000)
        {
            Type sourceType = typeof(V);
            bool isMap = sourceType.Equals(typeof(Dictionary<string, object>));
            List<FieldContent> fields = EntityReflectUtils.GetFieldsContent(typeof(V));
            EntityContent entityContent = EntityReflectUtils.GetEntityInfo(typeof(V));
            using MySqlTransaction transaction = ((MySqlConnection)connection).BeginTransaction();
            try
            {
                MySqlBulkCopy copy = new MySqlBulkCopy((MySqlConnection)connection, transaction);

                copy.DestinationTableName = entityContent.TableName;

                IDataReader dataReader = new EnumerableDataReader<V>(dao, connection, entityContent, fields, models);

                MySqlBulkCopyResult rs = copy.WriteToServerAsync(dataReader, token).Result;
                transaction.Commit();
                return rs.RowsInserted;

            }
            catch (Exception ex)
            {
                transaction.Rollback();
                throw new BaseSqlException(ex.Message, ex);
            }
        }
        public override long BatchInsert(IAdoDao dao, DbConnection connection, string schema, string tableName, List<DataSetColumnMeta> metas, IEnumerable<Dictionary<string, object>> models, CancellationToken token, int batchSize = 10000)
        {

            using MySqlTransaction transaction = ((MySqlConnection)connection).BeginTransaction();
            try
            {
                MySqlBulkCopy copy = new MySqlBulkCopy((MySqlConnection)connection, transaction);
                copy.DestinationTableName = tableName;

                IDataReader dataReader = new EnumerableDataReader<Dictionary<string, object>>(dao, connection, metas, schema, tableName, models);
                MySqlBulkCopyResult rs = copy.WriteToServerAsync(dataReader, token).Result;
                transaction.Commit();
                return rs.RowsInserted;
            }
            catch (Exception ex)
            {
                transaction.Rollback();
                throw new BaseSqlException(ex.Message, ex);
            }
        }

        public override int BatchInsert<T>(IAdoDao dao, DbConnection dbConnection, List<T> entitys, int batchSize = 1000)
        {
            return BatchInsert(dao, dbConnection, entitys, (adpater, filecontents) =>
            {
                MySqlDataAdapter? mySqlDataAdapter = adpater as MySqlDataAdapter;
                Trace.Assert(mySqlDataAdapter != null);
                foreach (FieldContent content in filecontents)
                {
                    switch (content.DataType)
                    {
                        case Constants.MetaType.LONG:
                            mySqlDataAdapter.InsertCommand?.Parameters.Add("@" + content.FieldName, MySqlDbType.Int64);
                            break;
                        case Constants.MetaType.INTEGER:
                            mySqlDataAdapter.InsertCommand?.Parameters.Add("@" + content.FieldName, MySqlDbType.Int32);
                            break;
                        case Constants.MetaType.SHORT:
                            mySqlDataAdapter.InsertCommand?.Parameters.Add("@" + content.FieldName, MySqlDbType.Int16);
                            break;
                        case Constants.MetaType.FLOAT:
                            mySqlDataAdapter.InsertCommand?.Parameters.Add("@" + content.FieldName, MySqlDbType.Float);
                            break;
                        case Constants.MetaType.DOUBLE:
                            mySqlDataAdapter.InsertCommand?.Parameters.Add("@" + content.FieldName, MySqlDbType.Double);
                            break;
                        case Constants.MetaType.NUMERIC:
                            mySqlDataAdapter.InsertCommand?.Parameters.Add("@" + content.FieldName, MySqlDbType.Decimal);
                            break;
                        case Constants.MetaType.DATE:
                        case Constants.MetaType.TIMESTAMP:
                            mySqlDataAdapter.InsertCommand?.Parameters.Add("@" + content.FieldName,
                                MySqlDbType.Timestamp);
                            break;
                        case Constants.MetaType.CLOB:
                            mySqlDataAdapter.InsertCommand?.Parameters.Add("@" + content.FieldName,
                                MySqlDbType.LongText);
                            break;
                        case Constants.MetaType.BLOB:
                            mySqlDataAdapter.InsertCommand?.Parameters.Add("@" + content.FieldName, MySqlDbType.Binary);
                            break;
                        default:
                            mySqlDataAdapter.InsertCommand?.Parameters.Add("@" + content.FieldName, MySqlDbType.VarChar);
                            break;
                    }
                }
                return filecontents.Count;
            }, batchSize);

        }

        public override DbDataAdapter GetDataAdapter()
        {
            return new MySqlDataAdapter();
        }

        internal MySqlDbType GetDbType(FieldContent content)
        {
            MySqlDbType type = MySqlDbType.VarChar;
            switch (content.DataType)
            {
                case Constants.MetaType.LONG:
                    type = MySqlDbType.Int64;
                    break;
                case Constants.MetaType.INTEGER:
                    type = MySqlDbType.Int32;
                    break;
                case Constants.MetaType.SHORT:
                    type = MySqlDbType.Int16;
                    break;
                case Constants.MetaType.FLOAT:
                    type = MySqlDbType.Float;
                    break;
                case Constants.MetaType.DOUBLE:
                    type = MySqlDbType.Decimal;
                    break;
                case Constants.MetaType.DATE:
                    type = MySqlDbType.DateTime;
                    break;
                case Constants.MetaType.TIMESTAMP:
                    type = MySqlDbType.Timestamp;
                    break;
                case Constants.MetaType.CLOB:
                    type = MySqlDbType.Text;
                    break;
                case Constants.MetaType.BLOB:
                    type = MySqlDbType.Binary;
                    break;

            }
            return type;
        }
        public override DbConnection GetDbConnection(string connectStr)
        {
            return new MySqlConnection(connectStr);
        }
        public override DbCommand GetDbCommand(DbConnection connection, string sql)
        {
            return new MySqlCommand(sql, (MySqlConnection)connection);
        }
        public override DbCommand GetDbCommand(DbConnection connection, string sql, DbTransaction transaction)
        {
            return new MySqlCommand(sql, (MySqlConnection)connection, (MySqlTransaction)transaction);
        }
        public override DbCommand GetDbCommand(DbConnection connection)
        {
            return new MySqlCommand()
            {
                Connection = (MySqlConnection)connection
            };
        }
        public override DbParameter WrapParameter(int pos, object value)
        {
            return new MySqlParameter()
            {
                ParameterName = "@" + Convert.ToString(pos),
                Value = value,
                MySqlDbType = GetDbType(value)
            };
        }
        public override DbParameter WrapParameter(string column, object value)
        {
            return new MySqlParameter()
            {
                ParameterName = column,
                Value = value
            };
        }
        public override long QueryIdentityByTable(IAdoDao dao, DbConnection connection, string schema, string tableName)
        {
            StringBuilder builder = new StringBuilder("SELECT auto_increment FROM information_schema.TABLES WHERE TABLE_SCHEMA ='").Append(schema).Append("' and TABLE_NAME='").Append(tableName).Append('\'');
            using (MySqlCommand command = new MySqlCommand(builder.ToString(), (MySqlConnection)connection))
            {
                return Convert.ToInt64(command.ExecuteScalar());
            }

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
        public Tuple<DbBatch, DbBatchCommand> WrapBatch(DbConnection connection, string batchSql)
        {
            DbBatch batch = new MySqlBatch((MySqlConnection)connection);
            DbBatchCommand command = new MySqlBatchCommand(batchSql);
            return Tuple.Create(batch, command);
        }
        private MySqlDbType GetDbType(object value)
        {
            Type targetType = value.GetType();
            MySqlDbType dbType = MySqlDbType.VarChar;
            if (targetType.IsGenericType && targetType.GetGenericTypeDefinition() == typeof(Nullable<>))
            {
                targetType = targetType.GetGenericArguments()[0];
            }
            switch (Type.GetTypeCode(targetType))
            {
                case TypeCode.Int16:
                    dbType = MySqlDbType.Int16;
                    break;
                case TypeCode.Int32:
                    dbType = MySqlDbType.Int32;
                    break;
                case TypeCode.Int64:
                    dbType = MySqlDbType.Int64;
                    break;
                case TypeCode.Single:
                    dbType = MySqlDbType.Decimal;
                    break;
                case TypeCode.Double:
                    dbType = MySqlDbType.Double;
                    break;
                case TypeCode.Boolean:
                    dbType = MySqlDbType.Bool;
                    break;
                case TypeCode.DateTime:
                    dbType = MySqlDbType.Timestamp;
                    break;
                default:
                    string? strVal = value.ToString();
                    Trace.Assert(!string.IsNullOrWhiteSpace(strVal));
                    if (strVal.Contains('%'))
                    {
                        dbType = MySqlDbType.VarChar;
                    }
                    else if (strVal.Length == 1)
                    {
                        dbType = MySqlDbType.String;
                    }
                    break;
            }
            return dbType;
        }

        public override Constants.DbType GetDbType()
        {
            return Constants.DbType.Mysql;
        }
    }
}
