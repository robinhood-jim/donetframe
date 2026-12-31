using Frameset.Core.Annotation;
using Frameset.Core.Common;
using System;
using System.Collections.Generic;
using System.Reflection;

namespace Frameset.Core.Dao.Utils
{
    public class FieldContent
    {
        public Type EntityType
        {
            get; internal set;
        } = null!;
        public string FieldName
        {
            get; internal set;
        } = string.Empty;
        public string PropertyName
        {
            get; internal set;
        } = string.Empty;
        public Constants.MetaType DataType
        {
            get; internal set;
        }
        public Constants.SqlType ColumnSqlType
        {
            get; internal set;
        }
        public string DbColumnType
        {
            get; internal set;
        } = string.Empty;
        public string Comment
        {
            get; internal set;
        } = string.Empty;
        public bool Required
        {
            get; set;
        } = false;
        public FieldInfo FieldInformation
        {
            get; internal set;
        } = null!;
        public PropertyInfo PropertyInfo
        {
            get; internal set;
        } = null!;

        public Type ParamType
        {
            get; internal set;
        } = null!;
        public int Precise
        {
            get; internal set;
        } = 0;
        public int Scale
        {
            get; internal set;
        } = 0;
        public bool IfPrimary
        {
            get; internal set;
        } = false;
        public bool IfIncrement
        {
            get; internal set;
        } = false;
        public bool IfComputed
        {
            get; internal set;
        } = false;
        public bool IfSequence
        {
            get; internal set;
        } = false;
        public string SequenceName
        {
            get; internal set;
        } = null!;
        public bool Exist
        {
            get; internal set;
        } = true;
        public int Length
        {
            get; set;
        } = 0;
        public Type ParentEntity
        {
            get; internal set;
        } = null!;
        public bool IsManyToOne
        {
            get; internal set;
        } = false;
        public bool IsOneToMany
        {
            get; internal set;
        } = false;
        public string RelationColumn
        {
            get; internal set;
        } = string.Empty;
        public Type SubType
        {
            get; internal set;
        } = null!;
        public CascadeType Cascade
        {
            get; internal set;
        }
        public bool IfLogicColumn
        {
            get; internal set;
        } = false;
        public int ValidValue
        {
            get; internal set;
        } = Constants.INVALID_INT;
        public int InvalidValue
        {
            get; internal set;
        } = Constants.INVALID_INT;
        public string Formula
        {
            get; internal set;
        } = string.Empty;
        /// <summary>
        /// Property Getter
        /// </summary>
        public Func<object, object?> Getter
        {
            get; internal set;
        } = null!;
        /// <summary>
        /// Property Setter
        /// </summary>
        public Action<object, object?> Setter
        {
            get; internal set;
        } = null!;
        public bool IsStringType()
        {
            return Constants.MetaType.STRING == DataType;
        }

    }
    public class FieldBuilder
    {
        private readonly FieldContent content = new FieldContent();
        public FieldBuilder(Type entityType)
        {
            content.EntityType = entityType;
        }
        public FieldBuilder PropertyName(string propName)
        {
            content.PropertyName = propName;
            return this;
        }
        public FieldBuilder Property(PropertyInfo info)
        {
            content.PropertyInfo = info;
            Type baseType = info.PropertyType;
            if (baseType.IsGenericType && baseType.GetGenericTypeDefinition() == typeof(Nullable<>))
            {
                content.ParamType = baseType.GetGenericArguments()[0];
            }
            else
            {
                content.ParamType = baseType;
            }
            return this;
        }
        public FieldBuilder Memeber(MemberInfo info)
        {
            if (info is PropertyInfo prop)
            {
                return Property(prop);
            }
            else if (info is FieldInfo fieldInfo)
            {
                return FieldInfo(fieldInfo);
            }
            throw new NotSupportedException("");
        }
        public FieldBuilder FieldName(string fieldName)
        {
            content.FieldName = fieldName;
            return this;
        }
        public FieldBuilder DataType(Constants.MetaType dataType)
        {
            content.DataType = dataType;
            return this;
        }
        public FieldBuilder Required(bool required)
        {
            content.Required = required;
            return this;
        }
        public FieldBuilder FieldInfo(FieldInfo fieldInfo)
        {
            content.FieldInformation = fieldInfo;
            Type baseType = fieldInfo.FieldType;
            if (baseType.IsGenericType && baseType.GetGenericTypeDefinition() == typeof(Nullable<>))
            {
                content.ParamType = baseType.GetGenericArguments()[0];
            }
            else
            {
                content.ParamType = baseType;
            }
            return this;
        }

        public FieldBuilder Precise(int precise)
        {
            content.Precise = precise;
            return this;
        }
        public FieldBuilder Scale(int scale)
        {
            content.Scale = scale;
            return this;
        }

        public FieldContent Build()
        {
            return content;
        }
        public FieldBuilder Primary(bool priamry)
        {
            content.IfPrimary = priamry;
            return this;
        }
        public FieldBuilder SequenceName(string sequenceName)
        {
            content.IfSequence = true;
            content.Required = true;
            content.SequenceName = sequenceName;
            return this;
        }
        public FieldBuilder Increment(bool ifIncrement)
        {
            content.Required = !ifIncrement;
            content.IfIncrement = ifIncrement;
            return this;
        }
        public FieldBuilder Comment(string comment)
        {
            if (string.IsNullOrWhiteSpace(content.Comment))
            {
                content.Comment = comment;
            }
            return this;
        }
        public FieldBuilder DbColumnType(string dbColumnType)
        {
            if (!string.IsNullOrWhiteSpace(dbColumnType))
            {
                content.DbColumnType = dbColumnType;
            }
            return this;
        }
        public FieldBuilder DbSqlType(Constants.SqlType sqlType)
        {
            content.ColumnSqlType = sqlType;
            return this;
        }
        public FieldBuilder Length(int length)
        {
            if (length > 0)
            {
                content.Length = length;
            }
            return this;
        }
        public FieldBuilder NotMapped()
        {
            content.Exist = false;
            return this;
        }
        public FieldBuilder Computed()
        {
            content.IfComputed = true;
            return this;
        }
        public bool IsRelationColumn()
        {
            return content.IsManyToOne || content.IsOneToMany;
        }
        public FieldBuilder ManyToOne(ManyToOneAttribute attribute)
        {
            content.IsManyToOne = true;
            content.ParentEntity = attribute.ParentType;
            content.RelationColumn = attribute.ColumnName;
            if (EntityReflectUtils.GetRelationMap().TryGetValue(attribute.ParentType, out Dictionary<Type, string>? childMap))
            {
                childMap.TryAdd(content.EntityType, attribute.ColumnName);
            }
            else
            {
                EntityReflectUtils.GetRelationMap().TryAdd(attribute.ParentType, new() { { content.EntityType, attribute.ColumnName } });
            }
            return this;
        }
        public FieldBuilder OneToMany(OneToManyAttribute attribute)
        {
            content.IsOneToMany = true;
            content.SubType = attribute.SubType;
            content.Cascade = attribute.Cascade;
            return this;
        }
        public FieldBuilder LogicColumn(LogicColumnAttribute attribute)
        {
            content.IfLogicColumn = true;
            content.ValidValue = attribute.ValidValue;
            content.InvalidValue = attribute.InvalidValue;
            return this;
        }
        public FieldBuilder Formula(string formula)
        {
            if (content.IfComputed)
            {
                content.Formula = formula;
            }
            return this;
        }
        public FieldBuilder Getter(Func<object, object?> func)
        {
            content.Getter = func;
            return this;
        }
        public FieldBuilder Setter(Action<object, object?> action)
        {
            content.Setter = action;
            return this;
        }


        public bool Acceptable()
        {
            return content.Exist && !string.IsNullOrEmpty(content.FieldName) && !string.IsNullOrEmpty(content.PropertyName);
        }

    }
}
