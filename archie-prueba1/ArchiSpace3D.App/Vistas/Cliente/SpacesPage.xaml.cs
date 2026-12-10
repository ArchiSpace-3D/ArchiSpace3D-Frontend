using ArchiSpace3D.Models;
using ArchiSpace3D.Services;
using ArchiSpace3D.ViewModels;

namespace ArchiSpace3D.Views;

public partial class SpacesPage : ContentPage
{
    private readonly SpacesViewModel _vm = new();
    private readonly int _idProyecto;

    public SpacesPage(int idProyecto)
    {
        InitializeComponent();
        _idProyecto = idProyecto;
        BindableLayout.SetItemsSource(SpacesListLayout, _vm.Espacios);
        BtnNuevoEspacio.IsVisible = UserSession.EsArquitecto;
        LblEmptySpacesSubtitle.Text = UserSession.EsArquitecto
            ? "Añade las habitaciones o zonas del proyecto."
            : "El arquitecto aún no ha registrado áreas en este proyecto.";
    }

    private void ActualizarEmptyState()
    {
        SpacesListLayout.IsVisible = _vm.HasSpaces;
        EmptySpacesView.IsVisible = !_vm.HasSpaces;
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

        try
        {
            await _vm.CargarEspaciosAsync(_idProyecto);
        }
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

        LoadingIndicator.IsRunning = true;
        LoadingIndicator.IsVisible = true;
        var (success, msg, data) = await _vm.CrearEspacioAsync(
            _idProyecto,
            EntryDesc.Text,
            UiHelper.ParseDecimal(EntryLargo.Text, 0m),
            UiHelper.ParseDecimal(EntryAncho.Text, 0m),
            UiHelper.ParseDecimal(EntryAlto.Text, 2.5m));
        LoadingIndicator.IsRunning = false;
        LoadingIndicator.IsVisible = false;

        if (success && data != null)
        {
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
            var (success, msg) = await _vm.EliminarEspacioAsync(espacio);
            LoadingIndicator.IsRunning = false;
            LoadingIndicator.IsVisible = false;

            if (success)
            {
                ActualizarEmptyState();
            }
            else
            {
                await AlertService.ShowAlertAsync("Error", msg, "OK");
            }
        }
    }
}
