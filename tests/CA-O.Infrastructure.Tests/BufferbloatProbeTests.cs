using CAO.Infrastructure.Networking;
using System.Net;
using Xunit;

namespace CAO.Infrastructure.Tests;

/// <summary>La medición remota y los límites de datos no dependen de una red real.</summary>
public sealed class BufferbloatProbeTests
{
    [Fact]
    public void DiagnosticTarget_IsPublicRemoteAddress_NotTheGateway()
    {
        var target = IPAddress.Parse(BufferbloatProbe.DiagnosticTarget);

        Assert.Equal(IPAddress.Parse("1.1.1.1"), target);
        Assert.False(IPAddress.IsLoopback(target));
    }

    [Fact]
    public void UploadLoad_IsBoundedToTwentyMegabytes()
    {
        Assert.Equal(20 * 1024 * 1024, BufferbloatProbe.MaxUploadBytes);
    }
}
