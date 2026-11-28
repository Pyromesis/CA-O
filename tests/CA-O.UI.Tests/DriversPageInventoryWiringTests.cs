using System.Xml.Linq;
using Xunit;

namespace CAO.UI.Tests;

/// <summary>
/// Comprueba el contrato XAML que no puede ejercitarse sin una ventana WinUI.
/// Los handlers y su comportamiento compilable se validan al construir el proyecto.
/// </summary>
public sealed class DriversPageInventoryWiringTests
{
    private static readonly XNamespace Xaml = "http://schemas.microsoft.com/winfx/2006/xaml/presentation";
    private static readonly XNamespace X = "http://schemas.microsoft.com/winfx/2006/xaml";

    [Fact]
    public void StateFilter_ExposesAllStatesAndRefreshesTheInventory()
    {
        var filter = NamedElement("InventoryStateFilter", "ComboBox");

        Assert.Equal("OnInventoryStateFilterChanged", (string?)filter.Attribute("SelectionChanged"));
        var states = filter.Elements(Xaml + "ComboBoxItem")
            .Select(item => (string?)item.Attribute("Tag"))
            .ToList();
        Assert.Equal(new[] { "All", "Problems", "MissingDriver", "Unsigned", "Phantoms" }, states);
    }

    [Theory]
    [InlineData("ExportInventoryButton", "Button", "Click", "OnExportInventoryCsvClick")]
    [InlineData("OpenDeviceManagerButton", "Button", "Click", "OnOpenDeviceManagerClick")]
    public void InventoryCommands_AreConnectedToTheirHandlers(
        string name,
        string elementName,
        string eventName,
        string expectedHandler)
    {
        var element = NamedElement(name, elementName);

        Assert.Equal(expectedHandler, (string?)element.Attribute(eventName));
    }

    [Fact]
    public void EveryInventoryRow_HasAButtonBoundToItsOwnDevice()
    {
        var list = NamedElement("DriversList", "ListView");
        var detailButton = list.Descendants(Xaml + "Button")
            .SingleOrDefault(button => (string?)button.Attribute("Click") == "OnDriverDetailsClick");

        Assert.NotNull(detailButton);
        Assert.Equal("{Binding}", (string?)detailButton!.Attribute("Tag"));
    }

    private static XElement NamedElement(string name, string elementName)
    {
        var element = Document().Descendants(Xaml + elementName)
            .SingleOrDefault(candidate => (string?)candidate.Attribute(X + "Name") == name);
        Assert.NotNull(element);
        return element!;
    }

    private static XDocument Document() =>
        XDocument.Load(Path.Combine(UiDir(), "DriversPage.xaml"));

    private static string UiDir()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "CA-O.sln")))
            dir = dir.Parent;
        Assert.True(dir is not null, "No se encontró CA-O.sln.");
        return Path.Combine(dir!.FullName, "src", "CA-O.UI");
    }
}
