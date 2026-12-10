using Frameset.Core.Context;
using Microsoft.IdentityModel.Tokens;
using System;
using System.Collections.Generic;
using System.Text;

namespace Frameset.Core.Dao.Utils
{
    public class EntityContent
    {
        public string TableName
        {
            get; internal set;
        } = string.Empty;
        public Type EntityType
        {
            get; internal set;
        }
        public string? Schema
        {
            get;
            set;
        }
        public string DsName
        {
            get; internal set;
        } = string.Empty;

        public HashSet<Type> ParentEntitys
        {
            get; set;
        } = [];
        public bool IfExplicit
        {
            get; set;
        } = false;
        public List<string> PrimaryKeys
        {
            get; internal set;
        } = [];
        public Dictionary<string, List<string>> Constraints
        {
            get; internal set;
        } = [];

        public EntityContent(Type className, string tableName, string? schema, string? dsName)
        {
            this.EntityType = className;
            this.TableName = tableName;
            if (!string.IsNullOrWhiteSpace(schema))
            {
                Schema = schema;
            }
            if (!string.IsNullOrWhiteSpace(dsName))
            {
                DsName = dsName;
            }
            else
            {
                DsName = DbContextFactory.CONTEXTDEFAULTNAME;
            }
        }
        public string GetTableName()
        {
            StringBuilder builder = new StringBuilder();
            if (!Schema.IsNullOrEmpty())
            {
                builder.Append(Schema).Append('.');
            }
            builder.Append(TableName);
            return builder.ToString();
        }
    }
}
