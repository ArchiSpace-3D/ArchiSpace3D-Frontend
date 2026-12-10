using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using ArchiSpace3D.Helpers;
using ArchiSpace3D.Models;
using ArchiSpace3D.Services;
using Microsoft.Maui.ApplicationModel;
using Microsoft.Maui.ApplicationModel.Communication;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Storage;

namespace ArchiSpace3D.Views;

public partial class ClientsPage : ContentPage
{
    private readonly ObservableCollection<UsuarioDto> _clientesFiltrados = new();
    private List<UsuarioDto> _todos = new();

    private UsuarioDto? _clienteEditando;
    private FileResult? _avatarClienteSeleccionado;

    // ─── Vista del cliente ("Mi Arquitecto") ───
    private List<ProyectoDto> _proyectosCliente = new();
    private int? _filtroProyectoId = null;
    private string _filtroTextoCliente = "";
    private int _cacheVer = -1;
    private DateTime _lastLoadUtc = DateTime.MinValue;
    private bool _subscribed;

    public ClientsPage()
    {
        InitializeComponent();
        BindableLayout.SetItemsSource(ClientesListLayout, _clientesFiltrados);
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        bool esArquitecto = UserSession.EsArquitecto;
        LblHeaderTitle.Text = esArquitecto ? "Clientes" : "Mi Arquitecto";
        LblSeccionLista.Text = esArquitecto ? "TODOS LOS CLIENTES" : "ARQUITECTO ASIGNADO";
        LblEmptyText.Text = esArquitecto
            ? "No hay clientes vinculados"
            : "No tienes arquitecto vinculado aún";
        LblEmptySubText.Text = esArquitecto
            ? "Aparecerán cuando asignes o vincules clientes a tus proyectos"
            : "Vincula el código de invitación de tu arquitecto desde Inicio";

        AplicarVistaPorRol(esArquitecto);

        if (!_subscribed)
        {
            NotificationSyncService.UnreadCountUpdated += OnUnreadUpdated;
            _subscribed = true;
        }
        ClientBellDot.IsVisible = NotificationSyncService.LastUnreadCount > 0;

        bool cacheFresh = _cacheVer == UiListHelper.CacheVersion &&
                          _lastLoadUtc != DateTime.MinValue &&
                          (DateTime.UtcNow - _lastLoadUtc).TotalSeconds < 30;
        if (!cacheFresh)
            await CargarPersonasAsync();
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        if (_subscribed)
        {
            NotificationSyncService.UnreadCountUpdated -= OnUnreadUpdated;
            _subscribed = false;
        }
    }

    private void OnUnreadUpdated(int unread) =>
        ClientBellDot.IsVisible = unread > 0;

    // El cliente ve el diseño nuevo; el arquitecto conserva el suyo sin cambios
    private void AplicarVistaPorRol(bool esArquitecto)
    {
        ClientLayout.IsVisible = !esArquitecto;
        ArquiHeaderGrid.IsVisible = esArquitecto;
        ArquiSearchBorder.IsVisible = esArquitecto;
        ArquiListScroll.IsVisible = esArquitecto;
    }

    private async Task CargarPersonasAsync()
    {
        try
        {
            bool esArquitecto = UserSession.EsArquitecto;

            List<ProyectoDto> proyectos = esArquitecto
                ? await ApiService.GetProyectosByArquitectoAsync(UserSession.Idusuario)
                : await ApiService.GetProyectosByClienteAsync(UserSession.Idusuario);

            if (!esArquitecto)
                _proyectosCliente = proyectos;

            HashSet<int> idsVinculados = new();
            foreach (var p in proyectos)
            {
                if (esArquitecto)
                {
                    if (p.Idcliente.HasValue && p.Idcliente.Value > 0)
                        idsVinculados.Add(p.Idcliente.Value);
                }
                else
                {
                    if (p.Idarquitecto.HasValue && p.Idarquitecto.Value > 0)
                        idsVinculados.Add(p.Idarquitecto.Value);
                }
            }

            if (idsVinculados.Count == 0)
            {
                _cacheVer = UiListHelper.CacheVersion;
                _lastLoadUtc = DateTime.UtcNow;
                _todos = new List<UsuarioDto>();
                ActualizarLista();
                ActualizarActivos();
                BtnEditarHeader.IsVisible = false;
                if (!esArquitecto) ActualizarVistaClienteCompleta();
                return;
            }

            var usuarios = await ApiService.GetUsuariosAsync();
            var rolFiltro = esArquitecto ? "Cliente" : "Arquitecto";

            _todos = (usuarios ?? new List<UsuarioDto>())
                .Where(u => string.Equals(u.Rol, rolFiltro, StringComparison.OrdinalIgnoreCase)
                         && idsVinculados.Contains(u.Idusuario))
                .OrderBy(u => u.Nombre)
                .ToList();

            BtnEditarHeader.IsVisible = esArquitecto && _todos.Count > 0;
            _cacheVer = UiListHelper.CacheVersion;
            _lastLoadUtc = DateTime.UtcNow;

            ActualizarActivos();
            ActualizarLista();

            if (!esArquitecto) ActualizarVistaClienteCompleta();
        }
        catch (Exception ex)
        {
            await AlertService.ShowAlertAsync("Error", $"No se pudieron cargar: {ex.Message}", "OK");
        }
    }

    private void ActualizarLista()
    {
        _clientesFiltrados.Clear();
        foreach (var c in _todos)
            _clientesFiltrados.Add(c);
        ClientesListLayout.IsVisible = _clientesFiltrados.Count > 0;
        EmptyClientsView.IsVisible = _clientesFiltrados.Count == 0;
    }

    private void ActualizarActivos()
    {
        ActivosStack.Children.Clear();
        var activos = _todos.Where(c => c.Activo).ToList();

        if (activos.Count == 0)
        {
            ActivosContainer.IsVisible = false;
            return;
        }

        ActivosContainer.IsVisible = true;

        foreach (var persona in activos)
            ActivosStack.Children.Add(CreateActivoCircle(persona));
    }

    private View CreateActivoCircle(UsuarioDto persona)
    {
        bool isDark = Application.Current?.RequestedTheme == AppTheme.Dark;
        var border = new Border
        {
            WidthRequest = 70,
            HeightRequest = 70,
            BackgroundColor = Color.FromArgb(isDark ? "#1E293B" : "#E2E8F0"),
            StrokeThickness = 2,
            Stroke = Color.FromArgb("#34C759"),
            StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 35 }
        };

        var grid = new Grid();
        grid.Children.Add(new Label
        {
            Text = persona.PrimeraLetra,
            FontSize = 24,
            FontAttributes = FontAttributes.Bold,
            TextColor = Color.FromArgb(isDark ? "#F8FAFC" : "#0F172A"),
            HorizontalOptions = LayoutOptions.Center,
            VerticalOptions = LayoutOptions.Center
        });

        if (!string.IsNullOrWhiteSpace(persona.Avatarurl))
        {
            grid.Children.Add(new Image
            {
                Source = persona.Avatarurl,
                Aspect = Aspect.AspectFill,
                HorizontalOptions = LayoutOptions.Fill,
                VerticalOptions = LayoutOptions.Fill
            });
        }

        border.Content = grid;
        border.GestureRecognizers.Add(new TapGestureRecognizer
        {
            Command = new Command(() => OnClienteTapped(persona))
        });

        var label = new Label
        {
            Text = persona.Nombre,
            FontSize = 11,
            TextColor = Color.FromArgb(isDark ? "#94A3B8" : "#64748B"),
            HorizontalTextAlignment = TextAlignment.Center,
            LineBreakMode = LineBreakMode.TailTruncation,
            WidthRequest = 70
        };

        var stack = new VerticalStackLayout { Spacing = 6, HorizontalOptions = LayoutOptions.Center, WidthRequest = 70 };
        stack.Children.Add(border);
        stack.Children.Add(label);
        return stack;
    }

    private void OnBusquedaTextChanged(object? sender, TextChangedEventArgs e)
    {
        var filtro = e.NewTextValue?.Trim().ToLowerInvariant() ?? "";
        _clientesFiltrados.Clear();

        if (string.IsNullOrEmpty(filtro))
        {
            foreach (var c in _todos) _clientesFiltrados.Add(c);
        }
        else
        {
            foreach (var c in _todos.Where(c =>
                c.Nombre.ToLowerInvariant().Contains(filtro) ||
                c.Apellido.ToLowerInvariant().Contains(filtro) ||
                (c.Email ?? "").ToLowerInvariant().Contains(filtro)))
            {
                _clientesFiltrados.Add(c);
            }
        }
        ClientesListLayout.IsVisible = _clientesFiltrados.Count > 0;
        EmptyClientsView.IsVisible = _clientesFiltrados.Count == 0;
    }

    private async void OnBackTapped(object? sender, TappedEventArgs e)
    {
        await Shell.Current.GoToAsync("//DashboardPage");
    }

    private void OnClienteTapped(UsuarioDto persona)
    {
        if (UserSession.EsArquitecto)
            _ = AbrirModalEditarCliente(persona);
        else
            _ = AbrirModalVerArquitecto(persona);
    }

    private async void OnClienteTapped(object? sender, TappedEventArgs e)
    {
        if (e.Parameter is not UsuarioDto persona) return;

        if (UserSession.EsArquitecto)
            await AbrirModalEditarCliente(persona);
        else
            await AbrirModalVerArquitecto(persona);
    }

    private void OnToggleEditModeClicked(object? sender, TappedEventArgs e)
    {
        _ = AlertService.ShowAlertAsync("Gestión de clientes",
            "Selecciona cualquier cliente de la lista para editar su información o estado.", "Entendido");
    }

    // ====================== MODAL EDITAR ======================
    private async Task AbrirModalEditarCliente(UsuarioDto cliente)
    {
        _clienteEditando = cliente;
        _avatarClienteSeleccionado = null;

        EntryEditNombre.Text = cliente.Nombre;
        EntryEditApellido.Text = cliente.Apellido;
        EntryEditEmail.Text = cliente.Email;
        EntryEditTelefono.Text = cliente.Telefono ?? "";
        EntryEditDireccion.Text = cliente.Direccion ?? "";
        EntryEditNumeroDocumento.Text = cliente.Numerodocumento ?? "";
        SwitchActivo.IsToggled = cliente.Activo;

        if (!string.IsNullOrWhiteSpace(cliente.Tipodocumento) &&
            PickerEditTipoDocumento.Items.Contains(cliente.Tipodocumento))
            PickerEditTipoDocumento.SelectedItem = cliente.Tipodocumento;
        else
            PickerEditTipoDocumento.SelectedItem = null;

        if (!string.IsNullOrWhiteSpace(cliente.Avatarurl))
        {
            ImgAvatarEdit.Source = cliente.Avatarurl;
            ImgAvatarEdit.IsVisible = true;
            LblAvatarInicialEdit.IsVisible = false;
        }
        else
        {
            ImgAvatarEdit.Source = null;
            ImgAvatarEdit.IsVisible = false;
            LblAvatarInicialEdit.IsVisible = true;
            LblAvatarInicialEdit.Text = cliente.PrimeraLetra;
        }

        EditClienteBackdrop.IsVisible = true;
        await EditClienteBackdrop.FadeToAsync(1, 200);
        EditClienteSheetModal.IsVisible = true;
        await Task.WhenAll(
            EditClienteSheetModal.FadeToAsync(1, 250),
            EditClienteSheetModal.TranslateToAsync(0, 0, 300, Easing.CubicOut)
        );
    }

    private async void OnCloseEditClienteTapped(object? sender, TappedEventArgs e)
    {
        await CloseEditCliente();
    }

    private async Task CloseEditCliente()
    {
        await Task.WhenAll(
            EditClienteSheetModal.FadeToAsync(0, 200),
            EditClienteSheetModal.TranslateToAsync(0, 600, 250, Easing.CubicIn)
        );
        EditClienteSheetModal.IsVisible = false;
        await EditClienteBackdrop.FadeToAsync(0, 200);
        EditClienteBackdrop.IsVisible = false;
        _avatarClienteSeleccionado = null;
    }

    private async void OnSeleccionarAvatarClienteClicked(object? sender, TappedEventArgs e)
    {
        try
        {
            var resultado = await FilePicker.Default.PickAsync(new PickOptions
            {
                PickerTitle = "Selecciona una foto",
                FileTypes = FilePickerFileType.Images
            });

            if (resultado == null) return;

            _avatarClienteSeleccionado = resultado;

            var stream = await resultado.OpenReadAsync();
            ImgAvatarEdit.Source = ImageSource.FromStream(() => stream);
            ImgAvatarEdit.IsVisible = true;
            LblAvatarInicialEdit.IsVisible = false;
        }
        catch (Exception ex)
        {
            await AlertService.ShowAlertAsync("Error", ex.Message, "OK");
        }
    }

    private async void OnGuardarClienteTapped(object? sender, TappedEventArgs e)
    {
        await GuardarClienteAsync();
    }

    private async void OnGuardarClienteTapped(object? sender, EventArgs e)
    {
        await GuardarClienteAsync();
    }

    private async Task GuardarClienteAsync()
    {
        if (_clienteEditando == null) return;

        var req = new ActualizarUsuarioRequest
        {
            Idusuario = _clienteEditando.Idusuario,
            Nombre = string.IsNullOrWhiteSpace(EntryEditNombre.Text) ? _clienteEditando.Nombre : EntryEditNombre.Text.Trim(),
            Apellido = EntryEditApellido.Text?.Trim() ?? _clienteEditando.Apellido,
            Email = string.IsNullOrWhiteSpace(EntryEditEmail.Text) ? _clienteEditando.Email : EntryEditEmail.Text.Trim(),
            Telefono = string.IsNullOrWhiteSpace(EntryEditTelefono.Text) ? null : EntryEditTelefono.Text.Trim(),
            Direccion = string.IsNullOrWhiteSpace(EntryEditDireccion.Text) ? null : EntryEditDireccion.Text.Trim(),
            Tipodocumento = PickerEditTipoDocumento.SelectedItem?.ToString(),
            Numerodocumento = string.IsNullOrWhiteSpace(EntryEditNumeroDocumento.Text) ? null : EntryEditNumeroDocumento.Text.Trim(),
            Rol = _clienteEditando.Rol,
            Avatarurl = _clienteEditando.Avatarurl,
            Activo = SwitchActivo.IsToggled
        };

        var res = await ApiService.ActualizarUsuarioAsync(_clienteEditando.Idusuario, req);
        if (!res.Success)
        {
            await AlertService.ShowAlertAsync("Error", res.Message, "OK");
            return;
        }

        if (_avatarClienteSeleccionado != null)
        {
            var (okImg, msgImg) = await ApiService.SubirAvatarUsuarioAsync(_clienteEditando.Idusuario, _avatarClienteSeleccionado);
            if (!okImg)
            {
                await AlertService.ShowAlertAsync("Aviso", $"Datos guardados, pero la foto falló: {msgImg}", "OK");
            }
        }

        UiListHelper.InvalidateDataCache();
        await CloseEditCliente();
        await CargarPersonasAsync();
    }

    // ====================== MODAL VER ARQUITECTO ======================
    private async Task AbrirModalVerArquitecto(UsuarioDto arquitecto)
    {
        LblVerArquiTitulo.Text = arquitecto.NombreCompleto;
        LblVerArquiNombre.Text = arquitecto.NombreCompleto;
        LblVerArquiEmail.Text = string.IsNullOrWhiteSpace(arquitecto.Email) ? "--" : arquitecto.Email;
        LblVerArquiTelefono.Text = string.IsNullOrWhiteSpace(arquitecto.Telefono) ? "--" : arquitecto.Telefono;
        LblVerArquiDireccion.Text = string.IsNullOrWhiteSpace(arquitecto.Direccion) ? "--" : arquitecto.Direccion;

        if (!string.IsNullOrWhiteSpace(arquitecto.Avatarurl))
        {
            ImgVerArqui.Source = arquitecto.Avatarurl;
            ImgVerArqui.IsVisible = true;
            LblVerArquiInicial.IsVisible = false;
        }
        else
        {
            ImgVerArqui.Source = null;
            ImgVerArqui.IsVisible = false;
            LblVerArquiInicial.IsVisible = true;
            LblVerArquiInicial.Text = arquitecto.PrimeraLetra;
        }

        await UiHelper.OpenSheetAsync(ViewArquiBackdrop, ViewArquiSheetModal);
    }

    private async void OnCloseViewArquiTapped(object? sender, TappedEventArgs e)
    {
        await CloseViewArqui();
    }

    private async void OnCloseViewArquiClicked(object? sender, EventArgs e)
    {
        await CloseViewArqui();
    }

    private Task CloseViewArqui() =>
        UiHelper.CloseSheetAsync(ViewArquiBackdrop, ViewArquiSheetModal);

    // ══════════════════════════════════════════════════════════════
    //  VISTA DEL CLIENTE: "MI ARQUITECTO"
    // ═══════════════════════════════════════════════════════════════

    private void ActualizarVistaClienteCompleta()
    {
        RefrescarVistaCliente();
        _ = RefrescarCampanaAsync();
    }

    private void RefrescarVistaCliente()
    {
        // La vista del arquitecto queda oculta para el cliente
        ActivosContainer.IsVisible = false;

        bool dark = Application.Current?.RequestedTheme == AppTheme.Dark;

        // ── Filtros por proyecto ──
        var idsArquitectos = _todos.Select(a => a.Idusuario).ToHashSet();
        var proyectosVisibles = _proyectosCliente
            .Where(p => p.Idarquitecto.HasValue && idsArquitectos.Contains(p.Idarquitecto.Value))
            .GroupBy(p => p.Idproyecto)
            .Select(g => g.First())
            .OrderBy(p => p.Nombre)
            .ToList();

        if (_filtroProyectoId != null && !proyectosVisibles.Any(p => p.Idproyecto == _filtroProyectoId))
            _filtroProyectoId = null;

        var chips = new List<ChipVm> { CrearChip($"Todos ({proyectosVisibles.Count})", null, dark) };
        chips.AddRange(proyectosVisibles.Select(p => CrearChip(p.Nombre, p.Idproyecto, dark)));
        BindableLayout.SetItemsSource(ClientChipsStack, chips);

        // ── Tarjetas de arquitectos ──
        string texto = _filtroTextoCliente.Trim().ToLowerInvariant();
        var tarjetas = new List<ArquiCardVm>();

        foreach (var a in _todos)
        {
            var proyectosDe = _proyectosCliente.Where(p => p.Idarquitecto == a.Idusuario).ToList();

            if (_filtroProyectoId != null)
            {
                proyectosDe = proyectosDe.Where(p => p.Idproyecto == _filtroProyectoId).ToList();
                if (proyectosDe.Count == 0) continue;
            }

            if (texto.Length > 0)
            {
                bool coincide =
                    a.NombreCompleto.ToLowerInvariant().Contains(texto) ||
                    (a.Email ?? "").ToLowerInvariant().Contains(texto) ||
                    proyectosDe.Any(p => (p.Nombre ?? "").ToLowerInvariant().Contains(texto));
                if (!coincide) continue;
            }

            string iniciales = $"{(a.Nombre?.Length > 0 ? a.Nombre.Substring(0, 1) : "")}{(a.Apellido?.Length > 0 ? a.Apellido.Substring(0, 1) : "")}"
                .ToUpperInvariant();
            if (iniciales.Length == 0) iniciales = "?";

            tarjetas.Add(new ArquiCardVm
            {
                Arquitecto = a,
                Nombre = a.NombreCompleto,
                Rol = string.IsNullOrWhiteSpace(a.Rol) ? "Arquitecto" : a.Rol,
                Iniciales = iniciales,
                Avatarurl = a.Avatarurl,
                TieneAvatar = !string.IsNullOrWhiteSpace(a.Avatarurl),
                Activo = a.Activo,
                Proyectos = proyectosDe.Select(p => new ProyectoRowVm
                {
                    Proyecto = p,
                    Nombre = p.Nombre,
                    Estado = p.Estado ?? "",
                    EsLocal = EsProyectoComercial(p.Nombre)
                }).ToList()
            });
        }

        BindableLayout.SetItemsSource(ClientCardsStack, tarjetas);
        LblClientCount.Text = $"{tarjetas.Count} profesional{(tarjetas.Count == 1 ? "" : "es")}";

        ClientEmptyState.IsVisible = tarjetas.Count == 0;
        if (tarjetas.Count == 0)
        {
            bool sinVinculo = _todos.Count == 0;
            LblClientEmptyTitle.Text = sinVinculo ? "No tienes arquitecto vinculado aún" : "Sin resultados";
            LblClientEmptySub.Text = sinVinculo
                ? "Vincula el código de invitación de tu arquitecto desde Inicio"
                : "Prueba con otro nombre o proyecto";
        }
    }

    private static bool EsProyectoComercial(string? nombre)
    {
        string n = (nombre ?? "").ToLowerInvariant();
        return n.Contains("local") || n.Contains("tienda") || n.Contains("comercial");
    }

    private ChipVm CrearChip(string texto, int? idProyecto, bool dark)
    {
        bool seleccionado = _filtroProyectoId == idProyecto;
        return new ChipVm
        {
            IdProyecto = idProyecto,
            Texto = texto,
            Fondo = seleccionado ? Color.FromArgb("#2563EB") : Color.FromArgb(dark ? "#1E2030" : "#F3F3FE"),
            ColorTexto = seleccionado ? Colors.White : Color.FromArgb(dark ? "#A3A7BA" : "#434655"),
            Peso = seleccionado ? FontAttributes.Bold : FontAttributes.None
        };
    }

    private async Task RefrescarCampanaAsync()
    {
        try
        {
            await NotificationSyncService.RefreshUnreadBadgeAsync();
            ClientBellDot.IsVisible = NotificationSyncService.LastUnreadCount > 0;
        }
        catch
        {
            ClientBellDot.IsVisible = NotificationSyncService.LastUnreadCount > 0;
        }
    }

    private void OnBusquedaClienteChanged(object? sender, TextChangedEventArgs e)
    {
        _filtroTextoCliente = e.NewTextValue ?? "";
        RefrescarVistaCliente();
    }

    private void OnChipTapped(object? sender, TappedEventArgs e)
    {
        if (e.Parameter is not ChipVm chip) return;
        _filtroProyectoId = chip.IdProyecto;
        RefrescarVistaCliente();
    }

    private async void OnArquiCardTapped(object? sender, TappedEventArgs e)
    {
        if (e.Parameter is not ArquiCardVm vm) return;
        await AbrirModalVerArquitecto(vm.Arquitecto);
    }

    private async void OnProyectoRowTapped(object? sender, TappedEventArgs e)
    {
        if (e.Parameter is not ProyectoRowVm row) return;
        UserSession.ActiveProject = row.Proyecto;
        await Shell.Current.GoToAsync("//DesignPage");
    }

    private async void OnChatTapped(object? sender, TappedEventArgs e)
    {
        if (e.Parameter is not ArquiCardVm vm) return;

        string? correo = vm.Arquitecto.Email;
        if (string.IsNullOrWhiteSpace(correo))
        {
            await AlertService.ShowAlertAsync("Mensaje", "Este arquitecto no tiene un correo registrado.", "OK");
            return;
        }

        try
        {
            await Email.Default.ComposeAsync(new EmailMessage
            {
                Subject = "Consulta sobre mi proyecto",
                To = new List<string> { correo }
            });
        }
        catch (Exception)
        {
            await AlertService.ShowAlertAsync("Mensaje", "No se pudo abrir una aplicación de correo en este dispositivo.", "OK");
        }
    }

    private async void OnLlamarTapped(object? sender, TappedEventArgs e)
    {
        if (e.Parameter is not ArquiCardVm vm) return;

        string numero = new string((vm.Arquitecto.Telefono ?? "").Where(c => char.IsDigit(c) || c == '+').ToArray());
        if (numero.Length == 0)
        {
            await AlertService.ShowAlertAsync("Llamar", "Este arquitecto no tiene un teléfono registrado.", "OK");
            return;
        }

        try
        {
            await Launcher.Default.OpenAsync($"tel:{numero}");
        }
        catch (Exception)
        {
            await AlertService.ShowAlertAsync("Llamar", "No se pudo abrir el marcador del teléfono.", "OK");
        }
    }

    // Abre la pantalla de notificaciones existente (se crea por reflexión para no depender de su constructor)
    private async void OnBellTapped(object? sender, TappedEventArgs e)
    {
        try
        {
            if (Activator.CreateInstance(typeof(NotificationsPage)) is Page pagina)
                await Navigation.PushModalAsync(pagina);
        }
        catch (Exception ex)
        {
            await AlertService.ShowAlertAsync("Notificaciones", "No se pudieron abrir las notificaciones: " + ex.Message, "OK");
        }
    }
}

// ─── Modelos de presentación de la vista del cliente ───

public class ChipVm
{
    public int? IdProyecto { get; set; }
    public string Texto { get; set; } = "";
    public Color Fondo { get; set; } = Colors.Transparent;
    public Color ColorTexto { get; set; } = Colors.Black;
    public FontAttributes Peso { get; set; } = FontAttributes.None;
}

public class ProyectoRowVm
{
    public ProyectoDto Proyecto { get; set; } = null!;
    public string Nombre { get; set; } = "";
    public string Estado { get; set; } = "";
    public bool EsLocal { get; set; }
    public bool NoEsLocal => !EsLocal;
}

public class ArquiCardVm
{
    public UsuarioDto Arquitecto { get; set; } = null!;
    public string Nombre { get; set; } = "";
    public string Rol { get; set; } = "";
    public string Iniciales { get; set; } = "?";
    public string? Avatarurl { get; set; }
    public bool TieneAvatar { get; set; }
    public bool Activo { get; set; }
    public List<ProyectoRowVm> Proyectos { get; set; } = new();
}
