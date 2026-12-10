using ArchiSpace3D.Models;
using ArchiSpace3D.Services;

namespace ArchiSpace3D.Views;

public partial class MeasurementsPage : ContentPage
{
    private readonly int? _idProyectoOverride;
    private List<MedicionDto> _ultimasMediciones = new();

    public MeasurementsPage(int? idProyecto = null)
    {
        InitializeComponent();
        _idProyectoOverride = idProyecto;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        BottomTabBar.IsVisible = Navigation.ModalStack.Count == 0;
        await CargarMedicionesAsync();
    }

    private async Task CargarMedicionesAsync()
    {
        var proyecto = UserSession.ActiveProject;
        int? idProyecto = _idProyectoOverride ?? proyecto?.Idproyecto;

        if (idProyecto == null)
        {
            LblProyectoActivo.Text = "Sin proyecto seleccionado";
            BindableLayout.SetItemsSource(MeasurementsListLayout, null);
            MeasurementsListLayout.IsVisible = false;
            EmptyMeasurementsView.IsVisible = true;
            return;
        }

        LblProyectoActivo.Text = proyecto?.Nombre ?? $"Proyecto #{idProyecto}";

        LoadingIndicator.IsRunning = true;
        LoadingIndicator.IsVisible = true;
        BindableLayout.SetItemsSource(MeasurementsListLayout, null);
        EmptyMeasurementsView.IsVisible = false;

        var mediciones = await ApiService.GetMedicionesByProyectoAsync(idProyecto.Value);

        LoadingIndicator.IsRunning = false;
        LoadingIndicator.IsVisible = false;

        _ultimasMediciones = mediciones;
        BindableLayout.SetItemsSource(MeasurementsListLayout, mediciones);
        LblResumenTotales.Text = ArMeasureHelper.CalcularResumenMedidasProyecto(mediciones).FormatearResumenCompacto();
        MeasurementsListLayout.IsVisible = mediciones.Count > 0;
        EmptyMeasurementsView.IsVisible = mediciones.Count == 0;
    }

    private async void OnEliminarMedicionTapped(object? sender, TappedEventArgs e)
    {
        if (!UserSession.EsArquitecto || e.Parameter is not MedicionDto med) return;
        bool confirm = await AlertService.ShowAlertAsync("Eliminar medición", "¿Deseas eliminar esta medición?", "Eliminar", "Cancelar");
        if (!confirm) return;

        var (ok, msg) = await ApiService.EliminarMedicionAsync(med.Idmedicion);
        if (ok)
            await CargarMedicionesAsync();
        else
            await AlertService.ShowAlertAsync("Error", msg, "OK");
    }

    private async void OnMeasurementTapped(object? sender, TappedEventArgs e)
    {
        if (e.Parameter is MedicionDto med)
            await ArMeasureHelper.ShowMeasurementDetailAsync(med);
    }

    private async void OnBackTapped(object? sender, TappedEventArgs e)
    {
        if (Navigation.ModalStack.Count > 0)
        {
            await Navigation.PopModalAsync();
            return;
        }
        if (Shell.Current != null)
            await Shell.Current.GoToAsync(App.HomeRoute);
    }

    private async void OnRefreshTapped(object? sender, TappedEventArgs e)
    {
        await CargarMedicionesAsync();
    }

    private async void OnExportTapped(object? sender, TappedEventArgs e) =>
        await ArMeasureReportHelper.ExportAndShareAsync(this, UserSession.ActiveProject, _ultimasMediciones);
}
