using CommunityToolkit.Mvvm.ComponentModel;

namespace ArchiSpace3D.ViewModels;

public sealed partial class NotificationsViewModel : BaseViewModel
{
    [ObservableProperty]
    private int _unreadCount;

    [ObservableProperty]
    private string _unreadBadgeText = "0 nuevas";

    [ObservableProperty]
    private bool _hasNotifications;

    [ObservableProperty]
    private bool _hasUnread;

    public void ActualizarEstado(int totalCount, int unreadCount)
    {
        UnreadCount = Math.Max(0, unreadCount);
        HasUnread = UnreadCount > 0;
        UnreadBadgeText = UnreadCount == 1 ? "1 nueva" : $"{UnreadCount} nuevas";
        HasNotifications = totalCount > 0;
    }

    public static List<T> OrdenarPorFechaDesc<T>(IEnumerable<T>? source, Func<T, DateTime?> fechaSelector) =>
        source == null
            ? new List<T>()
            : source.OrderByDescending(fechaSelector).ToList();

    public static string ResolverNombreProyecto(int idProyecto, IReadOnlyDictionary<int, string> proyectosPorId) =>
        idProyecto > 0 && proyectosPorId.TryGetValue(idProyecto, out var nombre)
            ? (nombre ?? string.Empty)
            : string.Empty;

    public static bool ContieneNotificacion(IEnumerable<int> existingIds, int candidateId) =>
        existingIds.Contains(candidateId);
}
