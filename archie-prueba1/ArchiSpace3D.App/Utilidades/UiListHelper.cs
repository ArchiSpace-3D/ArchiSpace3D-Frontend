using ArchiSpace3D.Services;

namespace ArchiSpace3D.Helpers;

/// <summary>
/// Utilitarios compartidos para evitar reconstrucciones innecesarias de UI al cambiar de pestaña
/// y centralizar la invalidación de caché tras crear, editar o eliminar registros.
/// </summary>
public static class UiListHelper
{
    public static int CacheVersion { get; private set; }

    public static void InvalidateDataCache() => CacheVersion++;

    /// <summary>
    /// Reemplaza el origen de datos de un BindableLayout en un solo pase de diseño en lugar de Clear + Add.
    /// </summary>
    public static void ReplaceBindableItems<T>(BindableObject layout, IReadOnlyList<T> items)
    {
        BindableLayout.SetItemsSource(layout, items.ToList());
    }
}
