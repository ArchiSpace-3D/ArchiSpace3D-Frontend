using System.Web;
using ArchiSpace3D.Helpers;
using ArchiSpace3D.Models;
using ArchiSpace3D.Services;

namespace ArchiSpace3D.Views;

public partial class DesignPage : ContentPage
{
    private bool _is3DMode;
    private bool _arCameraEnabled;
    private bool _vrWalkEnabled;
    private bool _isVrFullscreen;
    private bool _isWebViewReady;
    private bool _themeSubscribed;
    private int? _loadedProjectId;
    private string? _pendingBase64Plan;
    private string? _pendingBase64GlbModels;

    private bool _pickMode;
    private bool _enviando;
    private string _versionTexto = string.Empty;
    private string? _zonaNombre, _zonaTipo, _zonaX, _zonaY;
    private FileResult? _fotoSolicitud;
    private VrGyroBridge? _vrGyroBridge;

    public DesignPage()
    {
        InitializeComponent();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        if (!_themeSubscribed)
        {
            if (Application.Current != null)
                Application.Current.RequestedThemeChanged += OnAppThemeChanged;
            SignalRService.NotificacionRecibida += OnLiveSignalRNotificacion;
            _themeSubscribed = true;
        }

        ActualizarEncabezadoCliente();

        if (!_isWebViewReady)
        {
            await LoadLocalCadViewerAsync();
            return;
        }

        ViewerWebView.EvalSafe("if(window.setPageActive) window.setPageActive(true);");
        SyncThemeAndRoleToJs();

        int? currentProjId = UserSession.ActiveProject?.Idproyecto;
        if (_loadedProjectId != currentProjId)
            await CargarPlanoProyectoActivoAsync();
    }

    private bool? _lastSentThemeDark;

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        _arCameraEnabled = false;
        _vrWalkEnabled = false;
        _isVrFullscreen = false;
        _vrGyroBridge?.Stop();
        ClientTopBar.IsVisible = true;
        ClientFabs.IsVisible = true;
        BottomTabBar.IsVisible = true;
        ActualizarEncabezadoCliente();
        ViewerWebView.EvalSafe("if(window.setPageActive) window.setPageActive(false);");
        if (_themeSubscribed)
        {
            if (Application.Current != null)
                Application.Current.RequestedThemeChanged -= OnAppThemeChanged;
            SignalRService.NotificacionRecibida -= OnLiveSignalRNotificacion;
            _themeSubscribed = false;
        }
    }

    protected override bool OnBackButtonPressed()
    {
        if (ProjectDropdown.IsVisible)
        {
            CerrarDropdown();
            return true;
        }
        if (RequestPanel.IsVisible)
        {
            CerrarPanelSolicitud();
            return true;
        }

        MainThread.BeginInvokeOnMainThread(async () =>
        {
            if (Navigation.NavigationStack.Count > 1) { await Navigation.PopAsync(); return; }
            if (Navigation.ModalStack.Count > 0) { await Navigation.PopModalAsync(); return; }
            if (Shell.Current != null) await Shell.Current.GoToAsync("//DashboardPage");
        });
        return true;
    }

    private async void OnLiveSignalRNotificacion(NotificacionDto notif)
    {
        if (UserSession.ActiveProject == null || notif.Idproyecto != UserSession.ActiveProject.Idproyecto)
            return;

        if (string.Equals(notif.Tipo, "version_creada", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(notif.Tipo, "version_actual_cambiada", StringComparison.OrdinalIgnoreCase))
        {
            await CargarPlanoProyectoActivoAsync();
        }
    }

    private void OnAppThemeChanged(object? sender, AppThemeChangedEventArgs e) =>
        MainThread.BeginInvokeOnMainThread(SyncThemeAndRoleToJs);

    private void ActualizarEncabezadoCliente()
    {
        bool isDark = UiHelper.IsDarkTheme();
        ClientTitleLabel.Text = UserSession.ActiveProject?.Nombre ?? "Sin proyecto";
        BtnClient3D.Source = _is3DMode ? "ic_client_2d.svg" : "ic_client_3d.svg";
        BtnClientSugerir.IsVisible = !_is3DMode;
        BtnClientArCam.IsVisible = _is3DMode;
        BtnClientVrWalk.IsVisible = _is3DMode;

        Color neutralFab = isDark ? Color.FromArgb("#26304F") : Color.FromArgb("#E6ECFB");
        BtnClientArCam.BackgroundColor = _arCameraEnabled ? Color.FromArgb("#007AFF") : neutralFab;
        BtnClientArCam.Source = (_arCameraEnabled || isDark) ? "ic_camera_white.svg" : "ic_camera.svg";
        BtnClientVrWalk.BackgroundColor = _vrWalkEnabled ? Color.FromArgb("#5856D6") : neutralFab;
        BtnClientVrWalk.Source = (_vrWalkEnabled || isDark) ? "ic_eye_on_white.svg" : "ic_eye_on.svg";

        if (_is3DMode) CerrarPanelSolicitud();
        else { _arCameraEnabled = false; _vrWalkEnabled = false; _isVrFullscreen = false; }
        bool fs = _isVrFullscreen && _vrWalkEnabled && _is3DMode;
        ClientTopBar.IsVisible = !fs;
        ClientFabs.IsVisible = !fs;
        ClientFabs.VerticalOptions = (_vrWalkEnabled && _is3DMode) ? LayoutOptions.Center : LayoutOptions.End;
        BottomTabBar.IsVisible = !fs;
        ActualizarSubtituloCliente();
    }

    private async Task LoadLocalCadViewerAsync()
    {
        try
        {
            ViewerWebView.Source = await CadBridgeService.LoadCadEditorSourceAsync();
        }
        catch (Exception ex)
        {
            await AlertService.ShowAlertAsync("Error", "No se pudo iniciar el visor de planos: " + ex.Message);
        }
    }

    private void OnWebViewNavigating(object? sender, WebNavigatingEventArgs e)
    {
        if (string.IsNullOrEmpty(e.Url) || !e.Url.StartsWith("archie://", StringComparison.OrdinalIgnoreCase))
            return;

        e.Cancel = true;

        try
        {
            var uri = new Uri(e.Url);
            if (uri.Host.Equals("ready", StringComparison.OrdinalIgnoreCase))
            {
                MainThread.BeginInvokeOnMainThread(async () => await MarkWebViewReadyAndLoadAsync());
                return;
            }
            if (uri.Host.Equals("vrfs", StringComparison.OrdinalIgnoreCase))
            {
                bool on = HttpUtility.ParseQueryString(uri.Query)["on"] == "1";
                MainThread.BeginInvokeOnMainThread(() =>
                {
                    _isVrFullscreen = on;
                    ActualizarEncabezadoCliente();
                });
                return;
            }
            if (!uri.Host.Equals("zone", StringComparison.OrdinalIgnoreCase)) return;

            var q = HttpUtility.ParseQueryString(uri.Query);
            string? name = q["name"], type = q["type"], x = q["x"], y = q["y"];
            MainThread.BeginInvokeOnMainThread(() => AbrirPanelSolicitud(name, type, x, y));
        }
        catch { }
    }

    private async void OnWebViewNavigated(object? sender, WebNavigatedEventArgs e)
    {
        await MarkWebViewReadyAndLoadAsync();
    }

    private async Task MarkWebViewReadyAndLoadAsync()
    {
        if (_isWebViewReady) return;
        _isWebViewReady = true;
        _lastSentThemeDark = null;
        SyncThemeAndRoleToJs();

        if (_pendingBase64Plan != null)
        {
            ViewerWebView.EvalSafe($"if(window.loadDataBase64) window.loadDataBase64('{_pendingBase64Plan}');");
            _pendingBase64Plan = null;
            if (_pendingBase64GlbModels != null)
            {
                ViewerWebView.EvalSafe($"if(window.setImportedGlbModelsBase64) window.setImportedGlbModelsBase64('{_pendingBase64GlbModels}');");
                _pendingBase64GlbModels = null;
            }
        }
        else
        {
            await CargarPlanoProyectoActivoAsync();
        }
    }

    private void SyncThemeAndRoleToJs()
    {
        if (!_isWebViewReady) return;
        bool isDark = UiHelper.IsDarkTheme();
        if (_lastSentThemeDark == isDark) return;
        _lastSentThemeDark = isDark;
        ViewerWebView.EvalSafe($"if(window.setTheme) window.setTheme({isDark.ToString().ToLowerInvariant()});");
        ViewerWebView.EvalSafe("if(window.setReadOnly) window.setReadOnly(true);");
    }

    private async Task CargarPlanoProyectoActivoAsync()
    {
        int? projId = UserSession.ActiveProject?.Idproyecto;
        _loadedProjectId = projId;
        _ = ActualizarVersionClienteAsync();

        if (projId == null)
        {
            if (_isWebViewReady) ViewerWebView.EvalSafe("if(window.clearCanvas) window.clearCanvas();");
            return;
        }

        try
        {
            string? planJson = await ApiService.ObtenerPlanoProyectoAsync(projId.Value);

            if (ApiService.EsJsonPlanoValido(planJson))
            {
                string b64 = CadBridgeService.ToUtf8Base64(planJson!);
                if (_isWebViewReady)
                    ViewerWebView.EvalSafe($"if(window.loadDataBase64) window.loadDataBase64('{b64}');");
                else
                    _pendingBase64Plan = b64;
            }
            else if (_isWebViewReady)
            {
                ViewerWebView.EvalSafe("if(window.clearCanvas) window.clearCanvas();");
            }

            var actual = await ApiService.GetVersionActualAsync(projId.Value);
            if (actual != null)
            {
                var glbs = await ApiService.GetModelosImportadosByVersionAsync(actual.Idversiondiseno);
                string glbB64 = await CadBridgeService.BuildGlbPayloadBase64Async(glbs);
                if (_isWebViewReady)
                    ViewerWebView.EvalSafe($"if(window.setImportedGlbModelsBase64) window.setImportedGlbModelsBase64('{glbB64}');");
                else
                    _pendingBase64GlbModels = glbB64;
            }
        }
        catch { }
    }

    private async void OnBackClicked(object? sender, EventArgs e)
    {
        if (Navigation.NavigationStack.Count > 1) { await Navigation.PopAsync(); return; }
        if (Navigation.ModalStack.Count > 0) { await Navigation.PopModalAsync(); return; }
        if (Shell.Current != null) await Shell.Current.GoToAsync("//DashboardPage");
    }

    private void OnToggle3DClicked(object? sender, EventArgs e)
    {
        UiHelper.HapticClick();
        _is3DMode = !_is3DMode;
        if (!_is3DMode)
        {
            _arCameraEnabled = false;
            _vrWalkEnabled = false;
            _isVrFullscreen = false;
            _vrGyroBridge?.Stop();
            BottomTabBar.IsVisible = true;
        }
        ActualizarEncabezadoCliente();
        ViewerWebView.EvalSafe($"if(window.switchCameraMode) window.switchCameraMode({_is3DMode.ToString().ToLowerInvariant()});");
    }

    private async void OnClientArCamClicked(object? sender, EventArgs e)
    {
        UiHelper.HapticClick();
        if (!_arCameraEnabled)
        {
            bool granted = await ArMeasureHelper.EnsureCameraPermissionAsync();
            if (!granted)
            {
                await AlertService.ShowAlertAsync("Permiso requerido", "Activa el permiso de cámara para ver el diseño 3D en AR.");
                return;
            }
        }
        _arCameraEnabled = !_arCameraEnabled;
        ActualizarEncabezadoCliente();
        ViewerWebView.EvalSafe($"if(window.toggleArCameraMode) window.toggleArCameraMode({_arCameraEnabled.ToString().ToLowerInvariant()});");
    }

    private void OnClientVrWalkClicked(object? sender, EventArgs e)
    {
        UiHelper.HapticClick();
        _vrWalkEnabled = !_vrWalkEnabled;
        if (!_vrWalkEnabled)
        {
            _isVrFullscreen = false;
            BottomTabBar.IsVisible = true;
        }
        ActualizarEncabezadoCliente();
        _vrGyroBridge ??= new VrGyroBridge(ViewerWebView);
        if (_vrWalkEnabled) _vrGyroBridge.Start(); else _vrGyroBridge.Stop();
        ViewerWebView.EvalSafe($"if(window.toggleVrWalkMode) window.toggleVrWalkMode({_vrWalkEnabled.ToString().ToLowerInvariant()});");
    }

    private void ActualizarSubtituloCliente()
    {
        ClientSubtitleLabel.Text = _pickMode
            ? "Toca una zona del plano"
            : "Solo lectura" + _versionTexto;
    }

    private async Task ActualizarVersionClienteAsync()
    {
        _versionTexto = string.Empty;
        try
        {
            if (UserSession.ActiveProject != null)
            {
                var versiones = await ApiService.GetVersionesByProyectoAsync(UserSession.ActiveProject.Idproyecto);
                if (versiones.Count > 0)
                {
                    var actual = versiones.FirstOrDefault(v => v.Esactual == true)
                                 ?? versiones.OrderByDescending(v => v.Numeroversion).First();
                    _versionTexto = $" · v{actual.Numeroversion}";
                }
            }
        }
        catch { }
        ActualizarSubtituloCliente();
    }

    private async void OnClientSubtitleTapped(object? sender, EventArgs e)
    {
        if (_pickMode) return;
        await AbrirHistorialVersionesAsync();
    }

    private async Task AbrirHistorialVersionesAsync()
    {
        if (UserSession.ActiveProject == null)
        {
            await AlertService.ShowAlertAsync("Aviso", "Selecciona primero un proyecto activo desde Inicio.");
            return;
        }

        var (loaded, versionNumber, planBase64) = await CadBridgeService.SelectAndLoadVersionAsync(
            UserSession.ActiveProject.Idproyecto, markSelectedAsActive: false);

        if (loaded && !string.IsNullOrEmpty(planBase64))
        {
            ViewerWebView.EvalSafe($"if(window.loadDataBase64) window.loadDataBase64('{planBase64}');");
            _versionTexto = $" · v{versionNumber}";
            ActualizarSubtituloCliente();
            await AlertService.ShowAlertAsync("Versión Cargada", $"Se cargó la Versión {versionNumber} en el visor.", "OK");
        }
    }

    // ====================== DESPLEGABLE DE PROYECTOS ======================
    private async void OnProjectSelectorTapped(object? sender, EventArgs e)
    {
        if (ProjectDropdown.IsVisible) { CerrarDropdown(); return; }

        UiHelper.HapticClick();

        var proyectos = new List<ProyectoDto>();
        try { proyectos.AddRange(await ApiService.GetProyectosByClienteAsync(UserSession.Idusuario)); } catch { }

        if (UserSession.ActiveProject is ProyectoDto activoActual &&
            !proyectos.Any(p => p.Idproyecto == activoActual.Idproyecto))
        {
            proyectos.Insert(0, activoActual);
        }

        ProjectListHost.Children.Clear();

        if (proyectos.Count == 0)
        {
            var vacio = new Label { Text = "No tienes proyectos vinculados", FontSize = 13, Padding = new Thickness(12, 10) };
            vacio.SetAppThemeColor(Label.TextColorProperty, Color.FromArgb("#5B6478"), Color.FromArgb("#94A3B8"));
            ProjectListHost.Children.Add(vacio);
        }
        else
        {
            foreach (var p in proyectos)
            {
                bool activo = p.Idproyecto == UserSession.ActiveProject?.Idproyecto;
                ProjectListHost.Children.Add(UiCardFactory.CreateProjectDropdownRow(p, activo, "#3B5FB5", SeleccionarProyectoAsync));
            }
        }

        ProjectDropdown.IsVisible = true;
        ClientBackdrop.IsVisible = true;
        ClientChevron.Rotation = 180;
    }

    private async Task SeleccionarProyectoAsync(ProyectoDto proyecto)
    {
        CerrarDropdown();
        CerrarPanelSolicitud();

        UserSession.ActiveProject = proyecto;
        ClientTitleLabel.Text = proyecto.Nombre;
        await CargarPlanoProyectoActivoAsync();
    }

    private void CerrarDropdown()
    {
        ProjectDropdown.IsVisible = false;
        ClientBackdrop.IsVisible = false;
        ClientChevron.Rotation = 0;
    }

    private void OnDropdownBackdropTapped(object? sender, EventArgs e) => CerrarDropdown();
}
