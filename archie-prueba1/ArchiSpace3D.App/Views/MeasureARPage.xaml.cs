using System.Collections.ObjectModel;
using ArchiSpace3D.Models;
using ArchiSpace3D.Services;

namespace ArchiSpace3D.Views;

public partial class MeasureARPage : ContentPage
{
    private readonly ObservableCollection<MedicionDto> _mediciones = new();
    private List<ProyectoDto> _misProyectos = new();
    private bool _cameraLoaded;
    private bool _subscribedSaveEvent;

    public MeasureARPage()
    {
        InitializeComponent();
        MeasurementsCollectionView.ItemsSource = _mediciones;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        if (!_subscribedSaveEvent)
        {
            SaveMeasurementPage.OnMedicionGuardadaLocal += OnMedicionGuardadaHandler;
            _subscribedSaveEvent = true;
        }

        await ArMeasureHelper.EnsureCameraPermissionAsync();
        await CargarProyectosAsync();

        if (UserSession.ActiveProject == null && _misProyectos.Count > 0)
            UserSession.ActiveProject = _misProyectos.FirstOrDefault();

        ActualizarProyectoUI();

        if (UserSession.ActiveProject != null)
        {
            if (!_cameraLoaded) CargarCamaraAR();
            await CargarMedicionesAsync();
        }
        else
        {
            NoProjectOverlay.IsVisible = true;
        }
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        if (_subscribedSaveEvent)
        {
            SaveMeasurementPage.OnMedicionGuardadaLocal -= OnMedicionGuardadaHandler;
            _subscribedSaveEvent = false;
        }
    }

    private async void OnMedicionGuardadaHandler() => await CargarMedicionesAsync();

    // ====================== CÁMARA & BRIDGE MULTIPLATAFORMA ======================
    private void CargarCamaraAR()
    {
        NoProjectOverlay.IsVisible = false;
        _cameraLoaded = true;
        ArWebView.Source = ArMeasureHelper.GetArViewerSource();
    }

    private void OnArWebViewNavigating(object? sender, WebNavigatingEventArgs e)
    {
        if (string.IsNullOrEmpty(e.Url) ||
            !e.Url.StartsWith("archispace://medida", StringComparison.OrdinalIgnoreCase))
            return;

        e.Cancel = true;

        if (!ArMeasureHelper.TryParseArMeasureUrl(e.Url, out decimal meters))
            return;

        MainThread.BeginInvokeOnMainThread(async () =>
        {
            if (UserSession.ActiveProject == null)
            {
                await ShowToastAsync("No hay proyecto activo.");
                return;
            }
            await Navigation.PushModalAsync(new SaveMeasurementPage(meters));
        });
    }

    // ====================== PROYECTO ======================
    private void ActualizarProyectoUI()
    {
        LblProyectoActivo.Text = UserSession.ActiveProject?.Nombre ?? "Sin proyecto seleccionado";
        NoProjectOverlay.IsVisible = UserSession.ActiveProject == null;
    }

    private async Task CargarProyectosAsync()
    {
        try
        {
            _misProyectos = await ApiService.GetProyectosByClienteAsync(UserSession.Idusuario);
        }
        catch
        {
            _misProyectos = new List<ProyectoDto>();
        }
    }

    private async void OnSelectProjectClicked(object? sender, EventArgs e)
    {
        ProjectsSelectionList.Children.Clear();
        bool isDark = UiHelper.IsDarkTheme();

        if (_misProyectos.Count == 0)
        {
            ProjectsSelectionList.Children.Add(new Label
            {
                Text = "No hay proyectos disponibles.",
                FontSize = 14,
                TextColor = Color.FromArgb("#8E8E93"),
                HorizontalOptions = LayoutOptions.Center,
                Margin = new Thickness(0, 30)
            });
        }
        else
        {
            foreach (var p in _misProyectos)
            {
                var row = new Grid
                {
                    ColumnDefinitions = new ColumnDefinitionCollection
                    {
                        new ColumnDefinition { Width = GridLength.Star },
                        new ColumnDefinition { Width = GridLength.Auto }
                    },
                    Padding = new Thickness(20, 16)
                };

                var stack = new VerticalStackLayout { Spacing = 2 };
                stack.Children.Add(new Label
                {
                    Text = p.Nombre,
                    FontSize = 15,
                    FontAttributes = FontAttributes.Bold,
                    TextColor = Color.FromArgb(isDark ? "#FFFFFF" : "#000000")
                });
                stack.Children.Add(new Label
                {
                    Text = p.UbicacionTexto,
                    FontSize = 12,
                    TextColor = Color.FromArgb("#8E8E93")
                });

                row.Children.Add(stack);

                if (UserSession.ActiveProject?.Idproyecto == p.Idproyecto)
                {
                    var checkIcon = new Image
                    {
                        Source = "ic_check.svg",
                        WidthRequest = 20,
                        HeightRequest = 20,
                        VerticalOptions = LayoutOptions.Center
                    };
                    Grid.SetColumn(checkIcon, 1);
                    row.Children.Add(checkIcon);
                }

                var border = new Border
                {
                    BackgroundColor = Colors.Transparent,
                    StrokeThickness = 0,
                    Content = row
                };

                var elegido = p;
                var tap = new TapGestureRecognizer();
                tap.Tapped += async (_, _) =>
                {
                    UserSession.ActiveProject = elegido;
                    ActualizarProyectoUI();
                    await UiHelper.CloseSheetAsync(SelectProjectBackdrop, SelectProjectSheetModal);

                    if (!_cameraLoaded) CargarCamaraAR();
                    await CargarMedicionesAsync();
                    await ShowToastAsync($"Proyecto: {elegido.Nombre}");
                };
                border.GestureRecognizers.Add(tap);

                ProjectsSelectionList.Children.Add(border);
                ProjectsSelectionList.Children.Add(new BoxView
                {
                    HeightRequest = 1,
                    Color = Color.FromArgb(isDark ? "#38383A" : "#E5E5EA"),
                    Margin = new Thickness(20, 0, 20, 0)
                });
            }
        }

        await UiHelper.OpenSheetAsync(SelectProjectBackdrop, SelectProjectSheetModal);
    }

    private async void OnCloseSelectProjectSheetTapped(object? sender, TappedEventArgs e) =>
        await UiHelper.CloseSheetAsync(SelectProjectBackdrop, SelectProjectSheetModal);

    // ====================== MEDICIONES ======================
    private async Task CargarMedicionesAsync()
    {
        if (UserSession.ActiveProject == null)
        {
            _mediciones.Clear();
            return;
        }

        LoadingIndicator.IsRunning = true;
        LoadingIndicator.IsVisible = true;

        try
        {
            var mediciones = await ApiService.GetMedicionesByProyectoAsync(UserSession.ActiveProject.Idproyecto);
            _mediciones.Clear();
            foreach (var m in mediciones) _mediciones.Add(m);
        }
        catch { }
        finally
        {
            LoadingIndicator.IsRunning = false;
            LoadingIndicator.IsVisible = false;
        }
    }

    private async void OnNuevaMedidaManualTapped(object? sender, TappedEventArgs e)
    {
        if (UserSession.ActiveProject == null)
        {
            await ShowToastAsync("Selecciona un proyecto primero");
            return;
        }
        await Navigation.PushModalAsync(new SaveMeasurementPage(0));
    }

    private async void OnBackTapped(object? sender, TappedEventArgs e) =>
        await Shell.Current.GoToAsync("//DashboardPage");

    private async void OnRefreshTapped(object? sender, TappedEventArgs e)
    {
        await CargarMedicionesAsync();
        if (UserSession.ActiveProject != null) CargarCamaraAR();
        await ShowToastAsync("Actualizado");
    }

    public Task ShowToastAsync(string message) =>
        UiHelper.ShowToastAsync(AppleToast, AppleToastMessage, message);
}
