using System.Net;

namespace PCF.API.Extensions;

/// <summary>
/// Extension methods for HttpContext to extract client information
/// </summary>
public static class HttpContextExtensions
{
    /// <summary>
    /// Get client IP address from HTTP context
    /// Handles X-Forwarded-For header for proxied requests
    /// </summary>
    private static string? GetClientIpAddress(this HttpContext context)
    {
        // Check X-Forwarded-For header first (for proxy/load balancer)
        var forwardedFor = context.Request.Headers["X-Forwarded-For"].FirstOrDefault();
        if (!string.IsNullOrEmpty(forwardedFor))
        {
            // X-Forwarded-For can contain multiple IPs, take the first one
            var ips = forwardedFor.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            if (ips.Length > 0)
            {
                return ips[0];
            }
        }

        // Check X-Real-IP header (some proxies use this)
        var realIp = context.Request.Headers["X-Real-IP"].FirstOrDefault();
        if (!string.IsNullOrEmpty(realIp))
        {
            return realIp;
        }

        // Fall back to remote IP address
        var remoteIp = context.Connection.RemoteIpAddress;
        if (remoteIp != null)
        {
            // Handle IPv6 localhost
            if (remoteIp.IsIPv4MappedToIPv6 && remoteIp.MapToIPv4().Equals(IPAddress.Loopback))
            {
                return "127.0.0.1";
            }

            // Handle IPv6 localhost
            if (remoteIp.Equals(IPAddress.IPv6Loopback))
            {
                return "::1";
            }

            // Map IPv4-mapped IPv6 address to IPv4
            if (remoteIp.IsIPv4MappedToIPv6)
            {
                return remoteIp.MapToIPv4().ToString();
            }

            return remoteIp.ToString();
        }

        return null;
    }

    /// <summary>
    /// Get User-Agent string from HTTP headers
    /// </summary>
    private static string? GetUserAgent(this HttpContext context)
    {
        return context.Request.Headers["User-Agent"].FirstOrDefault();
    }

    /// <summary>
    /// Get device information parsed from User-Agent
    /// Returns a simplified description of the device/browser
    /// </summary>
    private static string GetDeviceInfo(this HttpContext context)
    {
        var userAgent = context.GetUserAgent();
        if (string.IsNullOrEmpty(userAgent))
        {
            return "Unknown Device";
        }

        // Parse user agent to extract device info
        // This is a simplified parser - for production, consider using UAParser library
        var deviceInfo = ParseDeviceInfo(userAgent);
        return deviceInfo;
    }

    /// <summary>
    /// Simple user agent parser
    /// For production, consider using UAParser.Core NuGet package
    /// </summary>
    private static string ParseDeviceInfo(string userAgent)
    {
        var ua = userAgent.ToLowerInvariant();

        // Mobile devices
        if (ua.Contains("iphone"))
        {
            return "iPhone - " + ExtractBrowser(ua);
        }
        if (ua.Contains("ipad"))
        {
            return "iPad - " + ExtractBrowser(ua);
        }
        if (ua.Contains("android"))
        {
            var device = ua.Contains("mobile") ? "Android Phone" : "Android Tablet";
            return device + " - " + ExtractBrowser(ua);
        }

        // Desktop OS
        var os = "Unknown OS";
        if (ua.Contains("windows nt 10.0"))
        {
            os = "Windows 10/11";
        }
        else if (ua.Contains("windows nt"))
        {
            os = "Windows";
        }
        else if (ua.Contains("mac os x"))
        {
            os = "macOS";
        }
        else if (ua.Contains("linux"))
        {
            os = "Linux";
        }

        var browser = ExtractBrowser(ua);
        return $"{os} - {browser}";
    }

    /// <summary>
    /// Extract browser name from user agent
    /// </summary>
    private static string ExtractBrowser(string ua)
    {
        // Check browsers in order (most specific first)
        if (ua.Contains("edg/"))
        {
            return "Edge";
        }
        if (ua.Contains("chrome/"))
        {
            return "Chrome";
        }
        if (ua.Contains("safari/") && !ua.Contains("chrome"))
        {
            return "Safari";
        }
        if (ua.Contains("firefox/"))
        {
            return "Firefox";
        }
        if (ua.Contains("opera/") || ua.Contains("opr/"))
        {
            return "Opera";
        }
        if (ua.Contains("msie") || ua.Contains("trident/"))
        {
            return "Internet Explorer";
        }

        // API clients
        if (ua.Contains("postman"))
        {
            return "Postman";
        }
        if (ua.Contains("curl"))
        {
            return "cURL";
        }
        if (ua.Contains("python"))
        {
            return "Python";
        }

        return "Unknown Browser";
    }

    /// <summary>
    /// Get all client information at once
    /// </summary>
    public static (string? IpAddress, string? UserAgent, string? DeviceInfo) GetClientInfo(this HttpContext context)
    {
        return (
            context.GetClientIpAddress(),
            context.GetUserAgent(),
            context.GetDeviceInfo()
        );
    }
}
