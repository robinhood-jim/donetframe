using Frameset.Core.Common;
using Frameset.Core.Model;
using Microsoft.IdentityModel.Tokens;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Text.Json;

namespace Frameset.Core.Dao.Utils
{
    public class FilterCondition
    {
        public Constants.SqlOperator Operator
        {
            get; set;
        } = Constants.SqlOperator.EQ;
        public string ColumnName
        {
            get; set;
        } = string.Empty;
        public List<object> Values
        {
            get; set;
        } = null!;
        public Type ColumnType
        {
            get; set;
        } = null!;
        public List<FilterCondition> Conditions
        {
            get; set;
        } = [];
        public string LinkOper
        {
            get; set;
        } = Constants.LINK_AND;
        public string LeftArithmetic
        {
            get; set;
        } = null!;
        public string RightArithmetic
        {
            get; set;
        } = null!;
        public bool LeftArith
        {
            get; set;
        } = false;

        public bool AllArith
        {
            get; set;
        } = false;
        public EntityContent TargetEntity
        {
            get; set;
        } = null!;
        public string GroupBy
        {
            get; set;
        } = null!;
        public string Having
        {
            get; set;
        } = null!;
        public string OrderBy
        {
            get; set;
        } = null!;
        public string SelectParts
        {
            get; set;
        } = null!;
        public List<string> NewColumns
        {
            get; set;
        } = null!;
        public Dictionary<string, string> PropFieldMap
        {
            get; set;
        } = null!;

        public string GeneratePreparedSql(IAdoDao dao, Dictionary<string, object> valueMap, Dictionary<string, int> duplicatedMap, Dictionary<Type, string> entityAliasMap)
        {
            StringBuilder builder = new StringBuilder(0);
            bool containParenthesis = false;
            if (!Conditions.IsNullOrEmpty())
            {
                for (int i = 0; i < Conditions.Count; i++)
                {
                    FilterCondition condition = Conditions[i];
                    if (string.Equals(Constants.LINK_OR, condition.LinkOper, StringComparison.OrdinalIgnoreCase))
                    {
                        builder.Append('(');
                        containParenthesis = true;
                    }
                    builder.Append(condition.GeneratePreparedSql(dao, valueMap, duplicatedMap, entityAliasMap));
                    if (string.Equals(Constants.LINK_OR, condition.LinkOper, StringComparison.OrdinalIgnoreCase) && containParenthesis)
                    {
                        builder.Append(')');
                    }
                    if (i < Conditions.Count - 1)
                    {
                        builder.Append(' ').Append(LinkOper).Append(' ');
                    }
                }
                return builder.ToString();
            }
            else
            {

                SqlUtils.AppendPreparedSql(dao, this, valueMap, builder, duplicatedMap, entityAliasMap);

                if (!GroupBy.IsNullOrEmpty())
                {
                    builder.Append(" GROUP BY ").Append(GroupBy);
                }
                if (!Having.IsNullOrEmpty())
                {
                    builder.Append(" HAVING ").Append(Having);
                }
                if (!OrderBy.IsNullOrEmpty())
                {
                    builder.Append(" ORDER BY ").Append(OrderBy);
                }

                return builder.ToString();
            }

        }

    }
    public class SingleFilterConditionBuilder
    {
        private List<FilterCondition> filterConditions = [];
        private readonly Type modelType;
        private readonly Dictionary<string, FieldContent> fieldMap;
        private EntityContent targetEntity;
        private string _selectParts = null!;
        private string _groupBy = null!;
        private string _having = null!;
        private string _orderBy = null!;
        private SingleFilterConditionBuilder(Type modelType)
        {
            Trace.Assert(modelType.IsSubclassOf(typeof(BaseEntity)), "must use BaseEntity");
            this.modelType = modelType;
            targetEntity = EntityReflectUtils.GetEntityInfo(modelType);
            fieldMap = EntityReflectUtils.GetFieldsMap(modelType);
        }
        public static SingleFilterConditionBuilder NewBuilder<T>()
        {
            return new SingleFilterConditionBuilder(typeof(T));
        }
        public static SingleFilterConditionBuilder NewBuilder(Type entityType)
        {
            return new SingleFilterConditionBuilder(entityType);
        }
        public SingleFilterConditionBuilder AddEq(string columnName, object value)
        {
            fieldMap.TryGetValue(columnName, out FieldContent? content);
            Trace.Assert(content != null, "field " + columnName + " not found in entity");
            filterConditions.Add(new FilterCondition()
            {
                ColumnName = content.FieldName,
                TargetEntity = targetEntity,
                ColumnType = content.ParamType,
                Values = [value]
            });
            return this;
        }
        public SingleFilterConditionBuilder AddEq(bool valueExist, string columnName, object value)
        {
            if (valueExist)
            {
                AddEq(columnName, value);
            }
            return this;
        }
        public SingleFilterConditionBuilder AddLike(bool valueExists, string columnName, object value)
        {
            if (valueExists)
            {
                fieldMap.TryGetValue(columnName, out FieldContent? content);
                Trace.Assert(content != null, "field " + columnName + " not found in entity");
                filterConditions.Add(new FilterCondition()
                {
                    ColumnName = content.FieldName,
                    TargetEntity = targetEntity,
                    ColumnType = content.ParamType,
                    Operator = Constants.SqlOperator.LIKE,
                    Values = ["%" + value + "%"]
                });

            }
            return this;

        }

        public SingleFilterConditionBuilder AddFilter(string columnName, Constants.SqlOperator sqlOperator, object[] objects)
        {
            fieldMap.TryGetValue(columnName, out FieldContent? content);
            Trace.Assert(content != null, "field " + columnName + " not found in entity");
            filterConditions.Add(new FilterCondition()
            {
                ColumnName = content.FieldName,
                TargetEntity = targetEntity,
                ColumnType = content.ParamType,
                Operator = sqlOperator,
                Values = new(objects)
            });
            return this;
        }
        public SingleFilterConditionBuilder AddFilter(bool valueExist, string columnName, Constants.SqlOperator sqlOperator, object[] objects)
        {
            if (valueExist)
            {
                AddFilter(columnName, sqlOperator, objects);
            }
            return this;
        }
        public SingleFilterConditionBuilder LeftArithmetic(string arithColumn, Type valueType, Constants.SqlOperator sqlOperator, object[] objects)
        {
            filterConditions.Add(new FilterCondition()
            {
                ColumnName = arithColumn,
                TargetEntity = targetEntity,
                LeftArith = true,
                ColumnType = valueType,
                Operator = sqlOperator,
                Values = new(objects)
            });
            return this;
        }
        public SingleFilterConditionBuilder AllArithmetic(string arithLeftColumn, string arithRightColumn, Constants.SqlOperator sqlOperator)
        {
            filterConditions.Add(new FilterCondition()
            {
                ColumnName = arithLeftColumn,
                TargetEntity = targetEntity,
                AllArith = true,
                Operator = sqlOperator,
                Values = [arithRightColumn]
            });
            return this;
        }
        public SingleFilterConditionBuilder ParseFromJson(string jsonInput)
        {
            List<object>? parameters = JsonSerializer.Deserialize<List<object>>(jsonInput);
            Trace.Assert(parameters != null && !parameters.IsNullOrEmpty());
            foreach (object obj in parameters)
            {
                if (obj.GetType().IsTypeDictionary())
                {
                    Dictionary<string, object>? dict = obj as Dictionary<string, object>;
                    if (dict != null && !dict.IsNullOrEmpty() && dict.TryGetValue("fieldName", out object? fieldNameObj) && dict.TryGetValue("fieldValue", out object? fieldValue))
                    {
                        dict.TryGetValue("operator", out object? operObj);
                        string? operStr = operObj?.ToString();
                        string? fieldName = fieldNameObj.ToString();
                        Trace.Assert(!string.IsNullOrWhiteSpace(operStr) && !string.IsNullOrWhiteSpace(fieldName));
                        if (fieldValue != null)
                        {
                            Constants.SqlOperator sqlOperator = !string.IsNullOrWhiteSpace(operStr) ? Constants.Parse(operStr) : Constants.SqlOperator.EQ;
                            ParseParameter(fieldName, sqlOperator, fieldValue);

                        }
                        else
                        {
                            dict.TryGetValue("conditions", out object? conditionsObj);
                            dict.TryGetValue("linkOper", out object? linkOperObj);
                            Trace.Assert(linkOperObj != null && conditionsObj != null);
                            string? linkOper = linkOperObj.ToString();
                            Trace.Assert(!string.IsNullOrWhiteSpace(linkOper) &&
                                (string.Equals(linkOper, Constants.LINK_AND, StringComparison.OrdinalIgnoreCase)
                                || string.Equals(linkOper, Constants.LINK_OR, StringComparison.OrdinalIgnoreCase)));
                            List<Dictionary<string, object>>? conditions = conditionsObj as List<Dictionary<string, object>>;
                        }
                    }
                }
            }

            return this;
        }
        private void ParseParameter(string fieldName, Constants.SqlOperator sqlOperator, object? value)
        {
            Trace.Assert(value != null);
            if (fieldMap.TryGetValue(fieldName, out FieldContent? content))
            {
                if (!Constants.SqlOperator.IN.Equals(sqlOperator) && !Constants.SqlOperator.NOTIN.Equals(sqlOperator) && !Constants.SqlOperator.BT.Equals(sqlOperator))
                {
                    AddFilter(fieldName, sqlOperator, [ConvertUtil.ParseByType(content.ParamType, value)]);
                }
                else
                {
                    string? str = value.ToString();
                    Trace.Assert(!string.IsNullOrWhiteSpace(str));
                    Trace.Assert(str.Contains(','));
                    List<object> values = str.Split(',').Select(x => ConvertUtil.ParseByType(content.ParamType, x)).ToList();
                    AddFilter(fieldName, sqlOperator, values.ToArray());
                }
            }
        }
        private void ParseAndOr(string? linkOper, List<Dictionary<string, object>> conditions)
        {

        }

        public FilterCondition Eq(string columnName, object value)
        {
            fieldMap.TryGetValue(columnName, out FieldContent? content);
            Trace.Assert(content != null, "field " + columnName + " not found in entity");
            return new FilterCondition()
            {
                ColumnName = content.FieldName,
                ColumnType = content.ParamType,
                Values = [value]
            };
        }
        public FilterCondition Like(string columnName, object value)
        {
            fieldMap.TryGetValue(columnName, out FieldContent? content);
            Trace.Assert(content != null, "field " + columnName + " not found in entity");
            return new FilterCondition()
            {
                ColumnName = content.FieldName,
                ColumnType = content.ParamType,
                Operator = Constants.SqlOperator.LIKE,
                Values = ["%" + value + "%"]
            };
        }

        public FilterCondition Filter(string columnName, Constants.SqlOperator sqlOperator, object[] objects)
        {
            fieldMap.TryGetValue(columnName, out FieldContent? content);
            Trace.Assert(content != null, "field " + columnName + " not found in entity");
            return new FilterCondition()
            {
                ColumnName = content.FieldName,
                Operator = sqlOperator,
                ColumnType = content.ParamType,
                Values = new(objects)
            };
        }
        public FilterCondition Combine(Func<SingleFilterConditionBuilder, FilterCondition> action)
        {
            FilterCondition condition = action.Invoke(this);
            return condition;
        }
        public SingleFilterConditionBuilder AddOr(Action<FilterCondition> action)
        {
            FilterCondition condition = new FilterCondition()
            {
                LinkOper = Constants.LINK_OR
            };
            filterConditions.Add(condition);
            action.Invoke(condition);
            return this;
        }

        public FilterCondition Or(List<FilterCondition> conditions)
        {
            return new FilterCondition()
            {
                LinkOper = Constants.LINK_OR,
                Conditions = conditions
            };
        }
        public FilterCondition Or(Dictionary<string, string> paramDict)
        {
            List<FilterCondition> condition = [];
            foreach (var entry in paramDict)
            {
                fieldMap.TryGetValue(entry.Key, out FieldContent? content);
                Trace.Assert(content != null, "field " + entry.Key + " not found in entity");
                string[] parameters = entry.Value.Split('|');
                string[] values = [];
                Constants.SqlOperator sqlOperator = Constants.SqlOperator.EQ;
                if (parameters.Length == 1)
                {
                    values = parameters[0].Split(',');
                }
                else
                {
                    sqlOperator = Constants.Parse(parameters[0]);
                    values = parameters[1].Split(',');
                }
                condition.Add(new FilterCondition()
                {
                    ColumnName = content.FieldName,
                    ColumnType = content.ParamType,
                    Operator = sqlOperator,
                    Values = values.ToList().ConvertAll(it => (object)it)
                });
            }
            return new()
            {
                Conditions = condition,
                LinkOper = Constants.LINK_OR
            };
        }
        public FilterCondition And(Dictionary<string, string> paramDict)
        {
            List<FilterCondition> condition = [];
            foreach (var entry in paramDict)
            {
                fieldMap.TryGetValue(entry.Key, out FieldContent? content);
                Trace.Assert(content != null, "field " + entry.Key + " not found in entity");
                string[] parameters = entry.Value.Split('|');
                string[] values = [];
                Constants.SqlOperator sqlOperator = Constants.SqlOperator.EQ;
                if (parameters.Length == 1)
                {
                    values = parameters[0].Split(',');
                }
                else
                {
                    sqlOperator = Constants.Parse(parameters[0]);
                    values = parameters[1].Split(',');
                }

                condition.Add(new FilterCondition()
                {
                    ColumnName = content.FieldName,
                    ColumnType = content.ParamType,
                    Operator = sqlOperator,
                    Values = values.ToList().ConvertAll(it => (object)it)
                });
            }
            return new()
            {
                Conditions = condition,
                LinkOper = Constants.LINK_AND
            };
        }
        public SingleFilterConditionBuilder Add(FilterCondition condition)
        {
            filterConditions.Add(condition);
            return this;
        }
        public SingleFilterConditionBuilder AddAnd(List<FilterCondition> conditions)
        {
            filterConditions.Add(new FilterCondition()
            {
                LinkOper = Constants.LINK_AND,
                Conditions = conditions
            });
            return this;
        }
        public SingleFilterConditionBuilder AddAnd(bool valid, List<FilterCondition> conditions)
        {
            if (valid)
            {
                AddAnd(conditions);
            }
            return this;
        }


        public SingleFilterConditionBuilder AddAnd(Action<FilterCondition> action)
        {
            FilterCondition condition = new FilterCondition()
            {
                LinkOper = Constants.LINK_AND
            };
            filterConditions.Add(condition);
            action.Invoke(condition);
            return this;
        }
        public SingleFilterConditionBuilder AddAnd(bool valid, Action<FilterCondition> action)
        {
            if (valid)
            {
                AddAnd(action);
            }
            return this;
        }


        public SingleFilterConditionBuilder SelectParts(string selectParts)
        {
            _selectParts = selectParts;
            return this;
        }
        public SingleFilterConditionBuilder GroupBy(string groupBy)
        {
            _groupBy = groupBy;
            return this;
        }
        public SingleFilterConditionBuilder Having(string having)
        {
            _having = having;
            return this;
        }
        public SingleFilterConditionBuilder OrderBy(string orderBy)
        {
            _orderBy = orderBy;
            return this;
        }
        public SingleFilterConditionBuilder OrderBy(string propName, bool ascTag)
        {
            fieldMap.TryGetValue(propName, out FieldContent? content);
            Trace.Assert(content != null, "field " + propName + " not found in entity");
            StringBuilder builder = new StringBuilder(content.FieldName);
            if (!ascTag)
            {
                builder.Append(" desc");
            }
            _orderBy = builder.ToString();
            return this;
        }
        public FilterCondition Build()
        {
            if (filterConditions.Count == 1)
            {
                FilterCondition condition = filterConditions[0];
                condition.SelectParts = _selectParts;
                condition.GroupBy = _groupBy;
                condition.Having = _having;
                condition.OrderBy = _orderBy;
                return condition;
            }
            else
            {
                return new()
                {

                    Conditions = filterConditions
                };
            }
        }


    }
}
