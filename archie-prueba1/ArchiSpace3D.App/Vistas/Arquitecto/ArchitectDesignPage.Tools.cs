using ArchiSpace3D.Helpers;
using ArchiSpace3D.Models;
using ArchiSpace3D.Services;

namespace ArchiSpace3D.Views.Architect;

public partial class ArchitectDesignPage
{
    private void RefreshToggleButtonIcons()
    {
        bool isDark = UiHelper.IsDarkTheme();
        ImgBackDesign.Source = isDark ? "ic_back_white.svg" : "ic_back.svg";
        ProjectChevron.Source = isDark ? "ic_chevron_down_white.svg" : "ic_chevron_down.svg";

        BtnFitToScreen.Source = isDark ? "ic_cad_fit_white.svg" : "ic_cad_fit.svg";
        ImgPinsIcon.Source = isDark ? "ic_client_pin_white.svg" : "ic_client_pin.svg";
        BtnExportSnap.Source = isDark ? "ic_share_white.svg" : "ic_share.svg";

        Color railNeutral = isDark ? Color.FromArgb("#1C1C1E") : Color.FromArgb("#FFFFFF");

        BtnGridSnap.BackgroundColor = _isGridSnapEnabled ? Color.FromArgb("#007AFF") : Colors.Transparent;
        BtnGridSnap.Source = (_isGridSnapEnabled || isDark) ? "ic_cad_grid_white.svg" : "ic_cad_grid.svg";

        BtnOrto.BackgroundColor = _isOrthoEnabled ? Color.FromArgb("#34C759") : railNeutral;
        ImgOrto.Source = (_isOrthoEnabled || isDark) ? "ic_cad_ortho_white.svg" : "ic_cad_ortho.svg";

        ImgPerspective.Source = isDark ? "ic_cad_perspective_white.svg" : "ic_cad_perspective.svg";
        ImgTopView.Source = isDark ? "ic_cad_topview_white.svg" : "ic_cad_topview.svg";
        ImgLighting.Source = isDark ? "ic_cad_style_white.svg" : "ic_cad_style.svg";

        BtnAutoOrbit.BackgroundColor = _autoOrbitEnabled ? Color.FromArgb("#007AFF") : railNeutral;
        ImgAutoOrbit.Source = (_autoOrbitEnabled || isDark) ? "ic_cad_orbit_white.svg" : "ic_cad_orbit.svg";

        BtnCutaway.BackgroundColor = _cutawayEnabled ? Color.FromArgb("#FF9500") : railNeutral;
        ImgCutaway.Source = (_cutawayEnabled || isDark) ? "ic_cad_cutaway_white.svg" : "ic_cad_cutaway.svg";

        BtnArCamera3D.BackgroundColor = _arCameraEnabled ? Color.FromArgb("#007AFF") : railNeutral;
        ImgArCamera3D.Source = (_arCameraEnabled || isDark) ? "ic_camera_white.svg" : "ic_camera.svg";

        BtnVrWalk3D.BackgroundColor = _vrWalkEnabled ? Color.FromArgb("#5856D6") : railNeutral;
        ImgVrWalk3D.Source = (_vrWalkEnabled || isDark) ? "ic_eye_on_white.svg" : "ic_eye_on.svg";

        Color bottomBg = isDark ? Color.FromArgb("#3A3A3C") : Color.FromArgb("#F2F2F7");
        BtnUndo.Source = isDark ? "ic_cad_undo_white.svg" : "ic_cad_undo.svg";
        BtnUndo.BackgroundColor = bottomBg;
        BtnRedo.Source = isDark ? "ic_cad_redo_white.svg" : "ic_cad_redo.svg";
        BtnRedo.BackgroundColor = bottomBg;
        BtnCommentsBottom.Source = isDark ? "ic_comment_white.svg" : "ic_comment.svg";
        BtnCommentsBottom.BackgroundColor = bottomBg;
        BtnHistorial.BackgroundColor = bottomBg;
        BtnHistorial.TextColor = isDark ? Colors.White : Colors.Black;
    }

    // ====================== UTILIDADES TOP-LEFT ======================
    private void OnFitToScreenClicked(object? sender, EventArgs e)
    {
        UiHelper.HapticClick();
        ViewerWebView.EvalSafe("if(window.fitToScreen) window.fitToScreen();");
    }

    private void OnToggleGridSnapClicked(object? sender, EventArgs e)
    {
        UiHelper.HapticClick();
        _isGridSnapEnabled = !_isGridSnapEnabled;
        RefreshToggleButtonIcons();
        ViewerWebView.EvalSafe($"if(window.toggleGridSnap) window.toggleGridSnap({_isGridSnapEnabled.ToString().ToLowerInvariant()});");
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
        ViewerWebView.EvalSafe($"if(window.toggleSuggestionPins) window.toggleSuggestionPins({_showSuggestionPins.ToString().ToLowerInvariant()});");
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
    private void OnSet2DModeTapped(object? sender, EventArgs e) => SetCameraMode(false);
    private void OnSet3DModeTapped(object? sender, EventArgs e) => SetCameraMode(true);

    private void SetCameraMode(bool is3D)
    {
        if (_is3DMode == is3D) return;
        UiHelper.HapticClick();
        _is3DMode = is3D;
        ActualizarEncabezado();

        if (_is3DMode)
        {
            ContextTitle.Text = _vrWalkEnabled ? "Recorrido VR 1ª Persona" : "Maqueta 3D Arquitectónica";
            ContextDesc.Text = _vrWalkEnabled
                ? "Mueve el teléfono o desliza para mirar. Usa ▲▼ para recorrer los espacios."
                : "Orbita con 1 dedo, zoom con 2 dedos. Activa cámara AR o recorrido VR.";
        }
        else
        {
            _arCameraEnabled = false;
            _vrWalkEnabled = false;
            _isVrFullscreen = false;
            _vrGyroBridge?.Stop();
            ActualizarVisibilidadOverlays();
            RefreshToggleButtonIcons();
            Select2DTool(BtnModoLibre, "Dibujo Libre Inteligente",
                "Traza muros sobre la cuadrícula para rectificarlos automáticamente.", "freehand");
        }

        ViewerWebView.EvalSafe($"if(window.switchCameraMode) window.switchCameraMode({_is3DMode.ToString().ToLowerInvariant()});");
    }

    // ====================== CONTROLES 3D PRO ======================
    private void OnCameraPerspectiveClicked(object? sender, TappedEventArgs e)
    {
        UiHelper.HapticClick();
        ViewerWebView.EvalSafe("if(window.setCameraPreset) window.setCameraPreset('perspective');");
    }

    private void OnCameraTopClicked(object? sender, TappedEventArgs e)
    {
        UiHelper.HapticClick();
        ViewerWebView.EvalSafe("if(window.setCameraPreset) window.setCameraPreset('top');");
    }

    private void OnToggleAutoOrbitClicked(object? sender, TappedEventArgs e)
    {
        UiHelper.HapticClick();
        _autoOrbitEnabled = !_autoOrbitEnabled;
        RefreshToggleButtonIcons();
        ViewerWebView.EvalSafe($"if(window.toggleAutoOrbit) window.toggleAutoOrbit({_autoOrbitEnabled.ToString().ToLowerInvariant()});");
    }

    private void OnToggleCutawayClicked(object? sender, TappedEventArgs e)
    {
        UiHelper.HapticClick();
        _cutawayEnabled = !_cutawayEnabled;
        RefreshToggleButtonIcons();
        ViewerWebView.EvalSafe($"if(window.toggleCutaway) window.toggleCutaway({_cutawayEnabled.ToString().ToLowerInvariant()});");
    }

    private void OnCycleLightingClicked(object? sender, TappedEventArgs e)
    {
        UiHelper.HapticClick();
        ViewerWebView.EvalSafe("if(window.cycleLightingPreset) window.cycleLightingPreset();");
    }

    private void OnCycleMaterialClicked(object? sender, TappedEventArgs e)
    {
        UiHelper.HapticClick();
        ViewerWebView.EvalSafe("if(window.cycleMaterialStyle) window.cycleMaterialStyle();");
    }

    private async void OnToggleArCamera3DClicked(object? sender, TappedEventArgs e)
    {
        UiHelper.HapticClick();
        if (!_arCameraEnabled)
        {
            bool granted = await ArMeasureHelper.EnsureCameraPermissionAsync();
            if (!granted)
            {
                await AlertService.ShowAlertAsync("Permiso requerido", "Habilita el acceso a la cámara para proyectar el modelo 3D en AR.");
                return;
            }
        }

        _arCameraEnabled = !_arCameraEnabled;
        RefreshToggleButtonIcons();
        ContextTitle.Text = _arCameraEnabled ? "Vista Cámara AR 3D" : (_vrWalkEnabled ? "Recorrido VR 1ª Persona" : "Maqueta 3D Arquitectónica");
        ContextDesc.Text = _arCameraEnabled
            ? "Apunta tu cámara para superponer el diseño 3D en el entorno real."
            : "Orbita con 1 dedo, zoom con 2 dedos. Activa cámara AR o recorrido VR.";
        ViewerWebView.EvalSafe($"if(window.toggleArCameraMode) window.toggleArCameraMode({_arCameraEnabled.ToString().ToLowerInvariant()});");
    }

    private void OnToggleVrWalk3DClicked(object? sender, TappedEventArgs e)
    {
        UiHelper.HapticClick();
        _vrWalkEnabled = !_vrWalkEnabled;
        if (_vrWalkEnabled && _cutawayEnabled) _cutawayEnabled = false;
        if (!_vrWalkEnabled && _isVrFullscreen)
        {
            _isVrFullscreen = false;
            ActualizarVisibilidadOverlays();
        }
        RefreshToggleButtonIcons();
        _vrGyroBridge ??= new VrGyroBridge(ViewerWebView);
        if (_vrWalkEnabled) _vrGyroBridge.Start(); else _vrGyroBridge.Stop();
        ContextTitle.Text = _vrWalkEnabled ? "Recorrido VR 1ª Persona" : "Maqueta 3D Arquitectónica";
        ContextDesc.Text = _vrWalkEnabled
            ? "Mueve el teléfono o desliza para mirar. Usa ▲▼ para recorrer los espacios."
            : "Orbita con 1 dedo, zoom con 2 dedos. Activa cámara AR o recorrido VR.";
        ViewerWebView.EvalSafe($"if(window.toggleVrWalkMode) window.toggleVrWalkMode({_vrWalkEnabled.ToString().ToLowerInvariant()});");
    }

    // ====================== HERRAMIENTAS 2D PRO ======================
    private void UpdateActiveTool(Border activeBtn)
    {
        _activeToolButton = activeBtn;
        bool isDark = UiHelper.IsDarkTheme();
        var tools = new (Border btn, Image img, string lightIcon, string darkIcon)[]
        {
            (BtnModoMover, ImgModoMover, "ic_cad_move.svg", "ic_cad_move_white.svg"),
            (BtnModoLibre, ImgModoLibre, "ic_edit.svg", "ic_edit_white.svg"),
            (BtnModoMuros, ImgModoMuros, "ic_cad_wall.svg", "ic_cad_wall_white.svg"),
            (BtnModoRect, ImgModoRect, "ic_cad_rect.svg", "ic_cad_rect_white.svg"),
            (BtnCatalogo, ImgCatalogo, "ic_cad_catalog.svg", "ic_cad_catalog_white.svg"),
            (BtnRegla, ImgRegla, "ic_ruler.svg", "ic_ruler_white.svg"),
        };

        Color railNeutral = isDark ? Color.FromArgb("#1C1C1E") : Color.FromArgb("#FFFFFF");
        foreach (var (btn, img, lightIcon, darkIcon) in tools)
        {
            bool active = ReferenceEquals(btn, activeBtn);
            btn.BackgroundColor = active ? Color.FromArgb("#007AFF") : railNeutral;
            img.Source = (active || isDark) ? darkIcon : lightIcon;
        }
    }

    private void Select2DTool(Border btn, string title, string desc, string jsMode, bool hideMeasurePill = true)
    {
        UiHelper.HapticClick();
        if (hideMeasurePill) SaveMeasurePill.IsVisible = false;
        ContextTitle.Text = title;
        ContextDesc.Text = desc;
        UpdateActiveTool(btn);
        ViewerWebView.EvalSafe($"if(window.switchMode) window.switchMode('{jsMode}');");
    }

    private void OnModoMoverClicked(object? sender, TappedEventArgs e) =>
        Select2DTool(BtnModoMover, "Seleccionar, Mover y Editar",
            "Arrastra elementos, toca muros/muebles para editar o toca un pin de cliente.", "pan");

    private void OnModoLibreClicked(object? sender, TappedEventArgs e) =>
        Select2DTool(BtnModoLibre, "Dibujo Libre Inteligente",
            "Traza muros sobre la cuadrícula para rectificarlos automáticamente.", "freehand");

    private void OnModoMurosClicked(object? sender, TappedEventArgs e) =>
        Select2DTool(BtnModoMuros, "Muros de Precisión",
            "Toca inicio y fin para ingresar la longitud exacta y encadenar tramos.", "walls");

    private void OnModoRectClicked(object? sender, TappedEventArgs e) =>
        Select2DTool(BtnModoRect, "Habitación Rápida (4 Muros)",
            "Arrastra de esquina a esquina para generar una habitación cerrada con m².", "rect");

    private void OnModoReglaClicked(object? sender, TappedEventArgs e) =>
        Select2DTool(BtnRegla, "Regla de Medición 2D",
            "Toca dos puntos en el plano para medir y guardar la cota en el proyecto.", "measure", hideMeasurePill: false);

    private void OnToggleOrtoClicked(object? sender, TappedEventArgs e)
    {
        UiHelper.HapticClick();
        _isOrthoEnabled = !_isOrthoEnabled;
        RefreshToggleButtonIcons();
        ViewerWebView.EvalSafe($"if(window.toggleOrtho) window.toggleOrtho({_isOrthoEnabled.ToString().ToLowerInvariant()});");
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

    // ====================== CATÁLOGO, GLB 3D Y PLANTILLAS ======================
    private async void OnOpenCatalogClicked(object? sender, TappedEventArgs e)
    {
        UiHelper.HapticClick();
        RefreshGlbListUi();
        await UiHelper.OpenSheetAsync(CatalogBackdrop, CatalogSheetModal);
    }

    private void RefreshGlbListUi()
    {
        GlbModelsListHost.Children.Clear();
        if (_glbModels.Count == 0) return;

        bool isDark = UiHelper.IsDarkTheme();
        foreach (var gm in _glbModels)
        {
            var row = new Border
            {
                BackgroundColor = Color.FromArgb(isDark ? "#2C2C2E" : "#FFFFFF"),
                StrokeThickness = 0,
                Padding = new Thickness(12, 9),
                StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 11 }
            };
            var grid = new Grid
            {
                ColumnDefinitions =
                {
                    new ColumnDefinition(GridLength.Star),
                    new ColumnDefinition(GridLength.Auto),
                    new ColumnDefinition(GridLength.Auto),
                    new ColumnDefinition(GridLength.Auto)
                },
                ColumnSpacing = 6
            };
            var info = new VerticalStackLayout { Spacing = 1, VerticalOptions = LayoutOptions.Center };
            info.Add(new Label
            {
                Text = gm.Nombrearchivo,
                FontSize = 12.5,
                FontAttributes = FontAttributes.Bold,
                LineBreakMode = LineBreakMode.TailTruncation,
                TextColor = Color.FromArgb(isDark ? "#FFFFFF" : "#000000")
            });
            info.Add(new Label
            {
                Text = $"Rot {(gm.Rotaciony ?? 0m):0}° · Esc {(gm.Escalax ?? 1m):0.0}x",
                FontSize = 10.5,
                TextColor = Color.FromArgb("#8E8E93")
            });
            grid.Add(info, 0, 0);

            var btnRot = new Button { Text = "⟳ 45°", FontSize = 11, Padding = new Thickness(8, 0), HeightRequest = 28, CornerRadius = 9, BackgroundColor = Color.FromArgb("#1F007AFF"), TextColor = Color.FromArgb("#007AFF") };
            var modelRef = gm;
            btnRot.Clicked += async (_, _) => await AdjustGlbTransformAsync(modelRef, 45m, 0m);
            grid.Add(btnRot, 1, 0);

            var btnScale = new Button { Text = "+Esc", FontSize = 11, Padding = new Thickness(8, 0), HeightRequest = 28, CornerRadius = 9, BackgroundColor = Color.FromArgb("#1F34C759"), TextColor = Color.FromArgb("#34C759") };
            btnScale.Clicked += async (_, _) => await AdjustGlbTransformAsync(modelRef, 0m, 0.25m);
            grid.Add(btnScale, 2, 0);

            var btnDel = new Button { Text = "✕", FontSize = 11, Padding = new Thickness(8, 0), HeightRequest = 28, CornerRadius = 9, BackgroundColor = Color.FromArgb("#1FFF3B30"), TextColor = Color.FromArgb("#FF3B30") };
            btnDel.Clicked += async (_, _) => await DeleteGlbModelAsync(modelRef);
            grid.Add(btnDel, 3, 0);

            row.Content = grid;
            GlbModelsListHost.Children.Add(row);
        }
    }

    private async void OnAddBundledGlbTapped(object? sender, TappedEventArgs e)
    {
        if (e.Parameter is not string param || UserSession.ActiveProject == null) return;
        var parts = param.Split('|');
        string assetFile = parts[0];
        string label = parts.Length > 1 ? parts[1] : assetFile;
        await InsertGlbIntoVersionAsync(label, "glb", $"models/{assetFile}");
    }

    private async void OnPickExternalGlbClicked(object? sender, EventArgs e)
    {
        if (UserSession.ActiveProject == null)
        {
            await AlertService.ShowAlertAsync("Aviso", "Selecciona un proyecto primero.");
            return;
        }
        var (fileName, format, _, route) = await CadBridgeService.PickGlbFileAsync();
        if (string.IsNullOrEmpty(fileName) || string.IsNullOrEmpty(route)) return;
        await InsertGlbIntoVersionAsync(fileName, format ?? "glb", route);
    }

    private async Task InsertGlbIntoVersionAsync(string name, string format, string storageRoute)
    {
        if (UserSession.ActiveProject == null) return;
        if (_activeVersionId is not > 0)
        {
            await GuardarPlanoInternoAsync();
            var actual = await ApiService.GetVersionActualAsync(UserSession.ActiveProject.Idproyecto);
            _activeVersionId = actual?.Idversiondiseno;
        }

        if (_activeVersionId is not > 0)
        {
            await AlertService.ShowAlertAsync("Aviso", "Guarda primero una versión del plano para vincular modelos 3D.");
            return;
        }

        decimal offset = (_glbModels.Count % 3 - 1) * 1.1m;
        var req = new CrearModeloImportadoRequest
        {
            Idversiondiseno = _activeVersionId.Value,
            Nombrearchivo = name,
            Formato = (format ?? "glb").Trim().ToLowerInvariant().TrimStart('.'),
            Rutastorage = storageRoute,
            Posicionx = offset,
            Posiciony = 0m,
            Posicionz = 0m,
            Rotaciony = 0m,
            Escalax = 1.0m,
            Escalay = 1.0m,
            Escalaz = 1.0m
        };

        var (ok, msg, created) = await ApiService.CrearModeloImportadoAsync(req);
        if (!ok || created == null)
        {
            await AlertService.ShowAlertAsync("Error", "No se pudo registrar el modelo 3D: " + msg);
            return;
        }

        _glbModels.Add(created);
        string b64 = await CadBridgeService.BuildGlbPayloadBase64Async(_glbModels);
        ViewerWebView.EvalSafe($"if(window.setImportedGlbModelsBase64) window.setImportedGlbModelsBase64('{b64}');");
        RefreshGlbListUi();
        await UiHelper.CloseSheetAsync(CatalogBackdrop, CatalogSheetModal, 600);
        SetCameraMode(true);
        await UiHelper.ShowToastAsync(AppleToast, AppleToastMessage, $"Modelo 3D '{name}' insertado");
    }

    private async Task AdjustGlbTransformAsync(ModeloImportadoDto gm, decimal addRotY, decimal addScale)
    {
        decimal nextRot = ((gm.Rotaciony ?? 0m) + addRotY) % 360m;
        decimal nextScale = (gm.Escalax ?? 1m) + addScale;
        if (nextScale > 2.5m) nextScale = 0.75m;

        gm.Rotaciony = nextRot;
        gm.Escalax = nextScale;
        gm.Escalay = nextScale;
        gm.Escalaz = nextScale;

        await ApiService.ActualizarTransformModeloAsync(gm.Idmodeloimportado, new ActualizarTransformModeloRequest
        {
            Idmodeloimportado = gm.Idmodeloimportado,
            Idversiondiseno = gm.Idversiondiseno,
            Posicionx = gm.Posicionx ?? 0m,
            Posiciony = gm.Posiciony ?? 0m,
            Posicionz = gm.Posicionz ?? 0m,
            Rotacionx = gm.Rotacionx ?? 0m,
            Rotaciony = nextRot,
            Rotacionz = gm.Rotacionz ?? 0m,
            Escalax = nextScale,
            Escalay = nextScale,
            Escalaz = nextScale
        });

        string b64 = await CadBridgeService.BuildGlbPayloadBase64Async(_glbModels);
        ViewerWebView.EvalSafe($"if(window.setImportedGlbModelsBase64) window.setImportedGlbModelsBase64('{b64}');");
        RefreshGlbListUi();
    }

    private async Task DeleteGlbModelAsync(ModeloImportadoDto gm)
    {
        var (ok, _) = await ApiService.EliminarModeloImportadoAsync(gm.Idmodeloimportado);
        if (!ok) return;
        _glbModels.Remove(gm);
        string b64 = await CadBridgeService.BuildGlbPayloadBase64Async(_glbModels);
        ViewerWebView.EvalSafe($"if(window.setImportedGlbModelsBase64) window.setImportedGlbModelsBase64('{b64}');");
        RefreshGlbListUi();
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
        ViewerWebView.EvalSafe($"if(window.setModuleType) window.setModuleType('{type}');");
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

        ViewerWebView.EvalSafe($"if(window.loadTemplate) window.loadTemplate('{key}');");
    }

    private async void OnClearCanvasClicked(object? sender, EventArgs e)
    {
        await UiHelper.CloseSheetAsync(CatalogBackdrop, CatalogSheetModal, 600);
        bool confirm = await AlertService.ShowAlertAsync("Limpiar Lienzo", "¿Deseas borrar todos los trazos actuales de la pantalla?", "Limpiar", "Cancelar");
        if (!confirm) return;
        ViewerWebView.EvalSafe("if(window.clearCanvas) window.clearCanvas(true);");
    }
}
