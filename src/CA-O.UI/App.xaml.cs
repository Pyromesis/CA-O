using System.Text;
using System.Threading;
using Microsoft.UI.Xaml;
using Windows.Storage;

namespace CAO.UI;

public partial class App : Application
{
    private Window? _window;

    /// <summary>Instancia unica: mutex + evento para restaurar la ventana existente.</summary>
    private static Mutex? _instanceMutex;
    private static EventWaitHandle? _showEvent;
    private const string SingleInstanceMutexName = @"Local\CA-O-SingleInstance";
    private const string ShowWindowEventName = @"Local\CA-O-ShowWindow";

    /// <summary>Cronómetro de arranque frío para diagnosticar lentitud.</summary>
    internal static readonly System.Diagnostics.Stopwatch BootWatch = System.Diagnostics.Stopwatch.StartNew();

    internal static void BootMark(string stage)
    {
        try
        {
            var logger = AppHost.Resolve<CAO.Infrastructure.Logging.StructuredLogger>();
            logger.Info("Startup", $"[{BootWatch.ElapsedMilliseconds} ms] {stage}");
        }
        catch { }
        try
        {
            var tracePath = Environment.GetEnvironmentVariable("CAO_STARTUP_LOG");
            if (!string.IsNullOrWhiteSpace(tracePath))
                File.AppendAllText(tracePath, $"[{BootWatch.ElapsedMilliseconds} ms] {stage}{Environment.NewLine}", Encoding.UTF8);
        }
        catch { }
    }

    public App()
    {
        InitializeComponent();
        UnhandledException += OnUnhandledException;
    }

    protected override void OnLaunched(LaunchActivatedEventArgs args)
    {
#if !CAO_PREVIEW
        // CAO_PREVIEW solo existe en builds de revisión visual (capturas con la
        // app instalada abierta); el producto siempre es instancia única.
        if (!EnsureSingleInstance())
            return;
#endif
        try
        {
            AppHost.Initialize();
        BootMark("DI inicializada");
        // Bandeja: hidrata prefs persistidas antes de crear la ventana.
        try
        {
            var store = AppHost.Resolve<CAO.Core.Abstractions.ISettingsStore>();
            var uiState = AppHost.Resolve<CAO.UI.ViewModels.UiState>();
            var saved = store.Load();
            uiState.MinimizeToTray = saved.Ui.MinimizeToTray;
            uiState.CloseToTray = saved.Ui.CloseToTray;
        }
        catch (Exception ex) { WriteCrashLog(ex); /* degraded: defaults true, no bloquea arranque */ }
        BootMark("Preferencias cargadas");
        // La lectura fría de JSON y el mutex global no bloquean el primer frame.
        var session = AppHost.Resolve<CAO.Infrastructure.Persistence.AnalysisSessionService>();
        PersistedHydration = HydratePersistedAnalysisAsync(session);
        _window = new MainWindow();
        BootMark("MainWindow construida");
        _window.Activate();
        // Bienvenida del recorrido guiado (Task 8): sin await para no
        // retrasar la ventana; el campo es Window y se convierte a MainWindow.
        // La bienvenida gana la carrera del UiDialogs gate solo porque el
        // aviso de análisis espera Task.Delay(600); si la pierde, el tri-estado
        // (null = nunca presentada) evita marcar tour_dismissed y reintenta.
        if (_window is MainWindow main)
        {
            main.RestoreFromTray();
            _ = main.ShowWelcomeIfNeededAsync();
        }
        BootMark("Ventana activada");
        }
        catch (Exception ex)
        {
            WriteCrashLog(ex);
            ShowFatalError(ex);
            throw;
        }
    }

    /// <summary>Hidratación única del análisis previo; MainWindow la espera antes de decidir un análisis nuevo.</summary>
    internal static Task? PersistedHydration { get; private set; }

    private static async Task HydratePersistedAnalysisAsync(CAO.Infrastructure.Persistence.AnalysisSessionService session)
    {
        try
        {
            var persisted = await Task.Run(() => session.LoadLatest());
            if (persisted?.Context is not null)
            {
                var uiState = AppHost.Resolve<CAO.UI.ViewModels.UiState>();
                uiState.Context = persisted.Context;
                uiState.Recommendations = persisted.Recommendations ?? Array.Empty<CAO.Shared.Recommendation>();
                uiState.LastAnalysisUtc = persisted.TimestampUtc;
                uiState.DisplaySnapshot = persisted.Display;
                var store = AppHost.Resolve<CAO.Infrastructure.Persistence.AnalysisStateStore>();
                var fp = CAO.Infrastructure.Persistence.AnalysisStateStore.ComputeGamesFingerprint(persisted.Context.GamesDetected);
                var (fresh, reason, age) = store.GetFreshness(persisted, persisted.Context, fp);
                uiState.FreshnessLabel = store.GetFreshnessLabel(fresh, reason, age);
                uiState.StaleReason = reason.ToString();
                uiState.AnalysisAgeLabel = store.GetStatusLabel(persisted);
            }
        }
        catch (Exception ex) { WriteCrashLog(ex); }
        BootMark("Análisis previo cargado");
    }

    [System.Runtime.InteropServices.DllImport("user32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode)]
    private static extern int MessageBoxW(IntPtr hWnd, string text, string caption, uint type);

    /// <summary>
    /// Instancia unica: si CA-O ya corre, senaliza a la ventana existente
    /// (se restaura desde la bandeja) y esta copia sale sin crear ventana.
    /// </summary>
    /// <returns>false si ya habia otra instancia (no continuar el arranque).</returns>
    private bool EnsureSingleInstance()
    {
        try
        {
            _instanceMutex = new Mutex(true, SingleInstanceMutexName, out bool created);
            if (!created)
            {
                try { using var signal = EventWaitHandle.OpenExisting(ShowWindowEventName); signal.Set(); }
                catch { }
                return false;
            }
            _showEvent = new EventWaitHandle(false, EventResetMode.AutoReset, ShowWindowEventName);
            new Thread(ListenForShowRequests) { IsBackground = true }.Start();
            return true;
        }
        catch { return true; /* degraded: sin mutex, arranque normal */ }
    }

    /// <summary>Bucle de fondo: restaura la ventana cuando otra copia la senaliza.</summary>
    private void ListenForShowRequests()
    {
        try
        {
            while (_showEvent != null && _showEvent.WaitOne())
            {
                try { _window?.DispatcherQueue.TryEnqueue(() => (_window as MainWindow)?.RestoreFromTray()); }
                catch { }
            }
        }
        catch { }
    }

    private static void ShowFatalError(Exception ex)
    {
        try
        {
            var logPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "CA-O", "logs", "cao-ui-crash.log");
            var msg = $"CA-O no pudo iniciar.\n\n{ex.GetType().Name}: {ex.Message}\n\nLog: {logPath}\n\nSi es XAML parsing failed, reinstala con el ZIP de artifacts/release (self-contained) y ejecuta como administrador.";
            _ = MessageBoxW(IntPtr.Zero, msg, "CA-O — error de inicio", 0x10);
        }
        catch { }
    }

    private void OnUnhandledException(object sender, Microsoft.UI.Xaml.UnhandledExceptionEventArgs e)
    {
        WriteCrashLog(e.Exception);
        // §19 nunca cerrar por un fallo no fatal: se registra y la app sigue viva.
        e.Handled = true;
    }

    /// <summary>
    /// Anti disk-fill: si el log pasa de 512 KB se rota a .bak (un bucle de
    /// crash al arrancar no debe llenar el disco). Nunca lanza.
    /// </summary>
    internal static void RotateCrashLogIfNeeded(string path, long maxBytes = 512 * 1024)
    {
        try
        {
            var info = new FileInfo(path);
            if (!info.Exists || info.Length <= maxBytes) return;
            var backup = path + ".bak";
            try { File.Delete(backup); } catch { }
            File.Move(path, backup);
        }
        catch { }
    }
    /// <summary>Startup/crash diagnostics written to %LocalAppData%\CA-O\logs (Fase 26). Never under Program Files.</summary>
    /// <summary>
    /// Kept as the name every page already calls. The writer itself moved to
    /// <see cref="Helpers.CrashLog"/> so that a test can log a failure without
    /// loading the WinUI application type into the test host.
    /// </summary>
    internal static void WriteCrashLog(Exception ex) => Helpers.CrashLog.Write(ex);
}
