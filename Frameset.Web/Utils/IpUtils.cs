using Microsoft.AspNetCore.Http;
using System.Net;

namespace Frameset.Web.Utils
{
    public static class IpUtils
    {
        public static string? GetClientIpAddress(this HttpRequest request, bool checkForProxy = false)
        {
            if (request == null) return null;

            string? ip = NormalizeIpAddress(request.HttpContext?.Connection?.RemoteIpAddress);
            if (!checkForProxy)
                return ip;

            string? proxy = GetForwardedIpAddress(request.Headers["X-Forwarded-For"].FirstOrDefault());
            if (!string.IsNullOrEmpty(proxy))
                return proxy;

            proxy = GetForwardedIpAddress(request.Headers["Forwarded"].FirstOrDefault(), true);
            if (!string.IsNullOrEmpty(proxy))
                return proxy;

            proxy = GetForwardedIpAddress(request.Headers["X-Real-IP"].FirstOrDefault());
            return proxy ?? ip;
        }
        private static string? GetForwardedIpAddress(string? headerValue, bool isForwardedHeader = false)
        {
            if (string.IsNullOrWhiteSpace(headerValue))
                return null;

            foreach (var value in headerValue.Split(','))
            {
                string? candidate = value?.Trim();
                if (string.IsNullOrWhiteSpace(candidate))
                    continue;

                if (isForwardedHeader)
                {
                    candidate = candidate.Split(';')
                        .Select(segment => segment?.Trim())
                        .FirstOrDefault(segment => segment != null && segment.StartsWith("for=", StringComparison.OrdinalIgnoreCase));

                    if (string.IsNullOrWhiteSpace(candidate))
                        continue;

                    candidate = candidate.Substring(4).Trim();
                }

                candidate = candidate.Trim('"');

                if (candidate.StartsWith("[", StringComparison.Ordinal) && candidate.Contains("]", StringComparison.Ordinal))
                    candidate = candidate.Substring(1, candidate.IndexOf(']') - 1);
                else if (candidate.Count(ch => ch == ':') == 1)
                {
                    var parts = candidate.Split(':');
                    if (parts.Length == 2 && IPAddress.TryParse(parts[0], out _))
                        candidate = parts[0];
                }


                if (string.Equals(candidate, "unknown", StringComparison.OrdinalIgnoreCase))
                    continue;

                if (IPAddress.TryParse(candidate, out var address))
                    return NormalizeIpAddress(address);
            }

            return null;
        }

        /// <summary>
        /// Return as IPv4 address if the address is an IPv4-mapped IPv6 address,
        /// otherwise return the original address as a string.
        /// </summary>
        /// <param name="address"></param>
        /// <returns></returns>
        private static string? NormalizeIpAddress(IPAddress? address)
        {
            if (address == null)
                return null;

            if (address.IsIPv4MappedToIPv6)
                address = address.MapToIPv4();

            return address.ToString();
        }

    }
}
