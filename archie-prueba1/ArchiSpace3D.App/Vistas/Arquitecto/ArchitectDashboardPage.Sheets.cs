using System.Globalization;
using ArchiSpace3D.Models;
using ArchiSpace3D.Services;

namespace ArchiSpace3D.Views.Architect;

public partial class ArchitectDashboardPage
{
    // ====================== SHEET DETALLE PROYECTO ======================
    private async Task OpenDetailsSheetAsync()
    {
        var proy = UserSession.ActiveProject;
        if (proy == null) return;

        SheetProjectName.Text = proy.Nombre;
        SheetProjectMeta.Text = $"{proy.PresupuestoFormateado} · {proy.EstadoNormalizado}";
        SheetProjectDesc.Text = string.IsNullOrWhiteSpace(proy.Descripcion) ? "Sin descripción registrada." : proy.Descripcion;
        SheetProjectUbicacion.Text = proy.UbicacionTexto;
        SheetProjectClient.Text = "Cargando...";

        await UiHelper.OpenSheetAsync(DetailsBackdrop, ProjectDetailsSheetModal);

        if (proy.Idcliente.HasValue && proy.Idcliente.Value > 0)
        {
            var cli = await ApiService.GetUsuarioByIdAsync(proy.Idcliente.Value);
            SheetProjectClient.Text = cli != null ? cli.NombreCompleto : "Sin asignar";
        }
        else
        {
            SheetProjectClient.Text = "Sin asignar";
        }
    }

    private async void OnCloseDetailsSheetTapped(object? sender, TappedEventArgs e) =>
        await UiHelper.CloseSheetAsync(DetailsBackdrop, ProjectDetailsSheetModal, 550);

    private async void OnEnterDesignClicked(object? sender, EventArgs e)
    {
        if (ProjectDetailsSheetModal.IsVisible)
            await UiHelper.CloseSheetAsync(DetailsBackdrop, ProjectDetailsSheetModal, 550);
        if (Shell.Current != null)
            await Shell.Current.GoToAsync("//ArchitectDesignPage");
    }

    private async void OnVerEspaciosClicked(object? sender, EventArgs e)
    {
        if (UserSession.ActiveProject == null) return;
        if (ProjectDetailsSheetModal.IsVisible)
            await UiHelper.CloseSheetAsync(DetailsBackdrop, ProjectDetailsSheetModal, 550);
        await Navigation.PushModalAsync(new SpacesPage(UserSession.ActiveProject.Idproyecto));
    }

    private async void OnVerSugerenciasClicked(object? sender, EventArgs e)
    {
        if (UserSession.ActiveProject == null) return;
        if (ProjectDetailsSheetModal.IsVisible)
            await UiHelper.CloseSheetAsync(DetailsBackdrop, ProjectDetailsSheetModal, 550);
        await Navigation.PushModalAsync(new SuggestionsPage(UserSession.ActiveProject.Idproyecto));
    }

    private async void OnVerMedicionesClicked(object? sender, EventArgs e)
    {
        if (UserSession.ActiveProject == null) return;
        if (ProjectDetailsSheetModal.IsVisible)
            await UiHelper.CloseSheetAsync(DetailsBackdrop, ProjectDetailsSheetModal, 550);
        await Navigation.PushModalAsync(new MeasurementsPage(UserSession.ActiveProject.Idproyecto));
    }

    private async void OnGenerarInvitacionClicked(object? sender, EventArgs e)
    {
        if (UserSession.ActiveProject == null) return;
        await GenerarYCopiarInvitacionAsync(UserSession.ActiveProject);
    }

    private async Task GenerarYCopiarInvitacionAsync(ProyectoDto proy)
    {
        var (ok, codigoOError) = await StudioDataService.ActivarYCopiarSalaAsync(proy);
        if (!ok)
        {
            await AlertService.ShowAlertAsync("Error", $"No se pudo generar el código: {codigoOError}", "OK");
            return;
        }

        Helpers.UiListHelper.InvalidateDataCache();
        await CargarEstudioAsync();
        await AlertService.ShowAlertAsync(
            "Código de Invitación Listo",
            $"Copiado al portapapeles:\n\n{codigoOError}\n\nCompártelo con tu cliente para que vincule el proyecto.",
            "Listo");
    }

    // ====================== SHEET NUEVO PROYECTO ======================
    private async void OnOpenNewProjectSheetClicked(object? sender, EventArgs e)
    {
        _imagenProyectoSeleccionada = null;
        ImgPreviewProyecto.Source = null;
        ImgPreviewProyecto.IsVisible = false;
        ImgPlaceholderProyecto.IsVisible = true;
        LblNombreImagenProyecto.IsVisible = false;
        PickerEstadoProyecto.SelectedIndex = 0;

        await CargarClientesPickerAsync(PickerClienteProyecto, null, LblSinClientes);
        await UiHelper.OpenSheetAsync(NewProjectBackdrop, NewProjectSheetCard);
    }

    private async Task CargarClientesPickerAsync(Picker picker, int? idSeleccionado, Label? emptyLbl, bool incluirSinAsignar = false)
    {
        try
        {
            var usuarios = await ApiService.GetUsuariosAsync();
            var clientes = usuarios
                .Where(u => string.Equals(u.Rol, "Cliente", StringComparison.OrdinalIgnoreCase))
                .OrderBy(u => u.Nombre)
                .ToList();

            var opciones = new List<UsuarioDto>();
            if (incluirSinAsignar)
                opciones.Add(new UsuarioDto { Idusuario = 0, Nombre = "Sin", Apellido = "asignar" });
            opciones.AddRange(clientes);

            picker.ItemsSource = opciones;
            picker.IsEnabled = opciones.Count > 0;
            if (emptyLbl != null) emptyLbl.IsVisible = clientes.Count == 0;

            if (idSeleccionado.HasValue && idSeleccionado.Value > 0)
                picker.SelectedItem = opciones.FirstOrDefault(c => c.Idusuario == idSeleccionado.Value) ?? (incluirSinAsignar ? opciones[0] : null);
            else if (incluirSinAsignar && opciones.Count > 0)
                picker.SelectedItem = opciones[0];
        }
        catch
        {
            picker.ItemsSource = new List<UsuarioDto>();
        }
    }

    private async void OnSeleccionarImagenProyectoClicked(object? sender, TappedEventArgs e)
    {
        var resultado = await UiHelper.PickValidatedImageAsync("Selecciona la portada del proyecto");
        if (resultado == null) return;

        _imagenProyectoSeleccionada = resultado;
        var stream = await resultado.OpenReadAsync();
        ImgPreviewProyecto.Source = ImageSource.FromStream(() => stream);
        ImgPreviewProyecto.IsVisible = true;
        ImgPlaceholderProyecto.IsVisible = false;
        LblNombreImagenProyecto.Text = resultado.FileName;
        LblNombreImagenProyecto.IsVisible = true;
    }

    private async void OnCloseNewProjectSheetClicked(object? sender, EventArgs e)
    {
        EntryNombreProyecto.Text = string.Empty;
        EntryDescripcionProyecto.Text = string.Empty;
        EntryUbicacionProyecto.Text = string.Empty;
        EntryPresupuestoProyecto.Text = string.Empty;
        PickerClienteProyecto.SelectedItem = null;
        _imagenProyectoSeleccionada = null;
        await UiHelper.CloseSheetAsync(NewProjectBackdrop, NewProjectSheetCard, 550);
    }

    private async void OnSubmitCrearProyectoClicked(object? sender, EventArgs e) => await SubmitCrearProyectoAsync(sender);
    private async void OnSubmitCrearProyectoClicked(object? sender, TappedEventArgs e) => await SubmitCrearProyectoAsync(sender);

    private async Task SubmitCrearProyectoAsync(object? sender)
    {
        if (string.IsNullOrWhiteSpace(EntryNombreProyecto.Text))
        {
            await AlertService.ShowAlertAsync("Falta el nombre", "Ingresa un nombre para el proyecto.", "OK");
            return;
        }

        int? idCliente = PickerClienteProyecto.SelectedItem is UsuarioDto c && c.Idusuario > 0 ? c.Idusuario : null;
        var req = new CrearProyectoRequest
        {
            Idarquitecto = UserSession.Idusuario,
            Idcliente = idCliente,
            Nombre = EntryNombreProyecto.Text.Trim(),
            Ubicacion = EntryUbicacionProyecto.Text?.Trim() ?? string.Empty,
            Estado = PickerEstadoProyecto.SelectedItem?.ToString() ?? "Borrador",
            Descripcion = string.IsNullOrWhiteSpace(EntryDescripcionProyecto.Text)
                ? "Proyecto arquitectónico"
                : EntryDescripcionProyecto.Text.Trim(),
            Presupuesto = UiHelper.ParseDecimal(EntryPresupuestoProyecto.Text, 0m)
        };

        var btn = sender as Button;
        if (btn != null) btn.IsEnabled = false;

        try
        {
            var res = await ApiService.CrearProyectoAsync(req);
            if (!res.Success || res.Data == null)
            {
                await AlertService.ShowAlertAsync("Error", res.Message, "OK");
                return;
            }

            if (_imagenProyectoSeleccionada != null)
            {
                var (okImg, msgImg, _) = await ApiService.SubirImagenProyectoAsync(res.Data.Idproyecto, _imagenProyectoSeleccionada);
                if (!okImg)
                    await AlertService.ShowAlertAsync("Aviso", $"Proyecto creado, pero la portada falló: {msgImg}", "OK");
            }

            OnCloseNewProjectSheetClicked(null, EventArgs.Empty);
            UserSession.ActiveProject = res.Data;
            Helpers.UiListHelper.InvalidateDataCache();
            await CargarEstudioAsync();
            _ = CargarResumenesYMetricasAsync();
            _ = ConectarSalasSignalRAsync();
            await ShowToastAsync($"Proyecto '{req.Nombre}' creado");
        }
        finally
        {
            if (btn != null) btn.IsEnabled = true;
        }
    }

    // ====================== SHEET EDITAR / ELIMINAR PROYECTO ======================
    private async void OnEditarProyectoFromDetailsClicked(object? sender, EventArgs e)
    {
        await UiHelper.CloseSheetAsync(DetailsBackdrop, ProjectDetailsSheetModal, 550);
        var proy = UserSession.ActiveProject;
        if (proy == null) return;

        _imagenEditProyectoSeleccionada = null;
        LblNombreImagenEditProyecto.IsVisible = false;

        if (!string.IsNullOrWhiteSpace(proy.Imagenurl))
        {
            ImgPreviewEditProyecto.Source = proy.Imagenurl;
            ImgPreviewEditProyecto.IsVisible = true;
            ImgPlaceholderEditProyecto.IsVisible = false;
        }
        else
        {
            ImgPreviewEditProyecto.Source = null;
            ImgPreviewEditProyecto.IsVisible = false;
            ImgPlaceholderEditProyecto.IsVisible = true;
        }

        EditNombreProyecto.Text = proy.Nombre;
        EditDescripcionProyecto.Text = proy.Descripcion;
        EditUbicacionProyecto.Text = proy.Ubicacion;
        EditPresupuestoProyecto.Text = (proy.Presupuesto ?? 0m).ToString("0.##", CultureInfo.InvariantCulture);
        EditEstadoProyecto.SelectedItem = EditEstadoProyecto.Items.Contains(proy.EstadoNormalizado)
            ? proy.EstadoNormalizado
            : "Borrador";

        await CargarClientesPickerAsync(EditPickerClienteProyecto, proy.Idcliente, null, incluirSinAsignar: true);
        await UiHelper.OpenSheetAsync(EditProjectBackdrop, EditProjectSheetModal);
    }

    private async void OnCloseEditProjectSheetTapped(object? sender, TappedEventArgs e)
    {
        _imagenEditProyectoSeleccionada = null;
        await UiHelper.CloseSheetAsync(EditProjectBackdrop, EditProjectSheetModal, 550);
    }

    private async void OnSeleccionarImagenEditarProyectoClicked(object? sender, TappedEventArgs e)
    {
        var resultado = await UiHelper.PickValidatedImageAsync("Selecciona nueva portada");
        if (resultado == null) return;

        _imagenEditProyectoSeleccionada = resultado;
        var stream = await resultado.OpenReadAsync();
        ImgPreviewEditProyecto.Source = ImageSource.FromStream(() => stream);
        ImgPreviewEditProyecto.IsVisible = true;
        ImgPlaceholderEditProyecto.IsVisible = false;
        LblNombreImagenEditProyecto.Text = resultado.FileName;
        LblNombreImagenEditProyecto.IsVisible = true;
    }

    private async void OnSubmitEditarProyectoClicked(object? sender, EventArgs e) => await SubmitEditarProyectoAsync();
    private async void OnSubmitEditarProyectoClicked(object? sender, TappedEventArgs e) => await SubmitEditarProyectoAsync();

    private async Task SubmitEditarProyectoAsync()
    {
        var p = UserSession.ActiveProject;
        if (p == null) return;

        int? idCliente = p.Idcliente;
        if (EditPickerClienteProyecto.SelectedItem is UsuarioDto selCli)
            idCliente = selCli.Idusuario <= 0 ? 0 : selCli.Idusuario;

        var req = new ActualizarProyectoRequest
        {
            Idproyecto = p.Idproyecto,
            Idcliente = idCliente,
            Nombre = string.IsNullOrWhiteSpace(EditNombreProyecto.Text) ? p.Nombre : EditNombreProyecto.Text.Trim(),
            Descripcion = EditDescripcionProyecto.Text?.Trim() ?? p.Descripcion,
            Ubicacion = EditUbicacionProyecto.Text?.Trim() ?? p.Ubicacion,
            Presupuesto = UiHelper.ParseDecimal(EditPresupuestoProyecto.Text, p.Presupuesto ?? 0m),
            Estado = EditEstadoProyecto.SelectedItem?.ToString() ?? p.EstadoNormalizado
        };

        var res = await ApiService.ActualizarProyectoAsync(p.Idproyecto, req);
        if (!res.Success)
        {
            await AlertService.ShowAlertAsync("Error", res.Message, "OK");
            return;
        }

        if (_imagenEditProyectoSeleccionada != null)
        {
            var (okImg, msgImg, _) = await ApiService.SubirImagenProyectoAsync(p.Idproyecto, _imagenEditProyectoSeleccionada);
            if (!okImg)
                await AlertService.ShowAlertAsync("Aviso", $"Datos actualizados, pero la portada falló: {msgImg}", "OK");
        }

        _imagenEditProyectoSeleccionada = null;
        await UiHelper.CloseSheetAsync(EditProjectBackdrop, EditProjectSheetModal, 550);
        Helpers.UiListHelper.InvalidateDataCache();
        await CargarEstudioAsync();
        _ = CargarResumenesYMetricasAsync();
        await ShowToastAsync("Proyecto actualizado");
    }

    private async void OnEliminarProyectoFromDetailsClicked(object? sender, EventArgs e)
    {
        if (UserSession.ActiveProject == null) return;
        bool confirm = await AlertService.ShowAlertAsync(
            "Eliminar Proyecto",
            $"¿Deseas eliminar '{UserSession.ActiveProject.Nombre}' de forma permanente?",
            "Eliminar", "Cancelar");
        if (!confirm) return;

        var res = await ApiService.EliminarProyectoAsync(UserSession.ActiveProject.Idproyecto);
        if (res.Success)
        {
            UserSession.ActiveProject = null;
            await UiHelper.CloseSheetAsync(DetailsBackdrop, ProjectDetailsSheetModal, 550);
            Helpers.UiListHelper.InvalidateDataCache();
            await CargarEstudioAsync();
            _ = CargarResumenesYMetricasAsync();
            await ShowToastAsync("Proyecto eliminado");
        }
        else
        {
            await AlertService.ShowAlertAsync("Error", res.Message, "OK");
        }
    }

    // ====================== SHEET ACTIVAR SALA ======================
    private async void OnOpenNewRoomSheetClicked(object? sender, EventArgs e)
    {
        var sinSala = _todosProyectos.Where(p => !p.TieneSala).ToList();
        PickerProyectoSinSala.ItemsSource = sinSala;
        PickerProyectoSinSala.SelectedItem = sinSala.FirstOrDefault();
        PickerProyectoSinSala.IsEnabled = sinSala.Count > 0;
        LblSinProyectosSala.IsVisible = sinSala.Count == 0;

        await UiHelper.OpenSheetAsync(NewRoomBackdrop, NewRoomSheetModal);
    }

    private async void OnCloseNewRoomSheetClicked(object? sender, TappedEventArgs e) =>
        await UiHelper.CloseSheetAsync(NewRoomBackdrop, NewRoomSheetModal, 420);

    private async void OnSubmitNewRoomClicked(object? sender, EventArgs e) => await SubmitNewRoomAsync();
    private async void OnSubmitNewRoomClicked(object? sender, TappedEventArgs e) => await SubmitNewRoomAsync();

    private async Task SubmitNewRoomAsync()
    {
        if (PickerProyectoSinSala.SelectedItem is not ProyectoDto proy)
        {
            await AlertService.ShowAlertAsync("Aviso", "Selecciona un proyecto para activar su sala.", "OK");
            return;
        }

        await UiHelper.CloseSheetAsync(NewRoomBackdrop, NewRoomSheetModal, 420);
        await GenerarYCopiarInvitacionAsync(proy);
    }
}
