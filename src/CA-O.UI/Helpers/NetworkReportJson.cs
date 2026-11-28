using System.Text.Json;
using CAO.Core.GameNetwork;
using CAO.Infrastructure.Networking;

namespace CAO.UI.Helpers;

public sealed record NetworkRegionReportRow(
    string RegionId,
    string Name,
    string Area,
    string PingText,
    string JitterText,
    string LossText,
    string GradeText);

/// <summary>Informe local de mediciones reales; no añade valores estimados.</summary>
public static class NetworkReportJson
{
    private static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
    };

    public static string Serialize(
        IEnumerable<NetworkRegionReportRow> regions,
        LatencyComparison? comparison,
        BufferbloatReport? bufferbloat)
    {
        ArgumentNullException.ThrowIfNull(regions);
        return JsonSerializer.Serialize(new NetworkDiagnosticsReport(
            DateTime.UtcNow,
            regions.ToList(),
            comparison,
            bufferbloat), Options);
    }

    private sealed record NetworkDiagnosticsReport(
        DateTime CreatedUtc,
        IReadOnlyList<NetworkRegionReportRow> Regions,
        LatencyComparison? Comparison,
        BufferbloatReport? Bufferbloat);
}
