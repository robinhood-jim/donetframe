using Frameset.Core.Exceptions;
using Frameset.Core.Mapper.Handler;
using Frameset.Core.Mapper.Segment;
using Microsoft.IdentityModel.Tokens;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Xml;

namespace Frameset.Core.Mapper
{
    public static class SqlMapperConfigure
    {
        public static readonly string SELECT = "select";
        public static readonly string RESULTMAP = "resultMap";
        public static readonly string INSERT = "insert";
        public static readonly string UPDATE = "update";
        public static readonly string BATCH = "batch";
        public static readonly string INCLUDE = "include";
        public static readonly string SCRIPT = "script";
        public static readonly string SQL = "sql";
        private static readonly ConcurrentDictionary<string, MapperConfig> configMap = new();
        private static readonly ConcurrentDictionary<string, Dictionary<string, AbstractSegment>> executeMap = new();

        private static List<string> operType = ["select", "update", "delete", "insert"];

        public static void DoInit(string mapperPath)
        {
            FileInfo[] infos = ConfigResourceScanner.DoScan(mapperPath);
            if (!infos.IsNullOrEmpty())
            {
                foreach (FileInfo info in infos)
                {
                    LoadConfig(info.FullName);
                }
            }
        }
        internal static void LoadConfig(string path)
        {
            using (var stream = new FileStream(path, FileMode.Open))
            {
                var doc = new XmlDocument();

                using (XmlReader xmlReader = XmlReader.Create(stream))
                {
                    doc.Load(xmlReader);
                    XmlNode? pnode = doc.SelectSingleNode("mapper");
                    if (pnode == null)
                    {
                        return;
                    }
                    string namespaceStr = ((XmlElement)pnode).GetAttribute("namespace");
                    configMap.TryAdd(namespaceStr, new MapperConfig());
                    executeMap.TryAdd(namespaceStr, new());
                    XmlNodeList nodeList = pnode.ChildNodes;
                    foreach (XmlNode node in nodeList)
                    {
                        XmlElement ele = (XmlElement)node;
                        string id = ele.GetAttribute("id");
                        string type = node.Name;
                        if (operType.Contains(type))
                        {
                            AbstractSegment segment = CompositeHandler.Parse(ele, namespaceStr);

                            executeMap[namespaceStr].TryAdd(id, segment);
                        }
                        else
                        {
                            switch (type)
                            {
                                case "sql":
                                    configMap[namespaceStr].SqlMap.TryAdd(id, ele.InnerText);
                                    break;
                                case "resultMap":
                                    string resultType = ele.GetAttribute("type");
                                    ResultMap rsMap = new ResultMap(resultType);

                                    foreach (XmlElement ele1 in ele.ChildNodes)
                                    {
                                        if (ele1.GetAttributeNode("property") != null && ele1.GetAttributeNode("column") != null)
                                        {
                                            rsMap.MappingColumns.TryAdd(ele1.GetAttribute("column"), ele1.GetAttribute("property"));
                                        }

                                    }
                                    configMap[namespaceStr].ResultMap.TryAdd(id, rsMap);
                                    break;
                            }
                        }
                    }
                }
            }

        }
        public static AbstractSegment GetExecuteSegment(string nameSpace, string id)
        {
            if (executeMap.TryGetValue(nameSpace, out Dictionary<string, AbstractSegment>? segmentMap) && !segmentMap.IsNullOrEmpty() && segmentMap.TryGetValue(id, out AbstractSegment? segment))
            {
                return segment;
            }
            throw new ConfigMissingException($"id {id} not found in mapper xml");
        }
        public static ResultMap? GetResultMap(string nameSpace, string id)
        {
            if (configMap.TryGetValue(nameSpace, out MapperConfig? config) && config.ResultMap.TryGetValue(id, out ResultMap? map))
            {
                return map;
            }
            return null;
        }
        public static string GetSqlPart(string nameSpace, string id)
        {
            if (configMap.TryGetValue(nameSpace, out MapperConfig? config) && config.SqlMap.TryGetValue(id, out string? retstr) && !string.IsNullOrWhiteSpace(retstr))
            {
                return retstr;
            }
            throw new ConfigMissingException($"sqlpart id {id} not found in mapper xml");
        }

    }
}
