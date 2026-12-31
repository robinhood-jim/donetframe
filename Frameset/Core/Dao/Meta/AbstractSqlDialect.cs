using Frameset.Core.Common;
using Frameset.Core.Dao.Utils;
using Frameset.Core.FileSystem;
using Frameset.Core.Model;
using Frameset.Core.Query;
using Frameset.Core.Reflect;
using Frameset.Core.Utils;
using Microsoft.IdentityModel.Tokens;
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
    public abstract class AbstractSqlDialect : ISqlDialect
    {
        public static readonly string ORDERSTR = "order by";
        internal static char endSuffix = ';';
        public virtual string GetDecimalScript(int scale, int precise)
        {

            return new StringBuilder("DECIMAL(").Append(scale).Append(',').Append(precise).Append(')').ToString();
        }
        public virtual string GetDecimalScript(FieldContent content)
        {

            return new StringBuilder("DECIMAL(").Append(content.Scale).Append(',').Append(content.Precise).Append(')').ToString();
        }
        public virtual string GenerateSequenceFunc(string sequenceName)
        {
            throw new NotSupportedException();
        }
        public virtual string GetSqlCurrentSequenceValue(string sequenceName)
        {
            throw new NotSupportedException();
        }
        public virtual string GetSqlNextSequenceValue(string sequenceName)
        {
            throw new NotSupportedException();
        }
        public virtual string GetConnectionString(DbConnectInfo connectInfo)
        {
            throw new NotSupportedException();
        }
        public virtual List<ColumnMeta> GetMeta(DataTable table)
        {
            throw new NotSupportedException("");
        }
        public virtual string GetDefaultScheam()
        {
            throw new NotSupportedException("");
        }
        public virtual DbParameter? WrapProcedureCursor(string column)
        {
            throw new NotSupportedException("");
        }

        public DbConnectInfo GetConnectInfo(string catalog, Dictionary<string, object> dict)
        {
            Dictionary<string, object> cpDict = [];

            if (dict.TryGetValue(Constants.OPTIONS, out object? optionObj))
            {
                Dictionary<string, object>? tmpDic = optionObj as Dictionary<string, object>;
                cpDict = new(tmpDic!);
            }

            string host = "localhost";
            int port = GetDefaultPort(GetDbType());
            int maxSize = 0;
            int minSize = 0;
            string userName = string.Empty;
            string password = string.Empty;
            if (dict.TryGetValue("userName", out object? userNameObj))
            {
                string? userNameStr = userNameObj.ToString();
                if (!string.IsNullOrWhiteSpace(userNameStr))
                    userName = userNameStr;
            }
            if (dict.TryGetValue("password", out object? passwordObj))
            {
                string? passwdStr = passwordObj.ToString();
                if (!string.IsNullOrWhiteSpace(passwdStr))
                    password = passwdStr;
            }
            if (dict.TryGetValue("host", out object? hostObj))
            {
                string? hostStr = hostObj.ToString();
                if (!string.IsNullOrWhiteSpace(hostStr))
                {
                    host = hostStr;
                }
            }
            if (dict.TryGetValue("port", out object? portObj))
            {
                port = Convert.ToInt32(portObj);
            }
            if (dict.TryGetValue("maxSize", out object? maxSizeObj))
            {
                maxSize = Convert.ToInt32(maxSizeObj);
            }
            if (dict.TryGetValue("minSize", out object? minSizeObj))
            {
                minSize = Convert.ToInt32(minSizeObj);
            }
            return new DbConnectInfo { Host = host, Port = port, UserName = userName, Password = password, Database = catalog, PoolMaxSize = maxSize, PoolMinSize = minSize, Options = cpDict };

        }

        public virtual void AppendPoolingCfg(DbConnectInfo info, DbConnectionStringBuilder builder)
        {
            if (info.PoolMaxSize > 0 || info.PoolMinSize > 0)
            {
                builder.Add("Pooling", true);
                if (info.PoolMinSize > 0)
                {
                    builder.Add("Min Pool Size", info.PoolMinSize);
                }
                if (info.PoolMaxSize > 0)
                {
                    builder.Add("Max Pool Size", info.PoolMaxSize);
                }
            }
        }
        public virtual void AppendOptions(DbConnectInfo info, DbConnectionStringBuilder builder)
        {
            if (info.Options != null && !info.Options.IsNullOrEmpty())
            {
                foreach (var item in info.Options)
                {
                    builder.Add(item.Key, item.Value);
                }
            }
        }

        public virtual string GenerateFieldDefine(FieldContent content)
        {
            StringBuilder builder = new();
            builder.Append(content.FieldName).Append(' ').Append(GetFieldDefineScript(content));
            if (content.IfIncrement)
            {
                builder.Append(AppendAutoIncrement());
            }
            if (content.IfPrimary)
            {
                builder.Append(" NOT NULL PRIMARY KEY");
            }
            else if (content.Required)
            {
                builder.Append((" NOT NULL"));
            }
            return builder.ToString();
        }

        public virtual string GenerateCountSql(string inputSql)
        {
            string plainSql = inputSql.Replace("\\n", "").Replace("\\r", "").Trim().ToLower();
            int orderPos = plainSql.LastIndexOf(ORDERSTR, StringComparison.Ordinal);
            int fromPos = plainSql.IndexOf(" from ", StringComparison.Ordinal);
            if (orderPos == -1)
            {
                orderPos = plainSql.Length;
            }
            StringBuilder builder = new StringBuilder("select count(1) as total ");
            builder.Append(plainSql, fromPos, orderPos - fromPos);
            return builder.ToString();
        }
        public abstract string GeneratePageSql(string baseSql, PageQuery query);
        public virtual string GetVarcharFormat(int length)
        {
            return new StringBuilder("VARCHAR(").Append(length).Append(')').ToString();
        }
        public virtual string GetVarcharFormat(FieldContent content)
        {
            int length = content.Length == 0 ? 32 : content.Length;
            return new StringBuilder("VARCHAR(").Append(length).Append(')').ToString();
        }

        public virtual string GetCharFormat(FieldContent content)
        {
            int length = content.Length == 0 ? 1 : content.Length;
            return "CHAR(" + length + ")";
        }
        public virtual string GetTimestampFormat(FieldContent content)
        {
            return "TIMESTAMP";
        }
        public virtual long BatchInsert<V>(IAdoDao dao, DbConnection connection, IEnumerable<V> models, CancellationToken token, int batchSize = 10000) where V : notnull
        {
            throw new NotSupportedException();
        }
        public virtual long BatchInsert(IAdoDao dao, DbConnection connection, string schema, string tableName, List<DataSetColumnMeta> metas, IEnumerable<Dictionary<string, object>> models, CancellationToken token, int batchSize = 10000)
        {
            throw new NotSupportedException();
        }


        public virtual string GetIntegerFormat(FieldContent content)
        {
            return "INT";
        }

        public virtual string GetShortFormat(FieldContent content)
        {
            return "SMALLINT";
        }

        public virtual string GetLongFormat(FieldContent content)
        {
            return "BIGINT";
        }
        public virtual string GetFloatFormat(FieldContent content)
        {
            return "FLOAT";
        }
        public virtual string GetDoubleFormat(FieldContent content)
        {
            return "DOUBLE";
        }
        public virtual string GetDateFormat(FieldContent content)
        {
            return "DATE";
        }
        public virtual string GetBlobFormat(FieldContent content)
        {
            return "BLOB";
        }
        public virtual string GetNumericFormat(FieldContent content)
        {
            return "NUMERIC(" + content.Scale + "," + content.Precise + ")";
        }
        public virtual string GetClobFormat(FieldContent content)
        {
            return "TEXT";
        }
        public virtual string AppendKeyHolder()
        {
            return "";
        }
        public virtual string AppendSequence(string sequenceName)
        {
            return "";
        }
        public virtual string AppendAutoIncrement()
        {
            return "IDENTITY";
        }
        public virtual string GetFieldDefineScript(FieldContent content)
        {
            StringBuilder builder = new StringBuilder(0);
            builder.Append(StringUtils.CamelCaseLowConvert(content.FieldName)).Append(' ');
            switch (content.DataType)
            {
                case Constants.MetaType.INTEGER:
                    builder.Append(GetIntegerFormat(content));
                    break;
                case Constants.MetaType.LONG:
                    builder.Append(GetLongFormat(content));
                    break;
                case Constants.MetaType.CHAR:
                    builder.Append(GetCharFormat(content));
                    break;
                case Constants.MetaType.FLOAT:
                    builder.Append(GetFloatFormat(content));
                    break;
                case Constants.MetaType.DOUBLE:
                    builder.Append(GetDecimalScript(content));
                    break;
                case Constants.MetaType.NUMERIC:
                    builder.Append(GetNumericFormat(content));
                    break;
                case Constants.MetaType.DATE:
                    builder.Append(GetDateFormat(content));
                    break;
                case Constants.MetaType.TIMESTAMP:
                    builder.Append(GetTimestampFormat(content));
                    break;
                case Constants.MetaType.CLOB:
                    builder.Append(GetClobFormat(content));
                    break;
                case Constants.MetaType.BLOB:
                    builder.Append(GetBlobFormat(content));
                    break;
                case Constants.MetaType.STRING:
                    builder.Append(GetVarcharFormat(content));
                    break;
            }
            if (content.IfIncrement)
            {
                builder.Append(' ').Append(AppendAutoIncrement());
            }
            if (content.Required)
            {
                builder.Append(" NOT NULL");
            }
            if (content.IfPrimary)
            {
                builder.Append(' ').Append(" PRIMARY KEY");
            }
            //builder.Append(",");
            return builder.ToString();
        }
        public virtual Constants.MetaType GetMetaType(string dbColumnType)
        {
            return SqlDialectHelper.GetMetaType(dbColumnType.ToLower());
        }
        public virtual Constants.SqlType GetSqlType(string dbColumnType)
        {
            return SqlDialectHelper.GeSqlType(dbColumnType.ToLower());
        }
        protected int BatchInsert<T>(IAdoDao dao, DbConnection dbConnection, List<T> entitys, Func<DbDataAdapter, List<FieldContent>, int> addParameterFunc, int batchSize = 1000)
        {
            CheckTypeExists(typeof(T));
            EntityContent entityContent = EntityReflectUtils.GetEntityInfo(typeof(T));
            DataTable table = new DataTable(entityContent.GetTableName());
            List<FieldContent> fieldContents = EntityReflectUtils.GetFieldsContent(typeof(T));
            Dictionary<string, MethodParam> methodParams = AnnotationUtils.ReflectObject(typeof(T));
            foreach (var entity in entitys)
            {
                DataRow row = table.NewRow();
                foreach (FieldContent content in fieldContents)
                {
                    if (methodParams.TryGetValue(content.PropertyName, out MethodParam? param))
                    {
                        Trace.Assert(entity != null);
                        object? value = param.Getter(entity);
                        if (value != null)
                        {
                            row[content.FieldName] = value;
                        }
                        else
                        {
                            row[content.FieldName] = DBNull.Value;
                        }
                    }
                }
                table.Rows.Add(row);
            }
            DbDataAdapter dataAdapter = GetDataAdapter();

            String insertBatchSql = SqlUtils.GetInsertBactchSql(dao, typeof(T));
            dataAdapter.InsertCommand = GetDbCommand(dbConnection, insertBatchSql);
            addParameterFunc.Invoke(dataAdapter, fieldContents);
            dataAdapter.InsertCommand.UpdatedRowSource = UpdateRowSource.None;
            dataAdapter.UpdateBatchSize = batchSize;
            return dataAdapter.Update(table);
        }


        public abstract DbDataAdapter GetDataAdapter();

        public abstract DbConnection GetDbConnection(string connectStr);
        public abstract DbCommand GetDbCommand(DbConnection connection, string sql);
        public abstract DbCommand GetDbCommand(DbConnection connection, string sql, DbTransaction transaction);

        public abstract DbCommand GetDbCommand(DbConnection connection);
        public abstract DbParameter WrapParameter(int pos, object value);
        public abstract DbParameter WrapParameter(string column, object value);
        public abstract DbParameter WrapParameterDefine(string column, DbType type);
        public abstract Constants.DbType GetDbType();
        public virtual int BatchInsert<T>(IAdoDao dao, DbConnection dbConnection, List<T> entitys, int batchSize = 1000)
        {
            throw new NotImplementedException();
        }
        public virtual string GetTruncateTableStatement(string tableName)
        {
            return "TRUNCATE TABLE" + tableName;
        }
        public virtual bool SupportAutoIncrement()
        {
            return true;
        }
        public virtual bool SupportSequence()
        {
            return false;
        }
        public virtual long QueryIdentityByTable(IAdoDao dao, DbConnection connection, string schema, string tableName)
        {
            throw new NotSupportedException();
        }
        public virtual long QuerySequenceValue(IAdoDao dao, DbConnection connection, string sequenceName)
        {
            throw new NotSupportedException();
        }
        internal string GetNoPageSql(string sql, PageQuery pageQuery)
        {
            StringBuilder builder = new StringBuilder(sql);
            if (!string.IsNullOrWhiteSpace(pageQuery.Order) || !string.IsNullOrWhiteSpace(pageQuery.OrderField))
            {
                if (!string.IsNullOrWhiteSpace(pageQuery.Order))
                {
                    builder.Append(" order by ").Append(pageQuery.Order);
                }
                else
                {
                    builder.Append(" order by ").Append(pageQuery.OrderField).Append(pageQuery.OrderAsc ? " ASC" : " DESC");
                }
            }
            return builder.ToString();
        }
        internal Tuple<int, int> GetStartEndRecord(PageQuery pageQuery)
        {
            int currentPage = pageQuery.CurrentPage - 1;
            if (currentPage < 0)
            {
                currentPage = 0;
            }
            int nBegin = currentPage * pageQuery.PageSize;
            int tonums = nBegin + pageQuery.PageSize;
            if (pageQuery.Total != 0 && pageQuery.Total < tonums)
            {
                tonums = pageQuery.Total;
            }
            return Tuple.Create(nBegin, tonums);
        }
        internal StringBuilder GetPageSqlByRowNumber(string strSQL, PageQuery pageQuery)
        {
            StringBuilder pagingSelect = new StringBuilder();
            pagingSelect.Append("select * from ( select r.*,row_number() over(");
            if (!string.IsNullOrWhiteSpace(pageQuery.Order))
            {
                pagingSelect.Append(ORDERSTR).Append(pageQuery.Order).Append(") as rownum");
            }
            else if (!string.IsNullOrWhiteSpace(pageQuery.OrderField))
            {
                pagingSelect.Append(ORDERSTR).Append(pageQuery.OrderField).Append(' ').Append(pageQuery.OrderAsc ? " ASC" : " DESC").Append(") as rownum");
            }
            else
            {
                pagingSelect.Append(") as rownum");
            }
            pagingSelect.Append(" from ( ");
            pagingSelect.Append(strSQL);

            pagingSelect.Append(" )r) r ");
            if (Log.IsEnabled(LogEventLevel.Debug))
            {
                Log.Debug("page sql=" + pagingSelect);
            }
            return pagingSelect;
        }

        public static int GetDefaultPort(Constants.DbType dbType)
        {
            int defaultPort = 0;
            switch (dbType)
            {
                case Constants.DbType.Mysql:
                    defaultPort = 3306;
                    break;
                case Constants.DbType.Oracle:
                    defaultPort = 1521;
                    break;
                case Constants.DbType.DB2:
                    defaultPort = 50000;
                    break;
                case Constants.DbType.Postgres:
                    defaultPort = 5432;
                    break;
                case Constants.DbType.SqlServer:
                    defaultPort = 1433;
                    break;
                case Constants.DbType.Sybase:
                    defaultPort = 5007;
                    break;
                case Constants.DbType.ClickHouse:
                    defaultPort = 8123;
                    break;

            }
            return defaultPort;

        }
        public virtual void AppendAdditionalScript(StringBuilder buidler, Dictionary<string, object>? paramMap)
        {

        }
        public virtual void ExecuteNoQuery(DbConnection connection, string sql)
        {
            using DbCommand command = connection.CreateCommand();
            command.CommandText = sql;
            command.ExecuteNonQuery();
        }
        protected void ParseDataColumnMap(IAdoDao dao, DataTable table, List<DataSetColumnMeta> metas)
        {
            foreach (DataSetColumnMeta meta in metas)
            {
                table.Columns.Add(meta.ColumnName, GetTypeByMeta(meta.ColumnType));
            }
        }
        protected Type GetTypeByMeta(Constants.MetaType columnType)
        {
            return columnType switch
            {
                Constants.MetaType.INTEGER => typeof(Int32),
                Constants.MetaType.LONG => typeof(Int64),
                Constants.MetaType.DOUBLE => typeof(double),
                Constants.MetaType.FLOAT => typeof(float),
                Constants.MetaType.SHORT => typeof(short),
                Constants.MetaType.TIMESTAMP => typeof(DateTime),
                Constants.MetaType.BOOLEAN => typeof(Boolean),
                Constants.MetaType.DATE => typeof(DateTime),
                _ => typeof(string)
            };
        }
        protected void WrapRowsModel(List<FieldContent> fields, DataRow row, object model)
        {
            foreach (FieldContent content in fields)
            {
                if (!content.IfIncrement)
                {
                    row[content.FieldName] = content.Getter(model);
                }
                else
                {
                    row[content.FieldName] = DBNull.Value;
                }
            }
        }
        protected void CheckTypeExists(Type entityType)
        {
            Trace.Assert(entityType.IsSubclassOf(typeof(BaseEntity)), "Type must sub class of BaseEntity");
        }

    }
}
