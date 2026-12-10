using System.Collections.ObjectModel;
using ArchiSpace3D.Models;
using ArchiSpace3D.Services;

namespace ArchiSpace3D.ViewModels;

public sealed partial class DashboardViewModel : BaseViewModel
{
    public ObservableCollection<ProyectoDto> Proyectos { get; } = new();

    public async Task<(bool Ok, bool UsedOfflineCache, string Signature)> RefreshProjectsAsync(
        int userId,
        bool isArchitect,
        Func<int, bool> isFavoriteLookup)
    {
        if (IsBusy) return (false, IsOfflineMode, string.Empty);
        IsBusy = true;

        try
        {
            var (ok, lista, _, _) = await StudioDataService.LoadProjectsFastAsync(isArchitect);
            IsOfflineMode = StudioDataService.IsLastLoadOffline;
            StatusMessage = IsOfflineMode
                ? "Modo sin conexión · mostrando última copia guardada"
                : string.Empty;

            if (!ok) return (false, IsOfflineMode, string.Empty);

            foreach (var prj in lista)
                prj.EsDestacado = isFavoriteLookup(prj.Idproyecto);

            string sig = string.Join(";", lista.Select(p =>
                $"{p.Idproyecto}|{p.Nombre}|{p.Estado}|{p.Ubicacion}|{p.Imagenurl}|{p.Codigosalaactiva}|{p.ResumenActividad}"));

            Proyectos.Clear();
            foreach (var prj in lista)
                Proyectos.Add(prj);

            return (true, IsOfflineMode, sig);
        }
        finally
        {
            IsBusy = false;
        }
    }
}
