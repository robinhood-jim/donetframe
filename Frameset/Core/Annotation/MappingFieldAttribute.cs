using Frameset.Core.Common;
using System;

namespace Frameset.Core.Annotation
{
    [AttributeUsage(AttributeTargets.Property | AttributeTargets.Field, AllowMultiple = false)]
    public class MappingFieldAttribute : Attribute
    {
        public string Field
        {
            get;
            set;
        } = string.Empty;
        public bool IfPrimary { get; set; } = false;
        public bool IfIncrement { get; set; } = false;

        public string SequenceName
        {
            get; set;
        } = string.Empty;
        public bool IfRequired { get; set; } = false;

        public Constants.MetaType DataType
        {
            get;
            set;
        } = Constants.MetaType.NONE;

        public int Precise
        {
            get;
            set;
        }


        public int Scale
        {
            get; set;
        }
        public string Comment
        {
            get; set;
        } = string.Empty;

        public bool Exist { get; set; } = true;

        public MappingFieldAttribute(string field)
        {
            this.Field = field;
        }

        public MappingFieldAttribute()
        {

        }

        public MappingFieldAttribute(bool ifPrimary)
        {
            this.IfPrimary = ifPrimary;
        }
        public MappingFieldAttribute(bool ifPrimary, bool ifIncrement)
        {
            this.IfPrimary = ifPrimary;
            this.IfIncrement = ifIncrement;
        }


        public MappingFieldAttribute(string field, bool ifPrimary)
        {
            this.Field = field;
            this.IfPrimary = ifPrimary;
        }



    }
}