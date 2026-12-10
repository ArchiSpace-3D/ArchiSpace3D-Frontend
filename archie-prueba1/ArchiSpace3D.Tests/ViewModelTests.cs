using ArchiSpace3D.Models;
using ArchiSpace3D.ViewModels;

namespace ArchiSpace3D.Tests;

public class ViewModelTests
{
    [Fact]
    public void ArchitectClientsViewModel_FiltrarClientes_FiltersStatusAndSearch()
    {
        var clients = new List<UsuarioDto>
        {
            new() { Idusuario = 1, Nombre = "Carlos", Apellido = "Rojas", Email = "carlos@obra.co", Telefono = "3001112233", Activo = true, ProyectosCount = 2 },
            new() { Idusuario = 2, Nombre = "Laura", Apellido = "Méndez", Email = "laura@diseno.co", Telefono = "3115556677", Activo = false, ProyectosCount = 1 },
            new() { Idusuario = 3, Nombre = "Sofía", Apellido = "Paredes", Email = "sofia@casa.co", Telefono = "3209990000", Activo = true, ProyectosCount = 0 }
        };

        var vm = new ArchitectClientsViewModel { FiltroEstado = "Activos", Busqueda = "carlos" };
        vm.SetClientes(clients, 1, DateTime.UtcNow);
        var (changed, result) = vm.AplicarFiltros();

        Assert.True(changed);
        Assert.Single(result);
        Assert.Equal("Carlos Rojas", result[0].NombreCompleto);
        Assert.Equal("1 cliente", vm.ClientsCountText);
        Assert.True(vm.HasClients);
    }

    [Fact]
    public void ArchitectClientsViewModel_ContarProyectosPorCliente_GroupsValidIds()
    {
        var proyectos = new List<ProyectoDto>
        {
            new() { Idproyecto = 1, Idcliente = 10 },
            new() { Idproyecto = 2, Idcliente = 10 },
            new() { Idproyecto = 3, Idcliente = 20 },
            new() { Idproyecto = 4, Idcliente = null }
        };

        var counts = ArchitectClientsViewModel.ContarProyectosPorCliente(proyectos);

        Assert.Equal(2, counts[10]);
        Assert.Equal(1, counts[20]);
        Assert.False(counts.ContainsKey(0));
    }

    [Fact]
    public void NotificationsViewModel_ActualizarEstado_FormatsSingularPluralAndBadge()
    {
        var vm = new NotificationsViewModel();

        vm.ActualizarEstado(totalCount: 3, unreadCount: 1);
        Assert.True(vm.HasNotifications);
        Assert.True(vm.HasUnread);
        Assert.Equal("1 nueva", vm.UnreadBadgeText);

        vm.ActualizarEstado(totalCount: 3, unreadCount: 2);
        Assert.Equal("2 nuevas", vm.UnreadBadgeText);

        vm.ActualizarEstado(totalCount: 0, unreadCount: 0);
        Assert.False(vm.HasNotifications);
        Assert.False(vm.HasUnread);
        Assert.Equal("0 nuevas", vm.UnreadBadgeText);
    }

    [Fact]
    public void SpacesViewModel_FiltrarEspaciosVisibles_ExcludesCadMarkerAndNormalizesHeight()
    {
        var items = new[]
        {
            ("__PLANO_CAD__", 1),
            ("Sala Principal", 2),
            ("Cocina Integral", 3)
        };

        var visible = SpacesViewModel.FiltrarEspaciosVisibles(items, x => x.Item1);

        Assert.Equal(2, visible.Count);
        Assert.DoesNotContain(visible, x => x.Item1 == "__PLANO_CAD__");
        Assert.Equal(2.5m, SpacesViewModel.NormalizarAlto(0m));
        Assert.Equal(3.2m, SpacesViewModel.NormalizarAlto(3.2m));
    }

    [Fact]
    public void SuggestionsViewModel_FiltrarPorTab_FiltersByNormalizedEstado()
    {
        var items = new[]
        {
            (Id: 1, Key: SuggestionsViewModel.NormalizeEstadoKey("Aprobada")),
            (Id: 2, Key: SuggestionsViewModel.NormalizeEstadoKey(null)),
            (Id: 3, Key: SuggestionsViewModel.NormalizeEstadoKey("En revisión")),
            (Id: 4, Key: SuggestionsViewModel.NormalizeEstadoKey("Rechazada"))
        };

        var todas = SuggestionsViewModel.FiltrarPorTab(items, 0, x => x.Key);
        var revision = SuggestionsViewModel.FiltrarPorTab(items, 1, x => x.Key);
        var aprobadas = SuggestionsViewModel.FiltrarPorTab(items, 2, x => x.Key);

        Assert.Equal(4, todas.Count);
        Assert.Equal(2, revision.Count);
        Assert.Single(aprobadas);
        Assert.Equal(1, aprobadas[0].Id);
    }
}
