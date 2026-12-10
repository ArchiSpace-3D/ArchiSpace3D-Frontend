using ArchiSpace3D.Models;
using ArchiSpace3D.Services;

namespace ArchiSpace3D.ViewModels;

public sealed partial class SuggestionsViewModel
{
    public async Task<List<SugerenciaDto>> CargarSugerenciasAsync(int idProyecto)
    {
        IsBusy = true;
        try
        {
            var items = await ApiService.GetSugerenciasByProyectoAsync(idProyecto);
            return items ?? new List<SugerenciaDto>();
        }
        catch
        {
            return new List<SugerenciaDto>();
        }
        finally
        {
            IsBusy = false;
        }
    }

    public async Task<(bool Success, string Message, SugerenciaDto? Data)> EnviarSugerenciaAsync(
        int idProyecto,
        int idUsuario,
        string titulo,
        string descripcion,
        FileResult? foto)
    {
        var req = new CrearSugerenciaRequest
        {
            Idproyecto = idProyecto,
            Idusuario = idUsuario,
            Titulo = titulo.Trim(),
            Descripcion = descripcion.Trim()
        };

        IsBusy = true;
        try
        {
            var (success, msg, data) = await ApiService.CrearSugerenciaAsync(req);
            if (success && data != null && foto != null && data.Idsugerencia > 0)
            {
                var (okImg, _, imgUrl) = await ApiService.SubirImagenSugerenciaAsync(data.Idsugerencia, foto);
                if (okImg && !string.IsNullOrWhiteSpace(imgUrl))
                    data.Imagenurl = imgUrl;
            }
            return (success, msg, data);
        }
        finally
        {
            IsBusy = false;
        }
    }

    public async Task<(bool Success, string Message)> ActualizarEstadoAsync(int idSugerencia, string nuevoEstado)
    {
        IsBusy = true;
        try
        {
            return await ApiService.ActualizarEstadoSugerenciaAsync(idSugerencia, nuevoEstado);
        }
        finally
        {
            IsBusy = false;
        }
    }
}
