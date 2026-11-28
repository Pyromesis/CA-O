using System.Runtime.InteropServices;
using System.Threading;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using CAO.UI.Helpers;
using CAO.Shared;
using CAO.Shared.IPC;
using CAO.UI.Controls;

namespace CAO.UI.Pages;

/// <summary>Limpieza rápida: temporales, papelera, DNS y timer resolution.</summary>
public sealed partial class LimpiezaPage : Page
{
    [DllImport("ntdll.dll")]
    private static extern int NtQueryTimerResolution(out uint max, out uint min, out uint current);

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    private static extern int SHEmptyRecycleBin(IntPtr hwnd, string? rootPath, uint flags);

    private const uint SherbNoConfirmation = 0x1;
    private const uint SherbNoProgressUi = 0x2;
    private const uint SherbNoSound = 0x4;

    // Auditoría 2026-09-29 (B2): stale-crash-dump-cleanup se fusionó en
    // cleanup-crash-dumps-extended (incluye Minidump). El lote rápido usa la
    // extendida: el consentimiento lo cubre el diálogo global de "Limpiar
    // todo" (el flujo por botón sigue pidiendo su confirmación propia).
    private static readonly string[] QuickCleanIds =
    [
        "cleanup-windows-temp",
        "cleanup-delivery-optimization-cache",
        "cleanup-windows-update-cache",
        "cleanup-crash-dumps-extended",
        "cleanup-app-caches",
        "cleanup-memory-ram",
    ];

    // CAO-BUG-2026-10-06: la tabla de tiempos pesados era una copia local de
    // TimeoutProfile.HeavyOptimizationIds y se quedó corta (le faltaban
    // cleanup-windows-update-cache, defragment-hdd-only, reset-network-stack-repair
    // y repair-windows-update). El servicio y el cliente IPC dan 20 min a esos ids,
    // pero esta página les daba 90 s: el CTS de la UI expiraba primero, el cliente
    // relanzaba OperationCanceledException y la limpieza se quedaba colgada sin
    // borrar nada. Se usa la fuente única para que no vuelva a divergir.
    private static bool IsHeavy(string id) => TimeoutProfile.HeavyOptimizationIds.Contains(id);

    private static TimeSpan TimeoutFor(string id) =>
        IsHeavy(id) ? TimeoutProfile.DispatchHeavy : TimeoutProfile.ClientResponseDefault;

    /// <summary>Boton del tour de esta pagina: texto localizado y lanzamiento con guarda. Nunca lanza.</summary>
    private void ApplyPageTourText()
    {
        try
        {
            PageTourButton.Content = Localizer.Get("tour.page.button");
            ToolTipService.SetToolTip(PageTourButton, Localizer.Get("tour.page.tip"));
        }
        catch { }
    }

    private void OnPageTourClick(object sender, RoutedEventArgs e)
    {
        if (Tutorial.TourCoordinator.IsActive) return;
        MainWindow.Current?.StartPageTour("cleanup");
    }

    public LimpiezaPage()
    {
        try { InitializeComponent(); } catch (Exception ex) { System.Diagnostics.Debug.WriteLine($"LimpiezaPage init failed: {ex}"); throw; }
    }

    protected override void OnNavigatedTo(Microsoft.UI.Xaml.Navigation.NavigationEventArgs e)
    {
        base.OnNavigatedTo(e);
        ApplyPageTourText();
        Helpers.UiAnimations.PlayEntrance(PageContent);
        RefreshTimerDisplay();
    }

    private static string FormatMs(uint value100Ns) =>
        (value100Ns / 10000.0).ToString("0.###") + " ms";

    private void RefreshTimerDisplay()
    {
        try
        {
            if (NtQueryTimerResolution(out _, out _, out var current) == 0)
                TimerCurrentText.Text = $"Actual: {FormatMs(current)}";
            else
                TimerCurrentText.Text = "Actual: desconocido";
        }
        catch { TimerCurrentText.Text = "Actual: desconocido"; }

        var global = ReadGlobalTimerMode();
        TimerGlobalText.Text = global switch
        {
            GlobalTimerMode.Enabled => "Modo global: activo. El timer llega a los juegos y se mantiene tras reiniciar.",
            GlobalTimerMode.NotNeeded => "Modo global: no hace falta en esta versión de Windows.",
            _ => "Modo global: inactivo. En Windows 11 el timer no llega a los juegos hasta activarlo.",
        };
        TimerGlobalButton.Visibility = global == GlobalTimerMode.Disabled ? Visibility.Visible : Visibility.Collapsed;
    }

    private enum GlobalTimerMode { Enabled, Disabled, NotNeeded }

    /// <summary>
    /// GlobalTimerResolutionRequests solo existe desde la build 20348; antes el
    /// timer ya era global. Lectura de HKLM sin privilegios.
    /// </summary>
    private static GlobalTimerMode ReadGlobalTimerMode()
    {
        if (Environment.OSVersion.Version.Build < 20348) return GlobalTimerMode.NotNeeded;
        try
        {
            using var key = Microsoft.Win32.Registry.LocalMachine.OpenSubKey(
                @"SYSTEM\CurrentControlSet\Control\Session Manager\kernel");
            return key?.GetValue("GlobalTimerResolutionRequests") is int value && value == 1
                ? GlobalTimerMode.Enabled
                : GlobalTimerMode.Disabled;
        }
        catch
        {
            return GlobalTimerMode.Disabled;
        }
    }

    private async void OnTimerGlobalClick(object sender, RoutedEventArgs e)
    {
        var dialog = new ContentDialog
        {
            Title = "Timer resolution global",
            Content = "Activa GlobalTimerResolutionRequests para que el timer que fija CA-O llegue a los juegos. Se guarda un snapshot y es reversible desde Restaurar. Requiere reiniciar el equipo. ¿Continuar?",
            PrimaryButtonText = "Activar",
            CloseButtonText = "Cancelar",
            DefaultButton = ContentDialogButton.Close,
            XamlRoot = Content.XamlRoot,
        };
        if (await UiDialogs.ShowAsync(dialog) != ContentDialogResult.Primary) return;
        var message = await RunCleanupAsync("enable-global-timer-resolution", TimerStatusText, null);
        TimerStatusText.Text = message?.StartsWith('✓') == true
            ? message + " Reinicia para que tenga efecto."
            : message ?? string.Empty;
        RefreshTimerDisplay();
    }

    private async void OnCleanClick(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: string id }) return;
        if (!await ConfirmIfNeededAsync(id)) return;
        var target = TargetFor(id);
        await RunCleanupAsync(id, target, null);
    }

    private TextBlock? TargetFor(string id) => id switch
    {
        "flush-dns-cache" => NetworkStatusText,
        "windows-component-store-cleanup" or "windows-component-store-resetbase"
            or "cleanup-windows-error-reports" or "cleanup-old-system-logs" => MaintenanceStatusText,
        "cleanup-steam-web-cache" or "cleanup-epic-launcher-cache" or "cleanup-battlenet-cache"
            or "cleanup-game-launcher-logs" or "cleanup-gpu-driver-installer-leftovers"
            or "cleanup-obs-logs" => GamesStatusText,
        "ensure-trim-enabled" or "retrim-system-ssd" or "optimize-system-drive"
            or "restore-system-managed-pagefile"
            or "disable-hibernate" => DiskStatusText,
        "enable-storage-sense" or "storage-sense-temp-cleanup"
            or "storage-sense-recycle-bin-policy" or "configure-storage-sense" => SenseStatusText,
        "free-low-storage-space" => SpaceStatusText,
        "cleanup-prefetch-stale" or "cleanup-cbs-logs" or "cleanup-crash-dumps-extended"
            or "cleanup-outlook-cache" or "cleanup-browser-code-cache"
            or "cleanup-gpu-shader-cache" or "cleanup-nvidia-downloader-cache"
            or "cleanup-vscode-cache" or "cleanup-developer-caches"
            or "cleanup-browser-crash-reports" or "cleanup-nuget-http-cache"
            or "cleanup-gradle-download-cache" or "analyze-component-store" => DeepStatusText,
        _ => CleanupStatusText,
    };

    private async Task<bool> ConfirmIfNeededAsync(string id)
    {
        var (title, content) = id switch
        {
            "windows-component-store-cleanup" => ("Limpiar WinSxS",
                "Ejecuta DISM /StartComponentCleanup. Tarda varios minutos y no se puede cancelar a la mitad. ¿Continuar?"),
            "windows-component-store-resetbase" => ("ResetBase irreversible",
                "IRREVERSIBLE: elimina la posibilidad de desinstalar actualizaciones de Windows. Solo para expertos con copia de seguridad. ¿Continuar?"),
            "optimize-system-drive" => ("Optimizar unidad",
                "Ejecuta desfragmentado/TRIM en C:. Tarda varios minutos y es mejor no usar el disco mientras tanto. ¿Continuar?"),
            "disable-hibernate" => ("Desactivar hibernación",
                "Libera varios GB (hiberfil.sys) pero desactiva hibernación e inicio rápido. Reversible. ¿Continuar?"),
            "cleanup-crash-dumps-extended" => ("Volcados extendidos",
                "Borra Minidump, LiveKernelReports, MEMORY.DMP y CrashDumps de usuario de más de 30 días. Dificulta depurar fallos antiguos y no se puede deshacer. ¿Continuar?"),
            "cleanup-gpu-driver-installer-leftovers" => ("Restos de instaladores de GPU",
                @"Borra los instaladores ya extraídos en C:\NVIDIA y C:\AMD (copias de instalaciones anteriores). El driver instalado no se toca. Si guardas tus propios archivos en esas carpetas, muévelos antes. ¿Continuar?"),
            "cleanup-developer-caches" => ("Cachés de desarrollo",
                "Vacía las cachés de npm, pip y Yarn. Tus proyectos no se tocan, pero la próxima instalación volverá a descargar los paquetes. ¿Continuar?"),
            "cleanup-nuget-http-cache" or "cleanup-gradle-download-cache" => ("Cachés de dependencias",
                "Vacía solo las descargas temporales de NuGet o Gradle. Tus proyectos y paquetes globales no se tocan; las dependencias necesarias se volverán a descargar. ¿Continuar?"),
            "cleanup-browser-crash-reports" => ("Informes de crash de navegadores",
                "Borra informes Crashpad de Chrome y Edge de más de 30 días. No toca perfiles, sesiones, contraseñas ni historial, pero esos informes ya no podrán usarse para depurar fallos antiguos. ¿Continuar?"),
            "cleanup-print-spooler-jobs" => ("Vaciar cola de impresión",
                "Detiene el Spooler y borra los trabajos atascados (*.SPL/*.SHD). Los documentos en cola se pierden y no se puede deshacer. ¿Continuar?"),
            _ => (null, null),
        };
        if (title is null) return true;

        if (id == "windows-component-store-resetbase")
        {
            var expert = AppHost.Resolve<ViewModels.UiState>().ExpertMode;
            if (!expert)
            {
                var warn = new ContentDialog
                {
                    Title = "Requiere Modo Expert",
                    Content = "ResetBase es irreversible y de alto riesgo. Activa Modo Expert en Ajustes para confirmar que entiendes el riesgo.",
                    CloseButtonText = "Entendido",
                    DefaultButton = ContentDialogButton.Close,
                    XamlRoot = Content.XamlRoot,
                };
                await UiDialogs.ShowAsync(warn);
                return false;
            }
        }

        var dialog = new ContentDialog
        {
            Title = title,
            Content = content,
            PrimaryButtonText = "Continuar",
            CloseButtonText = "Cancelar",
            DefaultButton = ContentDialogButton.Close,
            XamlRoot = Content.XamlRoot,
        };
        return await UiDialogs.ShowAsync(dialog) == ContentDialogResult.Primary;
    }

    // CAO-BUG-2026-10-06: mismo motivo que en OptimizePage. El estado visual
    // (CleanupProgressCard, CleanupRing, CleanupProgressBar) se compartia sin
    // proteccion frente a un segundo lote: el finally del primero apagaba el
    // anillo mientras el segundo seguía corriendo y la barra se quedaba
    // colgada sin salida visible, el sintoma "se queda cargando".
    private bool _busy;

    private async void OnCleanAllClick(object sender, RoutedEventArgs e)
    {
        if (_busy) return;
        var dialog = new ContentDialog
        {
            Title = "Limpieza rápida",
            Content = "Se limpiarán temporales de Windows, caché Delivery Optimization, restos de Windows Update, volcados extendidos (+30 días, incluye Minidump), cachés de apps (Discord, Spotify, Slack; con cada app cerrada) y memoria en espera (RAM). ¿Continuar?",
            PrimaryButtonText = "Limpiar todo",
            CloseButtonText = "Cancelar",
            DefaultButton = ContentDialogButton.Close,
            XamlRoot = Content.XamlRoot,
        };
        if (await UiDialogs.ShowAsync(dialog) != ContentDialogResult.Primary) return;

        _busy = true;
        CleanAllButton.IsEnabled = false;
        Mascot.Set("Working");
        ShowCleanupProgress("Limpieza rápida en curso…", 0);
        var parts = new List<string>();
        var okCount = 0;
        try
        {
            for (var i = 0; i < QuickCleanIds.Length; i++)
            {
                var id = QuickCleanIds[i];
                var pct = (double)i / QuickCleanIds.Length * 100;
                ShowCleanupProgress($"Limpiando {id} ({i + 1}/{QuickCleanIds.Length})…", pct);
                var message = await RunCleanupAsync(id, null, null);
                if (!string.IsNullOrEmpty(message)) parts.Add($"{id}: {message}");
                if (message?.StartsWith('✓') == true) okCount++;
            }
            CleanupStatusText.Text = parts.Count == 0 ? "Sin nada que limpiar." : string.Join("\n", parts);
            ShowCleanupProgress(okCount == QuickCleanIds.Length ? "✓ Limpieza rápida completada." : $"Limpieza rápida: {okCount}/{QuickCleanIds.Length} completadas.", 100);
            Mascot.CelebrateThenIdle(DispatcherQueue);
        }
        catch (Exception ex)
        {
            // Nunca se relanza desde un handler async void: se informa en la
            // propia página en vez de dejarlo caer a UnhandledException.
            Mascot.Set("Warn");
            CleanupStatusText.Text = $"No se pudo completar la limpieza: {ex.Message}";
            try { App.WriteCrashLog(ex); } catch { }
        }
        finally
        {
            _busy = false;
            CleanAllButton.IsEnabled = true;
            try { await Task.Delay(1500); } catch { }
            HideCleanupProgress();
        }
    }

    private async Task<string?> RunCleanupAsync(string optimizationId, TextBlock? primary, TextBlock? secondary)
    {
        var target = optimizationId == "flush-dns-cache" ? secondary ?? primary : primary ?? secondary;
        Mascot.Set("Working");
        var batchRunning = CleanupProgressCard.Visibility == Visibility.Visible && CleanupRing.IsActive;
        if (!batchRunning)
            ShowCleanupProgress($"Limpiando {optimizationId}…", null);
        try
        {
            using var cts = new CancellationTokenSource(TimeoutFor(optimizationId));
            var pipe = AppHost.Resolve<PrivilegedPipeClient>();
            if (target != null && IsHeavy(optimizationId)) target.Text = $"{optimizationId}: en curso (puede tardar minutos)...";
            var response = await pipe.ApplyAsync(optimizationId, cts.Token);
            var ok = response is { Accepted: true };
            // CAO-BUG-2026-10-06: se descartaba el SafeMessage real del servicio
            // y se pintaba siempre "✓ Completado.", así que un "No quedaban
            // ficheros antiguos para limpiar." o un 0 ficheros aparecía como
            // éxito y el usuario veía "no los limpia" sin diagnóstico.
            // El contrato del lote depende de que el mensaje empiece por '✓'.
            var detail = string.IsNullOrWhiteSpace(response?.SafeMessage) ? null : response!.SafeMessage!.Trim();
            var message = ok
                ? detail is null ? "✓ Completado." : $"✓ {detail}"
                : $"Rechazado [{response?.ErrorCode}]: {detail ?? "sin respuesta"}";
            if (target != null) target.Text = $"{optimizationId}: {message}";
            if (!batchRunning)
            {
                ShowCleanupProgress(ok ? $"✓ {optimizationId} completado." : $"{optimizationId}: {message}", 100);
                if (ok) Mascot.CelebrateThenIdle(DispatcherQueue);
                else Mascot.Set("Warn");
                try { await Task.Delay(1500); } catch { }
                HideCleanupProgress();
            }
            return message;
        }
        catch (Exception ex)
        {
            var message = $"Servicio no disponible: {ex.Message}";
            // Fallo de pipe = servicio caído: marcar unavailable para que el
            // AutoCheck de Settings lo reintente (throttle 60 s).
            try
            {
                var uiState = AppHost.Resolve<ViewModels.UiState>();
                uiState.ServiceStatus = "unavailable";
                uiState.ServiceCheckedUtc = DateTime.UtcNow;
            }
            catch { }
            if (target != null) target.Text = $"{optimizationId}: {message}";
            App.WriteCrashLog(ex);
            if (!batchRunning)
            {
                Mascot.Set("Warn");
                ShowCleanupProgress(message, 100);
                try { await Task.Delay(1500); } catch { }
                HideCleanupProgress();
            }
            return message;
        }
    }

    /// <summary>Muestra la tarjeta global de progreso. pct null = indeterminado. Nunca lanza.</summary>
    private void ShowCleanupProgress(string text, double? pct)
    {
        try
        {
            CleanupProgressCard.Visibility = Visibility.Visible;
            CleanupRing.IsActive = true;
            CleanupProgressText.Text = text;
            if (pct.HasValue)
            {
                CleanupProgressBar.IsIndeterminate = false;
                CleanupProgressBar.Value = Math.Clamp(pct.Value, 0, 100);
                CleanupPercentText.Text = $"{CleanupProgressBar.Value:0}%";
            }
            else
            {
                CleanupProgressBar.IsIndeterminate = true;
                CleanupPercentText.Text = string.Empty;
            }
        }
        catch { }
    }

    private void HideCleanupProgress()
    {
        try { CleanupProgressCard.Visibility = Visibility.Collapsed; CleanupRing.IsActive = false; } catch { }
    }

    private async void OnEmptyRecycleBinClick(object sender, RoutedEventArgs e)
    {
        var dialog = new ContentDialog
        {
            Title = "Vaciar papelera",
            Content = "Se vaciarán todas las papeleras de reciclaje. No se puede deshacer. ¿Continuar?",
            PrimaryButtonText = "Vaciar",
            CloseButtonText = "Cancelar",
            DefaultButton = ContentDialogButton.Close,
            XamlRoot = Content.XamlRoot,
        };
        if (await UiDialogs.ShowAsync(dialog) != ContentDialogResult.Primary) return;

        Mascot.Set("Working");
        ShowCleanupProgress("Vaciando papelera…", null);
        try
        {
            // SHEmptyRecycleBin exige hilo STA: en MTA (Task.Run) devuelve
            // E_UNEXPECTED (0x8000FFFF). Hilo STA dedicado sin UI.
            var tcs = new TaskCompletionSource<int>(TaskCreationOptions.RunContinuationsAsynchronously);
            var thread = new Thread(() =>
            {
                try
                {
                    tcs.SetResult(SHEmptyRecycleBin(IntPtr.Zero, null,
                        SherbNoConfirmation | SherbNoProgressUi | SherbNoSound));
                }
                catch (Exception ex) { tcs.SetException(ex); }
            });
            thread.SetApartmentState(ApartmentState.STA);
            thread.IsBackground = true;
            thread.Start();
            var result = await tcs.Task;
            var ok = result == 0;
            RecycleStatusText.Text = ok
                ? "✓ Papelera vaciada."
                : $"No se pudo vaciar (código 0x{result:X8}). Si persiste, abra la Papelera y vacíela a mano: puede estar dañada.";
            ShowCleanupProgress(ok ? "✓ Papelera vaciada." : "No se pudo vaciar la papelera.", 100);
            if (ok) Mascot.CelebrateThenIdle(DispatcherQueue);
            else Mascot.Set("Warn");
        }
        catch (Exception ex)
        {
            RecycleStatusText.Text = $"Error: {ex.Message}";
            Mascot.Set("Warn");
            App.WriteCrashLog(ex);
        }
        finally
        {
            try { await Task.Delay(1500); } catch { }
            HideCleanupProgress();
        }
    }

    private async void OnTimerClick(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: string tag } || !uint.TryParse(tag, out var resolution)) return;
        var label = resolution >= 156250 ? "predeterminado (15,625 ms)" : $"{resolution / 10000.0:0.###} ms";

        var dialog = new ContentDialog
        {
            Title = "Cambiar timer resolution",
            Content = resolution >= 156250
                ? "Se libera el timer que mantiene CA-O y Windows vuelve a su valor normal. ¿Continuar?"
                : $"Se fijará el timer del sistema a {label}. CA-O lo mantiene activo y lo vuelve a aplicar tras reiniciar. ¿Continuar?",
            PrimaryButtonText = "Aplicar",
            CloseButtonText = "Cancelar",
            DefaultButton = ContentDialogButton.Close,
            XamlRoot = Content.XamlRoot,
        };
        if (await UiDialogs.ShowAsync(dialog) != ContentDialogResult.Primary) return;

        Mascot.Set("Working");
        ShowCleanupProgress($"Aplicando timer {label}…", null);
        try
        {
            using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(15));
            var pipe = AppHost.Resolve<PrivilegedPipeClient>();
            var response = await pipe.SetTimerResolutionAsync(resolution, cts.Token);
            var ok = response is { Accepted: true };
            TimerStatusText.Text = ok
                ? $"✓ Aplicado: {label}."
                : $"Rechazado [{response?.ErrorCode}]: {response?.SafeMessage ?? "sin respuesta"}";
            ShowCleanupProgress(ok ? $"✓ Timer aplicado: {label}." : TimerStatusText.Text, 100);
            if (ok) Mascot.CelebrateThenIdle(DispatcherQueue);
            else Mascot.Set("Warn");
        }
        catch (Exception ex)
        {
            TimerStatusText.Text = $"Servicio no disponible: {ex.Message}";
            Mascot.Set("Warn");
            App.WriteCrashLog(ex);
        }
        finally
        {
            try { await Task.Delay(1500); } catch { }
            HideCleanupProgress();
        }
        RefreshTimerDisplay();
    }
}
