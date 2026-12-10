using System.Collections.ObjectModel;
using ArchiSpace3D.Models;
using ArchiSpace3D.Services;

namespace ArchiSpace3D.Views.Architect;

public partial class ArchitectProfilePage : ContentPage
{
    private List<ProyectoDto> _salas = new();
    private bool _initializingSwitch;
    private int _loadedCacheVersion = -1;
    private DateTime _lastLoadedUtc = DateTime.MinValue;

    public ArchitectProfilePage()
    {
        InitializeComponent();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        _initializingSwitch = true;
        DarkModeSwitch.IsToggled = UiHelper.IsDarkTheme();
        _initializingSwitch = false;

        CargarDatosUsuarioUI();

        bool cacheFresh = _loadedCacheVersion == Helpers.UiListHelper.CacheVersion &&
                          _lastLoadedUtc != DateTime.MinValue &&
                          (DateTime.UtcNow - _lastLoadedUtc).TotalSeconds < 30;
        if (!cacheFresh)
            await CargarEstadisticasEstudioAsync();
    }

    private void CargarDatosUsuarioUI()
    {
        NombreUsuarioLabel.Text = UserSession.NombreCompleto;
        EmailUsuarioLabel.Text = UserSession.Email;

        AvatarInitialsLabel.Text = !string.IsNullOrEmpty(UserSession.Nombre)
            ? UserSession.Nombre[..1].ToUpperInvariant()
            : "A";

        if (!string.IsNullOrWhiteSpace(UserSession.Avatarurl))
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

    private async Task CargarEstadisticasEstudioAsync()
    {
        try
        {
            var resumenes = await ApiService.GetProyectosResumenAsync();
            if (resumenes != null)
            {
                _salas = resumenes
                    .Where(r => !string.IsNullOrWhiteSpace(r.Codigosalaactiva))
                    .Select(r => r.ToProyectoDto(architectStyle: true))
                    .ToList();

                Helpers.UiListHelper.ReplaceBindableItems(RoomsListLayout, _salas);
                EmptyRoomsState.IsVisible = _salas.Count == 0;

                LblStatProyectos.Text = resumenes.Count.ToString();
                LblStatSalas.Text = _salas.Count.ToString();
                LblStatMediciones.Text = resumenes.Sum(r => r.MedicionesCount).ToString();
                LblStatSugerencias.Text = resumenes.Sum(r => r.SugerenciasCount).ToString();
            }
            else
            {
                var proyectos = await ApiService.GetProyectosByArquitectoAsync(UserSession.Idusuario);
                _salas = proyectos.Where(x => x.TieneSala).ToList();
                Helpers.UiListHelper.ReplaceBindableItems(RoomsListLayout, _salas);
                EmptyRoomsState.IsVisible = _salas.Count == 0;

                var activity = await StudioDataService.EnrichProjectsActivityAsync(proyectos, architectSummaryStyle: true);
                LblStatProyectos.Text = proyectos.Count.ToString();
                LblStatSalas.Text = _salas.Count.ToString();
                LblStatMediciones.Text = activity.TotalMediciones.ToString();
                LblStatSugerencias.Text = activity.TotalSugerencias.ToString();
            }

            _loadedCacheVersion = Helpers.UiListHelper.CacheVersion;
            _lastLoadedUtc = DateTime.UtcNow;
        }
        catch { }
    }

    private void OnDarkModeToggled(object? sender, ToggledEventArgs e)
    {
        if (_initializingSwitch) return;
        UiHelper.SetAppDarkMode(e.Value);
    }

    private async void OnOpenRoomsSheetClicked(object? sender, TappedEventArgs e) =>
        await UiHelper.OpenSheetAsync(RoomsBackdrop, RoomsSheetModal);

    private async void OnCloseRoomsSheetTapped(object? sender, TappedEventArgs e) =>
        await UiHelper.CloseSheetAsync(RoomsBackdrop, RoomsSheetModal, 520);

    private async void OnCopyRoomCodeTapped(object? sender, TappedEventArgs e)
    {
        if (e.Parameter is not ProyectoDto p || string.IsNullOrWhiteSpace(p.Codigosalaactiva)) return;
        await Clipboard.Default.SetTextAsync(p.Codigosalaactiva);
        await UiHelper.ShowToastAsync(AppleToast, AppleToastMessage, $"Código copiado: {p.Codigosalaactiva}");
    }

    private async void OnManageUsersClicked(object? sender, TappedEventArgs e) =>
        await Navigation.PushModalAsync(new AdminUsersPage());

    private async void OnNotificationsClicked(object? sender, TappedEventArgs e) =>
        await Navigation.PushModalAsync(new NotificationsPage());

    private async void OnShareProfileClicked(object? sender, TappedEventArgs e)
    {
        await Share.Default.RequestAsync(new ShareTextRequest
        {
            Title = "Compartir perfil profesional",
            Text = $"Arquitecto ArchiSpace: {UserSession.NombreCompleto} ({UserSession.Email})"
        });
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
                await UiHelper.ShowToastAsync(AppleToast, AppleToastMessage, msg);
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

    private async void OnCloseEditProfileTapped(object? sender, TappedEventArgs e) =>
        await UiHelper.CloseSheetAsync(EditProfileBackdrop, EditProfileSheetModal, 640);

    private async void OnSubmitEditProfileTapped(object? sender, TappedEventArgs e) => await SubmitEditProfileAsync();
    private async void OnSubmitEditProfileClicked(object? sender, EventArgs e) => await SubmitEditProfileAsync();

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
            await UiHelper.CloseSheetAsync(EditProfileBackdrop, EditProfileSheetModal, 640);
            await UiHelper.ShowToastAsync(AppleToast, AppleToastMessage, msg);
        }
        else
        {
            await AlertService.ShowAlertAsync("Aviso", msg, "OK");
        }
    }

    private async void OnLogoutClicked(object? sender, TappedEventArgs e)
    {
        bool confirm = await AlertService.ShowAlertAsync("Cerrar Sesión", "¿Deseas cerrar tu sesión actual?", "Salir", "Cancelar");
        if (!confirm) return;

        await UserSession.ClearSession();
        App.SetRootPage(new LoginPage());
    }
}
