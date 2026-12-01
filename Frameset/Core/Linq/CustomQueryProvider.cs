using Frameset.Core.Common;
using Frameset.Core.Context;
using Frameset.Core.Dao;
using Frameset.Core.Exceptions;
using Frameset.Core.Query;
using Frameset.Core.Utils;
using System;
using System.Collections.Generic;
using System.Data.Common;
using System.Diagnostics;
using System.Linq;
using System.Linq.Expressions;
using System.Text;

namespace Frameset.Core.Linq
{
    public class PageResult<T>
    {
        public int TotalCount
        {
            get; set;
        }
        public List<T> Results
        {
            get; set;
        } = [];
    }
    public class CustomQueryProvider : IQueryProvider
    {
        private readonly IAdoDao dao;
        public int QueryCount
        {
            get;
            internal set;
        }
        public CustomQueryProvider(IAdoDao dao)
        {
            this.dao = dao;
        }
        public IQueryable CreateQuery(Expression expression)
        {
            Type elementType = expression.Type.GetGenericArguments().First();
            bool isOrdered = typeof(IOrderedQueryable).IsAssignableFrom(expression.Type);
            Type queryableType = isOrdered
                ? typeof(CustomOrderedQueryable<>).MakeGenericType(elementType)
                : typeof(CustomQueryable<>).MakeGenericType(elementType);
            return (Activator.CreateInstance(queryableType, this, dao, expression) as IQueryable)!;
        }
        public IQueryable<TElement> CreateQuery<TElement>(Expression expression)
        {
            if (typeof(IOrderedQueryable).IsAssignableFrom(expression.Type))
            {
                return new CustomOrderedQueryable<TElement>(this, dao, expression);
            }
            return new CustomQueryable<TElement>(this, expression);
        }
        public TranslationResult Transalte(Expression expression)
        {
            var translator = new SqlExpressionVisitor(dao);
            return translator.Translate(expression);
        }

        public TResult Execute<TResult>(Expression expression)
        {
            var translator = new SqlExpressionVisitor(dao);
            TranslationResult sqlQuery = translator.Translate(expression);
            LogUtils.Debug($"execute LINQ Query:{sqlQuery.CommandText}");
            string countSql = dao.GetDialect().GenerateCountSql(sqlQuery.CommandText);
            Type returnType = typeof(TResult);
            Type itemType = returnType.IsGenericType ? returnType.GetGenericArguments().First() : returnType;
            object? ret = null;
            using DbConnection connection = dao.GetDialect().GetDbConnection(dao.GetConnectString());
            try
            {
                connection.Open();
                using DbCommand command = dao.GetDialect().GetDbCommand(connection, sqlQuery.CommandText);
                if (!sqlQuery.Pageable)
                {
                    ret = dao.QueryBySql(command, itemType, sqlQuery.CommandText, sqlQuery.Parameters);
                }
                else
                {
                    int count = dao.QueryByInt(command, countSql, sqlQuery.Parameters);
                    QueryCount = count;
                    if (sqlQuery.SkipRows > 0 && sqlQuery.SkipRows % sqlQuery.PageSize != 0)
                    {
                        throw new BaseSqlException("SkipRow is not times of PageSize!Query may not accurate!!!");
                    }
                    int pageNo = sqlQuery.SkipRows > 0 ? sqlQuery.SkipRows / sqlQuery.PageSize : 1;
                    PageQuery query = new PageQuery(sqlQuery.PageSize, pageNo, count);
                    string pageSql = dao.GetDialect().GeneratePageSql(sqlQuery.CommandText, query);
                    ret = dao.QueryBySql(command, itemType, pageSql, null);
                }
            }
            catch (Exception ex)
            {
                throw new BaseSqlException(ex.Message, ex);
            }

            Trace.Assert(ret != null);
            return (TResult)ret;

        }
        public PageResult<T> ExecuteWithCount<T>(Expression expression)
        {
            var translator = new SqlExpressionVisitor(dao);
            Type returnType = typeof(T);
            Type itemType = returnType.IsGenericType ? returnType.GetGenericArguments().First() : returnType;
            TranslationResult sqlQuery = translator.Translate(expression);
            string countSql = dao.GetDialect().GenerateCountSql(sqlQuery.CommandText);
            if (sqlQuery.Pageable)
            {
                using DbConnection connection = dao.GetDialect().GetDbConnection(dao.GetConnectString());
                try
                {
                    connection.Open();
                    using DbCommand command = dao.GetDialect().GetDbCommand(connection, countSql);
                    int count = dao.QueryByInt(command, sqlQuery.Parameters);
                    int pageNo = sqlQuery.SkipRows > 0 ? sqlQuery.SkipRows / sqlQuery.PageSize : 1;
                    PageQuery query = new PageQuery(sqlQuery.PageSize, pageNo, count);
                    string pageSql = dao.GetDialect().GeneratePageSql(sqlQuery.CommandText, query);
                    object? obj = dao.QueryBySql(command, itemType, pageSql, null);
                    return new PageResult<T>()
                    {
                        TotalCount = count,
                        Results = (List<T>)obj,
                    };
                }
                catch (Exception ex)
                {
                    throw new BaseSqlException(ex.Message, ex);
                }
            }
            throw new NotSupportedException("must query with page");
        }
        public IAdoDao GetDao()
        {
            return dao;
        }

        public object? Execute(Expression expression)
        {
            throw new NotImplementedException();
        }
    }
    public static class GeneralEntityCrudExtensions
    {
        public static PageResult<T> QueryPage<T>(this IQueryable<T> source, PageQuery query)
        {
            var pageQuery = source.Skip((query.CurrentPage - 1) * query.PageSize).Take(query.PageSize);
            if (pageQuery.Provider is CustomQueryProvider provider)
            {
                PageResult<T> result = provider.ExecuteWithCount<T>(pageQuery.Expression);
                query.Total = result.TotalCount;
                return result;
            }
            throw new NotSupportedException("Provider must be CustomQueryProvider");
        }
        public static int Update<T>(this IQueryable<T> queryable, IDbContext context, Expression<Func<T, T>> updateFuncExpr)
        {
            StringBuilder executeSql = new StringBuilder();
            if (queryable.Provider is CustomQueryProvider provider)
            {
                SqlExpressionVisitor translate = new SqlExpressionVisitor(context.GetDao());
                string updateStr = translate.TranslateSimple<T>(updateFuncExpr, out string? tableStr);
                executeSql.Append(Constants.UPDATE).Append(' ').Append(tableStr).Append(" set ");
                executeSql.Append(updateStr.AsSpan(0, updateStr.Length - 1)).Append(" WHERE ");
                string fieldStr = translate.TranslateSimple<T>(queryable.Expression, out _);
                executeSql.Append(fieldStr);
                return context.Execute(executeSql.ToString(), translate.Parameters.ToArray());
            }
            throw new NotSupportedException("Provider must be CustomQueryProvider!");
        }
        public static int Count<T>(this IQueryable<T> queryable, IDbContext context)
        {
            if (queryable.Provider is CustomQueryProvider provider)
            {
                SqlExpressionVisitor translate = new SqlExpressionVisitor(context.GetDao());
                TranslationResult result = translate.Translate(queryable.Expression);
                string countSql = context.GetDao().GetDialect().GenerateCountSql(result.CommandText);
                return context.QueryByInt(countSql, result.Parameters);
            }
            throw new NotSupportedException("Provider must be CustomQueryProvider!");
        }
        public static int Delete<T>(this IQueryable<T> querable, IDbContext context)
        {
            StringBuilder executeSql = new StringBuilder();
            if (querable.Provider is CustomQueryProvider provider)
            {
                SqlExpressionVisitor translate = new SqlExpressionVisitor(context.GetDao());
                string fieldStr = translate.TranslateSimple<T>(querable.Expression, out string? tableStr);
                executeSql.Append(Constants.DELETE).Append(" from ").Append(tableStr).Append(" WHERE ");
                executeSql.Append(fieldStr);
                return context.Execute(executeSql.ToString(), translate.Parameters.ToArray());
            }
            throw new NotSupportedException("Provider must be CustomQueryProvider!");
        }
    }
}
