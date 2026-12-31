using System;
using System.Collections.Generic;

namespace Frameset.Core.Common
{
    public class Constants
    {
        public enum DbType
        {
            Unknow = -1,
            Mysql = 1,
            Oracle,
            Postgres,
            DB2,
            SqlServer,
            Sybase,
            ClickHouse,
            Informix,
            Greenplum,
            SybaseIq,
            SqlLite,
            Access,
            H2
        }
        public enum MetaType
        {
            NONE = -1,
            SHORT = 1,
            INTEGER,
            LONG,
            FLOAT,
            DOUBLE,
            DATE,
            TIMESTAMP,
            STRING,
            BOOLEAN,
            CHAR,
            CLOB,
            BLOB,
            NUMERIC,
            FORMULA,
            IMAGE
        }
        public enum SqlType
        {
            NONE = -1,
            SMALLINT = 1,
            INTEGER,
            BIGINT,
            REAL,
            FLOAT,
            DOUBLE,
            DECIMAL,
            NUMERIC,
            CHAR,
            NCHAR,
            VARCHAR,
            NVARCHAR,
            VARBINARY,
            BINARY,
            CLOB,
            NCLOB,
            BLOB,
            BOOLEAN,
            DATETIME,
            TIMESTAMP,
            ARRAY,
            LONGVARCHR,
            LONGVARBINARY,
            LONGNVARCHAR,
            JSON,
            XML
        }
        public enum SqlOperator
        {
            EQ,
            NE,
            GT,
            LT,
            GE,
            LE,
            BT,
            IN,
            NOTIN,
            LIKE,
            LLIKE,
            RLIKE,
            EXISTS,
            NOTEXISTS,
            NOTNULL,
            ISNULL,
            UNION,
            UNIONALL
        }
        public enum FileSystemType
        {
            LOCAL,
            FTP,
            SFTP,
            SMB,
            HDFS,
            S3,
            ALIYUN,
            TENCENTCOS,
            QINIU,
            BOS,
            OBS,
            MINIO
        }
        public enum ResourceType
        {
            NONE,
            KAFAK,
            RABITMQ,
            ZEROQ,
            MONGODB,
            CASSANDRA
        }
        public enum FileFormatType
        {
            CSV,
            XML,
            XLSX,
            ARFF,
            JSON,
            AVRO,
            ORC,
            PARQUET,
            PROTO,
            ARROW
        }
        public enum JoinType
        {
            INNER,
            LEFT,
            RIGHT,
            FULLOUTTER
        }
        public enum CycleType
        {
            HOUR,
            DAY,
            MONTH,
            XUN,
            SEASON,
            YEAR
        }
        public enum ProcedureParamType
        {
            IN = 1,
            OUT,
            RETVAL,
            CURSOR
        }
        public static readonly List<String> DBTYPES = ["Mysql", "Oracle", "Postgres", "db2", "SqlServer", "Sybase", "ClickHouse"];
        public static MetaType MetaTypeof(string columnType)
        {
            MetaType metaType = MetaType.STRING;
            foreach (MetaType type in Enum.GetValues(typeof(MetaType)))
            {
                if (string.Equals(type.ToString(), columnType, StringComparison.OrdinalIgnoreCase))
                {
                    metaType = type;
                    break;
                }
            }
            return metaType;
        }
        public static ProcedureParamType DbProcTypeof(int selection)
        {
            ProcedureParamType retType = ProcedureParamType.IN;
            foreach (ProcedureParamType type in Enum.GetValues(typeof(ProcedureParamType)))
            {
                if (selection == (int)type)
                {
                    retType = type;
                    break;
                }
            }
            return retType;
        }

        public static MetaType MetaTypeOfType(Type targetType)
        {
            MetaType metaType;
            if (targetType.IsGenericType && targetType.GetGenericTypeDefinition() == typeof(Nullable<>))
            {
                targetType = targetType.GetGenericArguments()[0];
            }
            if (targetType.IsEnum)
            {
                metaType = MetaType.STRING;
                return metaType;
            }
            switch (Type.GetTypeCode(targetType))
            {
                case TypeCode.Int32:
                    metaType = MetaType.INTEGER;
                    break;
                case TypeCode.Int16:
                    metaType = MetaType.SHORT;
                    break;
                case TypeCode.Int64:
                    metaType = MetaType.LONG;
                    break;
                case TypeCode.DateTime:
                    metaType = MetaType.DATE;
                    break;
                case TypeCode.Boolean:
                    metaType = MetaType.BOOLEAN;
                    break;
                case TypeCode.Double:
                    metaType = MetaType.DOUBLE;
                    break;
                case TypeCode.Decimal:
                    metaType = MetaType.DOUBLE;
                    break;
                case TypeCode.Single:
                    metaType = MetaType.FLOAT;
                    break;
                default:
                    if (targetType.Equals(typeof(byte[])))
                    {
                        metaType = MetaType.BLOB;
                    }
                    else if (targetType.Equals(typeof(DateTimeOffset)))
                    {
                        metaType = MetaType.TIMESTAMP;
                    }
                    else
                    {
                        metaType = MetaType.STRING;
                    }
                    break;
            }
            return metaType;
        }

        public static Type MetaTypeToType(MetaType metaType)
        {
            return metaType switch
            {
                MetaType.LONG => typeof(long),
                MetaType.SHORT => typeof(short),
                MetaType.STRING => typeof(string),
                MetaType.FLOAT => typeof(float),
                MetaType.INTEGER => typeof(int),
                MetaType.TIMESTAMP => typeof(DateTime),
                MetaType.DATE => typeof(DateTime),
                MetaType.CHAR => typeof(string),
                MetaType.BLOB => typeof(byte[]),
                MetaType.CLOB => typeof(string),
                MetaType.DOUBLE => typeof(double),
                MetaType.BOOLEAN => typeof(bool),
                _ => typeof(string)
            };
        }

        public static DbType DbTypeOf(string dbType)
        {
            DbType retType = DbType.Unknow;
            foreach (DbType type in Enum.GetValues(typeof(DbType)))
            {
                if (string.Equals(type.ToString(), dbType, StringComparison.OrdinalIgnoreCase))
                {
                    retType = type;
                    break;
                }

            }
            return retType;
        }
        public static FileSystemType FsTypeOf(string resourceType)
        {
            FileSystemType resType = FileSystemType.LOCAL;
            foreach (FileSystemType rtype in Enum.GetValues(typeof(FileSystemType)))
            {
                if (rtype.ToString().ToUpper().Equals(resourceType.ToUpper()))
                {
                    resType = rtype;
                    break;
                }
            }
            return resType;
        }
        public static ResourceType ResTypeOf(string resourceType)
        {
            ResourceType resType = ResourceType.NONE;
            foreach (ResourceType rtype in Enum.GetValues(typeof(ResourceType)))
            {
                if (string.Equals(rtype.ToString(), resourceType, StringComparison.OrdinalIgnoreCase))
                {
                    resType = rtype;
                    break;
                }
            }
            return resType;
        }
        public static FileFormatType FileFormatTypeOf(string resourceType)
        {
            FileFormatType resType = FileFormatType.CSV;
            foreach (FileFormatType rtype in Enum.GetValues(typeof(FileFormatType)))
            {
                if (string.Equals(resourceType, rtype.ToString(), StringComparison.OrdinalIgnoreCase))
                {
                    resType = rtype;
                    break;
                }
            }
            return resType;
        }
        public static FileSystemType FileSystemTypeOf(string systemType)
        {
            FileSystemType fsType = FileSystemType.LOCAL;
            foreach (FileSystemType rtype in Enum.GetValues(typeof(FileSystemType)))
            {
                if (string.Equals(systemType, rtype.ToString(), StringComparison.OrdinalIgnoreCase))
                {
                    fsType = rtype;
                    break;
                }
            }
            return fsType;
        }
        public static SqlOperator Parse(string cmpOper)
        {
            return cmpOper.ToLower().Trim() switch
            {
                ">" => SqlOperator.GT,
                "<" => SqlOperator.LT,
                ">=" => SqlOperator.GE,
                "<=" => SqlOperator.LE,
                "in" => SqlOperator.IN,
                "between" => SqlOperator.BT,
                "<>" => SqlOperator.NE,
                "notin" => SqlOperator.NOTIN,
                "exists" => SqlOperator.EXISTS,
                "notexists" => SqlOperator.NOTEXISTS,
                "like" => SqlOperator.LIKE,
                "llike" => SqlOperator.LLIKE,
                "rlike" => SqlOperator.RLIKE,
                "union" => SqlOperator.UNION,
                "unionall" => SqlOperator.UNIONALL,
                "null" => SqlOperator.ISNULL,
                "notnull" => SqlOperator.NOTNULL,
                _ => SqlOperator.EQ
            };
        }
        public static string OperatorValue(SqlOperator sqlOperator)
        {
            return sqlOperator switch
            {
                SqlOperator.EQ => "=",
                SqlOperator.LT => "<",
                SqlOperator.LE => "<=",
                SqlOperator.GT => ">",
                SqlOperator.GE => ">=",
                SqlOperator.BT => "BETWEEN",
                SqlOperator.NE => "<>",
                SqlOperator.IN => " IN ",
                SqlOperator.NOTIN => " NOT IN ",
                SqlOperator.LIKE => " LIKE ",
                SqlOperator.LLIKE => " LIKE ",
                SqlOperator.RLIKE => " LIKE ",
                SqlOperator.EXISTS => " EXISTS ",
                SqlOperator.NOTEXISTS => " NOT EXISTS",
                SqlOperator.NOTNULL => "",
                SqlOperator.ISNULL => "",
                SqlOperator.UNION => " UNION ",
                SqlOperator.UNIONALL => " UNION ALL ",
                _ => "="
            };

        }
        public static string GetJoinType(JoinType joinType)
        {
            return joinType switch
            {
                JoinType.INNER => " INNER ",
                JoinType.LEFT => " LEFT ",
                JoinType.RIGHT => " RIGHT ",
                JoinType.FULLOUTTER => " OUTTER ",
                _ => " INNER "
            };
        }
        public static string GetMetaTypeProtoBufType(Type targetType)
        {
            return Type.GetTypeCode(targetType) switch
            {
                TypeCode.Int64 => "int64",
                TypeCode.Int32 => "int32",
                TypeCode.Int16 => "int32",
                TypeCode.Single => "float",
                TypeCode.Double => "double",
                TypeCode.DateTime => "int64",
                TypeCode.SByte => "bytes",
                TypeCode.Boolean => "bool",
                TypeCode.String => "string",
                TypeCode.Object => throw new ArgumentException("object serailize not supported!"),
                _ => "string"
            };

        }
        public static readonly string FSTYPECOLUMN = "fsType";
        public static readonly string DBTYPECOLUMN = "dbType";
        public static readonly string VALID = "1";
        public static readonly string INVALID = "0";
        public static readonly int VALID_INT = 1;
        public static readonly int INVALID_INT = 0;
        public static readonly string TRUEVALUE = "true";
        public static readonly string FALSEVALUE = "false";
        public static readonly string LINK_AND = "AND";
        public static readonly string LINK_OR = "OR";
        public static readonly string SQL_AND = " AND ";
        public static readonly string SQL_OR = " OR ";
        public static readonly string SQL_AS = " AS ";
        public static readonly string SQL_EQ = "=";
        public static readonly string SQL_SELECT = "SELECT ";
        public static readonly string SQL_FROM = " FROM ";
        public static readonly string SQL_HAVING = " HAVING ";
        public static readonly string SQL_JOIN = " JOIN ";
        public static readonly string SQL_ON = " ON ";
        public static readonly string SQL_IN = " IN ";
        public static readonly string SQL_NOTIN = " NOT IN ";
        public static readonly string SQL_GROUPBY = " GROUP BY ";
        public static readonly string SQL_WHERE = " WHERE ";
        public static readonly string SQL_ORDERBY = " ORDER BY ";
        public static readonly string WHERECAUSE = "WHERE";
        public static readonly string HAVING = "HAVING";
        public static readonly string GROUPBY = "GROUP BY";
        public static readonly string ORDERBY = "ORDER BY";
        public static readonly string SELECT = "SELECT";
        public static readonly string UPDATE = "UPDATE";
        public static readonly string DELETE = "DELETE";
        public static readonly string COUNT = "COUNT";
        public static readonly string ALTER_TABLE = "ALERT TABLE ";
        public static readonly string SELECTCOLUMS = "SELECTCOLUMNS";
        public static readonly string NEWCOLUMN = "NEWCOLUMN";
        public static readonly string SUM = "SUM";
        public static readonly string AVG = "AVG";
        public static readonly string MAX = "MAX";
        public static readonly string MIN = "MIN";
        public static readonly string CONCAT = "CONCAT";
        public static readonly string CASE = "CASE";
        public static readonly string CONFIG_TYPE_YAML = "yaml";
        public static readonly string CONFIG_TYPE_JSON = "json";
        public static readonly string DISCOVERY_TYPE_CONSUL = "consul";
        public static readonly string DISCOVERY_TYPE_NACOS = "nacos";
        public static readonly char CHAR_POINTSEP = ',';
        public static readonly char CHAR_POINT = '.';
        public static readonly char CHAR_LEFTCLAUSE = '(';
        public static readonly char CHAR_RIHGTCLAUSE = ')';
        public static readonly char CHAR_EQ = '=';
        public static readonly char CHAR_AT = '@';
        public static readonly char CHAR_PERCENT = '%';
        public static readonly string VERIFYMETADATA = "verifyMeta";
        public static readonly string OPTIONS = "options";
        public static readonly string SCHEMA = "schema";
        public static readonly string DEFAULT_DIALECT = "Mysql";
        public static readonly string DEFAULTDSNAME = "core";

        public static readonly List<string> IGNOREPARAMS = [WHERECAUSE, HAVING, GROUPBY, ORDERBY, SELECTCOLUMS, NEWCOLUMN];
        public static readonly List<string> SQLFUNCTIONS = [SUM, AVG, MAX, MIN, CASE, CONCAT, "UPPER", "LOWER", "LEN", "ROUND", "SUBSTR", "NOW", "SYSDATE", "FORMAT", "EXP", "TRIM", "LTRIM", "RTIME", "DATE", "MONTH", "DAY", "TO_DATE", "COALESCE", "CAST"];
        public static readonly List<string> SQLOPERATORS = ["(", ")", "*", "/", "+", "-"];
    }
}
