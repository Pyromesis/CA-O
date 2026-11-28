using CAO.Shared;

namespace CAO.Core.Optimizations.Storage;

/// <summary>Borra solo informes de crash de Chrome/Edge de más de 30 días.</summary>
public sealed class CleanupBrowserCrashReports : TempFileCleanupOptimization
{
    protected override IReadOnlyList<(string Directory, string Pattern, int OlderThanMinutes)> Targets => BuildTargets();

    internal static IReadOnlyList<(string Directory, string Pattern, int OlderThanMinutes)> CrashTargetsUnder(string userDataDirectory)
    {
        var reports = Path.Combine(userDataDirectory, "Crashpad", "reports");
        return Directory.Exists(reports)
            ? [(reports, "*.dmp", 30 * MinutesPerDay)]
            : [];
    }

    private static IReadOnlyList<(string Directory, string Pattern, int OlderThanMinutes)> BuildTargets()
    {
        List<(string Directory, string Pattern, int OlderThanMinutes)> list = [];
        foreach (var userData in ProfileSubDirs("AppData", "Local", "Google", "Chrome", "User Data"))
            list.AddRange(CrashTargetsUnder(userData));
        foreach (var userData in ProfileSubDirs("AppData", "Local", "Microsoft", "Edge", "User Data"))
            list.AddRange(CrashTargetsUnder(userData));
        return list;
    }

    protected override string FormatSize(long bytes) => bytes >= 1024 * 1024 ? $"{bytes / 1024 / 1024} MB" : $"{bytes / 1024} KB";

    public override OptimizationDefinition Definition => new()
    {
        Id = "cleanup-browser-crash-reports",
        NameEs = "Limpiar informes de crash de navegadores",
        NameEn = "Clean browser crash reports",
        DescriptionEs = "Borra informes Crashpad de Chrome y Edge de más de 30 días. No toca perfiles, sesiones ni historial.",
        DescriptionEn = "Deletes Chrome and Edge Crashpad reports older than 30 days. Never touches profiles, sessions or history.",
        TooltipEs = "Solo User Data\\Crashpad\\reports\\*.dmp de cada usuario. Nunca Cache, Login Data, Local Storage ni extensiones. Mantenimiento no reversible.",
        Category = OptimizationCategory.Storage,
        ExpectedImpact = PerformanceImpact.Small,
        Evidence = EvidenceLevel.Vendor,
        Confidence = Confidence.High,
        AntiCheatImpact = AntiCheatImpact.None,
        Risk = RiskLevel.Low,
        Compatibility = CompatibilityStatus.Compatible,
        SecurityImpact = SecurityImpact.None,
        Impact = ImpactLevel.Low,
        Flags = OptimizationFlags.NotReversible,
    };
}

/// <summary>Vacía la caché HTTP y el scratch de NuGet, nunca los paquetes instalados.</summary>
public sealed class CleanupNugetHttpCache : TempFileCleanupOptimization
{
    protected override IReadOnlyList<(string Directory, string Pattern, int OlderThanMinutes)> Targets => BuildTargets();

    private static IReadOnlyList<(string Directory, string Pattern, int OlderThanMinutes)> BuildTargets()
    {
        List<(string Directory, string Pattern, int OlderThanMinutes)> list = [];
        foreach (var parts in new[]
        {
            new[] { "AppData", "Local", "NuGet", "v3-cache" },
            new[] { "AppData", "Local", "NuGet", "Scratch" },
        })
        {
            foreach (var dir in ProfileSubDirs(parts))
                list.Add((dir, "*.*", MinutesPerDay));
        }
        return list;
    }

    protected override string FormatSize(long bytes) => bytes >= 1024 * 1024 ? $"{bytes / 1024 / 1024} MB" : $"{bytes / 1024} KB";

    public override OptimizationDefinition Definition => new()
    {
        Id = "cleanup-nuget-http-cache",
        NameEs = "Limpiar caché HTTP de NuGet",
        NameEn = "Clean NuGet HTTP cache",
        DescriptionEs = "Vacía v3-cache y Scratch de NuGet de más de un día. Los paquetes globales y los proyectos no se tocan.",
        DescriptionEn = "Empties NuGet v3-cache and Scratch older than one day. Global packages and projects are left untouched.",
        TooltipEs = "Solo AppData\\Local\\NuGet\\v3-cache y NuGet\\Scratch. Nunca .nuget\\packages, proyectos ni soluciones. Se vuelve a descargar si hace falta. Mantenimiento no reversible.",
        Category = OptimizationCategory.Storage,
        ExpectedImpact = PerformanceImpact.Small,
        Evidence = EvidenceLevel.Vendor,
        Confidence = Confidence.High,
        AntiCheatImpact = AntiCheatImpact.None,
        Risk = RiskLevel.Low,
        Compatibility = CompatibilityStatus.Compatible,
        SecurityImpact = SecurityImpact.None,
        Impact = ImpactLevel.Low,
        Flags = OptimizationFlags.NotReversible,
    };
}

/// <summary>Vacía únicamente los artefactos descargados por Gradle, nunca proyectos.</summary>
public sealed class CleanupGradleDownloadCache : TempFileCleanupOptimization
{
    protected override IReadOnlyList<(string Directory, string Pattern, int OlderThanMinutes)> Targets => BuildTargets();

    private static IReadOnlyList<(string Directory, string Pattern, int OlderThanMinutes)> BuildTargets()
    {
        List<(string Directory, string Pattern, int OlderThanMinutes)> list = [];
        foreach (var dir in ProfileSubDirs(".gradle", "caches", "modules-2", "files-2.1"))
            list.Add((dir, "*.*", MinutesPerDay));
        return list;
    }

    protected override string FormatSize(long bytes) => bytes >= 1024 * 1024 ? $"{bytes / 1024 / 1024} MB" : $"{bytes / 1024} KB";

    public override OptimizationDefinition Definition => new()
    {
        Id = "cleanup-gradle-download-cache",
        NameEs = "Limpiar descargas de Gradle",
        NameEn = "Clean Gradle download cache",
        DescriptionEs = "Borra artefactos de dependencias descargadas por Gradle de más de un día. Se vuelven a descargar al compilar.",
        DescriptionEn = "Deletes Gradle dependency artifacts older than one day. They are downloaded again on build.",
        TooltipEs = "Solo .gradle\\caches\\modules-2\\files-2.1. Nunca proyectos, código, wrapper ni configuración. Mantenimiento no reversible.",
        Category = OptimizationCategory.Storage,
        ExpectedImpact = PerformanceImpact.Small,
        Evidence = EvidenceLevel.Vendor,
        Confidence = Confidence.High,
        AntiCheatImpact = AntiCheatImpact.None,
        Risk = RiskLevel.Low,
        Compatibility = CompatibilityStatus.Compatible,
        SecurityImpact = SecurityImpact.None,
        Impact = ImpactLevel.Low,
        Flags = OptimizationFlags.NotReversible,
    };
}
