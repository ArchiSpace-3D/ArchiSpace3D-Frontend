using System.Collections.ObjectModel;
using ArchiSpace3D.Models;
using ArchiSpace3D.Services;

namespace ArchiSpace3D.Views.Architect;

public partial class ArchitectDashboardPage : ContentPage
{
    private readonly List<ProyectoDto> _todosProyectos = new();
    private string _filtroEstado = "Todos";
    private string _textoBusqueda = string.Empty;
    private FileResult? _imagenProyectoSeleccionada;
    private FileResult? _imagenEditProyectoSeleccionada;
    private bool _subscribedEvents;
    private bool _usedSummaryEndpoint;
    private int _loadedCacheVersion = -1;
    private DateTime _lastLoadedUtc = DateTime.MinValue;
    private string _lastRenderedSignature = string.Empty;

    public ArchitectDashboardPage()
    {
        InitializeComponent();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        if (!_subscribedEvents)
        {
            SignalRService.NotificacionRecibida += OnNotificacionTiempoReal;
            NotificationSyncService.UnreadCountUpdated += OnUnreadCountUpdated;
            if (Application.Current != null)
                Application.Current.RequestedThemeChanged += OnAppThemeChanged;
            _subscribedEvents = true;
        }

        LblStudioEyebrow.Text = string.IsNullOrWhiteSpace(UserSession.Nombre)
            ? "ESTUDIO ARQUITECTÓNICO"
            : $"ESTUDIO DE {UserSession.Nombre.ToUpperInvariant()}";

        ActualizarEstiloSegmentos();

        bool cacheFresh = _loadedCacheVersion == Helpers.UiListHelper.CacheVersion &&
                          _todosProyectos.Count > 0 &&
                          (DateTime.UtcNow - _lastLoadedUtc).TotalSeconds < 30;

        if (!cacheFresh)
        {
            await CargarEstudioAsync();
            if (!_usedSummaryEndpoint)
                _ = CargarResumenesYMetricasAsync();
            _ = ConectarSalasSignalRAsync();
            _ = NotificationSyncService.SyncUnreadToTrayAsync();
        }
        else
        {
            ActualizarSpotlight();
        }
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        if (_subscribedEvents)
        {
            SignalRService.NotificacionRecibida -= OnNotificacionTiempoReal;
            NotificationSyncService.UnreadCountUpdated -= OnUnreadCountUpdated;
            if (Application.Current != null)
                Application.Current.RequestedThemeChanged -= OnAppThemeChanged;
            _subscribedEvents = false;
        }
    }

    private void OnUnreadCountUpdated(int unread)
    {
        NotificationCountBadge.Text = unread > 99 ? "99+" : unread.ToString();
        NotificationBadgeBorder.IsVisible = unread > 0;
    }

    private void OnAppThemeChanged(object? sender, AppThemeChangedEventArgs e) =>
        MainThread.BeginInvokeOnMainThread(ActualizarEstiloSegmentos);

    private async void OnStudioRefreshing(object? sender, EventArgs e)
    {
        try
        {
            Helpers.UiListHelper.InvalidateDataCache();
            await CargarEstudioAsync();
            if (!_usedSummaryEndpoint)
                await CargarResumenesYMetricasAsync();
            await NotificationSyncService.SyncUnreadToTrayAsync();
        }
        finally
        {
            StudioRefreshView.IsRefreshing = false;
        }
    }

    private async void OnRetryLoadTapped(object? sender, TappedEventArgs e)
    {
        UiHelper.HapticClick();
        Helpers.UiListHelper.InvalidateDataCache();
        await CargarEstudioAsync();
        if (!_usedSummaryEndpoint)
            _ = CargarResumenesYMetricasAsync();
        _ = ConectarSalasSignalRAsync();
        _ = NotificationSyncService.SyncUnreadToTrayAsync();
    }

    private async void OnNotificacionTiempoReal(NotificacionDto notif)
    {
        Helpers.UiListHelper.InvalidateDataCache();
        await CargarBadgeNotificacionesAsync();
        if (!string.IsNullOrWhiteSpace(notif.Mensaje))
            await ShowToastAsync(notif.Mensaje);
    }

    private Task ConectarSalasSignalRAsync() =>
        SignalRService.SyncUserProjectsAsync(_todosProyectos.Select(p => p.Idproyecto));

    // ====================== CARGA, KPIs Y FILTRADO ======================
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
        _loadedCacheVersion = Helpers.UiListHelper.CacheVersion;
        _lastLoadedUtc = DateTime.UtcNow;

        if (StudioDataService.IsLastLoadOffline)
            _ = ShowToastAsync("Sin conexión · mostrando copia guardada");

        UserSession.ActiveProject = UserSession.ActiveProject != null
            ? _todosProyectos.FirstOrDefault(p => p.Idproyecto == UserSession.ActiveProject.Idproyecto) ?? _todosProyectos.FirstOrDefault()
            : _todosProyectos.FirstOrDefault();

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
        SpotlightSubtitulo.Text = $"{proy.UbicacionTexto} · {proy.EstadoNormalizado} · {proy.PresupuestoCompacto}";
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
            q = q.Where(p => string.Equals(p.EstadoNormalizado, _filtroEstado, StringComparison.OrdinalIgnoreCase));

        if (!string.IsNullOrEmpty(_textoBusqueda))
        {
            q = q.Where(p =>
                p.Nombre.ToLowerInvariant().Contains(_textoBusqueda) ||
                p.UbicacionTexto.ToLowerInvariant().Contains(_textoBusqueda) ||
                (p.Codigosalaactiva ?? string.Empty).ToLowerInvariant().Contains(_textoBusqueda));
        }

        var resultado = q.ToList();
        string sig = string.Join(";", resultado.Select(p =>
            $"{p.Idproyecto}|{p.Nombre}|{p.EstadoNormalizado}|{p.UbicacionTexto}|{p.Presupuesto}|{p.Codigosalaactiva}|{p.Imagenurl}|{p.ResumenActividad}"));

        if (sig != _lastRenderedSignature)
        {
            _lastRenderedSignature = sig;
            Helpers.UiListHelper.ReplaceBindableItems(ProjectsListLayout, resultado);
        }

        LblPortfolioCount.Text = resultado.Count == 1 ? "1 proyecto" : $"{resultado.Count} proyectos";
        ProjectsListLayout.IsVisible = resultado.Count > 0;
        EmptyProjectsCard.IsVisible = resultado.Count == 0;
    }

    // ====================== NAVEGACIÓN Y SPOTLIGHT ======================
    private async void OnNotificationsClicked(object? sender, EventArgs e) =>
        await Navigation.PushModalAsync(new NotificationsPage());

    private async void OnGoToClientsTapped(object? sender, TappedEventArgs e)
    {
        if (Shell.Current != null)
            await Shell.Current.GoToAsync("//ArchitectClientsPage");
    }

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

    private Task ShowToastAsync(string message) =>
        UiHelper.ShowToastAsync(AppleToast, AppleToastMessage, message, 2600);
}
