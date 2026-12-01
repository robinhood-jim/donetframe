using Frameset.Core.Annotation;
using Frameset.Core.Common;
using Frameset.Core.Dao;
using Frameset.Core.Dao.Handler;
using Frameset.Core.Dao.Utils;
using Frameset.Core.Exceptions;
using Frameset.Core.Linq;
using Frameset.Core.Mapper;
using Frameset.Core.Mapper.Segment;
using Frameset.Core.Model;
using Frameset.Core.Query;
using Frameset.Core.Query.Dto;
using Frameset.Core.Reflect;
using Frameset.Core.Repo;
using Frameset.Core.Utils;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Common;
using System.Diagnostics;
using System.Linq.Expressions;
using System.Text;
using System.Threading;

namespace Frameset.Core.Context
{
    public abstract class AbstractDbContext : IDbContext
    {
        internal readonly Dictionary<Type, Tuple<EntityContent, List<FieldContent>>> _entityMap = [];
        internal readonly Dictionary<Type, Dictionary<string, FieldContent>> _fieldContentMap = [];
        internal readonly Dictionary<Type, List<Type>> _subTypeMap = [];
        internal readonly Dictionary<Type, FieldContent> _entityPkMap = [];
        protected string _dsName = null!;
        protected ThreadLocal<string>? _temporaryDsName = null;
        protected ThreadLocal<bool>? _autoCommitStatus = null;
        protected ThreadLocal<bool>? _submitOnceStatus = null;
        protected IAdoDao dao = null!;
        protected IMetaObjectHandler? metaObjectHandler = null!;
        public string ContextName
        {
            get; set;
        } = DbContextFactory.CONTEXTDEFAULTNAME;

        public bool ExecuteOperation(Action<IAdoDao, DbCommand> action)
        {
            IUnitofWork unitofWork = GetUnitofWork();
            GetConnectionAndTransaction(unitofWork, out DbConnection connection, out DbTransaction transaction);
            try
            {
                using DbCommand command = GetDao().GetDialect().GetDbCommand(connection);
                command.Transaction = transaction;
                action.Invoke(GetDao(), command);
                if (IsAutoCommit())
                {
                    unitofWork.Commit();
                }
                return true;
            }
            catch (Exception ex)
            {
                Rollback(unitofWork);
                throw new BaseSqlException(ex.Message, ex);
            }

        }
        public int ExecuteMapper(string nameSpace, string exeId, object input)
        {
            AbstractSegment segment = SqlMapperConfigure.GetExecuteSegment(nameSpace, exeId);
            if (segment != null)
            {
                Trace.Assert(!segment.GetType().Equals(typeof(SqlSelectSegment)), "must not select part");
                Trace.Assert(segment.GetType().IsSubclassOf(typeof(CompositeSegment)), "must be composite part");
                IUnitofWork? unitofWork = GetUnitofWork();
                GetConnectionAndTransaction(unitofWork, out DbConnection connection, out DbTransaction transaction);

                RepositoryHelper.ExecuteMapperBefore(GetDao(), segment, nameSpace, input, out StringBuilder builder, out Dictionary<string, object> paramMap, out bool retMap, out bool returnInsert, out string generateKey, out Dictionary<string, MethodParam>? methodMap);
                if (!retMap)
                {
                    ResultMap? map = SqlMapperConfigure.GetResultMap(nameSpace, ((CompositeSegment)segment).ResultMap);
                    Trace.Assert(map != null && map.ModelType != null);
                    methodMap = AnnotationUtils.ReflectObject(map.ModelType);
                }
                int ret = 0;
                try
                {
                    using DbCommand command = GetDao().GetDialect().GetDbCommand(connection, builder.ToString(), transaction);

                    foreach (var item in paramMap)
                    {
                        command.Parameters.Add(GetDao().GetDialect().WrapParameter("@" + item.Key, item.Value));
                    }
                    if (returnInsert)
                    {
                        object? genId = command.ExecuteScalar();
                        if (genId != null && methodMap != null)
                        {
                            if (!retMap)
                            {
                                if (methodMap.TryGetValue(generateKey, out MethodParam? param))
                                {
                                    param.Setter(input, ConvertUtil.ParseByType(methodMap[generateKey].ParamType, genId));
                                }
                            }
                            else
                            {
                                paramMap.TryAdd(generateKey, ConvertUtil.ParseByType(methodMap[generateKey].ParamType, genId));
                            }
                        }
                        ret = 1;
                    }
                    else
                    {
                        ret = command.ExecuteNonQuery();
                    }
                    if (IsAutoCommit())
                    {
                        unitofWork.Commit();
                    }
                }
                catch (Exception ex)
                {
                    Rollback(unitofWork);
                    throw new BaseSqlException(ex.Message, ex);
                }

                return ret;
            }
            throw new ConfigMissingException("id " + exeId + " does not found in namespace " + nameSpace);
        }

        public List<dynamic> QueryMapper(string nameSpace, string queryId, object queryObject, List<string>? inputParameters = null)
        {
            AbstractSegment segment = SqlMapperConfigure.GetExecuteSegment(nameSpace, queryId);
            if (segment != null)
            {
                Trace.Assert(segment.GetType().Equals(typeof(SqlSelectSegment)), "");
                SqlSelectSegment sqlsegment = (SqlSelectSegment)segment;
                Dictionary<string, object> paramMap = [];

                if (queryObject.GetType().IsTypeDictionary())
                {
                    paramMap = (Dictionary<string, object>)queryObject;
                }
                else
                {
                    ConvertUtil.ToDict(queryObject, paramMap);
                }
                if (inputParameters != null && !inputParameters.IsNullOrEmpty())
                {
                    foreach (string parameter in inputParameters)
                    {
                        paramMap.TryAdd(parameter, null!);
                    }
                }
                string executeSql = segment.ReturnSqlPart(paramMap);
                LogUtils.Debug($"QueryMapper: {executeSql}");
                using (DbConnection connection = GetDao().GetDialect().GetDbConnection(GetDao().GetConnectString()))
                {
                    connection.Open();
                    using (DbCommand command = GetDao().GetDialect().GetDbCommand(connection, executeSql))
                    {
                        return GetDao().QueryMapper(sqlsegment, paramMap, nameSpace, command);
                    }
                }
            }
            throw new ConfigMissingException("id " + queryId + " does not found in namespace " + nameSpace);
        }
        public CustomQueryable<T> Query<T>() where T : BaseEntity
        {
            return new CustomQueryable<T>(dao);
        }
        internal BaseEntity GetByIdSimple(Type entityType, object pk, bool ignoreLogic = false)
        {
            CheckTypeExists(entityType);
            if (!_entityPkMap.TryGetValue(entityType, out FieldContent? pkColumn))
            {
                throw new BaseSqlException("pk column not found in Model " + entityType.Name);
            }
            _entityMap.TryGetValue(entityType, out Tuple<EntityContent, List<FieldContent>>? tuple);
            Tuple<string, List<object>> selectSqlTuple = SqlUtils.GetSelectByIdSql(GetDao(), entityType, pkColumn, pk, ignoreLogic);
            List<Dictionary<string, object>> list = QueryBySql(selectSqlTuple.Item1, selectSqlTuple.Item2.ToArray());
            object? entity = Activator.CreateInstance(entityType);
            Trace.Assert(tuple != null && entity != null);
            CrudUtils.ConstructEntity(list, tuple, entity);
            BaseEntity? baseEntity = entity as BaseEntity;
            Trace.Assert(baseEntity != null, "");
            return baseEntity;
        }
        protected V GetByIdSimple<V, P>(P pk, bool ignoreLogic = false) where V : BaseEntity where P : notnull
        {
            Type entityType = typeof(V);
            CheckTypeExists(entityType);
            if (!_entityPkMap.TryGetValue(entityType, out FieldContent? pkColumn))
            {
                throw new BaseSqlException("pk column not found in Model " + entityType.Name);
            }
            _entityMap.TryGetValue(entityType, out Tuple<EntityContent, List<FieldContent>>? tuple);
            Tuple<string, List<object>> selectSqlTuple = SqlUtils.GetSelectByIdSql(GetDao(), entityType, pkColumn, pk, ignoreLogic);
            List<Dictionary<string, object>> list = QueryBySql(selectSqlTuple.Item1, [.. selectSqlTuple.Item2]);
            V entity = Activator.CreateInstance<V>();
            if (tuple == null || list.IsNullOrEmpty())
            {
                throw new ServiceException("id not found");
            }
            CrudUtils.ConstructEntity(list, tuple, entity);
            return entity;
        }

        internal List<V> QueryModelsByFieldSimple<V>(string propertyName, Constants.SqlOperator oper, object[] values, string? orderByStr = null) where V : BaseEntity
        {
            Type entityType = typeof(V);
            CheckTypeExists(entityType);
            List<FieldContent> fields = EntityReflectUtils.GetFieldsContent(entityType);
            if (!fields.IsNullOrEmpty())
            {
                Tuple<StringBuilder, List<DbParameter>> tuple = RepositoryHelper.QueryModelByFieldBefore(entityType, GetDao(), fields, propertyName, oper, values, orderByStr);
                using (DbConnection connection = GetDao().GetDialect().GetDbConnection(GetDao().GetConnectString()))
                {
                    connection.Open();
                    using (DbCommand command = GetDao().GetDialect().GetDbCommand(connection, tuple.Item1.ToString()))
                    {
                        return GetDao().QueryModelsBySql<V>(command, tuple.Item2);
                    }
                }
            }
            return [];
        }
        public List<BaseEntity> QueryModelsByFieldSimple(Type entityType, string propertyName, Constants.SqlOperator oper, object[] values, string? orderByStr = null)
        {
            CheckTypeExists(entityType);
            List<FieldContent> fields = EntityReflectUtils.GetFieldsContent(entityType);
            if (!fields.IsNullOrEmpty())
            {
                Tuple<StringBuilder, List<DbParameter>> tuple = RepositoryHelper.QueryModelByFieldBefore(entityType, GetDao(), fields, propertyName, oper, values, orderByStr);
                using (DbConnection connection = GetDao().GetDialect().GetDbConnection(GetDao().GetConnectString()))
                {
                    connection.Open();
                    using (DbCommand command = GetDao().GetDialect().GetDbCommand(connection, tuple.Item1.ToString()))
                    {
                        return GetDao().QueryModelsBySql(entityType, command, tuple.Item2);
                    }
                }
            }
            return [];
        }

        internal void CheckTypeExists(Type entityType)
        {
            if (!_entityMap.TryGetValue(entityType, out _))
            {
                throw new BaseSqlException("entityType " + entityType.Name + " not register in Context!");
            }
            Trace.Assert(entityType.IsSubclassOf(typeof(BaseEntity)), "Type must sub class of BaseEntity");
        }
        public void RestoreDs()
        {
            _temporaryDsName?.Dispose();
        }
        public void ChangeDs(string _dsName)
        {
            IAdoDao selectDao = DAOFactory.GetAdoDao(_dsName);
            if (selectDao == null)
            {
                throw new BaseSqlException("dsName " + _dsName + " not registered!");
            }
            _temporaryDsName = new ThreadLocal<string>(() => _dsName);
            string? value = _temporaryDsName.Value;
        }


        public string GetDsName()
        {
            if (_temporaryDsName != null && _temporaryDsName.IsValueCreated)
            {
                string? retDsName = _temporaryDsName.Value;
                Trace.Assert(!string.IsNullOrWhiteSpace(retDsName));
                return retDsName;
            }
            else
            {
                return _dsName;
            }
        }
        public IAdoDao GetDao()
        {
            if (_temporaryDsName != null && _temporaryDsName.IsValueCreated)
            {
                string? retDsName = _temporaryDsName.Value;
                Trace.Assert(!string.IsNullOrWhiteSpace(retDsName));
                IAdoDao tempDao = DAOFactory.GetAdoDao(retDsName);
                if (tempDao == null)
                {
                    throw new BaseSqlException("dsName " + _dsName + " not registered!");
                }
                return tempDao;
            }
            return dao;
        }
        public void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }
        protected virtual void Dispose(bool disposable)
        {
            if (!disposable) return;
            if (_temporaryDsName != null)
            {
                _temporaryDsName.Dispose();
            }
            _entityMap.Clear();
            _entityPkMap.Clear();
            _fieldContentMap.Clear();

            _subTypeMap.Clear();
            return;
        }
        public string GetContextName()
        {
            return ContextName;
        }
        public void ResetCommitStatus()
        {
            _autoCommitStatus?.Dispose();
            _autoCommitStatus = null;
        }
        public void SetAutoCommit(bool autoCommit)
        {
            _autoCommitStatus = new ThreadLocal<bool>(() => autoCommit);
            bool bval = _autoCommitStatus.Value;
        }

        public void ResetSubmitOnce()
        {
            _submitOnceStatus?.Dispose();
            _submitOnceStatus = null;
        }
        public void SetSubmitOnce(bool submitOnce)
        {
            _submitOnceStatus = new ThreadLocal<bool>(() => submitOnce);
            bool bval = _submitOnceStatus.Value;

        }
        protected bool IsAutoCommit()
        {
            if (_autoCommitStatus is { IsValueCreated: true })
            {
                return _autoCommitStatus.Value;
            }
            return true;
        }
        protected bool IsSubmitOnce()
        {
            if (_submitOnceStatus is { IsValueCreated: true })
            {
                return _submitOnceStatus.Value;
            }
            return false;
        }

        internal int IncrementExecute(int effectRow, bool executeOK)
        {
            if (executeOK)
            {
                return effectRow + 1;
            }
            return effectRow;
        }
        public void DoWithQueryNamed(string sql, Dictionary<string, object> _queryParamter, Action<IDataReader> action, bool doRead = true)
        {
            using (DbConnection connection = GetDao().GetDialect().GetDbConnection(GetDao().GetConnectString()))
            {
                connection.Open();
                using DbCommand command = GetDao().GetDialect().GetDbCommand(connection);
                GetDao().DoWithQueryNamed(command, sql, _queryParamter, action, doRead);
            }
        }
        public void DoWithQuery(string sql, object[] objs, Action<IDataReader> action, bool doRead = true)
        {
            using (DbConnection connection = GetDao().GetDialect().GetDbConnection(GetDao().GetConnectString()))
            {
                connection.Open();
                using DbCommand command = GetDao().GetDialect().GetDbCommand(connection);
                GetDao().DoWithQuery(command, sql, objs, action, doRead);
            }
        }
        public DataTable QueryRetDataTable(string sql, object[] objs)
        {
            using (DbConnection connection = GetDao().GetDialect().GetDbConnection(GetDao().GetConnectString()))
            {
                connection.Open();
                using DbCommand command = GetDao().GetDialect().GetDbCommand(connection);
                return GetDao().QueryRetDataTable(command, sql, objs);
            }
        }
        public DataTable QueryRetDataTable(string sql, Dictionary<string, object> queryDict)
        {
            using (DbConnection connection = GetDao().GetDialect().GetDbConnection(GetDao().GetConnectString()))
            {
                connection.Open();
                using DbCommand command = GetDao().GetDialect().GetDbCommand(connection);
                return GetDao().QueryRetDataTable(command, sql, queryDict);
            }
        }

        public List<Dictionary<string, object>> QueryBySql(string sql, object[] values)
        {
            IAdoDao queryDao = GetDao();
            using (DbConnection connection = GetDao().GetDialect().GetDbConnection(GetDao().GetConnectString()))
            {
                connection.Open();
                using (DbCommand command = GetDao().GetDialect().GetDbCommand(connection, sql))
                {
                    return queryDao.QueryBySql(command, values);
                }
            }
        }
        public int Execute(string sql, DbParameter[] parameters)
        {
            IUnitofWork unitofWork = GetUnitofWork();
            bool autoCommit = IsAutoCommit();
            GetConnectionAndTransaction(unitofWork, out DbConnection connection, out DbTransaction transaction);
            int returnVal = -1;
            LogUtils.Debug($"Execute Sql {sql}");
            try
            {
                using DbCommand command = GetDao().GetDialect().GetDbCommand(connection, sql, transaction);
                returnVal = GetDao().Execute(command, sql, parameters);
                if (autoCommit)
                {
                    unitofWork.Commit();
                }
            }
            catch (Exception ex)
            {
                Rollback(unitofWork);
                throw new NotSupportedException(ex.Message);
            }

            return returnVal;
        }
        public int QueryByInt(string sql, List<DbParameter>? dbParameters = null)
        {
            IAdoDao queryDao = GetDao();
            using (DbConnection connection = GetDao().GetDialect().GetDbConnection(GetDao().GetConnectString()))
            {
                connection.Open();
                using (DbCommand command = GetDao().GetDialect().GetDbCommand(connection, sql))
                {
                    return queryDao.QueryByInt(command, dbParameters);
                }
            }
        }
        public long QueryByLong(string sql, List<DbParameter>? dbParameters = null)
        {
            IAdoDao queryDao = GetDao();
            using (DbConnection connection = GetDao().GetDialect().GetDbConnection(GetDao().GetConnectString()))
            {
                connection.Open();
                using (DbCommand command = GetDao().GetDialect().GetDbCommand(connection, sql))
                {
                    return queryDao.QueryByLong(command, dbParameters);
                }
            }
        }
        protected IMetaObjectHandler? GetObjectHandler()
        {
            return metaObjectHandler ?? RegServiceContext.GetBean<IMetaObjectHandler>();
        }
        protected IUnitofWork GetUnitofWork()
        {
            CheckThreadTransaction(out IUnitofWork? unitofWork);
            Trace.Assert(unitofWork != null);
            return unitofWork;
        }
        protected void Commit(IUnitofWork unitofWork, DbConnection connection, DbTransaction transaction)
        {
            try
            {
                unitofWork.Commit();
            }
            catch (Exception ex)
            {
                throw new BaseSqlException(ex.Message, ex);
            }
        }

        public abstract V GetById<V, P>(P pk, bool ignoreLogic = false) where V : BaseEntity where P : notnull;

        public abstract long InsertBatch<V>(IEnumerable<V> models, CancellationToken token) where V : BaseEntity;

        public abstract List<V> QueryByCondition<V>(FilterCondition condition, PageQuery? query = null) where V : BaseEntity;
        public abstract DataTable QueryByConditionWithTab<V>(FilterCondition condition, PageQuery? query = null) where V : BaseEntity;
        public abstract List<O> QueryByCondition<V, O>(FilterCondition condition) where V : BaseEntity;

        public abstract List<O> QueryByFields<V, O>(QueryParameter queryParams) where V : BaseEntity;

        public abstract List<O> QueryByNamedParameter<O>(string sql, Dictionary<string, object> nameParamter);

        public abstract List<V> QueryModelsByField<V>(string propertyName, Constants.SqlOperator oper, object[] values, string? orderByStr = null) where V : BaseEntity;

        public abstract PageDTO<V> QueryModelsPage<V>(PageQuery query) where V : BaseEntity;
        public abstract PageDTO<V> QueryPageByCondition<V>(PageQuery? query, FilterCondition condition) where V : BaseEntity;
        public abstract PageDTO<O> QueryPage<V, O>(PageQuery query) where V : BaseEntity;

        public abstract int RemoveByFields<V, P>(string fieldName, Constants.SqlOperator sqlOperator, object[] values) where V : BaseEntity;

        public abstract int RemoveEntity<V, P>(List<P> pks) where V : BaseEntity where P : notnull;

        //public abstract int RemoveLogic<V, P>(List<P> pks, string logicColumn, int status) where V : BaseEntity where P : notnull;
        public abstract void SaveChanges();

        public abstract bool SaveEntity<V>(V entity) where V : BaseEntity;
        public abstract bool UpdateEntity<V, P>(V entity) where V : BaseEntity where P : notnull;
        public abstract void ManyToOne(Type subType, string fieldName, Type parentType);
        public abstract void OneToMany(Type parentType, Type subType, string fieldName, string relationColumn, CascadeType cascadeType = CascadeType.DETACH);
        public abstract int Update<T>(Expression<Func<T, bool>> conditions, Expression<Func<T, T>> generateExpression) where T : BaseEntity;
        public abstract int Delete<T>(Expression<Func<T, bool>> conditions) where T : BaseEntity;
        public abstract int Count<T>(Expression<Func<T, bool>> conditions) where T : BaseEntity;
        public abstract int SaveEntities<V>(List<V> entities) where V : BaseEntity;
        public abstract int DeleteLogic<T>(Expression<Func<T, bool>> condititions, string logicColumn = "Status") where T : BaseEntity;
        public abstract PageDTO<V> QueryPageLinq<V>(PageQuery query, CustomQueryable<V>? linqQuery) where V : notnull;
        protected void CheckOpen(DbConnection connection)
        {
            if (connection.State != ConnectionState.Open)
            {
                connection.Open();
            }
        }
        protected void CheckThreadTransaction(out IUnitofWork? unitofWork)
        {
            IHttpContextAccessor? accessor = RegServiceContext.GetBean(typeof(IHttpContextAccessor)) as IHttpContextAccessor;
            if (accessor != null)
            {
                unitofWork = accessor.HttpContext.RequestServices.GetRequiredService<IUnitofWork>();
                unitofWork.SetAdoDao(GetDao());
                unitofWork.BeginTransaction();
            }
            else if (IsAutoCommit())
            {
                unitofWork = new UnitofWork(GetDao());
                unitofWork.BeginTransaction();
            }
            else
                throw new ConfigIncorrectException("need IHttpContextAccessor injected!");
        }
        protected void Rollback(IUnitofWork unitofWork)
        {
            unitofWork.Rollback();

        }

        protected void GetConnectionAndTransaction(IUnitofWork unitofWork, out DbConnection connection, out DbTransaction transaction)
        {
            transaction = unitofWork.BeginTransaction();
            connection = unitofWork.GetConnection();
            Trace.Assert(connection != null);
            CheckOpen(connection);
            Trace.Assert(transaction != null);
        }
        protected void CheckUnitWorkState(IUnitofWork unitofWork)
        {
            CheckOpen(unitofWork.GetConnection());
        }
    }
}
