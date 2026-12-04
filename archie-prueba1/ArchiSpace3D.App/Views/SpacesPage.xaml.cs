using ArchiSpace3D.Models;
using ArchiSpace3D.Services;
using System.Collections.ObjectModel;
using System.Globalization;

namespace ArchiSpace3D.Views;

public partial class SpacesPage : ContentPage
{
    private readonly ObservableCollection<EspacioFisicoDto> _espacios = new();
    private readonly int _idProyecto;

    public SpacesPage(int idProyecto)
    {
        InitializeComponent();
        _idProyecto = idProyecto;
        BindableLayout.SetItemsSource(SpacesListLayout, _espacios);
        BtnNuevoEspacio.IsVisible = UserSession.EsArquitecto;
        LblEmptySpacesSubtitle.Text = UserSession.EsArquitecto
            ? "Añade las habitaciones o zonas del proyecto."
            : "El arquitecto aún no ha registrado áreas en este proyecto.";
    }

    private void ActualizarEmptyState()
    {
        SpacesListLayout.IsVisible = _espacios.Count > 0;
        EmptySpacesView.IsVisible = _espacios.Count == 0;
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        BtnNuevoEspacio.IsVisible = UserSession.EsArquitecto;
        CargarEspacios();
    }

    private async void CargarEspacios()
    {
        LoadingIndicator.IsRunning = true;
        LoadingIndicator.IsVisible = true;
        _espacios.Clear();

        try
        {
            var espacios = await ApiService.GetEspaciosPorProyectoListaAsync(_idProyecto);
            if (espacios != null)
            {
                foreach (var e in espacios.Where(x => !string.Equals(x.Descripcion, "__PLANO_CAD__", StringComparison.OrdinalIgnoreCase)))
                {
                    _espacios.Add(e);
                }
            }
        }
        catch { }
        finally
        {
            LoadingIndicator.IsRunning = false;
            LoadingIndicator.IsVisible = false;
            ActualizarEmptyState();
        }
    }

    private async void OnCloseClicked(object? sender, EventArgs e)
    {
        await Navigation.PopModalAsync();
    }

    private async void OnNewSpaceClicked(object? sender, EventArgs e)
    {
        if (!UserSession.EsArquitecto) return;

        EntryDesc.Text = "";
        EntryLargo.Text = "";
        EntryAncho.Text = "";
        EntryAlto.Text = "2.5";

        SheetBackdrop.InputTransparent = false;
        await UiHelper.OpenSheetAsync(SheetBackdrop, NewSpaceSheet);
    }

    private async void OnCloseSheetClicked(object? sender, EventArgs e) =>
        await CloseSheetAsync();

    private async Task CloseSheetAsync()
    {
        SheetBackdrop.InputTransparent = true;
        await UiHelper.CloseSheetAsync(SheetBackdrop, NewSpaceSheet, 500);
    }

    private async void OnSubmitSpaceClicked(object? sender, EventArgs e)
    {
        if (!UserSession.EsArquitecto) return;

        if (string.IsNullOrWhiteSpace(EntryDesc.Text))
        {
            await AlertService.ShowAlertAsync("Aviso", "Debe ingresar un nombre para el espacio.", "OK");
            return;
        }

        decimal alto = UiHelper.ParseDecimal(EntryAlto.Text, 2.5m);
        if (alto <= 0) alto = 2.5m;

        var req = new CrearEspacioFisicoRequest
        {
            Idproyecto = _idProyecto,
            Descripcion = EntryDesc.Text.Trim(),
            Largoaproximado = UiHelper.ParseDecimal(EntryLargo.Text, 0m),
            Anchoaproximado = UiHelper.ParseDecimal(EntryAncho.Text, 0m),
            Altoaproximado = alto,
            Puntosreferencia = "[]"
        };

        LoadingIndicator.IsRunning = true;
        LoadingIndicator.IsVisible = true;
        var (success, msg, data) = await ApiService.GuardarEspacioFisicoAsync(req);
        LoadingIndicator.IsRunning = false;
        LoadingIndicator.IsVisible = false;

        if (success && data != null)
        {
            _espacios.Add(data);
            ActualizarEmptyState();
            await CloseSheetAsync();
        }
        else
        {
            await AlertService.ShowAlertAsync("Error", msg, "OK");
        }
    }

    private async void OnDeleteSpaceClicked(object? sender, EventArgs e)
    {
        if (!UserSession.EsArquitecto) return;

        if (sender is View btn && btn.GestureRecognizers.FirstOrDefault() is TapGestureRecognizer tap && tap.CommandParameter is EspacioFisicoDto espacio)
        {
            bool confirm = await AlertService.ShowAlertAsync("Aviso", $"¿Seguro que deseas eliminar el espacio '{espacio.Descripcion}'?", "Sí, eliminar", "Cancelar");
            if (!confirm) return;

            LoadingIndicator.IsRunning = true;
            LoadingIndicator.IsVisible = true;
            var (success, msg) = await ApiService.EliminarEspacioFisicoAsync(espacio.Idespaciofisico);
            LoadingIndicator.IsRunning = false;
            LoadingIndicator.IsVisible = false;

            if (success)
            {
                _espacios.Remove(espacio);
                ActualizarEmptyState();
            }
            else
            {
                await AlertService.ShowAlertAsync("Error", msg, "OK");
            }
        }
    }
}
