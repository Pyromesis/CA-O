using CAO.Shared;

namespace CAO.UI.Helpers;

public enum DriverInventoryFilter
{
    All,
    Problems,
    MissingDriver,
    Unsigned,
    Phantoms,
}

/// <summary>Filtro local y sin efectos del inventario de dispositivos.</summary>
public static class DriverInventory
{
    public static IReadOnlyList<DriverDiagnostic> Filter(
        IEnumerable<DriverDiagnostic> drivers,
        string? query,
        DriverInventoryFilter filter)
    {
        ArgumentNullException.ThrowIfNull(drivers);
        Func<DriverDiagnostic, bool> matchesState = filter switch
        {
            DriverInventoryFilter.All => _ => true,
            DriverInventoryFilter.Problems => DriverConflicts.IsProblem,
            DriverInventoryFilter.MissingDriver => DriverConflicts.IsMissing,
            DriverInventoryFilter.Unsigned => DriverConflicts.IsUnsigned,
            DriverInventoryFilter.Phantoms => DriverConflicts.IsPhantom,
            _ => throw new ArgumentOutOfRangeException(nameof(filter), filter, null),
        };

        var text = query?.Trim();
        return drivers.Where(driver =>
            matchesState(driver) && MatchesText(driver, text)).ToList();
    }

    private static bool MatchesText(DriverDiagnostic driver, string? query) =>
        string.IsNullOrEmpty(query) ||
        (driver.Name ?? string.Empty).Contains(query, StringComparison.OrdinalIgnoreCase) ||
        (driver.DeviceClass ?? string.Empty).Contains(query, StringComparison.OrdinalIgnoreCase) ||
        (driver.Manufacturer ?? string.Empty).Contains(query, StringComparison.OrdinalIgnoreCase);
}
