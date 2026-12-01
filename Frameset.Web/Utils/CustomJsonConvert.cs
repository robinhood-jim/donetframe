using Frameset.Core.Context;
using Microsoft.AspNetCore.Http;
using System.Collections;
using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Frameset.Web.Utils
{
    public class CustomJsonConvert : JsonConverter<object>
    {
        private readonly string _format;
        private const string FormatItemKey = "__CustomJsonDateFormat";


        public CustomJsonConvert(string dateFormat = "yyyy-MM-dd HH:mm:ss")
        {
            _format = dateFormat;
        }
        public void SetDateFormat(string dateTimeFormat)
        {
            IHttpContextAccessor accessor = RegServiceContext.GetBean<IHttpContextAccessor>();
            var context = accessor.HttpContext;
            if (context is not null)
            {
                context.Items[FormatItemKey] = dateTimeFormat;
            }

        }
        private string ActiveFormat()
        {
            IHttpContextAccessor accessor = RegServiceContext.GetBean<IHttpContextAccessor>();
            return accessor.HttpContext?.Items[FormatItemKey] as string ?? _format;
        }
        public override bool CanConvert(Type typeToConvert)
        {
            return typeToConvert == typeof(object)
                || typeToConvert == typeof(DateTime)
                || typeToConvert == typeof(DateTime?);
        }

        public override object? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            if (typeToConvert == typeof(DateTime))
            {
                if (reader.TokenType != JsonTokenType.String)
                    throw new JsonException($"Expected string token for DateTime, got {reader.TokenType}.");

                string? str = reader.GetString();
                if (string.IsNullOrWhiteSpace(str))
                    return default(DateTime);

                if (DateTime.TryParseExact(str, ActiveFormat(), CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime dt)
                    || DateTime.TryParseExact(str, _format, CultureInfo.InvariantCulture, DateTimeStyles.None, out dt)
                    || DateTime.TryParse(str, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out dt))
                {
                    return dt;
                }

                throw new JsonException($"Unable to parse '{str}' as DateTime.");
            }
            using JsonDocument doc = JsonDocument.ParseValue(ref reader);
            return ConvertJsonElement(doc.RootElement, typeToConvert, ActiveFormat());
        }
        private object? ConvertJsonElement(JsonElement element, Type targetType, string activeFormat)
        {
            switch (element.ValueKind)
            {
                case JsonValueKind.Null:
                case JsonValueKind.Undefined:
                    return null;

                case JsonValueKind.True:
                    return true;

                case JsonValueKind.False:
                    return false;

                case JsonValueKind.Number:
                    object? retobj = null;
                    switch (Type.GetTypeCode(targetType))
                    {
                        case TypeCode.Int32:
                            retobj = element.GetInt32();
                            break;
                        case TypeCode.Int16:
                            retobj = element.GetInt16();
                            break;
                        case TypeCode.Double:
                            retobj = element.GetDouble();
                            break;
                        case TypeCode.Int64:
                            retobj = element.GetInt64();
                            break;
                        case TypeCode.Single:
                            retobj = element.GetSingle();
                            break;
                        case TypeCode.Decimal:
                            retobj = element.GetDecimal();
                            break;
                        default:
                            retobj = element.GetDouble();
                            break;
                    }
                    return retobj;

                case JsonValueKind.String:
                    string str = element.GetString()!;
                    if (DateTime.TryParseExact(str, activeFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime dt)
                        || DateTime.TryParseExact(str, _format, CultureInfo.InvariantCulture, DateTimeStyles.None, out dt))
                    {
                        return dt;
                    }
                    return str;

                case JsonValueKind.Array:
                    var list = new List<object?>(element.GetArrayLength());
                    foreach (JsonElement item in element.EnumerateArray())
                    {
                        list.Add(ConvertJsonElement(item, targetType, activeFormat));
                    }
                    return list;

                case JsonValueKind.Object:
                    var dict = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase);
                    foreach (JsonProperty prop in element.EnumerateObject())
                    {
                        dict[prop.Name] = ConvertJsonElement(prop.Value, targetType, activeFormat);
                    }
                    return dict;

                default:
                    return element.Clone();
            }
        }
        public override void Write(Utf8JsonWriter writer, object value, JsonSerializerOptions options)
        {
            if (value == null)
            {
                writer.WriteNullValue();
            }
            else
            {
                switch (Type.GetTypeCode(value.GetType()))
                {
                    case TypeCode.Int16:
                        writer.WriteNumberValue((short)value);
                        break;
                    case TypeCode.Int32:
                        writer.WriteNumberValue((int)value);
                        break;
                    case TypeCode.Int64:
                        writer.WriteNumberValue((long)value);
                        break;
                    case TypeCode.Double:
                        writer.WriteNumberValue((double)value);
                        break;
                    case TypeCode.Decimal:
                        writer.WriteNumberValue((decimal)value);
                        break;
                    case TypeCode.Char:
                        writer.WriteNumberValue((char)value);
                        break;
                    case TypeCode.DateTime:
                        writer.WriteStringValue(((DateTime)value).ToString(ActiveFormat(), CultureInfo.CurrentCulture));
                        break;
                    case TypeCode.Boolean:
                        writer.WriteBooleanValue((bool)value);
                        break;
                    case TypeCode.Single:
                        writer.WriteNumberValue((float)value);
                        break;
                    default:
                        if (value is IDictionary dict)
                        {
                            writer.WriteStartObject();
                            foreach (DictionaryEntry entry in dict)
                            {
                                string key = entry.Key?.ToString() ?? string.Empty;
                                if (options.PropertyNamingPolicy is not null)
                                    key = options.PropertyNamingPolicy.ConvertName(key);

                                writer.WritePropertyName(key);
                                Write(writer, entry.Value!, options);
                            }
                            writer.WriteEndObject();
                        }
                        else if (value is IEnumerable enumerable and not string)
                        {
                            writer.WriteStartArray();
                            foreach (var item in enumerable)
                            {
                                Write(writer, item, options);
                            }
                            writer.WriteEndArray();
                            return;
                        }
                        else
                            JsonSerializer.Serialize(writer, value, value.GetType(), options);
                        break;

                }

            }
        }


    }
}
