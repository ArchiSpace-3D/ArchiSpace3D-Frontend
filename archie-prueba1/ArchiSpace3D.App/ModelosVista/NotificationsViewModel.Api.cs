using ArchiSpace3D.Models;
using ArchiSpace3D.Services;

namespace ArchiSpace3D.ViewModels;

public sealed partial class NotificationsViewModel
{
    public async Task<(bool Ok, List<(NotificacionDto Dto, bool EsNueva, string ProyectoNombre)> Items, List<NotificacionDto> NoLeidas)> CargarDesdeServidorAsync(
        int userId,
        bool esArquitecto)
    {
        if (IsBusy)
            return (false, new(), new());

        IsBusy = true;
        try
        {
            var proyectosTask = esArquitecto
                ? ApiService.GetProyectosByArquitectoAsync(userId)
                : ApiService.GetProyectosByClienteAsync(userId);
            var notifsTask = ApiService.GetNotificacionesAsync();
            await Task.WhenAll(proyectosTask, notifsTask);

            var proyectosDict = (proyectosTask.Result ?? new List<ProyectoDto>())
                .ToDictionary(p => p.Idproyecto, p => p.Nombre ?? string.Empty);

            var ordenadas = OrdenarPorFechaDesc(notifsTask.Result, n => n.Fechaenvio);
            var mapped = new List<(NotificacionDto Dto, bool EsNueva, string ProyectoNombre)>(ordenadas.Count);
            var noLeidas = new List<NotificacionDto>();

            foreach (var n in ordenadas)
            {
                string proyectoNombre = ResolverNombreProyecto(n.Idproyecto, proyectosDict);
                bool esNueva = n.EsNoLeida;
                mapped.Add((n, esNueva, proyectoNombre));
                if (esNueva) noLeidas.Add(n);
            }

            ActualizarEstado(mapped.Count, noLeidas.Count);
            return (true, mapped, noLeidas);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[NOTIF] Error cargando: {ex}");
            return (false, new(), new());
        }
        finally
        {
            IsBusy = false;
        }
    }

    public async Task<bool> EliminarNotificacionAsync(int idNotificacion)
    {
        IsBusy = true;
        try
        {
            var (success, _) = await ApiService.EliminarNotificacionAsync(idNotificacion);
            return success;
        }
        finally
        {
            IsBusy = false;
        }
    }
}
