using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using ArchiSpace3D.Helpers;
using ArchiSpace3D.Models;
using ArchiSpace3D.Services;
using Microsoft.Maui.ApplicationModel.DataTransfer;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Devices;
using Microsoft.Maui.Media;
using Microsoft.Maui.Storage;

namespace ArchiSpace3D.Views;

public partial class ProfilePage : ContentPage
{
    private readonly ObservableCollection<ProyectoDto> _proyectos = new();
    private readonly ObservableCollection<MedicionDto> _mediciones = new();
    private readonly ObservableCollection<ProyectoDto> _salas = new();
    private readonly ObservableCollection<SugerenciaDto> _sugerencias = new();
    private int _currentTab = 1;
    private int _cacheVer = -1;
    private DateTime _lastLoadUtc = DateTime.MinValue;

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

        bool esArquitecto = UserSession.EsArquitecto;
        MainScroll.IsVisible = esArquitecto;
        ClientProfileLayout.IsVisible = !esArquitecto;   // vista propia del cliente
        BtnManageUsers.IsVisible = esArquitecto;
        ProfileActionsGrid.ColumnDefinitions.Clear();
        ProfileActionsGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Star });
        ProfileActionsGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Star });
        if (esArquitecto)
            ProfileActionsGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        SetTab(_currentTab);
        CargarDatosUsuarioUI();

        bool cacheFresh = _cacheVer == UiListHelper.CacheVersion &&
                          _lastLoadUtc != DateTime.MinValue &&
                          (DateTime.UtcNow - _lastLoadUtc).TotalSeconds < 30;
        if (!cacheFresh)
            await CargarDatosAsync();
        else
        {
            SetTab(_currentTab);
            if (!esArquitecto) ActualizarPerfilCliente();
        }
    }

    private void CargarDatosUsuarioUI()
    {
        string nombreCompleto = string.IsNullOrWhiteSpace(UserSession.Apellido)
            ? UserSession.Nombre
            : $"{UserSession.Nombre} {UserSession.Apellido}";

        NombreUsuarioLabel.Text = string.IsNullOrWhiteSpace(nombreCompleto) ? "Usuario" : nombreCompleto;
        EmailUsuarioLabel.Text = UserSession.Email;
        RolBadgeLabel.Text = UserSession.EsArquitecto ? "Arquitecto" : "Cliente";

        string inicial = !string.IsNullOrEmpty(UserSession.Nombre)
            ? UserSession.Nombre.Substring(0, 1).ToUpperInvariant()
            : "U";
        AvatarInitialsLabel.Text = inicial;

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

        if (!UserSession.EsArquitecto) ActualizarCabeceraCliente();   // NUEVO
    }

    private async Task CargarDatosAsync()
    {
        try
        {
            bool esArquitecto = UserSession.EsArquitecto;

            var proyectos = esArquitecto
                ? await ApiService.GetProyectosByArquitectoAsync(UserSession.Idusuario)
                : await ApiService.GetProyectosByClienteAsync(UserSession.Idusuario);

            _proyectos.Clear();
            foreach (var p in proyectos) _proyectos.Add(p);

            // Salas = proyectos con código de sala activa
            _salas.Clear();
            foreach (var p in proyectos.Where(x => !string.IsNullOrWhiteSpace(x.Codigosalaactiva)))
                _salas.Add(p);

            // Mediciones y Sugerencias de todos los proyectos del usuario (en paralelo para carga rápida)
            _mediciones.Clear();
            _sugerencias.Clear();

            var resultados = await Task.WhenAll(proyectos.Select(async proyecto =>
            {
                var medsTask = ApiService.GetMedicionesByProyectoAsync(proyecto.Idproyecto);
                var sugsTask = ApiService.GetSugerenciasByProyectoAsync(proyecto.Idproyecto);
                await Task.WhenAll(medsTask, sugsTask);
                return (meds: medsTask.Result, sugs: sugsTask.Result);
            }));

            foreach (var r in resultados)
            {
                if (r.meds != null) foreach (var m in r.meds) _mediciones.Add(m);
                if (r.sugs != null) foreach (var s in r.sugs) _sugerencias.Add(s);
            }

            _cacheVer = UiListHelper.CacheVersion;
            _lastLoadUtc = DateTime.UtcNow;
            SetTab(_currentTab);
            if (!esArquitecto) ActualizarPerfilCliente();

            // Stats
            LblStat1Value.Text = _proyectos.Count.ToString();
            LblStat1Title.Text = "Proyectos";
            LblStat2Value.Text = _salas.Count.ToString();
            LblStat2Title.Text = "Salas";
            LblStat3Value.Text = _mediciones.Count.ToString();
            LblStat3Title.Text = "Mediciones";

            LblEmptySugerencias.Text = esArquitecto
                ? "Tus clientes aún no han enviado sugerencias"
                : "Aún no has enviado sugerencias en tus proyectos";

            LblEmptySalas.Text = esArquitecto
                ? "Activa una sala desde Inicio para generar el código de cliente"
                : "Los proyectos con sala activa aparecerán aquí";
        }
        catch (Exception ex)
        {
            await ShowToastAsync($"Error al cargar: {ex.Message}");
        }
    }

    private void OnTab1Tapped(object? sender, TappedEventArgs e) => SetTab(1);
    private void OnTab2Tapped(object? sender, TappedEventArgs e) => SetTab(2);
    private void OnTab3Tapped(object? sender, TappedEventArgs e) => SetTab(3);

    private void SetTab(int tab)
    {
        _currentTab = tab;
        bool isDark = Application.Current?.RequestedTheme == AppTheme.Dark;

        SuggestionsListLayout.IsVisible = tab == 1 && _sugerencias.Count > 0;
        EmptySuggestionsView.IsVisible = tab == 1 && _sugerencias.Count == 0;
        MeasurementsListLayout.IsVisible = tab == 2 && _mediciones.Count > 0;
        EmptyMeasurementsView.IsVisible = tab == 2 && _mediciones.Count == 0;
        RoomsListLayout.IsVisible = tab == 3 && _salas.Count > 0;
        EmptyRoomsView.IsVisible = tab == 3 && _salas.Count == 0;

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

    // ====================== COPIAR CÓDIGO DE SALA ======================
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
        VisualElement sheet;
        if (UserSession.EsArquitecto)
        {
            BuildMenuItems();
            sheet = MenuSheetModal;
        }
        else
        {
            BuildClientMenuItems();
            sheet = ClientMenuSheetModal;
        }

        MenuBackdrop.IsVisible = true;
        await MenuBackdrop.FadeToAsync(1, 200);
        sheet.IsVisible = true;
        await Task.WhenAll(
            sheet.FadeToAsync(1, 250),
            sheet.TranslateToAsync(0, 0, 300, Easing.CubicOut)
        );
    }

    private async void OnCloseMenuSheetClicked(object? sender, EventArgs e) => await CloseMenuSheetAsync();
    private async void OnCloseMenuSheetTapped(object? sender, TappedEventArgs e) => await CloseMenuSheetAsync();

    private async Task CloseMenuSheetAsync()
    {
        VisualElement sheet = ClientMenuSheetModal.IsVisible ? ClientMenuSheetModal : MenuSheetModal;
        await Task.WhenAll(
            sheet.FadeToAsync(0, 200),
            sheet.TranslateToAsync(0, 600, 250, Easing.CubicIn)
        );
        sheet.IsVisible = false;
        await MenuBackdrop.FadeToAsync(0, 200);
        MenuBackdrop.IsVisible = false;
    }

    // ====================== MENÚ DEL CLIENTE (hoja compacta) ======================
    private void BuildClientMenuItems()
    {
        ClientMenuItemsStack.Children.Clear();
        bool isDark = Application.Current?.RequestedTheme == AppTheme.Dark;

        var items = new List<MenuItemModel>
        {
            new MenuItemModel
            {
                Icon = isDark ? "ic_edit_white.svg" : "ic_edit.svg",
                Text = "Editar perfil",
                Action = OpenEditProfileAsync
            },
            new MenuItemModel
            {
                Icon = isDark ? "ic_sun.svg" : "ic_moon_dark.svg",
                Text = isDark ? "Cambiar a modo claro" : "Cambiar a modo oscuro",
                Action = () =>
                {
                    bool nuevoOscuro = !isDark;
                    Preferences.Default.Set("dark_mode", nuevoOscuro);
                    if (Application.Current != null)
                        Application.Current.UserAppTheme = nuevoOscuro ? AppTheme.Dark : AppTheme.Light;
                    SetTab(_currentTab);
                    return Task.CompletedTask;
                }
            },
            new MenuItemModel
            {
                Icon = isDark ? "ic_ruler_white.svg" : "ic_ruler.svg",
                Text = "Mediciones del proyecto",
                Action = () => Shell.Current.GoToAsync("//MeasureARPage")
            },
            new MenuItemModel
            {
                Icon = "ic_logout.svg",
                Text = "Cerrar sesión",
                Action = async () =>
                {
                    bool confirm = await AlertService.ShowAlertAsync("Cerrar Sesión", "¿Deseas cerrar tu sesión actual?", "Salir", "Cancelar");
                    if (confirm)
                    {
                        await CerrarSesionCompletaAsync();
                    }
                }
            }
        };

        for (int i = 0; i < items.Count; i++)
        {
            bool esLogout = items[i].Text == "Cerrar sesión";
            ClientMenuItemsStack.Children.Add(BuildClientMenuRow(items[i].Icon, items[i].Text, items[i].Action, esLogout, i > 0));
        }
    }

    private View BuildClientMenuRow(string icon, string text, Func<Task> action, bool danger, bool conLinea)
    {
        bool isDark = Application.Current?.RequestedTheme == AppTheme.Dark;

        var circulo = new Border
        {
            WidthRequest = 34,
            HeightRequest = 34,
            StrokeThickness = 0,
            StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 17 },
            BackgroundColor = danger
                ? Color.FromArgb(isDark ? "#3A2226" : "#FDE8E8")
                : Color.FromArgb(isDark ? "#26304F" : "#EEF1FA"),
            Content = new Image
            {
                Source = icon,
                WidthRequest = 16,
                HeightRequest = 16,
                HorizontalOptions = LayoutOptions.Center,
                VerticalOptions = LayoutOptions.Center
            }
        };

        var etiqueta = new Label
        {
            Text = text,
            FontSize = 13,
            VerticalOptions = LayoutOptions.Center,
            TextColor = danger
                ? Color.FromArgb("#E5484D")
                : Color.FromArgb(isDark ? "#F1F2F8" : "#191B23")
        };

        var chevron = new Label
        {
            Text = "›",
            FontSize = 20,
            VerticalOptions = LayoutOptions.Center,
            TextColor = Color.FromArgb(isDark ? "#8A8FA3" : "#737686")
        };

        var fila = new Grid
        {
            ColumnDefinitions = new ColumnDefinitionCollection
            {
                new ColumnDefinition { Width = GridLength.Auto },
                new ColumnDefinition { Width = GridLength.Star },
                new ColumnDefinition { Width = GridLength.Auto }
            },
            Padding = new Thickness(14, 10),
            ColumnSpacing = 12
        };
        fila.Add(circulo, 0, 0);
        fila.Add(etiqueta, 1, 0);
        fila.Add(chevron, 2, 0);

        var contenedor = new VerticalStackLayout { Spacing = 0 };
        if (conLinea)
        {
            contenedor.Children.Add(new BoxView
            {
                HeightRequest = 1,
                Color = Color.FromArgb(isDark ? "#262A3A" : "#EDEFF9")
            });
        }
        contenedor.Children.Add(fila);

        var tap = new TapGestureRecognizer();
        tap.Tapped += async (s, ev) => { await CloseMenuSheetAsync(); await action(); };
        contenedor.GestureRecognizers.Add(tap);
        return contenedor;
    }

    private void BuildMenuItems()
    {
        MenuItemsStack.Children.Clear();
        bool isDark = Application.Current?.RequestedTheme == AppTheme.Dark;
        var items = new List<MenuItemModel>();

        items.Add(new MenuItemModel
        {
            Icon = isDark ? "ic_edit_white.svg" : "ic_edit.svg",
            Text = "Editar perfil",
            Action = OpenEditProfileAsync
        });

        items.Add(new MenuItemModel
        {
            Icon = isDark ? "ic_sun.svg" : "ic_moon_dark.svg",
            Text = isDark ? "Cambiar a modo claro" : "Cambiar a modo oscuro",
            Action = () =>
            {
                bool nuevoOscuro = !isDark;
                Preferences.Default.Set("dark_mode", nuevoOscuro);
                if (Application.Current != null)
                {
                    Application.Current.UserAppTheme = nuevoOscuro ? AppTheme.Dark : AppTheme.Light;
                }
                SetTab(_currentTab);
                return Task.CompletedTask;
            }
        });

        if (UserSession.EsArquitecto)
        {
            items.Add(new MenuItemModel
            {
                Icon = isDark ? "ic_ruler_white.svg" : "ic_ruler.svg",
                Text = "Mediciones AR",
                Action = () => Shell.Current.GoToAsync("//MeasureARPage")
            });

            items.Add(new MenuItemModel
            {
                Icon = "ic_users.svg",
                Text = "Gestionar clientes",
                Action = () => Navigation.PushModalAsync(new AdminUsersPage())
            });
        }
        else
        {
            items.Add(new MenuItemModel
            {
                Icon = isDark ? "ic_ruler_white.svg" : "ic_ruler.svg",
                Text = "Mediciones del proyecto",
                Action = () => Shell.Current.GoToAsync("//MeasureARPage")
            });
        }

        items.Add(new MenuItemModel
        {
            Icon = "ic_logout.svg",
            Text = "Cerrar sesión",
            Action = async () =>
            {
                bool confirm = await AlertService.ShowAlertAsync("Cerrar Sesión", "¿Deseas cerrar tu sesión actual?", "Salir", "Cancelar");
                if (confirm)
                {
                    await CerrarSesionCompletaAsync();
                }
            }
        });

        foreach (var item in items)
        {
            bool isLogout = item.Text == "Cerrar sesión";
            MenuItemsStack.Children.Add(BuildMenuItem(item.Icon, item.Text, item.Action, isLogout));
        }
    }

    private View BuildMenuItem(string icon, string text, Func<Task> action, bool isDanger = false)
    {
        bool isDark = Application.Current?.RequestedTheme == AppTheme.Dark;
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
        tap.Tapped += async (s, ev) => { await CloseMenuSheetAsync(); await action(); };
        border.GestureRecognizers.Add(tap);
        return border;
    }

    // ====================== CREAR ======================
    private async void OnOpenCreateSheetClicked(object? sender, TappedEventArgs e)
    {
        BuildCreateItems();
        CreateBackdrop.IsVisible = true;
        await CreateBackdrop.FadeToAsync(1, 200);
        CreateSheetModal.IsVisible = true;
        await Task.WhenAll(
            CreateSheetModal.FadeToAsync(1, 250),
            CreateSheetModal.TranslateToAsync(0, 0, 300, Easing.CubicOut)
        );
    }

    private async void OnCloseCreateSheetClicked(object? sender, EventArgs e) => await CloseCreateSheetAsync();
    private async void OnCloseCreateSheetTapped(object? sender, TappedEventArgs e) => await CloseCreateSheetAsync();

    private async Task CloseCreateSheetAsync()
    {
        await Task.WhenAll(
            CreateSheetModal.FadeToAsync(0, 200),
            CreateSheetModal.TranslateToAsync(0, 600, 250, Easing.CubicIn)
        );
        CreateSheetModal.IsVisible = false;
        await CreateBackdrop.FadeToAsync(0, 200);
        CreateBackdrop.IsVisible = false;
    }

    private void BuildCreateItems()
    {
        CreateItemsStack.Children.Clear();
        bool isDark = Application.Current?.RequestedTheme == AppTheme.Dark;
        var items = new List<MenuItemModel>();

        if (UserSession.EsArquitecto)
        {
            items.Add(new MenuItemModel
            {
                Icon = isDark ? "nav_layers_white.svg" : "nav_layers.svg",
                Text = "Proyectos y salas",
                Action = () => Shell.Current.GoToAsync("//DashboardPage")
            });
        }
        else
        {
            items.Add(new MenuItemModel
            {
                Icon = isDark ? "ic_link_white.svg" : "ic_link.svg",
                Text = "Unirse con código",
                Action = () => Shell.Current.GoToAsync("//DashboardPage")
            });
        }

        items.Add(new MenuItemModel
        {
            Icon = isDark ? "ic_ruler_white.svg" : "ic_ruler.svg",
            Text = "Medir con AR",
            Action = () => Shell.Current.GoToAsync("//MeasureARPage")
        });
        items.Add(new MenuItemModel
        {
            Icon = "ic_palette.svg",
            Text = "Plano CAD 2D / 3D",
            Action = () => Shell.Current.GoToAsync("//DesignPage")
        });
        items.Add(new MenuItemModel
        {
            Icon = isDark ? "ic_edit_white.svg" : "ic_edit.svg",
            Text = "Editar perfil",
            Action = OpenEditProfileAsync
        });

        foreach (var item in items)
            CreateItemsStack.Children.Add(BuildSheetItem(item.Icon, item.Text, item.Action));
    }

    private View BuildSheetItem(string icon, string text, Func<Task> action)
    {
        bool isDark = Application.Current?.RequestedTheme == AppTheme.Dark;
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
            TextColor = Color.FromArgb(isDark ? "#FFFFFF" : "#000000")
        };
        Grid.SetColumn(label, 1);
        row.Children.Add(label);

        var border = new Border { BackgroundColor = Colors.Transparent, StrokeThickness = 0, Content = row };
        var tap = new TapGestureRecognizer();
        tap.Tapped += async (s, ev) => { await CloseCreateSheetAsync(); await action(); };
        border.GestureRecognizers.Add(tap);
        return border;
    }

    private async Task CerrarSesionCompletaAsync()
    {
        NotificationSyncService.ResetSessionState();
        UiListHelper.InvalidateDataCache();
        try { await SignalRService.DisconnectAsync(); } catch { }
        await UserSession.ClearSession();
        Application.Current!.Windows[0].Page = new LoginPage();
    }

    // ====================== EDITAR PERFIL ======================
    private async void OnEditProfileClicked(object? sender, EventArgs e) => await OpenEditProfileAsync();

    private async Task OpenEditProfileAsync()
    {
        EditNombreEntry.Text = UserSession.Nombre;
        EditApellidoEntry.Text = UserSession.Apellido;
        EditTelefonoEntry.Text = UserSession.Telefono;
        EditDireccionEntry.Text = UserSession.Direccion;
        EditDocumentoEntry.Text = UserSession.Numerodocumento;
        EditNuevaContrasenaEntry.Text = string.Empty;

        EditProfileBackdrop.IsVisible = true;
        await EditProfileBackdrop.FadeToAsync(1, 200);
        EditProfileSheetModal.IsVisible = true;
        await Task.WhenAll(
            EditProfileSheetModal.FadeToAsync(1, 250),
            EditProfileSheetModal.TranslateToAsync(0, 0, 300, Easing.CubicOut)
        );
    }

    private async void OnCloseEditProfileSheetClicked(object? sender, EventArgs e) => await CloseEditProfileSheetAsync();
    private async void OnCloseEditProfileSheetTapped(object? sender, TappedEventArgs e) => await CloseEditProfileSheetAsync();

    private async Task CloseEditProfileSheetAsync()
    {
        await Task.WhenAll(
            EditProfileSheetModal.FadeToAsync(0, 200),
            EditProfileSheetModal.TranslateToAsync(0, 800, 250, Easing.CubicIn)
        );
        EditProfileSheetModal.IsVisible = false;
        await EditProfileBackdrop.FadeToAsync(0, 200);
        EditProfileBackdrop.IsVisible = false;
    }

    private async void OnSubmitEditProfileClicked(object? sender, EventArgs e) => await SubmitEditProfileAsync();
    private async void OnSubmitEditProfileTapped(object? sender, TappedEventArgs e) => await SubmitEditProfileAsync();

    private async Task SubmitEditProfileAsync()
    {
        string nombre = EditNombreEntry.Text?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(nombre))
        {
            await AlertService.ShowAlertAsync("Nombre requerido", "El nombre no puede estar vacío.", "Entendido");
            return;
        }

        string? nuevaPass = string.IsNullOrWhiteSpace(EditNuevaContrasenaEntry.Text)
            ? null
            : EditNuevaContrasenaEntry.Text.Trim();

        if (nuevaPass != null && nuevaPass.Length < 6)
        {
            await AlertService.ShowAlertAsync("Contraseña corta", "La nueva contraseña debe tener al menos 6 caracteres.", "Entendido");
            return;
        }

        var req = new ActualizarUsuarioRequest
        {
            Idusuario = UserSession.Idusuario,
            Nombre = nombre,
            Apellido = EditApellidoEntry.Text?.Trim() ?? string.Empty,
            Email = UserSession.Email ?? string.Empty,
            Contrasena = nuevaPass,
            Rol = UserSession.Rol ?? "Cliente",
            Telefono = string.IsNullOrWhiteSpace(EditTelefonoEntry.Text) ? null : EditTelefonoEntry.Text.Trim(),
            Direccion = string.IsNullOrWhiteSpace(EditDireccionEntry.Text) ? null : EditDireccionEntry.Text.Trim(),
            Tipodocumento = UserSession.Tipodocumento,
            Numerodocumento = string.IsNullOrWhiteSpace(EditDocumentoEntry.Text) ? null : EditDocumentoEntry.Text.Trim(),
            Avatarurl = UserSession.Avatarurl
        };

        var res = await ApiService.ActualizarUsuarioAsync(UserSession.Idusuario, req);
        if (res.Success)
        {
            UiListHelper.InvalidateDataCache();
            UserSession.Nombre = req.Nombre;
            UserSession.Apellido = req.Apellido;
            UserSession.Telefono = req.Telefono;
            UserSession.Direccion = req.Direccion;
            UserSession.Numerodocumento = req.Numerodocumento;
            await UserSession.PersistCurrentFieldsAsync();

            CargarDatosUsuarioUI();
            await CloseEditProfileSheetAsync();
            await ShowToastAsync("Perfil actualizado");
        }
        else
        {
            await AlertService.ShowAlertAsync("Error", res.Message, "OK");
        }
    }

    // ====================== SUBIR AVATAR ======================
    private async void OnUploadProfilePictureClicked(object? sender, TappedEventArgs e)
    {
        try
        {
            var photos = await MediaPicker.Default.PickPhotosAsync(new MediaPickerOptions { Title = "Selecciona una foto de perfil" });
            var photo = photos?.FirstOrDefault();
            if (photo == null) return;

            AvatarInitialsLabel.IsVisible = false;
            ProfileImage.IsVisible = true;

            using (var streamForUi = await photo.OpenReadAsync())
            {
                var memoryStreamUi = new MemoryStream();
                await streamForUi.CopyToAsync(memoryStreamUi);
                memoryStreamUi.Position = 0;
                ProfileImage.Source = ImageSource.FromStream(() => memoryStreamUi);
            }

            var (ok, msg) = await ApiService.SubirAvatarUsuarioAsync(UserSession.Idusuario, photo);
            if (ok)
            {
                UiListHelper.InvalidateDataCache();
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
            Text = $"Perfil ArchiSpace: {UserSession.Nombre} {UserSession.Apellido} ({UserSession.Email})"
        });
    }

    private async void OnManageUsersClicked(object? sender, TappedEventArgs e)
    {
        if (!UserSession.EsArquitecto) return;
        await Navigation.PushModalAsync(new AdminUsersPage());
    }

    // ====================== PERFIL DEL CLIENTE ======================
    private void ActualizarCabeceraCliente()
    {
        string nombre = string.IsNullOrWhiteSpace(UserSession.Apellido)
            ? UserSession.Nombre
            : $"{UserSession.Nombre} {UserSession.Apellido}";

        ClientNombreLabel.Text = string.IsNullOrWhiteSpace(nombre) ? "Usuario" : nombre;
        ClientEmailLabel.Text = UserSession.Email ?? "";
        ClientAvatarInicial.Text = !string.IsNullOrEmpty(UserSession.Nombre)
            ? UserSession.Nombre.Substring(0, 1).ToUpperInvariant() : "U";

        bool tieneAvatar = !string.IsNullOrEmpty(UserSession.Avatarurl);
        ClientAvatarImage.IsVisible = tieneAvatar;
        ClientAvatarInicial.IsVisible = !tieneAvatar;
        if (tieneAvatar) ClientAvatarImage.Source = UserSession.Avatarurl;
    }

    private static bool EstadoContiene(string? estado, string raiz) =>
        (estado ?? "").Contains(raiz, StringComparison.OrdinalIgnoreCase);

    private static string TiempoRelativo(DateTime? fecha)
    {
        if (fecha == null) return "";
        var d = DateTime.Now - fecha.Value;
        if (d.TotalMinutes < 1) return "Ahora";
        if (d.TotalHours < 1) return $"Hace {(int)d.TotalMinutes} min";
        if (d.TotalDays < 1) return $"Hace {(int)d.TotalHours} h";
        if (d.TotalDays < 7) return $"Hace {(int)d.TotalDays} día{((int)d.TotalDays == 1 ? "" : "s")}";
        return fecha.Value.ToString("d MMM", new CultureInfo("es-CO"));
    }

    private void ActualizarPerfilCliente()
    {
        ActualizarCabeceraCliente();

        // Personas con acceso = arquitectos vinculados a mis proyectos
        int invitados = _proyectos
            .Where(p => p.Idarquitecto.HasValue && p.Idarquitecto.Value > 0)
            .Select(p => p.Idarquitecto!.Value)
            .Distinct().Count();

        int aprobados = _sugerencias.Count(s => EstadoContiene(s.Estado, "aprob") || EstadoContiene(s.Estado, "acept"));
        int pendientes = _sugerencias.Count(s => EstadoContiene(s.Estado, "pend"));

        ClientStatInvitados.Text = invitados.ToString();
        ClientStatAprobados.Text = aprobados.ToString();
        ClientStatPendientes.Text = pendientes.ToString();
        ClientAccesoSub.Text = $"{invitados} invitado{(invitados == 1 ? "" : "s")} · Solo lectura";

        var actividad = _sugerencias
            .OrderByDescending(s => s.Fechacreacion)
            .Take(3)
            .Select((s, i) => new PerfilActividadVm
            {
                Titulo = $"Enviaste: {s.Titulo}",
                Subtitulo = $"{TiempoRelativo(s.Fechacreacion)} · {s.Estado}",
                Detalle = $"{s.Titulo}\n\n{s.Descripcion}\n\nEstado: {s.Estado}",
                MostrarLinea = i > 0
            }).ToList();

        BindableLayout.SetItemsSource(ClientActividadStack, actividad);
        ClientActividadVacia.IsVisible = actividad.Count == 0;

        ClientDispositivoSub.Text = $"{DeviceInfo.Current.Model} · Sesión actual";
    }

    private async void OnClientCopiarEnlaceTapped(object? sender, TappedEventArgs e)
    {
        string? codigo = UserSession.ActiveProject?.Codigosalaactiva;
        if (string.IsNullOrWhiteSpace(codigo))
            codigo = _proyectos.FirstOrDefault(p => !string.IsNullOrWhiteSpace(p.Codigosalaactiva))?.Codigosalaactiva;

        if (string.IsNullOrWhiteSpace(codigo))
        {
            await ShowToastAsync("No hay un enlace disponible aún");
            return;
        }

        await Clipboard.Default.SetTextAsync(codigo);
        await ShowToastAsync($"Copiado: {codigo}");
    }

    private void OnClientCompartirTapped(object? sender, TappedEventArgs e) =>
        OnShareProfileClicked(null, EventArgs.Empty);

    private async void OnClientActividadTapped(object? sender, TappedEventArgs e)
    {
        if (e.Parameter is not PerfilActividadVm vm) return;
        await AlertService.ShowAlertAsync("Detalle", vm.Detalle, "OK");
    }

    private async void OnClientAccesoTapped(object? sender, TappedEventArgs e)
    {
        await Shell.Current.GoToAsync("//ClientsPage");
    }

    private async void OnClientDispositivoTapped(object? sender, TappedEventArgs e)
    {
        await AlertService.ShowAlertAsync("Dispositivo actual",
            $"{DeviceInfo.Current.Manufacturer} {DeviceInfo.Current.Model}\n{DeviceInfo.Current.Platform} {DeviceInfo.Current.VersionString}\nSesión actual",
            "OK");
    }

    // ====================== TOAST ======================
    private Task ShowToastAsync(string message) =>
        UiHelper.ShowToastAsync(AppleToast, AppleToastMessage, message);

    private class MenuItemModel
    {
        public string Icon { get; set; } = string.Empty;
        public string Text { get; set; } = string.Empty;
        public Func<Task> Action { get; set; } = () => Task.CompletedTask;
    }
}

// ─── Modelo de presentación del perfil del cliente ───
public class PerfilActividadVm
{
    public string Titulo { get; set; } = "";
    public string Subtitulo { get; set; } = "";
    public string Detalle { get; set; } = "";
    public bool MostrarLinea { get; set; }
}
