using System.Net;

namespace EventTicketing.Api.Infrastructure.RateLimiting;

/// <summary>
/// The caller's address for per-IP rate limiting (AC-20.1). Behind a proxy every request arrives from the proxy, so the
/// original client is the first address in <c>X-Forwarded-For</c>. The header is trusted only when the connection comes
/// from loopback (the local ngrok agent, W-10) or a private network (the hosting platform's load balancer, W-12),
/// because a caller on the public internet could write any value into it.
/// </summary>
public static class ClientAddress
{
    private const string ForwardedForHeader = "X-Forwarded-For";

    private static readonly IPNetwork[] TrustedProxyNetworks =
    [
        IPNetwork.Parse("10.0.0.0/8"),
        IPNetwork.Parse("172.16.0.0/12"),
        IPNetwork.Parse("192.168.0.0/16"),
        IPNetwork.Parse("100.64.0.0/10"),
        IPNetwork.Parse("fc00::/7"),
    ];

    public static string Of(HttpContext context)
    {
        var remote = context.Connection.RemoteIpAddress;
        if (remote is not null && IsTrustedProxy(remote))
        {
            var first = context.Request.Headers[ForwardedForHeader].ToString().Split(',')[0].Trim();
            if (IPAddress.TryParse(first, out var client))
            {
                return client.ToString();
            }
        }

        return remote?.ToString() ?? "unknown";
    }

    private static bool IsTrustedProxy(IPAddress address)
    {
        if (address.IsIPv4MappedToIPv6)
        {
            address = address.MapToIPv4();
        }

        return IPAddress.IsLoopback(address) || Array.Exists(TrustedProxyNetworks, network => network.Contains(address));
    }
}
