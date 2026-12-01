using System.Globalization;
using System.Web;
using MauiApp1.Models;
using MauiApp1.Services;

namespace MauiApp1.Views.Architect;

public partial class ArchitectDesignPage : ContentPage
{
    private bool _is3DMode;
    private bool _isOrthoEnabled;
    private bool _isGridSnapEnabled = true;
    private bool _showSuggestionPins = true;
    private bool _autoOrbitEnabled;
    private bool _cutawayEnabled;
    private bool _isWebViewReady;
    private bool _hasUnsavedChanges;
    private bool _themeSubscribed;
    private int? _loadedProjectId;
    private string? _pendingBase64Plan;
    private ImageButton? _activeToolButton;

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

        if (!_isWebViewReady)
        {
            await LoadLocalCadViewerAsync();
            return;
        }

        SyncThemeAndRoleToJs();

        int? currentProjId = UserSession.ActiveProject?.Idproyecto;
        if (_loadedProjectId != currentProjId)
        {
            await CargarPlanoProyectoActivoAsync();
        }
        else
        {
            await CargarPinesSugerenciasAsync();
        }
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        if (_themeSubscribed)
        {
            if (Application.Current != null)
                Application.Current.RequestedThemeChanged -= OnAppThemeChanged;
            SignalRService.NotificacionRecibida -= OnLiveSignalRNotificacion;
            _themeSubscribed = false;
        }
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

    private void RefreshToggleButtonIcons()
    {
        bool isDark = UiHelper.IsDarkTheme();
        BtnGridSnap.BackgroundColor = _isGridSnapEnabled ? Color.FromArgb("#007AFF") : Colors.Transparent;
        BtnGridSnap.Source = (_isGridSnapEnabled || isDark) ? "ic_cad_grid_white.svg" : "ic_cad_grid.svg";

        BtnOrto.BackgroundColor = _isOrthoEnabled ? Color.FromArgb("#34C759") : Colors.Transparent;
        BtnOrto.Source = (_isOrthoEnabled || isDark) ? "ic_cad_ortho_white.svg" : "ic_cad_ortho.svg";

        BtnAutoOrbit.BackgroundColor = _autoOrbitEnabled ? Color.FromArgb("#007AFF") : Colors.Transparent;
        BtnAutoOrbit.Source = (_autoOrbitEnabled || isDark) ? "ic_cad_orbit_white.svg" : "ic_cad_orbit.svg";

        BtnCutaway.BackgroundColor = _cutawayEnabled ? Color.FromArgb("#FF9500") : Colors.Transparent;
        BtnCutaway.Source = (_cutawayEnabled || isDark) ? "ic_cad_cutaway_white.svg" : "ic_cad_cutaway.svg";
    }

    private void ActualizarEncabezado()
    {
        ProjectTitleLabel.Text = UserSession.ActiveProject?.Nombre ?? "Seleccionar proyecto";

        string baseMode = _is3DMode ? "Vista 3D" : "Plano 2D";
        ModoLabel.Text = string.IsNullOrWhiteSpace(_telemetryText)
            ? $"{baseMode} · Estudio Pro"
            : $"{baseMode} · {_telemetryText}";

        Toolbar2D.IsVisible = !_is3DMode;
        Toolbar3D.IsVisible = _is3DMode;
        BtnUndo.IsVisible = !_is3DMode;
        BtnRedo.IsVisible = !_is3DMode;
        BtnGridSnap.IsVisible = !_is3DMode;
        PinsToggleContainer.IsVisible = !_is3DMode;
        if (_is3DMode)
        {
            PinPopoverCard.IsVisible = false;
            SaveMeasurePill.IsVisible = false;
        }

        bool isDark = UiHelper.IsDarkTheme();
        Color inactiveText = isDark ? Color.FromArgb("#AEAEB2") : Color.FromArgb("#6E6E73");

        Seg2D.BackgroundColor = !_is3DMode ? Color.FromArgb("#007AFF") : Colors.Transparent;
        Lbl2D.TextColor = !_is3DMode ? Colors.White : inactiveText;
        Seg3D.BackgroundColor = _is3DMode ? Color.FromArgb("#007AFF") : Colors.Transparent;
        Lbl3D.TextColor = _is3DMode ? Colors.White : inactiveText;
    }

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

    // ====================== PUENTE JS -> C# (TELEMETRÍA, PINES, REGLA) ======================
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
                    if (!string.IsNullOrWhiteSpace(imgUrl))
                    {
                        PinRefImage.Source = imgUrl;
                        PinImageContainer.IsVisible = true;
                    }
                    else
                    {
                        PinRefImage.Source = null;
                        PinImageContainer.IsVisible = false;
                    }
                    PinPopoverCard.IsVisible = true;
                });
            }
        }
        catch { }
    }

    private async void OnWebViewNavigated(object? sender, WebNavigatedEventArgs e)
    {
        _isWebViewReady = true;
        SyncThemeAndRoleToJs();
        UpdateActiveTool(_activeToolButton ?? BtnModoLibre);

        if (_pendingBase64Plan != null)
        {
            ViewerWebView.Eval($"if(window.loadDataBase64) window.loadDataBase64('{_pendingBase64Plan}');");
            _pendingBase64Plan = null;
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
        ViewerWebView.Eval($"if(window.setTheme) window.setTheme({UiHelper.IsDarkTheme().ToString().ToLowerInvariant()});");
        ViewerWebView.Eval("if(window.setReadOnly) window.setReadOnly(false);");
    }

    private async Task CargarPlanoProyectoActivoAsync()
    {
        int? projId = UserSession.ActiveProject?.Idproyecto;
        _loadedProjectId = projId;
        _hasUnsavedChanges = false;
        BtnGuardar.Text = "Guardar";
        PinPopoverCard.IsVisible = false;
        SaveMeasurePill.IsVisible = false;

        if (projId == null)
        {
            if (_isWebViewReady) ViewerWebView.Eval("if(window.clearCanvas) window.clearCanvas();");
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
                    ViewerWebView.Eval($"if(window.loadDataBase64) window.loadDataBase64('{b64}');");
                else
                    _pendingBase64Plan = b64;
            }
            else if (_isWebViewReady)
            {
                ViewerWebView.Eval("if(window.clearCanvas) window.clearCanvas();");
            }

            await CargarPinesSugerenciasAsync();
        }
        catch { }
    }

    private async Task CargarPinesSugerenciasAsync()
    {
        if (!_isWebViewReady || UserSession.ActiveProject == null) return;
        try
        {
            var sugs = await ApiService.GetSugerenciasByProyectoAsync(UserSession.ActiveProject.Idproyecto);
            string b64 = CadBridgeService.ExtractZonePinsBase64(sugs, out int count);
            ViewerWebView.Eval($"if(window.setSuggestionPinsBase64) window.setSuggestionPinsBase64('{b64}');");

            LblPinsCount.Text = count.ToString();
            PinsCountBadge.IsVisible = count > 0;
        }
        catch { }
    }

    private async Task<bool> ConfirmarCambiosSinGuardarAsync()
    {
        if (!_hasUnsavedChanges || UserSession.ActiveProject == null)
            return true;

        bool guardar = await AlertService.ShowAlertAsync(
            "Cambios sin guardar",
            "Tienes modificaciones pendientes en este plano. ¿Deseas guardarlas antes de continuar?",
            "Guardar", "Descartar");

        if (guardar)
            return await GuardarPlanoInternoAsync();

        _hasUnsavedChanges = false;
        return true;
    }

    // ====================== SELECTOR DE PROYECTO ======================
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
            bool isDark = UiHelper.IsDarkTheme();
            foreach (var p in proyectos)
            {
                bool activo = p.Idproyecto == UserSession.ActiveProject?.Idproyecto;
                var fila = new Grid
                {
                    ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto) },
                    Padding = new Thickness(12, 11),
                    BackgroundColor = activo ? Color.FromArgb(isDark ? "#260A84FF" : "#1A007AFF") : Colors.Transparent
                };
                fila.Add(new Label
                {
                    Text = p.Nombre,
                    FontSize = 14,
                    FontAttributes = activo ? FontAttributes.Bold : FontAttributes.None,
                    TextColor = Color.FromArgb(isDark ? "#FFFFFF" : "#000000"),
                    LineBreakMode = LineBreakMode.TailTruncation,
                    VerticalOptions = LayoutOptions.Center
                }, 0, 0);

                if (activo)
                    fila.Add(new BoxView { WidthRequest = 8, HeightRequest = 8, CornerRadius = 4, Color = Color.FromArgb("#007AFF"), VerticalOptions = LayoutOptions.Center }, 1, 0);

                var elegido = p;
                var tap = new TapGestureRecognizer();
                tap.Tapped += async (_, _) =>
                {
                    CerrarDropdown();
                    if (elegido.Idproyecto == UserSession.ActiveProject?.Idproyecto) return;
                    if (!await ConfirmarCambiosSinGuardarAsync()) return;

                    UserSession.ActiveProject = elegido;
                    ActualizarEncabezado();
                    await CargarPlanoProyectoActivoAsync();
                };
                fila.GestureRecognizers.Add(tap);
                ProjectDropdownList.Children.Add(fila);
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

    // ====================== UTILIDADES TOP-LEFT ======================
    private void OnFitToScreenClicked(object? sender, EventArgs e)
    {
        UiHelper.HapticClick();
        ViewerWebView.Eval("if(window.fitToScreen) window.fitToScreen();");
    }

    private void OnToggleGridSnapClicked(object? sender, EventArgs e)
    {
        UiHelper.HapticClick();
        _isGridSnapEnabled = !_isGridSnapEnabled;
        RefreshToggleButtonIcons();
        ViewerWebView.Eval($"if(window.toggleGridSnap) window.toggleGridSnap({_isGridSnapEnabled.ToString().ToLowerInvariant()});");
    }

    private void OnTogglePinsTapped(object? sender, TappedEventArgs e)
    {
        UiHelper.HapticClick();
        _showSuggestionPins = !_showSuggestionPins;
        BtnPinsToggleBg.BackgroundColor = _showSuggestionPins ? Color.FromArgb("#1FFF9500") : Colors.Transparent;
        if (!_showSuggestionPins) PinPopoverCard.IsVisible = false;
        ViewerWebView.Eval($"if(window.toggleSuggestionPins) window.toggleSuggestionPins({_showSuggestionPins.ToString().ToLowerInvariant()});");
    }

    private async void OnExportSnapshotClicked(object? sender, EventArgs e)
    {
        try
        {
            await CadBridgeService.SharePngSnapshotAsync(ViewerWebView, UserSession.ActiveProject?.Nombre, _is3DMode);
        }
        catch (Exception ex)
        {
            await AlertService.ShowAlertAsync("Error", "No se pudo exportar la captura: " + ex.Message);
        }
    }

    // ====================== MODO 2D / 3D ======================
    private void OnSet2DModeTapped(object? sender, TappedEventArgs e) => SetCameraMode(false);
    private void OnSet3DModeTapped(object? sender, TappedEventArgs e) => SetCameraMode(true);

    private void SetCameraMode(bool is3D)
    {
        if (_is3DMode == is3D) return;
        UiHelper.HapticClick();
        _is3DMode = is3D;
        ActualizarEncabezado();

        if (_is3DMode)
        {
            ContextTitle.Text = "Maqueta 3D Arquitectónica";
            ContextDesc.Text = "Orbita con 1 dedo, zoom con 2 dedos. Usa el rail para corte, luz y acabado.";
        }
        else
        {
            OnModoLibreClicked(null, EventArgs.Empty);
        }

        ViewerWebView.Eval($"if(window.switchCameraMode) window.switchCameraMode({_is3DMode.ToString().ToLowerInvariant()});");
    }

    // ====================== CONTROLES 3D PRO ======================
    private void OnCameraPerspectiveClicked(object? sender, EventArgs e)
    {
        UiHelper.HapticClick();
        ViewerWebView.Eval("if(window.setCameraPreset) window.setCameraPreset('perspective');");
    }

    private void OnCameraTopClicked(object? sender, EventArgs e)
    {
        UiHelper.HapticClick();
        ViewerWebView.Eval("if(window.setCameraPreset) window.setCameraPreset('top');");
    }

    private void OnToggleAutoOrbitClicked(object? sender, EventArgs e)
    {
        UiHelper.HapticClick();
        _autoOrbitEnabled = !_autoOrbitEnabled;
        RefreshToggleButtonIcons();
        ViewerWebView.Eval($"if(window.toggleAutoOrbit) window.toggleAutoOrbit({_autoOrbitEnabled.ToString().ToLowerInvariant()});");
    }

    private void OnToggleCutawayClicked(object? sender, EventArgs e)
    {
        UiHelper.HapticClick();
        _cutawayEnabled = !_cutawayEnabled;
        RefreshToggleButtonIcons();
        ViewerWebView.Eval($"if(window.toggleCutaway) window.toggleCutaway({_cutawayEnabled.ToString().ToLowerInvariant()});");
    }

    private void OnCycleLightingClicked(object? sender, EventArgs e)
    {
        UiHelper.HapticClick();
        ViewerWebView.Eval("if(window.cycleLightingPreset) window.cycleLightingPreset();");
    }

    private void OnCycleMaterialClicked(object? sender, EventArgs e)
    {
        UiHelper.HapticClick();
        ViewerWebView.Eval("if(window.cycleMaterialStyle) window.cycleMaterialStyle();");
    }

    // ====================== HERRAMIENTAS 2D PRO ======================
    private void UpdateActiveTool(ImageButton activeBtn)
    {
        _activeToolButton = activeBtn;
        bool isDark = UiHelper.IsDarkTheme();
        var tools = new (ImageButton btn, string lightIcon, string darkIcon)[]
        {
            (BtnModoMover, "ic_cad_move.svg", "ic_cad_move_white.svg"),
            (BtnModoLibre, "ic_edit.svg", "ic_edit_white.svg"),
            (BtnModoMuros, "ic_cad_wall.svg", "ic_cad_wall_white.svg"),
            (BtnModoRect, "ic_cad_rect.svg", "ic_cad_rect_white.svg"),
            (BtnCatalogo, "ic_cad_catalog.svg", "ic_cad_catalog_white.svg"),
            (BtnRegla, "ic_ruler.svg", "ic_ruler_white.svg"),
        };

        foreach (var (btn, lightIcon, darkIcon) in tools)
        {
            bool active = ReferenceEquals(btn, activeBtn);
            btn.BackgroundColor = active ? Color.FromArgb("#007AFF") : Colors.Transparent;
            btn.Source = (active || isDark) ? darkIcon : lightIcon;
        }
    }

    private void Select2DTool(ImageButton btn, string title, string desc, string jsMode, bool hideMeasurePill = true)
    {
        UiHelper.HapticClick();
        if (hideMeasurePill) SaveMeasurePill.IsVisible = false;
        ContextTitle.Text = title;
        ContextDesc.Text = desc;
        UpdateActiveTool(btn);
        ViewerWebView.Eval($"if(window.switchMode) window.switchMode('{jsMode}');");
    }

    private void OnModoMoverClicked(object? sender, EventArgs e) =>
        Select2DTool(BtnModoMover, "Seleccionar, Mover y Editar",
            "Arrastra elementos, toca muros/muebles para editar o toca un pin de cliente.", "pan");

    private void OnModoLibreClicked(object? sender, EventArgs e) =>
        Select2DTool(BtnModoLibre, "Dibujo Libre Inteligente",
            "Traza muros sobre la cuadrícula para rectificarlos automáticamente.", "freehand");

    private void OnModoMurosClicked(object? sender, EventArgs e) =>
        Select2DTool(BtnModoMuros, "Muros de Precisión",
            "Toca inicio y fin para ingresar la longitud exacta y encadenar tramos.", "walls");

    private void OnModoRectClicked(object? sender, EventArgs e) =>
        Select2DTool(BtnModoRect, "Habitación Rápida (4 Muros)",
            "Arrastra de esquina a esquina para generar una habitación cerrada con m².", "rect");

    private void OnModoReglaClicked(object? sender, EventArgs e) =>
        Select2DTool(BtnRegla, "Regla de Medición 2D",
            "Toca dos puntos en el plano para medir y guardar la cota en el proyecto.", "measure", hideMeasurePill: false);

    private void OnToggleOrtoClicked(object? sender, EventArgs e)
    {
        UiHelper.HapticClick();
        _isOrthoEnabled = !_isOrthoEnabled;
        RefreshToggleButtonIcons();
        ViewerWebView.Eval($"if(window.toggleOrtho) window.toggleOrtho({_isOrthoEnabled.ToString().ToLowerInvariant()});");
    }

    private async void OnSaveMeasuredDistanceTapped(object? sender, TappedEventArgs e)
    {
        if (UserSession.ActiveProject == null || _lastMeasuredMeters <= 0) return;

        var req = new CrearMedicionRequest
        {
            Idproyecto = UserSession.ActiveProject.Idproyecto,
            Distancia = _lastMeasuredMeters,
            Largo = _lastMeasuredMeters,
            Ancho = 1m,
            Alto = 1m,
            Veces = 1,
            Unidad = "m",
            Totalparcial = _lastMeasuredMeters,
            Etapa = "Plano CAD",
            Partida = "Cota 2D",
            Descripcion = $"Medición directa en plano ({_lastMeasuredMeters:0.00} m)",
            Puntoinicial = "{\"x\":0,\"y\":0,\"z\":0}",
            Puntofinal = "{\"x\":0,\"y\":0,\"z\":0}",
            Fechamedicion = DateTime.UtcNow
        };

        var (ok, msg) = await ApiService.GuardarMedicionAsync(req);
        if (ok)
        {
            SaveMeasurePill.IsVisible = false;
            await UiHelper.ShowToastAsync(AppleToast, AppleToastMessage, $"Medición {_lastMeasuredMeters:0.00} m guardada");
        }
        else
        {
            await AlertService.ShowAlertAsync("Error", $"No se pudo guardar la medición: {msg}");
        }
    }

    // ====================== CATÁLOGO Y PLANTILLAS ======================
    private async void OnOpenCatalogClicked(object? sender, EventArgs e)
    {
        UiHelper.HapticClick();
        await UiHelper.OpenSheetAsync(CatalogBackdrop, CatalogSheetModal);
    }

    private async void OnCloseCatalogTapped(object? sender, TappedEventArgs e) =>
        await UiHelper.CloseSheetAsync(CatalogBackdrop, CatalogSheetModal, 600);

    private async void OnCatalogItemTapped(object? sender, TappedEventArgs e)
    {
        if (e.Parameter is not string type) return;
        await UiHelper.CloseSheetAsync(CatalogBackdrop, CatalogSheetModal, 600);

        string nombre = type switch
        {
            "door" => "Puerta (toca un muro)",
            "window" => "Ventana (toca un muro)",
            "column" => "Columna estructural",
            "stairs" => "Escalera 2D/3D",
            "sofa" => "Sofá modular",
            "bed" => "Cama doble",
            "table" => "Mesa comedor",
            "kitchen" => "Mueble de cocina",
            "bath" => "Módulo de baño",
            _ => "Zona / Ambiente"
        };

        ContextTitle.Text = $"Colocar: {nombre}";
        ContextDesc.Text = "Toca cualquier punto del plano para insertar. Luego muévelo o rótalo en modo Seleccionar.";
        UpdateActiveTool(BtnCatalogo);
        ViewerWebView.Eval($"if(window.setModuleType) window.setModuleType('{type}');");
    }

    private async void OnTemplateTapped(object? sender, TappedEventArgs e)
    {
        if (e.Parameter is not string key) return;
        await UiHelper.CloseSheetAsync(CatalogBackdrop, CatalogSheetModal, 600);

        bool ok = await AlertService.ShowAlertAsync(
            "Cargar Plantilla Base",
            "Esto reemplazará el trazado actual en pantalla (puedes deshacer con Undo si cambias de opinión).",
            "Cargar", "Cancelar");
        if (!ok) return;

        ViewerWebView.Eval($"if(window.loadTemplate) window.loadTemplate('{key}');");
    }

    private async void OnClearCanvasClicked(object? sender, EventArgs e)
    {
        await UiHelper.CloseSheetAsync(CatalogBackdrop, CatalogSheetModal, 600);
        bool confirm = await AlertService.ShowAlertAsync("Limpiar Lienzo", "¿Deseas borrar todos los trazos actuales de la pantalla?", "Limpiar", "Cancelar");
        if (!confirm) return;
        ViewerWebView.Eval("if(window.clearCanvas) window.clearCanvas();");
    }

    // ====================== ACCIONES DE PIN DE SUGERENCIA ======================
    private void OnClosePinPopoverTapped(object? sender, TappedEventArgs e) =>
        PinPopoverCard.IsVisible = false;

    private async void OnApprovePinClicked(object? sender, EventArgs e) => await ActualizarEstadoPinAsync("Aprobada");
    private async void OnRejectPinClicked(object? sender, EventArgs e) => await ActualizarEstadoPinAsync("Rechazada");

    private async Task ActualizarEstadoPinAsync(string nuevoEstado)
    {
        if (_selectedPinSuggestionId <= 0) return;
        var (ok, msg) = await ApiService.ActualizarEstadoSugerenciaAsync(_selectedPinSuggestionId, nuevoEstado);
        if (ok)
        {
            PinPopoverCard.IsVisible = false;
            await CargarPinesSugerenciasAsync();
            await UiHelper.ShowToastAsync(AppleToast, AppleToastMessage, $"Sugerencia marcada como {nuevoEstado}");
        }
        else
        {
            await AlertService.ShowAlertAsync("Error", msg);
        }
    }

    // ====================== UNDO / REDO / DXF / HISTORIAL / GUARDAR ======================
    private void OnUndoClicked(object? sender, EventArgs e)
    {
        UiHelper.HapticClick();
        ViewerWebView.Eval("if(window.undoLastAction) window.undoLastAction();");
    }

    private void OnRedoClicked(object? sender, EventArgs e)
    {
        UiHelper.HapticClick();
        ViewerWebView.Eval("if(window.redoLastAction) window.redoLastAction();");
    }

    private async void OnImportarDXFClicked(object? sender, EventArgs e)
    {
        try
        {
            string? b64 = await CadBridgeService.PickDxfAsBase64Async();
            if (!string.IsNullOrEmpty(b64))
                ViewerWebView.Eval($"if(window.processDXFBase64) window.processDXFBase64('{b64}');");
        }
        catch (Exception ex)
        {
            await AlertService.ShowAlertAsync("Error", "No se pudo importar DXF: " + ex.Message);
        }
    }

    private async void OnOpenSugerenciasClicked(object? sender, EventArgs e)
    {
        if (UserSession.ActiveProject == null)
        {
            await AlertService.ShowAlertAsync("Aviso", "Selecciona un proyecto activo primero.");
            return;
        }
        PinPopoverCard.IsVisible = false;
        await Navigation.PushModalAsync(new SuggestionsPage(UserSession.ActiveProject.Idproyecto));
    }

    private async void OnHistorialClicked(object? sender, EventArgs e)
    {
        if (UserSession.ActiveProject == null)
        {
            await AlertService.ShowAlertAsync("Aviso", "Selecciona primero un proyecto activo.");
            return;
        }

        var (loaded, versionNumber, planBase64) = await CadBridgeService.SelectAndLoadVersionAsync(
            UserSession.ActiveProject.Idproyecto, markSelectedAsActive: true);

        if (loaded && !string.IsNullOrEmpty(planBase64))
        {
            ViewerWebView.Eval($"if(window.loadDataBase64) window.loadDataBase64('{planBase64}');");
            await UiHelper.ShowToastAsync(AppleToast, AppleToastMessage, $"Versión {versionNumber} cargada");
        }
    }

    private async void OnSavePlanClicked(object? sender, EventArgs e) => await GuardarPlanoInternoAsync();

    private async Task<bool> GuardarPlanoInternoAsync()
    {
        if (UserSession.ActiveProject == null)
        {
            await AlertService.ShowAlertAsync("Proyecto Requerido", "Selecciona un proyecto antes de guardar el plano.");
            return false;
        }

        BtnGuardar.IsEnabled = false;
        try
        {
            string? result = await ViewerWebView.EvaluateJavaScriptAsync("window.getExportData()");
            if (string.IsNullOrWhiteSpace(result) || result == "null")
            {
                await AlertService.ShowAlertAsync("Error", "No se pudieron obtener los trazos del plano.");
                return false;
            }

            string jsonData = CadBridgeService.UnwrapWebViewString(result);
            var (ok, msg, nextVersion) = await ApiService.GuardarPlanoProyectoAsync(UserSession.ActiveProject.Idproyecto, jsonData);

            if (ok)
            {
                _hasUnsavedChanges = false;
                BtnGuardar.Text = "Guardar";
                ViewerWebView.Eval("if(window.markSaved) window.markSaved();");
                await UiHelper.ShowToastAsync(AppleToast, AppleToastMessage, $"Versión {nextVersion} guardada");
                return true;
            }

            await AlertService.ShowAlertAsync("Error", "No se pudo guardar el plano: " + msg);
            return false;
        }
        catch (Exception ex)
        {
            await AlertService.ShowAlertAsync("Error", "Excepción al guardar: " + ex.Message);
            return false;
        }
        finally
        {
            BtnGuardar.IsEnabled = true;
        }
    }

    private async void OnBackClicked(object? sender, EventArgs e)
    {
        if (!await ConfirmarCambiosSinGuardarAsync()) return;
        await Shell.Current.GoToAsync("//ArchitectDashboardPage");
    }
}
