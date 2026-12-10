using Frameset.Core.Common;
using Frameset.Core.Dao.Utils;
using Frameset.Core.Exceptions;
using Frameset.Core.Utils;
using Microsoft.IdentityModel.Tokens;
using Serilog;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Common;
using System.IO;
using System.Linq;
using System.Reflection;


namespace Frameset.Core.Dao
{
    public static class DataMetaUtils
    {
        private static readonly Dictionary<string, string> constraintsQuerys = [];
        static DataMetaUtils()
        {
            string resourceName = "Frameset.Resources.configQuery.xml";
            Assembly _assembly = Assembly.GetExecutingAssembly();
            using Stream? stream = _assembly.GetManifestResourceStream(resourceName);
            if (stream == null)
            {
                throw new NotFoundException("resource configQuery.xml Missing");
            }
            XmlUtils.ReadConfigDict(stream, "SQLS", "ID", constraintsQuerys);
        }
        public static List<ColumnMeta> GetTableColumns(IAdoDao dao, DbConnection connection, string tableName)
        {
            List<ColumnMeta> list = [];
            Constants.DbType dbType = Constants.DbTypeOf(dao.GetDbTypeStr());
            try
            {
                connection.Open();
                string?[] restrictionValues = GetRestrictions(dao, tableName);
                DataTable tables = connection.GetSchema("Columns", restrictionValues);
                list = dao.GetDialect().GetMeta(tables);
                if (!list.IsNullOrEmpty() && dbType != Constants.DbType.Mysql)
                {
                    Dictionary<string, string> commentDict = GetComment(dao, connection, tableName);
                    FillColumnComment(commentDict, list, (meta, comment) => meta.Comment = comment);
                }
            }
            catch (Exception ex)
            {
                throw new OperationFailedException(ex.Message, ex);
            }
            return list;
        }

        private static string?[] GetRestrictions(IAdoDao dao, string tableName)
        {
            Constants.DbType dbType = Constants.DbTypeOf(dao.GetDbTypeStr());
            string?[] restrictions = new string[4];
            switch (dbType)
            {
                case Constants.DbType.Mysql:
                case Constants.DbType.Sybase:
                    restrictions[1] = dao.Catalog;
                    restrictions[2] = tableName;
                    break;
                case Constants.DbType.DB2:
                    restrictions[1] = dao.Catalog.ToUpperInvariant();
                    restrictions[2] = tableName.ToUpperInvariant();
                    break;
                case Constants.DbType.Oracle:
                    restrictions[0] = dao.Catalog.ToUpperInvariant();
                    restrictions[1] = tableName.ToUpperInvariant();
                    break;
                case Constants.DbType.SqlServer:
                case Constants.DbType.Postgres:
                    restrictions[0] = dao.Catalog;
                    restrictions[2] = tableName;
                    break;
                case Constants.DbType.ClickHouse:
                    throw new NotSupportedException("ClickHouse can not get meta");
                default:
                    throw new NotSupportedException("Not supported");
            }
            return restrictions;
        }
        public static List<TableMeta> GetTables(IAdoDao dao, DbConnection connection)
        {
            List<TableMeta> list = [];
            try
            {
                string[] restrictionValues = new string[2];
                restrictionValues[1] = dao.Catalog;
                DataTable tables = connection.GetSchema("Tables", restrictionValues);
                foreach (DataRow row in tables.Rows)
                {
                    TableMeta meta = new TableMeta();
                    string? tableName = row["TABLE_NAME"].ToString();
                    if (!string.IsNullOrWhiteSpace(tableName))
                    {
                        meta.TableName = tableName;
                    }
                    if (row["TABLE_SCHEMA"] != DBNull.Value)
                    {
                        string? selectSchema = row["TABLE_SCHEMA"].ToString();
                        if (!string.IsNullOrWhiteSpace(selectSchema))
                        {
                            meta.Schema = selectSchema;
                        }
                    }
                    if (row["TABLE_COMMENT"] != DBNull.Value)
                    {
                        string? comment = row["TABLE_COMMENT"].ToString();
                        if (!string.IsNullOrWhiteSpace(comment))
                        {
                            meta.Remark = comment;
                        }
                    }

                    list.Add(meta);
                }
            }
            catch (Exception ex)
            {
                Log.Error("{Message}", ex.Message);
            }
            return list;
        }
        public static Dictionary<string, string> GetComment(IAdoDao dao, DbConnection connection, string tableName)
        {
            Constants.DbType dbType = Constants.DbTypeOf(dao.GetDbTypeStr());
            string key = $"Comment{dbType}";
            char paramPrefix = SqlUtils.GetParameterPrefix(dao);
            Dictionary<string, string> dict = [];
            if (constraintsQuerys.TryGetValue(key, out string? querySql))
            {
                if (connection.State == ConnectionState.Closed)
                {
                    connection.Open();
                }
                try
                {
                    using DbCommand command = connection.CreateCommand();
                    command.CommandText = querySql;
                    command.Parameters.Add(dao.GetDialect().WrapParameter($"{paramPrefix}schema", dao.GetCurrentSchema()));
                    command.Parameters.Add(dao.GetDialect().WrapParameter($"{paramPrefix}table", tableName));
                    using DbDataReader reader = command.ExecuteReader();
                    while (reader.Read())
                    {
                        dict.TryAdd(GetValueIgnoreCase(reader, "COLUMN_NAME").ToString()!, GetValueIgnoreCase(reader, "COLUMN_COMMENT").ToString()!);
                    }
                }
                catch (Exception ex)
                {
                    Log.Error("{Message}", ex.Message);
                }
            }
            return dict;
        }

        public static List<DbConstraint> GetConstraintBySql(IAdoDao dao, DbConnection connection, string tableName)
        {
            Constants.DbType dbType = Constants.DbTypeOf(dao.GetDbTypeStr());

            List<DbConstraint> constraints = [];
            char paramPrefix = SqlUtils.GetParameterPrefix(dao);
            try
            {
                if (connection.State == ConnectionState.Closed)
                {
                    connection.Open();
                }
                using DbCommand command = connection.CreateCommand();
                string querySql = constraintsQuerys["Constraints"];
                string key = $"Constraints{dbType}";
                if (constraintsQuerys.TryGetValue(key, out string? selSql))
                {
                    querySql = selSql;
                }
                command.CommandText = querySql;
                command.Parameters.Add(dao.GetDialect().WrapParameter($"{paramPrefix}schema", dao.GetCurrentSchema()));
                command.Parameters.Add(dao.GetDialect().WrapParameter($"{paramPrefix}table", tableName));
                using DbDataReader reader = command.ExecuteReader();
                while (reader.Read())
                {
                    constraints.Add(new DbConstraint
                    {
                        ColumnName = GetValueIgnoreCase(reader, "COLUMN_NAME").ToString()!,
                        ConstraintType = GetValueIgnoreCase(reader, "CONSTRAINT_TYPE").ToString()!,
                        Name = GetValueIgnoreCase(reader, "CONSTRAINT_NAME").ToString()!,
                        Pos = Convert.ToInt32(GetValueIgnoreCase(reader, "ORDINAL_POSITION"))
                    });
                }
                return constraints.GroupBy(r => new { r.Name, r.ConstraintType })
                    .Select(g =>
                    {
                        var cols = g.OrderBy(x => x.Pos).Select(x => x.ColumnName).Where(c => !string.IsNullOrWhiteSpace(c)).Distinct().ToList();
                        return new DbConstraint
                        {
                            ConstraintType = g.Key.ConstraintType,
                            Name = g.Key.Name,
                            ColumnNames = cols
                        };
                    }).ToList();

            }
            catch (Exception ex)
            {
                throw new OperationFailedException(ex.Message, ex);
            }
        }
        private static void FillColumnComment(Dictionary<string, string> dict, List<ColumnMeta> metas, Action<ColumnMeta, string> action)
        {
            foreach (ColumnMeta meta in metas)
            {
                if (dict.TryGetValue(meta.ColumnName, out string? value))
                {
                    action.Invoke(meta, value);
                }
            }
        }
        private static object GetValueIgnoreCase(DbDataReader reader, string columnUpper)
        {
            object? retobj;
            if (reader[columnUpper] == DBNull.Value)
            {
                if (reader[columnUpper.ToLower()] != DBNull.Value)
                {
                    retobj = reader[columnUpper.ToLower()];
                }
                else
                {
                    throw new NotFoundException($"{columnUpper} not found");
                }
            }
            retobj = reader[columnUpper];
            return retobj;
        }

        public static Type GetValueType(Constants.MetaType type)
        {
            Type retType;
            switch (type)
            {
                case Constants.MetaType.SHORT:
                    retType = typeof(short);
                    break;
                case Constants.MetaType.INTEGER:
                    retType = typeof(int);
                    break;
                case Constants.MetaType.LONG:
                    retType = typeof(long);
                    break;
                case Constants.MetaType.DOUBLE:
                    retType = typeof(double);
                    break;
                case Constants.MetaType.FLOAT:
                    retType = typeof(float);
                    break;
                case Constants.MetaType.CLOB:
                case Constants.MetaType.STRING:
                    retType = typeof(string);
                    break;
                case Constants.MetaType.BLOB:
                    retType = typeof(byte[]);
                    break;
                case Constants.MetaType.TIMESTAMP:
                    retType = typeof(DateTime);
                    break;
                case Constants.MetaType.DATE:
                    retType = typeof(DateTime);
                    break;
                default:
                    retType = typeof(string);
                    break;
            }
            return retType;
        }
        public static Constants.MetaType GetMetaType(PropertyInfo info)
        {
            Constants.MetaType metaType = Constants.MetaType.STRING;
            switch (Type.GetTypeCode(info.GetGetMethod()?.ReturnType))
            {
                case TypeCode.Int32:
                    metaType = Constants.MetaType.INTEGER;
                    break;
                case TypeCode.Int16:
                    metaType = Constants.MetaType.SHORT;
                    break;
                case TypeCode.Int64:
                    metaType = Constants.MetaType.LONG;
                    break;
                case TypeCode.Decimal:
                    metaType = Constants.MetaType.FLOAT;
                    break;
                case TypeCode.Double:
                    metaType = Constants.MetaType.DOUBLE;
                    break;
                case TypeCode.DateTime:
                    metaType = Constants.MetaType.TIMESTAMP;
                    break;
                case TypeCode.Byte:
                    metaType = Constants.MetaType.BLOB;
                    break;
                case TypeCode.String:
                    metaType = Constants.MetaType.STRING;
                    break;
            }
            return metaType;
        }
    }

    public class ColumnMeta
    {
        public string ColumnName
        {
            get; set;
        } = null!;
        public string ColumnType
        {
            get; set;
        } = null!;
        public string DataType
        {
            get; set;
        } = null!;
        public bool PrimaryTag
        {
            get; set;
        }
        public bool IncrementTag
        {
            get; set;
        }
        public string SequnceName
        {
            get; set;
        } = null!;
        public bool Nullable
        {
            get; set;
        }
        public string Comment
        {
            get; set;
        } = null!;
        public int Length
        {
            get; set;
        }
        public int Scale
        {
            get; set;
        }
        public int Percise
        {
            get; set;
        }
    }
    public class TableMeta
    {
        public string TableName
        {
            get; set;
        } = null!;
        public string Schema
        {
            get; set;
        } = null!;
        public string Remark
        {
            get; set;
        } = null!;
    }
    public class DbConstraint
    {
        public string Name
        {
            get; set;
        } = string.Empty;
        public string ConstraintType
        {
            get; set;
        } = string.Empty;
        public int Pos
        {
            get; set;
        }
        public string ColumnName
        {
            get; set;
        } = string.Empty;

        public List<string> ColumnNames
        {
            get; set;
        } = [];
        public bool IfKey
        {
            get; set;
        }
        public bool IfUnique
        {
            get; set;
        }

    }
}
