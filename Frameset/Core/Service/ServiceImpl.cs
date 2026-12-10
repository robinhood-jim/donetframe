using Frameset.Core.Common;
using Frameset.Core.Context;
using Frameset.Core.Dao;
using Frameset.Core.Dao.Utils;
using Frameset.Core.Linq;
using Frameset.Core.Model;
using Frameset.Core.Query;
using Frameset.Core.Query.Dto;
using Frameset.Core.Utils;
using Microsoft.IdentityModel.Tokens;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Common;
using System.Diagnostics;
using System.Linq;
using System.Threading;

namespace Frameset.Core.Service
{
    public class ServiceImpl<V, P> : IDisposable, IService<V, P> where V : BaseEntity where P : notnull
    {
        internal string dsName = "core";
        protected readonly IDbContext dbContext;
        public ServiceImpl(string dsName = "core")
        {
            this.dsName = dsName;
            dbContext = DbContextFactory.GetContext(dsName);
        }

        public bool SaveEntity(V entity)
        {
            Trace.Assert(entity != null, "");
            return dbContext.SaveEntity<V>(entity);
        }
        public bool UpdateEntity(V entity)
        {
            Trace.Assert(entity != null, "");
            return dbContext.UpdateEntity<V, P>(entity);
        }
        public List<V> QueryModeslByField(string fieldName, Constants.SqlOperator sqlOperator, object[] values)
        {
            return dbContext.QueryModelsByField<V>(fieldName, sqlOperator, values);
        }
        public List<Dictionary<string, object>> QueryBySql(string sql, object[] values)
        {
            return dbContext.QueryBySql(sql, values);
        }
        public V GetById(P id)
        {
            return dbContext.GetById<V, P>(id);
        }

        public int RemoveEntity(List<P> ids)
        {
            return dbContext.RemoveEntity<V, P>(ids);
        }
        public List<dynamic> QueryMapper(string nameSpace, string queryId, object queryObject, List<string>? inputParameters = null)
        {
            return dbContext.QueryMapper(nameSpace, queryId, queryObject, inputParameters);
        }
        public int ExecuteMapper(string nameSpace, string queryId, object queryObject)
        {
            return dbContext.ExecuteMapper(nameSpace, queryId, queryObject);
        }
        public PageDTO<O> QueryPage<O>(PageQuery query)
        {
            return dbContext.QueryPage<V, O>(query);
        }
        public PageDTO<V> QueryModelsPage(PageQuery query)
        {
            return dbContext.QueryModelsPage<V>(query);
        }
        public PageDTO<O> QueryPageLinq<O>(PageQuery query, CustomQueryable<O> linqQuery) where O : notnull
        {
            return dbContext.QueryPageLinq(query, linqQuery);
        }
        public List<V> QueryByCondition(FilterCondition condition, PageQuery? query = null)
        {
            return dbContext.QueryByCondition<V>(condition, query);
        }
        public DataTable QueryByConditionWithTab(FilterCondition condition, PageQuery? query = null)
        {
            return dbContext.QueryByConditionWithTab<V>(condition, query);
        }
        public List<O> QueryByCondition<O>(FilterCondition condition)
        {
            return dbContext.QueryByCondition<V, O>(condition);
        }
        public long InsertBatch(IEnumerable<V> models, CancellationToken token)
        {
            return dbContext.InsertBatch<V>(models, token);
        }
        public void DoWithQueryNamed(string sql, Dictionary<string, object> QueryParamter, Action<IDataReader> action)
        {
            dbContext.DoWithQueryNamed(sql, QueryParamter, action);
        }
        public int Execute(string sql, DbParameter[] parameters)
        {
            return dbContext.Execute(sql, parameters);
        }
        public void ChangeDs(string dsName)
        {
            dbContext.ChangeDs(dsName);
        }
        public void RestoreDs()
        {
            dbContext.RestoreDs();
        }
        public string GetDsName()
        {
            return dbContext.GetDsName();
        }
        public int RemoveByFields(string fieldName, Constants.SqlOperator sqlOperator, object[] values)
        {
            return dbContext.RemoveByFields<V, P>(fieldName, sqlOperator, values);
        }
        public void SetAutoCommit(bool autoCommit)
        {
            dbContext.SetAutoCommit(autoCommit);
        }
        public void ResetCommitStatus()
        {
            dbContext.ResetCommitStatus();
        }
        public IAdoDao GetDao()
        {
            return dbContext.GetDao();
        }
        public CustomQueryable<V> Query()
        {
            return new CustomQueryable<V>(dbContext.GetDao());
        }
        public int SaveBatch(List<V> lists)
        {
            return dbContext.SaveEntities(lists);
        }
        public List<O> QueryByFields<O>(QueryParameter queryParameter)
        {
            return dbContext.QueryByFields<V, O>(queryParameter);
        }
        public PageDTO<O> QueryPageByCondition<O>(PageQuery? query, FilterCondition condition, Func<V, O>? constructFun = null) where O : notnull
        {
            Type voType = typeof(O);
            PageDTO<V> vos = dbContext.QueryPageByCondition<V>(query, condition);
            return new PageDTO<O>(vos.Total, vos.Limit, query!.CurrentPage, vos.Results.Select(x =>
                {
                    O? obj = constructFun != null ? constructFun.Invoke(x) : Activator.CreateInstance<O>();
                    if (constructFun == null)
                    {
                        BeanUtils.CopyProperties(x, obj);
                    }
                    return obj;
                }).ToList());

        }
        public bool DeleteAndAddByUpdate<V1, T>(List<T> origins, List<T> news, Func<List<T>, bool> deleteFunc, Func<T, V1> constructFunc) where V1 : BaseEntity where T : notnull
        {
            if (!origins.IsNullOrEmpty())
            {
                if (news.IsNullOrEmpty())
                {
                    return false;
                }
                List<T> deletes = origins.Except(news).ToList();
                List<T> adds = news.Except(origins).ToList();
                bool executeOk = false;
                if (!deletes.IsNullOrEmpty())
                {
                    executeOk = deleteFunc.Invoke(deletes);
                }
                if (executeOk && adds.IsNullOrEmpty())
                {
                    List<V1> lists = [];
                    foreach (T id in adds)
                    {
                        lists.Add(constructFunc.Invoke(id));
                    }
                    return dbContext.SaveEntities(lists) > 0;
                }
                return false;
            }
            else
            {
                List<V1> lists = [];
                foreach (T id in news)
                {
                    lists.Add(constructFunc.Invoke(id));
                }
                return dbContext.SaveEntities(lists) > 0;
            }
        }
        public IDbContext GetContext()
        {
            return dbContext;
        }
        protected void PageRecords(IQueryable<V> queryable, PageQuery query)
        {
            queryable.Skip((query.CurrentPage - 1) * query.PageSize).Take(query.PageSize);
        }

        public void Dispose()
        {
            Dispose(true);
        }
        protected void Dispose(bool disposable)
        {

        }


    }
}
