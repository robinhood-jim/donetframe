using Frameset.Core.Context;
using Microsoft.AspNetCore.Http;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Frameset.Web.Common
{
    public class CustomDateTimeConverter : JsonConverter<DateTime>
    {
        private readonly string _format;
        private AsyncLocal<string?> _tempFormat = new();

        // Default to a specific format if none is provided
        public CustomDateTimeConverter(string format = "yyyy-MM-dd HH:mm:ss")
        {
            _format = format;
        }

        public override DateTime Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            return DateTime.ParseExact(reader.GetString()!, _format, System.Globalization.CultureInfo.InvariantCulture);
        }

        public override void Write(Utf8JsonWriter writer, DateTime value, JsonSerializerOptions options)
        {
            string? formatStr = _tempFormat.Value ?? _format;
            writer.WriteStringValue(value.ToString(formatStr));

        }
        public void SetDateTimeFormat(string format)
        {
            IHttpContextAccessor httpContext = RegServiceContext.GetBean<IHttpContextAccessor>();
            httpContext.HttpContext!.Response.OnCompleted(() =>
            {
                _tempFormat.Value = null;
                return Task.CompletedTask;
            });
        }


    }
}
