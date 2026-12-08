namespace ArchiSpace3D.Views;

public partial class CustomAlertPage : ContentPage
{
    private readonly TaskCompletionSource<bool> _tcs;
    private readonly bool _hayCancelar;
    private bool _cerrando;

    public CustomAlertPage(string title, string message, string acceptText, string? cancelText, TaskCompletionSource<bool> tcs)
    {
        InitializeComponent();
        _tcs = tcs;
        _hayCancelar = !string.IsNullOrEmpty(cancelText);

        TitleLabel.Text = title;
        MessageLabel.Text = message;
        ActionButton.Text = acceptText;

        bool isDark = Application.Current?.RequestedTheme == AppTheme.Dark;
        string t = (title ?? "").ToLowerInvariant();

        bool esError = t.Contains("error") || t.Contains("fallo") || t.Contains("excep") ||
                       t.Contains("incorrect") || t.Contains("denegad");
        bool esAdvertencia = t.Contains("aviso") || t.Contains("advertencia") || t.Contains("sesi") ||
                             t.Contains("seguro") || t.Contains("eliminar");

        // Rojo solo en confirmaciones delicadas (con botón Cancelar); en el resto, azul
        bool destructivo = _hayCancelar && (esError || esAdvertencia);

        string rojo = isDark ? "#FF453A" : "#D93025";
        string azul = isDark ? "#0A84FF" : "#1A5FDC";

        ActionButton.TextColor = Color.FromArgb(destructivo ? rojo : azul);

        if (_hayCancelar)
        {
            CancelButton.Text = cancelText;
            CancelButton.TextColor = Color.FromArgb(azul);
            CancelCard.IsVisible = true;
        }
    }

    private async Task CerrarAsync(bool resultado)
    {
        if (_cerrando) return;
        _cerrando = true;

        try { await Navigation.PopModalAsync(false); }
        catch { }

        _tcs.TrySetResult(resultado);
    }

    private async void OnDismissClicked(object? sender, EventArgs e) => await CerrarAsync(true);

    private async void OnCancelClicked(object? sender, EventArgs e) => await CerrarAsync(false);

    // Tocar el fondo: en confirmaciones cancela; en avisos simples solo cierra
    private async void OnBackdropTapped(object? sender, TappedEventArgs e) => await CerrarAsync(!_hayCancelar);

    // Evita que un toque sobre la tarjeta se cuente como toque en el fondo
    private void OnSheetTapped(object? sender, TappedEventArgs e) { }

    protected override bool OnBackButtonPressed()
    {
        _ = CerrarAsync(false);
        return true;
    }
}
