using System.Net;
using EventTicketing.Api.Infrastructure.RateLimiting;
using Microsoft.AspNetCore.Http;

namespace EventTicketing.UnitTests.Infrastructure;

public sealed class ClientAddressTests
{
    private static HttpContext Request(string remote, string? forwardedFor = null)
    {
        var context = new DefaultHttpContext();
        context.Connection.RemoteIpAddress = IPAddress.Parse(remote);
        if (forwardedFor is not null)
        {
            context.Request.Headers["X-Forwarded-For"] = forwardedFor;
        }

        return context;
    }

    [Fact]
    [Trait("AC", "AC-20.1")]
    public void Of_RequestThroughLocalTunnel_UsesTheOriginalClientFromForwardedFor()
    {
        ClientAddress.Of(Request("127.0.0.1", "203.0.113.5, 76.76.21.9")).ShouldBe("203.0.113.5");
        ClientAddress.Of(Request("::1", "198.51.100.7")).ShouldBe("198.51.100.7");
    }

    [Fact]
    [Trait("AC", "AC-20.1")]
    public void Of_RequestThroughPlatformLoadBalancer_UsesTheOriginalClientFromForwardedFor()
    {
        ClientAddress.Of(Request("10.204.3.17", "203.0.113.5, 76.76.21.9")).ShouldBe("203.0.113.5");
        ClientAddress.Of(Request("172.20.0.4", "198.51.100.7")).ShouldBe("198.51.100.7");
        ClientAddress.Of(Request("192.168.1.10", "198.51.100.8")).ShouldBe("198.51.100.8");
        ClientAddress.Of(Request("100.64.12.1", "198.51.100.9")).ShouldBe("198.51.100.9");
        ClientAddress.Of(Request("::ffff:10.1.2.3", "198.51.100.10")).ShouldBe("198.51.100.10");
        ClientAddress.Of(Request("fd12:3456::1", "2001:db8::5")).ShouldBe("2001:db8::5");
    }

    [Fact]
    [Trait("AC", "AC-20.1")]
    public void Of_DirectRequest_IgnoresForwardedForAndUsesTheConnection()
    {
        // A caller on the public internet could write any X-Forwarded-For; only loopback and private proxies are trusted.
        ClientAddress.Of(Request("203.0.113.5", "10.0.0.1")).ShouldBe("203.0.113.5");
        ClientAddress.Of(Request("172.32.0.1", "198.51.100.7")).ShouldBe("172.32.0.1");
        ClientAddress.Of(Request("2001:db8::1", "198.51.100.7")).ShouldBe("2001:db8::1");
    }

    [Fact]
    [Trait("AC", "AC-20.1")]
    public void Of_LocalRequestWithoutForwardedFor_UsesTheConnection()
    {
        ClientAddress.Of(Request("127.0.0.1")).ShouldBe("127.0.0.1");
        ClientAddress.Of(Request("127.0.0.1", "not-an-ip")).ShouldBe("127.0.0.1");
    }
}
