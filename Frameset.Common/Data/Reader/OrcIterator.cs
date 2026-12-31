using ApacheOrcDotNet;
using Frameset.Common.FileSystem;
using Frameset.Core.Common;
using Frameset.Core.FileSystem;
using Frameset.Core.Scripts;
using Microsoft.IdentityModel.Tokens;
using System.Reflection;
using Frameset.Core.Reflect;

namespace Frameset.Common.Data.Reader
{
    public class OrcIterator<T> : AbstractDataIterator<T>
    {
        private OrcReader orcreader = null!;
        private Type dynamicType = null!;
        private IEnumerator<object> values = null!;
        public OrcIterator(DataCollectionDefine define) : base(define)
        {
            Identifier = Constants.FileFormatType.ORC;
            useRawStream = true;
            Initalize(define.Path);
        }
        public OrcIterator(DataCollectionDefine define, IFileSystem fileSystem) : base(define, fileSystem)
        {
            Identifier = Constants.FileFormatType.ORC;
            useRawStream = true;
            Initalize(define.Path);
        }

        public OrcIterator(IFileSystem fileSystem, string processPath) : base(fileSystem, processPath)
        {
            Identifier = Constants.FileFormatType.AVRO;
            useRawStream = true;
            Initalize(processPath);
        }

        public override sealed void Initalize(string? filePath = null)
        {
            base.Initalize(filePath);
            MetaDefine.ResourceConfig.TryGetValue("orc.dynamicClassName", out string? className);
            if (string.IsNullOrWhiteSpace(className))
            {
                className = "DynamicObject" + DateTime.Now.Second;
            }
            dynamicType = DynamicClassCreator.CreateDynamicClass(className, MetaDefine.ColumnList);
           
            orcreader = new OrcReader(dynamicType, inputStream);
            values = orcreader.Read().GetEnumerator();
        }

        public override IAsyncEnumerable<T> ReadAsync(string path, string? filterSql = null)
        {
            throw new NotImplementedException();
        }
        public override bool MoveNext()
        {
            if (!base.MoveNext())
            {
                return false;
            }
            bool hasNext = values.MoveNext();
            if (hasNext)
            {
                CachedValue.Clear();
                object obj = values.Current;
                foreach (DataSetColumnMeta column in MetaDefine.ColumnList)
                {
                    if (!projectionColumns.IsNullOrEmpty() && !projectionColumns.Contains(column.ColumnCode))
                    {
                        continue;
                    }
                    object? value = ReflectionUtils.GetGetter(dynamicType, column.ColumnCode).Invoke(obj);
                    if (value != null)
                    {
                        CachedValue.TryAdd(column.ColumnCode, value);
                    }
                }
                ConstructReturn();
            }
            return hasNext;
        }
    }
}
