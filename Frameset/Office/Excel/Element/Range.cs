using Frameset.Core.Exceptions;
using Frameset.Office.Excel.Util;
using System;
using System.Diagnostics;
using System.Text;

namespace Frameset.Office.Excel.Element
{
    public class Range
    {
        internal int Top
        {
            get;
        }
        internal int Left
        {
            get;
        }
        internal int Bottom
        {
            get;
        }
        internal int Right
        {
            get;
        }
        WorkSheet sheet;
        internal Range(WorkSheet sheet, int top, int left, int bottom, int right)
        {
            Trace.Assert(sheet != null, "");
            this.sheet = sheet;
            if (top < 0 || top >= WorkSheet.MAX_ROWS || bottom < 0 || bottom >= WorkSheet.MAX_ROWS)
            {
                throw new ConfigIncorrectException("over excel row limits!");
            }
            if (left < 0 || left >= WorkSheet.MAX_COLS || right < 0 || right >= WorkSheet.MAX_COLS)
            {
                throw new ConfigIncorrectException("over excel column limits!");
            }
            Top = Math.Min(top, bottom);
            Bottom = Math.Max(top, bottom);
            Left = Math.Min(left, right);
            Right = Math.Max(left, right);

        }
        public override string ToString()
        {
            StringBuilder builder = new();
            builder.Append(CellUtils.ColToString(Left)).Append(Top + 1);
            builder.Append(':').Append(CellUtils.ColToString(Right)).Append(Bottom + 1);
            return builder.ToString();
        }
    }
}
