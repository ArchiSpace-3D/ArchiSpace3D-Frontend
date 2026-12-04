using System.Collections.ObjectModel;
using ArchiSpace3D.Helpers;
using ArchiSpace3D.Models;
using ArchiSpace3D.Services;

namespace ArchiSpace3D.Views;

public partial class DashboardPage : ContentPage
{
    private readonly ObservableCollection<ProyectoDto> _proyectos = new();
    private bool _subscribedEvents;
    private bool _usedSummaryEndpoint;

    public DashboardPage()
    {
        InitializeComponent();
        BindableLayout.SetItemsSource(ProjectsFeedLayout, _proyectos);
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

        await CargarProyectosAsync();
        LoadRooms();

        await Task.WhenAll(
            MainScroll.FadeToAsync(1, 500, Easing.CubicOut),
            MainScroll.TranslateToAsync(0, 0, 500, Easing.CubicOut)
        );

        if (!_usedSummaryEndpoint)
            _ = CargarResumenesActividadAsync();
        _ = ConectarSalasSignalRAsync();
        await CargarNotificacionesDashAsync();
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
        LoadRooms();
        _ = CargarNotificacionesDashAsync();
    }

    private async void OnNotificacionTiempoReal(NotificacionDto notif)
    {
        await CargarNotificacionesDashAsync();
        if (!string.IsNullOrWhiteSpace(notif.Mensaje))
            await ShowToastAsync(notif.Mensaje);
    }

    private Task ConectarSalasSignalRAsync() =>
        SignalRService.SyncUserProjectsAsync(_proyectos.Select(p => p.Idproyecto));

    // ====================== SALAS (HISTORIAS TIPO INSTAGRAM) ======================
    private void LoadRooms()
    {
        UserSession.ActiveProject = UserSession.ActiveProject != null
            ? _proyectos.FirstOrDefault(p => p.Idproyecto == UserSession.ActiveProject.Idproyecto) ?? _proyectos.FirstOrDefault()
            : _proyectos.FirstOrDefault();

        RoomsStack.Children.Clear();
        foreach (var proyecto in _proyectos)
        {
            bool isActive = UserSession.ActiveProject?.Idproyecto == proyecto.Idproyecto;
            RoomsStack.Children.Add(UiCardFactory.CreateRoomCircle(proyecto, isActive, OnRoomTapped));
        }
    }

    private async void OnRoomTapped(ProyectoDto proyecto)
    {
        UserSession.ActiveProject = proyecto;
        LoadRooms();
        await ShowToastAsync($"Proyecto activo: {proyecto.Nombre}");
    }

    // ====================== FEED & INTERACCIONES ======================
    private async void OnProjectNameTapped(object? sender, TappedEventArgs e)
    {
        if (e.Parameter is not ProyectoDto proyecto) return;
        UserSession.ActiveProject = proyecto;
        LoadRooms();
        if (Shell.Current != null) await Shell.Current.GoToAsync("//DesignPage");
    }

    private async void OnProjectImageTapped(object? sender, TappedEventArgs e)
    {
        if (e.Parameter is not ProyectoDto proyecto) return;
        UserSession.ActiveProject = proyecto;
        LoadRooms();
        if (Shell.Current != null) await Shell.Current.GoToAsync("//DesignPage");
    }

    private async void OnProjectMenuTapped(object? sender, TappedEventArgs e)
    {
        if (e.Parameter is not ProyectoDto proyecto) return;
        UserSession.ActiveProject = proyecto;
        LoadRooms();
        await OpenDetailsSheetAsync();
    }

    private async void OnCardLikeTapped(object? sender, TappedEventArgs e)
    {
        if (e.Parameter is not ProyectoDto proyecto) return;
        proyecto.EsDestacado = !proyecto.EsDestacado;
        Preferences.Default.Set($"fav_project_{UserSession.Idusuario}_{proyecto.Idproyecto}", proyecto.EsDestacado);

        if (sender is VisualElement ve)
        {
            await ve.ScaleToAsync(1.22, 90, Easing.CubicOut);
            await ve.ScaleToAsync(1.0, 90, Easing.CubicIn);
        }
    }

    private async void OnCardCommentsTapped(object? sender, TappedEventArgs e)
    {
        if (e.Parameter is not ProyectoDto proyecto) return;
        UserSession.ActiveProject = proyecto;
        LoadRooms();
        await Navigation.PushModalAsync(new SuggestionsPage(proyecto.Idproyecto));
    }

    private async void OnCardShareTapped(object? sender, TappedEventArgs e)
    {
        if (e.Parameter is not ProyectoDto proyecto) return;
        UserSession.ActiveProject = proyecto;
        LoadRooms();

        string texto = proyecto.TieneSala
            ? proyecto.Codigosalaactiva!
            : $"Proyecto ArchiSpace: {proyecto.Nombre} ({proyecto.Ubicacion ?? "En desarrollo"})";

        try
        {
            await Clipboard.Default.SetTextAsync(texto);
            await ShowToastAsync(proyecto.TieneSala
                ? $"Código {proyecto.Codigosalaactiva} copiado"
                : "Información del proyecto copiada");
        }
        catch { }
    }

    private async void OnRetryLoadTapped(object? sender, TappedEventArgs e)
    {
        UiHelper.HapticClick();
        await CargarProyectosAsync();
        LoadRooms();
        if (!_usedSummaryEndpoint)
            _ = CargarResumenesActividadAsync();
        _ = ConectarSalasSignalRAsync();
        await CargarNotificacionesDashAsync();
    }

    // ====================== CARGA DE DATOS ======================
    private async Task CargarProyectosAsync()
    {
        var (ok, list, _, usedSummary) = await StudioDataService.LoadProjectsFastAsync(architectStyle: false);
        _usedSummaryEndpoint = usedSummary;
        NetworkErrorBanner.IsVisible = !ok;
        if (!ok) return;

        _proyectos.Clear();
        foreach (var prj in list)
        {
            prj.EsDestacado = Preferences.Default.Get($"fav_project_{UserSession.Idusuario}_{prj.Idproyecto}", false);
            _proyectos.Add(prj);
        }

        ProjectsFeedLayout.IsVisible = _proyectos.Count > 0;
        EmptyProjectsView.IsVisible = _proyectos.Count == 0;
    }

    private Task CargarResumenesActividadAsync() =>
        StudioDataService.EnrichProjectsActivityAsync(_proyectos, architectSummaryStyle: false);

    private async Task CargarNotificacionesDashAsync()
    {
        NotificationsContainer.Children.Clear();
        var list = await ApiService.GetNotificacionesAsync();

        int unreadCount = list?.Count(n => n.Leida != true) ?? 0;
        NotificationCountBadge.Text = unreadCount > 99 ? "99+" : unreadCount.ToString();
        NotificationBadgeBorder.IsVisible = unreadCount > 0;

        if (list == null) return;

        foreach (var n in list.OrderByDescending(x => x.Fechaenvio).Take(3))
        {
            NotificationsContainer.Children.Add(
                UiCardFactory.CreateNotificationPreviewCard(n, () => _ = Navigation.PushModalAsync(new NotificationsPage())));
        }
    }

    private async void OnNotificationsClicked(object? sender, EventArgs e) =>
        await Navigation.PushModalAsync(new NotificationsPage());

    // ====================== DETALLE PROYECTO Y VINCULACIÓN ======================
    private async void OnCloseDetailsSheetClicked(object? sender, EventArgs e) => await CloseDetailsSheetAsync();
    private async void OnCloseDetailsSheetTapped(object? sender, TappedEventArgs e) => await CloseDetailsSheetAsync();

    private async Task OpenDetailsSheetAsync()
    {
        var proy = UserSession.ActiveProject;
        if (proy == null)
        {
            await AlertService.ShowAlertAsync("Aviso", "Selecciona un proyecto primero.", "OK");
            return;
        }

        SheetProjectName.Text = proy.Nombre;
        SheetProjectDesc.Text = string.IsNullOrWhiteSpace(proy.Descripcion) ? "Sin descripción" : proy.Descripcion;
        SheetProjectUbicacion.Text = string.IsNullOrWhiteSpace(proy.Ubicacion) ? "--" : proy.Ubicacion;
        SheetProjectEstado.Text = string.IsNullOrWhiteSpace(proy.Estado) ? "--" : proy.Estado;
        SheetProjectCode.Text = $"Presupuesto: {(proy.Presupuesto ?? 0m):C}";
        SheetProjectArchitect.Text = "Cargando...";

        await UiHelper.OpenSheetAsync(DetailsBackdrop, ProjectDetailsSheetModal);

        if (proy.Idarquitecto.HasValue && proy.Idarquitecto.Value > 0)
        {
            var arq = await ApiService.GetUsuarioByIdAsync(proy.Idarquitecto.Value);
            SheetProjectArchitect.Text = arq != null ? arq.NombreCompleto : "Arquitecto asignado";
        }
        else
        {
            SheetProjectArchitect.Text = "No especificado";
        }
    }

    private Task CloseDetailsSheetAsync() =>
        UiHelper.CloseSheetAsync(DetailsBackdrop, ProjectDetailsSheetModal);

    private async void OnEnterDesignClicked(object? sender, EventArgs e)
    {
        await CloseDetailsSheetAsync();
        if (Shell.Current != null) await Shell.Current.GoToAsync("//DesignPage");
    }

    private async void OnVerEspaciosClicked(object? sender, EventArgs e)
    {
        if (UserSession.ActiveProject == null) return;
        await CloseDetailsSheetAsync();
        await Navigation.PushModalAsync(new SpacesPage(UserSession.ActiveProject.Idproyecto));
    }

    private async void OnVerSugerenciasClicked(object? sender, EventArgs e)
    {
        if (UserSession.ActiveProject == null) return;
        await CloseDetailsSheetAsync();
        await Navigation.PushModalAsync(new SuggestionsPage(UserSession.ActiveProject.Idproyecto));
    }

    private async void OnVerMedicionesClicked(object? sender, EventArgs e)
    {
        if (UserSession.ActiveProject == null) return;
        await CloseDetailsSheetAsync();
        await Navigation.PushModalAsync(new MeasurementsPage(UserSession.ActiveProject.Idproyecto));
    }

    private async void OnOpenJoinCodeSheetClicked(object? sender, EventArgs e) =>
        await UiHelper.OpenSheetAsync(JoinCodeBackdrop, JoinCodeSheetModal);

    private async void OnCloseJoinCodeSheetClicked(object? sender, TappedEventArgs e) =>
        await UiHelper.CloseSheetAsync(JoinCodeBackdrop, JoinCodeSheetModal, 400);

    private async void OnSubmitJoinCodeClicked(object? sender, EventArgs e) => await SubmitJoinCodeAsync();
    private async void OnSubmitJoinCodeClicked(object? sender, TappedEventArgs e) => await SubmitJoinCodeAsync();

    private async Task SubmitJoinCodeAsync()
    {
        var codigo = JoinCodeEntry.Text?.Trim().ToUpperInvariant() ?? string.Empty;
        if (string.IsNullOrEmpty(codigo))
        {
            await AlertService.ShowAlertAsync("Código requerido", "Ingresa el código que te compartió tu arquitecto.", "Entendido");
            return;
        }

        var (success, msg) = await ApiService.UsarInvitacionAsync(codigo);
        if (success)
        {
            JoinCodeEntry.Text = string.Empty;
            await UiHelper.CloseSheetAsync(JoinCodeBackdrop, JoinCodeSheetModal, 400);
            await CargarProyectosAsync();
            LoadRooms();
            _ = CargarResumenesActividadAsync();
            _ = ConectarSalasSignalRAsync();
            await ShowToastAsync("Proyecto vinculado con éxito");
        }
        else
        {
            await AlertService.ShowAlertAsync("Error al vincular", msg, "OK");
        }
    }

    private Task ShowToastAsync(string message) =>
        UiHelper.ShowToastAsync(AppleToast, AppleToastMessage, message, 3000);
}
