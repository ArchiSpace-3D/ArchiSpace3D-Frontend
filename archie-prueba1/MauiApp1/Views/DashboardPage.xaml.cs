using System.Collections.ObjectModel;
using MauiApp1.Models;
using MauiApp1.Services;

namespace MauiApp1.Views;

public partial class DashboardPage : ContentPage
{
    private readonly ObservableCollection<ProyectoDto> _proyectos = new();
    private bool _subscribedEvents;
    private bool _usedSummaryEndpoint;

    public DashboardPage()
    {
        InitializeComponent();
        ProjectsFeedCollectionView.ItemsSource = _proyectos;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        if (!_subscribedEvents)
        {
            SignalRService.NotificacionRecibida += OnNotificacionTiempoReal;
            if (Application.Current != null)
                Application.Current.RequestedThemeChanged += OnAppThemeChanged;
            _subscribedEvents = true;
        }

        await CargarProyectosAsync();
        LoadRooms();

        await Task.WhenAll(
            MainScroll.FadeToAsync(1, 500, Easing.CubicOut),
            MainScroll.TranslateToAsync(0, 0, 500, Easing.CubicOut)
        );

        if (!_usedSummaryEndpoint)
            _ = CargarResumenesActividadAsync();
        _ = ConectarSalasSignalRAsync();
        await CargarNotificacionesDashAsync();
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        if (_subscribedEvents)
        {
            SignalRService.NotificacionRecibida -= OnNotificacionTiempoReal;
            if (Application.Current != null)
                Application.Current.RequestedThemeChanged -= OnAppThemeChanged;
            _subscribedEvents = false;
        }
    }

    private void OnAppThemeChanged(object? sender, AppThemeChangedEventArgs e)
    {
        LoadRooms();
        _ = CargarNotificacionesDashAsync();
    }

    private async void OnNotificacionTiempoReal(NotificacionDto notif)
    {
        await CargarNotificacionesDashAsync();
        if (!string.IsNullOrWhiteSpace(notif.Mensaje))
            await ShowToastAsync(notif.Mensaje);
    }

    private Task ConectarSalasSignalRAsync() =>
        SignalRService.SyncUserProjectsAsync(_proyectos.Select(p => p.Idproyecto));

    // ====================== SALAS (HISTORIAS TIPO INSTAGRAM) ======================
    private void LoadRooms()
    {
        if (UserSession.ActiveProject != null)
        {
            UserSession.ActiveProject = _proyectos.FirstOrDefault(p => p.Idproyecto == UserSession.ActiveProject.Idproyecto)
                                        ?? _proyectos.FirstOrDefault();
        }
        else if (_proyectos.Count > 0)
        {
            UserSession.ActiveProject = _proyectos.FirstOrDefault();
        }

        RoomsStack.Children.Clear();

        foreach (var proyecto in _proyectos)
        {
            bool isActive = UserSession.ActiveProject != null &&
                            UserSession.ActiveProject.Idproyecto == proyecto.Idproyecto;
            RoomsStack.Children.Add(CreateRoomCircle(proyecto, isActive));
        }
    }

    private View CreateRoomCircle(ProyectoDto proyecto, bool isActive)
    {
        bool isDark = UiHelper.IsDarkTheme();
        bool tieneSala = !string.IsNullOrWhiteSpace(proyecto.Codigosalaactiva);

        var ringColor = isActive
            ? Color.FromArgb("#38BDF8")
            : (tieneSala
                ? Color.FromArgb("#0EA5E9")
                : Color.FromArgb(isDark ? "#334155" : "#CBD5E1"));

        var innerCircle = new Border
        {
            WidthRequest = 62,
            HeightRequest = 62,
            StrokeThickness = 0,
            BackgroundColor = Color.FromArgb(isDark ? "#1E293B" : "#F1F5F9"),
            StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 31 },
            HorizontalOptions = LayoutOptions.Center,
            VerticalOptions = LayoutOptions.Center
        };

        var grid = new Grid();
        grid.Children.Add(new Label
        {
            Text = proyecto.PrimeraLetra,
            FontSize = 22,
            FontAttributes = FontAttributes.Bold,
            TextColor = Color.FromArgb(isDark ? "#F8FAFC" : "#0F172A"),
            HorizontalOptions = LayoutOptions.Center,
            VerticalOptions = LayoutOptions.Center
        });

        if (!string.IsNullOrWhiteSpace(proyecto.Imagenurl))
        {
            grid.Children.Add(new Image
            {
                Source = proyecto.Imagenurl,
                Aspect = Aspect.AspectFill,
                HorizontalOptions = LayoutOptions.Fill,
                VerticalOptions = LayoutOptions.Fill
            });
        }

        innerCircle.Content = grid;

        var outerRing = new Border
        {
            WidthRequest = 70,
            HeightRequest = 70,
            StrokeThickness = isActive ? 3 : 1.5,
            Stroke = ringColor,
            BackgroundColor = Colors.Transparent,
            StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 35 },
            Content = innerCircle
        };

        outerRing.GestureRecognizers.Add(new TapGestureRecognizer
        {
            Command = new Command(() => OnRoomTapped(proyecto))
        });

        var nameLabel = new Label
        {
            Text = proyecto.Nombre,
            FontSize = 11,
            FontAttributes = isActive ? FontAttributes.Bold : FontAttributes.None,
            TextColor = Color.FromArgb(isActive
                ? (isDark ? "#FFFFFF" : "#0F172A")
                : (isDark ? "#94A3B8" : "#64748B")),
            HorizontalTextAlignment = TextAlignment.Center,
            LineBreakMode = LineBreakMode.TailTruncation,
            WidthRequest = 72
        };

        var stack = new VerticalStackLayout { Spacing = 6, HorizontalOptions = LayoutOptions.Center, WidthRequest = 72 };
        stack.Children.Add(outerRing);
        stack.Children.Add(nameLabel);
        return stack;
    }

    private async void OnRoomTapped(ProyectoDto proyecto)
    {
        UserSession.ActiveProject = proyecto;
        LoadRooms();
        await ShowToastAsync($"Proyecto activo: {proyecto.Nombre}");
    }

    // ====================== FEED & INTERACCIONES ======================
    private async void OnProjectNameTapped(object? sender, TappedEventArgs e)
    {
        if (e.Parameter is not ProyectoDto proyecto) return;
        UserSession.ActiveProject = proyecto;
        LoadRooms();
        await Shell.Current.GoToAsync("//DesignPage");
    }

    private async void OnProjectImageTapped(object? sender, TappedEventArgs e)
    {
        if (e.Parameter is not ProyectoDto proyecto) return;
        UserSession.ActiveProject = proyecto;
        LoadRooms();
        await Shell.Current.GoToAsync("//DesignPage");
    }

    private async void OnProjectMenuTapped(object? sender, TappedEventArgs e)
    {
        if (e.Parameter is not ProyectoDto proyecto) return;
        UserSession.ActiveProject = proyecto;
        LoadRooms();
        await OpenDetailsSheetAsync();
    }

    private async void OnCardLikeTapped(object? sender, TappedEventArgs e)
    {
        if (e.Parameter is not ProyectoDto proyecto) return;
        proyecto.EsDestacado = !proyecto.EsDestacado;
        Preferences.Default.Set($"fav_project_{UserSession.Idusuario}_{proyecto.Idproyecto}", proyecto.EsDestacado);

        if (sender is VisualElement ve)
        {
            await ve.ScaleToAsync(1.22, 90, Easing.CubicOut);
            await ve.ScaleToAsync(1.0, 90, Easing.CubicIn);
        }
    }

    private async void OnCardCommentsTapped(object? sender, TappedEventArgs e)
    {
        if (e.Parameter is not ProyectoDto proyecto) return;
        UserSession.ActiveProject = proyecto;
        LoadRooms();
        await Navigation.PushModalAsync(new SuggestionsPage(proyecto.Idproyecto));
    }

    private async void OnCardShareTapped(object? sender, TappedEventArgs e)
    {
        if (e.Parameter is not ProyectoDto proyecto) return;
        UserSession.ActiveProject = proyecto;
        LoadRooms();

        string textoCompartir = !string.IsNullOrWhiteSpace(proyecto.Codigosalaactiva)
            ? $"Proyecto ArchiSpace: {proyecto.Nombre} — Código de sala: {proyecto.Codigosalaactiva}"
            : $"Proyecto ArchiSpace: {proyecto.Nombre} ({proyecto.Ubicacion ?? "En desarrollo"})";

        try
        {
            await Clipboard.Default.SetTextAsync(!string.IsNullOrWhiteSpace(proyecto.Codigosalaactiva)
                ? proyecto.Codigosalaactiva
                : textoCompartir);

            await ShowToastAsync(!string.IsNullOrWhiteSpace(proyecto.Codigosalaactiva)
                ? $"Código {proyecto.Codigosalaactiva} copiado"
                : "Información del proyecto copiada");
        }
        catch { }
    }

    private async void OnRetryLoadTapped(object? sender, TappedEventArgs e)
    {
        UiHelper.HapticClick();
        await CargarProyectosAsync();
        LoadRooms();
        if (!_usedSummaryEndpoint)
            _ = CargarResumenesActividadAsync();
        _ = ConectarSalasSignalRAsync();
        await CargarNotificacionesDashAsync();
    }

    // ====================== PROYECTOS DEL CLIENTE ======================
    private async Task CargarProyectosAsync()
    {
        var (ok, list, _, usedSummary) = await StudioDataService.LoadProjectsFastAsync(architectStyle: false);
        _usedSummaryEndpoint = usedSummary;
        NetworkErrorBanner.IsVisible = !ok;
        if (!ok) return;

        _proyectos.Clear();
        foreach (var prj in list)
        {
            prj.EsDestacado = Preferences.Default.Get($"fav_project_{UserSession.Idusuario}_{prj.Idproyecto}", false);
            _proyectos.Add(prj);
        }
    }

    private Task CargarResumenesActividadAsync() =>
        StudioDataService.EnrichProjectsActivityAsync(_proyectos, architectSummaryStyle: false);

    private async Task CargarNotificacionesDashAsync()
    {
        NotificationsContainer.Children.Clear();
        var list = await ApiService.GetNotificacionesAsync();

        int unreadCount = list?.Count(n => n.Leida != true) ?? 0;
        NotificationCountBadge.Text = unreadCount > 99 ? "99+" : unreadCount.ToString();
        NotificationBadgeBorder.IsVisible = unreadCount > 0;

        bool isDark = UiHelper.IsDarkTheme();
        if (list == null) return;

        foreach (var n in list.OrderByDescending(x => x.Fechaenvio).Take(3))
        {
            var iconBadge = new Border
            {
                WidthRequest = 38,
                HeightRequest = 38,
                BackgroundColor = n.IconoBgColor,
                StrokeThickness = 0,
                VerticalOptions = LayoutOptions.Center,
                StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 12 },
                Content = new Image
                {
                    Source = n.IconoSvg,
                    WidthRequest = 18,
                    HeightRequest = 18,
                    HorizontalOptions = LayoutOptions.Center,
                    VerticalOptions = LayoutOptions.Center
                }
            };

            var titleRow = new Grid
            {
                ColumnDefinitions =
                {
                    new ColumnDefinition(GridLength.Auto),
                    new ColumnDefinition(GridLength.Star),
                    new ColumnDefinition(GridLength.Auto)
                },
                ColumnSpacing = 6
            };
            if (n.EsNoLeida)
            {
                titleRow.Add(new BoxView
                {
                    WidthRequest = 7,
                    HeightRequest = 7,
                    CornerRadius = 3.5,
                    Color = Color.FromArgb("#007AFF"),
                    VerticalOptions = LayoutOptions.Center
                }, 0, 0);
            }
            titleRow.Add(new Label
            {
                Text = n.TituloLegible,
                FontSize = 13,
                FontAttributes = FontAttributes.Bold,
                LineBreakMode = LineBreakMode.TailTruncation,
                TextColor = Color.FromArgb(isDark ? "#FFFFFF" : "#000000"),
                VerticalOptions = LayoutOptions.Center
            }, 1, 0);
            titleRow.Add(new Label
            {
                Text = n.TiempoRelativo,
                FontSize = 11,
                TextColor = Color.FromArgb("#8E8E93"),
                VerticalOptions = LayoutOptions.Center
            }, 2, 0);

            var textStack = new VerticalStackLayout { Spacing = 3, VerticalOptions = LayoutOptions.Center };
            textStack.Children.Add(titleRow);
            textStack.Children.Add(new Label
            {
                Text = n.Mensaje,
                FontSize = 12,
                LineBreakMode = LineBreakMode.TailTruncation,
                MaxLines = 2,
                TextColor = Color.FromArgb(isDark ? "#EBEBF5" : "#3C3C43")
            });

            var row = new Grid
            {
                ColumnDefinitions =
                {
                    new ColumnDefinition(GridLength.Auto),
                    new ColumnDefinition(GridLength.Star)
                },
                ColumnSpacing = 12,
                Padding = new Thickness(14, 12)
            };
            row.Add(iconBadge, 0, 0);
            row.Add(textStack, 1, 0);

            var card = new Border
            {
                BackgroundColor = Color.FromArgb(isDark ? "#1C1C1E" : "#FFFFFF"),
                Stroke = Color.FromArgb(isDark ? "#2C2C2E" : "#E5E5EA"),
                StrokeThickness = 0.8,
                Margin = new Thickness(0, 0, 0, 10),
                StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = new CornerRadius(16) },
                Content = row
            };
            card.GestureRecognizers.Add(new TapGestureRecognizer
            {
                Command = new Command(async () => await Navigation.PushModalAsync(new NotificationsPage()))
            });
            NotificationsContainer.Children.Add(card);
        }
    }

    private async void OnNotificationsClicked(object? sender, EventArgs e) =>
        await Navigation.PushModalAsync(new NotificationsPage());

    // ====================== DETALLE PROYECTO (CLIENTE) ======================
    private async void OnCloseDetailsSheetClicked(object? sender, EventArgs e) => await CloseDetailsSheetAsync();
    private async void OnCloseDetailsSheetTapped(object? sender, TappedEventArgs e) => await CloseDetailsSheetAsync();

    private async Task OpenDetailsSheetAsync()
    {
        var proy = UserSession.ActiveProject;
        if (proy == null)
        {
            await AlertService.ShowAlertAsync("Aviso", "Selecciona un proyecto primero.", "OK");
            return;
        }

        SheetProjectName.Text = proy.Nombre;
        SheetProjectDesc.Text = string.IsNullOrWhiteSpace(proy.Descripcion) ? "Sin descripción" : proy.Descripcion;
        SheetProjectUbicacion.Text = string.IsNullOrWhiteSpace(proy.Ubicacion) ? "--" : proy.Ubicacion;
        SheetProjectEstado.Text = string.IsNullOrWhiteSpace(proy.Estado) ? "--" : proy.Estado;
        SheetProjectCode.Text = $"Presupuesto: {(proy.Presupuesto ?? 0m):C}";
        SheetProjectArchitect.Text = "Cargando...";

        await UiHelper.OpenSheetAsync(DetailsBackdrop, ProjectDetailsSheetModal);

        if (proy.Idarquitecto.HasValue && proy.Idarquitecto.Value > 0)
        {
            var arq = await ApiService.GetUsuarioByIdAsync(proy.Idarquitecto.Value);
            SheetProjectArchitect.Text = arq != null ? arq.NombreCompleto : "Arquitecto asignado";
        }
        else
        {
            SheetProjectArchitect.Text = "No especificado";
        }
    }

    private Task CloseDetailsSheetAsync() =>
        UiHelper.CloseSheetAsync(DetailsBackdrop, ProjectDetailsSheetModal);

    private async void OnEnterDesignClicked(object? sender, EventArgs e)
    {
        await CloseDetailsSheetAsync();
        await Shell.Current.GoToAsync("//DesignPage");
    }

    private async void OnVerEspaciosClicked(object? sender, EventArgs e)
    {
        if (UserSession.ActiveProject == null) return;
        await CloseDetailsSheetAsync();
        await Navigation.PushModalAsync(new SpacesPage(UserSession.ActiveProject.Idproyecto));
    }

    private async void OnVerSugerenciasClicked(object? sender, EventArgs e)
    {
        if (UserSession.ActiveProject == null) return;
        await CloseDetailsSheetAsync();
        await Navigation.PushModalAsync(new SuggestionsPage(UserSession.ActiveProject.Idproyecto));
    }

    private async void OnVerMedicionesClicked(object? sender, EventArgs e)
    {
        if (UserSession.ActiveProject == null) return;
        await CloseDetailsSheetAsync();
        await Navigation.PushModalAsync(new MeasurementsPage(UserSession.ActiveProject.Idproyecto));
    }

    // ====================== UNIRSE CON CÓDIGO ======================
    private async void OnOpenJoinCodeSheetClicked(object? sender, EventArgs e) =>
        await UiHelper.OpenSheetAsync(JoinCodeBackdrop, JoinCodeSheetModal);

    private async void OnCloseJoinCodeSheetClicked(object? sender, TappedEventArgs e) =>
        await UiHelper.CloseSheetAsync(JoinCodeBackdrop, JoinCodeSheetModal, 400);

    private async void OnSubmitJoinCodeClicked(object? sender, EventArgs e) => await SubmitJoinCodeAsync();
    private async void OnSubmitJoinCodeClicked(object? sender, TappedEventArgs e) => await SubmitJoinCodeAsync();

    private async Task SubmitJoinCodeAsync()
    {
        var codigo = JoinCodeEntry.Text?.Trim().ToUpperInvariant() ?? "";
        if (string.IsNullOrEmpty(codigo))
        {
            await AlertService.ShowAlertAsync("Código requerido", "Ingresa el código que te compartió tu arquitecto.", "Entendido");
            return;
        }

        var (success, msg) = await ApiService.UsarInvitacionAsync(codigo);
        if (success)
        {
            JoinCodeEntry.Text = "";
            await UiHelper.CloseSheetAsync(JoinCodeBackdrop, JoinCodeSheetModal, 400);
            await CargarProyectosAsync();
            LoadRooms();
            _ = CargarResumenesActividadAsync();
            _ = ConectarSalasSignalRAsync();
            await ShowToastAsync("Proyecto vinculado con éxito");
        }
        else
        {
            await AlertService.ShowAlertAsync("Error al vincular", msg, "OK");
        }
    }

    private Task ShowToastAsync(string message) =>
        UiHelper.ShowToastAsync(AppleToast, AppleToastMessage, message, 3000);
}
