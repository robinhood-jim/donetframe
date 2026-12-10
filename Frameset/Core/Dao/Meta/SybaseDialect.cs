using AdoNetCore.AseClient;
using Frameset.Core.Common;
using Frameset.Core.Query;
using System;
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

        public override DbCommand GetDbCommand(DbConnection connection, string sql)
        {
            return new AseCommand(sql, (AseConnection)connection);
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
