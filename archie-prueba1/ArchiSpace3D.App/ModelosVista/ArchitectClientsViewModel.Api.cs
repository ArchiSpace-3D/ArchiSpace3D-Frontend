using ArchiSpace3D.Models;
using ArchiSpace3D.Services;

namespace ArchiSpace3D.ViewModels;

public sealed partial class ArchitectClientsViewModel
{
    public async Task<(bool Ok, string? ErrorMessage)> CargarClientesAsync(int architectUserId, int cacheVersion)
    {
        if (IsBusy) return (false, null);
        IsBusy = true;

        try
        {
            var proyectos = await ApiService.GetProyectosByArquitectoAsync(architectUserId);
            var conteoPorCliente = ContarProyectosPorCliente(proyectos);

            if (conteoPorCliente.Count == 0)
            {
                SetClientes(Array.Empty<UsuarioDto>(), cacheVersion, DateTime.UtcNow);
                return (true, null);
            }

            var usuarios = await ApiService.GetUsuariosAsync();
            var filtrados = usuarios
                .Where(u => string.Equals(u.Rol, "Cliente", StringComparison.OrdinalIgnoreCase)
                         && conteoPorCliente.ContainsKey(u.Idusuario))
                .OrderBy(u => u.Nombre)
                .ToList();

            foreach (var c in filtrados)
                c.ProyectosCount = conteoPorCliente[c.Idusuario];

            SetClientes(filtrados, cacheVersion, DateTime.UtcNow);
            return (true, null);
        }
        catch (Exception ex)
        {
            return (false, ex.Message);
        }
        finally
        {
            IsBusy = false;
        }
    }

    public async Task<(bool Success, bool AvatarWarning, string Message)> GuardarClienteAsync(
        ActualizarUsuarioRequest req,
        FileResult? avatarFile)
    {
        var res = await ApiService.ActualizarUsuarioAsync(req.Idusuario, req);
        if (!res.Success)
            return (false, false, res.Message);

        if (avatarFile != null)
        {
            var (okImg, msgImg) = await ApiService.SubirAvatarUsuarioAsync(req.Idusuario, avatarFile);
            if (!okImg)
                return (true, true, $"Datos actualizados, pero la foto falló: {msgImg}");
        }

        return (true, false, "Cliente actualizado");
    }
}
