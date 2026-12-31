using Frameset.Core.Common;
using Frameset.Core.Exceptions;
using Frameset.Core.Model;
using Frameset.Core.Repo;
using Frameset.Core.Utils;
using Microsoft.IdentityModel.Tokens;
using System;
using System.Collections.Generic;
using System.Data.Common;
using System.Diagnostics;
using System.Linq;
using System.Text;

namespace Frameset.Core.Dao.Utils
{
    public static class SqlUtils
    {
        public static InsertSegment GetInsertSegment(IAdoDao dao, BaseEntity vo)
        {
            int pos = 1;
            char perfix = GetParameterPrefix(dao);
            List<FieldContent> fields = EntityReflectUtils.GetFieldsContent(vo.GetType());
            EntityContent entityContent = EntityReflectUtils.GetEntityInfo(vo.GetType());
            StringBuilder builder = new StringBuilder();
            builder.Append("insert into ");
            StringBuilder columnsBuilder = new StringBuilder();
            StringBuilder valuesBuilder = new StringBuilder();
            List<DbParameter> parameters = new List<DbParameter>();
            if (!entityContent.Schema.IsNullOrEmpty())
            {
                builder.Append(entityContent.Schema).Append(Constants.CHAR_POINT);
            }
            builder.Append(entityContent.TableName);
            InsertSegment segment = new InsertSegment();
            FieldContent? appdendField = null;
            TableLogicColumn? logicColumn = EntityReflectUtils.GetLogicColumnAndValue(dao, vo.GetType());
            foreach (FieldContent content in fields)
            {
                if (content.IsManyToOne || content.IsOneToMany)
                {
                    continue;
                }
                object? realVal = content.Getter(vo);
                if (realVal != null)
                {
                    if (!content.IfIncrement && !content.IfSequence)
                    {
                        string paramName = $"{perfix}val" + pos++;
                        columnsBuilder.Append(content.FieldName).Append(Constants.CHAR_POINTSEP);
                        valuesBuilder.Append(paramName).Append(Constants.CHAR_POINTSEP);
                        parameters.Add(dao.GetDialect().WrapParameter(paramName, realVal));
                    }
                    else if (content.IfSequence)
                    {
                        columnsBuilder.Append(content.FieldName).Append(Constants.CHAR_POINTSEP);
                        valuesBuilder.Append(dao.GetDialect().GenerateSequenceFunc(content.SequenceName)).Append(Constants.CHAR_POINTSEP);
                        segment.Sequence = true;
                        segment.GenKeySetter = content.Setter;
                        segment.GenKeyType = content.ParamType;
                        appdendField = content;
                    }
                    else if (content.IfIncrement)
                    {
                        segment.Increment = true;
                        segment.GenKeySetter = content.Setter;
                        segment.GenKeyType = content.ParamType;
                    }
                }
                else
                {
                    if (logicColumn != null && content.FieldName.Equals(logicColumn.FieldName))
                    {
                        string paramName = $"{perfix}val" + pos++;
                        columnsBuilder.Append(content.FieldName).Append(Constants.CHAR_POINTSEP);
                        valuesBuilder.Append(paramName).Append(Constants.CHAR_POINTSEP);
                        parameters.Add(dao.GetDialect().WrapParameter(paramName, logicColumn.ValidValue));
                    }
                }
            }
            builder.Append(Constants.CHAR_LEFTCLAUSE).Append(columnsBuilder.ToString().Substring(0, columnsBuilder.Length - 1)).Append(") values (")
                .Append(valuesBuilder.ToString().Substring(0, valuesBuilder.Length - 1)).Append(Constants.CHAR_RIHGTCLAUSE);
            if (segment.Increment)
            {
                builder.Append(dao.GetDialect().AppendKeyHolder());
            }
            else if (segment.Sequence && appdendField != null)
            {
                builder.Append(dao.GetDialect().AppendSequence(appdendField.SequenceName));
            }
            segment.InsertSql = builder.ToString();
            segment.Parameters = parameters;
            return segment;
        }
        public static List<DbParameter> ExtractInsertParameter(IAdoDao dao, BaseEntity vo)
        {
            int pos = 1;
            char perfix = GetParameterPrefix(dao);
            List<DbParameter> parameters = [];
            List<FieldContent> fields = EntityReflectUtils.GetFieldsContent(vo.GetType());
            TableLogicColumn? logicColumn = EntityReflectUtils.GetLogicColumnAndValue(dao, vo.GetType());
            foreach (FieldContent content in fields)
            {
                object? realVal = content.Getter(vo);
                if (realVal != null)
                {
                    if (!content.IfIncrement && !content.IfSequence)
                    {
                        string paramName = $"{perfix}val" + pos++;
                        parameters.Add(dao.GetDialect().WrapParameter(paramName, realVal));
                    }
                }
                else
                {
                    if (logicColumn != null && content.FieldName.Equals(logicColumn.FieldName))
                    {
                        string paramName = $"{perfix}val" + pos++;
                        parameters.Add(dao.GetDialect().WrapParameter(paramName, logicColumn.ValidValue));
                    }
                }
            }
            return parameters;
        }
        public static string GetInsertBactchSql(IAdoDao dao, Type modelType)
        {
            char perfix = GetParameterPrefix(dao);
            List<FieldContent> fields = EntityReflectUtils.GetFieldsContent(modelType);
            EntityContent entityContent = EntityReflectUtils.GetEntityInfo(modelType);
            StringBuilder builder = new StringBuilder();
            builder.Append("insert into ");
            StringBuilder columnsBuilder = new StringBuilder();
            StringBuilder valuesBuilder = new StringBuilder();
            List<DbParameter> parameters = new List<DbParameter>();

            builder.Append(entityContent.GetTableName());
            foreach (FieldContent content in fields)
            {
                if (!content.IfIncrement && !content.IfSequence && content.ParamType.IsFundamentalType())
                {
                    columnsBuilder.Append(content.FieldName).Append(Constants.CHAR_POINTSEP);
                    valuesBuilder.Append(perfix + content.FieldName).Append(Constants.CHAR_POINTSEP);
                }
            }
            builder.Append(Constants.CHAR_LEFTCLAUSE).Append(columnsBuilder.ToString().Substring(0, columnsBuilder.Length - 1)).Append(") values (")
                .Append(valuesBuilder.ToString().Substring(0, valuesBuilder.Length - 1)).Append(Constants.CHAR_RIHGTCLAUSE);
            return builder.ToString();
        }
        public static UpdateSegment GetUpdateSegment(IAdoDao dao, BaseEntity origin, BaseEntity update)
        {
            Trace.Assert(origin.GetType().Equals(update.GetType()), "compare must be same type");
            int pos = 1;
            char perfix = GetParameterPrefix(dao);
            List<FieldContent> fields = EntityReflectUtils.GetFieldsContent(origin.GetType());
            EntityContent entityContent = EntityReflectUtils.GetEntityInfo(origin.GetType());
            StringBuilder builder = new StringBuilder();
            builder.Append("update ");
            StringBuilder columnsBuilder = new StringBuilder();
            List<DbParameter> parameters = new List<DbParameter>();
            StringBuilder whereSegment = new StringBuilder();
            UpdateSegment segment = new UpdateSegment();
            builder.Append(entityContent.GetTableName()).Append(" set ");
            foreach (FieldContent content in fields)
            {
                if (content.IsManyToOne || content.IsOneToMany)
                {
                    continue;
                }
                object? realVal = content.Getter(update);
                //GetDirty不为空，代表修改字段名在Dirty中，避免非空类型初始化有值导致判断失效
                if (realVal == null)
                {
                    if (update.GetDirties().Contains(content.PropertyName))
                    {
                        columnsBuilder.Append(content.FieldName).Append("=null,");
                    }
                }
                else
                {
                    object? originVal = content.Getter(origin);
                    if (!content.IfPrimary)
                    {
                        if (!realVal.Equals(originVal))
                        {
                            string paramName = $"{perfix}val" + pos++;
                            columnsBuilder.Append(content.FieldName).Append(Constants.CHAR_EQ).Append(paramName).Append(Constants.CHAR_POINTSEP);
                            parameters.Add(dao.GetDialect().WrapParameter(paramName, realVal));
                        }
                    }
                    else
                    {
                        whereSegment.Append(" where " + content.FieldName + $"={perfix}id");
                        parameters.Add(dao.GetDialect().WrapParameter($"{perfix}id", realVal));
                    }
                }
            }
            TableLogicColumn? logicColumn = EntityReflectUtils.GetLogicColumnAndValue(dao, update.GetType());
            if (logicColumn != null)
            {
                whereSegment.Append(" and ").Append(logicColumn.FieldName).Append($"={perfix}valid");
                parameters.Add(dao.GetDialect().WrapParameter("valid", logicColumn.ValidValue));
            }
            //仅在有值变化的情况下需要修改
            if (columnsBuilder.Length > 0)
            {
                segment.UpdateRequired = true;
                segment.UpdateSql = builder.Append(columnsBuilder.ToString().Substring(0, columnsBuilder.Length - 1)).Append(whereSegment).ToString();
                segment.Parameters = parameters;
            }
            return segment;
        }
        public static string GetRemovePkSql(Type modelType)
        {
            List<FieldContent> fields = EntityReflectUtils.GetFieldsContent(modelType);
            EntityContent entityContent = EntityReflectUtils.GetEntityInfo(modelType);
            StringBuilder removeBuilder = new StringBuilder("delete from ");

            removeBuilder.Append(entityContent.GetTableName()).Append(" where ");
            foreach (FieldContent content in fields)
            {
                if (content.IfPrimary)
                {
                    removeBuilder.Append(content.FieldName).Append(" in (");
                    break;
                }
            }
            return removeBuilder.ToString();
        }

        public static string GetRemoveTableSql(Type modelType)
        {
            List<FieldContent> fields = EntityReflectUtils.GetFieldsContent(modelType);
            EntityContent entityContent = EntityReflectUtils.GetEntityInfo(modelType);
            StringBuilder removeBuilder = new StringBuilder("delete from ");

            removeBuilder.Append(entityContent.GetTableName()).Append(" where ");
            return removeBuilder.ToString();
        }
        public static Tuple<string, List<DbParameter>> GetRemoveCondition(IAdoDao dao, Type modelType, string fieldName, Constants.SqlOperator oper, object[] values)
        {
            EntityContent entityContent = EntityReflectUtils.GetEntityInfo(modelType);
            char perfix = GetParameterPrefix(dao);
            TableLogicColumn? logicColumn = EntityReflectUtils.GetLogicColumnAndValue(dao, modelType);
            Dictionary<string, FieldContent> fieldMaps = EntityReflectUtils.GetFieldsMap(modelType);
            if (!fieldMaps.TryGetValue(fieldName, out FieldContent? fieldContent))
            {
                throw new BaseSqlException("field " + fieldName + " not found in entity");
            }
            if (logicColumn == null)
            {
                StringBuilder builder = new StringBuilder("DELETE FROM ").Append(entityContent.GetTableName())
                    .Append(" WHERE ");
                List<DbParameter> parameters =
                    ParameterHelper.AddQueryParam(dao, fieldContent, builder, 0, out int _, oper, values);
                return Tuple.Create(builder.ToString(), parameters);
            }
            else
            {
                StringBuilder updateBuilder = new();
                updateBuilder.Append("update ").Append(entityContent.GetTableName()).Append(" set ")
                    .Append(logicColumn.FieldName).Append($"={perfix}invalid where ").Append(logicColumn.FieldName).Append($"={perfix}valid");
                updateBuilder.Append(" and (");
                List<DbParameter> parameters = [dao.GetDialect().WrapParameter("invalid",logicColumn.InvalidValue),
                    dao.GetDialect().WrapParameter("valid", logicColumn.ValidValue)];
                parameters.AddRange(ParameterHelper.AddQueryParam(dao, fieldContent, updateBuilder, 0,
                    out _, oper, values));
                updateBuilder.Append(Constants.CHAR_RIHGTCLAUSE);
                return Tuple.Create(updateBuilder.ToString(), parameters);
            }
        }
        public static string GetSelectSql(Type modelType)
        {
            List<FieldContent> fields = EntityReflectUtils.GetFieldsContent(modelType);
            EntityContent entityContent = EntityReflectUtils.GetEntityInfo(modelType);
            StringBuilder fieldsBuilder = new StringBuilder();
            StringBuilder tabBuilder = new StringBuilder();
            List<DbParameter> parameters = [];
            if (!entityContent.Schema.IsNullOrEmpty())
            {
                tabBuilder.Append(entityContent.Schema).Append(Constants.CHAR_POINT);
            }
            tabBuilder.Append(entityContent.TableName);
            foreach (FieldContent content in fields)
            {
                if (!content.IsManyToOne && !content.IsOneToMany)
                {
                    fieldsBuilder.Append(content.FieldName).Append(" as ").Append(content.PropertyName).Append(Constants.CHAR_POINTSEP);
                }
            }
            return new StringBuilder("select ").Append(fieldsBuilder.ToString().Substring(0, fieldsBuilder.Length - 1)).Append(" from ").Append(tabBuilder).Append(' ').ToString();
        }
        public static void GetSelectFields(Type modelType, out string selectFields)
        {
            StringBuilder builder = new StringBuilder();
            List<FieldContent> fields = EntityReflectUtils.GetFieldsContent(modelType);
            foreach (FieldContent content in fields)
            {
                if (!content.IsManyToOne && !content.IsOneToMany)
                {
                    builder.Append(content.FieldName).Append(" as ").Append(content.PropertyName).Append(Constants.CHAR_POINTSEP);
                }
            }
            builder.Remove(builder.Length - 1, 1);
            selectFields = builder.ToString();
        }

        public static Tuple<string, List<object>> GetSelectByIdSql(IAdoDao dao, Type modelType, FieldContent content, object pk, bool ignoreLogic = false)
        {
            List<object> listObjects = [pk];
            char perfix = GetParameterPrefix(dao);
            StringBuilder selectBuilder = new StringBuilder(GetSelectSql(modelType));
            selectBuilder.Append(" where ").Append(content.FieldName).Append($"={perfix}0");
            EntityContent entityContent = EntityReflectUtils.GetEntityInfo(modelType);
            TableLogicColumn? logicColumn = EntityReflectUtils.GetLogicColumnAndValue(dao, modelType);
            if (logicColumn != null && !ignoreLogic)
            {
                selectBuilder.Append(" and ").Append(logicColumn.FieldName).Append($"={perfix}1");
                listObjects.Add(logicColumn.ValidValue);
            }
            return Tuple.Create(selectBuilder.ToString(), listObjects);
        }
        public static string GetTableWithSchema(EntityContent entityContent)
        {
            StringBuilder tabBuilder = new StringBuilder();
            if (!entityContent.Schema.IsNullOrEmpty())
            {
                tabBuilder.Append(entityContent.Schema).Append(Constants.CHAR_POINT);
            }
            tabBuilder.Append(entityContent.TableName);
            return tabBuilder.ToString();
        }
        public static void AppendPreparedSql(IAdoDao dao, FilterCondition condition, Dictionary<string, object> valueMap, StringBuilder builder, Dictionary<string, int> duplicatedMap, Dictionary<Type, string> entityAliasMap)
        {
            Trace.Assert(!condition.Values.IsNullOrEmpty(), "");
            char perfix = GetParameterPrefix(dao);
            StringBuilder aliasNameBuilder = new StringBuilder();
            if (!entityAliasMap.IsNullOrEmpty() && entityAliasMap.TryGetValue(condition.TargetEntity.EntityType, out string? aliasName))
            {
                aliasNameBuilder.Append(aliasName).Append(Constants.CHAR_POINT);
            }
            builder.Append(aliasNameBuilder).Append(condition.ColumnName);
            builder.Append(Constants.OperatorValue(condition.Operator));
            duplicatedMap.TryGetValue(condition.ColumnName, out int counts);
            string fieldName = condition.ColumnName + Convert.ToString(counts);
            Type ColumnType = condition.ColumnType;
            List<object> Values = condition.Values;
            Constants.SqlOperator Operator = condition.Operator;
            if (counts == 0)
            {
                duplicatedMap.TryAdd(condition.ColumnName, ++counts);
            }
            else
            {
                duplicatedMap[condition.ColumnName] = ++counts;
            }

            switch (Operator)
            {
                case Constants.SqlOperator.EQ:
                case Constants.SqlOperator.NE:
                case Constants.SqlOperator.LT:
                case Constants.SqlOperator.GE:
                case Constants.SqlOperator.GT:
                    if (!condition.AllArith)
                    {
                        builder.Append(perfix + fieldName);
                        valueMap.TryAdd(fieldName, ConvertUtil.ParseByType(condition.ColumnType, condition.Values[0]));
                    }
                    else
                    {
                        builder.Append(condition.RightArithmetic);
                    }
                    break;
                case Constants.SqlOperator.BT:
                    Trace.Assert(condition.Values.IsNullOrEmpty() && condition.Values.Count >= 2, "");
                    builder.Append(perfix + condition.ColumnName + $"From AND {perfix}" + condition.ColumnName + "To");
                    valueMap.TryAdd(fieldName + "From", ConvertUtil.ParseByType(ColumnType, Values[0]));
                    valueMap.TryAdd(fieldName + "To", ConvertUtil.ParseByType(ColumnType, Values[1]));
                    break;
                case Constants.SqlOperator.LIKE:
                case Constants.SqlOperator.LLIKE:
                case Constants.SqlOperator.RLIKE:
                    builder.Append(perfix + fieldName);
                    StringBuilder builder1 = new();
                    if (Constants.SqlOperator.LLIKE == Operator)
                    {
                        builder1.Append('%').Append(condition.Values[0]);
                    }
                    else if (Constants.SqlOperator.RLIKE == Operator)
                    {
                        builder1.Append(condition.Values[0]).Append('%');
                    }
                    else
                    {
                        builder1.Append('%').Append(condition.Values[0]).Append('%');
                    }
                    valueMap.TryAdd(fieldName, builder1.ToString());
                    break;
                case Constants.SqlOperator.NOTNULL:
                    builder.Append(" IS NOT NULL");
                    break;
                case Constants.SqlOperator.ISNULL:
                    builder.Append(" IS NULL");
                    break;
                case Constants.SqlOperator.IN:
                case Constants.SqlOperator.NOTIN:
                    builder.Append(Constants.CHAR_LEFTCLAUSE);
                    if (condition.Conditions.IsNullOrEmpty())
                    {
                        for (int i = 0; i < Values.Count; i++)
                        {
                            builder.Append(perfix + fieldName + Convert.ToString(i));
                            valueMap.TryAdd(fieldName + Convert.ToString(i), ConvertUtil.ParseByType(ColumnType, Values[i]));
                            if (i != Values.Count - 1)
                            {
                                builder.Append(Constants.CHAR_POINTSEP);
                            }
                        }
                    }
                    else
                    {
                        GenerateSubQuery(dao, builder, condition.Conditions, valueMap, duplicatedMap);
                    }
                    builder.Append(Constants.CHAR_RIHGTCLAUSE);
                    break;
                case Constants.SqlOperator.EXISTS:
                case Constants.SqlOperator.NOTEXISTS:
                    builder.Append(Constants.CHAR_LEFTCLAUSE);
                    GenerateSubQuery(dao, builder, condition.Conditions, valueMap, duplicatedMap);
                    builder.Append(Constants.CHAR_RIHGTCLAUSE);
                    break;
                default:
                    builder.Append(perfix + fieldName);
                    valueMap.TryAdd(fieldName, ConvertUtil.ParseByType(ColumnType, Values[0]));
                    break;

            }
        }
        private static void GenerateSubQuery(IAdoDao dao, StringBuilder builder, List<FilterCondition> Conditions, Dictionary<string, object> valueMap, Dictionary<string, int> duplicatedMap)
        {
            if (Conditions.Count == 1)
            {
                FilterCondition condition = Conditions[0];
                builder.Append("SELECT").Append(condition.ColumnName).Append(" FROM ").Append(condition.TargetEntity.GetTableName());
                builder.Append(condition.GeneratePreparedSql(dao, valueMap, duplicatedMap, []));
            }
        }
        public static List<object> WrapParameter(string columnName, Type columnType, Constants.SqlOperator sqlOper, object value)
        {
            List<object> retList = [];
            string? str = value.ToString();
            if (!string.IsNullOrWhiteSpace(str))
            {
                switch (sqlOper)
                {
                    case Constants.SqlOperator.IN:
                    case Constants.SqlOperator.NOTIN:
                        string[] arr = str.Split(Constants.CHAR_POINTSEP);
                        retList.AddRange(arr.ToList().Select(x => ConvertUtil.ParseByType(columnType, x)).ToList());
                        break;
                    case Constants.SqlOperator.BT:
                        string[] arr1 = str.Split(Constants.CHAR_POINTSEP);
                        Trace.Assert(arr1.Length >= 2, "");
                        retList.Add(ConvertUtil.ParseByType(columnType, arr1[0]));
                        retList.Add(ConvertUtil.ParseByType(columnType, arr1[1]));
                        break;
                    default:
                        retList.Add(ConvertUtil.ParseByType(columnType, str));
                        break;
                }
            }
            return retList;
        }
        public static char GetParameterPrefix(IAdoDao dao)
        {
            char perfix = '@';
            Constants.DbType dbType = Constants.DbTypeOf(dao.GetDbTypeStr());
            if (dbType.Equals(Constants.DbType.DB2) || dbType.Equals(Constants.DbType.Oracle))
            {
                perfix = ':';
            }
            return perfix;
        }
    }

    public class InsertSegment
    {
        public string InsertSql
        {
            get; set;
        } = null!;
        public List<DbParameter> Parameters
        {
            get; set;
        } = [];
        public bool Increment
        {
            get; set;
        } = false;
        public bool Sequence
        {
            get; set;
        } = false;

        public List<object> ParamObjects
        {
            get; set;
        } = null!;
        public Action<object, object?> GenKeySetter
        {
            get; internal set;
        } = null!;
        public Type GenKeyType
        {
            get; internal set;
        } = null!;

    }
    public class UpdateSegment
    {
        public string UpdateSql
        {
            get; set;
        } = null!;
        public List<DbParameter> Parameters
        {
            get; set;
        } = null!;
        public List<object> ParameterObjects
        {
            get; set;
        } = [];
        /// <summary>
        /// 实体是否需要更新
        /// </summary>
        public bool UpdateRequired
        {
            get; set;
        } = false;
    }
    public class SelectSegment
    {
        public string SelectSql
        {
            get; set;
        } = null!;
        public List<DbParameter> Parameters
        {
            get; set;
        } = [];
    }
}
