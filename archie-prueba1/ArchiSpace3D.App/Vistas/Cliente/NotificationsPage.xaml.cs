using System.Collections.ObjectModel;
using System.ComponentModel;
using ArchiSpace3D.Helpers;
using ArchiSpace3D.Models;
using ArchiSpace3D.Services;
using ArchiSpace3D.ViewModels;

namespace ArchiSpace3D.Views;

public partial class NotificationsPage : ContentPage
{
    private readonly NotificationsViewModel _vm = new();
    private readonly ObservableCollection<NotificacionVm> _notificaciones = new();
    private bool _subscribed;

    public NotificationsPage()
    {
        InitializeComponent();
        BindableLayout.SetItemsSource(NotificacionesListLayout, _notificaciones);
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        if (!_subscribed)
        {
            SignalRService.NotificacionRecibida += OnLiveNotificacion;
            _subscribed = true;
        }

        SystemPermissionBanner.IsVisible = !SystemNotificationService.AreNotificationsEnabled();
        await CargarNotificacionesAsync();
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        if (_subscribed)
        {
            SignalRService.NotificacionRecibida -= OnLiveNotificacion;
            _subscribed = false;
        }
    }

    private void OnLiveNotificacion(NotificacionDto notif)
    {
        if (NotificationsViewModel.ContieneNotificacion(_notificaciones.Select(n => n.Dto.Idnotificacion), notif.Idnotificacion))
            return;

        MainThread.BeginInvokeOnMainThread(() =>
        {
            _notificaciones.Insert(0, new NotificacionVm(notif, true, UserSession.ActiveProject?.Nombre ?? string.Empty));
            ActualizarNuevas();
        });
    }

    private async Task CargarNotificacionesAsync()
    {
        if (_vm.IsBusy) return;

        LoadingIndicator.IsRunning = true;
        LoadingIndicator.IsVisible = true;

        try
        {
            var (ok, items, noLeidas) = await _vm.CargarDesdeServidorAsync(UserSession.Idusuario, UserSession.EsArquitecto);
            if (ok)
            {
                _notificaciones.Clear();
                foreach (var (dto, esNueva, proyectoNombre) in items)
                    _notificaciones.Add(new NotificacionVm(dto, esNueva, proyectoNombre));
                ActualizarNuevas();

                if (noLeidas.Count > 0)
                    await MarcarLeidasServidorAsync(noLeidas);
            }
        }
        finally
        {
            LoadingIndicator.IsRunning = false;
            LoadingIndicator.IsVisible = false;
            NotifRefresh.IsRefreshing = false;
        }
    }

    private static async Task MarcarLeidasServidorAsync(List<NotificacionDto> pendientes)
    {
        try
        {
            var (ok, _) = await ApiService.MarcarTodasNotificacionesLeidasAsync();
            if (!ok)
                await Task.WhenAll(pendientes.Select(n => ApiService.MarcarNotificacionLeidaAsync(n.Idnotificacion)));

            UiListHelper.InvalidateDataCache();
            await NotificationSyncService.RefreshUnreadBadgeAsync();
        }
        catch { }
    }

    private void ActualizarNuevas()
    {
        _vm.ActualizarEstado(_notificaciones.Count, _notificaciones.Count(v => v.EsNueva));
        NuevasBadge.IsVisible = _vm.HasUnread;
        NuevasLabel.Text = _vm.UnreadBadgeText;
        MarcarTodoLabel.IsVisible = _vm.HasNotifications;

        EmptyNotificationsState.IsVisible = !_vm.HasNotifications;
        NotificacionesListLayout.IsVisible = _vm.HasNotifications;
    }

    private async void OnEnableSystemNotificationsTapped(object? sender, TappedEventArgs e)
    {
        UiHelper.HapticClick();
        bool granted = await SystemNotificationService.EnsurePermissionAsync(forcePromptIfDenied: true);
        SystemPermissionBanner.IsVisible = !granted;
        if (granted)
        {
            _ = FirebasePushService.InicializarYRegistrarAsync(requestPermission: false);
            await NotificationSyncService.SyncUnreadToTrayAsync(maxInitialPopups: 2);
            await UiHelper.ShowToastAsync(AppleToast, AppleToastMessage, "Alertas del teléfono activadas");
        }
    }

    private async void OnMarcarTodoTapped(object? sender, TappedEventArgs e)
    {
        UiHelper.HapticClick();
        var pendientes = _notificaciones.Where(v => v.EsNueva).Select(v => v.Dto).ToList();
        foreach (var v in _notificaciones)
            v.EsNueva = false;
        ActualizarNuevas();

        if (pendientes.Count > 0)
            await MarcarLeidasServidorAsync(pendientes);

        await UiHelper.ShowToastAsync(AppleToast, AppleToastMessage, "Todas marcadas como leídas");
    }

    private async void OnNotificationCardTapped(object? sender, TappedEventArgs e)
    {
        if (e.Parameter is not NotificacionVm vm) return;
        UiHelper.HapticClick();

        if (vm.EsNueva)
        {
            vm.EsNueva = false;
            ActualizarNuevas();
            _ = ApiService.MarcarNotificacionLeidaAsync(vm.Dto.Idnotificacion);
        }

        if (vm.Dto.Idproyecto <= 0) return;

        var proyecto = await ApiService.GetProyectoByIdAsync(vm.Dto.Idproyecto);
        if (proyecto != null)
            UserSession.ActiveProject = proyecto;

        await Navigation.PopModalAsync();

        if (vm.Dto.CategoriaKey == "Sugerencias" && Application.Current?.Windows.FirstOrDefault()?.Page is Page rootPage)
        {
            await rootPage.Navigation.PushModalAsync(new SuggestionsPage(vm.Dto.Idproyecto));
        }
        else if (vm.Dto.CategoriaKey == "Planos" && Shell.Current != null)
        {
            string route = UserSession.EsArquitecto ? "//ArchitectDesignPage" : "//DesignPage";
            await Shell.Current.GoToAsync(route);
        }
    }

    private async void OnRefresh(object? sender, EventArgs e) =>
        await CargarNotificacionesAsync();

    private async void OnCloseClicked(object? sender, EventArgs e) =>
        await Navigation.PopModalAsync();

    private async void OnDeleteSwiped(object? sender, EventArgs e)
    {
        if (sender is not SwipeItem item || item.CommandParameter is not NotificacionVm vm) return;
        if (!vm.PuedeEliminar) return;

        LoadingIndicator.IsRunning = true;
        LoadingIndicator.IsVisible = true;
        bool success = await _vm.EliminarNotificacionAsync(vm.Dto.Idnotificacion);
        LoadingIndicator.IsRunning = false;
        LoadingIndicator.IsVisible = false;

        if (success)
        {
            _notificaciones.Remove(vm);
            ActualizarNuevas();
            UiListHelper.InvalidateDataCache();
            await NotificationSyncService.RefreshUnreadBadgeAsync();
        }
    }
}

public class NotificacionVm : INotifyPropertyChanged
{
    public NotificacionDto Dto { get; }
    public string Titulo { get; }
    public string Mensaje { get; }
    public string Fecha { get; }
    public string ProyectoNombre { get; }
    public bool TieneProyecto => !string.IsNullOrWhiteSpace(ProyectoNombre);
    public bool PuedeEliminar { get; }

    private bool _esNueva;
    public bool EsNueva
    {
        get => _esNueva;
        set
        {
            if (_esNueva == value) return;
            _esNueva = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(EsNueva)));
        }
    }

    public NotificacionVm(NotificacionDto dto, bool esNueva, string proyectoNombre)
    {
        Dto = dto;
        Titulo = dto.TituloLegible;
        Mensaje = dto.Mensaje ?? string.Empty;
        Fecha = dto.FechaFormateada ?? string.Empty;
        ProyectoNombre = proyectoNombre;
        PuedeEliminar = UserSession.EsArquitecto;
        _esNueva = esNueva;
    }

    public event PropertyChangedEventHandler? PropertyChanged;
}
