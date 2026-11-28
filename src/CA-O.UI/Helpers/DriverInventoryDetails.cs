using CAO.Shared;

namespace CAO.UI.Helpers;

/// <summary>Detalle íntegro y seleccionable de los datos ya leídos de un dispositivo.</summary>
public static class DriverInventoryDetails
{
    public static string Describe(DriverDiagnostic driver)
    {
        ArgumentNullException.ThrowIfNull(driver);
        return string.Join("\n", new[]
        {
            $"Nombre: {Value(driver.Name)}",
            $"Clase: {Value(driver.DeviceClass)}",
            $"Fabricante: {Value(driver.Manufacturer)}",
            $"Proveedor: {Value(driver.Provider)}",
            $"Versión: {Value(driver.Version)}",
            $"Fecha: {Value(driver.Date)}",
            $"Firma: {DriverConflicts.SignedLabel(driver.IsSigned)}",
            $"Estado: {Value(driver.Status)}",
            $"Código de problema: {driver.ProblemCode} — {DriverConflicts.DescribeProblem(driver.ProblemCode)}",
            $"Presente: {(driver.IsPresent ? "Sí" : "No")}",
            $"ID PnP: {Value(driver.PnpDeviceId)}",
            $"ID de hardware: {Value(driver.HardwareId)}",
            $"INF: {Value(driver.InfName)}",
        });
    }

    private static string Value(string? value) =>
        string.IsNullOrWhiteSpace(value) ? "—" : value;
}
