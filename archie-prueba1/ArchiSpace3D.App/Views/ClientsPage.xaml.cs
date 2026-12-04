using System.Collections.ObjectModel;
using ArchiSpace3D.Helpers;
using ArchiSpace3D.Models;
using ArchiSpace3D.Services;

namespace ArchiSpace3D.Views;

public partial class ClientsPage : ContentPage
{
    private readonly ObservableCollection<UsuarioDto> _arquitectosFiltrados = new();
    private List<UsuarioDto> _todos = new();

    public ClientsPage()
    {
        InitializeComponent();
        BindableLayout.SetItemsSource(ClientesListLayout, _arquitectosFiltrados);
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await CargarArquitectosAsync();
    }

    private async Task CargarArquitectosAsync()
    {
        try
        {
            var proyectos = await ApiService.GetProyectosByClienteAsync(UserSession.Idusuario);
            var idsVinculados = proyectos
                .Where(p => p.Idarquitecto.HasValue && p.Idarquitecto.Value > 0)
                .Select(p => p.Idarquitecto!.Value)
                .ToHashSet();

            if (idsVinculados.Count == 0)
            {
                _todos = new List<UsuarioDto>();
                ActualizarLista();
                ActualizarActivos();
                return;
            }

            var usuarios = await ApiService.GetUsuariosAsync();
            _todos = usuarios
                .Where(u => string.Equals(u.Rol, "Arquitecto", StringComparison.OrdinalIgnoreCase)
                         && idsVinculados.Contains(u.Idusuario))
                .OrderBy(u => u.Nombre)
                .ToList();

            ActualizarActivos();
            ActualizarLista();
        }
        catch (Exception ex)
        {
            await AlertService.ShowAlertAsync("Error", $"No se pudieron cargar los datos: {ex.Message}", "OK");
        }
    }

    private void ActualizarLista()
    {
        _arquitectosFiltrados.Clear();
        foreach (var a in _todos)
            _arquitectosFiltrados.Add(a);
        ActualizarVisibilidadLista();
    }

    private void ActualizarVisibilidadLista()
    {
        ClientesListLayout.IsVisible = _arquitectosFiltrados.Count > 0;
        EmptyClientsView.IsVisible = _arquitectosFiltrados.Count == 0;
    }

    private void ActualizarActivos()
    {
        ActivosStack.Children.Clear();
        var activos = _todos.Where(c => c.Activo).ToList();
        ActivosContainer.IsVisible = activos.Count > 0;

        foreach (var persona in activos)
            ActivosStack.Children.Add(UiCardFactory.CreateActiveUserCircle(persona, p => _ = AbrirModalVerArquitecto(p)));
    }

    private void OnBusquedaTextChanged(object? sender, TextChangedEventArgs e)
    {
        var filtro = e.NewTextValue?.Trim().ToLowerInvariant() ?? string.Empty;
        _arquitectosFiltrados.Clear();

        var items = string.IsNullOrEmpty(filtro)
            ? _todos
            : _todos.Where(c =>
                c.NombreCompleto.ToLowerInvariant().Contains(filtro) ||
                (c.Email ?? string.Empty).ToLowerInvariant().Contains(filtro));

        foreach (var c in items)
            _arquitectosFiltrados.Add(c);
        ActualizarVisibilidadLista();
    }

    private async void OnBackTapped(object? sender, TappedEventArgs e)
    {
        if (Shell.Current != null)
            await Shell.Current.GoToAsync("//DashboardPage");
    }

    private async void OnArquitectoTapped(object? sender, TappedEventArgs e)
    {
        if (e.Parameter is UsuarioDto arquitecto)
            await AbrirModalVerArquitecto(arquitecto);
    }

    private async Task AbrirModalVerArquitecto(UsuarioDto arquitecto)
    {
        LblVerArquiTitulo.Text = arquitecto.NombreCompleto;
        LblVerArquiNombre.Text = arquitecto.NombreCompleto;
        LblVerArquiEmail.Text = string.IsNullOrWhiteSpace(arquitecto.Email) ? "--" : arquitecto.Email;
        LblVerArquiTelefono.Text = string.IsNullOrWhiteSpace(arquitecto.Telefono) ? "--" : arquitecto.Telefono;
        LblVerArquiDireccion.Text = string.IsNullOrWhiteSpace(arquitecto.Direccion) ? "--" : arquitecto.Direccion;

        if (!string.IsNullOrWhiteSpace(arquitecto.Avatarurl))
        {
            ImgVerArqui.Source = arquitecto.Avatarurl;
            ImgVerArqui.IsVisible = true;
            LblVerArquiInicial.IsVisible = false;
        }
        else
        {
            ImgVerArqui.Source = null;
            ImgVerArqui.IsVisible = false;
            LblVerArquiInicial.IsVisible = true;
            LblVerArquiInicial.Text = arquitecto.PrimeraLetra;
        }

        await UiHelper.OpenSheetAsync(ViewArquiBackdrop, ViewArquiSheetModal);
    }

    private async void OnCloseViewArquiTapped(object? sender, TappedEventArgs e) =>
        await UiHelper.CloseSheetAsync(ViewArquiBackdrop, ViewArquiSheetModal);

    private async void OnCloseViewArquiClicked(object? sender, EventArgs e) =>
        await UiHelper.CloseSheetAsync(ViewArquiBackdrop, ViewArquiSheetModal);
}
