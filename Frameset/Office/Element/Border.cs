using System;
using Frameset.Office.Core;
using System.Collections.Generic;
using Frameset.Core.Utils;

namespace Frameset.Office.Element
{
    public class Border : IWritableElement,IComparable
    {
        internal Dictionary<BorderSide, BorderElement> elements = [];
        public static readonly Border NONE = new Border();
        public static readonly Border BLACK = new Border(new BorderElement(BorderStyle.NONE, "FFFFFFFF"));
        internal Border(BorderElement left, BorderElement right, BorderElement top, BorderElement bottom, BorderElement diagonal)
        {
            elements.TryAdd(BorderSide.TOP, top);
            elements.TryAdd(BorderSide.LEFT, left);
            elements.TryAdd(BorderSide.BOTTOM, bottom);
            elements.TryAdd(BorderSide.RIGHT, right);
            elements.TryAdd(BorderSide.DIAGONAL, diagonal);
        }
        internal Border() : this(BorderElement.NONE, BorderElement.NONE, BorderElement.NONE, BorderElement.NONE, BorderElement.NONE)
        {

        }


        internal Border(BorderElement element) : this(element, element, element, element, BorderElement.NONE)
        {

        }
        
        public void WriteOut(XmlBufferWriter w)
        {
            w.Append("<border");

            w.Append(">");
            elements[BorderSide.LEFT].Write("left", w);
            elements[BorderSide.RIGHT].Write("right", w);
            elements[BorderSide.TOP].Write("top", w);
            elements[BorderSide.BOTTOM].Write("bottom", w);
            elements[BorderSide.DIAGONAL].Write("diagonal", w);
            w.Append("</border>");
        }
        public static string GetStyleString(BorderStyle style)
        {
            string styleStr = style.ToString().ToLower();
            string uncapStr = StringUtils.LowerToProp(styleStr);
            return StringUtils.CamelCaseLowConvert(uncapStr);
        }

        public static BorderStyle GetStyle(string styleName)
        {
            string camelName = StringUtils.CamelCaseUpperConvert(styleName);
            BorderStyle style = BorderStyle.NONE;
            if(!Enum.TryParse<BorderStyle>(camelName,out style))
            {
                style = BorderStyle.NONE;
            }
            return style;
        }

        public int CompareTo(object? obj)
        {
            if (obj is Border border)
            {
                if (border.elements.Count == elements.Count)
                {
                    return border.elements[BorderSide.LEFT].CompareTo(elements[BorderSide.LEFT]);
                }
            }
            return 1;
        }
    }
    public enum BorderSide
    {
        TOP, LEFT, BOTTOM, RIGHT, DIAGONAL
    }

    public enum BorderStyle
    {
        NONE,
        THIN,
        MEDIUM,
        DASHED,
        DOTTED,
        THICK,
        DOUBLE,
        HAIR,
        MEDIUM_DASHED,
        DASH_DOT,
        MEDIUM_DASH_DOT,
        DASH_DOT_DOT,
        MEDIUM_DASH_DOT_DOT,
        SLANT_DASH_DOT,
    }
    public class BorderElement:IComparable
    {
        internal BorderStyle style;
        internal string? rgbColor;
        internal static BorderElement NONE = new BorderElement(BorderStyle.NONE, null);
        internal BorderElement(BorderStyle style, string? rgbColor)
        {
            this.style = style;
            this.rgbColor = rgbColor;
        }
        internal void Write(string name, XmlBufferWriter w)
        {
            w.Append("<").Append(name);
            if (style.Equals(BorderStyle.NONE) && rgbColor == null)
            {
                w.Append("/>");
            }
            else
            {
                if (!style.Equals(BorderStyle.NONE))
                {
                    w.Append(" style=\"").Append(Border.GetStyleString(style)).Append("\"");
                }
                w.Append(">");
                if (!string.IsNullOrWhiteSpace(rgbColor))
                {
                    w.Append("<color rgb=\"").Append(rgbColor).Append("\"/>");
                }
                w.Append("</").Append(name).Append(">");
            }
        }

        public int CompareTo(object? obj)
        {
            if (obj is BorderElement element1)
            {
                if (element1.style.Equals(style) && element1.rgbColor!=null && element1.rgbColor.Equals(rgbColor))
                {
                    return 0;
                }
            }
            return 1;
        }
    }
    
}
