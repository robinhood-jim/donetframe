using System;

namespace Frameset.Core.Dao.Utils
{
    public class TableLogicColumn
    {
        public string FieldName
        {
            get; internal set;
        } = null!;
        public object ValidValue
        {
            get; internal set;
        } = null!;
        public object InvalidValue
        {
            get; internal set;
        } =null!;
    }
}
