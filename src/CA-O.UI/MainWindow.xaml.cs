using CAO.UI.Helpers;
using CAO.UI.Pages;
using Microsoft.UI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Animation;
using Microsoft.UI.Windowing;
using Windows.Foundation;
using CAO.Shared;
using CAO.UI.Tutorial;
using System.IO;

namespace CAO.UI;

/// <summary>WinUI 3 shell (spec 76-78): TitleBar nativa + Mica, NavigationView, page routing, TopBar + sidebar context.</summary>
public sealed partial class MainWindow : Window
{
    /// <summary>Lets any page re-theme every window root.</summary>
    public static Action<string>? ApplyThemeGlobally { get; private set; }

    public static new MainWindow? Current { get; private set; }

    /// <summary>Bandeja del sistema (minimize-to-tray / close-to-tray). Null si la creacion fallo.</summary>
    private TrayIconManager? _tray;
    private ViewModels.UiState? _uiState;
    private bool _allowClose;
    private bool _selectingRoute;
    private Tutorial.TourCoordinator? _tour;
    public void SelectRoute(string tag)
    {
        _selectingRoute = true;
        try
        {
            foreach (var item in EnumerateItems())
            {
                if (item is NavigationViewItem nvi && nvi.Tag is string t && t == tag)
                {
                    Nav.SelectedItem = nvi;
                    break;
                }
            }

            var pageType = Navigation.RouteTable.Resolve(tag);
            if (pageType != null) ContentFrame.Navigate(pageType);
        }
        finally
        {
            _selectingRoute = false;
        }
    }

    public void StartTour()
    {
        _tour ??= new Tutorial.TourCoordinator(this);
        _tour.Start();
    }

    /// <summary>
    /// Launches the guided tour of a single page. Never starts while another tour
    /// is active; unknown routes and the tutorial hub resolve to no steps.
    /// </summary>
    public void StartPageTour(string route)
    {
        if (Tutorial.TourCoordinator.IsActive) return;
        var steps = Tutorial.PageTourCatalog.ForRoute(route);
        if (steps.Count == 0) return;
        _tour ??= new Tutorial.TourCoordinator(this);
        _tour.StartWith(steps);
    }

    public async Task ShowWelcomeIfNeededAsync()
    {
        try
        {
            if (TourProgress.IsCompleted() || TourProgress.IsDismissed()) return;
            var start = await TourWelcome.ShowAsync(Content.XamlRoot);
            if (start is true)
            {
                StartTour();
            }
            else if (start is false)
            {
                TourProgress.MarkDismissed();
            }
            // null = nunca presentada (gate ocupado): no marca nada, reintenta al próximo arranque.
        }
        catch (Exception ex)
        {
            App.WriteCrashLog(ex);
        }
    }

    internal void ShowTourInterrupted()
    {
        var previous = TopBar.Child;
        var info = new InfoBar
        {
            IsOpen = true,
            IsClosable = true,
            Severity = InfoBarSeverity.Informational,
            Title = "Recorrido interrumpido",
            Message = "Has salido del recorrido guiado. Puedes volver a lanzarlo desde Tutorial.",
        };
        info.Closed += (_, _) =>
        {
            if (TopBar.Child == info) TopBar.Child = previous;
        };
        TopBar.Child = info;
    }

    public MainWindow()
    {
        Current = this;
        InitializeComponent();
        App.BootMark("XAML principal inicializado");
        SystemBackdrop = new MicaBackdrop();
        try
        {
            // Chrome Win11: el contenido se extiende bajo una TitleBar real
            // (caption buttons nativos + Mica) en vez de la legacy Win32.
            ExtendsContentIntoTitleBar = true;
            SetTitleBar(AppTitleBar);
        }
        catch { }
        UpdateCaptionButtonColors();
        if (Content is FrameworkElement root)
            root.ActualThemeChanged += (_, _) => UpdateCaptionButtonColors();
        TrySetWindowIcon();
        App.BootMark("Chrome Mica preparado");
        var uiState = AppHost.Resolve<ViewModels.UiState>();
        _uiState = uiState;
        AttachTrayIcon();
        App.BootMark("Bandeja preparada");
        uiState.LanguageChanged += (_, language) => ApplyLocalization();
        uiState.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName is null or nameof(ViewModels.UiState.ServiceStatus) or nameof(ViewModels.UiState.Context) or nameof(ViewModels.UiState.LastAnalysisUtc) or nameof(ViewModels.UiState.Recommendations))
                DispatcherQueue.TryEnqueue(() => RefreshChrome());
        };
        ApplyLocalization();
        RefreshChrome();

        ApplyThemeGlobally = theme =>
        {
            if (Content is FrameworkElement root)
            {
                root.RequestedTheme = theme switch
                {
                    "light" => ElementTheme.Light,
                    "dark" => ElementTheme.Dark,
                    _ => ElementTheme.Default,
                };
            }
            DispatcherQueue.TryEnqueue(UpdateCaptionButtonColors);
        };

        Nav.SelectedItem = Nav.MenuItems[0];
        App.BootMark("Dashboard inicial seleccionado");
        // El pie con textos de estado solo cabe con el panel abierto: en modo
        // compacto (52 px) se envolvía en una columna ilegible. Se oculta al
        // colapsar; el estado sigue visible en la barra superior.
        Nav.PaneOpening += (_, _) => RefreshPaneFooter();
        Nav.PaneClosing += (_, _) => RefreshPaneFooter();
        ContentFrame.Navigated += (_, _) => _tour?.OnFrameNavigated();
        RefreshPaneFooter();
        // Kick off background service probe without blocking first frame (Fase 25).
        _ = ProbeServiceAsync();
        // Chequeo de actualización en segundo plano: solo avisa, nunca descarga solo.
        _ = CheckForUpdatesAsync();
        // Usuario nuevo: análisis inicial obligatorio antes de usar la app.
        _ = EnsureInitialAnalysisAsync();
    }

    private static bool NeedsInitialAnalysis() =>
        AppHost.Resolve<ViewModels.UiState>().LastAnalysisUtc is null;

    private async Task EnsureInitialAnalysisAsync()
    {
        try
        {
            await Task.Delay(600); // dejar pintar el primer frame
            if (App.PersistedHydration is not null) await App.PersistedHydration;
            if (!NeedsInitialAnalysis()) return;
            SelectRoute("analyze");
            await PromptInitialAnalysisAsync();
        }
        catch (Exception ex) { App.WriteCrashLog(ex); }
    }

    /// <summary>
    /// Diálogo no descartable: la única salida es ejecutar el análisis.
    /// Cualquier ejecución completa (aunque sea con advertencias) desbloquea.
    /// </summary>
    private int _initialAnalysisPrompts;
    private bool _initialAnalysisPromptOpen;

    private async Task PromptInitialAnalysisAsync()
    {
        // Guard reentrante + tope de intentos: si el análisis cancela o
        // falla de forma persistente, no se bloquea la UI en un bucle
        // infinito — se informa y se deja usar la app.
        if (_initialAnalysisPromptOpen) return;
        _initialAnalysisPromptOpen = true;
        try
        {
            while (NeedsInitialAnalysis() && _initialAnalysisPrompts < 3)
            {
                _initialAnalysisPrompts++;
                var dialog = new ContentDialog
                {
                    Title = "Análisis inicial obligatorio",
                    Content = "Antes de usar CA-O necesitas un análisis completo: mide tu CPU, GPU, red y seguridad para generar recomendaciones con evidencia. No modifica nada del sistema.",
                    PrimaryButtonText = "Ejecutar análisis ahora",
                    CloseButtonText = "Ahora no",
                    DefaultButton = ContentDialogButton.Primary,
                    XamlRoot = Content.XamlRoot,
                };
                await UiDialogs.ShowAsync(dialog);
                try
                {
                    if (ContentFrame.Content is Pages.AnalyzePage page)
                        await page.RunFullAnalysisAsync();
                }
                catch (Exception ex) { App.WriteCrashLog(ex); }
            }
        }
        finally { _initialAnalysisPromptOpen = false; }
    }

    private void ApplyLocalization()
    {
        // Ensure dictionary matches selected language before any Get()
        var uiState = AppHost.Resolve<ViewModels.UiState>();
        Localizer.SetLanguage(uiState.Language);
        var navItems = new (string Tag, string Key)[]
        {
            ("dashboard", "nav.dashboard"),
            ("analyze", "nav.analyze"),
            ("optimize", "nav.optimize"),
            ("cleanup", "nav.cleanup"),
            ("network", "nav.network"),
            ("solucionar", "nav.solucionar"),
            ("drivers", "nav.drivers"),
            ("benchmark", "nav.benchmark"),
            ("overclock", "nav.overclock"),
            ("restore", "nav.restore"),
            ("history", "nav.history"),
            ("settings", "nav.settings"),
            ("tutorial", "nav.tutorial"),
        };

        foreach (var item in EnumerateItems())
        {
            if (item.Tag is string tag)
            {
                var match = Array.Find(navItems, entry => entry.Tag == tag);
                if (match.Tag is not null)
                {
                    item.Content = Localizer.Get(match.Key);
                }
            }
        }

        AppTitleBar.Title = Localizer.Get("app.title");
        AppTitleBar.Subtitle = Localizer.Get("app.subtitle");
        Title = $"{Localizer.Get("app.title")} — {Localizer.Get("app.subtitle")}";
        RefreshChrome();
    }

    /// <summary>
    /// Oculta el pie textual (estado/servicio/build) cuando el panel está
    /// colapsado: a 52 px los TextBlock se envolvían en una columna ilegible.
    /// </summary>
    private void RefreshPaneFooter()
    {
        try
        {
            if (SidebarFooterPanel is not null && Nav is not null)
                SidebarFooterPanel.Visibility = Nav.IsPaneOpen ? Visibility.Visible : Visibility.Collapsed;
        }
        catch { }
    }

    private void RefreshChrome()
    {
        var state = AppHost.Resolve<ViewModels.UiState>();
        var ctx = state.Context;

        // Sidebar bottom context (Fase 3 spec)
        SidebarBuildText.Text = ctx is null ? "Windows: —" : $"Windows build {ctx.WindowsBuild} · {ctx.WindowsEdition}";
        SidebarLastScan.Text = state.LastAnalysisUtc is null ? $"{Localizer.Get("common.lastScan")}: {Localizer.Get("dashboard.never")}" : $"{Localizer.Get("common.lastScan")}: {state.LastAnalysisUtc.Value.ToLocalTime():g}";
        LastScanTopText.Text = SidebarLastScan.Text;

        // Service status top + sidebar
        var svc = state.ServiceStatus ?? "unknown";
        var svcLabel = svc switch
        {
            "connected" or "conectado" => Localizer.Get("common.connected"),
            "rejected" or "rechazado" => Localizer.Get("common.rejected"),
            "unavailable" or "no disponible" or "unknown" => Localizer.Get("common.disconnected"),
            _ => svc
        };
        ServiceTopText.Text = $"{Localizer.Get("common.serviceStatus")}: {(svcLabel == "unknown" ? Localizer.Get("common.disconnected") : svcLabel)}";
        SidebarServiceStatus.Text = ServiceTopText.Text;
        ServiceDot.Fill = (svc is "connected" or "conectado")
            ? (Brush)Application.Current.Resources["SystemFillColorSuccessBrush"]
            : (svc is "rejected" or "rechazado" ? (Brush)Application.Current.Resources["SystemFillColorCautionBrush"] : (Brush)Application.Current.Resources["SystemFillColorCriticalBrush"]);
        UpdateServicePulse(svc is "connected" or "conectado");

        // System health summary
        if (ctx is null)
        {
            SystemTopText.Text = $"{Localizer.Get("common.systemStatus")}: —";
            SidebarSystemStatus.Text = SystemTopText.Text;
        }
        else
        {
            var thermal = ctx.ThermalState == ThermalState.Throttling ? Localizer.Get("common.warning") : Localizer.Get("common.healthy");
            // Solo aviso de reinicio cuando es significativo (Windows Update o CBS).
            // Un rename benigno aislado no debe dejar "Atención: reinicio pendiente" permanente.
            var reboot = IsSignificantPendingReboot(ctx) ? $" · {Localizer.Get("common.warning")}: reinicio pendiente" : "";
            SystemTopText.Text = $"{Localizer.Get("common.systemStatus")}: {thermal}{reboot}";
            SidebarSystemStatus.Text = SystemTopText.Text;
        }

        // Operation indicator (Phase 13) — driven by OptimizePage via AppServices.State if needed.
        if (state.Recommendations.Count > 0 && state.LastAnalysisUtc is not null)
        {
            var rec = state.Recommendations.Count(r => r.Bucket == RecommendationBucket.Recommended);
            OperationTopText.Text = rec > 0 ? $"{rec} recomendadas" : "";
        }

        // Insignia ops en Optimizar + versión + elevación UAC.
        try
        {
            var badgeCount = state.Recommendations.Count(r => r.Bucket == RecommendationBucket.Recommended);
            NavOptimizeBadge.Value = badgeCount;
            NavOptimizeBadge.Visibility = badgeCount > 0 ? Visibility.Visible : Visibility.Collapsed;
        }
        catch { }
        try { SidebarVersionText.Text = $"v{CAO.Shared.AppVersion.Semantic}"; } catch { }
        try
        {
            using var identity = System.Security.Principal.WindowsIdentity.GetCurrent();
            var elevated = new System.Security.Principal.WindowsPrincipal(identity)
                .IsInRole(System.Security.Principal.WindowsBuiltInRole.Administrator);
            UacStatusText.Text = elevated ? "Admin (Elevado)" : "Estándar";
        }
        catch { UacStatusText.Text = "Admin (Elevado)"; }
    }

    private Storyboard? _servicePulse;

    /// <summary>Pulso suave del punto verde mientras el servicio está conectado.</summary>
    private void UpdateServicePulse(bool connected)
    {
        try
        {
            if (!Accessibility.ReducedMotion.ShouldAnimate) connected = false;
            if (connected)
            {
                if (_servicePulse is not null) return;
                ServiceDot.RenderTransformOrigin = new Point(0.5, 0.5);
                var transform = new CompositeTransform();
                ServiceDot.RenderTransform = transform;
                var board = new Storyboard { RepeatBehavior = RepeatBehavior.Forever, AutoReverse = true };
                var scaleX = new DoubleAnimation { From = 1.0, To = 1.35, Duration = TimeSpan.FromSeconds(1.1) };
                var scaleY = new DoubleAnimation { From = 1.0, To = 1.35, Duration = TimeSpan.FromSeconds(1.1) };
                var fade = new DoubleAnimation { From = 1.0, To = 0.65, Duration = TimeSpan.FromSeconds(1.1) };
                Storyboard.SetTarget(scaleX, transform);
                Storyboard.SetTargetProperty(scaleX, "ScaleX");
                Storyboard.SetTarget(scaleY, transform);
                Storyboard.SetTargetProperty(scaleY, "ScaleY");
                Storyboard.SetTarget(fade, ServiceDot);
                Storyboard.SetTargetProperty(fade, "Opacity");
                board.Children.Add(scaleX);
                board.Children.Add(scaleY);
                board.Children.Add(fade);
                _servicePulse = board;
                board.Begin();
            }
            else if (_servicePulse is not null)
            {
                _servicePulse.Stop();
                _servicePulse = null;
                ServiceDot.RenderTransform = null;
                ServiceDot.Opacity = 1;
            }
        }
        catch { }
    }

    private static bool IsSignificantPendingReboot(SystemContext? ctx) =>
        ctx?.PendingReboot == true && ctx.PendingRebootReasons.Any(r =>
            r.Contains("Windows Update", StringComparison.OrdinalIgnoreCase) ||
            r.Contains("Component Based Servicing", StringComparison.OrdinalIgnoreCase));

    /// <summary>
    /// Botones de caption transparentes sobre Mica, con foreground según tema.
    /// Sin esto, al extender el contenido los botones quedan con fondo sólido legacy.
    /// </summary>
    private void UpdateCaptionButtonColors()
    {
        try
        {
            if (!AppWindowTitleBar.IsCustomizationSupported()) return;
            var dark = (Content as FrameworkElement)?.ActualTheme != ElementTheme.Light;
            var fg = dark ? Colors.White : Colors.Black;
            var hoverBg = dark ? Windows.UI.Color.FromArgb(24, 255, 255, 255) : Windows.UI.Color.FromArgb(16, 0, 0, 0);
            var tb = AppWindow.TitleBar;
            tb.ButtonBackgroundColor = Colors.Transparent;
            tb.ButtonInactiveBackgroundColor = Colors.Transparent;
            tb.ButtonForegroundColor = fg;
            tb.ButtonHoverForegroundColor = fg;
            tb.ButtonPressedForegroundColor = fg;
            tb.ButtonInactiveForegroundColor = dark ? Colors.Gray : Colors.DarkGray;
            tb.ButtonHoverBackgroundColor = hoverBg;
            tb.ButtonPressedBackgroundColor = hoverBg;
        }
        catch { }
    }

    private void TrySetWindowIcon()
    {
        try
        {
            var iconPath = Path.Combine(AppContext.BaseDirectory, "Assets", "app-icon.ico");
            if (File.Exists(iconPath)) AppWindow.SetIcon(iconPath);
        }
        catch { }
    }

    /// <summary>
    /// Crea el icono de bandeja y suscribe Closing/minimizado.
    /// Toda la logica vive en TrayIconManager; aqui solo el cableado ventana.
    /// </summary>
    private void AttachTrayIcon()
    {
        try
        {
            _tray = new TrayIconManager();
            var iconPath = Path.Combine(AppContext.BaseDirectory, "Assets", "app-icon.ico");
            _tray.EnsureCreated(iconPath, "CA-O");
            SyncTrayMenu();
            _tray.OpenRequested += (_, _) => DispatcherQueue.TryEnqueue(RestoreFromTray);
            _tray.ExitRequested += (_, _) => DispatcherQueue.TryEnqueue(() =>
            {
                _allowClose = true;
                Close();
            });
            _tray.MinimizeToTrayChanged += (_, v) => { if (_uiState != null) _uiState.MinimizeToTray = v; };
            _tray.CloseToTrayChanged += (_, v) => { if (_uiState != null) _uiState.CloseToTray = v; };
            AppWindow.Closing += OnAppWindowClosing;
            WatchMinimizeToTray(WinRT.Interop.WindowNative.GetWindowHandle(this));
            Closed += (_, _) => _tray?.Dispose();
            if (_uiState != null)
                _uiState.PropertyChanged += (_, e) =>
                {
                    if (e.PropertyName is nameof(ViewModels.UiState.MinimizeToTray)
                        or nameof(ViewModels.UiState.CloseToTray))
                        DispatcherQueue.TryEnqueue(SyncTrayMenu);
                };
        }
        catch { _tray = null; }
    }

    /// <summary>X => bandeja cuando close_to_tray; salida real solo desde el menu del icono.</summary>
    private void OnAppWindowClosing(AppWindow sender, AppWindowClosingEventArgs args)
    {
        if (_allowClose) return;
        if (_uiState?.CloseToTray == true)
        {
            args.Cancel = true;
            DispatcherQueue.TryEnqueue(() =>
            {
                AppWindow.Hide();
                _tray?.Show();
                SyncTrayMenu();
            });
        }
    }

    // Minimizar => ocultar a bandeja mediante subclase Win32 de la ventana
    // (este SDK no expone OverlappedPresenter.StateChanged). El delegado vive
    // en campo para que el GC no lo libere mientras la ventana existe.
    private delegate nint TrayWndProc(nint hWnd, uint msg, nint wParam, nint lParam);
    private TrayWndProc? _traySubclass;
    private nint _prevWndProc;
    private bool _initialWindowRestorePending = true;

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern nint SetWindowLongPtr(nint hWnd, int nIndex, TrayWndProc newProc);

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern nint CallWindowProc(nint lpPrevWndFunc, nint hWnd, uint msg, nint wParam, nint lParam);

    private void WatchMinimizeToTray(nint hwnd)
    {
        try
        {
            _traySubclass = TrayWindowProc;
            _prevWndProc = SetWindowLongPtr(hwnd, -4 /* GWLP_WNDPROC */, _traySubclass);
        }
        catch { }
    }

    private nint TrayWindowProc(nint hWnd, uint msg, nint wParam, nint lParam)
    {
        const uint wmSysCommand = 0x0112;
        const nint scMinimize = 0xF020;
        if (msg == wmSysCommand && (wParam & 0xFFF0) == scMinimize && _uiState?.MinimizeToTray == true)
        {
            if (_initialWindowRestorePending)
            {
                DispatcherQueue.TryEnqueue(RestoreFromTray);
                return nint.Zero;
            }
            DispatcherQueue.TryEnqueue(() =>
            {
                AppWindow.Hide();
                _tray?.Show();
            });
            return nint.Zero;
        }
        return CallWindowProc(_prevWndProc, hWnd, msg, wParam, lParam);
    }

    /// <summary>Restaura la ventana desde la bandeja (doble clic, Abrir o segunda instancia).</summary>
    internal void RestoreFromTray()
    {
        try
        {
            if (AppWindow.Presenter is OverlappedPresenter overlapped
                && overlapped.State == OverlappedPresenterState.Minimized)
                overlapped.Restore();
            else
                AppWindow.Show();
            Activate();
            _tray?.Hide();
        }
        catch { try { Activate(); } catch { } }
        finally { _initialWindowRestorePending = false; }
    }

    private void SyncTrayMenu()
    {
        if (_uiState is null) return;
        _tray?.SyncMenu(_uiState.MinimizeToTray, _uiState.CloseToTray);
    }

    private async Task CheckForUpdatesAsync()
    {
        try
        {
            // Diferido: jamás compite con el pintado inicial ni con el análisis.
            await Task.Delay(TimeSpan.FromSeconds(20));
            using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(25));
            var release = await Helpers.AppUpdater.CheckAsync(cts.Token);
            if (release is null) return;
            var uiState = AppHost.Resolve<ViewModels.UiState>();
            uiState.LatestVersion = release.Tag;
            uiState.LatestAssetUrl = release.ZipUrl ?? string.Empty;
            uiState.UpdateAvailable = true;
        }
        catch { }
    }

    private async Task ProbeServiceAsync()
    {
        var uiState = AppHost.Resolve<ViewModels.UiState>();
        var pipe = AppHost.Resolve<PrivilegedPipeClient>();
        try
        {
            // Nota arquitectura: la UI no spawnea procesos (regla
            // ArchitectureDependencyTests). El auto-arranque tras reinicio
            // (sc start) vive en SettingsPage (allowlist) y en el instalador.
            // Aquí solo ping con un reintento para servicios en arranque lento.
            using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(10));
            var resp = await pipe.PingAsync(cts.Token);
            if (resp is not { Accepted: true })
            {
                try { await Task.Delay(1200, cts.Token); } catch { }
                try { resp = await pipe.PingAsync(cts.Token); } catch { }
            }
            // Pipe inalcanzable (servicio detenido/no instalado) devuelve
            // rejection CAO-IPC-007/008: "unavailable", no "rejected".
            uiState.ServiceStatus = ServiceStatusMapper.FromPing(resp is { Accepted: true }, resp?.ErrorCode);
            uiState.ServiceCheckedUtc = DateTime.UtcNow;
            if (uiState.ServiceStatus == "connected")
            {
                try { uiState.ServiceVersion = await Helpers.ServiceVersionProbe.FetchAsync(pipe, cts.Token) ?? string.Empty; }
                catch { }
            }
        }
        catch
        {
            uiState.ServiceStatus = "unavailable";
            uiState.ServiceCheckedUtc = DateTime.UtcNow;
        }
        DispatcherQueue.TryEnqueue(RefreshChrome);
    }

    private System.Collections.Generic.IEnumerable<NavigationViewItemBase> EnumerateItems()
    {
        foreach (var item in Nav.MenuItems.OfType<NavigationViewItemBase>())
        {
            yield return item;
        }
        foreach (var item in Nav.FooterMenuItems.OfType<NavigationViewItemBase>())
        {
            yield return item;
        }
    }

    /// <summary>Navega a Analizar y ejecuta allí el análisis completo.</summary>
    public async Task GoAnalyzeAndRunAsync()
    {
        SelectRoute("analyze");
        for (int i = 0; i < 20 && ContentFrame.Content is not Pages.AnalyzePage; i++)
            await Task.Delay(100);
        if (ContentFrame.Content is Pages.AnalyzePage page)
            await page.RunFullAnalysisAsync();
    }

    private void OnNavigationSelectionChanged(NavigationView sender, NavigationViewSelectionChangedEventArgs args)
    {
        if (args.SelectedItem is not NavigationViewItem item || item.Tag is not string tag)
        {
            return;
        }

        if (_selectingRoute)
        {
            // Navigation originated from SelectRoute (tour, startup, deep links): the page is
            // already being navigated, so do not navigate a second time.
            _tour?.OnFrameNavigated();
            return;
        }

        _tour?.OnUserNavigation(tag);

        // Puerta de entrada: sin primer análisis solo se puede estar en Panel o Analizar.
        if (!Tutorial.TourCoordinator.IsActive && NeedsInitialAnalysis() && tag is not ("analyze" or "dashboard"))
        {
            SelectRoute("analyze");
            _ = PromptInitialAnalysisAsync();
            return;
        }

        var pageType = Navigation.RouteTable.Resolve(tag);
        if (pageType is not null)
        {
            ContentFrame.Navigate(pageType);
        }
    }
}
