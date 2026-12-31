using Frameset.Core.Common;
using Frameset.Core.Dao.Utils;
using Frameset.Core.Reflect;
using Frameset.Office.Annotation;
using Frameset.Office.Element;
using Microsoft.IdentityModel.Tokens;
using System;
using System.Collections.Generic;
using System.Data;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using Frameset.Office.Meta;

namespace Frameset.Office.Excel.Meta
{
    public class ExcelSheetProp
    {
        internal ExcelSheetProp()
        {

        }
        public string SheetName
        {
            get; internal set;
        } = null!;
        public int StartRow
        {
            get; internal set;
        } = 2;
        public int StartCol
        {
            get; internal set;
        } = 1;
        public int TableId
        {
            get; internal set;
        }
        public bool FillHeader
        {
            get; internal set;
        } = true;
        public string TemplateFile
        {
            get; internal set;
        } = null!;
        public List<ExcelCellProp> CellProps
        {
            get; internal set;
        } = [];
        public int MaxRows
        {
            get; internal set;
        } = 500000;
        public int WriteBufferSize
        {
            get; set;
        } = 0;
        public SheetVisibility Visibility
        {
            get; internal set;
        }
        internal Dictionary<string, FieldContent> fieldInfoMap = [];
        public Type EntityType
        {
            get; internal set;
        } = null!;
        public int? FlushOutBufferSize
        {
            get; set;
        }
        public int MaxSheetSize
        {
            get; set;
        }

        public BorderStyle DefaultBorderStyle
        {
            get;
            set;
        } = BorderStyle.NONE;

        public string DefaultBorderColor
        {
            get;
            set;
        } = "000000";

        public Fill? DefaultFill
        {
            get;
            set;
        }
        public void AddCellProp(string columnName, string columnCode, Constants.MetaType columnType)
        {
            CellProps.Add(new ExcelCellProp(columnName, columnCode, columnType));
        }
        public void AddCellProp(string columnName, string columnCode, Constants.MetaType columnType, string formula)
        {
            CellProps.Add(new ExcelCellProp(columnName, columnCode, columnType, formula));
        }
        public void AddCellProp(string columnName, string columnCode, Constants.MetaType columnType, bool needMerge)
        {
            CellProps.Add(new ExcelCellProp(columnName, columnCode, columnType, needMerge));
        }
        public void AddCellProp(ExcelCellProp cellprop)
        {
            CellProps.Add(cellprop);
        }

        public Border GetDefaultBorder()
        {
            return new Border(new BorderElement(DefaultBorderStyle, DefaultBorderColor));
        }
        public static ExcelSheetProp FromEntityDefine(Type entityType)
        {
            ExcelSheetProp propDef = new()
            {
                EntityType = entityType
            };
            object[] attributes = entityType.GetCustomAttributes(false);
            Dictionary<int, ExcelCellProp> cellMap = [];
            if (attributes.Length > 0)
            {
                for (int i = 0; i < attributes.Length; i++)
                {
                    if (attributes[i].GetType().Equals(typeof(ExcelSheetAttribute)))
                    {
                        ExcelSheetAttribute? sheetAttribute = attributes[i] as ExcelSheetAttribute;
                        Trace.Assert(sheetAttribute != null);
                        propDef.MaxRows = sheetAttribute.MaxRows != -1 ? sheetAttribute.MaxRows : 500000;
                        propDef.SheetName ??= sheetAttribute.Name ?? "sheet1";
                        propDef.FillHeader = sheetAttribute.FillHeader;
                        propDef.Visibility = sheetAttribute.Visibility ?? SheetVisibility.VISIBLE;
                    }
                }
            }
            int totalNum = 0;
            PropertyInfo[] propertyInfos = entityType.GetProperties();
            if (propertyInfos.Length > 0)
            {
                foreach (PropertyInfo prop in propertyInfos)
                {
                    object[] propAttr = prop.GetCustomAttributes(false);
                    string propName = prop.Name;
                    string columnName = prop.Name;

                    if (propAttr.Length > 0)
                    {
                        ExcelCellProp cellProp = new()
                        {
                            ColumnCode = propName
                        };
                        Constants.MetaType metaType = Constants.MetaTypeOfType(prop.PropertyType);
                        cellProp.ColumnType = metaType;
                        for (int i = 0; i < propAttr.Length; i++)
                        {
                            ParseAttribute(propAttr, cellProp, columnName, totalNum);
                        }
                        FieldBuilder builder = new(entityType);
                        Trace.Assert(prop.GetMethod != null && prop.SetMethod != null);
                        builder.Property(prop).PropertyName(propName).FieldName(columnName).DataType(metaType)
                            .Getter(ReflectionUtils.GetGetter(entityType, propName)).Setter(ReflectionUtils.GetSetter(entityType, propName));
                        propDef.fieldInfoMap.TryAdd(propName, builder.Build());
                        cellMap.TryAdd(cellProp.Index, cellProp);
                        totalNum++;
                    }
                }
                FieldInfo[] fieldInfos = entityType.GetFields();
                if (fieldInfos.Length > 0)
                {
                    foreach (FieldInfo field in fieldInfos)
                    {
                        object[] propAttr = field.GetCustomAttributes(false);
                        string propName = field.Name;
                        string columnName = field.Name;
                        if (propAttr.Length > 0)
                        {
                            ExcelCellProp cellProp = new()
                            {
                                ColumnCode = propName
                            };
                            Constants.MetaType metaType = Constants.MetaTypeOfType(field.GetType());
                            cellProp.ColumnType = metaType;
                            for (int i = 0; i < propAttr.Length; i++)
                            {
                                ParseAttribute(propAttr, cellProp, columnName, totalNum);
                            }

                            FieldBuilder builder = new(entityType);
                            builder.PropertyName(propName).FieldName(columnName).FieldInfo(field).DataType(cellProp.ColumnType)
                                .Getter(ReflectionUtils.GetGetter(entityType, propName)).Setter(ReflectionUtils.GetSetter(entityType, propName));
                            propDef.fieldInfoMap.TryAdd(propName, builder.Build());
                            cellMap.TryAdd(cellProp.Index, cellProp);
                            totalNum++;
                        }

                    }
                }
                foreach (var item in cellMap.OrderBy(it => it.Key).ToList())
                {
                    propDef.AddCellProp(item.Value);
                }
            }
            return propDef;
        }
        public static ExcelSheetProp FromDataReader(IDataReader reader, string timeFormat = "yyyy-MM-dd", Dictionary<string, string>? nameMapping = null)
        {
            Trace.Assert(reader.FieldCount > 0, "empty reader");
            ExcelSheetProp prop = new();
            for (int i = 0; i < reader.FieldCount; i++)
            {
                string propName = reader.GetName(i);
                string columName = propName;
                Constants.MetaType metaType = Constants.MetaTypeOfType(reader.GetFieldType(i));
                if (nameMapping != null && !nameMapping.IsNullOrEmpty() && nameMapping.TryGetValue(propName, out string? mapColumName))
                {
                    columName = mapColumName;
                }
                ExcelCellProp cellProp = new(columName, propName, metaType);
                if (Constants.MetaType.DATE.Equals(metaType) || Constants.MetaType.TIMESTAMP.Equals(metaType))
                {
                    cellProp.Format = timeFormat;
                }
                prop.AddCellProp(cellProp);
            }
            return prop;
        }

        internal static void ParseAttribute(object[] propAttr, ExcelCellProp cellProp, string columnName, int totalNum)
        {
            int orderPos = totalNum;
            for (int i = 0; i < propAttr.Length; i++)
            {

                if (propAttr[i].GetType().Equals(typeof(ExcelColumnAttribute)))
                {
                    ExcelColumnAttribute? a = propAttr[i] as ExcelColumnAttribute;
                    Trace.Assert(a != null);
                    cellProp.ColumnName = a.ColumnName ?? columnName;
                    orderPos = a.Order != -1 ? a.Order : totalNum;
                    cellProp.Format = a.Format;
                    cellProp.FormatId = a.FormatId;
                    cellProp.Width = a.Width;
                    cellProp.Formula = a.Formula;
                    cellProp.ValidationFormual = a.ListDataValidation;
                    if (!cellProp.Formula.IsNullOrEmpty())
                    {
                        cellProp.ColumnType = Constants.MetaType.FORMULA;
                    }
                }
                else if (propAttr[i].GetType().Equals(typeof(ExcelColumnNameAttribute)))
                {
                    ExcelColumnNameAttribute? nameAttribute = propAttr[i] as ExcelColumnNameAttribute;
                    Trace.Assert(nameAttribute != null);
                    cellProp.ColumnName = nameAttribute.ColumnName;
                }
                else if (propAttr[i].Equals(typeof(ExcelColumnIndexAttribute)))
                {
                    ExcelColumnIndexAttribute? indexAttribute = propAttr[i] as ExcelColumnIndexAttribute;
                    Trace.Assert(indexAttribute != null);
                    orderPos = indexAttribute.Index;
                }
                else if (propAttr[i].Equals(typeof(ExcelFormulaAttribute)))
                {
                    ExcelFormulaAttribute? formulaAttribute = propAttr[i] as ExcelFormulaAttribute;
                    Trace.Assert(formulaAttribute != null);
                    cellProp.Formula = formulaAttribute.Formula;
                }
            }
            cellProp.Index = orderPos;
        }
        public static ExcelSheetProp FromDataReader()
        {
            return new ExcelSheetProp();
        }
        public Dictionary<string, FieldContent> GetFieldMap()
        {
            return fieldInfoMap;
        }
    }
    public class SheetPropBuilder
    {
        private ExcelSheetProp prop = new();
        internal SheetPropBuilder()
        {

        }
        public static SheetPropBuilder NewBuilder()
        {
            SheetPropBuilder b = new();
            return b;
        }
        public SheetPropBuilder AddCellProp(string columnName, string columnCode, Constants.MetaType columnType, string formula)
        {
            prop.CellProps.Add(new(columnName, columnCode, columnType, formula));
            return this;
        }
        public SheetPropBuilder AddCellProp(string columnName, string columnCode, Constants.MetaType columnType, bool needMerge = false)
        {
            prop.CellProps.Add(new(columnName, columnCode, columnType, needMerge));
            return this;
        }
        public SheetPropBuilder AddCellProp(string columnName, string columnCode, string listValidation)
        {
            prop.CellProps.Add(new(columnName, columnCode, listValidation));
            return this;
        }
        public SheetPropBuilder AddCellProp(ExcelCellProp cellprop)
        {
            prop.CellProps.Add(cellprop);
            return this;
        }

        public SheetPropBuilder DefaultBorderStyle(BorderStyle style)
        {
            prop.DefaultBorderStyle = style;
            return this;
        }

        public SheetPropBuilder DefaultBorderColor(string color)
        {
            prop.DefaultBorderColor = color;
            return this;
        }
        public SheetPropBuilder StartRow(int startRow)
        {
            Trace.Assert(startRow > 0, "start Row must large than zero!");
            prop.StartRow = startRow;
            return this;
        }
        public SheetPropBuilder StartCol(int startCol)
        {
            Trace.Assert(startCol > 0, "start Column must large than zero!");
            prop.StartCol = startCol;
            return this;
        }
        public SheetPropBuilder SheetName(string sheetName)
        {
            Trace.Assert(!sheetName.IsNullOrEmpty(), "");
            prop.SheetName = sheetName;
            return this;
        }
        public SheetPropBuilder TemplateFile(string templateFile)
        {
            Trace.Assert(!templateFile.IsNullOrEmpty(), "");
            prop.TemplateFile = templateFile;
            return this;
        }
        public SheetPropBuilder MaxRows(int maxRows)
        {
            Trace.Assert(maxRows > 0, "must large than zero!");
            prop.MaxRows = maxRows;
            return this;
        }
        public SheetPropBuilder FlushOutBufferSize(int bufferSize)
        {
            Trace.Assert(bufferSize > 81920, "must large than 81920!");
            prop.FlushOutBufferSize = bufferSize;
            return this;
        }

        public SheetPropBuilder DefaultFill(Fill fill)
        {
            prop.DefaultFill = fill;
            return this;
        }
        public ExcelSheetProp Build()
        {
            return prop;
        }

    }
    public class ExcelCellProp
    {
        public string ColumnName
        {
            get; internal set;
        } = null!;
        public string ColumnCode
        {
            get; internal set;
        } = null!;
        public Constants.MetaType ColumnType
        {
            get; internal set;
        }
        public string Formula
        {
            get; internal set;
        } = null!;
        public string Format
        {
            get; internal set;
        } = null!;
        public bool NeedMerge
        {
            get; internal set;
        }
        public int FormatId
        {
            get; internal set;
        }
        public double Width
        {
            get; internal set;
        }
        public int Index
        {
            get; set;
        }
        public string ValidationFormual
        {
            get; set;
        } = string.Empty;
        internal ExcelCellProp()
        {

        }

        public ExcelCellProp(string columnName, string columnCode, Constants.MetaType columnType, bool needMerge)
        {
            this.ColumnCode = columnCode;
            this.ColumnName = columnName;
            this.ColumnType = columnType;
            this.NeedMerge = needMerge;
        }
        public ExcelCellProp(string columnName, string columnCode, Constants.MetaType columnType, string formula)
        {
            this.ColumnCode = columnCode;
            this.ColumnName = columnName;
            this.ColumnType = columnType;
            this.Formula = formula;
        }
        public ExcelCellProp(string columnName, string columnCode, string listformula)
        {
            this.ColumnName = columnName;
            this.ColumnCode = columnCode;
            ColumnType = Constants.MetaType.STRING;
            ValidationFormual = listformula;
        }

        public ExcelCellProp(string columnName, string columnCode, Constants.MetaType columnType)
        {
            this.ColumnCode = columnCode;
            this.ColumnName = columnName;
            this.ColumnType = columnType;
            this.NeedMerge = false;
        }

    }
}
