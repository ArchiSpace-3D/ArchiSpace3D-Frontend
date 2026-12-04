using System.Collections.ObjectModel;
using ArchiSpace3D.Models;
using ArchiSpace3D.Services;

namespace ArchiSpace3D.Views.Architect;

public partial class ArchitectClientsPage : ContentPage
{
    private readonly ObservableCollection<UsuarioDto> _clientesFiltrados = new();
    private List<UsuarioDto> _todos = new();
    private string _filtroEstado = "Todos";
    private string _busqueda = string.Empty;
    private UsuarioDto? _clienteEditando;
    private FileResult? _avatarClienteSeleccionado;
    private bool _themeSubscribed;

    public ArchitectClientsPage()
    {
        InitializeComponent();
        BindableLayout.SetItemsSource(ClientesListLayout, _clientesFiltrados);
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
        try { await CargarClientesAsync(); }
        finally { ClientsRefreshView.IsRefreshing = false; }
    }

    private async Task CargarClientesAsync()
    {
        try
        {
            var proyectos = await ApiService.GetProyectosByArquitectoAsync(UserSession.Idusuario);
            var conteoPorCliente = proyectos
                .Where(p => p.Idcliente.HasValue && p.Idcliente.Value > 0)
                .GroupBy(p => p.Idcliente!.Value)
                .ToDictionary(g => g.Key, g => g.Count());

            if (conteoPorCliente.Count == 0)
            {
                _todos = new List<UsuarioDto>();
                AplicarFiltros();
                return;
            }

            var usuarios = await ApiService.GetUsuariosAsync();
            _todos = usuarios
                .Where(u => string.Equals(u.Rol, "Cliente", StringComparison.OrdinalIgnoreCase)
                         && conteoPorCliente.ContainsKey(u.Idusuario))
                .OrderBy(u => u.Nombre)
                .ToList();

            foreach (var c in _todos)
                c.ProyectosCount = conteoPorCliente[c.Idusuario];

            AplicarFiltros();
        }
        catch (Exception ex)
        {
            await AlertService.ShowAlertAsync("Error", $"No se pudieron cargar los clientes: {ex.Message}", "OK");
        }
    }

    private void OnBusquedaTextChanged(object? sender, TextChangedEventArgs e)
    {
        _busqueda = e.NewTextValue?.Trim().ToLowerInvariant() ?? string.Empty;
        AplicarFiltros();
    }

    private void OnFiltroTapped(object? sender, TappedEventArgs e)
    {
        if (e.Parameter is not string key) return;
        _filtroEstado = key;
        UiHelper.HapticClick();
        ActualizarSegmentos();
        AplicarFiltros();
    }

    private void ActualizarSegmentos() =>
        UiHelper.UpdateSegmentedControl(
            _filtroEstado,
            (SegTodos, LblSegTodos, "Todos"),
            (SegActivos, LblSegActivos, "Activos"),
            (SegInactivos, LblSegInactivos, "Inactivos"));

    private void AplicarFiltros()
    {
        IEnumerable<UsuarioDto> q = _todos;

        if (_filtroEstado == "Activos") q = q.Where(c => c.Activo);
        else if (_filtroEstado == "Inactivos") q = q.Where(c => !c.Activo);

        if (!string.IsNullOrEmpty(_busqueda))
        {
            q = q.Where(c =>
                c.NombreCompleto.ToLowerInvariant().Contains(_busqueda) ||
                (c.Email ?? "").ToLowerInvariant().Contains(_busqueda) ||
                (c.Telefono ?? "").ToLowerInvariant().Contains(_busqueda));
        }

        var list = q.ToList();
        _clientesFiltrados.Clear();
        foreach (var c in list) _clientesFiltrados.Add(c);
        LblClientsCount.Text = list.Count == 1 ? "1 cliente" : $"{list.Count} clientes";
        ClientesListLayout.IsVisible = list.Count > 0;
        EmptyClientsCard.IsVisible = list.Count == 0;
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

        var req = new ActualizarUsuarioRequest
        {
            Idusuario = _clienteEditando.Idusuario,
            Nombre = string.IsNullOrWhiteSpace(EntryEditNombre.Text) ? _clienteEditando.Nombre : EntryEditNombre.Text.Trim(),
            Apellido = EntryEditApellido.Text?.Trim() ?? _clienteEditando.Apellido,
            Email = string.IsNullOrWhiteSpace(EntryEditEmail.Text) ? _clienteEditando.Email : EntryEditEmail.Text.Trim(),
            Telefono = string.IsNullOrWhiteSpace(EntryEditTelefono.Text) ? null : EntryEditTelefono.Text.Trim(),
            Direccion = string.IsNullOrWhiteSpace(EntryEditDireccion.Text) ? null : EntryEditDireccion.Text.Trim(),
            Tipodocumento = PickerEditTipoDocumento.SelectedItem?.ToString(),
            Numerodocumento = string.IsNullOrWhiteSpace(EntryEditNumeroDocumento.Text) ? null : EntryEditNumeroDocumento.Text.Trim(),
            Rol = _clienteEditando.Rol,
            Avatarurl = _clienteEditando.Avatarurl,
            Activo = SwitchActivo.IsToggled
        };

        var res = await ApiService.ActualizarUsuarioAsync(_clienteEditando.Idusuario, req);
        if (!res.Success)
        {
            await AlertService.ShowAlertAsync("Error", res.Message, "OK");
            return;
        }

        if (_avatarClienteSeleccionado != null)
        {
            var (okImg, msgImg) = await ApiService.SubirAvatarUsuarioAsync(_clienteEditando.Idusuario, _avatarClienteSeleccionado);
            if (!okImg)
                await AlertService.ShowAlertAsync("Aviso", $"Datos actualizados, pero la foto falló: {msgImg}", "OK");
        }

        _avatarClienteSeleccionado = null;
        await UiHelper.CloseSheetAsync(EditClienteBackdrop, EditClienteSheetModal, 600);
        await CargarClientesAsync();
        await UiHelper.ShowToastAsync(AppleToast, AppleToastMessage, "Cliente actualizado");
    }
}
