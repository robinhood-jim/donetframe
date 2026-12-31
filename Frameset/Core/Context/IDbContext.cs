using Frameset.Core.Annotation;
using Frameset.Core.Common;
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
using System.Linq.Expressions;
using System.Threading;

namespace Frameset.Core.Context
{
    public interface IDbContext : IDisposable
    {
        /// <summary>
        /// Save Single Entity
        /// </summary>
        /// <typeparam name="V"></typeparam>
        /// <param name="entity"></param>
        /// <returns></returns>
        bool SaveEntity<V>(V entity) where V : BaseEntity;
        /// <summary>
        /// Save more records;
        /// </summary>
        /// <typeparam name="V"></typeparam>
        /// <param name="entities"></param>
        /// <returns></returns>
        int SaveEntities<V>(List<V> entities) where V : BaseEntity;
        /// <summary>
        /// Update Entity
        /// </summary>
        /// <typeparam name="V"></typeparam>
        /// <typeparam name="P"></typeparam>
        /// <param name="entity"></param>
        /// <returns></returns>
        bool UpdateEntity<V, P>(V entity) where V : BaseEntity where P : notnull;
        /// <summary>
        /// Remove Entity by Primary keys
        /// </summary>
        /// <typeparam name="V"></typeparam>
        /// <typeparam name="P"></typeparam>
        /// <param name="pks"></param>
        /// <returns></returns>
        int RemoveEntity<V, P>(List<P> pks) where V : BaseEntity where P : notnull;

        //int RemoveLogic<V, P>(List<P> pks, string logicColumn, int status) where V : BaseEntity where P : notnull;
        /// <summary>
        /// Get by Primary key
        /// </summary>
        /// <typeparam name="V"></typeparam>
        /// <typeparam name="P"></typeparam>
        /// <param name="pk"></param>
        /// <param name="ignoreLogic"></param>
        /// <returns></returns>
        V GetById<V, P>(P pk, bool ignoreLogic = false) where V : BaseEntity where P : notnull;
        List<Dictionary<string, object>> QueryBySql(string sql, object[] values);
        /// <summary>
        /// Orm query with single Query Parameter
        /// </summary>
        /// <typeparam name="V"></typeparam>
        /// <param name="propertyName"></param>
        /// <param name="oper"></param>
        /// <param name="values"></param>
        /// <param name="orderByStr"></param>
        /// <returns></returns>
        List<V> QueryModelsByField<V>(string propertyName, Constants.SqlOperator oper, object[] values, string? orderByStr = null) where V : BaseEntity;
        int QueryByInt(string sql, List<DbParameter>? dbParameters = null);
        long QueryByLong(string sql, List<DbParameter>? dbParameters = null);
        /// <summary>
        /// Query with Mybatis like configuration
        /// </summary>
        /// <param name="nameSpace"></param>
        /// <param name="queryId"></param>
        /// <param name="queryObject"></param>
        /// <param name="inputParameters"></param>
        /// <returns></returns>
        List<object> QueryMapper(string nameSpace, string queryId, object queryObject, List<string>? inputParameters = null);
        /// <summary>
        /// Execute with Mybatis like configuration
        /// </summary>
        /// <param name="nameSpace"></param>
        /// <param name="exeId"></param>
        /// <param name="input"></param>
        /// <returns></returns>
        int ExecuteMapper(string nameSpace, string exeId, object input);
        int Execute(string sql, DbParameter[] parameters);

        PageDTO<O> QueryPage<V, O>(PageQuery query) where V : BaseEntity;
        long InsertBatch<V>(IEnumerable<V> models, CancellationToken token) where V : BaseEntity;
        /// <summary>
        /// Orm Page 
        /// </summary>
        /// <typeparam name="V"></typeparam>
        /// <param name="query"></param>
        /// <returns></returns>
        PageDTO<V> QueryModelsPage<V>(PageQuery query) where V : BaseEntity;
        /// <summary>
        /// Page with FilterCondition
        /// </summary>
        /// <typeparam name="V"></typeparam>
        /// <param name="query"></param>
        /// <param name="condition"></param>
        /// <returns></returns>
        PageDTO<V> QueryPageByCondition<V>(PageQuery? query, FilterCondition condition) where V : BaseEntity;
        /// <summary>
        /// Page with Linq
        /// </summary>
        /// <typeparam name="V"></typeparam>
        /// <param name="query"></param>
        /// <param name="linqQuery"></param>
        /// <returns></returns>
        PageDTO<V> QueryPageLinq<V>(PageQuery query, CustomQueryable<V> linqQuery) where V : notnull;
        /// <summary>
        /// For WinForm query return DataTable
        /// </summary>
        /// <param name="sql">parameter as @pos</param>
        /// <param name="objs"></param>
        /// <returns></returns>
        DataTable QueryRetDataTable(string sql, object[] objs);
        /// <summary>
        ///  For WinForm query return DataTable
        /// </summary>
        /// <param name="sql"></param>
        /// <param name="queryDict"></param>
        /// <returns></returns>
        DataTable QueryRetDataTable(string sql, Dictionary<string, object> queryDict);
        void ChangeDs(string _changeName);
        void RestoreDs();
        string GetDsName();
        /// <summary>
        /// Single Table complex Paged Query
        /// </summary>
        /// <typeparam name="V"></typeparam>
        /// <param name="condition"></param>
        /// <param name="query"></param>
        /// <returns></returns>
        List<V> QueryByCondition<V>(FilterCondition condition, PageQuery? query = null) where V : BaseEntity;
        /// <summary>
        /// For WinForm，query return DataTable for Bind
        /// </summary>
        /// <typeparam name="V"></typeparam>
        /// <param name="condition"></param>
        /// <param name="query"></param>
        /// <returns></returns>
        DataTable QueryByConditionWithTab<V>(FilterCondition condition, PageQuery? query = null) where V : BaseEntity;
        List<O> QueryByCondition<V, O>(FilterCondition condition) where V : BaseEntity;
        List<BaseEntity> QueryModelsByFieldSimple(Type entityType, string propertyName, Constants.SqlOperator oper, object[] values, string? orderByStr = null);
        List<O> QueryByFields<V, O>(QueryParameter queryParams) where V : BaseEntity;
        bool ExecuteOperation(Action<IAdoDao, DbCommand> action);
        List<O> QueryByNamedParameter<O>(string sql, Dictionary<string, object> nameParamter);
        /// <summary>
        /// Save Change Trackers
        /// </summary>
        void SaveChanges();
        int RemoveByFields<V, P>(string fieldName, Constants.SqlOperator sqlOperator, object[] values) where V : BaseEntity;
        /// <summary>
        /// 
        /// </summary>
        /// <param name="sql"></param>
        /// <param name="QueryParamter"></param>
        /// <param name="action"></param>
        /// <param name="doRead">if execute IDataReader.Reader and call function for each rows</param>
        void DoWithQueryNamed(string sql, Dictionary<string, object> QueryParamter, Action<IDataReader> action, bool doRead = true);
        /// <summary>
        /// Do action pre Query Rows
        /// </summary>
        /// <param name="sql"></param>
        /// <param name="objs"></param>
        /// <param name="action"></param>
        /// <param name="doRead">if execute IDataReader.Reader and call function for each rows</param>
        void DoWithQuery(string sql, object[] objs, Action<IDataReader> action, bool doRead = true);
        string GetContextName();
        void SetAutoCommit(bool autoCommit);
        void SetSubmitOnce(bool submitOnce);
        void ResetSubmitOnce();
        void ResetCommitStatus();
        void ManyToOne(Type subType, string fieldName, Type parentType);
        void OneToMany(Type parentType, Type subType, string fieldName, string relationColumn, CascadeType cascadeType = CascadeType.DETACH);
        IAdoDao GetDao();
        /// <summary>
        /// Linq select
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <returns></returns>
        CustomQueryable<T> Query<T>() where T : BaseEntity;
        /// <summary>
        /// Single Table Linq Update
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="conditions"></param>
        /// <param name="generateExpression"></param>
        /// <returns></returns>
        int Update<T>(Expression<Func<T, bool>> conditions, Expression<Func<T, T>> generateExpression) where T : BaseEntity;
        /// <summary>
        /// Single Table Linq Delete
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="conditions"></param>
        /// <returns></returns>
        int Delete<T>(Expression<Func<T, bool>> conditions) where T : BaseEntity;
        /// <summary>
        /// SingleTable select count
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="conditions"></param>
        /// <returns></returns>
        int Count<T>(Expression<Func<T, bool>> conditions) where T : BaseEntity;
        int DeleteLogic<T>(Expression<Func<T, bool>> condititions, string logicColumn = "Status") where T : BaseEntity;
    }
}
