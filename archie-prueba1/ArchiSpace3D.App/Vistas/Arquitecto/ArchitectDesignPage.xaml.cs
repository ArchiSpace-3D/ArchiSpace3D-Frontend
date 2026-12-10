using System.Globalization;
using System.Web;
using ArchiSpace3D.Helpers;
using ArchiSpace3D.Models;
using ArchiSpace3D.Services;

namespace ArchiSpace3D.Views.Architect;

public partial class ArchitectDesignPage : ContentPage
{
    private bool _is3DMode;
    private bool _isOrthoEnabled;
    private bool _isGridSnapEnabled = true;
    private bool _showSuggestionPins = true;
    private bool _autoOrbitEnabled;
    private bool _cutawayEnabled;
    private bool _arCameraEnabled;
    private bool _vrWalkEnabled;
    private bool _isWebViewReady;
    private bool _hasUnsavedChanges;
    private bool _themeSubscribed;
    private bool _isHtmlDialogOpen;
    private bool _isVrFullscreen;
    private int? _loadedProjectId;
    private int? _activeVersionId;
    private List<ModeloImportadoDto> _glbModels = new();
    private string? _pendingBase64Plan;
    private string? _pendingBase64GlbModels;
    private Border? _activeToolButton;
    private VrGyroBridge? _vrGyroBridge;

    private string _telemetryText = string.Empty;
    private decimal _lastMeasuredMeters;
    private int _selectedPinSuggestionId;

    public ArchitectDesignPage()
    {
        InitializeComponent();
        _activeToolButton = BtnModoLibre;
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

        ActualizarEncabezado();
        RefreshToggleButtonIcons();
        UpdateActiveTool(_activeToolButton ?? BtnModoLibre);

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
        else if ((DateTime.UtcNow - _lastPinsSyncUtc).TotalSeconds > 15)
            await CargarPinesSugerenciasAsync();
    }

    private DateTime _lastPinsSyncUtc = DateTime.MinValue;
    private bool? _lastSentThemeDark;

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        _arCameraEnabled = false;
        _vrWalkEnabled = false;
        _isVrFullscreen = false;
        _vrGyroBridge?.Stop();
        RefreshToggleButtonIcons();
        ActualizarVisibilidadOverlays();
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
        if (CatalogSheetModal.IsVisible)
        {
            _ = UiHelper.CloseSheetAsync(CatalogBackdrop, CatalogSheetModal, 600);
            return true;
        }
        if (ProjectDropdown.IsVisible)
        {
            CerrarDropdown();
            return true;
        }
        if (PinPopoverCard.IsVisible)
        {
            PinPopoverCard.IsVisible = false;
            ActualizarVisibilidadOverlays();
            return true;
        }

        MainThread.BeginInvokeOnMainThread(async () =>
        {
            if (!await ConfirmarCambiosSinGuardarAsync()) return;
            if (Shell.Current != null)
                await Shell.Current.GoToAsync("//ArchitectDashboardPage");
        });
        return true;
    }

    private async void OnLiveSignalRNotificacion(NotificacionDto notif)
    {
        if (UserSession.ActiveProject == null || notif.Idproyecto != UserSession.ActiveProject.Idproyecto)
            return;

        if (string.Equals(notif.Tipo, "nueva_sugerencia", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(notif.Tipo, "estado_sugerencia", StringComparison.OrdinalIgnoreCase))
        {
            await CargarPinesSugerenciasAsync();
            await UiHelper.ShowToastAsync(AppleToast, AppleToastMessage, notif.Mensaje);
        }
    }

    private void OnAppThemeChanged(object? sender, AppThemeChangedEventArgs e)
    {
        MainThread.BeginInvokeOnMainThread(() =>
        {
            ActualizarEncabezado();
            RefreshToggleButtonIcons();
            UpdateActiveTool(_activeToolButton ?? BtnModoLibre);
            SyncThemeAndRoleToJs();
        });
    }

    private void ActualizarEncabezado()
    {
        ProjectTitleLabel.Text = UserSession.ActiveProject?.Nombre ?? "Seleccionar proyecto";

        string baseMode = _is3DMode ? "Vista 3D" : "Plano 2D";
        ModoLabel.Text = string.IsNullOrWhiteSpace(_telemetryText)
            ? $"{baseMode} · Estudio Pro"
            : $"{baseMode} · {_telemetryText}";

        if (_is3DMode)
        {
            PinPopoverCard.IsVisible = false;
            SaveMeasurePill.IsVisible = false;
        }
        ActualizarVisibilidadOverlays();

        bool isDark = UiHelper.IsDarkTheme();
        Color inactiveText = isDark ? Color.FromArgb("#AEAEB2") : Color.FromArgb("#6E6E73");
        Color inactiveSegBg = isDark ? Color.FromArgb("#2C2C2E") : Color.FromArgb("#E5E5EA");
        Color activeSegBg = Color.FromArgb("#007AFF");

        SegTrack.BackgroundColor = inactiveSegBg;
        Pill2D.IsVisible = !_is3DMode;
        Pill3D.IsVisible = _is3DMode;
        LblSeg2D.TextColor = !_is3DMode ? Colors.White : inactiveText;
        LblSeg3D.TextColor = _is3DMode ? Colors.White : inactiveText;
    }

    private void ActualizarVisibilidadOverlays()
    {
        bool pinAbierto = PinPopoverCard.IsVisible;
        bool fs = _isVrFullscreen && _is3DMode;
        TopLeftTools.IsVisible = !_isHtmlDialogOpen && !fs;
        BottomInspector.IsVisible = !_isHtmlDialogOpen && !fs;
        ArchBottomDock.IsVisible = !fs;
        Toolbar2D.IsVisible = !_is3DMode && !_isHtmlDialogOpen && !pinAbierto;
        Toolbar3D.IsVisible = _is3DMode && !_isHtmlDialogOpen && !fs;
        BtnUndo.IsVisible = !_is3DMode;
        BtnRedo.IsVisible = !_is3DMode;
        BtnGridSnap.IsVisible = !_is3DMode;
        PinsToggleContainer.IsVisible = !_is3DMode;
    }

    // ====================== WEBVIEW & PUENTE JS -> C# ======================
    private async Task LoadLocalCadViewerAsync()
    {
        try
        {
            ViewerWebView.Source = await CadBridgeService.LoadCadEditorSourceAsync();
        }
        catch (Exception ex)
        {
            await AlertService.ShowAlertAsync("Error", "No se pudo iniciar el editor CAD: " + ex.Message);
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
            var q = HttpUtility.ParseQueryString(uri.Query);

            if (uri.Host.Equals("stats", StringComparison.OrdinalIgnoreCase))
            {
                string area = q["area"] ?? "0.0";
                string walls = q["walls"] ?? "0";
                string rooms = q["rooms"] ?? "0";
                bool dirty = q["dirty"] == "1";

                MainThread.BeginInvokeOnMainThread(() =>
                {
                    _hasUnsavedChanges = dirty;
                    _telemetryText = $"{area} m² · {walls} muros · {rooms} zonas";
                    BtnGuardar.Text = dirty ? "Guardar *" : "Guardar";
                    ActualizarEncabezado();
                });
            }
            else if (uri.Host.Equals("measure", StringComparison.OrdinalIgnoreCase))
            {
                if (decimal.TryParse(q["dist"], NumberStyles.Any, CultureInfo.InvariantCulture, out var dist) && dist > 0)
                {
                    _lastMeasuredMeters = dist;
                    MainThread.BeginInvokeOnMainThread(() =>
                    {
                        LblSaveMeasurePill.Text = $"Guardar {dist.ToString("0.00", CultureInfo.InvariantCulture)} m";
                        SaveMeasurePill.IsVisible = true;
                    });
                }
            }
            else if (uri.Host.Equals("pin", StringComparison.OrdinalIgnoreCase))
            {
                int.TryParse(q["id"], out int idSug);
                string zona = q["zona"] ?? "Zona del plano";
                string texto = q["texto"] ?? string.Empty;
                string estado = q["estado"] ?? "En revisión";
                string imgUrl = q["img"] ?? string.Empty;

                MainThread.BeginInvokeOnMainThread(() =>
                {
                    _selectedPinSuggestionId = idSug;
                    PinZoneBadge.Text = zona;
                    PinStatusLabel.Text = string.IsNullOrWhiteSpace(estado) ? "En revisión" : estado;
                    PinTextLabel.Text = texto;
                    PinRefImage.Source = string.IsNullOrWhiteSpace(imgUrl) ? null : imgUrl;
                    PinImageContainer.IsVisible = !string.IsNullOrWhiteSpace(imgUrl);
                    PinPopoverCard.IsVisible = true;
                    ActualizarVisibilidadOverlays();
                });
            }
            else if (uri.Host.Equals("dialog", StringComparison.OrdinalIgnoreCase))
            {
                bool open = q["open"] == "1";
                MainThread.BeginInvokeOnMainThread(() =>
                {
                    _isHtmlDialogOpen = open;
                    if (open) PinPopoverCard.IsVisible = false;
                    ActualizarVisibilidadOverlays();
                });
            }
            else if (uri.Host.Equals("vrfs", StringComparison.OrdinalIgnoreCase))
            {
                bool on = q["on"] == "1";
                MainThread.BeginInvokeOnMainThread(() =>
                {
                    _isVrFullscreen = on;
                    if (on) PinPopoverCard.IsVisible = false;
                    ActualizarVisibilidadOverlays();
                });
            }
            else if (uri.Host.Equals("ready", StringComparison.OrdinalIgnoreCase))
            {
                MainThread.BeginInvokeOnMainThread(async () => await MarkWebViewReadyAndLoadAsync());
            }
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
        UpdateActiveTool(_activeToolButton ?? BtnModoLibre);

        if (_pendingBase64Plan != null)
        {
            ViewerWebView.EvalSafe($"if(window.loadDataBase64) window.loadDataBase64('{_pendingBase64Plan}');");
            _pendingBase64Plan = null;
            if (_pendingBase64GlbModels != null)
            {
                ViewerWebView.EvalSafe($"if(window.setImportedGlbModelsBase64) window.setImportedGlbModelsBase64('{_pendingBase64GlbModels}');");
                _pendingBase64GlbModels = null;
            }
            await CargarPinesSugerenciasAsync();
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
        ViewerWebView.EvalSafe("if(window.setReadOnly) window.setReadOnly(false);");
    }

    // ====================== CARGA DE PLANO Y SELECTOR DE PROYECTO ======================
    private async Task CargarPlanoProyectoActivoAsync()
    {
        int? projId = UserSession.ActiveProject?.Idproyecto;
        _loadedProjectId = projId;
        _hasUnsavedChanges = false;
        _isHtmlDialogOpen = false;
        BtnGuardar.Text = "Guardar";
        PinPopoverCard.IsVisible = false;
        SaveMeasurePill.IsVisible = false;
        ActualizarVisibilidadOverlays();

        if (projId == null)
        {
            if (_isWebViewReady) ViewerWebView.EvalSafe("if(window.clearCanvas) window.clearCanvas();");
            PinsCountBadge.IsVisible = false;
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

            await CargarPinesSugerenciasAsync();
            await CargarModelosGlbActivosAsync(projId.Value);
        }
        catch { }
    }

    private async Task CargarModelosGlbActivosAsync(int projId)
    {
        try
        {
            var actual = await ApiService.GetVersionActualAsync(projId);
            _activeVersionId = actual?.Idversiondiseno;
            if (_activeVersionId is > 0)
            {
                _glbModels = await ApiService.GetModelosImportadosByVersionAsync(_activeVersionId.Value);
                string glbB64 = await CadBridgeService.BuildGlbPayloadBase64Async(_glbModels);
                if (_isWebViewReady)
                    ViewerWebView.EvalSafe($"if(window.setImportedGlbModelsBase64) window.setImportedGlbModelsBase64('{glbB64}');");
                else
                    _pendingBase64GlbModels = glbB64;
                RefreshGlbListUi();
            }
            else
            {
                _glbModels = new List<ModeloImportadoDto>();
                RefreshGlbListUi();
            }
        }
        catch { }
    }

    private async Task CargarPinesSugerenciasAsync()
    {
        if (!_isWebViewReady || UserSession.ActiveProject == null) return;
        try
        {
            var sugs = await ApiService.GetSugerenciasByProyectoAsync(UserSession.ActiveProject.Idproyecto);
            _lastPinsSyncUtc = DateTime.UtcNow;
            string b64 = CadBridgeService.ExtractZonePinsBase64(sugs, out int count);
            ViewerWebView.EvalSafe($"if(window.setSuggestionPinsBase64) window.setSuggestionPinsBase64('{b64}');");

            LblPinsCount.Text = count.ToString();
            PinsCountBadge.IsVisible = count > 0;
        }
        catch { }
    }

    private async void OnToggleProjectDropdown(object? sender, EventArgs e)
    {
        if (ProjectDropdown.IsVisible) { CerrarDropdown(); return; }

        var proyectos = await ApiService.GetProyectosByArquitectoAsync(UserSession.Idusuario);
        ProjectDropdownList.Children.Clear();

        if (proyectos.Count == 0)
        {
            ProjectDropdownList.Children.Add(new Label
            {
                Text = "Crea tu primer proyecto desde Estudio",
                FontSize = 13,
                Padding = new Thickness(12, 10),
                TextColor = Color.FromArgb("#8E8E93")
            });
        }
        else
        {
            foreach (var p in proyectos)
            {
                bool activo = p.Idproyecto == UserSession.ActiveProject?.Idproyecto;
                ProjectDropdownList.Children.Add(UiCardFactory.CreateProjectDropdownRow(p, activo, "#007AFF", async elegido =>
                {
                    CerrarDropdown();
                    if (elegido.Idproyecto == UserSession.ActiveProject?.Idproyecto) return;
                    if (!await ConfirmarCambiosSinGuardarAsync()) return;

                    UserSession.ActiveProject = elegido;
                    ActualizarEncabezado();
                    await CargarPlanoProyectoActivoAsync();
                }));
            }
        }

        ProjectDropdown.IsVisible = true;
        PickerBackdrop.IsVisible = true;
        ProjectChevron.Rotation = 180;
    }

    private void OnCloseProjectDropdown(object? sender, EventArgs e) => CerrarDropdown();

    private void CerrarDropdown()
    {
        ProjectDropdown.IsVisible = false;
        PickerBackdrop.IsVisible = false;
        ProjectChevron.Rotation = 0;
    }
}
