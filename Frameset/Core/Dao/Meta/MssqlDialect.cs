using Frameset.Core.Common;
using Frameset.Core.Dao.Utils;
using Frameset.Core.Query;
using Microsoft.Data.SqlClient;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Common;
using System.Text;
using System.Threading;

namespace Frameset.Core.Dao.Meta
{
    public class MssqlDialect : AbstractSqlDialect
    {
        internal MssqlDialect()
        {

        }
        public override string AppendAutoIncrement()
        {
            return " IDENTITY";
        }
        public override string AppendKeyHolder()
        {
            return ";SELECT CAST(scope_identity() AS int)";
        }
        public override string AppendSequence(string sequenceName)
        {
            return ";SELECT CURRENT_VALUE from sys.sequence where name='" + sequenceName + "'";
        }
        public override string GenerateSequenceFunc(string sequenceName)
        {
            return "NEXT VALUE for " + sequenceName;
        }
        public override string GetSqlCurrentSequenceValue(string sequenceName)
        {
            return "SELECT NEXT VALUE for " + sequenceName + " as seqValue";
        }
        public override string GetDefaultScheam()
        {
            return "dbo";
        }

        public override DbParameter WrapParameterDefine(string column, DbType type)
        {
            return new SqlParameter(column, WrapDbType(type));
        }

        internal SqlDbType WrapDbType(DbType type)
        {
            return type switch
            {
                DbType.AnsiString => SqlDbType.VarChar,
                DbType.Binary => SqlDbType.Binary,
                DbType.Byte => SqlDbType.Bit,
                DbType.Boolean => SqlDbType.Int,
                DbType.Currency => SqlDbType.Decimal,
                DbType.Date => SqlDbType.Date,
                DbType.DateTime => SqlDbType.DateTime,
                DbType.Decimal => SqlDbType.Decimal,
                DbType.Double => SqlDbType.Decimal,
                DbType.Guid => SqlDbType.VarChar,
                DbType.Int16 => SqlDbType.SmallInt,
                DbType.Int32 => SqlDbType.Int,
                DbType.Int64 => SqlDbType.BigInt,
                DbType.Object => SqlDbType.VarBinary,
                DbType.SByte => SqlDbType.Binary,
                DbType.Single => SqlDbType.Float,
                DbType.String => SqlDbType.VarChar,
                DbType.Time => SqlDbType.Time,
                DbType.UInt16 => SqlDbType.SmallInt,
                DbType.UInt32 => SqlDbType.Int,
                DbType.UInt64 => SqlDbType.BigInt,
                DbType.VarNumeric => SqlDbType.Decimal,
                DbType.AnsiStringFixedLength => SqlDbType.Char,
                DbType.StringFixedLength => SqlDbType.Char,
                DbType.Xml => SqlDbType.Xml,
                DbType.DateTime2 => SqlDbType.DateTime2,
                DbType.DateTimeOffset => SqlDbType.DateTimeOffset,
                _ => throw new ArgumentOutOfRangeException(nameof(type), type, null)
            };
        }

        public override string GetConnectionString(DbConnectInfo info)
        {
            SqlConnectionStringBuilder builder = new SqlConnectionStringBuilder();
            string server = info.Port == 0 ? $"{info.Host},{GetDefaultPort(GetDbType())}" : $"{info.Host},{info.Port}";
            builder.Add("Server", server);
            builder.Add("User ID", info.UserName);
            if (!string.IsNullOrWhiteSpace(info.Password))
                builder.Add("Password", info.Password);
            if (info.Database != null && !string.IsNullOrWhiteSpace(info.Database))
                builder.Add("Initial Catalog", info.Database);
            AppendPoolingCfg(info, builder);
            AppendOptions(info, builder);
            return builder.ConnectionString;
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
                meta.Nullable = !string.Equals("NO", row["IS_NULLABLE"].ToString(), StringComparison.OrdinalIgnoreCase);
                if (string.Equals(dataType, "numeric", StringComparison.OrdinalIgnoreCase) || string.Equals(dataType, "decimal", StringComparison.OrdinalIgnoreCase))
                {
                    meta.Scale = Convert.ToInt32(row["NUMERIC_SCALE"]);
                    meta.Percise = Convert.ToInt32(row["NUMERIC_PRECISION"]);
                }
                retList.Add(meta);
            }
            return retList;
        }
        public override long QuerySequenceValue(IAdoDao dao, DbConnection connection, string sequenceName)
        {
            string executeSql = GetSqlCurrentSequenceValue(sequenceName);
            using (SqlCommand command = new SqlCommand(executeSql, (SqlConnection)connection))
            {
                return Convert.ToInt64(command.ExecuteScalar());
            }
        }
        public override long BatchInsert<V>(IAdoDao dao, DbConnection connection, IEnumerable<V> models, CancellationToken token, int batchSize = 10000)
        {
            List<FieldContent> fields = EntityReflectUtils.GetFieldsContent(typeof(V));
            EntityContent entityContent = EntityReflectUtils.GetEntityInfo(typeof(V));
            using (SqlBulkCopy copy = new SqlBulkCopy((SqlConnection)connection))
            {
                copy.DestinationTableName = entityContent.TableName;
                IDataReader dataReader = new EnumerableDataReader<V>(dao, connection, entityContent, fields, models);

                copy.BatchSize = batchSize;
                copy.WriteToServerAsync(dataReader, token);
                return copy.RowsCopied;
            }
        }
        public override DbConnection GetDbConnection(string connectStr)
        {
            return new SqlConnection(connectStr);
        }
        public override DbCommand GetDbCommand(DbConnection connection, string sql)
        {
            return new SqlCommand(sql, (SqlConnection)connection);
        }
        public override DbCommand GetDbCommand(DbConnection connection, string sql, DbTransaction transaction)
        {
            return new SqlCommand(sql, (SqlConnection)connection, (SqlTransaction)transaction);
        }
        public override DbCommand GetDbCommand(DbConnection connection)
        {
            return new SqlCommand()
            {
                Connection = (SqlConnection)connection
            };
        }
        public override DbParameter WrapParameter(int pos, object value)
        {
            return new SqlParameter("@" + Convert.ToString(pos), value);
        }
        public override DbParameter WrapParameter(string column, object value)
        {
            return new SqlParameter(column, value);
        }
        public override string GeneratePageSql(string baseSql, PageQuery query)
        {
            if (query.PageSize > 0)
            {
                string rawSql = baseSql.Trim();
                int pos = rawSql.ToLower().IndexOf("select");
                int pos1 = rawSql.ToLower().IndexOf("order");
                if (pos1 == -1)
                {
                    pos = rawSql.Length;
                }
                string sqlpart = rawSql.Substring(pos + 6, pos1);
                string orderFileStr = query.OrderField + " " + (query.OrderAsc ? " ASC" : "DESC");
                string orderStr = !string.IsNullOrWhiteSpace(query.Order) ? orderFileStr : query.Order;
                StringBuilder pagingSelect = new StringBuilder();
                pagingSelect.Append("select top " + query.PageSize + " * from (select row_number() over ( order by ").Append(orderStr + ") as rownum ").Append(sqlpart);
                pagingSelect.Append(" ) _row");
                pagingSelect.Append(" where rownum>" + (query.CurrentPage - 1) * query.PageSize);
                return pagingSelect.ToString();
            }
            else
            {
                return GetNoPageSql(baseSql, query);
            }
        }

        public override Constants.DbType GetDbType()
        {
            return Constants.DbType.SqlServer;
        }

        public override DbDataAdapter GetDataAdapter()
        {
            return new SqlDataAdapter();
        }
    }
}
