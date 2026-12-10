using Frameset.Core.Common;
using Frameset.Core.Context;
using Frameset.Core.Dao;
using Frameset.Core.Dao.Utils;
using Frameset.Core.Exceptions;
using Frameset.Core.Mapper;
using Frameset.Core.Mapper.Segment;
using Frameset.Core.Model;
using Frameset.Core.Query;
using Frameset.Core.Reflect;
using Microsoft.IdentityModel.Tokens;
using System;
using System.Collections.Generic;
using System.Data.Common;
using System.Diagnostics;
using System.Linq;
using System.Text;

namespace Frameset.Core.Repo
{
    public static class RepositoryHelper
    {
        public static void GetQueryParam(IAdoDao dao, PageQuery query, Dictionary<string, FieldContent> fieldMap, List<DbParameter> dbParameters, StringBuilder builder)
        {
            int currentParamCount = 0;
            List<string> columns = fieldMap.Keys.ToList();
            foreach (var item in query.Parameters)
            {
                string key = item.Key;

                if (DaoUtils.HasColumn(columns, key, out string? dbColumn) && !string.IsNullOrWhiteSpace(dbColumn) && fieldMap.TryGetValue(dbColumn, out FieldContent? fieldContent) && fieldContent != null && item.Value != null)
                {
                    string? str = item.Value.ToString();
                    Constants.SqlOperator oper = Constants.SqlOperator.EQ;

                    List<object> values = [];
                    if (string.IsNullOrWhiteSpace(str))
                    {
                        continue;
                    }
                    if (fieldContent.IsStringType())
                    {
                        if (str.Contains('%'))
                        {
                            if (str.StartsWith('%'))
                            {
                                oper = Constants.SqlOperator.LLIKE;
                            }
                            else if (str.EndsWith('%'))
                            {
                                oper = Constants.SqlOperator.RLIKE;
                            }
                            else
                            {
                                oper = Constants.SqlOperator.LIKE;
                            }
                            values.Add(str);
                        }
                    }
                    else if (str.Contains('|'))
                    {
                        string[] sep = str.Split('|');
                        oper = Constants.Parse(sep[0]);
                        values.Add(sep[1]);
                    }
                    else
                    {
                        values.Add(str);
                    }
                    List<DbParameter> parameters = ParameterHelper.AddQueryParam(dao, fieldContent, builder, currentParamCount, out int addCount, oper, values.ToArray());
                    if (!parameters.IsNullOrEmpty())
                    {
                        dbParameters.AddRange(parameters);
                        builder.Append(" AND ");
                    }
                    currentParamCount += addCount;
                }
            }
            if (builder.ToString().EndsWith(" AND "))
            {
                builder.Remove(builder.Length - 5, 5);
            }
            if (!string.IsNullOrWhiteSpace(query.Order))
            {
                builder.Append(" ORDER BY ").Append(query.Order);
            }
            else if (!string.IsNullOrWhiteSpace(query.OrderField))
            {
                fieldMap.TryGetValue(query.OrderField, out FieldContent? fieldContent);
                if (fieldContent == null)
                {
                    throw new OperationFailedException($"orderField {query.OrderField} not in table!");
                }
                builder.Append(" ORDER BY ").Append(fieldContent.FieldName).Append(query.OrderAsc ? " ASC" : " DESC");
            }
        }
        public static void ExecuteMapperBefore(IAdoDao dao, AbstractSegment segment, string nameSpace, object input, out StringBuilder builder,
            out Dictionary<string, object> paramMap, out bool retMap, out bool returnInsert, out string generateKey, out Dictionary<string, MethodParam>? methodMap)
        {
            paramMap = new Dictionary<string, object>();
            CompositeSegment csegment = (CompositeSegment)segment;
            string rsMap = csegment.Parametertype;
            Type? retType;
            if (!csegment.Parametertype.IsNullOrEmpty())
            {
                ConvertUtil.ToDict(input, paramMap);
            }
            else if (input.GetType().Equals(typeof(Dictionary<string, object>)))
            {
                paramMap = (Dictionary<string, object>)input;
            }

            ResultMap? map = SqlMapperConfigure.GetResultMap(nameSpace, rsMap);
            retType = map != null ? map.ModelType : null;

            methodMap = null;
            retMap = false;
            returnInsert = false;
            generateKey = string.Empty;
            if (retType == null && string.Equals(rsMap, "Map", StringComparison.OrdinalIgnoreCase))
            {
                retMap = true;
            }
            else
            {
                Trace.Assert(retType != null);
                methodMap = AnnotationUtils.ReflectObject(retType);
            }

            builder = new(segment.ReturnSqlPart(paramMap));

            if (csegment.GetType().Equals(typeof(SqlInsertSegment)))
            {
                SqlInsertSegment insertSegment = (SqlInsertSegment)segment;

                if (insertSegment.UseGenerateKey)
                {
                    builder.Append(dao.GetDialect().AppendKeyHolder());
                    returnInsert = true;
                }
                else if (!insertSegment.SequenceName.IsNullOrEmpty())
                {
                    builder.Append(dao.GetDialect().AppendSequence(insertSegment.SequenceName));
                    returnInsert = true;
                }
                generateKey = insertSegment.KeyProperty;

            }
            Trace.Assert(!paramMap.IsNullOrEmpty(), "all property is null");
        }
        public static int ExecuteInTransaction(IAdoDao dao, Func<DbCommand, int> function)
        {
            using DbConnection connection = dao.GetDialect().GetDbConnection(dao.GetConnectString());
            connection.Open();
            DbTransaction transaction = connection.BeginTransaction();
            using DbCommand command = dao.GetDialect().GetDbCommand(connection);
            try
            {
                command.Transaction = transaction;
                int ret = function.Invoke(command);
                transaction.Commit();
                return ret;
            }
            catch (Exception ex)
            {
                transaction.Rollback();
                throw new BaseSqlException(ex.Message, ex);
            }
            finally
            {
                transaction.Dispose();
            }
        }
        public static int ExecuteInTransaction(IAdoDao dao, string sql, Func<DbCommand, int> func)
        {
            using (DbConnection connection = dao.GetDialect().GetDbConnection(dao.GetConnectString()))
            {
                connection.Open();
                using DbTransaction transaction = connection.BeginTransaction();
                using DbCommand command = dao.GetDialect().GetDbCommand(connection, sql);
                try
                {
                    command.Transaction = transaction;
                    int ret = func.Invoke(command);
                    transaction.Commit();
                    return ret;
                }
                catch (Exception ex)
                {
                    transaction.Rollback();
                    throw new BaseSqlException(ex.Message, ex);
                }
                finally
                {
                    transaction.Dispose();
                }
            }
        }
        public static Tuple<StringBuilder, List<DbParameter>> QueryModelByFieldBefore(Type entityType, IAdoDao dao, List<FieldContent> fields, string propertyName, Constants.SqlOperator oper, object[] values, string? orderByStr = null)
        {
            char perfix = SqlUtils.GetParameterPrefix(dao);
            List<FieldContent> contents = fields.Where(x =>
                string.Equals(x.PropertyName, propertyName, StringComparison.OrdinalIgnoreCase)).ToList();
            FieldContent? fielContent = contents.Count > 0 ? contents[0] : null;
            if (fielContent == null)
            {
                List<FieldContent> contents1 = fields.Where(x =>
                    string.Equals(x.FieldName, propertyName, StringComparison.OrdinalIgnoreCase)).ToList();
                if (contents1.IsNullOrEmpty())
                {
                    fielContent = contents1[0];
                }
            }
            if (fielContent == null)
            {
                throw new BaseSqlException("propertyName " + propertyName + " not found in Model");
            }
            StringBuilder builder = new StringBuilder(SqlUtils.GetSelectSql(entityType)).Append(" WHERE ");

            List<DbParameter> parameters = ParameterHelper.AddQueryParam(dao, fielContent, builder, 0, out int endPos, oper, values);
            TableLogicColumn? logicColumn = EntityReflectUtils.GetLogicColumnAndValue(dao, entityType);
            //add logicColumn in query
            if (logicColumn != null && !propertyName.Equals(logicColumn.FieldName))
            {
                builder.Append(" and ").Append(logicColumn.FieldName).Append($"={perfix}").Append(parameters.Count);
                parameters.Add(dao.GetDialect().WrapParameter(parameters.Count, logicColumn.ValidValue));
            }
            if (!string.IsNullOrWhiteSpace(orderByStr))
            {
                builder.Append(" order by ").Append(orderByStr);
            }
            return Tuple.Create(builder, parameters);
        }

        public static T ExecuteInTransaction<V, T>(IAdoDao dao, string sql, V entity, Func<DbCommand, V, T> func) where V : BaseEntity
        {
            using (DbConnection connection = dao.GetDialect().GetDbConnection(dao.GetConnectString()))
            {
                connection.Open();
                using DbTransaction transaction = connection.BeginTransaction();
                try
                {
                    using DbCommand command = dao.GetDialect().GetDbCommand(connection, sql, transaction);
                    T ret = func.Invoke(command, entity);
                    transaction.Commit();
                    return ret;
                }
                catch (Exception ex)
                {
                    transaction.Rollback();
                    throw new BaseSqlException(ex.Message, ex);
                }
                finally
                {
                    transaction.Dispose();
                }
            }
        }
        public static T ExecuteInUnitOfWork<V, T>(IUnitofWork unitofWork, IAdoDao dao, bool autoCommit, string sql, V entity, Func<DbCommand, V, T> func) where V : BaseEntity
        {
            DbConnection connection = unitofWork.GetConnection();
            {
                DbTransaction transaction = unitofWork.BeginTransaction();
                try
                {
                    using DbCommand command = dao.GetDialect().GetDbCommand(connection, sql, transaction);
                    T ret = func.Invoke(command, entity);
                    if (autoCommit)
                    {
                        unitofWork.Commit();
                    }
                    return ret;
                }
                catch (Exception ex)
                {
                    unitofWork.Rollback();
                    throw new BaseSqlException(ex.Message, ex);
                }
            }
        }

        public static int ExecuteInUnitOfWork<V>(IUnitofWork unitofWork, IAdoDao dao, bool autoCommit, List<V> entities, Func<DbCommand, V, int> func) where V : BaseEntity
        {
            DbConnection connection = unitofWork.GetConnection();
            {
                DbTransaction transaction = unitofWork.BeginTransaction();
                try
                {
                    using DbCommand command = dao.GetDialect().GetDbCommand(connection, string.Empty, transaction);
                    int count = 0;
                    foreach (V entity in entities)
                    {
                        count += func.Invoke(command, entity);
                    }
                    if (autoCommit)
                    {
                        unitofWork.Commit();
                    }
                    return count;
                }
                catch (Exception ex)
                {
                    unitofWork.Rollback();
                    throw new BaseSqlException(ex.Message, ex);
                }

            }
        }

        public static int ExecuteInTransaction(IAdoDao dao, Func<DbConnection, DbTransaction, int> func)
        {
            using (DbConnection connection = dao.GetDialect().GetDbConnection(dao.GetConnectString()))
            {
                connection.Open();
                using DbTransaction transaction = connection.BeginTransaction();
                try
                {
                    int ret = func.Invoke(connection, transaction);
                    transaction.Commit();
                    return ret;
                }
                catch (Exception ex)
                {
                    transaction.Rollback();
                    throw new BaseSqlException(ex.Message, ex);
                }
                finally
                {
                    transaction.Dispose();
                }
            }
        }
    }

}
