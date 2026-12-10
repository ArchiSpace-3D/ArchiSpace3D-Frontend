using CommunityToolkit.Mvvm.ComponentModel;

namespace ArchiSpace3D.ViewModels;

public sealed partial class SpacesViewModel : BaseViewModel
{
    public const string CadMarkerName = "__PLANO_CAD__";

    [ObservableProperty]
    private bool _hasSpaces;

    [ObservableProperty]
    private int _spacesCount;

    public void ActualizarConteo(int count)
    {
        SpacesCount = Math.Max(0, count);
        HasSpaces = SpacesCount > 0;
    }

    public static List<T> FiltrarEspaciosVisibles<T>(
        IEnumerable<T>? items,
        Func<T, string?> descripcionSelector)
    {
        if (items == null) return new List<T>();

        return items
            .Where(x => x != null && !string.Equals(
                descripcionSelector(x),
                CadMarkerName,
                StringComparison.OrdinalIgnoreCase))
            .ToList();
    }

    public static decimal NormalizarAlto(decimal alto) => alto <= 0 ? 2.5m : alto;
}
