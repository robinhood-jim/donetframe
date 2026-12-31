using Frameset.Office.Core;
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace Frameset.Office.Excel.Element
{
    public class Pictures
    {
        public List<Picture> InCellPics
        {
            get; internal set;
        } = [];
        public List<Picture> EmbededPics
        {
            get; internal set;
        } = [];
        public Dictionary<(int, int, int), Picture> InCellPicDict
        {
            get; internal set;
        } = [];
        public bool ImageNested
        {
            get; set;
        } = false;
        public bool ImageEmbedded
        {
            get; set;
        } = false;
        public Picture AddInCell(int sheetIndex, int id, string tmpPath, Stream sourceStream, int col, int row)
        {
            using MemoryStream readStream = new MemoryStream();
            sourceStream.CopyTo(readStream);
            byte[] bytes = readStream.ToArray();
            return AddInCell(sheetIndex, id, tmpPath, bytes, col, row);
        }
        public Picture AddInCell(int sheetIndex, int id, string tmpPath, byte[] content, int col, int row)
        {
            ImageNested = true;
            StringBuilder builder = new($"image{id}.");
            ImageType type = ImageType.FromBytes(content);
            builder.Append(type.Extension);
            using FileStream fileStream = new FileStream(tmpPath + Path.DirectorySeparatorChar + builder.ToString(), FileMode.OpenOrCreate);
            fileStream.Write(content);
            fileStream.Flush();
            string guid = "ID_" + Guid.NewGuid().ToString("N");
            string relationId = "rId" + id;
            Picture picture = new(id, relationId, guid, type, false, true);
            InCellPics.Add(picture);
            InCellPicDict.TryAdd((sheetIndex, col, row), picture);
            return picture;
        }

        public void AddEmbedded(int sheetIndex, int id, string tmpPath, Stream sourceStream, int posx, int posy)
        {
            ImageNested = true;
            StringBuilder builder = new($"image{id}.");
            using MemoryStream readStream = new MemoryStream();
            sourceStream.CopyTo(readStream);
            byte[] bytes = readStream.ToArray();
            ImageType type = ImageType.FromBytes(bytes);
            builder.Append(type.Extension);
            using FileStream fileStream = new FileStream(tmpPath + Path.DirectorySeparatorChar + builder.ToString(), FileMode.OpenOrCreate);
            fileStream.Write(bytes);
            string relationId = "rId" + id;
            Picture picture = new(id, relationId, builder.ToString(), type, false);
            EmbededPics.Add(picture);
        }
        public void WriteDrawingRels(XmlBufferWriter w)
        {
            w.Append("<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>");
            w.Append("<Relationships xmlns=\"http://schemas.openxmlformats.org/package/2006/relationships\">");
            List<Picture> pictures = ImageNested ? InCellPics : EmbededPics;
            foreach (Picture picture in pictures)
            {
                String rId = "rId" + picture.Id;
                picture.RelationshipId = rId;
                String imageName = "image" + picture.Id + "." + picture.ImgType.Extension;
                w.Append("<Relationship Id=\"").Append(rId).Append("\" ");
                w.Append("Type=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships/image\" ");
                w.Append("Target=\"media/").Append(imageName).Append("\"/>");
            }
            w.Append("</Relationships>");
        }
        public Picture? GetInCellImage(int sheetIndex, int col, int row)
        {
            InCellPicDict.TryGetValue((sheetIndex, col, row), out Picture? picture);
            return picture;
        }

        public void WriteDrawings(XmlBufferWriter w)
        {

        }
        public void WriteCellImages(XmlBufferWriter writer)
        {
            writer.Append("<?xml version=\"1.0\" encoding=\"UTF-8\" standalone=\"yes\"?>");
            writer.Append("<etc:cellImages xmlns:xdr=\"http://schemas.openxmlformats.org/drawingml/2006/spreadsheetDrawing\" xmlns:r=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships\" xmlns:a=\"http://schemas.openxmlformats.org/drawingml/2006/main\" xmlns:etc=\"http://www.wps.cn/officeDocument/2017/etCustomData\">");

            foreach (Picture pic in InCellPics)
            {
                writer.Append("<etc:cellImage>");
                pic.WritePicElement(writer);
                writer.Append("</etc:cellImage>");
            }
            writer.Append("</etc:cellImages>");
        }
    }
}
