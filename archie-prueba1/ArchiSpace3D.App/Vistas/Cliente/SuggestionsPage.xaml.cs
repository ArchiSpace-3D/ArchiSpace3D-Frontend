using System.Collections.ObjectModel;
using ArchiSpace3D.Models;
using ArchiSpace3D.Services;
using ArchiSpace3D.ViewModels;

namespace ArchiSpace3D.Views;

public partial class SuggestionsPage : ContentPage
{
    private readonly SuggestionsViewModel _vm = new();
    private readonly List<SugerenciaItem> _todas = new();
    private readonly ObservableCollection<SugerenciaItem> _visibles = new();
    private readonly int _idProyecto;
    private FileResult? _fotoIdeaSeleccionada;

    public bool IsArquitecto => UserSession.EsArquitecto;

    public SuggestionsPage(int idProyecto)
    {
        BindingContext = this;
        InitializeComponent();
        _idProyecto = idProyecto;
        BindableLayout.SetItemsSource(ListHost, _visibles);

        ProjectChipLabel.Text = UserSession.ActiveProject != null && UserSession.ActiveProject.Idproyecto == idProyecto
            ? UserSession.ActiveProject.Nombre
            : "Proyecto";

        ActualizarTabs();
        AplicarFiltro();
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        OnPropertyChanged(nameof(IsArquitecto));
        if (Application.Current != null) Application.Current.RequestedThemeChanged += OnThemeChanged;
        CargarSugerencias();
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        if (Application.Current != null) Application.Current.RequestedThemeChanged -= OnThemeChanged;
    }

    private static bool EsOscuro() => UiHelper.IsDarkTheme();

    // Los colores del estado se calculan por tema: si cambia, se reconstruyen las filas
    private void OnThemeChanged(object? sender, AppThemeChangedEventArgs e)
    {
        MainThread.BeginInvokeOnMainThread(() =>
        {
            var dtos = _todas.Select(x => x.Dto).ToList();
            _todas.Clear();
            foreach (var d in dtos) _todas.Add(new SugerenciaItem(d, EsOscuro()));
            AplicarFiltro();
        });
    }

    private async void CargarSugerencias()
    {
        LoadingIndicator.IsRunning = true;
        LoadingIndicator.IsVisible = true;
        _todas.Clear();
        AplicarFiltro();

        try
        {
            var items = await _vm.CargarSugerenciasAsync(_idProyecto);
            bool oscuro = EsOscuro();
            foreach (var item in items)
                _todas.Add(new SugerenciaItem(item, oscuro));
        }
        finally
        {
            LoadingIndicator.IsRunning = false;
            LoadingIndicator.IsVisible = false;
            AplicarFiltro();
        }
    }

    // ---- Pestañas ----

    private void OnTabTapped(object? sender, EventArgs e)
    {
        if (ReferenceEquals(sender, TabTodas)) _vm.SelectedTab = 0;
        else if (ReferenceEquals(sender, TabRevision)) _vm.SelectedTab = 1;
        else if (ReferenceEquals(sender, TabAprobadas)) _vm.SelectedTab = 2;
        else return;

        try { HapticFeedback.Default.Perform(HapticFeedbackType.Click); } catch { }
        ActualizarTabs();
        AplicarFiltro();
    }

    private void ActualizarTabs()
    {
        EstiloTab(TabTodas, LblTodas, _vm.SelectedTab == 0);
        EstiloTab(TabRevision, LblRevision, _vm.SelectedTab == 1);
        EstiloTab(TabAprobadas, LblAprobadas, _vm.SelectedTab == 2);
    }

    private static void EstiloTab(Border tab, Label label, bool activa)
    {
        label.FontAttributes = FontAttributes.Bold;
        if (activa)
        {
            tab.SetAppThemeColor(VisualElement.BackgroundColorProperty, Color.FromArgb("#D2E0FE"), Color.FromArgb("#3C4961"));
            label.SetAppThemeColor(Label.TextColorProperty, Color.FromArgb("#002753"), Color.FromArgb("#A9C7FF"));
        }
        else
        {
            tab.SetAppThemeColor(VisualElement.BackgroundColorProperty, Colors.Transparent, Colors.Transparent);
            label.SetAppThemeColor(Label.TextColorProperty, Color.FromArgb("#434750"), Color.FromArgb("#C3C6D1"));
        }
    }

    private void AplicarFiltro()
    {
        var lista = SuggestionsViewModel.FiltrarPorTab(_todas, _vm.SelectedTab, it => it.EstadoKey);

        for (int i = 0; i < lista.Count; i++) lista[i].MostrarDivisor = i < lista.Count - 1;

        _visibles.Clear();
        foreach (var it in lista) _visibles.Add(it);

        _vm.ActualizarEstado(_todas.Count, lista.Count);
        CountLabel.Text = _vm.CountText;
        ListCard.IsVisible = _vm.HasVisible;
        EmptyState.IsVisible = !_vm.HasVisible && !_vm.IsBusy;
    }

    // ---- Cerrar ----

    private async void OnCloseClicked(object? sender, EventArgs e)
    {
        await Navigation.PopModalAsync();
    }

    private void OnPreviewSuggestionImageTapped(object? sender, TappedEventArgs e)
    {
        if (e.Parameter is not string url || string.IsNullOrWhiteSpace(url)) return;
        LightboxImage.Source = url;
        PhotoLightboxOverlay.IsVisible = true;
    }

    private void OnCloseLightboxTapped(object? sender, TappedEventArgs e)
    {
        PhotoLightboxOverlay.IsVisible = false;
        LightboxImage.Source = null;
    }

    // ---- Hoja "Enviar idea" ----

    private async void OnNewSuggestionClicked(object? sender, EventArgs e)
    {
        EntryTitulo.Text = "";
        EntryDesc.Text = "";
        _fotoIdeaSeleccionada = null;
        LblAttachIdeaPhoto.Text = "Adjuntar foto de referencia (opcional)";

        SheetBackdrop.IsVisible = true;
        SheetBackdrop.InputTransparent = false;
        await SheetBackdrop.FadeToAsync(1, 200);
        NewSuggestionSheet.IsVisible = true;
        await NewSuggestionSheet.TranslateToAsync(0, 0, 250, Easing.SpringOut);
        await NewSuggestionSheet.FadeToAsync(1, 250);
    }

    private async void OnPickIdeaPhotoTapped(object? sender, TappedEventArgs e)
    {
        var foto = await UiHelper.PickValidatedImageAsync("Adjuntar foto de referencia");
        if (foto == null) return;

        _fotoIdeaSeleccionada = foto;
        LblAttachIdeaPhoto.Text = $"Adjunta: {foto.FileName}";
    }

    private async void OnCloseSheetClicked(object? sender, EventArgs e)
    {
        await CloseSheetAsync();
    }

    private async Task CloseSheetAsync()
    {
        _fotoIdeaSeleccionada = null;
        SheetBackdrop.InputTransparent = true;
        await Task.WhenAll(
            NewSuggestionSheet.TranslateToAsync(0, 500, 250, Easing.CubicIn),
            NewSuggestionSheet.FadeToAsync(0, 250),
            SheetBackdrop.FadeToAsync(0, 200)
        );
        NewSuggestionSheet.IsVisible = false;
        SheetBackdrop.IsVisible = false;
    }

    private async void OnSubmitSuggestionClicked(object? sender, EventArgs e)
    {
        if (string.IsNullOrWhiteSpace(EntryTitulo.Text) || string.IsNullOrWhiteSpace(EntryDesc.Text))
        {
            await AlertService.ShowAlertAsync("Aviso", "Debes ingresar un título y descripción.", "OK");
            return;
        }

        LoadingIndicator.IsRunning = true;
        LoadingIndicator.IsVisible = true;
        var (success, msg, data) = await _vm.EnviarSugerenciaAsync(
            _idProyecto,
            UserSession.Idusuario,
            EntryTitulo.Text,
            EntryDesc.Text,
            _fotoIdeaSeleccionada);
        LoadingIndicator.IsRunning = false;
        LoadingIndicator.IsVisible = false;

        if (success && data != null)
        {
            _todas.Insert(0, new SugerenciaItem(data, EsOscuro()));
            AplicarFiltro();
            await CloseSheetAsync();
        }
        else
        {
            await AlertService.ShowAlertAsync("Error", msg, "OK");
        }
    }

    // ---- Aprobar / Rechazar (solo arquitecto) ----

    private async void OnApproveClicked(object? sender, EventArgs e)
    {
        if (sender is Button btn && btn.CommandParameter is SugerenciaItem item)
            await UpdateEstado(item, "Aprobada");
    }

    private async void OnRejectClicked(object? sender, EventArgs e)
    {
        if (sender is Button btn && btn.CommandParameter is SugerenciaItem item)
            await UpdateEstado(item, "Rechazada");
    }

    private async Task UpdateEstado(SugerenciaItem item, string nuevoEstado)
    {
        if (!UserSession.EsArquitecto) return;

        LoadingIndicator.IsRunning = true;
        LoadingIndicator.IsVisible = true;
        var (success, msg) = await _vm.ActualizarEstadoAsync(item.Dto.Idsugerencia, nuevoEstado);
        LoadingIndicator.IsRunning = false;
        LoadingIndicator.IsVisible = false;

        if (success)
        {
            item.Dto.Estado = nuevoEstado;
            int idx = _todas.FindIndex(x => x.Dto.Idsugerencia == item.Dto.Idsugerencia);
            if (idx >= 0) _todas[idx] = new SugerenciaItem(item.Dto, EsOscuro());
            AplicarFiltro();
        }
        else
        {
            await AlertService.ShowAlertAsync("Error", msg, "OK");
        }
    }
}