using ArchiSpace3D.Models;
using ArchiSpace3D.Services;

namespace ArchiSpace3D.Views;

public partial class DesignPage
{
    private void OnClientSugerirClicked(object? sender, EventArgs e)
    {
        UiHelper.HapticClick();

        if (RequestPanel.IsVisible)
        {
            CerrarPanelSolicitud();
            return;
        }

        _zonaNombre = null; _zonaTipo = null; _zonaX = null; _zonaY = null;
        _pickMode = true;
        if (_isWebViewReady) ViewerWebView.EvalSafe("if(window.setPickMode) window.setPickMode(true);");

        RequestZoneLabel.Text = "Sin zona seleccionada";
        MostrarPanelSolicitud();
    }

    private void AbrirPanelSolicitud(string? nombre, string? tipo, string? x, string? y)
    {
        if (_is3DMode) return;
        UiHelper.HapticClick();

        _zonaNombre = string.IsNullOrWhiteSpace(nombre) ? "Zona del plano" : nombre;
        _zonaTipo = tipo;
        _zonaX = x;
        _zonaY = y;

        if (!_pickMode)
        {
            _pickMode = true;
            ViewerWebView.EvalSafe("if(window.setPickMode) window.setPickMode(true);");
        }

        RequestZoneLabel.Text = _zonaNombre;
        MostrarPanelSolicitud();
    }

    private void MostrarPanelSolicitud()
    {
        CerrarDropdown();
        RequestPanel.IsVisible = true;
        ClientFabs.IsVisible = false;
        BottomTabBar.IsVisible = false;
        ActualizarSubtituloCliente();
    }

    private void CerrarPanelSolicitud()
    {
        _pickMode = false;
        _zonaNombre = null; _zonaTipo = null; _zonaX = null; _zonaY = null;
        _fotoSolicitud = null;

        RequestEditor.Text = string.Empty;
        BtnRequestPhoto.SetAppThemeColor(VisualElement.BackgroundColorProperty, Color.FromArgb("#F0F2F7"), Color.FromArgb("#2C2C32"));
        RequestPanel.IsVisible = false;
        ClientFabs.IsVisible = true;
        BottomTabBar.IsVisible = true;

        if (_isWebViewReady) ViewerWebView.EvalSafe("if(window.setPickMode) window.setPickMode(false);");
        ActualizarSubtituloCliente();
    }

    private void OnRequestCloseClicked(object? sender, EventArgs e) => CerrarPanelSolicitud();

    private async void OnRequestPhotoClicked(object? sender, EventArgs e)
    {
        try
        {
            var fotos = await MediaPicker.Default.PickPhotosAsync(new MediaPickerOptions { Title = "Adjuntar referencia visual" });
            var foto = fotos?.FirstOrDefault();
            if (foto == null) return;
            _fotoSolicitud = foto;
            BtnRequestPhoto.BackgroundColor = Color.FromArgb("#D3E0FA");
        }
        catch (Exception ex)
        {
            await AlertService.ShowAlertAsync("Error", "No se pudo adjuntar la foto: " + ex.Message);
        }
    }

    private async void OnRequestSendClicked(object? sender, EventArgs e)
    {
        if (_enviando) return;

        string texto = RequestEditor.Text?.Trim() ?? string.Empty;
        if (texto.Length == 0)
        {
            await AlertService.ShowAlertAsync("Solicitud", "Describe el cambio que necesitas antes de enviar.");
            return;
        }

        if (UserSession.ActiveProject == null)
        {
            await AlertService.ShowAlertAsync("Proyecto Requerido", "Selecciona un proyecto para enviar la solicitud.");
            return;
        }

        _enviando = true;
        BtnRequestSend.IsEnabled = false;

        try
        {
            string zona = _zonaNombre ?? "General";
            string descripcion = (_zonaX != null && _zonaY != null)
                ? $"[{zona} · x:{_zonaX} m, y:{_zonaY} m] {texto}"
                : $"[{zona}] {texto}";

            string prefijo = $"[{zona}] ";
            int max = Math.Max(10, 50 - prefijo.Length);
            string resumen = texto.Length > max ? texto[..max] + "…" : texto;

            var request = new CrearSugerenciaRequest
            {
                Idproyecto = UserSession.ActiveProject.Idproyecto,
                Idusuario = UserSession.Idusuario,
                Titulo = prefijo + resumen,
                Descripcion = descripcion
            };

            var (ok, msg, creada) = await ApiService.CrearSugerenciaAsync(request);

            if (ok)
            {
                Helpers.UiListHelper.InvalidateDataCache();
                string mensajeExito = "El arquitecto recibirá tu solicitud.";
                if (_fotoSolicitud != null && creada != null && creada.Idsugerencia > 0)
                {
                    var (okFoto, msgFoto, _) = await ApiService.SubirImagenSugerenciaAsync(creada.Idsugerencia, _fotoSolicitud);
                    mensajeExito = okFoto
                        ? "El arquitecto recibirá tu solicitud junto con la foto de referencia."
                        : $"Solicitud enviada, pero la foto no pudo adjuntarse: {msgFoto}";
                }

                CerrarPanelSolicitud();
                await AlertService.ShowAlertAsync("Solicitud enviada", mensajeExito, "OK");
            }
            else
            {
                await AlertService.ShowAlertAsync("Error", "No se pudo enviar la solicitud: " + msg);
            }
        }
        catch (Exception ex)
        {
            await AlertService.ShowAlertAsync("Error", "Excepción al enviar: " + ex.Message);
        }
        finally
        {
            _enviando = false;
            BtnRequestSend.IsEnabled = true;
        }
    }
}
