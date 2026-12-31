using Frameset.Core.Common;
using Frameset.Core.Dao.Meta;
using Frameset.Core.Dao.Utils;
using Frameset.Core.Exceptions;
using Frameset.Core.Query;
using Frameset.Core.Reflect;
using Frameset.Core.Utils;
using Microsoft.IdentityModel.Tokens;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Common;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Text.Json;

namespace Frameset.Core.Dao
{
    public static class DaoUtils
    {
        internal static void AppendCondition(IAdoDao dao, string queryColumn, object queryParam, Dictionary<string, FieldContent> fieldMap, StringBuilder builder, Dictionary<string, int> duplicateMap, Dictionary<string, object> preparedMap)
        {
            if (Constants.IGNOREPARAMS.Contains(queryColumn.ToUpper()))
            {
                return;
            }
            if (string.Equals(Constants.LINK_OR, queryColumn[..2], StringComparison.OrdinalIgnoreCase) || string.Equals(Constants.LINK_AND, queryColumn[..3], StringComparison.OrdinalIgnoreCase))
            {
                string cmpOper = Constants.LINK_AND;
                if (string.Equals(Constants.LINK_OR, queryColumn[..2], StringComparison.OrdinalIgnoreCase))
                {
                    cmpOper = Constants.LINK_OR;
                }
                string? queryStr = queryParam.ToString();
                Trace.Assert(!string.IsNullOrWhiteSpace(queryStr), "");
                Dictionary<string, object>? dict = JsonSerializer.Deserialize<Dictionary<string, object>>(queryStr);
                Trace.Assert(dict != null, "");
                AppendSub(dao, builder, cmpOper, dict, fieldMap, duplicateMap, preparedMap);
            }
            else
            {

                fieldMap.TryGetValue(queryColumn, out FieldContent? content);
                if (content == null)
                {
                    throw new BaseSqlException("property " + queryColumn + " not found in Model");
                }
                Constants.SqlOperator sqloperator = Constants.SqlOperator.EQ;
                FilterCondition condition = new()
                {
                    ColumnName = content.FieldName,
                    ColumnType = content.ParamType
                };
                if (queryParam is JsonElement element)
                {
                    if (element.ValueKind == JsonValueKind.Object)
                    {
                        string? queryStr = element.GetRawText();
                        Trace.Assert(!string.IsNullOrWhiteSpace(queryStr), "");
                        Dictionary<string, object>? paramMap = JsonSerializer.Deserialize<Dictionary<string, object>>(queryStr);
                        Trace.Assert(paramMap != null, "");
                        paramMap.TryGetValue("operator", out object? operStr);
                        if (operStr != null)
                        {
                            string? cmpStr = operStr.ToString();
                            Trace.Assert(!string.IsNullOrWhiteSpace(cmpStr), "");
                            sqloperator = Constants.Parse(cmpStr);
                        }
                        if (paramMap.TryGetValue("values", out object? values))
                        {
                            condition.Values = SqlUtils.WrapParameter(content.FieldName, content.ParamType, sqloperator, values);
                        }
                    }
                }
                else
                {
                    string? queryStr = queryParam.ToString();
                    Trace.Assert(!string.IsNullOrWhiteSpace(queryStr), "");
                    condition.Values = [ConvertUtil.ParseByType(content.ParamType, queryStr)];
                }
                condition.Operator = sqloperator;

                SqlUtils.AppendPreparedSql(dao, condition, preparedMap, builder, duplicateMap, []);
            }
        }
        internal static void AppendSub(IAdoDao dao, StringBuilder builder, string linkOper, Dictionary<string, object> dict, Dictionary<string, FieldContent> fieldMap, Dictionary<string, int> duplicateMap, Dictionary<string, object> preparedMap)
        {
            builder.Append(" (");
            foreach (var entry in dict)
            {
                AppendCondition(dao, entry.Key, entry.Value, fieldMap, builder, duplicateMap, preparedMap);
                builder.Append(' ').Append(linkOper).Append(' ');
            }
            builder.Remove(builder.Length - linkOper.Length - 2, linkOper.Length + 2);
            builder.Append(')');
        }
        internal static DbParameter[] ParseParameter(ISqlDialect dataMeta, object[] obj)
        {
            if (obj.Length <= 0) return [];
            DbParameter[] paramters = new DbParameter[obj.Length];
            for (int i = 0; i < obj.Length; i++)
            {
                paramters[i] = dataMeta.WrapParameter(i, obj[i]);
            }
            return paramters;
        }
        internal static void ParseParameter(ISqlDialect dataMeta, DbCommand command, Dictionary<string, object> paramMap)
        {
            if (paramMap.IsNullOrEmpty()) return;
            command.Parameters.Clear();
            foreach (var item in paramMap)
            {
                command.Parameters.Add(dataMeta.WrapParameter(item.Key, item.Value));
            }
        }
        internal static void WrapEntity(Dictionary<string, FieldContent> map, string propName, object entity, object value)
        {
            object realValue = value;
            List<string> propList = map.Keys.ToList();
            if (HasColumn(propList, propName, out string? dbColName) && !string.IsNullOrWhiteSpace(dbColName) && map.TryGetValue(dbColName, out FieldContent? content) && !content.IsManyToOne && !content.IsOneToMany)
            {
                if (!Convert.IsDBNull(realValue))
                {
                    content.Setter(entity, ConvertUtil.ParseByType(content.ParamType, realValue));
                }
            }
        }
        internal static List<Dictionary<string, object>> SimpleQuery(DbCommand command)
        {
            List<Dictionary<string, object>> list = [];
            using (DbDataReader reader = command.ExecuteReader())
            {
                while (reader.Read())
                {
                    Dictionary<string, object> dict = [];
                    for (int col = 0; col < reader.FieldCount; col++)
                    {
                        dict[reader.GetName(col)] = reader[col];
                    }
                    list.Add(dict);
                }
            }
            return list;
        }
        internal static T WrapRow<T>(DbDataReader reader, bool ifRetMap, Dictionary<string, MethodParam>? methodMap, Func<int, string>? columnNameFunc = null)
        {
            T entity = Activator.CreateInstance<T>();
            Trace.Assert(entity != null);
            List<string> columns = [];
            for (int col = 0; col < reader.FieldCount; col++)
            {
                if (ifRetMap)
                {
                    Dictionary<string, object>? dict = entity as Dictionary<string, object>;
                    Trace.Assert(dict != null);
                    dict[reader.GetName(col)] = reader[col];
                }
                else
                {
                    Trace.Assert(methodMap != null);
                    if (columns.IsNullOrEmpty())
                        columns = methodMap.Keys.ToList();
                    string columnName = reader.GetName(col);

                    if (columnNameFunc != null)
                    {
                        columnName = columnNameFunc.Invoke(col);
                    }
                    if (HasColumn(columns, columnName, out string? propName) && !string.IsNullOrWhiteSpace(propName) && methodMap.TryGetValue(propName, out MethodParam? param))
                    {
                        if (!Convert.IsDBNull(reader[col]))
                        {
                            param.Setter(entity, ConvertUtil.ParseByType(param.ParamType, reader[col]));
                        }
                    }
                }
            }
            return entity;
        }
        internal static void AppendParameters(DbCommand command, ISqlDialect _dataMeta, Dictionary<string, object> parameterMap)
        {
            if (!parameterMap.IsNullOrEmpty())
            {
                foreach (var item in parameterMap)
                {
                    object value = item.Value;
                    if (value == null)
                    {
                        continue;
                    }
                    if (value.GetType().IsFundamentalType())
                    {
                        command.Parameters.Add(_dataMeta.WrapParameter(item.Key, item.Value));
                    }
                    else if (value.GetType().IsTypeDictionary())
                    {
                        Dictionary<string, object>? dict = value as Dictionary<string, object>;
                        Trace.Assert(dict != null, "");
                        foreach (var item1 in dict)
                        {
                            command.Parameters.Add(_dataMeta.WrapParameter(item1.Key, item1.Value));
                        }
                    }
                    else
                    {
                        command.Parameters.Add(_dataMeta.WrapParameter(item.Key, item.Value));
                    }
                }
            }
        }
        internal static bool IsAnonymousType(Type type) => type.Name.Contains("AnonymousType");
        internal static List<string> GetResultColumns(IDataReader reader)
        {
            var table = reader.GetSchemaTable();
            Trace.Assert(table != null);
            return [.. table.Rows.Cast<DataRow>().Select(row => Convert.ToString(row["ColumnName"])!)];
        }
        public static bool HasColumn(List<string> columns, string columnName, out string? dbColName)
        {
            dbColName = columns.Find(x => string.Equals(x, columnName, StringComparison.OrdinalIgnoreCase));
            return dbColName != null;
        }
        internal static List<string> GetParameters(Dictionary<string, MethodParam> dict)
        {
            return dict.Keys.ToList();
        }
        internal static T? ExecuteScalarWithType<T>(DbCommand command, List<DbParameter>? parameters = null)
        {
            try
            {
                if (parameters != null && !parameters.IsNullOrEmpty())
                {
                    command.Parameters.Clear();
                    command.Parameters.AddRange(parameters.ToArray());
                }
                object? ret = command.ExecuteScalar();
                return ret == null ? default : (T)Convert.ChangeType(ret, typeof(T));
            }
            catch (Exception ex)
            {
                throw new BaseSqlException(ex.Message, ex);
            }
        }
        internal static void WrapResult<V>(DbDataReader reader, List<V> retList, Dictionary<string, FieldContent> map, Type modelType)
        {
            while (reader.Read())
            {
                dynamic? entity = ReflectionUtils.GetNoParamCreator(modelType).Invoke();
                for (int col = 0; col < reader.FieldCount; col++)
                {
                    string propName = reader.GetName(col);
                    object value = reader[col];
                    WrapEntity(map, propName, entity, value);
                }
                retList.Add(entity);
            }
        }
        internal static string AppendSql(IAdoDao dao, Type entityType, QueryParameter queryParams, out Dictionary<string, object> preparedMap)
        {
            StringBuilder builder = new();
            char perfix = SqlUtils.GetParameterPrefix(dao);
            string? selectPart = null;
            StringBuilder newColumnsBuilder = new();
            StringBuilder havingBuiler = new();
            StringBuilder groupByBuilder = new();
            Dictionary<string, FieldContent> fieldMap = EntityReflectUtils.GetFieldsMap(entityType);
            Dictionary<string, string> propFieldMap = [];
            EntityContent entityContent = EntityReflectUtils.GetEntityInfo(entityType);
            Dictionary<string, int> duplicatedMap = [];
            StringBuilder whereBuilder = new();
            preparedMap = [];
            if (!queryParams.SelectColumns.IsNullOrEmpty())
            {
                StringBuilder originBuilder = new(Constants.SQL_SELECT);
                foreach (var columnName in queryParams.SelectColumns.Split(','))
                {
                    fieldMap.TryGetValue(columnName, out FieldContent? oContent);
                    Trace.Assert(oContent != null, "property " + columnName + " not defined in Model " + entityType.Name);
                    originBuilder.Append(oContent.FieldName).Append(Constants.SQL_AS).Append(oContent.PropertyName).Append(',');
                }
                originBuilder.Remove(originBuilder.Length - 1, 1);
                selectPart = originBuilder.ToString();
            }
            if (!queryParams.NewColumns.IsNullOrEmpty())
            {
                foreach (var newEntry in queryParams.NewColumns)
                {
                    string asColumnName = newEntry.Key;
                    string? entryValue = newEntry.Value.ToString();
                    Trace.Assert(!string.IsNullOrWhiteSpace(entryValue), "");
                    List<string>? columns = JsonSerializer.Deserialize<List<string>>(entryValue);
                    Trace.Assert(columns != null);
                    StringBuilder arithBuilder = new();
                    bool containFunc = false;
                    foreach (var selPart in columns)
                    {
                        if (Constants.SQLFUNCTIONS.Contains(selPart.ToUpper()))
                        {
                            containFunc = true;
                            arithBuilder.Append(selPart).Append('(');
                        }
                        else
                        {
                            fieldMap.TryGetValue(selPart, out FieldContent? fieldContent);
                            arithBuilder.Append(fieldContent != null ? fieldContent.FieldName : selPart);
                        }
                    }
                    if (containFunc)
                    {
                        arithBuilder.Append(')');
                    }
                    newColumnsBuilder.Append(arithBuilder).Append(Constants.SQL_AS).Append(asColumnName);
                    propFieldMap.TryAdd(asColumnName, arithBuilder.ToString());
                }
            }
            if (!queryParams.GroupBy.IsNullOrEmpty())
            {
                foreach (var columnName in queryParams.GroupBy.Split(','))
                {
                    fieldMap.TryGetValue(columnName, out FieldContent? oContent);
                    Trace.Assert(oContent != null, "property " + columnName + " not defined in Model " + entityType.Name);
                    groupByBuilder.Append(oContent.FieldName).Append(',');
                }
            }
            if (!queryParams.Having.IsNullOrEmpty())
            {
                foreach (var havingEntry in queryParams.Having)
                {
                    string columnName = havingEntry.Key;
                    propFieldMap.TryGetValue(columnName, out string? funcStr);
                    Trace.Assert(!funcStr.IsNullOrEmpty(), "having column alias not defined!");
                    if (havingEntry.Value is JsonElement)
                    {
                        string? havingEntryValue = havingEntry.Value.ToString();
                        Trace.Assert(!string.IsNullOrWhiteSpace(havingEntryValue));
                        Dictionary<string, object>? dict1 = JsonSerializer.Deserialize<Dictionary<string, object>>(havingEntryValue);
                        Trace.Assert(dict1 != null);
                        if (dict1.TryGetValue("operator", out object? operObj))
                        {
                            string? operStr = operObj.ToString();
                            Trace.Assert(!string.IsNullOrWhiteSpace(operStr));
                            Constants.SqlOperator compareOper = Constants.Parse(operStr);
                            double cmpValue = Convert.ToDouble(dict1["values"].ToString());

                            havingBuiler.Append(funcStr).Append(Constants.OperatorValue(compareOper)).Append(perfix).Append(columnName).Append(Constants.SQL_AND);
                            preparedMap.TryAdd(columnName, cmpValue);
                        }
                    }
                    else
                    {
                        havingBuiler.Append(funcStr).Append('=').Append(perfix).Append(columnName).Append(Constants.SQL_AND);
                        preparedMap.TryAdd(columnName, Convert.ToDouble(havingEntry.Value.ToString()));
                    }
                }
            }
            string orderByStr = queryParams.OrderBy;

            foreach (var entry in queryParams.Parameters)
            {
                AppendCondition(dao, entry.Key, entry.Value, fieldMap, whereBuilder, duplicatedMap, preparedMap);
                if (whereBuilder.Length > 0)
                {
                    whereBuilder.Append(Constants.SQL_AND);
                }
            }
            if (selectPart.IsNullOrEmpty())
            {
                builder.Append(SqlUtils.GetSelectSql(entityType)).Append(Constants.SQL_WHERE);
            }
            else
            {
                builder.Append(selectPart);
                if (newColumnsBuilder.Length > 0)
                {
                    builder.Append(',').Append(newColumnsBuilder);
                }
                builder.Append(" FROM ").Append(entityContent.GetTableName()).Append(Constants.SQL_WHERE);
            }
            whereBuilder.Remove(whereBuilder.Length - Constants.SQL_AND.Length, Constants.SQL_AND.Length);
            builder.Append(whereBuilder);
            if (groupByBuilder.Length > 0)
            {
                groupByBuilder.Remove(groupByBuilder.Length - 1, 1);
                builder.Append(Constants.SQL_GROUPBY).Append(groupByBuilder);
            }
            if (havingBuiler.Length > 0)
            {
                havingBuiler.Remove(havingBuiler.Length - Constants.SQL_AND.Length, Constants.SQL_AND.Length);
                builder.Append(Constants.SQL_HAVING).Append(havingBuiler);
            }
            if (!orderByStr.IsNullOrEmpty())
            {
                builder.Append(Constants.SQL_ORDERBY).Append(orderByStr);
            }
            LogUtils.Debug($"query Sql={builder}");
            string querySql = builder.ToString();
            builder.Clear();
            newColumnsBuilder.Clear();
            havingBuiler.Clear();
            groupByBuilder.Clear();
            whereBuilder.Clear();
            duplicatedMap.Clear();
            propFieldMap.Clear();
            return querySql;
        }
        internal static object WrapWithMethodDict(Type targetType, DbDataReader reader, Dictionary<string, MethodParam> methodDict, List<string> columns, Func<string>? columnNameFunc = null)
        {
            object? instance = ReflectionUtils.GetNoParamCreator(targetType).Invoke();
            Trace.Assert(instance != null);
            foreach (var prop in methodDict)
            {
                string columnName = prop.Key;
                if (columnNameFunc != null)
                {
                    columnName = columnNameFunc.Invoke();
                }

                if (!HasColumn(columns, columnName, out string? dbColName) ||
                    string.IsNullOrWhiteSpace(dbColName)) continue;
                var val = reader[dbColName];
                if (val != DBNull.Value)
                {
                    prop.Value.Setter(instance, ConvertUtil.ParseByType(prop.Value.PropertyInfo.PropertyType, val));
                }
            }
            return instance;
        }
        internal static DbDataReader QueryRetReaderByCondition(IAdoDao dao, DbCommand command, FilterCondition condition, StringBuilder builder, Dictionary<string, object> queryParameter, PageQuery? query = null)
        {
            string querySql = builder.ToString();
            ParseParameter(dao.GetDialect(), command, queryParameter);
            if (query != null)
            {
                querySql = dao.GetDialect().GeneratePageSql(querySql, query);
                string countSql = dao.GetDialect().GenerateCountSql(querySql);
                command.CommandText = countSql;
                int count = dao.QueryByInt(command);
                query.Total = count;
            }
            command.CommandText = querySql;
            return command.ExecuteReader();
        }

    }
}
