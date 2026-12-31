using Frameset.Core.Utils;
using Frameset.Office.Core;
using Frameset.Office.Element;
using Frameset.Office.Excel.Util;
using Frameset.Office.Meta;
using System;
using System.IO;

namespace Frameset.Office.Excel.Element
{
    public class Cell
    {
        public WorkBook CurWorkBook
        {
            get; internal set;
        } = null!;
        public CellType CurCellType
        {
            get; internal set;
        }
        private object? value = null!;
        private CellAddress address = null!;
        private string? formula = null!;
        private string rawValue = null!;
        private string? dataFormatId;
        private string? dataFormatString;
        private int style;
        public Formula? ColFourmual
        {
            get; internal set;
        }
        public Cell()
        {

        }
        public Cell(WorkBook workbook, CellType type, object? value, CellAddress address, string? formula, string rawValue) : this(workbook, type, value, address, formula, rawValue, null, null)
        {

        }
        public Cell(WorkBook workBook, CellType type, CellAddress address)
        {
            this.CurWorkBook = workBook;
            this.CurCellType = type;
            this.address = address;
        }
        public Cell(WorkBook workBook, CellProcessor processor, CellAddress address) : this(workBook, processor.GetCellType(), processor.GetValue(), address, processor.GetFormula(), processor.GetRawValue())
        {

        }

        public Cell(WorkBook workbook, CellType type, object? value, CellAddress address, string? formula, string rawValue,
             string? dataFormatId, string? dataFormatString)
        {
            this.CurWorkBook = workbook;
            this.CurCellType = type;
            this.value = value;
            this.address = address;
            this.formula = formula;
            this.rawValue = rawValue;
            this.dataFormatId = dataFormatId;
            this.dataFormatString = dataFormatString;
        }

        public void SetValue(object? value)
        {
            this.value = value;
        }
        public void SetFormula(Formula formula)
        {
            ColFourmual = formula;
        }

        public void SetStyle(int style)
        {
            this.style = style;
        }

        public void Write(XmlBufferWriter w, int sheetIndex, int c, int r)
        {
            if (value != null || style != 0)
            {
                w.Append("<c r=\"").Append(CellUtils.ColToString(c)).Append(r).Append("\"");
                if (style != 0)
                {
                    w.Append(" s=\"").Append(style).Append("\"");
                }
                if (value != null && CurCellType != CellType.FORMULA)
                {
                    w.Append(" t=\"").Append(GetCellType(value)).Append("\"");
                }
                w.Append(">");
                if (value != null)
                {
                    switch (CurCellType)
                    {
                        case CellType.NUMBER:
                            w.Append("<v>");
                            if (value.GetType().Equals(typeof(int)))
                            {
                                w.Append((int)value);
                            }
                            else if (value.GetType().Equals(typeof(long)))
                            {
                                w.Append((long)value);
                            }
                            else if (value.GetType().Equals(typeof(double)))
                            {
                                w.Append((double)value);
                            }
                            w.Append("</v>");
                            break;
                        case CellType.BOOLEAN:
                            w.Append("<v>").Append((bool)value ? '1' : '0').Append("</v>");
                            break;
                        case CellType.IMAGE:
                            Picture? picture = null;
                            if (value is string path)
                            {
                                int imageId = CurWorkBook.GetNewImageId();
                                byte[]? content = GetLocalImage(path);
                                if (content != null)
                                    picture = CurWorkBook.Pictures.AddInCell(sheetIndex, imageId, CurWorkBook.GetMediaTempPath(), content, c, r);
                            }
                            else if (value is byte[] content)
                            {
                                int imageId = CurWorkBook.GetNewImageId();
                                picture = CurWorkBook.Pictures.AddInCell(sheetIndex, imageId, CurWorkBook.GetMediaTempPath(), content, c, r);
                            }
                            else
                                throw new NotSupportedException("value must be string (localPath) or byte[] for image");
                            picture?.WriteInCell(w);
                            break;
                        case CellType.STRING:
                            if (value is ShardingString shardingString)
                            {
                                w.Append("<v>").Append(shardingString.Index).Append("</v>");
                            }
                            else
                            {
                                w.Append("<is><t>").AppendEscaped((string)value);
                                w.Append("</t></is>");
                            }
                            break;
                    }
                }
                else if (ColFourmual != null)
                {
                    w.Append("<f>").Append(ColFourmual.GetExpression()).Append("</f>");
                }
                w.Append("</c>");
            }
        }
        string GetCellType(object value)
        {
            if (CurCellType == CellType.IMAGE)
            {
                return "str";
            }
            else if (value.GetType().Equals(typeof(ShardingString)))
            {
                return "s";
            }
            else if (value.GetType().Equals(typeof(bool)))
            {
                return "b";
            }
            else if (value.GetType().Equals(typeof(string)))
            {
                return "inlineStr";
            }
            else
            {
                return "n";
            }
        }
        public object? GetValue()
        {
            return value;
        }
        public CellAddress GetAddress()
        {
            return address;
        }
        private byte[]? GetLocalImage(string path)
        {
            try
            {
                using FileStream fileStream = new FileStream(path, FileMode.Open);
                using MemoryStream readStream = new MemoryStream();
                fileStream.CopyTo(readStream);
                return readStream.ToArray();

            }
            catch (FileNotFoundException ex)
            {
                LogUtils.Error($"image {path} not found! {ex.Message}");
            }
            return null;
        }
    }

}
