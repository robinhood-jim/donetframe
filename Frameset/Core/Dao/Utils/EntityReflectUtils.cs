using Frameset.Core.Annotation;
using Frameset.Core.Common;
using Frameset.Core.Dao.Meta;
using Frameset.Core.Model;
using Frameset.Core.Reflect;
using Microsoft.IdentityModel.Tokens;
using Serilog;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Data.Common;
using System.Diagnostics;
using System.Linq;
using System.Reflection;

namespace Frameset.Core.Dao.Utils
{

    public static class EntityReflectUtils
    {
        private static readonly ConcurrentDictionary<Type, EntityContent> entityContentMap = [];
        private static readonly ConcurrentDictionary<Type, List<FieldContent>> fieldsListMap = [];
        private static readonly ConcurrentDictionary<Type, Dictionary<Type, string>> relationMap = [];
        private static readonly ConcurrentDictionary<Type, FieldContent> pkFieldMap = [];
        private static readonly ConcurrentDictionary<Type, TableLogicColumn> logicMap = [];

        public static EntityContent GetEntityInfo(Type entityType)
        {
            Trace.Assert(entityType.IsSubclassOf(typeof(BaseEntity)));

            if (!entityContentMap.TryGetValue(entityType, out EntityContent? content))
            {
                if (entityType.GetCustomAttribute(typeof(MappingEntityAttribute)) is MappingEntityAttribute entity)
                {
                    string tableName = entity.TableName;
                    string schema = entity.Schema;
                    string dsName = entity.DsName;
                    content = new(entityType, tableName, schema, dsName);
                    content.IfExplicit = entity.IfExplicit;
                }
                else if (entityType.GetCustomAttribute(typeof(TableAttribute)) is TableAttribute attribute)
                {
                    content = new(entityType, attribute.Name, attribute.Schema, null);
                }

                if (content != null)
                {
                    entityContentMap.TryAdd(entityType, content);
                }
            }
            Trace.Assert(content != null);
            return content;
        }
        /**
         * Support MappingField and EF Core  Column Define
         */
        public static List<FieldContent> GetFieldsContent(Type entityType)
        {
            if (!entityType.IsSubclassOf(typeof(BaseEntity)))
            {
                throw new NotSupportedException($"{entityType.Name} is not sub class of BaseEntity");
            }
            return fieldsListMap.GetOrAdd(entityType, GetFieldContentsByType);

        }
        private static List<FieldContent> GetFieldContentsByType(Type entityType)
        {
            EntityContent entityContent = GetEntityInfo(entityType);
            string dsName = entityContent.DsName;
            List<ColumnMeta>? columnMetas = null;
            ISqlDialect? sqlDialect = null;
            List<string> columns = [];
            Dictionary<string, ColumnMeta> columnMetaDict = [];
            bool verifyMeta = false;
            //check metadata is DAOFactory finish init,else pass MetaData verify
            if (DAOFactory.IsInit())
            {
                IAdoDao dao = DAOFactory.GetAdoDao(dsName);
                verifyMeta = dao.VerifyTag;
                if (verifyMeta)
                {
                    using DbConnection connection = dao.GetDialect().GetDbConnection(dao.GetConnectString());
                    columnMetas = DataMetaUtils.GetTableColumns(dao, connection, entityContent.TableName);
                    if (!columnMetas.IsNullOrEmpty())
                    {
                        List<DbConstraint> constraints = DataMetaUtils.GetConstraintBySql(dao, connection, entityContent.TableName);
                        if (!constraints.IsNullOrEmpty())
                        {
                            foreach (DbConstraint constraint in constraints)
                            {
                                if (constraint.ConstraintType.ToUpper().Contains("PRIMARY"))
                                {
                                    entityContent.PrimaryKeys.AddRange(constraint.ColumnNames);
                                }
                                else
                                {
                                    entityContent.Constraints.TryAdd(constraint.Name, constraint.ColumnNames);
                                }
                            }
                        }
                    }
                    columnMetaDict = columnMetas.ToDictionary(x => x.ColumnName, x => x);
                    sqlDialect = dao.GetDialect();
                    columns = columnMetas.Select(x => x.ColumnName).ToList();
                }
            }
            bool tableExist = true;
            if (DAOFactory.IsInit() && columnMetas.IsNullOrEmpty())
            {
                tableExist = false;
                Log.Error($"table {entityContent.TableName} not exists!Create it.");
            }
            List<FieldContent> fields = [];
            PropertyInfo[] propertyInfos = entityType.GetProperties();
            foreach (PropertyInfo prop in propertyInfos)
            {
                bool metaExist = true;
                object[] attributes = prop.GetCustomAttributes(false);
                string propName = prop.Name;
                string fieldName = Core.Utils.StringUtils.CamelCaseLowConvert(propName);
                Constants.MetaType dataType = Constants.MetaTypeOfType(prop.PropertyType);
                FieldBuilder builder = new(entityType);
                builder.Property(prop);
                if (attributes.Length > 0)
                {
                    for (int i = 0; i < attributes.Length; i++)
                    {
                        if (attributes[i] is MappingFieldAttribute mappingField)
                        {
                            if (mappingField.Exist)
                            {
                                if (!Constants.MetaType.NONE.Equals(mappingField.DataType))
                                {
                                    dataType = mappingField.DataType;
                                }
                                if (!string.IsNullOrWhiteSpace(mappingField.Field))
                                {
                                    fieldName = mappingField.Field;
                                }
                                builder.PropertyName(propName).FieldName(fieldName);
                                if (mappingField.IfPrimary)
                                {
                                    builder.Primary(true);
                                }
                                if (!string.IsNullOrWhiteSpace(mappingField.SequenceName))
                                {
                                    builder.SequenceName(mappingField.SequenceName);
                                }
                                if (mappingField.IfIncrement)
                                {
                                    builder.Increment(true);
                                }
                                if (!string.IsNullOrWhiteSpace(mappingField.Comment))
                                {
                                    builder.Comment(mappingField.Comment);
                                }
                                builder.Required(mappingField.IfRequired).DataType(dataType);
                            }
                        }
                        else if (attributes[i] is ColumnAttribute a)
                        {
                            fieldName = !string.IsNullOrWhiteSpace(a.Name) ? a.Name : Core.Utils.StringUtils.CamelCaseLowConvert(propName);
                            Trace.Assert(prop.DeclaringType != null && prop.GetMethod != null && prop.SetMethod != null);
                            builder.PropertyName(propName).FieldName(fieldName).DataType(Constants.MetaTypeOfType(prop.DeclaringType));

                        }
                        else if (attributes[i] is DatabaseGeneratedAttribute databaseGeneratedAttribute)
                        {
                            if (databaseGeneratedAttribute.DatabaseGeneratedOption.Equals(DatabaseGeneratedOption.Identity))
                            {
                                builder.Increment(true);
                            }
                            else if (databaseGeneratedAttribute.DatabaseGeneratedOption.Equals(DatabaseGeneratedOption.Computed))
                            {
                                builder.Computed();
                            }
                        }
                        else if (attributes[i] is RequiredAttribute)
                        {
                            builder.Required(true);
                        }
                        else if (attributes[i] is KeyAttribute)
                        {
                            builder.Primary(true);
                        }
                        else if (attributes[i] is NotMappedAttribute)
                        {
                            builder.NotMapped();
                        }
                        else if (attributes[i] is ManyToOneAttribute attr)
                        {
                            builder.ManyToOne(attr);
                            entityContent.ParentEntitys.Add(attr.ParentType);
                        }
                        else if (attributes[i] is OneToManyAttribute attr1)
                        {
                            builder.OneToMany(attr1);
                        }
                        else if (attributes[i] is LogicColumnAttribute logicColumn)
                        {
                            //support Custom Logic column defined
                            builder.LogicColumn(logicColumn);
                        }
                        else if (attributes[i] is ColumnFormulaAttribute formulaAttribute)
                        {
                            builder.Formula(formulaAttribute.Value);
                        }
                        builder.DataType(dataType);
                    }
                    if (builder.Acceptable())
                    {
                        if (verifyMeta)
                            metaExist = CheckMeta(sqlDialect, columns, fieldName, columnMetaDict, entityContent, builder);
                        builder.Getter(ReflectionUtils.GetGetter(entityType, propName)).Setter(ReflectionUtils.GetSetter(entityType, propName));
                        fields.Add(builder.Build());
                    }
                }
                if (!builder.Acceptable() && !entityContent.IfExplicit)
                {
                    if (verifyMeta)
                        metaExist = CheckMeta(sqlDialect, columns, fieldName, columnMetaDict, entityContent, builder);
                    builder.Getter(ReflectionUtils.GetGetter(entityType, propName)).Setter(ReflectionUtils.GetSetter(entityType, propName));
                    builder.PropertyName(propName).DataType(dataType).FieldName(Core.Utils.StringUtils.CamelCaseLowConvert(propName)).DataType(Constants.MetaTypeOfType(prop.PropertyType));
                    fields.Add(builder.Build());
                }
                if (tableExist && !metaExist && !builder.IsRelationColumn())
                {
                    Log.Warning($" column {fieldName} not exists in table {entityContent.TableName},please check!");
                }
            }
            return fields;
        }
        //check meta Exists and fill Comment
        private static bool CheckMeta(ISqlDialect? sqlDialect, List<string> columns, string fieldName, Dictionary<string, ColumnMeta> columnMetaDict, EntityContent content, FieldBuilder builder)
        {
            if (!DAOFactory.IsInit())
                return true;
            if (DaoUtils.HasColumn(columns, fieldName, out string? selColumn) && !string.IsNullOrWhiteSpace(selColumn) && columnMetaDict.TryGetValue(selColumn, out ColumnMeta? columnMeta))
            {
                if (!string.IsNullOrWhiteSpace(columnMeta.Comment))
                {
                    builder.Comment(columnMeta.Comment);
                }
                builder.DbColumnType(columnMeta.DataType);
                if (columnMeta.Length > 0)
                {
                    builder.Length(columnMeta.Length);
                }
                if (!content.PrimaryKeys.IsNullOrEmpty() && content.PrimaryKeys.Contains(selColumn))
                {
                    builder.Primary(true);
                }
                if (columnMeta.IncrementTag)
                {
                    builder.Increment(true);
                }
                builder.Precise(columnMeta.Percise);
                builder.Scale(columnMeta.Scale);
                builder.DbSqlType(sqlDialect!.GetSqlType(columnMeta.DataType));
                return true;
            }
            return false;
        }

        public static Dictionary<string, FieldContent> GetFieldsMap(Type entityType)
        {
            Trace.Assert(entityType.IsSubclassOf(typeof(BaseEntity)));
            List<FieldContent> fields = GetFieldsContent(entityType);
            if (!fields.IsNullOrEmpty())
            {
                return fields.ToDictionary(k => k.PropertyName, v => v);
            }
            else
            {
                return [];
            }

        }
        public static FieldContent GetPrimaryKey(Type entityType)
        {
            if (!entityType.IsSubclassOf(typeof(BaseEntity)))
            {
                throw new NotSupportedException($"{entityType.Name} is not sub class of BaseEntity");
            }
            return pkFieldMap.GetOrAdd(entityType, GetPKByType);
        }
        private static FieldContent GetPKByType(Type entityType)
        {
            List<FieldContent> fields = GetFieldsContent(entityType);
            var pkField = fields.FirstOrDefault(x => x.IfPrimary);
            if (pkField == null)
            {
                throw new NotSupportedException("PK field not Found!");
            }
            return pkField;
        }
        /// <summary>
        /// Get LogicColumn config from JdbcDao config and LogicColumnAttribute both
        /// </summary>
        /// <param name="dao"></param>
        /// <param name="entityType"></param>
        /// <returns> if not null,return LogicColumn config</returns>
        public static TableLogicColumn? GetLogicColumnAndValue(IAdoDao dao, Type entityType)
        {
            if (!logicMap.TryGetValue(entityType, out TableLogicColumn? tableLogicColumn))
            {
                List<FieldContent> fields = GetFieldsContent(entityType);
                FieldContent? logicContent = fields.Find(x => x.IfLogicColumn);
                if (logicContent != null)
                {
                    object? validValue = Convert.ChangeType(logicContent.ValidValue,logicContent.ParamType);
                    object? invalidValue = Convert.ChangeType(logicContent.InvalidValue, logicContent.ParamType);
                    tableLogicColumn = new TableLogicColumn()
                    {
                        FieldName = logicContent.FieldName,
                        ValidValue = validValue!,
                        InvalidValue = invalidValue!
                    };
                }
                else if (!string.IsNullOrEmpty(dao.GetLogicColumn()))
                {
                    tableLogicColumn = new TableLogicColumn()
                    {
                        FieldName = dao.GetLogicColumn(),
                        ValidValue = dao.GetValidValue(),
                        InvalidValue = dao.GetInvalidValue(),
                    };
                }
                if (tableLogicColumn != null)
                {
                    logicMap.TryAdd(entityType, tableLogicColumn);
                }
            }
            return tableLogicColumn;
        }



        public static ConcurrentDictionary<Type, Dictionary<Type, string>> GetRelationMap()
        {
            return relationMap;
        }

    }
}
