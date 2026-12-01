using Frameset.Core.Dao.Utils;
using Frameset.Core.Exceptions;
using Frameset.Core.FileSystem;
using Frameset.Core.Model;
using Frameset.Core.Reflect;
using Frameset.Core.Utils;
using Microsoft.IdentityModel.Tokens;

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Reflection;
using System.Text;
using System.Text.Json;


namespace Frameset.Core.Common
{
    public static class ConvertUtil
    {
        private static readonly string[] DEFAULTFORMATTER = { "yyyy-MM-dd", "yyyy-MM-dd HH:mm:ss", "MM-dd-yy" };
        public static object ParseByType(Type targetType, object input)
        {
            object? retVal = null;
            object? source = input;
            Trace.Assert(input != null, "must not be null!");
            if (input.GetType() == typeof(JsonElement))
            {
                source = ((JsonElement)input).GetRawText();
            }
            if (source == null)
            {
                throw new NotSupportedException();
            }
            if (targetType.Equals(source.GetType()))
            {
                retVal = source;
            }
            else
            {
                //adjust if is Nullable property
                if (targetType.IsGenericType && targetType.GetGenericTypeDefinition() == typeof(Nullable<>))
                {
                    targetType = targetType.GetGenericArguments()[0];
                }
                if (targetType.IsEnum)
                {
                    retVal = Enum.Parse(targetType, source.ToString()!);
                }
                else
                {
                    switch (Type.GetTypeCode(targetType))
                    {
                        case TypeCode.Int32:
                            retVal = Convert.ToInt32(source);
                            break;
                        case TypeCode.Int16:
                            retVal = Convert.ToInt16(source);
                            break;
                        case TypeCode.Int64:
                            retVal = Convert.ToInt64(source);
                            break;
                        case TypeCode.Single:
                            retVal = Convert.ToSingle(source);
                            break;
                        case TypeCode.Double:
                            retVal = Convert.ToDouble(source);
                            break;
                        case TypeCode.Decimal:
                            retVal = Convert.ToDecimal(source);
                            break;
                        case TypeCode.DateTime:
                            DateTime? time = ParseDateTime(source);
                            if (time.HasValue)
                            {
                                retVal = time.Value;
                            }
                            break;
                        case TypeCode.Boolean:
                            retVal = string.Equals(source.ToString(), Constants.VALID,
                                         StringComparison.OrdinalIgnoreCase) ||
                                     string.Equals(source.ToString(), Constants.TRUEVALUE, StringComparison.OrdinalIgnoreCase);
                            break;
                        default:
                            if (targetType.Equals(typeof(byte[])))
                            {
                                string? str = source.ToString();
                                Trace.Assert(!string.IsNullOrWhiteSpace(str), "");
                                retVal = Encoding.UTF8.GetBytes(str);
                            }
                            else if (targetType.Equals(typeof(DateTimeOffset)))
                            {
                                TimeZoneInfo timeZoneInfo = TimeZoneInfo.Local;
                                if (input.GetType().Equals(typeof(DateTime)))
                                {
                                    retVal = new DateTimeOffset((DateTime)source, timeZoneInfo.BaseUtcOffset);
                                }
                                else
                                {
                                    DateTime? stime = ParseDateTime(source);
                                    if (stime.HasValue)
                                    {
                                        retVal = new DateTimeOffset(stime.Value, timeZoneInfo.BaseUtcOffset);
                                    }
                                }
                            }
                            else
                            {
                                retVal = source.ToString();
                            }
                            break;
                    }
                }
            }
            Trace.Assert(retVal != null, "");
            return retVal;

        }
        public static DateTime? ParseDateTime(object dateStr, string? formatter = null)
        {
            DateTime? retTime = null;
            if (dateStr.GetType().Equals(typeof(DateTime)))
            {
                return (DateTime)dateStr;
            }
            if (dateStr.GetType().Equals(typeof(DateTime?)))
            {
                return (DateTime?)dateStr;
            }
            if (dateStr.GetType().Equals(typeof(long)))
            {
                retTime = DateTimeOffset.FromUnixTimeMilliseconds(Convert.ToInt64(dateStr)).LocalDateTime;
            }
            else
            {
                if (!string.IsNullOrWhiteSpace(formatter))
                {
                    if (DateTime.TryParseExact(dateStr.ToString(), formatter, null, DateTimeStyles.None, out DateTime parseDate))
                    {
                        return parseDate;
                    }
                }
                foreach (string pattern in DEFAULTFORMATTER)
                {
                    string? dateStr1 = dateStr.ToString();
                    Trace.Assert(!string.IsNullOrWhiteSpace(dateStr1));
                    Tuple<bool, DateTime> parseTuple = GuessTimeFormat(dateStr1, pattern);
                    if (parseTuple.Item1)
                    {
                        retTime = parseTuple.Item2;
                        break;
                    }
                }

            }
            return retTime;
        }
        public static string DatetimeToString(object dateTime, string formatter)
        {
            if (typeof(DateTime).Equals(dateTime.GetType()))
            {
                return ((DateTime)dateTime).ToString(formatter);
            }
            else if (typeof(DateTimeOffset).Equals(dateTime.GetType()))
            {
                return ((DateTimeOffset)dateTime).ToString(formatter);
            }
            throw new NotSupportedException("type mistmatch");
        }
        public static Tuple<bool, DateTime> GuessTimeFormat(string dateStr, string pattern)
        {
            if (DateTime.TryParseExact(dateStr, pattern, null, DateTimeStyles.None, out DateTime parseDate))
            {
                return new Tuple<bool, DateTime>(true, parseDate);
            }
            return new Tuple<bool, DateTime>(false, DateTime.MinValue);
        }
        public static void ToDict(object obj, Dictionary<string, object> dict)
        {
            if (obj.GetType().IsSubclassOf(typeof(BaseModel)))
            {
                List<FieldContent> fieldContents = EntityReflectUtils.GetFieldsContent(obj.GetType());
                foreach (FieldContent fieldContent in fieldContents)
                {
                    object? value = fieldContent.Getter(obj);
                    Trace.Assert(value != null, "");
                    dict.TryAdd(fieldContent.PropertyName, value);
                }
            }
            else
            {
                PropertyInfo[] propertyInfos = obj.GetType().GetProperties();
                foreach (PropertyInfo prop in propertyInfos)
                {
                    string name = prop.Name;
                    MethodInfo? info = prop.GetMethod;
                    object? value = info?.Invoke(obj, null);
                    Trace.Assert(value != null, "");
                    dict.TryAdd(name, value);
                }
            }
        }
        public static void FromInput<T>(object input, out T retObj)
        {
            Type targetType = typeof(T);
            retObj = Activator.CreateInstance<T>();
            Trace.Assert(retObj != null);
            Dictionary<string, MethodParam> paramMap = AnnotationUtils.ReflectObject(targetType);
            if (input.GetType().IsTypeDictionary())
            {
                Dictionary<string, object>? inputDict = input as Dictionary<string, object>;
                Trace.Assert(inputDict != null, "");
                foreach (var item in inputDict)
                {
                    string key = StringUtils.Capitalize(item.Key);
                    if (paramMap.TryGetValue(key, out MethodParam? param) && item.Value != null)
                    {
                        param.Setter(retObj, ConvertUtil.ParseByType(param.ParamType, item.Value));
                    }
                }
            }
            else
            {
                Dictionary<string, MethodParam> sourceMethodMap = AnnotationUtils.ReflectObject(input.GetType());
                foreach (var entry in sourceMethodMap)
                {
                    if (entry.Value != null && paramMap.TryGetValue(entry.Key, out MethodParam? param))
                    {
                        object? invokeObj = entry.Value.Getter(input);
                        if (invokeObj != null)
                        {
                            param.Setter(retObj, ConvertUtil.ParseByType(param.ParamType, invokeObj));
                        }
                    }
                }

            }
        }
        public static void ToDictRef(object obj, out Dictionary<string, object> dict)
        {
            dict = [];
            if (obj.GetType().IsSubclassOf(typeof(BaseModel)))
            {
                List<FieldContent> fieldContents = EntityReflectUtils.GetFieldsContent(obj.GetType());
                foreach (FieldContent fieldContent in fieldContents)
                {
                    object? value = fieldContent.Getter(obj);
                    if (value != null)
                    {
                        dict.TryAdd(fieldContent.PropertyName, value);
                    }
                }
            }
            else
            {
                PropertyInfo[] propertyInfos = obj.GetType().GetProperties();
                foreach (PropertyInfo prop in propertyInfos)
                {
                    string name = prop.Name;
                    MethodInfo? info = prop.GetMethod;
                    object? value = info?.Invoke(obj, null);
                    Trace.Assert(value != null, "");
                    dict.TryAdd(name, value);
                }
            }
        }
        public static void WrapUpdate(BaseEntity origin, BaseEntity update)
        {
            Trace.Assert(origin.GetType().Equals(update.GetType()), "must have same type!");
            List<FieldContent> fieldContents = EntityReflectUtils.GetFieldsContent(origin.GetType());
            foreach (FieldContent fieldContent in fieldContents)
            {
                object? value = fieldContent.Getter(update);
                if (value != null || update.GetDirties().Contains(fieldContent.PropertyName))
                {
                    fieldContent.Setter(origin, value);
                }
            }

        }
        public static object? GetListsByType<V>(Type genericType, Type listType, List<V> input)
        {
            Trace.Assert(genericType.IsGenericType, "");
            Type constructType = genericType.MakeGenericType(listType);
            object? obj = Activator.CreateInstance(constructType);
            MethodInfo? info = constructType.GetMethod("Add");
            if (!input.IsNullOrEmpty())
            {
                foreach (V entity in input)
                {
                    info?.Invoke(obj, [entity]);
                }
            }
            return obj;

        }
        public static object ConvertStringToTargetObject(object value, DataSetColumnMeta meta, string dateTimeFormatter = "yyyy-MM-dd HH:mm:ss")
        {
            object? retObj = TranslateValue(value, meta.ColumnType, meta.ColumnCode, dateTimeFormatter);
            if (retObj == null && meta.DefaultValue != null)
            {
                retObj = meta.DefaultValue;
            }
            Trace.Assert(retObj != null, "");
            return retObj;
        }
        private static object? TranslateValue(object valueObj, Constants.MetaType columnType, string columnName, string dateTimeFormatter)
        {
            object? retObj;
            try
            {
                if (valueObj == null)
                {
                    return null;
                }
                string? value = valueObj.ToString();
                Trace.Assert(!string.IsNullOrWhiteSpace(value), "");
                if (columnType.Equals(Constants.MetaType.INTEGER))
                {
                    if (value.Contains('.'))
                    {
                        value = value[..value.IndexOf('.')];
                    }
                    retObj = Convert.ToInt32(value);
                }
                else if (columnType.Equals(Constants.MetaType.LONG))
                {
                    if (value.Contains('.'))
                    {
                        value = value[..value.IndexOf('.')];
                    }
                    retObj = Convert.ToInt64(value);
                }

                else if (columnType.Equals(Constants.MetaType.DOUBLE))
                {
                    retObj = Convert.ToDouble(value);
                }

                else if (columnType.Equals(Constants.MetaType.TIMESTAMP))
                {
                    retObj = ParseDateTime(value, dateTimeFormatter);
                }
                else if (columnType.Equals(Constants.MetaType.DATE))
                {
                    retObj = ParseDateTime(value, "yyyy-MM-dd");
                }
                else
                {
                    retObj = valueObj;
                }
            }
            catch (Exception ex)
            {
                throw new OperationFailedException($"columnName ={columnName},type={columnType} with value={valueObj} failed! type mismatch,Please check!", ex);
            }
            return retObj;
        }
    }
}
