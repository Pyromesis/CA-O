using CAO.Core.Abstractions;
using CAO.Core.Catalog;
using CAO.Core.Gaming;
using CAO.Core.Optimizations.Storage;
using CAO.Shared;
using Xunit;

namespace CAO.Core.Tests;

[CollectionDefinition("ExpansionCatalog", DisableParallelization = true)]
public sealed class ExpansionCatalogCollection { }

/// <summary>Contratos de las nuevas limpiezas y solucionadores seguros.</summary>
[Collection("ExpansionCatalog")]
public sealed class ExpansionCatalogTests : IDisposable
{
    private static readonly string[] CleanupIds =
    [
        "cleanup-browser-crash-reports",
        "cleanup-nuget-http-cache",
        "cleanup-gradle-download-cache",
    ];

    private static readonly string[] FixIds =
    [
        "restart-update-transfer-services",
        "restart-store-app-services",
        "restart-windows-biometric-service",
        "restart-camera-frame-server",
    ];

    private readonly string _profile = Path.Combine(Path.GetTempPath(), $"cao-expansion-{Guid.NewGuid():N}");
    private readonly Func<string, string[]> _originalScanner = TempFileCleanupOptimization.ProfileRootScanner;

    public ExpansionCatalogTests()
    {
        foreach (var relative in new[]
        {
            @"AppData\Local\Google\Chrome\User Data\Crashpad\reports",
            @"AppData\Local\Microsoft\Edge\User Data\Crashpad\reports",
            @"AppData\Local\NuGet\v3-cache",
            @"AppData\Local\NuGet\Scratch",
            @".gradle\caches\modules-2\files-2.1",
        })
        {
            Directory.CreateDirectory(Path.Combine(_profile, relative));
        }
        TempFileCleanupOptimization.ProfileRootScanner = _ => [_profile];
        TempFileCleanupOptimization.ResetProfileCache();
    }

    public void Dispose()
    {
        TempFileCleanupOptimization.ProfileRootScanner = _originalScanner;
        TempFileCleanupOptimization.ResetProfileCache();
        try { Directory.Delete(_profile, recursive: true); } catch { }
    }

    [Theory]
    [InlineData("cleanup-browser-crash-reports")]
    [InlineData("cleanup-nuget-http-cache")]
    [InlineData("cleanup-gradle-download-cache")]
    public async Task NewCleanups_OnlyTouchTheirApprovedDirectories(string id)
    {
        var optimization = Resolve(id);

        var preview = await optimization.PreviewAsync(new MemoryRegistry());

        Assert.NotEmpty(preview.Lines);
        switch (id)
        {
            case "cleanup-browser-crash-reports":
                Assert.All(preview.Lines, line =>
                {
                    Assert.Contains(@"Crashpad\reports", line.Target, StringComparison.OrdinalIgnoreCase);
                    Assert.Contains("*.dmp", line.Target, StringComparison.OrdinalIgnoreCase);
                    Assert.Contains(">30d", line.Target, StringComparison.Ordinal);
                });
                break;
            case "cleanup-nuget-http-cache":
                Assert.All(preview.Lines, line =>
                {
                    Assert.True(line.Target.Contains(@"NuGet\v3-cache", StringComparison.OrdinalIgnoreCase)
                        || line.Target.Contains(@"NuGet\Scratch", StringComparison.OrdinalIgnoreCase), line.Target);
                    Assert.DoesNotContain(@".nuget\packages", line.Target, StringComparison.OrdinalIgnoreCase);
                });
                break;
            default:
                Assert.All(preview.Lines, line =>
                {
                    Assert.Contains(@".gradle\caches\modules-2\files-2.1", line.Target, StringComparison.OrdinalIgnoreCase);
                    Assert.DoesNotContain("projects", line.Target, StringComparison.OrdinalIgnoreCase);
                });
                break;
        }
    }

    [Theory]
    [InlineData("restart-update-transfer-services", new[] { "wuauserv", "bits", "DoSvc" })]
    [InlineData("restart-store-app-services", new[] { "InstallService", "AppReadiness" })]
    [InlineData("restart-windows-biometric-service", new[] { "WbioSrvc" })]
    [InlineData("restart-camera-frame-server", new[] { "FrameServer" })]
    public async Task NewFixes_RestartOnlyTheirDocumentedServices(string id, string[] expectedServices)
    {
        var services = new FakeServices();
        var optimization = Resolve(id);
        var context = new OptimizationContext { Registry = new MemoryRegistry(), Services = services };

        var result = await optimization.ApplyAsync(context);

        Assert.True(result.Success, result.MessageEs);
        var expectedCalls = expectedServices.SelectMany(name => new[] { "stop:" + name, "start:" + name });
        Assert.Equal(expectedCalls, services.Calls);
        Assert.DoesNotContain(services.Calls, call => call.Contains("vgc", StringComparison.OrdinalIgnoreCase)
            || call.Contains("easy", StringComparison.OrdinalIgnoreCase)
            || call.Contains("battle", StringComparison.OrdinalIgnoreCase));
        var verification = await optimization.VerifyAsync(context);
        Assert.Equal(VerificationStatus.Passed, verification.Status);
    }

    [Fact]
    public void NewEntries_NeverInterfereWithAntiCheats()
    {
        var context = SystemContextFactory.Default() with
        {
            AntiCheats =
            [
                new AntiCheatInfo(AntiCheatKind.Vanguard, "Vanguard", ["vgc"]),
                new AntiCheatInfo(AntiCheatKind.EasyAntiCheat, "EAC", ["EasyAntiCheat"]),
                new AntiCheatInfo(AntiCheatKind.BattlEye, "BattlEye", ["BEService"]),
            ],
            KernelProtectedGameRunning = true,
        };

        foreach (var id in CleanupIds.Concat(FixIds))
        {
            var definition = Resolve(id).Definition;
            Assert.Equal(AntiCheatImpact.None, definition.AntiCheatImpact);
            Assert.Equal(SecurityImpact.None, definition.SecurityImpact);
            Assert.False(GameCompatibilityPolicy.IsBlocked(id, context), id);
            Assert.False(AntiCheatGuard.IsHardBlocked(definition, context), id);
        }
    }

    [Fact]
    public void OnlyCleanupsEnterTheDefaultBatch()
    {
        foreach (var id in CleanupIds)
            Assert.Contains(CatalogProjections.BatchDefault, optimization => optimization.Definition.Id == id);
        foreach (var id in FixIds)
        {
            Assert.True(CatalogProjections.RepairIds.Contains(id), $"Falta {id} en RepairIds: {string.Join(", ", CatalogProjections.RepairIds)}");
            Assert.DoesNotContain(CatalogProjections.BatchDefault, optimization => optimization.Definition.Id == id);
        }
    }

    [Theory]
    [InlineData("cleanup-browser-crash-reports")]
    [InlineData("cleanup-nuget-http-cache")]
    [InlineData("cleanup-gradle-download-cache")]
    public void NewCleanups_UseTheHeavyTimeout(string id)
    {
        Assert.Contains(id, TimeoutProfile.HeavyOptimizationIds);
    }

    private static CAO.Core.Abstractions.IOptimization Resolve(string id)
    {
        var optimization = OptimizationCatalog.All.FirstOrDefault(candidate =>
            candidate.Definition.Id.Equals(id, StringComparison.Ordinal));
        Assert.True(optimization is not null, $"Falta {id} en el catálogo de producción.");
        return optimization!;
    }

    private sealed class FakeServices : IServiceManager
    {
        public List<string> Calls { get; } = [];
        public string? GetStartType(string serviceName) => "Automatic";
        public void SetStartType(string serviceName, string startType) => Calls.Add("set:" + serviceName);
        public Task StopAsync(string serviceName, CancellationToken ct = default)
        {
            Calls.Add("stop:" + serviceName);
            return Task.CompletedTask;
        }
        public Task StartAsync(string serviceName, CancellationToken ct = default)
        {
            Calls.Add("start:" + serviceName);
            return Task.CompletedTask;
        }
        public bool Exists(string serviceName) => true;
    }
}
