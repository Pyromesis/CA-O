using CAO.Shared;
using CAO.Shared.IPC;
using Xunit;

namespace CAO.UI.Tests;

/// <summary>Contrato de tiempo y cancelación del botón Restaurar snapshot.</summary>
public sealed class RestoreFlowTests
{
    [Fact]
    public void SnapshotRevert_UsesTheHeavyResponseBudget()
    {
        var payload = new RevertOptimizationPayload(Guid.NewGuid().ToString());

        var timeout = PrivilegedPipeClient.ResponseTimeoutFor(
            PrivilegedOperationKind.RevertOptimization,
            payload,
            snapshotRevert: true);

        Assert.Equal(TimeoutProfile.ClientResponseHeavy, timeout);
    }

    [Fact]
    public void RestorePage_ForwardsAHeavyCancellationBudgetToTheViewModel()
    {
        var code = File.ReadAllText(SourcePath("RestorePage.xaml.cs"));

        Assert.Contains("new CancellationTokenSource(TimeoutProfile.DispatchHeavy)", code, StringComparison.Ordinal);
        Assert.Contains("_vm.RevertAsync(snapshotId, cts.Token)", code, StringComparison.Ordinal);
        Assert.DoesNotContain("_vm.RevertCommand.ExecuteAsync(snapshotId)", code, StringComparison.Ordinal);
    }

    [Fact]
    public void RestoreViewModel_UsesTheSnapshotSpecificClientOperation()
    {
        var code = File.ReadAllText(SourcePath(Path.Combine("ViewModels", "RestoreViewModel.cs")));

        Assert.Contains("_pipe.RevertSnapshotAsync(snapshotId, ct)", code, StringComparison.Ordinal);
    }

    private static string SourcePath(string relative)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "CA-O.sln")))
            dir = dir.Parent;
        Assert.True(dir is not null, "No se encontró CA-O.sln.");
        return Path.Combine(dir!.FullName, "src", "CA-O.UI", relative);
    }
}
