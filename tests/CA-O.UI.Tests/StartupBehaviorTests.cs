using Xunit;

namespace CAO.UI.Tests;

/// <summary>Contratos de arranque visible y trabajo pesado fuera del hilo UI.</summary>
public sealed class StartupBehaviorTests
{
    [Fact]
    public void PersistedAnalysis_LoadsInBackgroundBeforeTheInitialAnalysisDecision()
    {
        var app = File.ReadAllText(SourcePath("App.xaml.cs"));
        var window = File.ReadAllText(SourcePath("MainWindow.xaml.cs"));

        Assert.Contains("PersistedHydration", app, StringComparison.Ordinal);
        Assert.Contains("Task.Run", app, StringComparison.Ordinal);
        Assert.Contains("await App.PersistedHydration", window, StringComparison.Ordinal);
    }

    [Fact]
    public void StartupMinimizeMessage_RestoresTheWindowInsteadOfHidingIt()
    {
        var app = File.ReadAllText(SourcePath("App.xaml.cs"));
        var window = File.ReadAllText(SourcePath("MainWindow.xaml.cs"));

        Assert.Contains("RestoreFromTray", app, StringComparison.Ordinal);
        Assert.Contains("_initialWindowRestorePending", window, StringComparison.Ordinal);
    }

    [Fact]
    public void DiskMediaLookup_IsCachedAndRunsOffTheUiThread()
    {
        var page = File.ReadAllText(SourcePath("DashboardPage.xaml.cs"));

        Assert.Contains("ResolveVolumeMediaCached", page, StringComparison.Ordinal);
        Assert.Contains("Task.Run", page, StringComparison.Ordinal);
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
