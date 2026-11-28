namespace CAO.Shared;

/// <summary>
/// Fuente única de verdad para los techos de timeout del camino
/// UI → pipe → servicio → gateway de comandos.
/// Antes estos valores vivían como literales triplicados en
/// PrivilegedPipeService (servicio), SystemCommandGateway (gateway) y
/// PrivilegedPipeClient (UI): si divergían, el gateway podía matar
/// (TryKill) un DISM/defrag a mitad de ejecución y corromper el almacén
/// de componentes. Cualquier cambio de techo se hace aquí.
/// </summary>
public static class TimeoutProfile
{
    /// <summary>Techo de lectura de una petición en el pipe (15 s).</summary>
    public static readonly TimeSpan RequestRead = TimeSpan.FromSeconds(15);

    /// <summary>Techo de despacho de una operación normal en el servicio (60 s).</summary>
    public static readonly TimeSpan DispatchDefault = TimeSpan.FromSeconds(60);

    /// <summary>Techo de despacho de operaciones pesadas DISM/defrag (20 min).</summary>
    public static readonly TimeSpan DispatchHeavy = TimeSpan.FromMinutes(20);

    /// <summary>Techo de espera de respuesta en el cliente UI para operaciones normales (90 s).</summary>
    public static readonly TimeSpan ClientResponseDefault = TimeSpan.FromSeconds(90);

    /// <summary>Techo de espera de respuesta en el cliente UI para operaciones pesadas (21 min: 20 del servicio + 1 de margen).</summary>
    public static readonly TimeSpan ClientResponseHeavy = TimeSpan.FromMinutes(21);

    /// <summary>
    /// Optimizaciones cuyo Apply/Revert despacha hasta <see cref="DispatchHeavy"/>
    /// en el servicio. Compartido por servicio, gateway y cliente UI.
    /// Auditoría 2026-09-29 (C3): cleanup-app-caches puede tardar minutos
    /// (el cliente esperaba 20 min y el servicio mataba a 60 s);
    /// disk-cleanup-system-files sale (id retirado); analyze-component-store
    /// entra (DISM puede superar 60 s en equipos lentos).
    /// CAO-BUG-2026-10-06: entra ademas la familia de limpieza de ficheros
    /// temporales, que recorre el arbol completo de cada objetivo (y
    /// cleanup-crash-dumps-extended llegaban a recorrer C:\Windows entero).
    /// Medido en produccion: &gt;15k ficheros solo en el %TEMP% del usuario.
    /// Fuera de este conjunto el servicio las cortaba a los 60 s mientras la
    /// UI esperaba 90 s: el trabajo se perdia y se repetia en el reintento.
    /// </summary>
    public static readonly HashSet<string> HeavyOptimizationIds = new(StringComparer.OrdinalIgnoreCase)
    {
        "windows-component-store-cleanup",
        "windows-component-store-resetbase",
        "optimize-system-drive",
        "retrim-system-ssd",
        "defragment-hdd-only",
        "cleanup-windows-update-cache",
        "cleanup-app-caches",
        "analyze-component-store",
        "reset-network-stack-repair",
        "repair-windows-update",
        "cleanup-windows-temp",
        "cleanup-crash-dumps-extended",
        "cleanup-browser-code-cache",
        "cleanup-gpu-shader-cache",
        "cleanup-nvidia-downloader-cache",
        // 2.2.20: reparaciones oficiales de minutos y limpiezas recursivas grandes.
        "run-system-file-checker",
        "repair-windows-image",
        "cleanup-developer-caches",
        "cleanup-gpu-driver-installer-leftovers",
        "cleanup-vscode-cache",
        "cleanup-browser-crash-reports",
        "cleanup-nuget-http-cache",
        "cleanup-gradle-download-cache",
        // Overclock tuning: bisection stability runs, up to DispatchHeavy.
        "overclock-tune",
    };
}
