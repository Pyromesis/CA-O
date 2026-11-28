using CAO.Core.Abstractions;
using CAO.Shared;
using CAO.Shared.IPC;
using Xunit;

namespace CAO.Core.Tests;

public sealed class OperationResultCodesTests
{
    [Theory]
    [InlineData(null, ErrorCodes.TxnApplyFailed)]
    [InlineData("", ErrorCodes.TxnApplyFailed)]
    [InlineData("   ", ErrorCodes.TxnApplyFailed)]
    [InlineData(ErrorCodes.TxnRecoveryPending, ErrorCodes.TxnRecoveryPending)]
    [InlineData(ErrorCodes.SecReadOnlyMode, ErrorCodes.SecReadOnlyMode)]
    [InlineData("CAO-GAME-001", "CAO-GAME-001")]
    [InlineData("not-admin", "not-admin")]
    public void WireCode_PropagatesTheEngineCode_AndFallsBackToTheGenericOne(
        string? engineError, string expected)
    {
        Assert.Equal(expected, OperationResultCodes.WireCode(engineError));
    }

    [Fact]
    public void WireCode_TrimsTheEngineCode()
    {
        Assert.Equal(ErrorCodes.TxnRecoveryPending,
            OperationResultCodes.WireCode($"  {ErrorCodes.TxnRecoveryPending}\r\n"));
    }

    [Theory]
    [InlineData(true, "  informe real  ", "informe real")]
    [InlineData(true, "   ", null)]
    [InlineData(false, "fallo", null)]
    public void SuccessText_OnlyReturnsAUsefulSuccessfulMessage(bool success, string message, string? expected)
    {
        var result = success ? OperationResult.Ok(message) : OperationResult.Fail(message, "test");

        Assert.Equal(expected, OperationResultCodes.SuccessText(result));
    }

    [Fact]
    public void IpcOk_CanCarryTheSuccessMessageWithoutInventingDetailJson()
    {
        var response = IpcResponse.Ok(safeMessage: "informe real");

        Assert.True(response.Accepted);
        Assert.Equal("informe real", response.SafeMessage);
        Assert.Null(response.DetailJson);
    }
}