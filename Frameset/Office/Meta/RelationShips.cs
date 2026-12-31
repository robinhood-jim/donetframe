using Frameset.Office.Core;
using Frameset.Office.Element;
using System.Collections.Generic;

namespace Frameset.Office.Meta
{
    public class RelationShips : AbstractWritableElement
    {
        internal List<RelationShip> relationShips = [];
        public static readonly string TYPE_OF_HYPERLINK = "http://schemas.openxmlformats.org/officeDocument/2006/relationships/hyperlink";
        public static readonly string TYPE_OF_DRAWING = "http://schemas.openxmlformats.org/officeDocument/2006/relationships/drawing";
        public static readonly string TYPE_OF_COMMENTS = "http://schemas.openxmlformats.org/officeDocument/2006/relationships/comments";
        public static readonly string TYPE_OF_VMLDRAWING = "http://schemas.openxmlformats.org/officeDocument/2006/relationships/vmlDrawing";
        public static readonly string TYPE_OF_TABLE = "http://schemas.openxmlformats.org/officeDocument/2006/relationships/table";

        public void AddRelationShip(RelationShip relationShip)
        {
            relationShips.Add(relationShip);
        }
        public List<RelationShip> GetRelationShips()
        {
            return relationShips;
        }

        public override void WriteOut(XmlBufferWriter writer)
        {
            BeginPart(writer, "");
        }
    }
    public class RelationShip
    {
        public string Id
        {
            get; internal set;
        }
        public string? Target
        {
            get; internal set;
        }
        public string RType
        {
            get; internal set;
        }
        public string TargetMode
        {
            get; internal set;
        } = null!;
        public RelationShip(string id, string? target, string type)
        {
            this.Id = id;
            this.Target = target;
            this.RType = type;
        }
        public RelationShip(string id, string type, string? target, string targetMode)
        {
            this.Id = id;
            this.RType = type;
            this.Target = target;
            this.TargetMode = targetMode;
        }
    }
}
