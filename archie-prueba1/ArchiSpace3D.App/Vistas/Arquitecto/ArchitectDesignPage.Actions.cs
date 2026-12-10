using ArchiSpace3D.Services;

namespace ArchiSpace3D.Views.Architect;

public partial class ArchitectDesignPage
{
    // ====================== ACCIONES DE PIN DE SUGERENCIA ======================
    private void OnClosePinPopoverTapped(object? sender, TappedEventArgs e)
    {
        PinPopoverCard.IsVisible = false;
        ActualizarVisibilidadOverlays();
    }

    private async void OnApprovePinClicked(object? sender, EventArgs e) => await ActualizarEstadoPinAsync("Aprobada");
    private async void OnRejectPinClicked(object? sender, EventArgs e) => await ActualizarEstadoPinAsync("Rechazada");

    private async Task ActualizarEstadoPinAsync(string nuevoEstado)
    {
        if (_selectedPinSuggestionId <= 0) return;
        var (ok, msg) = await ApiService.ActualizarEstadoSugerenciaAsync(_selectedPinSuggestionId, nuevoEstado);
        if (ok)
        {
            PinPopoverCard.IsVisible = false;
            ActualizarVisibilidadOverlays();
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
        ViewerWebView.EvalSafe("if(window.undoLastAction) window.undoLastAction();");
    }

    private void OnRedoClicked(object? sender, EventArgs e)
    {
        UiHelper.HapticClick();
        ViewerWebView.EvalSafe("if(window.redoLastAction) window.redoLastAction();");
    }

    private async void OnImportarDXFClicked(object? sender, TappedEventArgs e)
    {
        try
        {
            string? b64 = await CadBridgeService.PickDxfAsBase64Async();
            if (!string.IsNullOrEmpty(b64))
                ViewerWebView.EvalSafe($"if(window.processDXFBase64) window.processDXFBase64('{b64}');");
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
        ActualizarVisibilidadOverlays();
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
            ViewerWebView.EvalSafe($"if(window.loadDataBase64) window.loadDataBase64('{planBase64}');");
            await UiHelper.ShowToastAsync(AppleToast, AppleToastMessage, $"Versión {versionNumber} cargada");
        }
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
                Helpers.UiListHelper.InvalidateDataCache();
                _hasUnsavedChanges = false;
                BtnGuardar.Text = "Guardar";
                ViewerWebView.EvalSafe("if(window.markSaved) window.markSaved();");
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
        if (Shell.Current != null)
            await Shell.Current.GoToAsync("//ArchitectDashboardPage");
    }
}
