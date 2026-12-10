using CommunityToolkit.Mvvm.ComponentModel;

namespace ArchiSpace3D.ViewModels;

public sealed partial class SuggestionsViewModel : BaseViewModel
{
    [ObservableProperty]
    private int _selectedTab; // 0 = Todas, 1 = En revisión, 2 = Aprobadas

    [ObservableProperty]
    private string _countText = "0 en total";

    [ObservableProperty]
    private bool _hasVisible;

    public void ActualizarEstado(int totalCount, int visibleCount)
    {
        CountText = $"{Math.Max(0, totalCount)} en total";
        HasVisible = visibleCount > 0;
    }

    public static string NormalizeEstadoKey(string? estado) =>
        (estado ?? string.Empty).Trim().ToLowerInvariant() switch
        {
            "aprobada" => "aprobada",
            "rechazada" => "rechazada",
            _ => "revision"
        };

    public static List<T> FiltrarPorTab<T>(
        IEnumerable<T> source,
        int tab,
        Func<T, string?> estadoKeySelector) =>
        source.Where(it =>
            tab == 0
            || (tab == 1 && estadoKeySelector(it) == "revision")
            || (tab == 2 && estadoKeySelector(it) == "aprobada"))
        .ToList();
}
