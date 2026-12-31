using Frameset.Office.Core;

namespace Frameset.Office.Excel.Element
{
    public class Picture
    {
        public int Id
        {
            get; internal set;
        }

        public string Name
        {
            get; internal set;
        }
        public byte[] ImageData
        {
            get; internal set;
        } = null!;
        public string RelationshipId
        {
            get; internal set;
        } = null!;
        public ImageType ImgType
        {
            get; internal set;
        }
        public bool LocakRatio
        {
            get; internal set;
        }
        public int Col
        {
            get; set;
        }
        public int Row
        {
            get; set;
        }
        public bool InCell
        {
            get; set;
        } = false;
        internal Picture(int id, string relationId, string name, ImageType imgType, bool lockRatio)
        {
            Id = id;
            Name = name;
            ImgType = imgType;
            LocakRatio = lockRatio;
            RelationshipId = relationId;
        }
        internal Picture(int id, string relationId, string name, ImageType imgType, bool lockRatio, bool inCell) : this(id, relationId, name, imgType, lockRatio)
        {
            InCell = inCell;
        }

        public void WritePicElement(XmlBufferWriter w)
        {
            w.Append("<xdr:pic>");

            // Non-visual properties
            w.Append("<xdr:nvPicPr>");
            w.Append("<xdr:cNvPr id=\"").Append(Id).Append("\" name=\"");
            w.AppendEscaped(Name);
            w.Append("\"/>");
            w.Append("<xdr:cNvPicPr>");
            if (LocakRatio)
            {
                w.Append("<a:picLocks noChangeAspect=\"1\"/>");
            }
            w.Append("</xdr:cNvPicPr>");
            w.Append("</xdr:nvPicPr>");
            // Blip fill (image reference)
            w.Append("<xdr:blipFill>");
            if (ImgType == ImageType.SVG)
            {
                // SVG uses extension element with svgBlip (Office 2016+)
                w.Append("<a:blip xmlns:r=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships\">");
                w.Append("<a:extLst>");
                w.Append("<a:ext uri=\"{96DAC541-7B7A-43D3-8B79-37D633B846F1}\">");
                w.Append("<asvg:svgBlip xmlns:asvg=\"http://schemas.microsoft.com/office/drawing/2016/SVG/main\" ");
                w.Append("r:embed=\"").Append(RelationshipId).Append("\"/>");
                w.Append("</a:ext>");
                w.Append("</a:extLst>");
                w.Append("</a:blip>");
            }
            else
            {
                // Raster images (PNG, JPEG, GIF)
                w.Append("<a:blip xmlns:r=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships\" ");
                w.Append("r:embed=\"").Append(RelationshipId).Append("\"/>");
            }
            w.Append("<a:stretch><a:fillRect/></a:stretch>");
            w.Append("</xdr:blipFill>");
            if (InCell)
                w.Append("<xdr:spPr><a:xfrm><a:off x=\"0\" y=\"0\"/><a:ext cx=\"2352675\" cy=\"2352675\"/></a:xfrm><a:prstGeom prst=\"rect\"><a:avLst/></a:prstGeom></xdr:spPr>");
            w.Append("</xdr:pic>");
        }
        public void WriteInCell(XmlBufferWriter w)
        {
            w.Append("<f>_xlfn.DISPIMG(&quot;").Append(Name).Append("&quot;,1)</f><v>=DISPIMG(&quot;").Append(Name).Append("&quot;,1)</v>");
        }

    }
}
