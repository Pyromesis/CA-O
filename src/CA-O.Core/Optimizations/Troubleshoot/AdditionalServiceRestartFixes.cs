using CAO.Shared;

namespace CAO.Core.Optimizations.Troubleshoot;

/// <summary>Descargas de Windows Update lentas o detenidas: reinicia solo sus servicios.</summary>
public sealed class RestartUpdateTransferServices : RestartWindowsServiceOptimization
{
    protected override string ServiceName => "wuauserv";
    protected override string ServiceLabel => "Windows Update y transferencias";
    protected override IReadOnlyList<string> ServiceNames { get; } = ["wuauserv", "bits", "DoSvc"];

    public override OptimizationDefinition Definition => new()
    {
        Id = "restart-update-transfer-services",
        NameEs = "Reiniciar servicios de descarga de Windows Update",
        NameEn = "Restart Windows Update download services",
        DescriptionEs = "Reinicia Windows Update, BITS y Delivery Optimization cuando las descargas quedan detenidas, sin borrar cachés ni historial.",
        DescriptionEn = "Restarts Windows Update, BITS and Delivery Optimization when downloads stall, without deleting caches or history.",
        TooltipEs = "Reinicia wuauserv, bits y DoSvc. No renueva SoftwareDistribution ni catroot2 y no toca juegos ni anti-cheats.",
        Category = OptimizationCategory.Performance,
        ExpectedImpact = PerformanceImpact.Small,
        Evidence = EvidenceLevel.Official,
        Confidence = Confidence.High,
        AntiCheatImpact = AntiCheatImpact.None,
        Risk = RiskLevel.Low,
        Compatibility = CompatibilityStatus.Compatible,
        SecurityImpact = SecurityImpact.None,
        Impact = ImpactLevel.Low,
        Reversible = false,
        Flags = OptimizationFlags.NotReversible,
    };
}

/// <summary>Microsoft Store no instala o actualiza apps: reinicia sus dos servicios.</summary>
public sealed class RestartStoreAppServices : RestartWindowsServiceOptimization
{
    protected override string ServiceName => "InstallService";
    protected override string ServiceLabel => "Microsoft Store e instalación de apps";
    protected override IReadOnlyList<string> ServiceNames { get; } = ["InstallService", "AppReadiness"];

    public override OptimizationDefinition Definition => new()
    {
        Id = "restart-store-app-services",
        NameEs = "Reiniciar servicios de Microsoft Store",
        NameEn = "Restart Microsoft Store services",
        DescriptionEs = "Para apps de Microsoft Store que no descargan, instalan o actualizan. No cierra la tienda ni borra sus datos.",
        DescriptionEn = "For Microsoft Store apps that will not download, install or update. Does not close the Store or erase its data.",
        TooltipEs = "Reinicia InstallService y AppReadiness. Conserva cuentas, apps y configuración; no toca juegos ni anti-cheats.",
        Category = OptimizationCategory.Performance,
        ExpectedImpact = PerformanceImpact.Small,
        Evidence = EvidenceLevel.Official,
        Confidence = Confidence.High,
        AntiCheatImpact = AntiCheatImpact.None,
        Risk = RiskLevel.Low,
        Compatibility = CompatibilityStatus.Compatible,
        SecurityImpact = SecurityImpact.None,
        Impact = ImpactLevel.Low,
        Reversible = false,
        Flags = OptimizationFlags.NotReversible,
    };
}

/// <summary>Huella, PIN o Windows Hello que no responde: reinicia el servicio biométrico.</summary>
public sealed class RestartWindowsBiometricService : RestartWindowsServiceOptimization
{
    protected override string ServiceName => "WbioSrvc";
    protected override string ServiceLabel => "Windows Hello y biometría";

    public override OptimizationDefinition Definition => new()
    {
        Id = "restart-windows-biometric-service",
        NameEs = "Reiniciar Windows Hello y biometría",
        NameEn = "Restart Windows Hello and biometrics",
        DescriptionEs = "Para huella, PIN o reconocimiento facial que deja de responder. No elimina huellas, PIN ni datos biométricos.",
        DescriptionEn = "For fingerprint, PIN or face recognition that stops responding. Never removes fingerprints, PINs or biometric data.",
        TooltipEs = "Reinicia WbioSrvc. Conserva la configuración de Windows Hello y no toca juegos ni anti-cheats.",
        Category = OptimizationCategory.Performance,
        ExpectedImpact = PerformanceImpact.Small,
        Evidence = EvidenceLevel.Official,
        Confidence = Confidence.High,
        AntiCheatImpact = AntiCheatImpact.None,
        Risk = RiskLevel.Low,
        Compatibility = CompatibilityStatus.Compatible,
        SecurityImpact = SecurityImpact.None,
        Impact = ImpactLevel.Low,
        Reversible = false,
        Flags = OptimizationFlags.NotReversible,
    };
}

/// <summary>Cámara ocupada o sin imagen: reinicia Windows Camera Frame Server.</summary>
public sealed class RestartCameraFrameServer : RestartWindowsServiceOptimization
{
    protected override string ServiceName => "FrameServer";
    protected override string ServiceLabel => "Windows Camera Frame Server";

    public override OptimizationDefinition Definition => new()
    {
        Id = "restart-camera-frame-server",
        NameEs = "Reiniciar servicio de cámara",
        NameEn = "Restart camera frame service",
        DescriptionEs = "Para cámara sin imagen o aplicaciones que no logran abrirla. Cierra primero las apps que estén usándola.",
        DescriptionEn = "For a camera with no image or apps that cannot open it. Close camera apps first.",
        TooltipEs = "Reinicia FrameServer. No cambia permisos, controladores ni configuración y no toca juegos ni anti-cheats.",
        Category = OptimizationCategory.Performance,
        ExpectedImpact = PerformanceImpact.Small,
        Evidence = EvidenceLevel.Official,
        Confidence = Confidence.High,
        AntiCheatImpact = AntiCheatImpact.None,
        Risk = RiskLevel.Low,
        Compatibility = CompatibilityStatus.Compatible,
        SecurityImpact = SecurityImpact.None,
        Impact = ImpactLevel.Low,
        Reversible = false,
        Flags = OptimizationFlags.NotReversible,
    };
}
