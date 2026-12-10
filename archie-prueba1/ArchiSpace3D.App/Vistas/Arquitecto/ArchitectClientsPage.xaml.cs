using System.Collections.ObjectModel;
using ArchiSpace3D.Models;
using ArchiSpace3D.Services;
using ArchiSpace3D.ViewModels;

namespace ArchiSpace3D.Views.Architect;

public partial class ArchitectClientsPage : ContentPage
{
    private readonly ArchitectClientsViewModel _vm = new();
    private UsuarioDto? _clienteEditando;
    private FileResult? _avatarClienteSeleccionado;
    private bool _themeSubscribed;

    public ArchitectClientsPage()
    {
        InitializeComponent();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (!_themeSubscribed && Application.Current != null)
        {
            Application.Current.RequestedThemeChanged += OnAppThemeChanged;
            _themeSubscribed = true;
        }
        ActualizarSegmentos();

        if (!_vm.IsCacheFresh(Helpers.UiListHelper.CacheVersion, DateTime.UtcNow))
            await CargarClientesAsync();
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        if (_themeSubscribed && Application.Current != null)
        {
            Application.Current.RequestedThemeChanged -= OnAppThemeChanged;
            _themeSubscribed = false;
        }
    }

    private void OnAppThemeChanged(object? sender, AppThemeChangedEventArgs e) =>
        MainThread.BeginInvokeOnMainThread(ActualizarSegmentos);

    private async void OnClientsRefreshing(object? sender, EventArgs e)
    {
        try
        {
            Helpers.UiListHelper.InvalidateDataCache();
            await CargarClientesAsync();
        }
        finally { ClientsRefreshView.IsRefreshing = false; }
    }

    private async Task CargarClientesAsync()
    {
        var (ok, errorMsg) = await _vm.CargarClientesAsync(UserSession.Idusuario, Helpers.UiListHelper.CacheVersion);
        if (ok)
        {
            AplicarFiltros();
        }
        else if (!string.IsNullOrWhiteSpace(errorMsg))
        {
            await AlertService.ShowAlertAsync("Error", $"No se pudieron cargar los clientes: {errorMsg}", "OK");
        }
    }

    private void OnBusquedaTextChanged(object? sender, TextChangedEventArgs e)
    {
        _vm.Busqueda = e.NewTextValue ?? string.Empty;
        AplicarFiltros();
    }

    private void OnFiltroTapped(object? sender, TappedEventArgs e)
    {
        if (e.Parameter is not string key) return;
        _vm.FiltroEstado = key;
        UiHelper.HapticClick();
        ActualizarSegmentos();
        AplicarFiltros();
    }

    private void ActualizarSegmentos() =>
        UiHelper.UpdateSegmentedControl(
            _vm.FiltroEstado,
            (SegTodos, LblSegTodos, "Todos"),
            (SegActivos, LblSegActivos, "Activos"),
            (SegInactivos, LblSegInactivos, "Inactivos"));

    private void AplicarFiltros()
    {
        var (changed, list) = _vm.AplicarFiltros();
        if (changed)
            Helpers.UiListHelper.ReplaceBindableItems(ClientesListLayout, list);

        LblClientsCount.Text = _vm.ClientsCountText;
        ClientesListLayout.IsVisible = _vm.HasClients;
        EmptyClientsCard.IsVisible = !_vm.HasClients;
    }

    private async void OnOpenAdminUsersTapped(object? sender, TappedEventArgs e) =>
        await Navigation.PushModalAsync(new AdminUsersPage());

    private async void OnClienteTapped(object? sender, TappedEventArgs e)
    {
        if (e.Parameter is not UsuarioDto cliente) return;
        _clienteEditando = cliente;
        _avatarClienteSeleccionado = null;

        EntryEditNombre.Text = cliente.Nombre;
        EntryEditApellido.Text = cliente.Apellido;
        EntryEditEmail.Text = cliente.Email;
        EntryEditTelefono.Text = cliente.Telefono ?? "";
        EntryEditDireccion.Text = cliente.Direccion ?? "";
        EntryEditNumeroDocumento.Text = cliente.Numerodocumento ?? "";
        SwitchActivo.IsToggled = cliente.Activo;

        PickerEditTipoDocumento.SelectedItem =
            !string.IsNullOrWhiteSpace(cliente.Tipodocumento) && PickerEditTipoDocumento.Items.Contains(cliente.Tipodocumento)
                ? cliente.Tipodocumento
                : null;

        if (!string.IsNullOrWhiteSpace(cliente.Avatarurl))
        {
            ImgAvatarEdit.Source = cliente.Avatarurl;
            ImgAvatarEdit.IsVisible = true;
            LblAvatarInicialEdit.IsVisible = false;
        }
        else
        {
            ImgAvatarEdit.Source = null;
            ImgAvatarEdit.IsVisible = false;
            LblAvatarInicialEdit.IsVisible = true;
            LblAvatarInicialEdit.Text = cliente.PrimeraLetra;
        }

        await UiHelper.OpenSheetAsync(EditClienteBackdrop, EditClienteSheetModal);
    }

    private async void OnCloseEditClienteTapped(object? sender, TappedEventArgs e)
    {
        _avatarClienteSeleccionado = null;
        await UiHelper.CloseSheetAsync(EditClienteBackdrop, EditClienteSheetModal, 600);
    }

    private async void OnSeleccionarAvatarClienteClicked(object? sender, TappedEventArgs e)
    {
        var resultado = await UiHelper.PickValidatedImageAsync("Selecciona una foto para el cliente");
        if (resultado == null) return;

        _avatarClienteSeleccionado = resultado;
        var stream = await resultado.OpenReadAsync();
        ImgAvatarEdit.Source = ImageSource.FromStream(() => stream);
        ImgAvatarEdit.IsVisible = true;
        LblAvatarInicialEdit.IsVisible = false;
    }

    private async void OnGuardarClienteTapped(object? sender, TappedEventArgs e) => await GuardarClienteAsync();
    private async void OnGuardarClienteClicked(object? sender, EventArgs e) => await GuardarClienteAsync();

    private async Task GuardarClienteAsync()
    {
        if (_clienteEditando == null) return;

        var req = ArchitectClientsViewModel.BuildUpdateRequest(
            _clienteEditando,
            EntryEditNombre.Text,
            EntryEditApellido.Text,
            EntryEditEmail.Text,
            EntryEditTelefono.Text,
            EntryEditDireccion.Text,
            PickerEditTipoDocumento.SelectedItem?.ToString(),
            EntryEditNumeroDocumento.Text,
            SwitchActivo.IsToggled);

        var (success, avatarWarning, message) = await _vm.GuardarClienteAsync(req, _avatarClienteSeleccionado);
        if (!success)
        {
            await AlertService.ShowAlertAsync("Error", message, "OK");
            return;
        }
        if (avatarWarning)
            await AlertService.ShowAlertAsync("Aviso", message, "OK");

        _avatarClienteSeleccionado = null;
        await UiHelper.CloseSheetAsync(EditClienteBackdrop, EditClienteSheetModal, 600);
        Helpers.UiListHelper.InvalidateDataCache();
        await CargarClientesAsync();
        await UiHelper.ShowToastAsync(AppleToast, AppleToastMessage, "Cliente actualizado");
    }
}
