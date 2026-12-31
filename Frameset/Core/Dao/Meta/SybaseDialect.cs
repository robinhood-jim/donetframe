using AdoNetCore.AseClient;
using Frameset.Core.Common;
using Frameset.Core.Query;
using System;
using System.Data;
using System.Data.Common;
using System.Text;

namespace Frameset.Core.Dao.Meta
{
    public class SybaseDialect : AbstractSqlDialect
    {
        public override string GeneratePageSql(string baseSql, PageQuery query)
        {
            if (query.PageSize > 0)
            {
                Tuple<int, int> startEnds = GetStartEndRecord(query);
                int nBegin = startEnds.Item1;
                bool hasOffset = nBegin > 0;
                string strSQL = baseSql.Trim();

                StringBuilder builder = new StringBuilder();
                if (hasOffset)
                {
                    builder.Append("select * from ( select row_.*, rownum rownum_ from ( ");
                }
                else
                {
                    builder.Append("select * from ( ");
                }
                builder.Append(strSQL);
                int tonums = startEnds.Item2;
                if (hasOffset)
                {
                    builder.Append(" ) row_ ) where rownum_ <= ").Append(tonums).Append(" and rownum_ > ").Append(nBegin);
                }
                else
                {
                    builder.Append(" ) where rownum <= ").Append(query.PageSize);
                }

                return builder.ToString();
            }
            else
            {
                return GetNoPageSql(baseSql, query);
            }
        }
        public override string GetDefaultScheam()
        {
            return "dbo";
        }
        public override DbDataAdapter GetDataAdapter()
        {
            return new AseDataAdapter();
        }

        public override DbParameter WrapParameterDefine(string column, DbType type)
        {
            return new AseParameter(column, WrapDbtype(type));
        }

        internal AseDbType WrapDbtype(DbType type)
        {
            return type switch
            {
                DbType.AnsiString => AseDbType.VarChar,
                DbType.Binary => AseDbType.Binary,
                DbType.Byte => AseDbType.Bit,
                DbType.Boolean => AseDbType.Integer,
                DbType.Currency => AseDbType.Decimal,
                DbType.Date => AseDbType.Date,
                DbType.DateTime => AseDbType.DateTime,
                DbType.Decimal => AseDbType.Decimal,
                DbType.Double => AseDbType.Double,
                DbType.Guid => AseDbType.VarChar,
                DbType.Int16 => AseDbType.SmallInt,
                DbType.Int32 => AseDbType.Integer,
                DbType.Int64 => AseDbType.BigInt,
                DbType.Object => AseDbType.Binary,
                DbType.SByte => AseDbType.Binary,
                DbType.Single => AseDbType.Numeric,
                DbType.String => AseDbType.VarChar,
                DbType.Time => AseDbType.Time,
                DbType.UInt16 => AseDbType.SmallInt,
                DbType.UInt32 => AseDbType.Integer,
                DbType.UInt64 => AseDbType.BigInt,
                DbType.VarNumeric => AseDbType.Numeric,
                DbType.AnsiStringFixedLength => AseDbType.Char,
                DbType.StringFixedLength => AseDbType.Char,
                DbType.Xml => AseDbType.Text,
                DbType.DateTime2 => AseDbType.DateTime,
                DbType.DateTimeOffset => AseDbType.DateTime,
                _ => throw new ArgumentOutOfRangeException(nameof(type), type, null)
            };
        }

        public override DbCommand GetDbCommand(DbConnection connection, string sql)
        {
            return new AseCommand(sql, (AseConnection)connection);
        }
        public override DbParameter? WrapProcedureCursor(string column)
        {
            return null;
        }
        public override DbCommand GetDbCommand(DbConnection connection, string sql, DbTransaction transaction)
        {
            return new AseCommand(sql, (AseConnection)connection, (AseTransaction)transaction);
        }

        public override DbCommand GetDbCommand(DbConnection connection)
        {
            return new AseCommand()
            {
                Connection = (AseConnection)connection
            };
        }

        public override DbConnection GetDbConnection(string connectStr)
        {
            return new AseConnection(connectStr);
        }

        public override Constants.DbType GetDbType()
        {
            return Constants.DbType.Sybase;
        }

        public override DbParameter WrapParameter(int pos, object value)
        {
            return new AseParameter
            {
                ParameterName = "@" + Convert.ToString(pos),
                Value = value
            };
        }

        public override DbParameter WrapParameter(string column, object value)
        {
            return new AseParameter
            {
                ParameterName = column,
                Value = value
            };
        }
    }
}
