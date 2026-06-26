using WarehouseHub.Infrastructure.Security;

namespace WarehouseHub.API.Extensions;

public static class HttpClientInfoExtensions
{
    public static ClientInfo GetClientInfo(this HttpContext httpContext)
    {
        string userAgent = httpContext.Request.Headers.UserAgent.ToString();
        string ip = httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
        string browser = userAgent.Contains("Chrome", StringComparison.OrdinalIgnoreCase) ? "Chrome"
            : userAgent.Contains("Firefox", StringComparison.OrdinalIgnoreCase) ? "Firefox"
            : userAgent.Contains("Edge", StringComparison.OrdinalIgnoreCase) ? "Edge"
            : "Other";
        string device = userAgent.Contains("Mobile", StringComparison.OrdinalIgnoreCase) ? "Mobile" : "Desktop";
        return new ClientInfo(ip, browser, device);
    }
}
