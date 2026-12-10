using Frameset.Core.Annotation;
using Frameset.Core.Common;
using Frameset.Core.Dao;
using Frameset.Core.Dao.Utils;
using Frameset.Core.Exceptions;
using Frameset.Core.Model;
using Frameset.Core.Query;
using Frameset.Core.Query.Dto;
using Frameset.Core.Utils;
using Microsoft.IdentityModel.Tokens;
using Serilog;
using Serilog.Events;
using System;
using System.Collections.Generic;
using System.Data.Common;
using System.Diagnostics;
using System.Linq;
using System.Text;


namespace Frameset.Core.Context
{
    public class CrudUtils
    {
        internal static void WrapSubEntity<V>(AbstractDbContext dbContext, Type entityType, List<V> retList, IList<FieldContent> fields) where V : BaseEntity
        {
            FieldContent pkColumn = EntityReflectUtils.GetPrimaryKey(entityType);
            Dictionary<string, FieldContent> fieldMap = EntityReflectUtils.GetFieldsMap(entityType);
            IEnumerable<FieldContent> manyToOnes = fields.Where(x => x.IsManyToOne);
            if (!manyToOnes.IsNullOrEmpty())
            {
                foreach (V entity in retList)
                {
                    List<FieldContent> contentList = manyToOnes.ToList();
                    foreach (FieldContent content in contentList)
                    {
                        Type parentType = content.ParentEntity;
                        string realtionColumn = content.RelationColumn;

                        if (fieldMap.TryGetValue(realtionColumn, out FieldContent? relationContent))
                        {
                            object? relationId = relationContent.Getter(entity);
                            Trace.Assert(relationId != null);
                            object parentVo = dbContext.GetByIdSimple(parentType, relationId);
                            content.Setter(entity, parentVo);
                        }
                        else
                        {
                            throw new BaseSqlException("refrence column " + realtionColumn + " not exists!");
                        }
                    }
                }
            }
            IEnumerable<FieldContent> oneToManys = fields.Where(x => x.IsOneToMany);
            if (!oneToManys.IsNullOrEmpty())
            {
                foreach (V entity in retList)
                {
                    List<FieldContent> contentList = oneToManys.ToList();
                    foreach (FieldContent content in contentList)
                    {
                        Type subType = content.SubType;
                        object? id = pkColumn.Getter(entity);
                        Trace.Assert(id != null);
                        if (EntityReflectUtils.GetRelationMap().TryGetValue(entityType, out Dictionary<Type, string>? subEntityMaps) && subEntityMaps.TryGetValue(subType, out string? relationColumn))
                        {
                            Dictionary<string, FieldContent> subFieldMap = EntityReflectUtils.GetFieldsMap(subType);
                            if (subFieldMap.TryGetValue(relationColumn, out FieldContent? relationContent))
                            {
                                List<BaseEntity> entities = dbContext.QueryModelsByFieldSimple(subType, relationColumn, Constants.SqlOperator.EQ, new object[] { id }, null);
                                object? obj = ConvertUtil.GetListsByType<BaseEntity>(typeof(List<>), subType, entities);
                                content.Setter(entity, obj);
                            }
                            else
                            {
                                throw new BaseSqlException(" subColumn " + relationColumn + " is not defined in Model!");
                            }

                        }
                        else
                        {
                            throw new BaseSqlException(" type " + subType.Name + " is not defined subEntity as ManyToOne!");
                        }
                    }
                }
            }
        }
        internal static void ConstructEntity(List<Dictionary<string, object>> list, Tuple<EntityContent, List<FieldContent>> tuple, object entity)
        {
            if (!list.IsNullOrEmpty())
            {
                if (list.Count > 1)
                {
                    throw new BaseSqlException("id not unique");
                }
                Dictionary<string, object> map = list[0];
                List<string> columns = map.Keys.ToList();
                foreach (FieldContent fieldContent in tuple.Item2)
                {
                    if (!fieldContent.IsOneToMany && !fieldContent.IsManyToOne && !fieldContent.IsOneToMany)
                    {
                        if (DaoUtils.HasColumn(columns, fieldContent.PropertyName, out string? dbColName) && !string.IsNullOrWhiteSpace(dbColName) && map.TryGetValue(dbColName, out object? value))
                        {
                            if (!Convert.IsDBNull(value))
                            {
                                fieldContent.Setter(entity, ConvertUtil.ParseByType(fieldContent.ParamType, value));
                            }
                        }
                    }
                }
            }
        }
        internal static void RegisterExists(AbstractDbContext context, Type[] types)
        {
            if (!types.IsNullOrEmpty())
            {
                foreach (Type type in types)
                {
                    if (context._entityMap.TryGetValue(type, out _))
                    {
                        continue;
                    }
                    Trace.Assert(type.IsSubclassOf(typeof(BaseEntity)), "Type must sub class of BaseEntity");
                    EntityContent content = EntityReflectUtils.GetEntityInfo(type);
                    List<FieldContent> fields = EntityReflectUtils.GetFieldsContent(type);
                    Dictionary<string, FieldContent> fieldMap = EntityReflectUtils.GetFieldsMap(type);
                    IEnumerable<FieldContent>? pkList = fields.Where(x => x.IfPrimary);
                    FieldContent? pkColumn = !pkList.IsNullOrEmpty() ? pkList.First() : null;
                    if (pkColumn == null)
                    {
                        LogUtils.Error($"Entity {type.Name} does not have primary key,Skipped");
                        continue;
                    }
                    using IEnumerator<FieldContent> enumerator = fields.Where(x => x.IsManyToOne).GetEnumerator();
                    while (enumerator.MoveNext())
                    {
                        FieldContent oneToManyColumn = enumerator.Current;
                        if (context._subTypeMap.TryGetValue(oneToManyColumn.ParentEntity, out List<Type>? subTypes))
                        {
                            subTypes.Add(type);
                        }
                        else
                        {
                            context._subTypeMap.TryAdd(oneToManyColumn.ParentEntity, [type]);
                        }
                    }
                    context._entityPkMap.TryAdd(type, pkColumn);
                    context._entityMap.TryAdd(type, Tuple.Create(content, fields));
                    context._fieldContentMap.TryAdd(type, fieldMap);
                }
            }
        }
        internal static int TakeAction(AbstractDbContext context, IAdoDao dao, DbCommand command, EffectEntry entry)
        {
            int effectRow = 0;
            switch (entry.EffectType)
            {
                case EFFECTTYPE.Insert:
                    InsertSegment segment = SqlUtils.GetInsertSegment(dao, entry.Entity);
                    effectRow = DoInsert(context, dao, command, segment, entry.Entity);
                    break;
                case EFFECTTYPE.Update:
                    UpdateSegment updateSegment = SqlUtils.GetUpdateSegment(dao, entry.OriginEntity, entry.Entity);
                    effectRow = DoUpdate(context, dao, command, updateSegment, entry.Entity);
                    break;
                case EFFECTTYPE.Delete:
                    effectRow = DoDelete(dao, command, entry.Entity.GetType(), entry.PkList);
                    break;
                case EFFECTTYPE.DeleteLogic:

                    break;

            }
            return effectRow;
        }
        internal static int DoInsert(AbstractDbContext context, IAdoDao dao, DbCommand command, InsertSegment segment, BaseEntity superEntity)
        {
            int effectRow = 0;
            if (Log.IsEnabled(LogEventLevel.Debug))
            {
                Log.Debug("SaveChanges with Sql {InsertSql}", segment.InsertSql);
            }
            effectRow = context.IncrementExecute(effectRow, dao.SaveEntity(command, superEntity, segment));
            //One to Many Insert
            effectRow += DoSaveRelation(context, dao, command, superEntity);
            return effectRow;
        }
        internal static int DoUpdate(AbstractDbContext context, IAdoDao dao, DbCommand command, UpdateSegment updateSegment, BaseEntity superEntity)
        {
            int effectRow = 0;
            effectRow = context.IncrementExecute(effectRow, dao.UpdateEntity(command, updateSegment));
            //OneToMany Update
            //delete recursive Old and Insert New
            effectRow += DoSaveRelation(context, dao, command, superEntity);
            return effectRow;
        }
        internal static int DoSaveRelation(AbstractDbContext context, IAdoDao dao, DbCommand command, BaseEntity superEntity)
        {
            int effectRow = 0;
            Type entityType = superEntity.GetType();
            List<FieldContent> fields = EntityReflectUtils.GetFieldsContent(entityType);
            IEnumerable<FieldContent> oneToManys = fields.Where(x => x.IsOneToMany && (x.Cascade == CascadeType.PERSIST || x.Cascade == CascadeType.MERGE || x.Cascade == CascadeType.ALL));
            var fieldContents = oneToManys.ToList();
            if (!fieldContents.IsNullOrEmpty())
            {
                FieldContent pkColumn = EntityReflectUtils.GetPrimaryKey(superEntity.GetType());
                object? id = pkColumn.Getter(superEntity);
                Trace.Assert(id != null);
                foreach (FieldContent content in fieldContents.ToList())
                {
                    List<dynamic>? list = content.Getter(superEntity) as List<dynamic>;
                    string subColumn = content.RelationColumn;
                    if (list != null && !list.IsNullOrEmpty())
                    {
                        Type subType = list.GetType().GetGenericArguments()[0];
                        //remove origin
                        Tuple<string, List<DbParameter>> tuple = SqlUtils.GetRemoveCondition(dao, subType, content.RelationColumn, Constants.SqlOperator.EQ, [id]);
                        dao.Execute(command, tuple.Item1, tuple.Item2.ToArray());

                        Dictionary<string, FieldContent> subFieldMap = EntityReflectUtils.GetFieldsMap(subType);
                        if (!subFieldMap.TryGetValue(subColumn, out FieldContent? realtionContent))
                        {
                            throw new BaseSqlException("reference column " + subColumn + " not defined in entity " + subType.Name);
                        }
                        FieldContent subPkColumn = EntityReflectUtils.GetPrimaryKey(subType);
                        foreach (object voObj in list)
                        {
                            var sid = subPkColumn.Getter(voObj);
                            BaseEntity? subEntity = voObj as BaseEntity;
                            Trace.Assert(subEntity != null);
                            //数据存在
                            if (sid != null)
                            {
                                if (content.Cascade.Equals(CascadeType.PERSIST) || content.Cascade.Equals(CascadeType.ALL))
                                {
                                    throw new BaseSqlException("id " + id + " already in subType " + subType.Name + ",PRESIST OR ALL INSERT FAILED!");
                                }
                                realtionContent.Setter(subEntity, id);
                                BaseEntity origin = context.GetByIdSimple(subType, sid);
                                UpdateSegment updateSegment1 = SqlUtils.GetUpdateSegment(dao, origin, subEntity);
                                if (updateSegment1.UpdateRequired)
                                {
                                    effectRow = context.IncrementExecute(effectRow,
                                        dao.UpdateEntity(command, updateSegment1));
                                }
                            }
                            else
                            {
                                //找到子表关联字段
                                realtionContent.Setter(subEntity, id);
                                InsertSegment segment1 = SqlUtils.GetInsertSegment(dao, subEntity);
                                effectRow = context.IncrementExecute(effectRow, dao.SaveEntity(command, subEntity, segment1));
                            }

                        }
                    }
                }
            }
            return effectRow;
        }
        internal static int DoDelete(IAdoDao dao, DbCommand command, Type superEntityType, List<object> pkList)
        {
            int effectRow = 0;
            char prefix = SqlUtils.GetParameterPrefix(dao);
            StringBuilder removeBuilder = new(SqlUtils.GetRemovePkSql(superEntityType));
            StringBuilder idsBuilder = new();
            DbParameter[] parameters = new DbParameter[pkList.Count];
            if (!pkList.IsNullOrEmpty())
            {
                for (int i = 0; i < pkList.Count; i++)
                {
                    string paramName = prefix + (i + 1).ToString();
                    idsBuilder.Append(paramName).Append(',');
                    parameters[i] = dao.GetDialect().WrapParameter(i + 1, pkList[i]);
                }
            }
            string removeSql = removeBuilder.Append(idsBuilder.ToString()[..(idsBuilder.Length - 1)]).Append(')').ToString();

            effectRow += dao.Execute(command, removeSql, parameters);

            List<FieldContent> fields = EntityReflectUtils.GetFieldsContent(superEntityType);
            IEnumerable<FieldContent> oneToManys = fields.Where(x => x.IsOneToMany && (x.Cascade == CascadeType.REMOVE || x.Cascade == CascadeType.ALL));
            var fieldContents = oneToManys.ToList();
            if (!fieldContents.IsNullOrEmpty())
            {
                foreach (FieldContent content in fieldContents)
                {
                    string subColumn = content.RelationColumn;
                    Type subType = content.ParamType.GetGenericArguments()[0];
                    Dictionary<string, FieldContent> subFieldMap = EntityReflectUtils.GetFieldsMap(subType);
                    if (!subFieldMap.TryGetValue(subColumn, out FieldContent? relationContent))
                    {
                        throw new BaseSqlException("refrence column " + subColumn + " not defined in entity " + subType.Name);
                    }
                    Tuple<string, List<DbParameter>> tuple1 = SqlUtils.GetRemoveCondition(dao, subType, relationContent.FieldName, Constants.SqlOperator.IN, [pkList]);
                    effectRow += dao.Execute(command, tuple1.Item1, tuple1.Item2.ToArray());
                }
            }
            return effectRow;
        }
        internal static PageDTO<V> QueryPage<V>(IAdoDao dao, PageQuery? query, string rawSql, Action<DbCommand> parameterAction)
        {
            if (query != null)
            {
                string querySql = dao.GetDialect().GeneratePageSql(rawSql, query);
                LogUtils.Debug($"queryPage Sql {querySql}");
                string countSql = dao.GetDialect().GenerateCountSql(rawSql);

                using (DbConnection connection = dao.GetDialect().GetDbConnection(dao.GetConnectString()))
                {
                    connection.Open();
                    using (DbCommand command = dao.GetDialect().GetDbCommand(connection, countSql))
                    {
                        parameterAction.Invoke(command);
                        int totalCount = dao.QueryByInt(command);
                        command.CommandText = querySql;
                        List<V>? list = [];
                        if (typeof(V).IsSubclassOf(typeof(BaseEntity)))
                        {
                            list = dao.QueryModelsBySql<V>(command, []);
                        }
                        else
                        {
                            list = dao.QueryBySql(command, typeof(V), querySql) as List<V>;
                        }
                        Trace.Assert(list != null);
                        PageDTO<V> ret = new(totalCount, query.PageSize, query.CurrentPage, list);
                        return ret;
                    }
                }
            }
            return new PageDTO<V>(0, 0);
        }

    }
}
