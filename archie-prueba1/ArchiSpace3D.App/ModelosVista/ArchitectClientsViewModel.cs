using ArchiSpace3D.Models;
using CommunityToolkit.Mvvm.ComponentModel;

namespace ArchiSpace3D.ViewModels;

public sealed partial class ArchitectClientsViewModel : BaseViewModel
{
    private List<UsuarioDto> _todos = new();

    [ObservableProperty]
    private string _filtroEstado = "Todos";

    [ObservableProperty]
    private string _busqueda = string.Empty;

    [ObservableProperty]
    private string _clientsCountText = "0 clientes";

    [ObservableProperty]
    private bool _hasClients;

    public int LoadedCacheVersion { get; set; } = -1;
    public DateTime LastLoadedUtc { get; set; } = DateTime.MinValue;
    public string LastRenderedSignature { get; private set; } = string.Empty;
    public int TotalCount => _todos.Count;

    public bool IsCacheFresh(int currentCacheVersion, DateTime utcNow) =>
        LoadedCacheVersion == currentCacheVersion
        && _todos.Count > 0
        && (utcNow - LastLoadedUtc).TotalSeconds < 30;

    public void SetClientes(IEnumerable<UsuarioDto> clientes, int cacheVersion, DateTime utcNow)
    {
        _todos = clientes.ToList();
        LoadedCacheVersion = cacheVersion;
        LastLoadedUtc = utcNow;
    }

    public (bool SignatureChanged, List<UsuarioDto> List) AplicarFiltros()
    {
        var list = FiltrarClientes(_todos, FiltroEstado, Busqueda);
        string sig = BuildSignature(list);
        bool changed = sig != LastRenderedSignature;
        if (changed)
            LastRenderedSignature = sig;

        ClientsCountText = list.Count == 1 ? "1 cliente" : $"{list.Count} clientes";
        HasClients = list.Count > 0;
        return (changed, list);
    }

    public static Dictionary<int, int> ContarProyectosPorCliente(IEnumerable<ProyectoDto> proyectos) =>
        proyectos
            .Where(p => p.Idcliente.HasValue && p.Idcliente.Value > 0)
            .GroupBy(p => p.Idcliente!.Value)
            .ToDictionary(g => g.Key, g => g.Count());

    public static List<UsuarioDto> FiltrarClientes(
        IEnumerable<UsuarioDto> source,
        string? filtroEstado,
        string? busqueda)
    {
        IEnumerable<UsuarioDto> q = source;

        if (string.Equals(filtroEstado, "Activos", StringComparison.OrdinalIgnoreCase))
            q = q.Where(c => c.Activo);
        else if (string.Equals(filtroEstado, "Inactivos", StringComparison.OrdinalIgnoreCase))
            q = q.Where(c => !c.Activo);

        string term = (busqueda ?? string.Empty).Trim().ToLowerInvariant();
        if (!string.IsNullOrEmpty(term))
        {
            q = q.Where(c =>
                c.NombreCompleto.ToLowerInvariant().Contains(term) ||
                (c.Email ?? string.Empty).ToLowerInvariant().Contains(term) ||
                (c.Telefono ?? string.Empty).ToLowerInvariant().Contains(term));
        }

        return q.ToList();
    }

    public static string BuildSignature(IEnumerable<UsuarioDto> list) =>
        string.Join(";", list.Select(c =>
            $"{c.Idusuario}|{c.NombreCompleto}|{c.Avatarurl}|{c.ProyectosCount}|{c.Activo}"));

    public static ActualizarUsuarioRequest BuildUpdateRequest(
        UsuarioDto original,
        string? nombre,
        string? apellido,
        string? email,
        string? telefono,
        string? direccion,
        string? tipoDocumento,
        string? numeroDocumento,
        bool activo) =>
        new()
        {
            Idusuario = original.Idusuario,
            Nombre = string.IsNullOrWhiteSpace(nombre) ? original.Nombre : nombre.Trim(),
            Apellido = apellido?.Trim() ?? original.Apellido,
            Email = string.IsNullOrWhiteSpace(email) ? original.Email : email.Trim(),
            Telefono = string.IsNullOrWhiteSpace(telefono) ? null : telefono.Trim(),
            Direccion = string.IsNullOrWhiteSpace(direccion) ? null : direccion.Trim(),
            Tipodocumento = string.IsNullOrWhiteSpace(tipoDocumento) ? null : tipoDocumento,
            Numerodocumento = string.IsNullOrWhiteSpace(numeroDocumento) ? null : numeroDocumento.Trim(),
            Rol = original.Rol,
            Avatarurl = original.Avatarurl,
            Activo = activo
        };
}
