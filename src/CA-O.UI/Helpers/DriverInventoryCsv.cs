using System.Globalization;
using System.Text;
using CAO.Shared;

namespace CAO.UI.Helpers;

/// <summary>CSV estándar (RFC 4180) del inventario, sin consultar ni cambiar el sistema.</summary>
public static class DriverInventoryCsv
{
    private static readonly string[] Headers =
    {
        "Name", "DeviceClass", "Manufacturer", "Version", "Date", "IsSigned",
        "Status", "ProblemCode", "PnpDeviceId", "HardwareId", "InfName", "Provider", "IsPresent",
    };

    public static string Create(IEnumerable<DriverDiagnostic> drivers)
    {
        ArgumentNullException.ThrowIfNull(drivers);
        var csv = new StringBuilder();
        AppendRow(csv, Headers);
        foreach (var driver in drivers)
        {
            AppendRow(csv, new[]
            {
                driver.Name,
                driver.DeviceClass,
                driver.Manufacturer,
                driver.Version,
                driver.Date,
                FormatNullableBoolean(driver.IsSigned),
                driver.Status,
                driver.ProblemCode.ToString(CultureInfo.InvariantCulture),
                driver.PnpDeviceId,
                driver.HardwareId,
                driver.InfName,
                driver.Provider,
                driver.IsPresent ? "true" : "false",
            });
        }
        return csv.ToString();
    }

    private static string FormatNullableBoolean(bool? value) =>
        value.HasValue ? (value.Value ? "true" : "false") : string.Empty;

    private static void AppendRow(StringBuilder csv, IEnumerable<string?> fields)
    {
        csv.Append(string.Join(',', fields.Select(Escape)));
        csv.Append("\r\n");
    }

    private static string Escape(string? value) =>
        $"\"{(value ?? string.Empty).Replace("\"", "\"\"")}\"";
}
