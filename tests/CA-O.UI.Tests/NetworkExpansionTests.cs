using CAO.Core.GameNetwork;
using CAO.Infrastructure.Networking;
using CAO.UI.Helpers;
using System.Text.Json;
using Xunit;

namespace CAO.UI.Tests;

/// <summary>Contratos de las nuevas mediciones de Red gaming, sin tocar la red real.</summary>
public sealed class NetworkExpansionTests
{
    [Fact]
    public void LatencyComparison_ReportsDeltasWithoutClaimingCausality()
    {
        var baseline = LatencyStats.From([20, 22, 24, 26]);
        var candidate = LatencyStats.From([18, 20, 22, 24]);

        var comparison = LatencyComparison.Compare(baseline, candidate);

        Assert.True(comparison.CanCompare);
        Assert.Equal(-2.0, comparison.MedianDeltaMs);
        Assert.Equal(-2.0, comparison.P95DeltaMs);
        Assert.Equal(0.0, comparison.LossDeltaPercentagePoints);
        Assert.DoesNotContain("caus", comparison.ReasonEs, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData(4, 5)]
    [InlineData(4, 4)]
    public void LatencyComparison_RejectsIncomparableOrMissingMeasurements(int baselineSent, int candidateSent)
    {
        var baseline = LatencyStats.From(Enumerable.Repeat<double?>(null, baselineSent).ToList());
        var candidate = LatencyStats.From(Enumerable.Repeat<double?>(null, candidateSent).ToList());

        var comparison = LatencyComparison.Compare(baseline, candidate);

        Assert.False(comparison.CanCompare);
        Assert.False(string.IsNullOrWhiteSpace(comparison.ReasonEs));
    }

    [Fact]
    public void NetworkReportJson_RoundTripsRealMeasurements()
    {
        var baseline = LatencyStats.From([20, 20, 20, 20]);
        var candidate = LatencyStats.From([25, 25, 25, 25]);
        var comparison = LatencyComparison.Compare(baseline, candidate);
        var bufferbloat = new BufferbloatReport(
            new BufferbloatMeasurement(10, 30, 200, 0),
            new BufferbloatMeasurement(10, 20, 100, 1),
            DateTime.UtcNow);
        var regions = new[]
        {
            new NetworkRegionReportRow("us-east-1", "Virginia", "Norteamérica", "20 ms", "1 ms", "0 %", "Excelente"),
        };

        var json = NetworkReportJson.Serialize(regions, comparison, bufferbloat);
        using var document = JsonDocument.Parse(json);

        Assert.Equal("us-east-1", document.RootElement.GetProperty("regions")[0].GetProperty("regionId").GetString());
        Assert.Equal(5.0, document.RootElement.GetProperty("comparison").GetProperty("medianDeltaMs").GetDouble());
        Assert.Equal(200.0, document.RootElement.GetProperty("bufferbloat").GetProperty("download").GetProperty("latencyIncreasePercent").GetDouble());
    }

    [Theory]
    [InlineData("BufferbloatButton", "OnBufferbloatClick")]
    [InlineData("CaptureBaselineButton", "OnCaptureBaselineClick")]
    [InlineData("CompareBaselineButton", "OnCompareBaselineClick")]
    [InlineData("ExportNetworkReportButton", "OnExportNetworkReportClick")]
    public void NetworkExpansionControls_AreWired(string controlId, string handler)
    {
        var xaml = File.ReadAllText(SourcePath("NetworkPage.xaml"));
        var code = File.ReadAllText(SourcePath("NetworkPage.xaml.cs"));

        Assert.Contains($"x:Name=\"{controlId}\"", xaml, StringComparison.Ordinal);
        Assert.Contains($"Click=\"{handler}\"", xaml, StringComparison.Ordinal);
        Assert.Contains(handler, code, StringComparison.Ordinal);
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
