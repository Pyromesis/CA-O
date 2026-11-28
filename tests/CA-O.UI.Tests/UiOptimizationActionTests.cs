using CAO.Core.Catalog;
using System.Xml.Linq;
using Xunit;

namespace CAO.UI.Tests;

/// <summary>
/// Contrato entre los botones de acción y el catálogo que ejecutará el servicio.
/// Un ID escrito mal en XAML compila, pero el botón siempre sería rechazado.
/// </summary>
public sealed class UiOptimizationActionTests
{
    [Theory]
    [InlineData("LimpiezaPage.xaml", "OnCleanClick")]
    [InlineData("SolucionarPage.xaml", "OnFixClick")]
    [InlineData("SolucionarPage.xaml", "OnFixConfirmClick")]
    public void ActionButtons_ReferenceOnlyProductionOptimizations(string xamlFile, string handler)
    {
        var ids = ActionIds(xamlFile)
            .Where(element => element.Name.LocalName == "Button")
            .Where(element => (string?)element.Attribute("Click") == handler)
            .Select(element => (string?)element.Attribute("Tag"))
            .Where(id => !string.IsNullOrWhiteSpace(id))
            .Select(id => id!)
            .ToList();

        Assert.NotEmpty(ids);
        Assert.All(ids, id => Assert.Contains(
            OptimizationCatalog.All,
            optimization => optimization.Definition.Id.Equals(id, StringComparison.Ordinal)));
    }

    [Fact]
    public void NetworkBoostOptions_ReferenceOnlyProductionOptimizations()
    {
        var ids = ActionIds("NetworkPage.xaml")
            .Where(element => element.Name.LocalName == "CheckBox")
            .Select(element => (string?)element.Attribute("Tag"))
            .Where(id => !string.IsNullOrWhiteSpace(id))
            .Select(id => id!)
            .ToList();

        Assert.NotEmpty(ids);
        Assert.All(ids, id => Assert.Contains(
            OptimizationCatalog.All,
            optimization => optimization.Definition.Id.Equals(id, StringComparison.Ordinal)));
    }

    private static IEnumerable<XElement> ActionIds(string xamlFile) =>
        XDocument.Load(Path.Combine(UiDir(), xamlFile)).Descendants();

    private static string UiDir()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "CA-O.sln")))
            dir = dir.Parent;
        Assert.True(dir is not null, "No se encontró CA-O.sln.");
        return Path.Combine(dir!.FullName, "src", "CA-O.UI");
    }
}
