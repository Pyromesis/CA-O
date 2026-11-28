using CAO.Core.Abstractions;
using CAO.Core.Optimizations;
using CAO.Core.Optimizations.Gaming;
using CAO.Core.Optimizations.Network;
using CAO.Core.Optimizations.Performance;
using CAO.Core.Optimizations.Power;
using CAO.Core.Optimizations.PrivacySecurity;
using CAO.Core.Optimizations.Startup;
using CAO.Core.Optimizations.Storage;
using CAO.Core.Optimizations.System;
using CAO.Core.Optimizations.Troubleshoot;
using CAO.Shared;

namespace CAO.Core.Catalog;

/// <summary>The single source of truth of every toggle CA-O 2.0 offers.</summary>
public static class OptimizationCatalog
{
    public static readonly IReadOnlySet<string> LegacyIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        // Duplicados exactos retirados: mismo efecto que otra entrada.
        // optimize-hdd-media-aware == optimize-system-drive (defrag C: /O).
        // set-best-performance-ac == maximum-power-plan (plan Alto rendimiento).
        "optimize-hdd-media-aware",
        "set-best-performance-ac",
        // cleanup-windows-update-cache == disk-cleanup-system-files (SoftwareDistribution\Download).
        "disk-cleanup-system-files",
        // restore-balanced-power-dc == restore-power-plan-after-gaming (powercfg /setactive SCHEME_BALANCED).
        "restore-power-plan-after-gaming",
        // Auditoría 2026-09-29, eliminadas sin equivalente vivo (sin efecto
        // real o funcionalidad retirada de Windows): sin alias canónico.
        "disable-dynamic-tick",
        "disable-cortana",
        "gaming-display-refresh-rate-audit",
        // Auditoría 2026-09-29, fusionadas (alias en RetiredAliases).
        "configure-gaming-power-mode-ac",
        "stale-crash-dump-cleanup",
        "enable-storage-sense",
        "storage-sense-temp-cleanup",
        "storage-sense-recycle-bin-policy",
        // 2.2.20: NetworkThrottlingIndex solo frena por encima de ~10 000
        // paquetes/s con audio sonando; un juego usa del orden de 100. Es el
        // "network-throttling-index-hack" vetado (spec 75/100) con otro nombre:
        // retirado sin alias. Sigue en AllLegacy para poder revertirlo.
        "disable-network-throttling",
    };

    public static bool IsProductionId(string id) => !LegacyIds.Contains(id);

    /// <summary>IDs retirados que siguen resolviendo a su canónica (historial y llamadas viejas).
    /// Solo duplicados/fusiones exactas tienen alias: las eliminadas sin
    /// equivalente vivo (dynamic-tick, cortana, refresh-rate-audit) quedan
    /// solo en LegacyIds y resuelven a sí mismas (fallo honesto, nunca se
    /// aplica por error una optimización distinta no elegida).</summary>
    public static readonly IReadOnlyDictionary<string, string> RetiredAliases =
        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["disk-cleanup-system-files"] = "cleanup-windows-update-cache",
            ["restore-power-plan-after-gaming"] = "restore-balanced-power-dc",
            // M7: los 4 LegacyIds resuelven; antes 2 quedaban huérfanos.
            ["optimize-hdd-media-aware"] = "optimize-system-drive",
            ["set-best-performance-ac"] = "maximum-power-plan",
            // Auditoría 2026-09-29: fusiones.
            ["configure-gaming-power-mode-ac"] = "maximum-power-plan",
            ["stale-crash-dump-cleanup"] = "cleanup-crash-dumps-extended",
            ["enable-storage-sense"] = "configure-storage-sense",
            ["storage-sense-temp-cleanup"] = "configure-storage-sense",
            ["storage-sense-recycle-bin-policy"] = "configure-storage-sense",
        };

    public static string CanonicalIdFor(string id) =>
        RetiredAliases.TryGetValue(id, out var canonical) ? canonical : id;

    // Performance (existing)
    public static readonly DisableVbs DisableVbs = new();
    public static readonly MaximumPowerPlan MaximumPowerPlan = new();
    public static readonly DisableVisualEffects DisableVisualEffects = new();
    public static readonly DisableSearchIndexing DisableSearchIndexing = new();
    public static readonly DisableBackgroundApps DisableBackgroundApps = new();
    public static readonly ZeroMenuDelay ZeroMenuDelay = new();
    public static readonly DisableTransparency DisableTransparency = new();
    public static readonly DisableDynamicTick DisableDynamicTick = new();
    public static readonly DisableEdgePrelaunch DisableEdgePrelaunch = new();
    public static readonly SetBootTimeout SetBootTimeout = new();

    // Privacy & security (existing)
    public static readonly DisableTelemetry DisableTelemetry = new();
    public static readonly DisableCortana DisableCortana = new();
    public static readonly DisableWidgets DisableWidgets = new();
    public static readonly DisableCopilot DisableCopilot = new();
    public static readonly DisableSuggestions DisableSuggestions = new();
    public static readonly DisableOneDriveAutostart DisableOneDriveAutostart = new();

    // Gaming (verified production only)
    public static readonly DisableGameBarDvr DisableGameBarDvr = new();
    public static readonly EnableGpuScheduling EnableGpuScheduling = new();
    public static readonly EnableGameMode EnableGameMode = new();
    public static readonly DisablePointerPrecision DisablePointerPrecision = new();
    public static readonly MouseDriverQueueTrim MouseDriverQueueTrim = new();
    public static readonly MmcssSystemResponsiveness MmcssSystemResponsiveness = new();

    // Input lag (2.2.19)
    public static readonly EnableGlobalTimerResolution EnableGlobalTimerResolution = new();
    public static readonly MmcssGamesTaskPriority MmcssGamesTaskPriority = new();
    public static readonly DisableAccessibilityHotkeys DisableAccessibilityHotkeys = new();
    public static readonly KeyboardFastRepeat KeyboardFastRepeat = new();

    // Historical entries retained only for traceability (AllLegacy + LegacyIds);
    // optimize-hdd-media-aware, set-best-performance-ac y disk-cleanup-system-files
    // están retirados de All (duplicados exactos). Auditoría 2026-09-29:
    // disable-dynamic-tick, disable-cortana y gaming-display-refresh-rate-audit
    // están retirados de All (eliminadas sin equivalente);
    // configure-gaming-power-mode-ac, stale-crash-dump-cleanup y las 3 de
    // Storage Sense están retirados de All (fusionados en su canónica).
    // El resto sigue en All.
    public static readonly EnableWindowedGameOptimizations EnableWindowedGameOptimizations = new();
    public static readonly EnableVrr EnableVrr = new();
    public static readonly SetGamesHighPerformanceGpu SetGamesHighPerformanceGpu = new();
    public static readonly DisableBackgroundGameCaptures DisableBackgroundGameCaptures = new();
    public static readonly DisableGameBarAutoLaunch DisableGameBarAutoLaunch = new();
    public static readonly ConfigureGamingPowerModeAc ConfigureGamingPowerModeAc = new();
    public static readonly RestoreDefaultGpuPreference RestoreDefaultGpuPreference = new();
    public static readonly EnableAutoHdr EnableAutoHdr = new();
    public static readonly GamingDisplayRefreshRateAudit GamingDisplayRefreshRateAudit = new();

    // Power (new)
    public static readonly SetBestPerformanceAc SetBestPerformanceAc = new();
    public static readonly RestoreBalancedPowerDc RestoreBalancedPowerDc = new();
    public static readonly DisableUsbSelectiveSuspendAc DisableUsbSelectiveSuspendAc = new();
    public static readonly DisablePcieLinkStatePowerSavingAc DisablePcieLinkStatePowerSavingAc = new();
    public static readonly SetWirelessAdapterMaxPerformanceAc SetWirelessAdapterMaxPerformanceAc = new();
    public static readonly RestorePowerPlanAfterGaming RestorePowerPlanAfterGaming = new();
    public static readonly RemoveUnusedCustomPowerPlans RemoveUnusedCustomPowerPlans = new();

    // Storage (existing + new)
    public static readonly DisableHibernate DisableHibernate = new();
    public static readonly OptimizeSystemDrive OptimizeSystemDrive = new();
    public static readonly EnsureTrimEnabled EnsureTrimEnabled = new();
    public static readonly RetrimSystemSsd RetrimSystemSsd = new();
    public static readonly OptimizeHddMediaAware OptimizeHddMediaAware = new();
    public static readonly EnableStorageSense EnableStorageSense = new();
    public static readonly StorageSenseTempCleanup StorageSenseTempCleanup = new();
    public static readonly StorageSenseRecycleBinPolicy StorageSenseRecycleBinPolicy = new();
    public static readonly CleanupWindowsTemp CleanupWindowsTemp = new();
    public static readonly CleanupDeliveryOptimizationCache CleanupDeliveryOptimizationCache = new();
    public static readonly WindowsComponentStoreCleanup WindowsComponentStoreCleanup = new();
    public static readonly WindowsComponentStoreResetBase WindowsComponentStoreResetBase = new();
    public static readonly DiskCleanupSystemFiles DiskCleanupSystemFiles = new();
    public static readonly FreeLowStorageSpace FreeLowStorageSpace = new();
    public static readonly RestoreSystemManagedPagefile RestoreSystemManagedPagefile = new();
    public static readonly DefragmentHddOnly DefragmentHddOnly = new();
    public static readonly CleanupWindowsUpdateCache CleanupWindowsUpdateCache = new();
    public static readonly CleanupAppCaches CleanupAppCaches = new();
    public static readonly CleanupPrefetchStale CleanupPrefetchStale = new();
    public static readonly CleanupCbsLogs CleanupCbsLogs = new();
    public static readonly CleanupCrashDumpsExtended CleanupCrashDumpsExtended = new();
    public static readonly CleanupOutlookCache CleanupOutlookCache = new();
    public static readonly CleanupBrowserCodeCache CleanupBrowserCodeCache = new();
    public static readonly CleanupMemoryRam CleanupMemoryRam = new();
    public static readonly ConfigureStorageSense ConfigureStorageSense = new();
    public static readonly NtfsDisableLastAccess NtfsDisableLastAccess = new();
    public static readonly DisableFastStartup DisableFastStartup = new();
    public static readonly CleanupGpuShaderCache CleanupGpuShaderCache = new();
    public static readonly CleanupNvidiaDownloaderCache CleanupNvidiaDownloaderCache = new();
    public static readonly AnalyzeComponentStore AnalyzeComponentStore = new();

    // Network (existing + new)
    public static readonly NormalizeTcpAutoTuning NormalizeTcpAutoTuning = new();
    public static readonly EnableRss EnableRss = new();
    public static readonly RestoreTcpChecksumOffload RestoreTcpChecksumOffload = new();
    public static readonly RestoreUdpChecksumOffload RestoreUdpChecksumOffload = new();
    public static readonly RestoreLargeSendOffload RestoreLargeSendOffload = new();
    public static readonly ConfigureInterruptModerationForLowLatency ConfigureInterruptModerationForLowLatency = new();
    public static readonly DisableNicPowerSavingAc DisableNicPowerSavingAc = new();
    public static readonly RestoreWindowsTcpCongestionDefault RestoreWindowsTcpCongestionDefault = new();
    public static readonly FlushDnsCache FlushDnsCache = new();
    public static readonly ResetNetworkStackRepair ResetNetworkStackRepair = new();
    public static readonly DeliveryOptimizationBandwidthProfile DeliveryOptimizationBandwidthProfile = new();
    public static readonly DisableNagleTcpAcks DisableNagleTcpAcks = new();
    public static readonly DisableWifiBackgroundScan DisableWifiBackgroundScan = new();

    // Red para juegos (2.2.19)
    public static readonly PrioritizeGameTrafficQos PrioritizeGameTrafficQos = new();
    public static readonly DisableNetworkThrottling DisableNetworkThrottling = new();
    public static readonly DisableEnergyEfficientEthernet DisableEnergyEfficientEthernet = new();

    // 2.2.20: input lag + red
    public static readonly ReduceWifiRoamingAggressiveness ReduceWifiRoamingAggressiveness = new();
    public static readonly EnsureForegroundPrioritySeparation EnsureForegroundPrioritySeparation = new();
    public static readonly DisableReceiveSegmentCoalescing DisableReceiveSegmentCoalescing = new();
    public static readonly PrioritizeVoiceChatQos PrioritizeVoiceChatQos = new();
    public static readonly LimitUpdateBackgroundBandwidth LimitUpdateBackgroundBandwidth = new();

    // 2.2.20: limpieza
    public static readonly CleanupObsLogs CleanupObsLogs = new();
    public static readonly CleanupSteamWebCache CleanupSteamWebCache = new();
    public static readonly CleanupEpicLauncherCache CleanupEpicLauncherCache = new();
    public static readonly CleanupBattleNetCache CleanupBattleNetCache = new();
    public static readonly CleanupGameLauncherLogs CleanupGameLauncherLogs = new();
    public static readonly CleanupGpuDriverInstallerLeftovers CleanupGpuDriverInstallerLeftovers = new();
    public static readonly CleanupWindowsErrorReports CleanupWindowsErrorReports = new();
    public static readonly CleanupOldSystemLogs CleanupOldSystemLogs = new();
    public static readonly CleanupVsCodeCache CleanupVsCodeCache = new();
    public static readonly CleanupDeveloperCaches CleanupDeveloperCaches = new();

    // Ampliación segura: solo cachés acotadas, nunca perfiles ni proyectos
    public static readonly CleanupBrowserCrashReports CleanupBrowserCrashReports = new();
    public static readonly CleanupNugetHttpCache CleanupNugetHttpCache = new();
    public static readonly CleanupGradleDownloadCache CleanupGradleDownloadCache = new();

    // 2.2.20: solucionar
    public static readonly RenewIpAddress RenewIpAddress = new();
    public static readonly ClearArpCache ClearArpCache = new();
    public static readonly RestartWlanService RestartWlanService = new();
    public static readonly RestartXboxServices RestartXboxServices = new();
    public static readonly RestartTextInputService RestartTextInputService = new();
    public static readonly RebuildFontCache RebuildFontCache = new();
    public static readonly RunSystemFileChecker RunSystemFileChecker = new();
    public static readonly RepairWindowsImage RepairWindowsImage = new();
    public static readonly RestartUpdateTransferServices RestartUpdateTransferServices = new();
    public static readonly RestartStoreAppServices RestartStoreAppServices = new();
    public static readonly RestartWindowsBiometricService RestartWindowsBiometricService = new();
    public static readonly RestartCameraFrameServer RestartCameraFrameServer = new();

    // Startup (new)
    public static readonly DisableUnnecessaryStartupApps DisableUnnecessaryStartupApps = new();
    public static readonly DisableHeavyStartupApps DisableHeavyStartupApps = new();
    public static readonly DelaySafeThirdPartyServiceStart DelaySafeThirdPartyServiceStart = new();
    public static readonly DisableSelectedThirdPartyBackgroundTask DisableSelectedThirdPartyBackgroundTask = new();
    public static readonly RestoreSysmainDefault RestoreSysmainDefault = new();
    public static readonly RestoreWindowsSearchDefault RestoreWindowsSearchDefault = new();

    // System/Maintenance (new)
    public static readonly CreateRestorePointBeforeOptimizationBatch CreateRestorePointBeforeOptimizationBatch = new();
    public static readonly PendingRebootMaintenance PendingRebootMaintenance = new();
    public static readonly StaleCrashDumpCleanup StaleCrashDumpCleanup = new();
    public static readonly OptimizeStartupRecoveryState OptimizeStartupRecoveryState = new();

    // Troubleshoot (solucionadores con efecto real)
    public static readonly RestartWindowsAudioServices RestartWindowsAudioServices = new();
    public static readonly DisableBluetoothAbsoluteVolume DisableBluetoothAbsoluteVolume = new();
    public static readonly FixMicrophoneAccess FixMicrophoneAccess = new();
    public static readonly RestartDesktopCompositor RestartDesktopCompositor = new();
    public static readonly ClearIconThumbnailCache ClearIconThumbnailCache = new();
    public static readonly RepairWindowsUpdate RepairWindowsUpdate = new();
    public static readonly ResyncSystemClock ResyncSystemClock = new();
    public static readonly RestartPrintSpooler RestartPrintSpooler = new();
    public static readonly CleanupPrintSpoolerJobs CleanupPrintSpoolerJobs = new();
    public static readonly RestartBluetoothService RestartBluetoothService = new();
    public static readonly RestartDnsClient RestartDnsClient = new();
    public static readonly RestartWindowsSearch RestartWindowsSearch = new();
    public static readonly RestartWindowsExplorer RestartWindowsExplorer = new();
    public static readonly RecoverWindowsExplorer RecoverWindowsExplorer = new();

    /// <summary>Production catalog: 129 verified optimizations. All optimizations are now in production.</summary>
    public static IReadOnlyList<IOptimization> All { get; } = new IOptimization[]
    {
        DisableBackgroundApps,
        DisableCopilot,
        DisableGameBarDvr,
        DisableSuggestions,
        DisableTelemetry,
        DisableTransparency,
        DisableVisualEffects,
        DisableWidgets,
        EnableGameMode,
        EnableGpuScheduling,
        DisablePointerPrecision,
        MouseDriverQueueTrim,
        MmcssSystemResponsiveness,
        EnableWindowedGameOptimizations,
        EnableVrr,
        ZeroMenuDelay,
        DisableOneDriveAutostart,
        DisableSearchIndexing,
        MaximumPowerPlan,
        DisableHibernate,
        DisableFastStartup,
        DisableEdgePrelaunch,
        SetBootTimeout,
        DisableVbs,
        NormalizeTcpAutoTuning,
        OptimizeSystemDrive,
        NtfsDisableLastAccess,
        // Gaming Phase 1: promoted from legacy
        SetGamesHighPerformanceGpu,
        DisableBackgroundGameCaptures,
        DisableGameBarAutoLaunch,
        RestoreDefaultGpuPreference,
        EnableAutoHdr,
        // Power Phase 2: promoted from legacy
        RestoreBalancedPowerDc,
        DisableUsbSelectiveSuspendAc,
        DisablePcieLinkStatePowerSavingAc,
        SetWirelessAdapterMaxPerformanceAc,
        RemoveUnusedCustomPowerPlans,
        // Storage Phase 3: promoted from legacy
        EnsureTrimEnabled,
        RetrimSystemSsd,
        ConfigureStorageSense,
        CleanupWindowsTemp,
        CleanupDeliveryOptimizationCache,
        WindowsComponentStoreCleanup,
        WindowsComponentStoreResetBase,
        AnalyzeComponentStore,
        FreeLowStorageSpace,
        RestoreSystemManagedPagefile,
        DefragmentHddOnly,
        CleanupWindowsUpdateCache,
        CleanupAppCaches,
        CleanupPrefetchStale,
        CleanupCbsLogs,
        CleanupCrashDumpsExtended,
        CleanupOutlookCache,
        CleanupBrowserCodeCache,
        CleanupGpuShaderCache,
        CleanupNvidiaDownloaderCache,
        CleanupMemoryRam,
        // Network Phase 4: promoted from legacy
        EnableRss,
        RestoreTcpChecksumOffload,
        RestoreUdpChecksumOffload,
        RestoreLargeSendOffload,
        ConfigureInterruptModerationForLowLatency,
        DisableNicPowerSavingAc,
        RestoreWindowsTcpCongestionDefault,
        FlushDnsCache,
        ResetNetworkStackRepair,
        DeliveryOptimizationBandwidthProfile,
        DisableNagleTcpAcks,
        DisableWifiBackgroundScan,
        // Input lag + red para juegos (2.2.19)
        EnableGlobalTimerResolution,
        MmcssGamesTaskPriority,
        DisableAccessibilityHotkeys,
        KeyboardFastRepeat,
        PrioritizeGameTrafficQos,
        DisableEnergyEfficientEthernet,
        // 2.2.20: input lag + red, limpieza
        ReduceWifiRoamingAggressiveness,
        EnsureForegroundPrioritySeparation,
        DisableReceiveSegmentCoalescing,
        PrioritizeVoiceChatQos,
        LimitUpdateBackgroundBandwidth,
        CleanupObsLogs,
        CleanupSteamWebCache,
        CleanupEpicLauncherCache,
        CleanupBattleNetCache,
        CleanupGameLauncherLogs,
        CleanupGpuDriverInstallerLeftovers,
        CleanupWindowsErrorReports,
        CleanupOldSystemLogs,
        CleanupVsCodeCache,
        CleanupDeveloperCaches,
        CleanupBrowserCrashReports,
        CleanupNugetHttpCache,
        CleanupGradleDownloadCache,
        // Startup Phase 5: promoted from legacy
        DisableUnnecessaryStartupApps,
        DisableHeavyStartupApps,
        DelaySafeThirdPartyServiceStart,
        DisableSelectedThirdPartyBackgroundTask,
        RestoreSysmainDefault,
        RestoreWindowsSearchDefault,
        // System Phase 6: promoted from legacy
        CreateRestorePointBeforeOptimizationBatch,
        PendingRebootMaintenance,
        OptimizeStartupRecoveryState,
        // Troubleshoot
        RestartWindowsAudioServices,
        DisableBluetoothAbsoluteVolume,
        FixMicrophoneAccess,
        RestartDesktopCompositor,
        ClearIconThumbnailCache,
        RepairWindowsUpdate,
        ResyncSystemClock,
        RestartPrintSpooler,
        CleanupPrintSpoolerJobs,
        RestartBluetoothService,
        RestartDnsClient,
        RestartWindowsSearch,
        RestartWindowsExplorer,
        RecoverWindowsExplorer,
        // 2.2.20: solucionar
        RenewIpAddress,
        ClearArpCache,
        RestartWlanService,
        RestartXboxServices,
        RestartTextInputService,
        RebuildFontCache,
        RunSystemFileChecker,
        RepairWindowsImage,
        RestartUpdateTransferServices,
        RestartStoreAppServices,
        RestartWindowsBiometricService,
        RestartCameraFrameServer,
    };

    /// <summary>Catálogo completo histórico (67) - solo para tests de trazabilidad docs ↔ código. No usar en producción.</summary>
    public static IReadOnlyList<IOptimization> AllLegacy { get; } = new IOptimization[]
    {
        DisableVbs, MaximumPowerPlan, DisableVisualEffects, DisableSearchIndexing,
        DisableBackgroundApps, ZeroMenuDelay, DisableTransparency, DisableDynamicTick,
        DisableTelemetry, DisableCortana, DisableWidgets, DisableCopilot,
        DisableSuggestions, DisableOneDriveAutostart,
        DisableGameBarDvr, EnableGpuScheduling,
        EnableGameMode,
        SetGamesHighPerformanceGpu, DisableBackgroundGameCaptures,
        DisableGameBarAutoLaunch, ConfigureGamingPowerModeAc,
        RestoreDefaultGpuPreference, EnableAutoHdr,
        GamingDisplayRefreshRateAudit,
        SetBestPerformanceAc, RestoreBalancedPowerDc,
        DisableUsbSelectiveSuspendAc, DisablePcieLinkStatePowerSavingAc,
        SetWirelessAdapterMaxPerformanceAc, RestorePowerPlanAfterGaming,
        RemoveUnusedCustomPowerPlans,
        DisableHibernate, OptimizeSystemDrive,
        EnsureTrimEnabled, RetrimSystemSsd, OptimizeHddMediaAware,
        EnableStorageSense, StorageSenseTempCleanup,
        StorageSenseRecycleBinPolicy, CleanupWindowsTemp,
        CleanupDeliveryOptimizationCache, WindowsComponentStoreCleanup,
        WindowsComponentStoreResetBase, DiskCleanupSystemFiles,
        FreeLowStorageSpace, RestoreSystemManagedPagefile,
        NormalizeTcpAutoTuning,
        EnableRss, RestoreTcpChecksumOffload, RestoreUdpChecksumOffload,
        RestoreLargeSendOffload, ConfigureInterruptModerationForLowLatency,
        DisableNicPowerSavingAc, RestoreWindowsTcpCongestionDefault,
        FlushDnsCache, ResetNetworkStackRepair,
        DeliveryOptimizationBandwidthProfile,
        DisableUnnecessaryStartupApps, DisableHeavyStartupApps,
        DelaySafeThirdPartyServiceStart, DisableSelectedThirdPartyBackgroundTask,
        RestoreSysmainDefault, RestoreWindowsSearchDefault,
        CreateRestorePointBeforeOptimizationBatch, PendingRebootMaintenance,
        StaleCrashDumpCleanup, OptimizeStartupRecoveryState,
        DisableNetworkThrottling,
    };
}