using Frameset.Core.Annotation;
using Frameset.Core.Common;
using Frameset.Core.Dao.Meta;
using Frameset.Core.Dao.Utils;
using Microsoft.IdentityModel.Tokens;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;
using System.IO;
using System.Text;

namespace Frameset.Core.Utils
{
    public static class ModelSqlGenerator
    {
        public static void GenerateSql(Constants.DbType dbType, AbstractSqlDialect dialect, Stream stream, Dictionary<string, object>? additionalCfgMap = null)
        {
            List<Type> allTypes = ClassUtils.ScanTypesWithAttribute(typeof(MappingEntityAttribute), (t) => t.GetCustomAttributes(typeof(MappingEntityAttribute), false).Length > 0 || t.GetCustomAttributes(typeof(TableAttribute), false).Length > 0); ;
            using (StreamWriter writer = new StreamWriter(stream))
            {
                foreach (Type type in allTypes)
                {
                    EntityContent content = EntityReflectUtils.GetEntityInfo(type);
                    if (type != null)
                    {
                        List<FieldContent> fields = EntityReflectUtils.GetFieldsContent(type);
                        if (!fields.IsNullOrEmpty())
                        {
                            writer.WriteLine(GenerateCreatSql(content, fields, dialect, additionalCfgMap));
                        }
                    }
                }
            }
        }

        internal static string GenerateCreatSql(EntityContent entityContent, IList<FieldContent> fields, AbstractSqlDialect dialect, Dictionary<string, object>? additionalCfgMap)
        {
            StringBuilder builder = new StringBuilder();
            builder.Append("CREATE TABLE ").Append(entityContent.GetTableName()).Append("(\n");
            foreach (FieldContent field in fields)
            {
                if (!field.IsManyToOne && !field.IsOneToMany)
                    builder.Append(dialect.GetFieldDefineScript(field)).Append(",\n");
            }
            builder.Remove(builder.Length - 2, 2).Append(");\n");
            if (!additionalCfgMap.IsNullOrEmpty())
            {
                dialect.AppendAdditionalScript(builder, additionalCfgMap);
            }
            return builder.ToString();

        }
    }
}
