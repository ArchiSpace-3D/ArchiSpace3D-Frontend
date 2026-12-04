using System.Collections.ObjectModel;
using ArchiSpace3D.Models;
using ArchiSpace3D.Services;

namespace ArchiSpace3D.Views;

public partial class NotificationsPage : ContentPage
{
    private readonly List<NotificacionDto> _todas = new();
    private readonly ObservableCollection<NotificacionDto> _visibles = new();
    private string _filtro = "Todas";
    private bool _subscribed;

    public NotificationsPage()
    {
        InitializeComponent();
        NotificacionesCollectionView.ItemsSource = _visibles;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        if (!_subscribed)
        {
            SignalRService.NotificacionRecibida += OnLiveNotificacion;
            if (Application.Current != null)
                Application.Current.RequestedThemeChanged += OnThemeChanged;
            _subscribed = true;
        }

        ActualizarSegmentos();
        await CargarNotificacionesAsync();
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        if (_subscribed)
        {
            SignalRService.NotificacionRecibida -= OnLiveNotificacion;
            if (Application.Current != null)
                Application.Current.RequestedThemeChanged -= OnThemeChanged;
            _subscribed = false;
        }
    }

    private void OnThemeChanged(object? sender, AppThemeChangedEventArgs e) =>
        MainThread.BeginInvokeOnMainThread(() =>
        {
            ActualizarSegmentos();
            AplicarFiltroYContadores();
        });

    private void OnLiveNotificacion(NotificacionDto notif)
    {
        if (_todas.Any(n => n.Idnotificacion == notif.Idnotificacion)) return;
        _todas.Insert(0, notif);
        AplicarFiltroYContadores();
    }

    private async Task CargarNotificacionesAsync()
    {
        LoadingIndicator.IsRunning = true;
        LoadingIndicator.IsVisible = true;

        try
        {
            var notifs = await ApiService.GetNotificacionesAsync();
            _todas.Clear();
            if (notifs != null)
            {
                _todas.AddRange(notifs.OrderByDescending(n => n.Fechaenvio));
            }
            AplicarFiltroYContadores();
        }
        catch { }
        finally
        {
            LoadingIndicator.IsRunning = false;
            LoadingIndicator.IsVisible = false;
            NotifRefresh.IsRefreshing = false;
        }
    }

    private void ActualizarSegmentos() =>
        UiHelper.UpdateSegmentedControl(
            _filtro,
            (SegTodas, LblSegTodas, "Todas"),
            (SegSinLeer, LblSegSinLeer, "SinLeer"),
            (SegSugerencias, LblSegSugerencias, "Sugerencias"),
            (SegPlanos, LblSegPlanos, "Planos"));

    private void AplicarFiltroYContadores()
    {
        int sinLeer = _todas.Count(n => n.EsNoLeida);
        LblUnreadSummary.Text = sinLeer == 0
            ? "Todo al día"
            : (sinLeer == 1 ? "1 sin leer" : $"{sinLeer} sin leer");
        BtnMarkAllRead.IsVisible = sinLeer > 0;

        IEnumerable<NotificacionDto> q = _todas;
        q = _filtro switch
        {
            "SinLeer" => q.Where(n => n.EsNoLeida),
            "Sugerencias" => q.Where(n => n.CategoriaKey == "Sugerencias"),
            "Planos" => q.Where(n => n.CategoriaKey == "Planos"),
            _ => q
        };

        var lista = q.ToList();
        _visibles.Clear();
        foreach (var item in lista) _visibles.Add(item);

        LblEmptyDesc.Text = _filtro switch
        {
            "SinLeer" => "No tienes notificaciones sin leer.",
            "Sugerencias" => "Aún no hay avisos de sugerencias.",
            "Planos" => "Aún no hay cambios de versiones en los planos.",
            _ => "Te avisaremos aquí cuando haya cambios en planos, versiones o sugerencias."
        };
    }

    private void OnFilterTapped(object? sender, TappedEventArgs e)
    {
        if (e.Parameter is not string key) return;
        _filtro = key;
        UiHelper.HapticClick();
        ActualizarSegmentos();
        AplicarFiltroYContadores();
    }

    private async void OnMarkAllReadTapped(object? sender, TappedEventArgs e)
    {
        UiHelper.HapticClick();
        var pendientes = _todas.Where(n => n.EsNoLeida).ToList();
        if (pendientes.Count == 0) return;

        foreach (var n in pendientes) n.Leida = true;
        AplicarFiltroYContadores();

        var (ok, _) = await ApiService.MarcarTodasNotificacionesLeidasAsync();
        if (!ok)
        {
            // Fallback paralelo si el servidor remoto aún no desplegó /leer-todas
            await Task.WhenAll(pendientes.Select(n => ApiService.MarcarNotificacionLeidaAsync(n.Idnotificacion)));
        }

        await UiHelper.ShowToastAsync(AppleToast, AppleToastMessage, "Todas marcadas como leídas");
    }

    private async void OnNotificationCardTapped(object? sender, TappedEventArgs e)
    {
        if (e.Parameter is not NotificacionDto notif) return;
        UiHelper.HapticClick();

        if (notif.EsNoLeida)
        {
            notif.Leida = true;
            AplicarFiltroYContadores();
            _ = ApiService.MarcarNotificacionLeidaAsync(notif.Idnotificacion);
        }

        if (notif.Idproyecto <= 0) return;

        var proyecto = await ApiService.GetProyectoByIdAsync(notif.Idproyecto);
        if (proyecto != null)
            UserSession.ActiveProject = proyecto;

        await Navigation.PopModalAsync();

        if (notif.CategoriaKey == "Sugerencias" && Application.Current?.Windows.FirstOrDefault()?.Page is Page rootPage)
        {
            await rootPage.Navigation.PushModalAsync(new SuggestionsPage(notif.Idproyecto));
        }
        else if (notif.CategoriaKey == "Planos" && Shell.Current != null)
        {
            string route = UserSession.EsArquitecto ? "//ArchitectDesignPage" : "//DesignPage";
            await Shell.Current.GoToAsync(route);
        }
    }

    private async void OnRefresh(object? sender, EventArgs e) =>
        await CargarNotificacionesAsync();

    private async void OnCloseClicked(object? sender, EventArgs e) =>
        await Navigation.PopModalAsync();

    private async void OnDeleteClicked(object? sender, TappedEventArgs e)
    {
        if (e.Parameter is not NotificacionDto notif) return;
        UiHelper.HapticClick();

        _todas.Remove(notif);
        _visibles.Remove(notif);
        AplicarFiltroYContadores();

        var (success, _) = await ApiService.EliminarNotificacionAsync(notif.Idnotificacion);
        if (!success)
        {
            await CargarNotificacionesAsync();
        }
    }
}
