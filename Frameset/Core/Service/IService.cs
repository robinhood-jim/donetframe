using Frameset.Core.Common;
using Frameset.Core.Context;
using Frameset.Core.Dao;
using Frameset.Core.Dao.Utils;
using Frameset.Core.Linq;
using Frameset.Core.Model;
using Frameset.Core.Query;
using Frameset.Core.Query.Dto;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Common;
using System.Threading;

namespace Frameset.Core.Service
{
    /// <summary>
    /// Service Common Interface
    /// </summary>
    /// <typeparam name="V"></typeparam>
    /// <typeparam name="P"></typeparam>
    public interface IService<V, P> where V : BaseEntity where P : notnull
    {
        bool SaveEntity(V entity);
        bool UpdateEntity(V entity);
        List<V> QueryModeslByField(string fieldName, Constants.SqlOperator sqlOperator, object[] values);
        List<Dictionary<string, object>> QueryBySql(string sql, object[] values);
        V GetById(P id);
        int RemoveEntity(List<P> ids);
        List<dynamic> QueryMapper(string nameSpace, string queryId, object queryObject, List<string>? inputParameters = null);
        int ExecuteMapper(string nameSpace, string queryId, object queryObject);
        PageDTO<O> QueryPage<O>(PageQuery query);
        PageDTO<V> QueryModelsPage(PageQuery query);
        PageDTO<O> QueryPageLinq<O>(PageQuery query, CustomQueryable<O>? linqQuery) where O : notnull;
        PageDTO<O> QueryPageByCondition<O>(PageQuery? query, FilterCondition condition, Func<V, O>? constructFun = null) where O : notnull;
        List<V> QueryByCondition(FilterCondition condition, PageQuery? query = null);
        DataTable QueryByConditionWithTab(FilterCondition condition, PageQuery? query = null);
        List<O> QueryByCondition<O>(FilterCondition condition);
        List<O> QueryByFields<O>(QueryParameter queryParameter);
        int RemoveByFields(string fieldName, Constants.SqlOperator sqlOperator, object[] values);
        long InsertBatch(IEnumerable<V> models, CancellationToken token);
        void DoWithQueryNamed(string sql, Dictionary<string, object> QueryParamter, Action<IDataReader> action);
        /// <summary>
        /// Update ManyToMany realtion table to remove and add with differences
        /// </summary>
        /// <typeparam name="V1">model Type</typeparam>
        /// <typeparam name="T">id type</typeparam>
        /// <param name="origins">origin ids </param>
        /// <param name="news">new ids </param>
        /// <param name="deleteFunc"> delete function </param>
        /// <param name="constructFunc">construct new model function </param>
        /// <returns></returns>
        bool DeleteAndAddByUpdate<V1, T>(List<T> origins, List<T> news, Func<List<T>, bool> deleteFunc, Func<T, V1> constructFunc) where V1 : BaseEntity where T : notnull;
        void ChangeDs(string dsName);
        void RestoreDs();
        string GetDsName();
        void SetAutoCommit(bool autoCommit);
        void ResetCommitStatus();
        int Execute(string sql, DbParameter[] parameters);
        IAdoDao GetDao();
        CustomQueryable<V> Query();
        IDbContext GetContext();
    }
}
