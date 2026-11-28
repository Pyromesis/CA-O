using System.Text.Json.Serialization;

namespace CAO.Shared.IPC;

/// <summary>Wire protocol version (FASE 3). Bumped on any breaking change.</summary>
public static class IpcProtocol
{
    public const int Version = 2;

    /// <summary>Hard cap for a single request envelope (bytes).</summary>
    public const int MaxRequestBytes = 64 * 1024;

    /// <summary>Hard cap for a single response envelope (bytes).</summary>
    public const int MaxResponseBytes = 256 * 1024;

    /// <summary>Requests older than this are rejected as expired.</summary>
    public static readonly TimeSpan MaxAge = TimeSpan.FromSeconds(30);
}

/// <summary>The privileged operations (allowlist); each carries exactly one typed payload.</summary>
public enum PrivilegedOperationKind
{
    ApplyOptimization,
    RevertOptimization,
    VerifyOptimization,
    DetectOptimization,
    CaptureSnapshot,
    Ping,
    GetServiceStatus,
    SetDns,
    SetTimerResolution,
    FixDriver,
    InstallDriver,
    RemovePhantomDevices,
    SearchDriverUpdates,
    InstallDriverUpdates,
    ExportDriver,
    SearchCatalogDrivers,
    DownloadCatalogDriver,
    RecoverTransaction,
}

/// <summary>
/// Marker for operation-specific payloads (FASE 3). Each request type
/// carries only its own parameters — no grab-bag parameter bags.
/// </summary>
/// <summary>Payloads carrying a single optimization id.</summary>
public interface IOptimizationIdPayload : ITypedPayload
{
    string OptimizationId { get; }
}

[JsonPolymorphic(TypeDiscriminatorPropertyName = "$payload")]
[JsonDerivedType(typeof(ApplyOptimizationPayload), "apply")]
[JsonDerivedType(typeof(RevertOptimizationPayload), "revert")]
[JsonDerivedType(typeof(DetectOptimizationPayload), "detect")]
[JsonDerivedType(typeof(VerifyOptimizationPayload), "verify")]
[JsonDerivedType(typeof(CaptureSnapshotPayload), "snapshot")]
[JsonDerivedType(typeof(PingPayload), "ping")]
[JsonDerivedType(typeof(GetServiceStatusPayload), "status")]
[JsonDerivedType(typeof(SetDnsPayload), "setdns")]
[JsonDerivedType(typeof(SetTimerResolutionPayload), "settimer")]
[JsonDerivedType(typeof(DriverFixPayload), "driverfix")]
[JsonDerivedType(typeof(InstallDriverPayload), "installdriver")]
[JsonDerivedType(typeof(RemovePhantomDevicesPayload), "removephantoms")]
[JsonDerivedType(typeof(SearchDriverUpdatesPayload), "searchdrivers")]
[JsonDerivedType(typeof(InstallDriverUpdatesPayload), "installdrivers")]
[JsonDerivedType(typeof(ExportDriverPayload), "exportdriver")]
[JsonDerivedType(typeof(SearchCatalogDriversPayload), "searchcatalog")]
[JsonDerivedType(typeof(DownloadCatalogDriverPayload), "downloadcatalog")]
[JsonDerivedType(typeof(RecoverTransactionPayload), "recover")]
public interface ITypedPayload
{
}

public sealed record ApplyOptimizationPayload(string OptimizationId) : IOptimizationIdPayload;

public sealed record RevertOptimizationPayload(string OptimizationId) : IOptimizationIdPayload;

public sealed record DetectOptimizationPayload(string OptimizationId) : IOptimizationIdPayload;

public sealed record VerifyOptimizationPayload(string OptimizationId) : IOptimizationIdPayload;

public sealed record CaptureSnapshotPayload(string OptimizationId) : IOptimizationIdPayload;

public sealed record PingPayload() : ITypedPayload;

public sealed record GetServiceStatusPayload() : ITypedPayload;

public sealed record SetDnsPayload(string InterfaceName, string DnsIp) : ITypedPayload;

/// <summary>Desired system timer resolution in 100-ns units (5000 = 0.5 ms, 156250 = default).</summary>
public sealed record SetTimerResolutionPayload(uint Resolution100Ns) : ITypedPayload;

/// <summary>Corrección de un dispositivo: rescan | enable | reinstall (ver FixDriverActions).</summary>
public sealed record DriverFixPayload(string InstanceId, string Action) : ITypedPayload;

/// <summary>Acciones permitidas de FixDriver (lista cerrada en validador y motor).</summary>
public static class FixDriverActions
{
    public const string Rescan = "rescan";
    public const string Enable = "enable";
    public const string Reinstall = "reinstall";

    public static bool IsValid(string? action) =>
        action is Rescan or Enable or Reinstall;
}

/// <summary>
/// Instala un INF descargado del fabricante (pnputil /add-driver + /install).
/// InstanceId opcional: si se indica y estaba en la lista de problemas, se
/// verifica su desaparición; si no, solo vale el exit code de pnputil.
/// </summary>
public sealed record InstallDriverPayload(string InfPath, string InstanceId = "") : ITypedPayload;

/// <summary>
/// Limpieza de fantasmas: desinstala dispositivos no presentes (restos de
/// hardware desconectado que generan conflictos). El servicio solo toca
/// dispositivos que NO estén arrancados (fail-safe).
/// </summary>
public sealed record RemovePhantomDevicesPayload(IReadOnlyList<string> InstanceIds) : ITypedPayload;

/// <summary>Búsqueda de drivers en Windows Update (solo lectura).</summary>
public sealed record SearchDriverUpdatesPayload() : ITypedPayload;

/// <summary>
/// Descarga+instala actualizaciones de driver de Windows Update ya ofertadas.
/// Solo UpdateIds con forma GUID devueltos por una búsqueda (el servicio
/// re-busca y solo instala los que sigan ofertados).
/// </summary>
public sealed record InstallDriverUpdatesPayload(IReadOnlyList<string> UpdateIds) : ITypedPayload;

/// <summary>
/// Respalda los archivos reales del driver (INF+SYS+DLL+CAT vía
/// pnputil /export-driver) a la carpeta de respaldo de CA-O. Para
/// reinstalar "bien hecho" o guardar antes de tocar nada.
/// </summary>
public sealed record ExportDriverPayload(string InstanceId) : ITypedPayload;

/// <summary>Busca drivers oficiales en el Catálogo de Microsoft por HWID.</summary>
public sealed record SearchCatalogDriversPayload(string HardwareId, string DeviceName = "") : ITypedPayload;

/// <summary>Descarga+extrae una oferta del catálogo (solo GUIDs de búsqueda).</summary>
public sealed record DownloadCatalogDriverPayload(string UpdateId, string HardwareId = "") : ITypedPayload;

/// <summary>
/// Cierra una transaccion pendiente. CAO-BUG-2026-10-06 (N-1): mientras
/// <c>HasPendingRecovery</c> es verdadero, apply y revert estan bloqueados, asi que
/// sin esta operacion el equipo queda sin salida. <paramref name="DiscardChanges"/>
/// es la via de "descartar": el usuario acepta el estado actual y solo se cierra
/// la entrada del journal; en falso se intenta el rollback desde el snapshot.
/// </summary>
public sealed record RecoverTransactionPayload(Guid TransactionId, bool DiscardChanges = false) : ITypedPayload;

public sealed record PingResponse(string ServiceVersion, int ProtocolVersion, int ProcessId, bool IsSystem, string Status);
public sealed record ServiceStatusResponse(string ServiceVersion, int ProtocolVersion, int ProcessId, bool IsSystem, string Status, IReadOnlyList<string> Capabilities);

/// <summary>
/// Versioned request envelope. Every field is validated by the service
/// before dispatch; unknown payloads are rejected by schema.
/// </summary>
public sealed record IpcRequest(
    int ProtocolVersion,
    Guid RequestId,
    string Nonce,
    DateTime CreatedAtUtc,
    PrivilegedOperationKind Operation,
    ITypedPayload Payload);

/// <summary>
/// Structured response with machine-readable error codes (FASE 28):
/// CAO-SEC-nnn / CAO-IPC-nnn / CAO-TXN-nnn / CAO-VERIFY-nnn / CAO-ROLLBACK-nnn.
/// </summary>
public sealed record IpcResponse(
    bool Accepted,
    string? ErrorCode,
    string? SafeMessage,
    string? DetailJson)
{
    public static IpcResponse Ok(string? detailJson = null, string? safeMessage = null) =>
        new(true, null, safeMessage, detailJson);

    public static IpcResponse Rejected(string errorCode, string safeMessage) =>
        new(false, errorCode, safeMessage, null);
}
