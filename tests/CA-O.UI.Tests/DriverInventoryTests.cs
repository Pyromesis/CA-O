using CAO.Shared;
using CAO.UI.Helpers;
using Xunit;

namespace CAO.UI.Tests;

public sealed class DriverInventoryFilterTests
{
    private static IReadOnlyList<DriverDiagnostic> Devices() => new[]
    {
        Device("Audio Alpha", "MEDIA", "Contoso"),
        Device("GPU Beta", "Display", "Contoso", problemCode: 10),
        Device("Chipset Gamma", "System", "Northbridge", problemCode: 28, signed: null),
        Device("Network Delta", "Net", "Atheros", signed: false),
        Device("USB Alpha", "USB", "Contoso", present: false),
    };

    [Theory]
    [InlineData(DriverInventoryFilter.All, "Audio Alpha|GPU Beta|Chipset Gamma|Network Delta|USB Alpha")]
    [InlineData(DriverInventoryFilter.Problems, "GPU Beta|Chipset Gamma")]
    [InlineData(DriverInventoryFilter.MissingDriver, "Chipset Gamma")]
    [InlineData(DriverInventoryFilter.Unsigned, "Network Delta")]
    [InlineData(DriverInventoryFilter.Phantoms, "USB Alpha")]
    public void Filter_SelectsOnlyTheRequestedState(DriverInventoryFilter filter, string expectedNames)
    {
        var result = DriverInventory.Filter(Devices(), null, filter);

        Assert.Equal(expectedNames.Split('|'), result.Select(device => device.Name));
    }

    [Theory]
    [InlineData("  audio  ", "Audio Alpha")]
    [InlineData("display", "GPU Beta")]
    [InlineData("NORTHBRIDGE", "Chipset Gamma")]
    [InlineData("alpha", "Audio Alpha|USB Alpha")]
    public void Filter_SearchesNameClassAndManufacturerIgnoringCase(string query, string expectedNames)
    {
        var result = DriverInventory.Filter(Devices(), query, DriverInventoryFilter.All);

        Assert.Equal(expectedNames.Split('|'), result.Select(device => device.Name));
    }

    [Fact]
    public void Filter_AppliesTextAndStateTogether()
    {
        var result = DriverInventory.Filter(Devices(), "alpha", DriverInventoryFilter.Phantoms);

        Assert.Equal("USB Alpha", Assert.Single(result).Name);
    }

    [Fact]
    public void Filter_RejectsAnUnknownStateInsteadOfReturningMisleadingResults()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            DriverInventory.Filter(Devices(), null, (DriverInventoryFilter)999));
    }

    private static DriverDiagnostic Device(
        string name,
        string deviceClass,
        string manufacturer,
        int problemCode = 0,
        bool? signed = true,
        bool present = true) =>
        new(name, deviceClass, manufacturer, "1.0", "20240101000000.000000-000",
            signed, problemCode == 0 ? "OK" : "Error", problemCode,
            $"SWD\\TEST\\{name}", $"HW\\{name}", "oem.inf", manufacturer, present);
}

public sealed class DriverInventoryDetailsTests
{
    [Fact]
    public void Describe_IncludesEveryAvailableDriverValue()
    {
        var driver = new DriverDiagnostic(
            "Device Name", "Device Class", "Manufacturer Name", "2.3.4",
            "Raw Driver Date", null, "Raw Status", 28,
            "PNP-ID", "HARDWARE-ID", "oem42.inf", "Provider Name", false);

        var details = DriverInventoryDetails.Describe(driver);

        Assert.Contains("Nombre: Device Name", details);
        Assert.Contains("Clase: Device Class", details);
        Assert.Contains("Fabricante: Manufacturer Name", details);
        Assert.Contains("Proveedor: Provider Name", details);
        Assert.Contains("Versión: 2.3.4", details);
        Assert.Contains("Fecha: Raw Driver Date", details);
        Assert.Contains("Firma: Firma desconocida", details);
        Assert.Contains("Estado: Raw Status", details);
        Assert.Contains("Código de problema: 28", details);
        Assert.Contains(DriverConflicts.DescribeProblem(28), details);
        Assert.Contains("Presente: No", details);
        Assert.Contains("ID PnP: PNP-ID", details);
        Assert.Contains("ID de hardware: HARDWARE-ID", details);
        Assert.Contains("INF: oem42.inf", details);
    }
}

public sealed class DriverInventoryCsvTests
{
    [Fact]
    public void Create_EscapesDelimitersQuotesAndLineBreaksAndExportsEveryField()
    {
        var driver = new DriverDiagnostic(
            "Device, \"Alpha\"",
            "Display\nAdapter",
            "Contoso, Inc.",
            "1.0",
            "20240101000000.000000-000",
            false,
            "OK\r\nReady",
            0,
            "PCI\\VEN_1234&DEV_1",
            "PCI\\VEN_1234",
            "oem1.inf",
            "Provider \"Quoted\"",
            false);

        var csv = DriverInventoryCsv.Create(new[] { driver });

        var expected =
            "\"Name\",\"DeviceClass\",\"Manufacturer\",\"Version\",\"Date\",\"IsSigned\",\"Status\",\"ProblemCode\",\"PnpDeviceId\",\"HardwareId\",\"InfName\",\"Provider\",\"IsPresent\"\r\n" +
            "\"Device, \"\"Alpha\"\"\",\"Display\nAdapter\",\"Contoso, Inc.\",\"1.0\",\"20240101000000.000000-000\",\"false\",\"OK\r\nReady\",\"0\",\"PCI\\VEN_1234&DEV_1\",\"PCI\\VEN_1234\",\"oem1.inf\",\"Provider \"\"Quoted\"\"\",\"false\"\r\n";
        Assert.Equal(expected, csv);
    }

    [Fact]
    public void Create_PreservesUnknownSignatureAsAnEmptyValue()
    {
        var driver = new DriverDiagnostic(
            "Device", "Class", "Manufacturer", "1.0", "Date", null, "OK", 0);

        var csv = DriverInventoryCsv.Create(new[] { driver });

        Assert.Contains("\"Date\",\"\",\"OK\",\"0\"", csv);
    }
}
