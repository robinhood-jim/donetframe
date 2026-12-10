using Frameset.Core.Exceptions;
using System;
using System.Collections.Generic;
using System.IO;
using System.Xml;

namespace Frameset.Core.Utils
{
    public static class XmlUtils
    {
        public static void ReadConfigDict(Stream stream, string topElements, string keyColumn, Dictionary<string, string> dict)
        {
            try
            {
                var doc = new XmlDocument();

                using (XmlReader xmlReader = XmlReader.Create(stream))
                {
                    doc.Load(xmlReader);
                    XmlNode? pnode = doc.SelectSingleNode(topElements);
                    if (pnode == null)
                    {
                        throw new NotSupportedException("top Elements not found");
                    }
                    XmlNodeList nodeList = pnode.ChildNodes;
                    foreach (XmlNode node in nodeList)
                    {
                        XmlElement ele = (XmlElement)node;
                        string id = ele.GetAttribute(keyColumn);
                        string sql = ele.InnerText;
                        dict.TryAdd(id, sql);
                    }
                }
            }
            catch (Exception ex)
            {
                throw new NotFoundException(ex.Message, ex);
            }
        }
    }
}
