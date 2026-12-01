using System.Web;
using MauiApp1.Models;
using MauiApp1.Services;

namespace MauiApp1.Views;

public partial class DesignPage : ContentPage
{
    private bool _is3DMode;
    private bool _isWebViewReady;
    private bool _themeSubscribed;
    private int? _loadedProjectId;
    private string? _pendingBase64Plan;

    private bool _pickMode;
    private bool _enviando;
    private string _versionTexto = string.Empty;
    private string? _zonaNombre, _zonaTipo, _zonaX, _zonaY;
    private FileResult? _fotoSolicitud;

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

        SyncThemeAndRoleToJs();

        int? currentProjId = UserSession.ActiveProject?.Idproyecto;
        if (_loadedProjectId != currentProjId)
        {
            await CargarPlanoProyectoActivoAsync();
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

        if (string.Equals(notif.Tipo, "version_creada", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(notif.Tipo, "version_actual_cambiada", StringComparison.OrdinalIgnoreCase))
        {
            await CargarPlanoProyectoActivoAsync();
        }
    }

    private void OnAppThemeChanged(object? sender, AppThemeChangedEventArgs e)
    {
        MainThread.BeginInvokeOnMainThread(SyncThemeAndRoleToJs);
    }

    private void ActualizarEncabezadoCliente()
    {
        ClientTitleLabel.Text = UserSession.ActiveProject?.Nombre ?? "Sin proyecto";
        BtnClient3D.Source = _is3DMode ? "ic_client_2d.svg" : "ic_client_3d.svg";
        BtnClientSugerir.IsVisible = !_is3DMode;
        if (_is3DMode) CerrarPanelSolicitud();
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
        if (string.IsNullOrEmpty(e.Url) ||
            !e.Url.StartsWith("archie://", StringComparison.OrdinalIgnoreCase))
            return;

        e.Cancel = true;

        try
        {
            var uri = new Uri(e.Url);
            if (!uri.Host.Equals("zone", StringComparison.OrdinalIgnoreCase)) return;

            var q = HttpUtility.ParseQueryString(uri.Query);
            string? name = q["name"], type = q["type"], x = q["x"], y = q["y"];
            MainThread.BeginInvokeOnMainThread(() => AbrirPanelSolicitud(name, type, x, y));
        }
        catch { }
    }

    private async void OnWebViewNavigated(object? sender, WebNavigatedEventArgs e)
    {
        _isWebViewReady = true;
        SyncThemeAndRoleToJs();

        if (_pendingBase64Plan != null)
        {
            ViewerWebView.Eval($"if(window.loadDataBase64) window.loadDataBase64('{_pendingBase64Plan}');");
            _pendingBase64Plan = null;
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
        ViewerWebView.Eval("if(window.setReadOnly) window.setReadOnly(true);");
    }

    private async Task CargarPlanoProyectoActivoAsync()
    {
        int? projId = UserSession.ActiveProject?.Idproyecto;
        _loadedProjectId = projId;
        _ = ActualizarVersionClienteAsync();

        if (projId == null)
        {
            if (_isWebViewReady)
                ViewerWebView.Eval("if(window.clearCanvas) window.clearCanvas();");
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
        }
        catch { }
    }

    private async void OnBackClicked(object? sender, EventArgs e)
    {
        if (Navigation.NavigationStack.Count > 1)
        {
            await Navigation.PopAsync();
            return;
        }
        if (Navigation.ModalStack.Count > 0)
        {
            await Navigation.PopModalAsync();
            return;
        }
        if (Shell.Current != null)
            await Shell.Current.GoToAsync("//DashboardPage");
    }

    private void OnToggle3DClicked(object? sender, EventArgs e)
    {
        UiHelper.HapticClick();
        _is3DMode = !_is3DMode;
        ActualizarEncabezadoCliente();
        ViewerWebView.Eval($"if(window.switchCameraMode) window.switchCameraMode({_is3DMode.ToString().ToLowerInvariant()});");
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
            ViewerWebView.Eval($"if(window.loadDataBase64) window.loadDataBase64('{planBase64}');");
            _versionTexto = $" · v{versionNumber}";
            ActualizarSubtituloCliente();
            await AlertService.ShowAlertAsync("Versión Cargada", $"Se cargó la Versión {versionNumber} en el visor.", "OK");
        }
    }

    // ---- Desplegable de proyectos ----
    private async void OnProjectSelectorTapped(object? sender, EventArgs e)
    {
        if (ProjectDropdown.IsVisible)
        {
            CerrarDropdown();
            return;
        }

        UiHelper.HapticClick();

        var proyectos = new List<ProyectoDto>();
        try
        {
            proyectos.AddRange(await ApiService.GetProyectosByClienteAsync(UserSession.Idusuario));
        }
        catch { }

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

                var nombre = new Label
                {
                    Text = p.Nombre,
                    FontSize = 15,
                    FontAttributes = activo ? FontAttributes.Bold : FontAttributes.None,
                    LineBreakMode = LineBreakMode.TailTruncation,
                    MaxLines = 1,
                    VerticalOptions = LayoutOptions.Center
                };
                nombre.SetAppThemeColor(Label.TextColorProperty, Color.FromArgb("#1F2A44"), Color.FromArgb("#FFFFFF"));

                var punto = new BoxView
                {
                    WidthRequest = 8,
                    HeightRequest = 8,
                    CornerRadius = 4,
                    Color = Color.FromArgb("#3B5FB5"),
                    VerticalOptions = LayoutOptions.Center,
                    IsVisible = activo
                };

                var fila = new Grid
                {
                    ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto) },
                    Padding = new Thickness(12, 12),
                    ColumnSpacing = 10
                };
                fila.Add(nombre, 0, 0);
                fila.Add(punto, 1, 0);
                if (activo)
                    fila.SetAppThemeColor(VisualElement.BackgroundColorProperty, Color.FromArgb("#EEF2FD"), Color.FromArgb("#26304F"));

                var tap = new TapGestureRecognizer();
                var proyectoElegido = p;
                tap.Tapped += async (_, _) => await SeleccionarProyectoAsync(proyectoElegido);
                fila.GestureRecognizers.Add(tap);

                ProjectListHost.Children.Add(fila);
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

    // ---- Solicitud de cambio ----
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
        if (_isWebViewReady) ViewerWebView.Eval("if(window.setPickMode) window.setPickMode(true);");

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
            ViewerWebView.Eval("if(window.setPickMode) window.setPickMode(true);");
        }

        RequestZoneLabel.Text = _zonaNombre;
        MostrarPanelSolicitud();
    }

    private void MostrarPanelSolicitud()
    {
        CerrarDropdown();
        RequestPanel.IsVisible = true;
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
        BottomTabBar.IsVisible = true;

        if (_isWebViewReady) ViewerWebView.Eval("if(window.setPickMode) window.setPickMode(false);");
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
