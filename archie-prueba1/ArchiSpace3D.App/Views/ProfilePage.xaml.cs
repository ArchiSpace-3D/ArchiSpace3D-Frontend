using System.Collections.ObjectModel;
using ArchiSpace3D.Models;
using ArchiSpace3D.Services;

namespace ArchiSpace3D.Views;

public partial class ProfilePage : ContentPage
{
    private readonly ObservableCollection<ProyectoDto> _proyectos = new();
    private readonly ObservableCollection<MedicionDto> _mediciones = new();
    private readonly ObservableCollection<ProyectoDto> _salas = new();
    private readonly ObservableCollection<SugerenciaDto> _sugerencias = new();
    private int _currentTab = 1;

    public ProfilePage()
    {
        InitializeComponent();

        BindableLayout.SetItemsSource(SuggestionsListLayout, _sugerencias);
        BindableLayout.SetItemsSource(MeasurementsListLayout, _mediciones);
        BindableLayout.SetItemsSource(RoomsListLayout, _salas);
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        SetTab(_currentTab);
        CargarDatosUsuarioUI();
        await CargarDatosAsync();

        await Task.WhenAll(
            MainScroll.FadeToAsync(1, 500, Easing.CubicOut),
            MainScroll.TranslateToAsync(0, 0, 500, Easing.CubicOut)
        );
    }

    private void CargarDatosUsuarioUI()
    {
        NombreUsuarioLabel.Text = UserSession.NombreCompleto;
        EmailUsuarioLabel.Text = UserSession.Email;
        RolBadgeLabel.Text = "Cliente";

        AvatarInitialsLabel.Text = !string.IsNullOrEmpty(UserSession.Nombre)
            ? UserSession.Nombre[..1].ToUpperInvariant()
            : "C";

        if (!string.IsNullOrEmpty(UserSession.Avatarurl))
        {
            AvatarInitialsLabel.IsVisible = false;
            ProfileImage.IsVisible = true;
            ProfileImage.Source = UserSession.Avatarurl;
        }
        else
        {
            AvatarInitialsLabel.IsVisible = true;
            ProfileImage.IsVisible = false;
        }
    }

    private async Task CargarDatosAsync()
    {
        try
        {
            var proyectos = await ApiService.GetProyectosByClienteAsync(UserSession.Idusuario);

            _proyectos.Clear();
            foreach (var p in proyectos) _proyectos.Add(p);

            _salas.Clear();
            foreach (var p in proyectos.Where(x => x.TieneSala))
                _salas.Add(p);

            var activity = await StudioDataService.EnrichProjectsActivityAsync(proyectos, architectSummaryStyle: false);

            _mediciones.Clear();
            foreach (var m in activity.Mediciones) _mediciones.Add(m);

            _sugerencias.Clear();
            foreach (var s in activity.Sugerencias) _sugerencias.Add(s);

            LblStat1Value.Text = _proyectos.Count.ToString();
            LblStat2Value.Text = _salas.Count.ToString();
            LblStat3Value.Text = _mediciones.Count.ToString();

            LblEmptySugerencias.Text = "Aún no has enviado sugerencias en tus proyectos";
            LblEmptySalas.Text = "Los proyectos con sala activa aparecerán aquí";
            ActualizarEmptyStates();
        }
        catch (Exception ex)
        {
            await ShowToastAsync($"Error al cargar: {ex.Message}");
        }
    }

    private void ActualizarEmptyStates()
    {
        SuggestionsListLayout.IsVisible = _sugerencias.Count > 0;
        EmptySugerenciasView.IsVisible = _sugerencias.Count == 0;

        MeasurementsListLayout.IsVisible = _mediciones.Count > 0;
        EmptyMedicionesView.IsVisible = _mediciones.Count == 0;

        RoomsListLayout.IsVisible = _salas.Count > 0;
        EmptySalasView.IsVisible = _salas.Count == 0;
    }

    private void OnTab1Tapped(object? sender, TappedEventArgs e) => SetTab(1);
    private void OnTab2Tapped(object? sender, TappedEventArgs e) => SetTab(2);
    private void OnTab3Tapped(object? sender, TappedEventArgs e) => SetTab(3);

    private void SetTab(int tab)
    {
        _currentTab = tab;
        bool isDark = UiHelper.IsDarkTheme();

        Tab1Container.IsVisible = tab == 1;
        Tab2Container.IsVisible = tab == 2;
        Tab3Container.IsVisible = tab == 3;
        ActualizarEmptyStates();

        Tab1Icon.Source = tab == 1
            ? (isDark ? "ic_suggestions_active_white.svg" : "ic_suggestions_active.svg")
            : "ic_suggestions_inactive.svg";
        Tab2Icon.Source = tab == 2
            ? (isDark ? "ic_measure_active_white.svg" : "ic_measure_active.svg")
            : "ic_measure_inactive.svg";
        Tab3Icon.Source = tab == 3
            ? (isDark ? "ic_rooms_active_white.svg" : "ic_rooms_active.svg")
            : "ic_rooms_inactive.svg";

        Tab1Underline.IsVisible = tab == 1;
        Tab2Underline.IsVisible = tab == 2;
        Tab3Underline.IsVisible = tab == 3;
    }

    private async void OnCopyRoomCodeTapped(object? sender, TappedEventArgs e)
    {
        if (e.Parameter is not ProyectoDto proyecto) return;
        if (string.IsNullOrWhiteSpace(proyecto.Codigosalaactiva))
        {
            await ShowToastAsync("Esta sala no tiene código activo");
            return;
        }

        await Clipboard.Default.SetTextAsync(proyecto.Codigosalaactiva);
        await ShowToastAsync($"Código copiado: {proyecto.Codigosalaactiva}");
    }

    // ====================== MENÚ ======================
    private async void OnOpenMenuSheetClicked(object? sender, TappedEventArgs e)
    {
        BuildMenuItems();
        await UiHelper.OpenSheetAsync(MenuBackdrop, MenuSheetModal);
    }

    private async void OnCloseMenuSheetClicked(object? sender, EventArgs e) =>
        await UiHelper.CloseSheetAsync(MenuBackdrop, MenuSheetModal, 600);

    private async void OnCloseMenuSheetTapped(object? sender, TappedEventArgs e) =>
        await UiHelper.CloseSheetAsync(MenuBackdrop, MenuSheetModal, 600);

    private void BuildMenuItems()
    {
        MenuItemsStack.Children.Clear();
        bool isDark = UiHelper.IsDarkTheme();

        var items = new List<(string Icon, string Text, Func<Task> Action, bool IsDanger)>
        {
            (isDark ? "ic_edit_white.svg" : "ic_edit.svg", "Editar perfil",
                () => { OnEditProfileClicked(null, EventArgs.Empty); return Task.CompletedTask; }, false),
            (isDark ? "ic_sun.svg" : "ic_moon_dark.svg", isDark ? "Cambiar a modo claro" : "Cambiar a modo oscuro",
                () =>
                {
                    UiHelper.SetAppDarkMode(!isDark);
                    SetTab(_currentTab);
                    return Task.CompletedTask;
                }, false),
            (isDark ? "ic_ruler_white.svg" : "ic_ruler.svg", "Mediciones del proyecto",
                () => Shell.Current.GoToAsync("//MeasureARPage"), false),
            ("ic_logout.svg", "Cerrar sesión", async () =>
            {
                bool confirm = await AlertService.ShowAlertAsync("Cerrar Sesión", "¿Deseas cerrar tu sesión actual?", "Salir", "Cancelar");
                if (confirm)
                {
                    await UserSession.ClearSession();
                    App.SetRootPage(new LoginPage());
                }
            }, true)
        };

        foreach (var item in items)
            MenuItemsStack.Children.Add(BuildMenuItem(item.Icon, item.Text, item.Action, item.IsDanger));
    }

    private View BuildMenuItem(string icon, string text, Func<Task> action, bool isDanger)
    {
        bool isDark = UiHelper.IsDarkTheme();
        var row = new Grid
        {
            ColumnDefinitions = new ColumnDefinitionCollection
            {
                new ColumnDefinition { Width = GridLength.Auto },
                new ColumnDefinition { Width = GridLength.Star }
            },
            Padding = new Thickness(20, 14),
            ColumnSpacing = 16
        };

        row.Children.Add(new Image { Source = icon, WidthRequest = 22, HeightRequest = 22, VerticalOptions = LayoutOptions.Center });

        var label = new Label
        {
            Text = text,
            FontSize = 15,
            VerticalOptions = LayoutOptions.Center,
            TextColor = isDanger
                ? Color.FromArgb("#FF3B30")
                : Color.FromArgb(isDark ? "#FFFFFF" : "#000000")
        };
        Grid.SetColumn(label, 1);
        row.Children.Add(label);

        var border = new Border { BackgroundColor = Colors.Transparent, StrokeThickness = 0, Content = row };
        var tap = new TapGestureRecognizer();
        tap.Tapped += async (_, _) =>
        {
            await UiHelper.CloseSheetAsync(MenuBackdrop, MenuSheetModal, 600);
            await action();
        };
        border.GestureRecognizers.Add(tap);
        return border;
    }

    // ====================== EDITAR PERFIL ======================
    private async void OnEditProfileClicked(object? sender, EventArgs e)
    {
        EditNombreEntry.Text = UserSession.Nombre;
        EditApellidoEntry.Text = UserSession.Apellido;
        EditTelefonoEntry.Text = UserSession.Telefono;
        EditDireccionEntry.Text = UserSession.Direccion;
        EditDocumentoEntry.Text = UserSession.Numerodocumento;
        EditNuevaContrasenaEntry.Text = string.Empty;

        await UiHelper.OpenSheetAsync(EditProfileBackdrop, EditProfileSheetModal);
    }

    private async void OnCloseEditProfileSheetClicked(object? sender, EventArgs e) =>
        await UiHelper.CloseSheetAsync(EditProfileBackdrop, EditProfileSheetModal, 800);

    private async void OnCloseEditProfileSheetTapped(object? sender, TappedEventArgs e) =>
        await UiHelper.CloseSheetAsync(EditProfileBackdrop, EditProfileSheetModal, 800);

    private async void OnSubmitEditProfileClicked(object? sender, EventArgs e) => await SubmitEditProfileAsync();
    private async void OnSubmitEditProfileTapped(object? sender, TappedEventArgs e) => await SubmitEditProfileAsync();

    private async Task SubmitEditProfileAsync()
    {
        var (ok, msg) = await StudioDataService.ActualizarPerfilActualAsync(
            EditNombreEntry.Text ?? string.Empty,
            EditApellidoEntry.Text,
            EditTelefonoEntry.Text,
            EditDireccionEntry.Text,
            EditDocumentoEntry.Text,
            EditNuevaContrasenaEntry.Text);

        if (ok)
        {
            CargarDatosUsuarioUI();
            await UiHelper.CloseSheetAsync(EditProfileBackdrop, EditProfileSheetModal, 800);
            await ShowToastAsync(msg);
        }
        else
        {
            await AlertService.ShowAlertAsync("Aviso", msg, "OK");
        }
    }

    private async void OnUploadProfilePictureClicked(object? sender, TappedEventArgs e)
    {
        try
        {
            var (ok, cancelled, msg) = await StudioDataService.SubirAvatarActualAsync(ProfileImage, AvatarInitialsLabel);
            if (cancelled) return;

            if (ok)
            {
                CargarDatosUsuarioUI();
                await ShowToastAsync("Foto de perfil actualizada");
            }
            else
            {
                await AlertService.ShowAlertAsync("Error", $"No se pudo guardar la foto: {msg}", "OK");
            }
        }
        catch (Exception ex)
        {
            await AlertService.ShowAlertAsync("Error", $"No se pudo subir la foto: {ex.Message}", "OK");
        }
    }

    private async void OnShareProfileClicked(object? sender, EventArgs e)
    {
        await Share.Default.RequestAsync(new ShareTextRequest
        {
            Title = "Compartir perfil",
            Text = $"Perfil ArchiSpace: {UserSession.NombreCompleto} ({UserSession.Email})"
        });
    }

    private Task ShowToastAsync(string message) =>
        UiHelper.ShowToastAsync(AppleToast, AppleToastMessage, message);
}
