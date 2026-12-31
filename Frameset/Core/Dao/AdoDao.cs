using Frameset.Core.Common;
using Frameset.Core.Dao.Meta;
using Frameset.Core.Dao.Utils;
using Frameset.Core.Exceptions;
using Frameset.Core.FileSystem;
using Frameset.Core.Linq;
using Frameset.Core.Mapper;
using Frameset.Core.Mapper.Segment;
using Frameset.Core.Model;
using Frameset.Core.Query;
using Frameset.Core.Query.Dto;
using Frameset.Core.Reflect;
using Frameset.Core.Utils;
using Microsoft.IdentityModel.Tokens;
using Serilog;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Common;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading;

namespace Frameset.Core.Dao
{
    public class AdoDao : IAdoDao
    {
        private readonly string _connectionStr;
        private readonly string _dbTypeStr = Constants.DEFAULT_DIALECT; //default is mysql
        private readonly ISqlDialect _dataMeta = null!;
        private readonly Constants.DbType _dbType = Constants.DbType.Mysql;
        private string _schema = string.Empty;
        private readonly string _catalog = string.Empty;
        private string _logicColumn = string.Empty;
        private object _validValue = Constants.VALID_INT;
        private object _invalidValue = Constants.INVALID_INT;
        public bool VerifyTag
        {
            get; set;
        } = false;
        public string Schema
        {
            get => _schema;
            set => _schema = value;
        }
        public string Catalog
        {
            get => _catalog;
        }
        #region Construct
        private AdoDao(string connectionStr)
        {
            _connectionStr = connectionStr;
        }
        internal AdoDao(string dbTypeStr, string connectionStr) : this(connectionStr)
        {
            _dbTypeStr = dbTypeStr;
            _dbType = Constants.DbTypeOf(dbTypeStr);
            _dataMeta = DbDialectFactory.GetInstance(_dbType);
        }
        internal AdoDao(string dbTypeStr, string catalog, string connectionStr) : this(dbTypeStr, connectionStr)
        {
            this._catalog = catalog;
        }
        internal AdoDao(string dbTypeStr, string catalog, string connectionStr, string logicColumn, object? validValue, object? invalidValue) : this(dbTypeStr, catalog, connectionStr)
        {
            this._logicColumn = logicColumn;
            if (validValue != null)
            {
                this._validValue = Convert.ToInt32(validValue);
            }
            if (invalidValue != null)
            {
                this._invalidValue = Convert.ToInt32(invalidValue);
            }
        }

        internal AdoDao(ISqlDialect sqlDialect, string connectionStr)
        {
            _dbType = sqlDialect.GetDbType();
            this._connectionStr = connectionStr;
            _dbTypeStr = _dbType.ToString();
            _dataMeta = sqlDialect;
        }
        internal AdoDao(ISqlDialect sqlDialect, string catalog, string connectionStr) : this(sqlDialect, connectionStr)
        {
            this._catalog = catalog;
        }

        internal AdoDao(ISqlDialect sqlDialect, string schema, string connectionStr, string logicColumn, object? validValue, object? invalidValue) : this(sqlDialect, schema, connectionStr)
        {
            this._logicColumn = logicColumn;
            if (validValue != null)
            {
                _validValue = Convert.ToInt32(validValue);
            }
            if (invalidValue != null)
            {
                _invalidValue = Convert.ToInt32(invalidValue);
            }
        }
        public void SetLogicColumn(string logicColumn)
        {
            _logicColumn = logicColumn;

        }
        public string GetLogicColumn()
        {
            return _logicColumn;
        }
        public void SetValidValue(object value)
        {
            _validValue = value;
        }
        public object GetValidValue()
        {
            return _validValue;
        }
        public void SetInvalidValue(object value)
        {
            _invalidValue = value;
        }
        public object GetInvalidValue()
        {
            return _invalidValue;
        }
        #endregion
        #region Query
        public int QueryByInt(DbCommand command, List<DbParameter>? parameters = null)
        {
            int? ret = DaoUtils.ExecuteScalarWithType<int>(command, parameters);
            return ret ?? -1;
        }
        public int QueryByInt(DbCommand command, string countSql, List<DbParameter>? parameters = null)
        {
            command.CommandText = countSql;
            return QueryByInt(command, parameters);
        }
        public long QueryByLong(DbCommand command, List<DbParameter>? parameters = null)
        {
            long? ret = DaoUtils.ExecuteScalarWithType<long>(command, parameters);
            return ret ?? -1;
        }
        public List<V> QueryModelsBySql<V>(DbCommand command, List<DbParameter> parameters)
        {
            Type modelType = typeof(V);
            if (!modelType.IsSubclassOf(typeof(BaseEntity)))
            {
                throw new ConfigIncorrectException("return type is not sub class of BaseEntity");
            }
            if (!parameters.IsNullOrEmpty())
            {
                command.Parameters.Clear();
                command.Parameters.AddRange(parameters.ToArray());
            }
            List<V> retList = [];
            Dictionary<string, FieldContent> map = EntityReflectUtils.GetFieldsMap(modelType);
            using DbDataReader reader = command.ExecuteReader();
            DaoUtils.WrapResult(reader, retList, map, typeof(V));
            return retList;
        }
        public List<BaseEntity> QueryModelsBySql(Type modelType, DbCommand command, List<DbParameter> parameters)
        {
            Trace.Assert(modelType.IsSubclassOf(typeof(BaseEntity)));
            if (!parameters.IsNullOrEmpty())
            {
                command.Parameters.Clear();
                command.Parameters.AddRange(parameters.ToArray());
            }
            List<BaseEntity> retList = [];
            Dictionary<string, FieldContent> map = EntityReflectUtils.GetFieldsMap(modelType);
            using DbDataReader reader = command.ExecuteReader();
            DaoUtils.WrapResult(reader, retList, map, modelType);
            return retList;
        }

        public List<Dictionary<string, object>> QueryBySql(DbCommand command, object[] objects)
        {
            DbParameter[] parameters = DaoUtils.ParseParameter(_dataMeta, objects);
            command.Parameters.Clear();
            command.Parameters.AddRange(parameters);
            return DaoUtils.SimpleQuery(command);
        }

        public object QueryBySql(DbCommand command, Type targetType, string querySql, List<DbParameter>? parameters = null)
        {
            try
            {
                command.CommandText = querySql;
                if (parameters != null && !parameters.IsNullOrEmpty())
                {
                    command.Parameters.Clear();
                    command.Parameters.AddRange(parameters.ToArray());
                }
                if (targetType.IsTypeDictionary())
                {
                    return DaoUtils.SimpleQuery(command);
                }
                var listType = typeof(List<>).MakeGenericType(targetType);
                var list = ReflectionUtils.GetNoParamCreator(listType).Invoke();
                var addMethod = listType.GetMethod("Add");
                using var reader = command.ExecuteReader();
                List<string> columns = DaoUtils.GetResultColumns(reader);
                while (reader.Read())
                {
                    object? instance;
                    if (DaoUtils.IsAnonymousType(targetType))
                    {
                        var constructor = targetType.GetConstructors().First();
                        var parameters1 = constructor.GetParameters();
                        var constructorArgs = new object?[parameters1.Length];
                        for (int i = 0; i < parameters1.Length; i++)
                        {
                            string? columnName = parameters1[i].Name;
                            Trace.Assert(!string.IsNullOrWhiteSpace(columnName));
                            if (DaoUtils.HasColumn(columns, columnName, out string? dbColName) && !string.IsNullOrWhiteSpace(dbColName))
                            {
                                var val = reader[dbColName];
                                constructorArgs[i] = val == DBNull.Value ? null : ConvertUtil.ParseByType(parameters1[i].ParameterType, val);
                            }
                        }
                        instance = constructor.Invoke(constructorArgs);
                    }
                    else
                    {
                        Dictionary<string, MethodParam> methodDict = AnnotationUtils.ReflectObject(targetType);
                        instance = DaoUtils.WrapWithMethodDict(targetType, reader, methodDict, columns);
                    }
                    addMethod?.Invoke(list, [instance]);
                }
                Trace.Assert(list != null);
                return list;
            }
            catch (Exception ex)
            {
                throw new BaseSqlException(ex.Message, ex);
            }
        }

        public List<O> QueryByNamedParameter<O>(DbCommand command, Dictionary<string, object> namedParamter)
        {
            DaoUtils.ParseParameter(_dataMeta, command, namedParamter);
            List<O> retList = [];
            bool retMap = typeof(O) == typeof(Dictionary<string, object>);
            Dictionary<string, MethodParam> methodMap = [];
            if (!retMap)
            {
                methodMap = AnnotationUtils.ReflectObject(typeof(O));
            }
            using (DbDataReader reader = command.ExecuteReader())
            {
                while (reader.Read())
                {
                    retList.Add(DaoUtils.WrapRow<O>(reader, retMap, methodMap));
                }
            }
            return retList;
        }
        public PageDTO<V> QueryPage<V>(DbCommand command, PageQuery query)
        {
            DaoUtils.ParseParameter(_dataMeta, command, query.Parameters);
            string querySql;
            ResultMap? mappingMap = null;
            if (!query.QueryId.IsNullOrEmpty())
            {
                SqlSelectSegment segment = (SqlSelectSegment)SqlMapperConfigure.GetExecuteSegment(query.NameSpace, query.QueryId);
                querySql = segment.ReturnSqlPart(query.Parameters);
                mappingMap = SqlMapperConfigure.GetResultMap(query.NameSpace, segment.ResultMap);
            }
            else
            {
                querySql = query.QuerySql;
            }
            string countSql = _dataMeta.GenerateCountSql(querySql);
            command.CommandText = countSql;
            int count = QueryByInt(command);
            query.Total = count;
            PageDTO<V> ret = new(count, query.PageSize, query.CurrentPage);
            string pageSql = _dataMeta.GeneratePageSql(querySql, query);
            Type retType = typeof(V);
            bool ifRetMap = false;
            Dictionary<string, MethodParam> methodMap = [];
            if (retType == typeof(Dictionary<string, object>))
            {
                ifRetMap = true;
            }
            else
            {
                methodMap = AnnotationUtils.ReflectObject(retType);
            }
            command.CommandText = pageSql;
            using DbDataReader reader = command.ExecuteReader();
            while (reader.Read())
            {
                ret.Results.Add(DaoUtils.WrapRow<V>(reader, ifRetMap, methodMap, (col) =>
                {
                    string name = reader.GetName(col);
                    if ((mappingMap == null || !mappingMap.MappingColumns.TryGetValue(name, out string? mappingColumn)) && !query.MappingColumns.TryGetValue(name, out mappingColumn))
                    {
                        mappingColumn = StringUtils.CamelCaseUpperConvert(name);
                    }
                    return mappingColumn;
                }));
            }
            return ret;
        }
        public List<V> QueryByCondition<V>(DbCommand command, FilterCondition condition, PageQuery? query = null)
        {
            GetSqlAndParameterByCondition<V>(condition, out StringBuilder builder, out Dictionary<string, object> queryParameter);
            using DbDataReader reader = DaoUtils.QueryRetReaderByCondition(this, command, condition, builder, queryParameter, query);
            bool ifRetMap = false;
            Dictionary<string, MethodParam>? methodMap = null;
            Type retType = typeof(V);
            var retList = new List<V>();
            if (retType == typeof(Dictionary<string, object>))
            {
                ifRetMap = true;
            }
            else
            {
                methodMap = AnnotationUtils.ReflectObject(retType);
            }
            while (reader.Read())
            {
                retList.Add(DaoUtils.WrapRow<V>(reader, ifRetMap, methodMap));
            }
            return retList;
        }
        public DataTable QueryByConditionWithTab<V>(DbCommand command, FilterCondition condition, PageQuery? query = null)
        {
            GetSqlAndParameterByCondition<V>(condition, out StringBuilder builder, out Dictionary<string, object> queryParameter);
            using DbDataReader reader = DaoUtils.QueryRetReaderByCondition(this, command, condition, builder, queryParameter, query);
            DataTable table = new();
            table.Load(reader);
            Dictionary<string, FieldContent> fields = EntityReflectUtils.GetFieldsMap(typeof(V));
            List<string> columns = fields.Keys.ToList();
            for (int i = 0; i < table.Columns.Count; i++)
            {
                string columnName = table.Columns[i].ColumnName;
                if (DaoUtils.HasColumn(columns, columnName, out string? selColumn) && !string.IsNullOrWhiteSpace(selColumn) && fields.TryGetValue(selColumn, out FieldContent? content) && !string.IsNullOrWhiteSpace(content.Comment))
                {
                    table.Columns[i].Caption = content.Comment;
                }
            }
            return table;
        }
        public List<O> QueryByFields<O>(Type entityType, DbCommand command, QueryParameter queryParams)
        {
            string querySql = DaoUtils.AppendSql(this, entityType, queryParams, out Dictionary<string, object> preparedMap);
            command.CommandText = querySql;
            bool ifRetMap = false;
            var retList = new List<O>();
            Type retType = typeof(O);
            Dictionary<string, MethodParam>? methodMap = null;
            if (retType.IsTypeDictionary())
            {
                ifRetMap = true;
            }
            else
            {
                methodMap = AnnotationUtils.ReflectObject(retType);
            }
            DaoUtils.ParseParameter(_dataMeta, command, preparedMap);
            using DbDataReader reader = command.ExecuteReader();
            while (reader.Read())
            {
                retList.Add(DaoUtils.WrapRow<O>(reader, ifRetMap, methodMap));
            }
            return retList;
        }

        public List<object> QueryMapper(SqlSelectSegment sqlsegment, Dictionary<string, object> paramMap, string nameSpace, DbCommand command)
        {
            string rsMap = sqlsegment.ResultMap;
            ResultMap? map = SqlMapperConfigure.GetResultMap(nameSpace, rsMap);
            Type? retType = map?.ModelType;
            bool retMap = false;
            Dictionary<string, MethodParam>? methodMap = null;
            if (retType == null && string.Equals(rsMap, "Map", StringComparison.OrdinalIgnoreCase))
            {
                retMap = true;
                retType = typeof(Dictionary<string, object>);
            }
            else
            {
                Trace.Assert(retType != null, "");
                methodMap = AnnotationUtils.ReflectObject(retType);
            }
            DaoUtils.AppendParameters(command, _dataMeta, paramMap);
            List<object> retList = [];
            using DbDataReader reader = command.ExecuteReader();
            while (reader.Read())
            {
                Dictionary<string, object> dict = [];
                object? ret = null;
                if (!retMap)
                {
                    ret = ReflectionUtils.GetNoParamCreator(retType).Invoke();
                }
                for (int col = 0; col < reader.FieldCount; col++)
                {
                    string columnName = reader.GetName(col);
                    if (retMap)
                    {
                        Trace.Assert(dict != null, "");
                        dict[reader.GetName(col)] = reader[col];
                    }
                    else
                    {
                        Trace.Assert(methodMap != null);
                        List<string> columns = [.. methodMap.Keys];
                        if (map == null || !map.MappingColumns.TryGetValue(columnName, out string? mappingColumn))
                        {
                            mappingColumn = StringUtils.CamelCaseUpperConvert(columnName);
                        }
                        if (DaoUtils.HasColumn(columns, mappingColumn, out string? propName) && !string.IsNullOrWhiteSpace(propName) && methodMap.TryGetValue(propName, out MethodParam? param))
                        {
                            if (!Convert.IsDBNull(reader[col]))
                            {
                                param.Setter(ret!, ConvertUtil.ParseByType(param.ParamType, reader[col]));
                            }
                        }
                    }
                }
                if (retMap)
                {
                    if (dict.IsNullOrEmpty())
                    {
                        throw new DaoException("result is empty");
                    }
                    retList.Add(dict);
                }
                else
                {
                    if (ret == null)
                    {
                        throw new DaoException("result is empty");
                    }
                    retList.Add(ret);
                }
            }
            return retList;
        }
        public void DoWithQuery(DbCommand command, string sql, object[] obj, Action<IDataReader> action, bool doRead = true)
        {
            command.CommandText = sql;
            command.Parameters.Clear();
            DbParameter[] parameters = DaoUtils.ParseParameter(_dataMeta, obj);
            if (parameters.Length > 0)
            {
                command.Parameters.AddRange(parameters);
            }
            using DbDataReader reader = command.ExecuteReader();
            if (doRead)
            {
                while (reader.Read())
                {
                    action.Invoke(reader);
                }
            }
            else
                action.Invoke(reader);
        }
        public DataTable QueryRetDataTable(DbCommand command, string sql, object[] obj)
        {
            command.CommandText = sql;
            command.Parameters.Clear();
            DbParameter[] parameters = DaoUtils.ParseParameter(_dataMeta, obj);
            if (parameters.Length > 0)
            {
                command.Parameters.AddRange(parameters);
            }
            using DbDataReader reader = command.ExecuteReader();
            var dataTable = new DataTable();
            //warning: Data will Cached in memory
            dataTable.Load(reader);
            return dataTable;
        }
        public DataTable QueryRetDataTable(DbCommand command, string sql, Dictionary<string, object> queryDict)
        {
            command.CommandText = sql;
            command.Parameters.Clear();
            DaoUtils.ParseParameter(_dataMeta, command, queryDict);
            using DbDataReader reader = command.ExecuteReader();
            var dataTable = new DataTable();
            //warning: Data will Cached in memory
            dataTable.Load(reader);
            return dataTable;
        }
        public void DoWithQueryDataRow(DbCommand command, string sql, object[] obj, Action<DataRow> action)
        {
            command.CommandText = sql;
            command.Parameters.Clear();
            DbParameter[] parameters = DaoUtils.ParseParameter(_dataMeta, obj);
            if (parameters.Length > 0)
            {
                command.Parameters.AddRange(parameters);
            }
            using DbDataReader reader = command.ExecuteReader();
            using var dataTable = new DataTable();
            //warning: Data will Cached in memory
            dataTable.Load(reader);
            if (dataTable.Rows.Count > 0)
            {
                foreach (DataRow row in dataTable.Rows)
                {
                    action.Invoke(row);
                }
            }
        }
        public void DoWithQueryNamed(DbCommand command, string sql, Dictionary<string, object> queryParameters, Action<IDataReader> action, bool doRead = true)
        {
            command.CommandText = sql;
            command.Parameters.Clear();
            DaoUtils.ParseParameter(_dataMeta, command, queryParameters);
            using DbDataReader reader = command.ExecuteReader();
            if (doRead)
            {
                while (reader.Read())
                {
                    action.Invoke(reader);
                }
            }
            else
                action.Invoke(reader);
        }

        public CustomQueryable<T> Query<T>() where T : BaseEntity
        {
            return new CustomQueryable<T>(this);
        }
        public DbConnection GetConnection()
        {
            return _dataMeta.GetDbConnection(_connectionStr);
        }
        public DbCommand CreateCommand(DbConnection connection, string sql)
        {
            return _dataMeta.GetDbCommand(connection, sql);
        }
        #endregion
        #region Crud
        public bool SaveEntity(DbCommand command, BaseEntity model, InsertSegment segment)
        {
            command.Parameters.Clear();
            command.Parameters.AddRange(segment.Parameters.ToArray());
            command.CommandText = segment.InsertSql;
            if (segment.Increment || segment.Sequence)
            {
                object? genId = command.ExecuteScalar();
                if (genId != null)
                {
                    segment.GenKeySetter(model, ConvertUtil.ParseByType(segment.GenKeyType, genId));
                }
                return true;
            }
            else
            {
                return command.ExecuteNonQuery() > 0;
            }
        }
        public int SaveEntities<V>(DbCommand command, List<V> models) where V : BaseEntity
        {
            int count = 0;
            foreach (V model in models)
            {
                if (SaveEntity(command, model, SqlUtils.GetInsertSegment(this, model)))
                    count++;
            }
            return count;
        }
        public bool UpdateEntity(DbCommand command, UpdateSegment segment)
        {
            LogUtils.Debug($"execute Update Sql {segment.UpdateSql}");
            command.Parameters.Clear();
            command.CommandText = segment.UpdateSql;
            command.Parameters.AddRange(segment.Parameters.ToArray());
            return command.ExecuteNonQuery() >= 1;
        }
        public int Execute(DbCommand command, string sql, DbParameter[] parameters)
        {
            command.Parameters.Clear();
            command.Parameters.AddRange(parameters);
            command.CommandText = sql;
            return command.ExecuteNonQuery();
        }
        public void GetSqlAndParameterByCondition<V>(FilterCondition condition, out StringBuilder builder, out Dictionary<string, object> queryParameter)
        {
            queryParameter = [];
            builder = new();
            builder.Append(!condition.SelectParts.IsNullOrEmpty()
                ? condition.SelectParts
                : SqlUtils.GetSelectSql(typeof(V)));

            builder.Append("where ");
            builder.Append(condition.GeneratePreparedSql(this, queryParameter, [], []));
            if (Log.IsEnabled(Serilog.Events.LogEventLevel.Debug))
            {
                Log.Debug("using Query {Query}", builder.ToString());
            }
        }

        public long InsertBatch(DbConnection connection, string schema, string tableName, List<DataSetColumnMeta> metas, IEnumerable<Dictionary<string, object>> models, CancellationToken token, int batchSize = 10000)
        {
            return GetDialect().BatchInsert(this, connection, schema, tableName, metas, models, token, batchSize);
        }
        public int BatchInsert<T>(DbConnection connection, List<T> list, int batchSize = 1000)
        {
            return GetDialect().BatchInsert(this, connection, list, batchSize);
        }
        #endregion
        #region Store Procedure
        public int ExecuteProcedure(DbCommand command, string procedureName, Dictionary<string, (Constants.ProcedureParamType, DbType, object?)> paramDict, out Dictionary<string, object?>? retDict, out IDataReader? reader)
        {
            command.CommandText = procedureName;
            command.Parameters.Clear();
            command.CommandType = CommandType.StoredProcedure;
            retDict = [];
            reader = null;
            bool containCursor = false;
            int returnEffect = 0;
            Dictionary<string, DbParameter> parameterDict = [];
            List<string> outputParameters = [];
            foreach (var entry in paramDict)
            {
                DbParameter? parameter = null;
                switch (entry.Value.Item1)
                {
                    case Constants.ProcedureParamType.IN:
                        parameter = _dataMeta.WrapParameterDefine(entry.Key, entry.Value.Item2);
                        parameter.Direction = ParameterDirection.Input;
                        if (entry.Value.Item3 == null)
                        {
                            throw new ConfigIncorrectException("input parameter must assign value");
                        }
                        parameter.Value = entry.Value.Item3;
                        break;
                    case Constants.ProcedureParamType.OUT:
                        parameter = _dataMeta.WrapParameterDefine(entry.Key, entry.Value.Item2);
                        parameter.Direction = ParameterDirection.Output;
                        outputParameters.Add(entry.Key);
                        break;
                    case Constants.ProcedureParamType.RETVAL:
                        parameter = _dataMeta.WrapParameterDefine(entry.Key, entry.Value.Item2);
                        parameter.Direction = ParameterDirection.ReturnValue;
                        outputParameters.Add(entry.Key);
                        break;
                    case Constants.ProcedureParamType.CURSOR:
                        parameter = _dataMeta.WrapProcedureCursor(entry.Key);
                        if (parameter != null)
                        {
                            parameter.Direction = ParameterDirection.Output;
                        }
                        containCursor = true;
                        break;
                }
                if (parameter != null)
                {
                    command.Parameters.Add(parameter);
                    parameterDict.TryAdd(entry.Key, parameter);
                }
            }
            command.Prepare();
            if (!containCursor)
            {
                returnEffect = command.ExecuteNonQuery();
            }
            else
            {
                reader = command.ExecuteReader();
            }
            foreach (string parama in outputParameters)
            {
                if (parameterDict.TryGetValue(parama, out DbParameter? parameter))
                    retDict.TryAdd(parama, parameter.Value);
            }
            return returnEffect;
        }
        #endregion
        public string GetConnectString()
        {
            return _connectionStr;
        }


        public string GetDbTypeStr()
        {
            return _dbTypeStr;
        }
        public Constants.DbType GetDbType()
        {
            return _dbType;
        }
        public ISqlDialect GetDialect()
        {
            return _dataMeta;
        }
        public string GetCurrentSchema()
        {
            if (!string.IsNullOrWhiteSpace(_schema))
                return _schema;
            if (_dbType == Constants.DbType.Mysql)
                return _catalog;
            return _dataMeta.GetDefaultScheam();
        }

        public DbParameter WrapParameter(string key, object value)
        {
            return _dataMeta.WrapParameter(key, value);
        }

        public void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }
        protected void Dispose(bool disposable)
        {

        }
    }
}