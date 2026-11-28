using CAO.Shared.IPC;
using CAO.UI.Pages;
using Xunit;

namespace CAO.UI.Tests;

public sealed class SolucionarExpansionTests
{
    [Fact]
    public void SuccessDetail_UsesTheRealServiceMessage()
    {
        var response = new IpcResponse(true, null, "3 servicios reiniciados", null);

        Assert.Equal("3 servicios reiniciados", SolucionarPage.SuccessDetail(response));
    }

    [Fact]
    public void SuccessDetail_HasAHonestFallback()
    {
        Assert.Equal("Solucionado.", SolucionarPage.SuccessDetail(new IpcResponse(true, null, "  ", null)));
    }
}
