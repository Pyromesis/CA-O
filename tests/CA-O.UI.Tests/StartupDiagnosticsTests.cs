using Xunit;

namespace CAO.UI.Tests;

[CollectionDefinition("StartupDiagnostics", DisableParallelization = true)]
public sealed class StartupDiagnosticsCollection { }

[Collection("StartupDiagnostics")]
public sealed class StartupDiagnosticsTests
{
    [Fact]
    public void BootMark_CanMirrorStagesToAnExplicitTraceFile()
    {
        var path = Path.Combine(Path.GetTempPath(), $"cao-startup-{Guid.NewGuid():N}.log");
        Environment.SetEnvironmentVariable("CAO_STARTUP_LOG", path);
        try
        {
            App.BootMark("etapa-prueba");

            var text = File.ReadAllText(path);
            Assert.Contains("etapa-prueba", text, StringComparison.Ordinal);
            Assert.Contains(" ms]", text, StringComparison.Ordinal);
        }
        finally
        {
            Environment.SetEnvironmentVariable("CAO_STARTUP_LOG", null);
            try { File.Delete(path); } catch { }
        }
    }
}
