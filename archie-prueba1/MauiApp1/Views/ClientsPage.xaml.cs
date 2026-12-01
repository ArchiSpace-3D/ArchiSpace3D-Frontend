using System.Collections.ObjectModel;
using MauiApp1.Models;
using MauiApp1.Services;

namespace MauiApp1.Views;

public partial class ClientsPage : ContentPage
{
    private readonly ObservableCollection<UsuarioDto> _arquitectosFiltrados = new();
    private List<UsuarioDto> _todos = new();

    public ClientsPage()
    {
        InitializeComponent();
        ClientesCollectionView.ItemsSource = _arquitectosFiltrados;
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
    }

    private void ActualizarActivos()
    {
        ActivosStack.Children.Clear();
        var activos = _todos.Where(c => c.Activo).ToList();
        ActivosContainer.IsVisible = activos.Count > 0;

        foreach (var persona in activos)
            ActivosStack.Children.Add(CreateActivoCircle(persona));
    }

    private View CreateActivoCircle(UsuarioDto persona)
    {
        bool isDark = UiHelper.IsDarkTheme();
        var border = new Border
        {
            WidthRequest = 70,
            HeightRequest = 70,
            BackgroundColor = Color.FromArgb(isDark ? "#1E293B" : "#E2E8F0"),
            StrokeThickness = 2,
            Stroke = Color.FromArgb("#34C759"),
            StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 35 }
        };

        var grid = new Grid();
        grid.Children.Add(new Label
        {
            Text = persona.PrimeraLetra,
            FontSize = 24,
            FontAttributes = FontAttributes.Bold,
            TextColor = Color.FromArgb(isDark ? "#F8FAFC" : "#0F172A"),
            HorizontalOptions = LayoutOptions.Center,
            VerticalOptions = LayoutOptions.Center
        });

        if (!string.IsNullOrWhiteSpace(persona.Avatarurl))
        {
            grid.Children.Add(new Image
            {
                Source = persona.Avatarurl,
                Aspect = Aspect.AspectFill,
                HorizontalOptions = LayoutOptions.Fill,
                VerticalOptions = LayoutOptions.Fill
            });
        }

        border.Content = grid;
        border.GestureRecognizers.Add(new TapGestureRecognizer
        {
            Command = new Command(() => _ = AbrirModalVerArquitecto(persona))
        });

        var label = new Label
        {
            Text = persona.Nombre,
            FontSize = 11,
            TextColor = Color.FromArgb(isDark ? "#94A3B8" : "#64748B"),
            HorizontalTextAlignment = TextAlignment.Center,
            LineBreakMode = LineBreakMode.TailTruncation,
            WidthRequest = 70
        };

        var stack = new VerticalStackLayout { Spacing = 6, HorizontalOptions = LayoutOptions.Center, WidthRequest = 70 };
        stack.Children.Add(border);
        stack.Children.Add(label);
        return stack;
    }

    private void OnBusquedaTextChanged(object? sender, TextChangedEventArgs e)
    {
        var filtro = e.NewTextValue?.Trim().ToLowerInvariant() ?? "";
        _arquitectosFiltrados.Clear();

        var items = string.IsNullOrEmpty(filtro)
            ? _todos
            : _todos.Where(c =>
                c.NombreCompleto.ToLowerInvariant().Contains(filtro) ||
                (c.Email ?? "").ToLowerInvariant().Contains(filtro));

        foreach (var c in items)
            _arquitectosFiltrados.Add(c);
    }

    private async void OnBackTapped(object? sender, TappedEventArgs e) =>
        await Shell.Current.GoToAsync("//DashboardPage");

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
