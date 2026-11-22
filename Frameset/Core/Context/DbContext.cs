using Frameset.Core.Annotation;
using Frameset.Core.Common;
using Frameset.Core.Dao;
using Frameset.Core.Dao.Handler;
using Frameset.Core.Dao.Utils;
using Frameset.Core.Exceptions;
using Frameset.Core.Linq;
using Frameset.Core.Query;
using Frameset.Core.Query.Dto;
using Frameset.Core.Repo;
using Frameset.Core.Utils;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;
using Serilog;
using Serilog.Events;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;
using System.Data.Common;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading;

namespace Frameset.Core.Context
{
    public partial class DbContext : AbstractDbContext
    {

        public DbContext(string defaultDs = "core", bool autoScan = true)
        {
            _dsName = defaultDs;
            ContextName = defaultDs;
            if (autoScan)
            {
                List<Type> types = ClassUtils.ScanTypesWithAttribute(typeof(MappingEntityAttribute), (t) =>
                {
                    return (t.GetCustomAttributes(typeof(MappingEntityAttribute), false).Length > 0 && (t.GetCustomAttribute(typeof(MappingEntityAttribute)) as MappingEntityAttribute)!.DsName.Equals(ContextName)) || t.GetCustomAttributes(typeof(TableAttribute), false).Length > 0;
                });
                CrudUtils.RegisterExists(this, types.ToArray());
            }
            dao = DAOFactory.GetAdoDao(defaultDs);
        }
        public void RegisterModels(Type[] models)
        {
            CrudUtils.RegisterExists(this, models);
        }

        public override bool SaveEntity<V>(V entity)
        {
            IMetaObjectHandler? handler = GetObjectHandler();
            if (handler != null)
            {
                Dictionary<string, FieldContent> fieldDict = EntityReflectUtils.GetFieldsMap(typeof(V));
                handler.InsertFill(new MetaObject(entity, fieldDict));
            }
            if (!IsSubmitOnce())
            {
                IUnitofWork unitofWork = GetUnitofWork();
                CheckUnitWorkState(unitofWork);
                InsertSegment segment = SqlUtils.GetInsertSegment(GetDao(), entity);
                return RepositoryHelper.ExecuteInUnitOfWork(unitofWork, GetDao(), IsAutoCommit(), segment.InsertSql, entity, (command, v) => CrudUtils.DoInsert(this, GetDao(), command, segment, v)) > 0;
            }
            else
            {
                GetCurrentUpdateEntry().Insert(entity);
                return true;
            }
        }
        public override int SaveEntities<V>(List<V> entities)
        {
            if (!entities.IsNullOrEmpty())
            {
                Dictionary<string, FieldContent> fieldDict = EntityReflectUtils.GetFieldsMap(typeof(V));
                IMetaObjectHandler? handler = GetObjectHandler();

                if (!IsSubmitOnce())
                {
                    IUnitofWork unitofWork = GetUnitofWork();
                    CheckUnitWorkState(unitofWork);

                    return RepositoryHelper.ExecuteInUnitOfWork(unitofWork, GetDao(), IsAutoCommit(), entities, (command, v) =>
                    {
                        if (handler != null)
                        {
                            handler.InsertFill(new MetaObject(v, fieldDict));
                        }
                        InsertSegment segment = SqlUtils.GetInsertSegment(GetDao(), v);
                        command.CommandText = segment.InsertSql;
                        command.Parameters.Clear();
                        return CrudUtils.DoInsert(this, GetDao(), command, segment, v);
                    });
                }
                else
                {
                    entities.ForEach(e => GetCurrentUpdateEntry().Insert(e));
                    return entities.Count;
                }
            }
            return -1;
        }

        public override bool UpdateEntity<V, P>(V entity)
        {
            Type entityType = typeof(V);
            CheckTypeExists(entityType);
            if (!_entityPkMap.TryGetValue(typeof(V), out FieldContent? pkColumn))
            {
                throw new BaseSqlException("pk column not found in Model " + typeof(V).Name);
            }
            object? pkObj = pkColumn.PropertyInfo.GetValue(entity);
            Trace.Assert(pkObj != null);
            P pk = (P)pkObj;

            V origin = GetById<V, P>(pk);
            Trace.Assert(origin != null, "id not found in entity");
            IMetaObjectHandler? handler = GetObjectHandler();
            if (handler != null)
            {
                Dictionary<string, FieldContent> fieldDict = EntityReflectUtils.GetFieldsMap(entityType);
                handler.InsertFill(new MetaObject(entity, fieldDict));
            }

            if (!IsSubmitOnce())
            {
                IUnitofWork unitofWork = GetUnitofWork();
                CheckUnitWorkState(unitofWork);
                UpdateSegment segment = SqlUtils.GetUpdateSegment(GetDao(), origin, entity);
                if (segment.UpdateRequired)
                {
                    return RepositoryHelper.ExecuteInUnitOfWork(unitofWork, GetDao(), IsAutoCommit(), segment.UpdateSql, entity, (command, v) => CrudUtils.DoUpdate(this, GetDao(), command, segment, entity) > 0);
                }
                return false;
            }
            else
            {
                GetCurrentUpdateEntry().Update(origin, entity);
                return true;
            }
        }
        public override int RemoveEntity<V, P>(List<P> pks)
        {
            Type entityType = typeof(V);
            CheckTypeExists(entityType);
            if (!pks.IsNullOrEmpty())
            {
                if (!IsSubmitOnce())
                {
                    IUnitofWork unitofWork = GetUnitofWork();
                    CheckUnitWorkState(unitofWork);
                    return RepositoryHelper.ExecuteInUnitOfWork(unitofWork, GetDao(), IsAutoCommit(), "", Activator.CreateInstance<V>(), (command, v) => CrudUtils.DoDelete(GetDao(), command, entityType, pks.Cast<object>().ToList()));
                }
                GetCurrentUpdateEntry().Delete<V, P>(pks);
                return pks.Count;
            }
            return -1;
        }
        public override int RemoveByFields<V, P>(string fieldName, Constants.SqlOperator sqlOperator, object[] values)
        {
            Type entityType = typeof(V);
            CheckTypeExists(entityType);
            if (IsAutoCommit())
            {
                Tuple<string, List<DbParameter>> tuple =
                        SqlUtils.GetRemoveCondition(GetDao(), entityType, fieldName, sqlOperator, values);
                V obj = Activator.CreateInstance<V>();
                return RepositoryHelper.ExecuteInTransaction(GetDao(), tuple.Item1, obj,
                        (command, v) => GetDao().Execute(command, tuple.Item1, tuple.Item2.ToArray()));
            }
            List<V> list = QueryModelsByField<V>(fieldName, sqlOperator, values);
            FieldContent pkColumn = EntityReflectUtils.GetPrimaryKey(entityType);
            List<object?> pkList = list.Select(x => pkColumn.Getter(x)).ToList();
            if (!IsSubmitOnce())
            {
                IUnitofWork unitofWork = GetUnitofWork();
                CheckUnitWorkState(unitofWork);
                return RepositoryHelper.ExecuteInUnitOfWork(unitofWork, GetDao(), IsAutoCommit(), "", Activator.CreateInstance<V>(), (command, _) => CrudUtils.DoDelete(GetDao(), command, entityType, pkList.Cast<object>().ToList()));
            }
            GetCurrentUpdateEntry().Delete<V, P>([.. pkList.Cast<P>()]);
            return pkList.Count;
        }
        /*public override int RemoveLogic<V, P>(List<P> pks, string logicColumn, int status)
        {
            Type entityType = typeof(V);
            CheckTypeExists(entityType);
            _entityMap.TryGetValue(entityType, out Tuple<EntityContent, List<FieldContent>>? tuple);
            if (!_entityPkMap.TryGetValue(typeof(V), out FieldContent? pkColumn))
            {
                throw new BaseSqlException("pk column not found in Model " + typeof(V).Name);
            }
            Trace.Assert(tuple != null);
            if (!pks.IsNullOrEmpty())
            {
                StringBuilder builder = new StringBuilder("update ").Append(SqlUtils.GetTableWithSchema(tuple.Item1)).Append(" set ").Append(logicColumn).Append('=').Append(status).Append(" where ").Append(pkColumn.FieldName).Append(" in (");

                StringBuilder idsBuilder = new();
                DbParameter[] parameters = new DbParameter[pks.Count];
                for (int i = 0; i < pks.Count; i++)
                {
                    string paramName = "@" + (i + 1).ToString();
                    idsBuilder.Append(paramName).Append(',');
                    parameters[i] = GetDao().GetDialect().WrapParameter(i + 1, pks[i]);
                }
                string removeSql = builder.Append(idsBuilder.ToString().AsSpan(0, idsBuilder.Length - 1)).ToString();
                if (IsAutoCommit())
                {
                    V obj = Activator.CreateInstance<V>();
                    return RepositoryHelper.ExecuteInTransaction(GetDao(), removeSql, obj, (command, _) => GetDao().Execute(command, removeSql, parameters));
                }
                GetCurrentUpdateEntry().DeleteLogic<V, P>(pks, logicColumn, status);
                return pks.Count;
            }
            return -1;
        }*/

        public override V GetById<V, P>(P pk, bool ignoreLogic = false)
        {
            Type entityType = typeof(V);
            V entity = GetByIdSimple<V, P>(pk, ignoreLogic);
            if (_entityMap.TryGetValue(entityType, out Tuple<EntityContent, List<FieldContent>>? tuple))
            {
                CrudUtils.WrapSubEntity<V>(this, typeof(V), [entity], tuple.Item2);
                return entity;
            }
            throw new NotSupportedException();
        }
        public override long InsertBatch<V>(IEnumerable<V> models, CancellationToken token)
        {
            Type entityType = typeof(V);

            CheckTypeExists(entityType);

            using (DbConnection connection = GetDao().GetDialect().GetDbConnection(GetDao().GetConnectString()))
            {
                connection.Open();
                try
                {
                    return GetDao().GetDialect().BatchInsert(GetDao(), connection, models, token);
                }
                catch (Exception ex)
                {
                    throw new BaseSqlException(ex.Message, ex);
                }
            }
        }
        public int BatchInsert<T>(List<T> list, int batchSize = 1000)
        {
            Type entityType = typeof(T);
            CheckTypeExists(entityType);
            using DbConnection connection = GetDao().GetDialect().GetDbConnection(GetDao().GetConnectString());
            try
            {
                return GetDao().GetDialect().BatchInsert(GetDao(), connection, list, batchSize);
            }
            catch (Exception ex)
            {
                throw new BaseSqlException(ex.Message, ex);
            }
        }
        public override List<V> QueryByCondition<V>(FilterCondition condition, PageQuery? query = null)
        {
            Type entityType = typeof(V);
            CheckTypeExists(entityType);
            using (DbConnection connection = GetDao().GetDialect().GetDbConnection(GetDao().GetConnectString()))
            {
                connection.Open();
                using (DbCommand command = GetDao().GetDialect().GetDbCommand(connection, ""))
                {
                    List<V> retList = GetDao().QueryByCondition<V>(command, condition, query);
                    if (!retList.IsNullOrEmpty())
                    {
                        if (_entityMap.TryGetValue(entityType, out Tuple<EntityContent, List<FieldContent>>? tuple))
                        {
                            CrudUtils.WrapSubEntity(this, typeof(V), retList, tuple.Item2);
                        }
                    }
                    return retList;
                }
            }
        }

        public override List<O> QueryByCondition<V, O>(FilterCondition condition)
        {
            Type entityType = typeof(V);
            CheckTypeExists(entityType);
            using (DbConnection connection = GetDao().GetDialect().GetDbConnection(GetDao().GetConnectString()))
            {
                connection.Open();
                using (DbCommand command = GetDao().GetDialect().GetDbCommand(connection, ""))
                {
                    return GetDao().QueryByCondition<O>(command, condition);
                }
            }
        }
        public override List<O> QueryByFields<V, O>(QueryParameter queryParams)
        {
            Type entityType = typeof(V);
            CheckTypeExists(entityType);
            using (DbConnection connection = GetDao().GetDialect().GetDbConnection(GetDao().GetConnectString()))
            {
                connection.Open();
                using (DbCommand command = GetDao().GetDialect().GetDbCommand(connection, ""))
                {
                    return GetDao().QueryByFields<O>(entityType, command, queryParams);
                }
            }
        }
        public override List<O> QueryByNamedParameter<O>(string sql, Dictionary<string, object> nameParamter)
        {
            using (DbConnection connection = GetDao().GetDialect().GetDbConnection(GetDao().GetConnectString()))
            {
                connection.Open();
                using (DbCommand command = GetDao().GetDialect().GetDbCommand(connection, sql))
                {
                    return GetDao().QueryByNamedParameter<O>(command, nameParamter);
                }
            }
        }
        public override List<V> QueryModelsByField<V>(string propertyName, Constants.SqlOperator oper, object[] values, string? orderByStr = null)
        {
            Type entityType = typeof(V);
            List<V> retList = QueryModelsByFieldSimple<V>(propertyName, oper, values, orderByStr);
            if (!retList.IsNullOrEmpty())
            {
                _entityMap.TryGetValue(entityType, out Tuple<EntityContent, List<FieldContent>>? tuple);
                Trace.Assert(tuple != null, "");
                CrudUtils.WrapSubEntity(this, typeof(V), retList, tuple.Item2);
            }
            return retList;
        }

        public override PageDTO<V> QueryModelsPage<V>(PageQuery query)
        {
            Type entityType = typeof(V);
            CheckTypeExists(entityType);
            Dictionary<string, FieldContent> fieldMap = EntityReflectUtils.GetFieldsMap(entityType);
            List<DbParameter> dbParameters = [];
            StringBuilder builder = new StringBuilder(SqlUtils.GetSelectSql(entityType));
            if (!query.Parameters.IsNullOrEmpty())
            {
                builder.Append(" WHERE ");
            }
            RepositoryHelper.GetQueryParam(GetDao(), query, fieldMap, dbParameters, builder);
            string querySql = GetDao().GetDialect().GeneratePageSql(builder.ToString(), query);
            string countSql = GetDao().GetDialect().GenerateCountSql(builder.ToString());

            using (DbConnection connection = GetDao().GetDialect().GetDbConnection(GetDao().GetConnectString()))
            {
                connection.Open();
                using (DbCommand command = GetDao().GetDialect().GetDbCommand(connection, countSql))
                {

                    long totalCount = GetDao().QueryByLong(command, dbParameters);
                    command.CommandText = querySql;
                    List<V> list = GetDao().QueryModelsBySql<V>(command, dbParameters);
                    if (!list.IsNullOrEmpty() &&
                        _entityMap.TryGetValue(entityType, out Tuple<EntityContent, List<FieldContent>>? tuple))
                    {
                        CrudUtils.WrapSubEntity(this, typeof(V), list, tuple.Item2);
                    }
                    PageDTO<V> ret = new PageDTO<V>(totalCount, query.PageSize, query.CurrentPage, list);
                    return ret;
                }
            }
        }

        public override PageDTO<O> QueryPage<V, O>(PageQuery query)
        {
            Type entityType = typeof(V);
            CheckTypeExists(entityType);
            using (DbConnection connection = GetDao().GetDialect().GetDbConnection(GetDao().GetConnectString()))
            {
                connection.Open();
                using (DbCommand command = GetDao().GetDialect().GetDbCommand(connection))
                {
                    return GetDao().QueryPage<O>(command, query);
                }
            }
        }
        public override PageDTO<V> QueryPageByCondition<V>(PageQuery? query, FilterCondition condition)
        {
            GetDao().GetSqlAndParameterByCondition<V>(condition, out StringBuilder builder,
                out Dictionary<string, object> queryParameter);

            return CrudUtils.QueryPage<V>(GetDao(), query, builder.ToString(), (command) => ParseParameter(command, queryParameter));
        }
        public override PageDTO<V> QueryPageLinq<V>(PageQuery query, CustomQueryable<V>? linqQuery)
        {
            Trace.Assert(linqQuery != null);
            TranslationResult result = linqQuery.Translate();
            return CrudUtils.QueryPage<V>(GetDao(), query, result.CommandText, (command) => command.Parameters.AddRange(result.Parameters.ToArray()));
        }

        public override void ManyToOne(Type subType, string fieldName, Type parentType)
        {
            CrudUtils.RegisterExists(this, [subType, parentType]);
            if (_entityMap.TryGetValue(subType, out Tuple<EntityContent, List<FieldContent>>? tuple) && _fieldContentMap.TryGetValue(subType, out Dictionary<string, FieldContent>? dict))
            {
                tuple.Item1.ParentEntitys.Add(parentType);
                if (dict.TryGetValue(fieldName, out FieldContent? fieldContent))
                {
                    fieldContent.IsManyToOne = true;
                    fieldContent.ParentEntity = parentType;
                }
                else
                {
                    throw new BaseSqlException("fieldName not defined in SubModel " + subType.Name);
                }
            }
        }
        public override void OneToMany(Type parentType, Type subType, string fieldName, string relationColumn, CascadeType cascadeType = CascadeType.DETACH)
        {
            CrudUtils.RegisterExists(this, [subType, parentType]);
            if (_entityMap.TryGetValue(subType, out Tuple<EntityContent, List<FieldContent>>? tuple) && _fieldContentMap.TryGetValue(subType, out Dictionary<string, FieldContent>? dict))
            {
                tuple.Item1.ParentEntitys.Add(parentType);
                if (dict.TryGetValue(fieldName, out FieldContent? fieldContent))
                {
                    fieldContent.IsManyToOne = true;
                    fieldContent.ParentEntity = parentType;
                    fieldContent.Cascade = cascadeType;
                    if (EntityReflectUtils.GetRelationMap().TryGetValue(parentType, out Dictionary<Type, string>? childMap))
                    {
                        childMap.TryAdd(subType, relationColumn);
                    }
                    else
                    {
                        EntityReflectUtils.GetRelationMap().TryAdd(parentType, new() { { subType, relationColumn } });
                    }
                }
                else
                {
                    throw new BaseSqlException("fieldName not defined in SubModel " + subType.Name);
                }
            }
        }
        public override void SaveChanges()
        {
            IUnitofWork? unitofWork;
            if (!IsSubmitOnce())
            {
                unitofWork = RegServiceContext.GetBean<IUnitofWork>();
                if (!IsAutoCommit())
                {
                    unitofWork?.Commit();
                    return;
                }
                throw new NotSupportedException("SaveChanges must call with not AutoCommit");
            }
            unitofWork = GetUnitofWork();
            CheckUnitWorkState(unitofWork);
            try
            {
                UpdateEntry entry = GetCurrentUpdateEntry();
                if (!entry.EffectEntrys.IsNullOrEmpty())
                {
                    DbConnection connection = unitofWork.GetConnection();
                    using DbCommand command = GetDao().GetDialect().GetDbCommand(connection);
                    command.Transaction = unitofWork.BeginTransaction();
                    int takeAffect = 0;
                    foreach (EffectEntry entry1 in entry.EffectEntrys)
                    {
                        takeAffect += CrudUtils.TakeAction(this, GetDao(), command, entry1);
                    }
                    unitofWork.Commit();

                    if (Log.IsEnabled(LogEventLevel.Debug))
                    {
                        Log.Debug("Save changes Effect row {EffectRow}", takeAffect);
                    }
                    entry.EffectEntrys.Clear();
                }
                else
                {
                    //unitofWork.Commit();
                    Log.Error("no operation contained! Save Change does no effect!");
                }
            }
            catch (Exception ex)
            {
                unitofWork.Rollback();
                throw new BaseSqlException(ex.Message, ex);
            }
            finally
            {
                unitofWork.Dispose();
            }
        }

        private UpdateEntry GetCurrentUpdateEntry()
        {
            IHttpContextAccessor accessor = RegServiceContext.GetBean<IHttpContextAccessor>();
            return accessor.HttpContext.RequestServices.GetRequiredService<UpdateEntry>();
        }

        void ParseParameter(DbCommand command, Dictionary<string, object> paramMap)
        {
            if (!paramMap.IsNullOrEmpty())
            {
                foreach (var item in paramMap)
                {
                    command.Parameters.Add(GetDao().GetDialect().WrapParameter(item.Key, item.Value));
                }
            }
        }
        protected override void Dispose(bool isDisposed)
        {
            if (isDisposed)
            {
                base.Dispose(isDisposed);
                _entityMap.Clear();
                _entityPkMap.Clear();
                //_requestChanges.Clear();
                //_timer?.Dispose();
                _fieldContentMap.Clear();
                _temporaryDsName?.Dispose();
                _autoCommitStatus?.Dispose();
                _submitOnceStatus?.Dispose();
            }
        }
    }
}
