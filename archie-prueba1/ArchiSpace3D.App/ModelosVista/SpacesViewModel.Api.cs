using System.Collections.ObjectModel;
using ArchiSpace3D.Models;
using ArchiSpace3D.Services;

namespace ArchiSpace3D.ViewModels;

public sealed partial class SpacesViewModel
{
    public ObservableCollection<EspacioFisicoDto> Espacios { get; } = new();

    public async Task CargarEspaciosAsync(int idProyecto)
    {
        IsBusy = true;
        Espacios.Clear();

        try
        {
            var raw = await ApiService.GetEspaciosPorProyectoListaAsync(idProyecto);
            foreach (var item in FiltrarEspaciosVisibles(raw, x => x.Descripcion))
                Espacios.Add(item);
        }
        catch { }
        finally
        {
            IsBusy = false;
            ActualizarConteo(Espacios.Count);
        }
    }

    public async Task<(bool Success, string Message, EspacioFisicoDto? Data)> CrearEspacioAsync(
        int idProyecto,
        string descripcion,
        decimal largo,
        decimal ancho,
        decimal alto)
    {
        var req = new CrearEspacioFisicoRequest
        {
            Idproyecto = idProyecto,
            Descripcion = descripcion.Trim(),
            Largoaproximado = largo,
            Anchoaproximado = ancho,
            Altoaproximado = NormalizarAlto(alto),
            Puntosreferencia = "[]"
        };

        IsBusy = true;
        try
        {
            var (success, msg, data) = await ApiService.GuardarEspacioFisicoAsync(req);
            if (success && data != null)
            {
                Espacios.Add(data);
                ActualizarConteo(Espacios.Count);
            }
            return (success, msg, data);
        }
        finally
        {
            IsBusy = false;
        }
    }

    public async Task<(bool Success, string Message)> EliminarEspacioAsync(EspacioFisicoDto espacio)
    {
        IsBusy = true;
        try
        {
            var (success, msg) = await ApiService.EliminarEspacioFisicoAsync(espacio.Idespaciofisico);
            if (success)
            {
                Espacios.Remove(espacio);
                ActualizarConteo(Espacios.Count);
            }
            return (success, msg);
        }
        finally
        {
            IsBusy = false;
        }
    }
}
