using ArchiSpace3D.Models;
using ArchiSpace3D.Services;

namespace ArchiSpace3D.Views.Architect;

public partial class ArchitectDesignPage
{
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
        if (!_showSuggestionPins)
        {
            PinPopoverCard.IsVisible = false;
            ActualizarVisibilidadOverlays();
        }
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
}
