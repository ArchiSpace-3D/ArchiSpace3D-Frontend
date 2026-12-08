using ArchiSpace3D.Models;
using ArchiSpace3D.Services;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;

namespace ArchiSpace3D.Views;

public partial class NotificationsPage : ContentPage
{
    private readonly ObservableCollection<NotificacionVm> _notificaciones = new();
    private bool _cargando = false;

    public NotificationsPage()
    {
        InitializeComponent();
        NotificacionesCollectionView.ItemsSource = _notificaciones;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        CargarNotificaciones();

        await Task.WhenAll(
            MainScroll.FadeToAsync(1, 600, Easing.CubicOut),
            MainScroll.TranslateToAsync(0, 0, 600, Easing.CubicOut)
        );
    }

    private async void CargarNotificaciones()
    {
        if (_cargando) return;
        _cargando = true;

        LoadingIndicator.IsRunning = true;
        LoadingIndicator.IsVisible = true;
        _notificaciones.Clear();
        ActualizarNuevas();

        try
        {
            // Cargar proyectos para poder mostrar el nombre del proyecto en cada notificación
            var proyectos = UserSession.EsArquitecto
                ? await ApiService.GetProyectosByArquitectoAsync(UserSession.Idusuario)
                : await ApiService.GetProyectosByClienteAsync(UserSession.Idusuario);
            var proyectosDict = proyectos?.ToDictionary(p => p.Idproyecto) ?? new Dictionary<int, ProyectoDto>();

            var notifs = await ApiService.GetNotificacionesAsync();

            foreach (var n in (notifs ?? new List<NotificacionDto>()))
            {
                // Se muestra como "nueva" durante esta visita si aún no estaba leída
                string proyectoNombre = "";
                if (proyectosDict.TryGetValue(n.Idproyecto, out var p))
                    proyectoNombre = p.Nombre ?? "";

                _notificaciones.Add(new NotificacionVm(n, n.Leida != true, proyectoNombre));
            }
            ActualizarNuevas();

            // Marca como leída en el servidor (igual que antes)
            foreach (var n in (notifs ?? new List<NotificacionDto>()))
            {
                if (n.Leida != true)
                {
                    await ApiService.MarcarNotificacionLeidaAsync(n.Idnotificacion);
                }
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[NOTIF] Error cargando: {ex}");
        }
        finally
        {
            LoadingIndicator.IsRunning = false;
            LoadingIndicator.IsVisible = false;
            NotifRefresh.IsRefreshing = false;
            _cargando = false;
        }
    }

    // Actualiza la pastilla "N nuevas" y el enlace "Marcar todo como leído"
    private void ActualizarNuevas()
    {
        int nuevas = _notificaciones.Count(v => v.EsNueva);
        NuevasBadge.IsVisible = nuevas > 0;
        NuevasLabel.Text = nuevas == 1 ? "1 nueva" : $"{nuevas} nuevas";
        MarcarTodoLabel.IsVisible = _notificaciones.Count > 0;
    }

    private void OnMarcarTodoTapped(object? sender, TappedEventArgs e)
    {
        foreach (var v in _notificaciones)
            v.EsNueva = false;
        ActualizarNuevas();
    }

    private void OnRefresh(object? sender, EventArgs e)
    {
        CargarNotificaciones();
    }

    private async void OnCloseClicked(object? sender, EventArgs e)
    {
        await Navigation.PopModalAsync();
    }

    private async void OnDeleteSwiped(object? sender, EventArgs e)
    {
        if (sender is not SwipeItem item || item.CommandParameter is not NotificacionVm vm) return;
        if (!vm.PuedeEliminar) return;

        LoadingIndicator.IsRunning = true;
        LoadingIndicator.IsVisible = true;
        var (success, _) = await ApiService.EliminarNotificacionAsync(vm.Dto.Idnotificacion);
        LoadingIndicator.IsRunning = false;
        LoadingIndicator.IsVisible = false;

        if (success)
        {
            _notificaciones.Remove(vm);
            ActualizarNuevas();
        }
    }
}

// ─── Modelo de presentación de cada notificación ───
public class NotificacionVm : INotifyPropertyChanged
{
    public NotificacionDto Dto { get; }
    public string Titulo { get; }
    public string Mensaje { get; }
    public string Fecha { get; }
    public string ProyectoNombre { get; }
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
        Titulo = string.IsNullOrWhiteSpace(dto.Tipo) ? "Notificación" : dto.Tipo;
        Mensaje = dto.Mensaje ?? "";
        Fecha = dto.FechaFormateada ?? "";
        ProyectoNombre = proyectoNombre;
        PuedeEliminar = UserSession.EsArquitecto;   // el servidor solo permite borrar al arquitecto
        _esNueva = esNueva;
    }

    public event PropertyChangedEventHandler? PropertyChanged;
}
