using Frameset.Core.Common;

namespace Frameset.Core.Dao.Meta
{
    public static class SqlDialectHelper
    {
        internal static Constants.MetaType GetMetaType(string cmpTypeLower)
        {
            Constants.MetaType metaType = Constants.MetaType.NONE;
            switch (cmpTypeLower)
            {
                case "smallint":
                case "tinyint":
                case "mediumint":
                    metaType = Constants.MetaType.SHORT;
                    break;
                case "int":
                case "int4":
                case "integer":
                    metaType = Constants.MetaType.INTEGER;
                    break;
                case "bigint":
                case "int8":
                    metaType = Constants.MetaType.LONG;
                    break;
                case "real":
                case "float":
                case "float4":
                case "binary_float":
                    metaType = Constants.MetaType.FLOAT;
                    break;
                case "double":
                case "binary_double":
                case "float8":
                    metaType = Constants.MetaType.DOUBLE;
                    break;
                case "numeric":
                case "decimal":
                    metaType = Constants.MetaType.NUMERIC;
                    break;
                case "bool":
                case "boolean":
                case "bit":
                    metaType = Constants.MetaType.BOOLEAN;
                    break;
                case "char":
                case "nchar":
                    metaType = Constants.MetaType.CHAR;
                    break;
                case "time":
                case "date":
                case "datetime":
                    metaType = Constants.MetaType.DATE;
                    break;
                case "timestamp":
                    metaType = Constants.MetaType.TIMESTAMP;
                    break;
                case "text":
                case "clob":
                case "nclob":
                case "tinytext":
                case "meidumtext":
                case "longtext":
                case "json":
                case "jsonb":
                case "xml":
                    metaType = Constants.MetaType.CLOB;
                    break;
                case "blob":
                case "raw":
                case "bytea":
                case "binary":
                case "varbinary":
                case "tinyblob":
                case "meidumblob":
                case "longblob":
                    metaType = Constants.MetaType.BLOB;
                    break;
                default:
                    metaType = Constants.MetaType.STRING;
                    break;
            }
            return metaType;
        }
        internal static Constants.SqlType GeSqlType(string cmpTypeLower)
        {
            Constants.SqlType metaType = Constants.SqlType.NONE;
            switch (cmpTypeLower)
            {
                case "smallint":
                case "tinyint":
                case "mediumint":
                    metaType = Constants.SqlType.SMALLINT;
                    break;
                case "int":
                case "int4":
                case "integer":
                    metaType = Constants.SqlType.INTEGER;
                    break;
                case "bigint":
                case "int8":
                    metaType = Constants.SqlType.BIGINT;
                    break;
                case "real":
                case "float":
                case "float4":
                case "binary_float":
                    metaType = Constants.SqlType.FLOAT;
                    break;
                case "double":
                case "binary_double":
                case "float8":
                    metaType = Constants.SqlType.DOUBLE;
                    break;
                case "numeric":
                    metaType = Constants.SqlType.NUMERIC;
                    break;
                case "decimal":
                    metaType = Constants.SqlType.DECIMAL;
                    break;
                case "bit":
                case "bool":
                case "boolean":
                    metaType = Constants.SqlType.BOOLEAN;
                    break;
                case "char":
                    metaType = Constants.SqlType.CHAR;
                    break;
                case "nchar":
                    metaType = Constants.SqlType.NCHAR;
                    break;
                case "time":
                case "date":
                case "datetime":
                    metaType = Constants.SqlType.DATETIME;
                    break;
                case "timestamp":
                    metaType = Constants.SqlType.TIMESTAMP;
                    break;
                case "json":
                case "jsonb":
                    metaType = Constants.SqlType.JSON;
                    break;
                case "text":
                case "clob":
                case "tinytext":
                case "meidumtext":
                case "longtext":
                    metaType = Constants.SqlType.CLOB;
                    break;
                case "xml":
                    metaType = Constants.SqlType.XML;
                    break;
                case "nclob":
                    metaType = Constants.SqlType.NCLOB;
                    break;
                case "raw":
                case "bytea":
                case "binary":
                    metaType = Constants.SqlType.BINARY;
                    break;
                case "varbinary":
                    metaType = Constants.SqlType.VARBINARY;
                    break;

                case "blob":
                case "tinyblob":
                case "meidumblob":
                case "longblob":
                    metaType = Constants.SqlType.BLOB;
                    break;
                case "nvarchar":
                    metaType = Constants.SqlType.NVARCHAR;
                    break;
                default:
                    metaType = Constants.SqlType.VARCHAR;
                    break;
            }
            return metaType;
        }

    }
}
