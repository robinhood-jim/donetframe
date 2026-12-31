using Frameset.Core.Common;
using Frameset.Core.Dao;
using Frameset.Core.Dao.Meta;
using Frameset.Core.Exceptions;
using Frameset.Core.Hardware;
using Frameset.Core.Mapper;
using Frameset.Core.Raft;
using Frameset.Core.Reflect;
using Frameset.Core.Security;
using Frameset.Core.Utils;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using YamlDotNet.Serialization;
using YamlDotNet.Serialization.NamingConventions;
using YamlDotNet.Serialization.NodeTypeResolvers;

namespace Frameset.Core.Configuration
{
    public class ProjectConfiguration : IDisposable
    {
        private Dictionary<string, object> configDict = [];
        private string etcdHostUrl = null!;
        private EtcdServiceClient? client = null;
        private string appName = DEFAULT;
        private string mapperPath = null!;
        private string etcdWorkerBasePath = "/service/";
        private readonly string etcdmasterPath = "/service/master";
        private string realIp = null!;
        private bool masterAck = false;
        private readonly TaskCompletionSource<bool> tcs = new();
        private readonly Dictionary<string, Dictionary<string, string>> fileSystemConfig = [];
        private bool useMultipleFileSystem = false;
        public static readonly string DATASOURCE = "dataSource";
        public static readonly string SERVERHOST = "etcdHost";
        public static readonly string APPNAME = "appName";
        //启用类mybatisplus配置开关
        public static readonly string MAPPERPATH = "mapper";
        //多文件系统启用开关
        public static readonly string USERMULTIPLEFS = "useMFS";
        public static readonly string FILESYSTEMS = "fileSystem";
        public static readonly string DEFAULT = "default";
        public static readonly string DBTYPE = "dbType";
        public static readonly byte[] ALIVE = { 0x00, 0x00, 0x7F, 0x7F };
        private CancellationTokenSource? cancellation = null;
        private string yamlPath = null!;
        //proxy Function to support Tracing 
        private readonly Func<string, AbstractSqlDialect>? proxyFunc;
        public ProjectConfiguration(string yamlConfigFile)
        {
            this.yamlPath = yamlConfigFile;
        }
        public ProjectConfiguration(string yamlConfigFile, Func<string, AbstractSqlDialect> func) : this(yamlConfigFile)
        {
            this.proxyFunc = func;
        }

        public void DoInit()
        {
            IDeserializer deserializer = new DeserializerBuilder().WithNamingConvention(UnderscoredNamingConvention.Instance)
                .WithNodeTypeResolver(new YamlTypeResolver(), ls => ls.InsteadOf<DefaultContainersNodeTypeResolver>()).Build();
            if (string.IsNullOrWhiteSpace(yamlPath))
            {
                yamlPath = AppDomain.CurrentDomain.BaseDirectory + Path.DirectorySeparatorChar + "application.yml";
            }
            else if (string.Equals(yamlPath[..4], "res:", StringComparison.OrdinalIgnoreCase))
            {
                yamlPath = string.Concat(AppDomain.CurrentDomain.BaseDirectory, yamlPath.AsSpan(4));
            }
            using StreamReader reader = File.OpenText(yamlPath);
            configDict = deserializer.Deserialize<Dictionary<string, object>>(reader);
            configDict.TryGetValue(DATASOURCE, out object? dataSourceDict);
            configDict.TryGetValue(SERVERHOST, out object? serverHostObj);
            configDict.TryGetValue(APPNAME, out object? appNameObj);
            configDict.TryGetValue(MAPPERPATH, out object? mapperPathObj);
            configDict.TryGetValue(USERMULTIPLEFS, out object? userMFSObj);

            if (appNameObj != null)
            {
                string? appNameStr = appNameObj.ToString();
                if (!string.IsNullOrWhiteSpace(appNameStr))
                {
                    appName = appNameStr;
                }
            }
            if (mapperPathObj != null)
            {
                string? mapperPathStr = mapperPathObj.ToString();
                if (!string.IsNullOrWhiteSpace(mapperPathStr))
                {
                    mapperPath = mapperPathStr;
                    SqlMapperConfigure.DoInit(mapperPath);
                }
            }
            if (userMFSObj != null && !string.IsNullOrWhiteSpace(userMFSObj.ToString()))
            {
                useMultipleFileSystem = string.Equals(userMFSObj.ToString(), "true", StringComparison.OrdinalIgnoreCase);
            }

            if (serverHostObj != null)
            {
                string? serverHostStr = serverHostObj.ToString();
                Trace.Assert(!string.IsNullOrWhiteSpace(serverHostStr));
                etcdHostUrl = serverHostStr;
                client = new(etcdHostUrl);
            }
            if (dataSourceDict != null)
            {
                Dictionary<string, object>? sourceDict = dataSourceDict as Dictionary<string, object>;
                Trace.Assert(sourceDict != null, "");
                foreach (var entry in sourceDict)
                {
                    string? key = entry.Key.ToString();
                    Trace.Assert(!string.IsNullOrWhiteSpace(key));
                    Dictionary<string, object>? tmpDict = entry.Value as Dictionary<string, object>;
                    if (!tmpDict!.TryGetValue(DBTYPE, out object? dbTypeObj))
                    {
                        throw new ConfigMissingException("missing config dbType");
                    }
                    string? dbTypeStr = dbTypeObj.ToString();
                    Trace.Assert(!string.IsNullOrWhiteSpace(dbTypeStr));
                    DAOFactory.RegisterJdbcDao(key, tmpDict, proxyFunc?.Invoke(dbTypeStr));
                }
            }
            //fileSystem 配置
            if (configDict.ContainsKey(FILESYSTEMS))
            {
                configDict.TryGetValue(FILESYSTEMS, out object? fsParam);
                Dictionary<string, object>? dict = fsParam as Dictionary<string, object>;
                if (!useMultipleFileSystem)
                {
                    Trace.Assert(dict != null);
                    AddFileSystemConfig(DEFAULT, dict);
                }
                else
                {
                    Trace.Assert(dict != null, "");
                    foreach (var entry in dict)
                    {
                        string? fsName = entry.Key.ToString();
                        Dictionary<string, object>? fsDict = entry.Value as Dictionary<string, object>;
                        Trace.Assert(fsDict != null && !string.IsNullOrWhiteSpace(fsName), "");
                        AddFileSystemConfig(fsName, fsDict);
                    }
                }
            }

            if (client != null)
            {
                realIp = MachineUtils.GetRealLocalIP();
                etcdWorkerBasePath = etcdWorkerBasePath + "/worker/" + appName + "/" + realIp;
                cancellation = new();
                RegisterWorker();
            }
        }

        private void AddFileSystemConfig(string fsName, Dictionary<string, object> inputDict)
        {
            Dictionary<string, string> targetDict = [];
            foreach (var entry in inputDict)
            {
                string key = entry.Key;
                string? value = entry.Value.ToString();
                Trace.Assert(!string.IsNullOrWhiteSpace(key) && !string.IsNullOrWhiteSpace(value));
                targetDict.TryAdd(key, value);
            }
            fileSystemConfig.TryAdd(fsName, targetDict);
        }
        public T? GetConfig<T>(string key)
        {
            if (configDict.TryGetValue(key, out object? retConfig))
            {
                if (retConfig != null)
                {
                    if (typeof(T) == retConfig.GetType())
                    {
                        return (T)retConfig;
                    }
                    else
                    {
                        Dictionary<object, object>? targetDict = retConfig as Dictionary<object, object>;
                        dynamic? retObj = ReflectionUtils.GetNoParamCreator(typeof(T));
                        Dictionary<string, MethodParam> methodDict = AnnotationUtils.ReflectObject(typeof(T));
                        Trace.Assert(targetDict != null, "");
                        foreach (var entry in targetDict)
                        {
                            string? keyStr = entry.Key.ToString();
                            Trace.Assert(!string.IsNullOrWhiteSpace(keyStr));
                            if (methodDict.TryGetValue(keyStr, out MethodParam? param))
                            {
                                param.Setter(retObj, ConvertUtil.ParseByType(param.ParamType, entry.Value));
                            }
                        }
                        return retObj;
                    }
                }
            }
            return default;
        }
        public Dictionary<string, string> GetFileSystemConfig(string? name = null)
        {
            string fsName = name ?? DEFAULT;
            return fileSystemConfig[fsName];
        }
        private void RegisterWorker()
        {
            Trace.Assert(cancellation != null);
            if (client != null)
            {
                //注册路径，KeepAlive 
                client.KeepAlive(etcdWorkerBasePath, ALIVE, cancellation.Token);
                NotifyMaster();
                //监听发送的消息
                EtcdListener();
                //等待license 服务器响应是否允许运行，否则卡死
                WaitForMasterAck().GetAwaiter().GetResult();
                //验证license 是否有效，公钥验签
                if (!LicenseUtils.ValidateLicense())
                {
                    Trace.Fail("license failed!");
                    client.Dispose();
                    Environment.Exit(1);
                }
            }
        }
        private void NotifyMaster()
        {
            using MemoryStream stream = new();
            using BinaryWriter write = new(stream);
            string systemTag = MachineUtils.GetSystemTag();
            write.Write(LicenseUtils.ACK);
            byte[] workerBytes = Encoding.UTF8.GetBytes(etcdWorkerBasePath);
            write.Write(workerBytes.Length);
            write.Write(workerBytes);
            byte[] systemTagBytes = Encoding.UTF8.GetBytes(systemTag);
            write.Write(systemTagBytes.Length);
            write.Write(systemTagBytes);
            //通知master上线
            client?.PutValue(etcdmasterPath, stream.ToArray());
        }
        private async Task<bool> WaitForMasterAck()
        {
            await tcs.Task;
            return masterAck;
        }
        private void EtcdListener()
        {

            client?.Watch(etcdWorkerBasePath, (response) =>
            {
                var events = response.Events;
                foreach (var evt in events)
                {
                    byte[] values = evt.Kv.Value.ToByteArray();
                    if (values.Equals(ALIVE))
                    {
                        Console.WriteLine("--ALIVE--");
                    }
                    if (values.Take(4).ToArray().Equals(LicenseUtils.PERMIT))
                    {
                        masterAck = true;
                        tcs.SetResult(true);
                    }
                    else if (values.Take(4).ToArray().Equals(LicenseUtils.BANNED))
                    {
                        Trace.Fail("worker banned!Service down");
                        client.Dispose();
                        Environment.Exit(1);
                    }
                    else if (values.Take(4).ToArray().Equals(LicenseUtils.EXPIRE))
                    {
                        Trace.Fail("license Expired!Service Down");
                        client.Dispose();
                        Environment.Exit(1);
                    }
                    else if (values.Take(4).ToArray().Equals(LicenseUtils.PUBLICKEYLIC))
                    {
                        //license 服务器发送随机公钥与证书文件，写入本地并回复服务器
                        WritePublicKeyAndLicense(values);
                    }
                }
            });
        }
        private void WritePublicKeyAndLicense(byte[] base64Content)
        {
            using MemoryStream stream = new MemoryStream(base64Content);
            using BinaryReader reader = new(stream);
            reader.ReadInt32();
            int length = reader.ReadInt32();
            byte[] publicKeybyte = new byte[length];
            reader.Read(publicKeybyte);
            WritePublicKey(publicKeybyte);
            length = reader.ReadInt32();
            byte[] licenseBytes = new byte[length];
            reader.Read(licenseBytes);
            WriteLicenseFile(licenseBytes);
            using MemoryStream mstream = new();
            using BinaryWriter writer = new(mstream);
            writer.Write(LicenseUtils.PUBLICKEYLICACK);
            writer.Write(Encoding.UTF8.GetBytes(realIp));
            //发送信号，等待服务器响应
            client?.PutValue(etcdmasterPath, mstream.ToArray());
        }
        private static void WritePublicKey(byte[] content)
        {
            string? userPath = Directory.GetParent(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile))?.FullName;
            string keyPath = userPath + Path.DirectorySeparatorChar + Environment.UserName + Path.DirectorySeparatorChar + ".robin" + Path.DirectorySeparatorChar + "publickey.pem";
            StringBuilder builder = new StringBuilder();
            builder.Append("-----BEGIN PUBLIC KEY-----").Append('\n');
            builder.Append(content);
            builder.Append("-----END PUBLIC KEY-----");
            using FileStream stream = File.OpenWrite(keyPath);
            stream.Write(Encoding.UTF8.GetBytes(builder.ToString()));

        }
        private void WriteLicenseFile(byte[] content)
        {
            string? userPath = Directory.GetParent(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile))?.FullName;
            string licensePath = userPath + Path.DirectorySeparatorChar + Environment.UserName + Path.DirectorySeparatorChar + ".robin" + Path.DirectorySeparatorChar + ".license";
            using FileStream stream = File.OpenWrite(licensePath);
            stream.Write(content);
        }

        public void Dispose()
        {
            client?.Dispose();
            cancellation?.Cancel();
            GC.SuppressFinalize(this);
        }
    }
}
