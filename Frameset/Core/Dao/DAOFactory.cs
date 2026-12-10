using Frameset.Core.Common;
using Frameset.Core.Context;
using Frameset.Core.Dao.Meta;
using Frameset.Core.Exceptions;
using Frameset.Core.FileSystem;
using Frameset.Core.Utils;
using Microsoft.IdentityModel.Tokens;
using Serilog;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using YamlDotNet.Serialization;
using YamlDotNet.Serialization.NamingConventions;
using YamlDotNet.Serialization.NodeTypeResolvers;

namespace Frameset.Core.Dao
{
    public static class DAOFactory
    {
        private readonly static Dictionary<string, IAdoDao> containner = [];
        private static Dictionary<string, object> keyValues = [];
        internal static char endSuffix = ';';
        private static bool isInit = false;
        /// <summary>
        /// Dao Accessor Factory init
        /// </summary>
        /// <param name="yamlPath">resource Path</param>
        /// <param name="autoConstructDbContext"> Auto Construct DbContext</param>
        public static void DoInit(string yamlPath, bool autoConstructDbContext = false)
        {

            if (keyValues.IsNullOrEmpty())
            {
                IDeserializer deserializer = new DeserializerBuilder().WithNamingConvention(UnderscoredNamingConvention.Instance)
                    .WithNodeTypeResolver(new YamlTypeResolver(), ls => ls.InsteadOf<DefaultContainersNodeTypeResolver>()).Build();
                try
                {
                    string baseDirectory = AppDomain.CurrentDomain.BaseDirectory;
                    string processPath = yamlPath;
                    if (yamlPath.StartsWith("res:"))
                    {
                        processPath = baseDirectory + Path.DirectorySeparatorChar + yamlPath[4..];
                    }
                    using StreamReader reader = File.OpenText(processPath);
                    keyValues = deserializer.Deserialize<Dictionary<string, object>>(reader);
                    Dictionary<string, object> keyDict = (Dictionary<string, object>)keyValues["dataSource"];
                    foreach (var entry in keyDict)
                    {
                        string? key = entry.Key.ToString();
                        Trace.Assert(!string.IsNullOrWhiteSpace(key));
                        Dictionary<string, object>? dict1 = entry.Value as Dictionary<string, object>;

                        if (dict1 == null)
                            throw new NotSupportedException("yaml config parse error!");
                        
                        IAdoDao dao = ConstructWithDict(dict1);
                        containner.Add(key, dao);
                        if (autoConstructDbContext)
                        {
                            DbContextFactory.Register(new DbContext(key));
                        }
                    }
                    isInit = true;
                }
                catch (Exception ex)
                {
                    throw new ConfigIncorrectException(ex.Message, ex);
                }
            }
        }
        public static bool IsInit()
        {
            return isInit;
        }
        internal static IAdoDao RegisterJdbcDao(string key, Dictionary<string, object> dict, ISqlDialect? sqlDialect, bool autoConstructDbContext = true)
        {
            IAdoDao dao = ConstructWithDict(dict, sqlDialect);
            containner.Add(key, dao);
            if (autoConstructDbContext)
            {
                DbContextFactory.Register(new DbContext(key));
            }
            return dao;
        }

        public static Dictionary<string, object> GetKeyValues()
        {
            return keyValues;
        }

        internal static IAdoDao ConstructWithDict(Dictionary<string, object> dict, ISqlDialect? sqlDialect = null)
        {
            var builder = GetConnectString(dict, out var dbType, out var catalog, out var logicColumnStr, out object? validValue, out object? invalidValue);
            IAdoDao? dao;
            if (sqlDialect == null)
            {
                if (string.IsNullOrEmpty(logicColumnStr))
                {
                    dao = new AdoDao(dbType, catalog, builder.ToString());
                }
                else
                {
                    Trace.Assert(validValue != null && invalidValue != null);
                    dao = new AdoDao(dbType, catalog, builder.ToString(),
                        logicColumnStr, validValue, invalidValue);
                }
            }
            else
            {
                if (string.IsNullOrEmpty(logicColumnStr))
                {
                    dao = new AdoDao(sqlDialect, catalog, builder.ToString());
                }
                else
                {
                    Trace.Assert(validValue != null && invalidValue != null);
                    dao = new AdoDao(sqlDialect, catalog, builder.ToString(),
                        logicColumnStr, validValue, invalidValue);
                }
            }
            if (dict.TryGetValue(Constants.VERIFYMETADATA, out object? verifyObj))
            {
                dao.VerifyTag = Convert.ToBoolean(verifyObj);
            }
            if(dict.TryGetValue(Constants.SCHEMA,out object? schemaObj))
            {
                dao.Schema = schemaObj.ToString()!;
            }
            return dao;

        }

        public static StringBuilder GetConnectString(Dictionary<string, object> dict, out string dbType, out string catalog,
            out string logicColumnStr, out object? validValue, out object? invalidValue)
        {
            StringBuilder builder = new();
            dbType = string.Empty;
            catalog = string.Empty;
            string? connStr = string.Empty;
            if (dict.TryGetValue(Constants.DBTYPECOLUMN, out object? dbTypeObj))
            {
                string? dbTypeStr = IsNull(dbTypeObj) ? "Mysql" : dbTypeObj.ToString();
                if (!string.IsNullOrWhiteSpace(dbTypeStr))
                {
                    dbType = dbTypeStr;
                }
            }
            else
            {
                dbType = "Mysql";
            }
            if (dict.TryGetValue("ConnectionString", out object? connStrObj))
            {
                connStr = connStrObj.ToString();
            }
            if (dict.TryGetValue("catalog", out object? catalogStr))
            {
                string? catalogStr1 = catalogStr.ToString();
                if (!string.IsNullOrWhiteSpace(catalogStr1))
                {
                    catalog = catalogStr1;
                }
            }
            logicColumnStr = string.Empty;
            validValue = null;
            invalidValue = null;
            Constants.DbType dbType1 = Constants.DbTypeOf(dbType);
            dict.TryGetValue("logicColumn", out object? logicColumn);
            dict.TryGetValue("validValue", out validValue);
            dict.TryGetValue("invalidValue", out invalidValue);
            if (logicColumn != null)
            {
                string? logicStr = logicColumn.ToString();
                Trace.Assert(!string.IsNullOrWhiteSpace(logicStr));
                logicColumnStr = logicStr;
            }
            if (IsNull(connStr))
            {
                AbstractSqlDialect dialect = DbDialectFactory.GetInstance(dbType1);
                DbConnectInfo connectInfo = dialect.GetConnectInfo(catalog, dict);
                builder.Append(dialect.GetConnectionString(connectInfo));
            }
            else
            {
                builder.Append(connStr);
            }

            return builder;
        }

        private static bool IsNull(object? input)
        {
            return input == null || string.IsNullOrWhiteSpace(input.ToString());
        }
        public static IAdoDao GetAdoDao(string key)
        {
            containner.TryGetValue(key, out IAdoDao? dao);
            Trace.Assert(dao != null);
            return dao;
        }
        public static AdoDao Construct(string dbType, string schema, string connectionString)
        {
            AdoDao dao = new(dbType, schema, connectionString);
            return dao;
        }

        public static IAdoDao Construct(Dictionary<string, object> dictParameter)
        {
            return ConstructWithDict(dictParameter);
        }

        public static IAdoDao ConstructWithMeta(DataCollectionDefine collectionDefine)
        {
            Dictionary<string, object> configDit = [];
            foreach (KeyValuePair<string, string> pair in collectionDefine.ResourceConfig)
            {
                configDit.TryAdd(pair.Key, pair.Value);
            }
            return ConstructWithDict(configDit);
        }

        public static void Register(string dsName, Dictionary<string, object> configMap, bool autoConstructDbContext = false)
        {
            if (containner.ContainsKey(dsName))
            {
                Log.Error("register {DsName} exists!", dsName);
                throw new ConfigMissingException("dsName already exist!");
            }
            else
            {
                IAdoDao dao = ConstructWithDict(configMap);
                if (dao == null)
                {
                    Log.Error("register  {Dsname} config error!", dsName);
                    throw new NotSupportedException("failed");
                }
                else
                {
                    containner.Add(dsName, dao);
                    if (autoConstructDbContext)
                    {
                        DbContextFactory.Register(new DbContext(dsName));
                    }
                }
            }
        }
        public static void Dispose()
        {
            foreach (var pair in containner)
            {
                pair.Value.Dispose();
            }
        }
    }
}

