using System.Collections.ObjectModel;
using System.Globalization;
using MauiApp1.Models;
using MauiApp1.Services;

namespace MauiApp1.Views.Architect;

public partial class ArchitectDashboardPage : ContentPage
{
    private readonly List<ProyectoDto> _todosProyectos = new();
    private readonly ObservableCollection<ProyectoDto> _proyectosFiltrados = new();
    private string _filtroEstado = "Todos";
    private string _textoBusqueda = string.Empty;
    private FileResult? _imagenProyectoSeleccionada;
    private FileResult? _imagenEditProyectoSeleccionada;
    private bool _subscribedEvents;
    private bool _usedSummaryEndpoint;

    public ArchitectDashboardPage()
    {
        InitializeComponent();
        ProjectsCollectionView.ItemsSource = _proyectosFiltrados;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        if (!_subscribedEvents)
        {
            SignalRService.NotificacionRecibida += OnNotificacionTiempoReal;
            if (Application.Current != null)
                Application.Current.RequestedThemeChanged += OnAppThemeChanged;
            _subscribedEvents = true;
        }

        string saludo = string.IsNullOrWhiteSpace(UserSession.Nombre)
            ? "ESTUDIO ARQUITECTÓNICO"
            : $"ESTUDIO DE {UserSession.Nombre.ToUpperInvariant()}";
        LblStudioEyebrow.Text = saludo;

        ActualizarEstiloSegmentos();
        await CargarEstudioAsync();

        await Task.WhenAll(
            MainScroll.FadeToAsync(1, 380, Easing.CubicOut),
            MainScroll.TranslateToAsync(0, 0, 380, Easing.CubicOut)
        );

        if (!_usedSummaryEndpoint)
            _ = CargarResumenesYMetricasAsync();
        _ = ConectarSalasSignalRAsync();
        await CargarBadgeNotificacionesAsync();
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        if (_subscribedEvents)
        {
            SignalRService.NotificacionRecibida -= OnNotificacionTiempoReal;
            if (Application.Current != null)
                Application.Current.RequestedThemeChanged -= OnAppThemeChanged;
            _subscribedEvents = false;
        }
    }

    private void OnAppThemeChanged(object? sender, AppThemeChangedEventArgs e)
    {
        MainThread.BeginInvokeOnMainThread(ActualizarEstiloSegmentos);
    }

    private async void OnStudioRefreshing(object? sender, EventArgs e)
    {
        try
        {
            await CargarEstudioAsync();
            if (!_usedSummaryEndpoint)
                await CargarResumenesYMetricasAsync();
            await CargarBadgeNotificacionesAsync();
        }
        finally
        {
            StudioRefreshView.IsRefreshing = false;
        }
    }

    private async void OnRetryLoadTapped(object? sender, TappedEventArgs e)
    {
        UiHelper.HapticClick();
        await CargarEstudioAsync();
        if (!_usedSummaryEndpoint)
            _ = CargarResumenesYMetricasAsync();
        _ = ConectarSalasSignalRAsync();
        await CargarBadgeNotificacionesAsync();
    }

    private async void OnNotificacionTiempoReal(NotificacionDto notif)
    {
        await CargarBadgeNotificacionesAsync();
        if (!string.IsNullOrWhiteSpace(notif.Mensaje))
            await ShowToastAsync(notif.Mensaje);
    }

    private Task ConectarSalasSignalRAsync() =>
        SignalRService.SyncUserProjectsAsync(_todosProyectos.Select(p => p.Idproyecto));

    // ====================== CARGA Y FILTRADO ======================
    private async Task CargarEstudioAsync()
    {
        var (ok, list, pendientes, usedSummary) = await StudioDataService.LoadProjectsFastAsync(architectStyle: true);
        _usedSummaryEndpoint = usedSummary;
        NetworkErrorBanner.IsVisible = !ok;

        if (!ok)
        {
            if (_todosProyectos.Count == 0)
            {
                ActualizarKpisBase();
                ActualizarSpotlight();
                AplicarFiltros();
            }
            return;
        }

        _todosProyectos.Clear();
        _todosProyectos.AddRange(list);

        if (UserSession.ActiveProject != null)
        {
            UserSession.ActiveProject = _todosProyectos.FirstOrDefault(p => p.Idproyecto == UserSession.ActiveProject.Idproyecto)
                                        ?? _todosProyectos.FirstOrDefault();
        }
        else
        {
            UserSession.ActiveProject = _todosProyectos.FirstOrDefault();
        }

        ActualizarKpisBase();
        if (usedSummary)
            LblKpiSugerencias.Text = pendientes.ToString();
        ActualizarSpotlight();
        AplicarFiltros();
    }

    private void ActualizarKpisBase()
    {
        int total = _todosProyectos.Count;
        int salas = _todosProyectos.Count(p => p.TieneSala);
        int clientesUnicos = _todosProyectos
            .Where(p => p.Idcliente.HasValue && p.Idcliente.Value > 0)
            .Select(p => p.Idcliente!.Value)
            .Distinct()
            .Count();

        LblKpiProyectos.Text = total.ToString();
        LblKpiProyectosSub.Text = total == 1 ? "1 proyecto activo" : $"{total} en portafolio";
        LblKpiSalas.Text = salas.ToString();
        LblKpiClientes.Text = clientesUnicos.ToString();
    }

    private void ActualizarSpotlight()
    {
        var proy = UserSession.ActiveProject;
        if (proy == null)
        {
            ActiveSpotlightCard.IsVisible = false;
            return;
        }

        ActiveSpotlightCard.IsVisible = true;
        SpotlightNombre.Text = proy.Nombre;
        SpotlightSubtitulo.Text = $"{proy.UbicacionTexto} · {proy.EstadoNormalizado} · {proy.PresupuestoFormateado}";
        SpotlightRoomCode.Text = proy.TieneSala ? proy.Codigosalaactiva! : "Activar sala";
    }

    private async Task CargarResumenesYMetricasAsync()
    {
        var snapshot = await StudioDataService.EnrichProjectsActivityAsync(_todosProyectos, architectSummaryStyle: true);
        MainThread.BeginInvokeOnMainThread(() => LblKpiSugerencias.Text = snapshot.SugerenciasPendientes.ToString());
    }

    private async Task CargarBadgeNotificacionesAsync()
    {
        try
        {
            var list = await ApiService.GetNotificacionesAsync();
            int unread = list.Count(n => n.Leida != true);
            NotificationCountBadge.Text = unread > 99 ? "99+" : unread.ToString();
            NotificationBadgeBorder.IsVisible = unread > 0;
        }
        catch { }
    }

    private void OnSearchTextChanged(object? sender, TextChangedEventArgs e)
    {
        _textoBusqueda = e.NewTextValue?.Trim().ToLowerInvariant() ?? string.Empty;
        AplicarFiltros();
    }

    private void OnFilterSegmentTapped(object? sender, TappedEventArgs e)
    {
        if (e.Parameter is not string estado) return;
        _filtroEstado = estado;
        UiHelper.HapticClick();
        ActualizarEstiloSegmentos();
        AplicarFiltros();
    }

    private void ActualizarEstiloSegmentos() =>
        UiHelper.UpdateSegmentedControl(
            _filtroEstado,
            (SegTodos, LblSegTodos, "Todos"),
            (SegProceso, LblSegProceso, "En Proceso"),
            (SegBorrador, LblSegBorrador, "Borrador"),
            (SegFinalizado, LblSegFinalizado, "Finalizado"));

    private void AplicarFiltros()
    {
        IEnumerable<ProyectoDto> q = _todosProyectos;

        if (!string.Equals(_filtroEstado, "Todos", StringComparison.OrdinalIgnoreCase))
        {
            q = q.Where(p => string.Equals(p.EstadoNormalizado, _filtroEstado, StringComparison.OrdinalIgnoreCase));
        }

        if (!string.IsNullOrEmpty(_textoBusqueda))
        {
            q = q.Where(p =>
                p.Nombre.ToLowerInvariant().Contains(_textoBusqueda) ||
                p.UbicacionTexto.ToLowerInvariant().Contains(_textoBusqueda) ||
                (p.Codigosalaactiva ?? "").ToLowerInvariant().Contains(_textoBusqueda));
        }

        var resultado = q.ToList();
        _proyectosFiltrados.Clear();
        foreach (var p in resultado) _proyectosFiltrados.Add(p);

        LblPortfolioCount.Text = resultado.Count == 1 ? "1 proyecto" : $"{resultado.Count} proyectos";
    }

    // ====================== NAVEGACIÓN Y SPOTLIGHT ======================
    private async void OnNotificationsClicked(object? sender, EventArgs e) =>
        await Navigation.PushModalAsync(new NotificationsPage());

    private async void OnGoToClientsTapped(object? sender, TappedEventArgs e) =>
        await Shell.Current.GoToAsync("//ArchitectClientsPage");

    private async void OnOpenActiveSuggestionsTapped(object? sender, TappedEventArgs e)
    {
        if (UserSession.ActiveProject == null)
        {
            await ShowToastAsync("Crea o selecciona un proyecto primero");
            return;
        }
        await Navigation.PushModalAsync(new SuggestionsPage(UserSession.ActiveProject.Idproyecto));
    }

    private async void OnCopyOrGenerateSpotlightCodeTapped(object? sender, TappedEventArgs e)
    {
        var proy = UserSession.ActiveProject;
        if (proy == null) return;

        if (proy.TieneSala)
        {
            await Clipboard.Default.SetTextAsync(proy.Codigosalaactiva!);
            await ShowToastAsync($"Código copiado: {proy.Codigosalaactiva}");
        }
        else
        {
            await GenerarYCopiarInvitacionAsync(proy);
        }
    }

    private async void OnProjectCardTapped(object? sender, TappedEventArgs e)
    {
        if (e.Parameter is not ProyectoDto proyecto) return;
        UserSession.ActiveProject = proyecto;
        ActualizarSpotlight();
        await OpenDetailsSheetAsync();
    }

    // ====================== DETALLE PROYECTO ======================
    private async Task OpenDetailsSheetAsync()
    {
        var proy = UserSession.ActiveProject;
        if (proy == null) return;

        SheetProjectName.Text = proy.Nombre;
        SheetProjectMeta.Text = $"{proy.PresupuestoFormateado} · {proy.EstadoNormalizado}";
        SheetProjectDesc.Text = string.IsNullOrWhiteSpace(proy.Descripcion) ? "Sin descripción registrada." : proy.Descripcion;
        SheetProjectUbicacion.Text = proy.UbicacionTexto;
        SheetProjectClient.Text = "Cargando...";

        await UiHelper.OpenSheetAsync(DetailsBackdrop, ProjectDetailsSheetModal);

        if (proy.Idcliente.HasValue && proy.Idcliente.Value > 0)
        {
            var cli = await ApiService.GetUsuarioByIdAsync(proy.Idcliente.Value);
            SheetProjectClient.Text = cli != null ? cli.NombreCompleto : "Sin asignar";
        }
        else
        {
            SheetProjectClient.Text = "Sin asignar";
        }
    }

    private async void OnCloseDetailsSheetTapped(object? sender, TappedEventArgs e) =>
        await UiHelper.CloseSheetAsync(DetailsBackdrop, ProjectDetailsSheetModal, 550);

    private async void OnEnterDesignClicked(object? sender, EventArgs e)
    {
        if (ProjectDetailsSheetModal.IsVisible)
            await UiHelper.CloseSheetAsync(DetailsBackdrop, ProjectDetailsSheetModal, 550);
        await Shell.Current.GoToAsync("//ArchitectDesignPage");
    }

    private async void OnVerEspaciosClicked(object? sender, EventArgs e)
    {
        if (UserSession.ActiveProject == null) return;
        if (ProjectDetailsSheetModal.IsVisible)
            await UiHelper.CloseSheetAsync(DetailsBackdrop, ProjectDetailsSheetModal, 550);
        await Navigation.PushModalAsync(new SpacesPage(UserSession.ActiveProject.Idproyecto));
    }

    private async void OnVerSugerenciasClicked(object? sender, EventArgs e)
    {
        if (UserSession.ActiveProject == null) return;
        if (ProjectDetailsSheetModal.IsVisible)
            await UiHelper.CloseSheetAsync(DetailsBackdrop, ProjectDetailsSheetModal, 550);
        await Navigation.PushModalAsync(new SuggestionsPage(UserSession.ActiveProject.Idproyecto));
    }

    private async void OnVerMedicionesClicked(object? sender, EventArgs e)
    {
        if (UserSession.ActiveProject == null) return;
        if (ProjectDetailsSheetModal.IsVisible)
            await UiHelper.CloseSheetAsync(DetailsBackdrop, ProjectDetailsSheetModal, 550);
        await Navigation.PushModalAsync(new MeasurementsPage(UserSession.ActiveProject.Idproyecto));
    }

    private async void OnGenerarInvitacionClicked(object? sender, EventArgs e)
    {
        if (UserSession.ActiveProject == null) return;
        await GenerarYCopiarInvitacionAsync(UserSession.ActiveProject);
    }

    private async Task GenerarYCopiarInvitacionAsync(ProyectoDto proy)
    {
        var (ok, codigoOError) = await StudioDataService.ActivarYCopiarSalaAsync(proy);
        if (!ok)
        {
            await AlertService.ShowAlertAsync("Error", $"No se pudo generar el código: {codigoOError}", "OK");
            return;
        }

        await CargarEstudioAsync();
        await AlertService.ShowAlertAsync(
            "Código de Invitación Listo",
            $"Copiado al portapapeles:\n\n{codigoOError}\n\nCompártelo con tu cliente para que vincule el proyecto.",
            "Listo");
    }

    // ====================== NUEVO PROYECTO ======================
    private async void OnOpenNewProjectSheetClicked(object? sender, EventArgs e)
    {
        _imagenProyectoSeleccionada = null;
        ImgPreviewProyecto.Source = null;
        ImgPreviewProyecto.IsVisible = false;
        ImgPlaceholderProyecto.IsVisible = true;
        LblNombreImagenProyecto.IsVisible = false;
        PickerEstadoProyecto.SelectedIndex = 0;

        await CargarClientesPickerAsync(PickerClienteProyecto, null, LblSinClientes);
        await UiHelper.OpenSheetAsync(NewProjectBackdrop, NewProjectSheetCard);
    }

    private async Task CargarClientesPickerAsync(Picker picker, int? idSeleccionado, Label? emptyLbl, bool incluirSinAsignar = false)
    {
        try
        {
            var usuarios = await ApiService.GetUsuariosAsync();
            var clientes = usuarios
                .Where(u => string.Equals(u.Rol, "Cliente", StringComparison.OrdinalIgnoreCase))
                .OrderBy(u => u.Nombre)
                .ToList();

            var opciones = new List<UsuarioDto>();
            if (incluirSinAsignar)
                opciones.Add(new UsuarioDto { Idusuario = 0, Nombre = "Sin", Apellido = "asignar" });
            opciones.AddRange(clientes);

            picker.ItemsSource = opciones;
            picker.IsEnabled = opciones.Count > 0;
            if (emptyLbl != null) emptyLbl.IsVisible = clientes.Count == 0;

            if (idSeleccionado.HasValue && idSeleccionado.Value > 0)
                picker.SelectedItem = opciones.FirstOrDefault(c => c.Idusuario == idSeleccionado.Value) ?? (incluirSinAsignar ? opciones[0] : null);
            else if (incluirSinAsignar && opciones.Count > 0)
                picker.SelectedItem = opciones[0];
        }
        catch
        {
            picker.ItemsSource = new List<UsuarioDto>();
        }
    }

    private async void OnSeleccionarImagenProyectoClicked(object? sender, TappedEventArgs e)
    {
        var resultado = await UiHelper.PickValidatedImageAsync("Selecciona la portada del proyecto");
        if (resultado == null) return;

        _imagenProyectoSeleccionada = resultado;
        var stream = await resultado.OpenReadAsync();
        ImgPreviewProyecto.Source = ImageSource.FromStream(() => stream);
        ImgPreviewProyecto.IsVisible = true;
        ImgPlaceholderProyecto.IsVisible = false;
        LblNombreImagenProyecto.Text = resultado.FileName;
        LblNombreImagenProyecto.IsVisible = true;
    }

    private async void OnCloseNewProjectSheetClicked(object? sender, EventArgs e)
    {
        EntryNombreProyecto.Text = "";
        EntryDescripcionProyecto.Text = "";
        EntryUbicacionProyecto.Text = "";
        EntryPresupuestoProyecto.Text = "";
        PickerClienteProyecto.SelectedItem = null;
        _imagenProyectoSeleccionada = null;
        await UiHelper.CloseSheetAsync(NewProjectBackdrop, NewProjectSheetCard, 550);
    }

    private async void OnSubmitCrearProyectoClicked(object? sender, EventArgs e) => await SubmitCrearProyectoAsync(sender);
    private async void OnSubmitCrearProyectoClicked(object? sender, TappedEventArgs e) => await SubmitCrearProyectoAsync(sender);

    private async Task SubmitCrearProyectoAsync(object? sender)
    {
        if (string.IsNullOrWhiteSpace(EntryNombreProyecto.Text))
        {
            await AlertService.ShowAlertAsync("Falta el nombre", "Ingresa un nombre para el proyecto.", "OK");
            return;
        }

        int? idCliente = PickerClienteProyecto.SelectedItem is UsuarioDto c && c.Idusuario > 0 ? c.Idusuario : null;
        var req = new CrearProyectoRequest
        {
            Idarquitecto = UserSession.Idusuario,
            Idcliente = idCliente,
            Nombre = EntryNombreProyecto.Text.Trim(),
            Ubicacion = EntryUbicacionProyecto.Text?.Trim() ?? "",
            Estado = PickerEstadoProyecto.SelectedItem?.ToString() ?? "Borrador",
            Descripcion = string.IsNullOrWhiteSpace(EntryDescripcionProyecto.Text)
                ? "Proyecto arquitectónico"
                : EntryDescripcionProyecto.Text.Trim(),
            Presupuesto = UiHelper.ParseDecimal(EntryPresupuestoProyecto.Text, 0m)
        };

        var btn = sender as Button;
        if (btn != null) btn.IsEnabled = false;

        try
        {
            var res = await ApiService.CrearProyectoAsync(req);
            if (!res.Success || res.Data == null)
            {
                await AlertService.ShowAlertAsync("Error", res.Message, "OK");
                return;
            }

            if (_imagenProyectoSeleccionada != null)
            {
                var (okImg, msgImg, _) = await ApiService.SubirImagenProyectoAsync(res.Data.Idproyecto, _imagenProyectoSeleccionada);
                if (!okImg)
                    await AlertService.ShowAlertAsync("Aviso", $"Proyecto creado, pero la portada falló: {msgImg}", "OK");
            }

            OnCloseNewProjectSheetClicked(null, EventArgs.Empty);
            UserSession.ActiveProject = res.Data;
            await CargarEstudioAsync();
            _ = CargarResumenesYMetricasAsync();
            _ = ConectarSalasSignalRAsync();
            await ShowToastAsync($"Proyecto '{req.Nombre}' creado");
        }
        finally
        {
            if (btn != null) btn.IsEnabled = true;
        }
    }

    // ====================== EDITAR / ELIMINAR PROYECTO ======================
    private async void OnEditarProyectoFromDetailsClicked(object? sender, EventArgs e)
    {
        await UiHelper.CloseSheetAsync(DetailsBackdrop, ProjectDetailsSheetModal, 550);
        var proy = UserSession.ActiveProject;
        if (proy == null) return;

        _imagenEditProyectoSeleccionada = null;
        LblNombreImagenEditProyecto.IsVisible = false;

        if (!string.IsNullOrWhiteSpace(proy.Imagenurl))
        {
            ImgPreviewEditProyecto.Source = proy.Imagenurl;
            ImgPreviewEditProyecto.IsVisible = true;
            ImgPlaceholderEditProyecto.IsVisible = false;
        }
        else
        {
            ImgPreviewEditProyecto.Source = null;
            ImgPreviewEditProyecto.IsVisible = false;
            ImgPlaceholderEditProyecto.IsVisible = true;
        }

        EditNombreProyecto.Text = proy.Nombre;
        EditDescripcionProyecto.Text = proy.Descripcion;
        EditUbicacionProyecto.Text = proy.Ubicacion;
        EditPresupuestoProyecto.Text = (proy.Presupuesto ?? 0m).ToString("0.##", CultureInfo.InvariantCulture);
        EditEstadoProyecto.SelectedItem = EditEstadoProyecto.Items.Contains(proy.EstadoNormalizado)
            ? proy.EstadoNormalizado
            : "Borrador";

        await CargarClientesPickerAsync(EditPickerClienteProyecto, proy.Idcliente, null, incluirSinAsignar: true);
        await UiHelper.OpenSheetAsync(EditProjectBackdrop, EditProjectSheetModal);
    }

    private async void OnCloseEditProjectSheetTapped(object? sender, TappedEventArgs e)
    {
        _imagenEditProyectoSeleccionada = null;
        await UiHelper.CloseSheetAsync(EditProjectBackdrop, EditProjectSheetModal, 550);
    }

    private async void OnSeleccionarImagenEditarProyectoClicked(object? sender, TappedEventArgs e)
    {
        var resultado = await UiHelper.PickValidatedImageAsync("Selecciona nueva portada");
        if (resultado == null) return;

        _imagenEditProyectoSeleccionada = resultado;
        var stream = await resultado.OpenReadAsync();
        ImgPreviewEditProyecto.Source = ImageSource.FromStream(() => stream);
        ImgPreviewEditProyecto.IsVisible = true;
        ImgPlaceholderEditProyecto.IsVisible = false;
        LblNombreImagenEditProyecto.Text = resultado.FileName;
        LblNombreImagenEditProyecto.IsVisible = true;
    }

    private async void OnSubmitEditarProyectoClicked(object? sender, EventArgs e) => await SubmitEditarProyectoAsync();
    private async void OnSubmitEditarProyectoClicked(object? sender, TappedEventArgs e) => await SubmitEditarProyectoAsync();

    private async Task SubmitEditarProyectoAsync()
    {
        var p = UserSession.ActiveProject;
        if (p == null) return;

        int? idCliente = p.Idcliente;
        if (EditPickerClienteProyecto.SelectedItem is UsuarioDto selCli)
            idCliente = selCli.Idusuario <= 0 ? 0 : selCli.Idusuario;

        var req = new ActualizarProyectoRequest
        {
            Idproyecto = p.Idproyecto,
            Idcliente = idCliente,
            Nombre = string.IsNullOrWhiteSpace(EditNombreProyecto.Text) ? p.Nombre : EditNombreProyecto.Text.Trim(),
            Descripcion = EditDescripcionProyecto.Text?.Trim() ?? p.Descripcion,
            Ubicacion = EditUbicacionProyecto.Text?.Trim() ?? p.Ubicacion,
            Presupuesto = UiHelper.ParseDecimal(EditPresupuestoProyecto.Text, p.Presupuesto ?? 0m),
            Estado = EditEstadoProyecto.SelectedItem?.ToString() ?? p.EstadoNormalizado
        };

        var res = await ApiService.ActualizarProyectoAsync(p.Idproyecto, req);
        if (!res.Success)
        {
            await AlertService.ShowAlertAsync("Error", res.Message, "OK");
            return;
        }

        if (_imagenEditProyectoSeleccionada != null)
        {
            var (okImg, msgImg, _) = await ApiService.SubirImagenProyectoAsync(p.Idproyecto, _imagenEditProyectoSeleccionada);
            if (!okImg)
                await AlertService.ShowAlertAsync("Aviso", $"Datos actualizados, pero la portada falló: {msgImg}", "OK");
        }

        _imagenEditProyectoSeleccionada = null;
        await UiHelper.CloseSheetAsync(EditProjectBackdrop, EditProjectSheetModal, 550);
        await CargarEstudioAsync();
        _ = CargarResumenesYMetricasAsync();
        await ShowToastAsync("Proyecto actualizado");
    }

    private async void OnEliminarProyectoFromDetailsClicked(object? sender, EventArgs e)
    {
        if (UserSession.ActiveProject == null) return;
        bool confirm = await AlertService.ShowAlertAsync(
            "Eliminar Proyecto",
            $"¿Deseas eliminar '{UserSession.ActiveProject.Nombre}' de forma permanente?",
            "Eliminar", "Cancelar");
        if (!confirm) return;

        var res = await ApiService.EliminarProyectoAsync(UserSession.ActiveProject.Idproyecto);
        if (res.Success)
        {
            UserSession.ActiveProject = null;
            await UiHelper.CloseSheetAsync(DetailsBackdrop, ProjectDetailsSheetModal, 550);
            await CargarEstudioAsync();
            _ = CargarResumenesYMetricasAsync();
            await ShowToastAsync("Proyecto eliminado");
        }
        else
        {
            await AlertService.ShowAlertAsync("Error", res.Message, "OK");
        }
    }

    // ====================== ACTIVAR SALA ======================
    private async void OnOpenNewRoomSheetClicked(object? sender, EventArgs e)
    {
        var sinSala = _todosProyectos.Where(p => !p.TieneSala).ToList();
        PickerProyectoSinSala.ItemsSource = sinSala;
        PickerProyectoSinSala.SelectedItem = sinSala.FirstOrDefault();
        PickerProyectoSinSala.IsEnabled = sinSala.Count > 0;
        LblSinProyectosSala.IsVisible = sinSala.Count == 0;

        await UiHelper.OpenSheetAsync(NewRoomBackdrop, NewRoomSheetModal);
    }

    private async void OnCloseNewRoomSheetClicked(object? sender, TappedEventArgs e) =>
        await UiHelper.CloseSheetAsync(NewRoomBackdrop, NewRoomSheetModal, 420);

    private async void OnSubmitNewRoomClicked(object? sender, EventArgs e) => await SubmitNewRoomAsync();
    private async void OnSubmitNewRoomClicked(object? sender, TappedEventArgs e) => await SubmitNewRoomAsync();

    private async Task SubmitNewRoomAsync()
    {
        if (PickerProyectoSinSala.SelectedItem is not ProyectoDto proy)
        {
            await AlertService.ShowAlertAsync("Aviso", "Selecciona un proyecto para activar su sala.", "OK");
            return;
        }

        await UiHelper.CloseSheetAsync(NewRoomBackdrop, NewRoomSheetModal, 420);
        await GenerarYCopiarInvitacionAsync(proy);
    }

    private Task ShowToastAsync(string message) =>
        UiHelper.ShowToastAsync(AppleToast, AppleToastMessage, message, 2600);
}
