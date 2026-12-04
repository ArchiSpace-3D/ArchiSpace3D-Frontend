using System.Collections.ObjectModel;
using ArchiSpace3D.Models;
using ArchiSpace3D.Services;

namespace ArchiSpace3D.Views.Architect;

public partial class ArchitectMeasurePage : ContentPage
{
    private readonly ObservableCollection<MedicionDto> _mediciones = new();
    private List<ProyectoDto> _misProyectos = new();
    private bool _cameraLoaded;
    private bool _subscribedSaveEvent;

    public ArchitectMeasurePage()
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

        _misProyectos = await ApiService.GetProyectosByArquitectoAsync(UserSession.Idusuario);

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

    private void ActualizarProyectoUI()
    {
        LblProyectoActivo.Text = UserSession.ActiveProject?.Nombre ?? "Sin proyecto seleccionado";
        NoProjectOverlay.IsVisible = UserSession.ActiveProject == null;
    }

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
                await ShowToastAsync("Selecciona un proyecto primero");
                return;
            }
            await Navigation.PushModalAsync(new SaveMeasurementPage(meters));
        });
    }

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
            var meds = await ApiService.GetMedicionesByProyectoAsync(UserSession.ActiveProject.Idproyecto);
            _mediciones.Clear();
            foreach (var m in meds) _mediciones.Add(m);
        }
        catch { }
        finally
        {
            LoadingIndicator.IsRunning = false;
            LoadingIndicator.IsVisible = false;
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
                Text = "No hay proyectos disponibles. Crea uno en Estudio.",
                FontSize = 14,
                TextColor = Color.FromArgb("#8E8E93"),
                HorizontalTextAlignment = TextAlignment.Center,
                Margin = new Thickness(0, 20)
            });
        }
        else
        {
            foreach (var p in _misProyectos)
            {
                bool active = UserSession.ActiveProject?.Idproyecto == p.Idproyecto;
                var card = new Border
                {
                    BackgroundColor = Color.FromArgb(isDark ? "#2C2C2E" : "#FFFFFF"),
                    Stroke = active ? Color.FromArgb("#007AFF") : Colors.Transparent,
                    StrokeThickness = active ? 1.5 : 0,
                    Padding = new Thickness(16, 14),
                    StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 14 }
                };

                var row = new Grid { ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Auto) } };
                var info = new VerticalStackLayout { Spacing = 2 };
                info.Add(new Label { Text = p.Nombre, FontSize = 15, FontAttributes = FontAttributes.Bold, TextColor = Color.FromArgb(isDark ? "#FFFFFF" : "#000000") });
                info.Add(new Label { Text = $"{p.UbicacionTexto} · {p.EstadoNormalizado}", FontSize = 12, TextColor = Color.FromArgb("#8E8E93") });
                row.Add(info, 0, 0);
                if (active)
                    row.Add(new Image { Source = "ic_check.svg", WidthRequest = 18, HeightRequest = 18, VerticalOptions = LayoutOptions.Center }, 1, 0);

                card.Content = row;
                var elegido = p;
                card.GestureRecognizers.Add(new TapGestureRecognizer
                {
                    Command = new Command(async () =>
                    {
                        UserSession.ActiveProject = elegido;
                        ActualizarProyectoUI();
                        await UiHelper.CloseSheetAsync(SelectProjectBackdrop, SelectProjectSheetModal);
                        if (!_cameraLoaded) CargarCamaraAR();
                        await CargarMedicionesAsync();
                        await ShowToastAsync($"Proyecto: {elegido.Nombre}");
                    })
                });
                ProjectsSelectionList.Children.Add(card);
            }
        }

        await UiHelper.OpenSheetAsync(SelectProjectBackdrop, SelectProjectSheetModal);
    }

    private async void OnCloseSelectProjectSheetTapped(object? sender, TappedEventArgs e) =>
        await UiHelper.CloseSheetAsync(SelectProjectBackdrop, SelectProjectSheetModal);

    private async void OnNuevaMedidaManualTapped(object? sender, TappedEventArgs e)
    {
        if (UserSession.ActiveProject == null)
        {
            await ShowToastAsync("Selecciona un proyecto primero");
            return;
        }
        await Navigation.PushModalAsync(new SaveMeasurementPage(0));
    }

    private async void OnEliminarMedicionTapped(object? sender, TappedEventArgs e)
    {
        if (e.Parameter is not MedicionDto med) return;
        bool confirm = await AlertService.ShowAlertAsync("Eliminar medición", "¿Deseas eliminar esta medición?", "Eliminar", "Cancelar");
        if (!confirm) return;

        var (ok, msg) = await ApiService.EliminarMedicionAsync(med.Idmedicion);
        if (ok)
        {
            _mediciones.Remove(med);
            await ShowToastAsync("Medición eliminada");
        }
        else
        {
            await AlertService.ShowAlertAsync("Error", msg, "OK");
        }
    }

    private async void OnRefreshTapped(object? sender, TappedEventArgs e)
    {
        await CargarMedicionesAsync();
        if (UserSession.ActiveProject != null) CargarCamaraAR();
        await ShowToastAsync("Actualizado");
    }

    private Task ShowToastAsync(string message) =>
        UiHelper.ShowToastAsync(AppleToast, AppleToastMessage, message);
}
