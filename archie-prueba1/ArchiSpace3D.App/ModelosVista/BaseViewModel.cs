using CommunityToolkit.Mvvm.ComponentModel;

namespace ArchiSpace3D.ViewModels;

/// <summary>
/// Clase base MVVM usando CommunityToolkit.Mvvm para desacoplar lógica de estado de las vistas XAML.
/// </summary>
public abstract partial class BaseViewModel : ObservableObject
{
    [ObservableProperty]
    private bool _isBusy;

    [ObservableProperty]
    private bool _isOfflineMode;

    [ObservableProperty]
    private string _statusMessage = string.Empty;
}
