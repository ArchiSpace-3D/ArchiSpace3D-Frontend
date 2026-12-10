using System.Globalization;
using ArchiSpace3D.Models;
using ArchiSpace3D.Services;

namespace ArchiSpace3D.Views;

public partial class SaveMeasurementPage : ContentPage
{
    public static event Action? OnMedicionGuardadaLocal;

    private readonly ArMeasureResult _arResult;
    private decimal _total;
    private bool _esDeduccion;

    public SaveMeasurementPage(decimal largoMedido)
        : this(new ArMeasureResult(
            largoMedido > 0 ? "distancia" : "manual",
            largoMedido,
            0m,
            0m,
            0m,
            0m,
            null,
            null))
    {
    }

    public SaveMeasurementPage(ArMeasureResult arResult)
    {
        InitializeComponent();
        _arResult = arResult;

        if (arResult.Modo == "area" && arResult.Area > 0)
        {
            ArSourceLabel.Text = arResult.Perimetro > 0
                ? $"AR Área poligonal · Perímetro {arResult.Perimetro:0.00} m"
                : "AR Área poligonal";
            UnidadPicker.SelectedIndex = 1; // m²

            decimal ancho = arResult.Ancho > 0 ? arResult.Ancho : 1m;
            decimal largo = Math.Round(arResult.Area / Math.Max(0.01m, ancho), 2);
            LargoEntry.Text = largo.ToString("0.00", CultureInfo.InvariantCulture);
            AnchoEntry.Text = ancho.ToString("0.00", CultureInfo.InvariantCulture);
            PartidaEntry.Text = "Superficie medida";
        }
        else if (arResult.Modo == "altura" && arResult.Alto > 0)
        {
            ArSourceLabel.Text = "AR Altura vertical (Piso → Techo)";
            UnidadPicker.SelectedIndex = 0; // m
            LargoCaptionLabel.Text = "Altura (m):";
            LargoEntry.Text = arResult.Alto.ToString("0.00", CultureInfo.InvariantCulture);
            AltoEntry.Text = arResult.Alto.ToString("0.00", CultureInfo.InvariantCulture);
            EtapaEntry.Text = "Albañilería";
            PartidaEntry.Text = "Altura libre";
        }
        else if (arResult.Largo > 0)
        {
            ArSourceLabel.Text = "AR Distancia lineal";
            UnidadPicker.SelectedIndex = 0; // m
            LargoEntry.Text = arResult.Largo.ToString("0.00", CultureInfo.InvariantCulture);
        }
        else
        {
            ArSourceLabel.Text = "Registro manual";
            UnidadPicker.SelectedIndex = 0;
            LargoEntry.Text = string.Empty;
        }

        CalculateTotal();
    }

    private async void OnCloseClicked(object? sender, EventArgs e)
    {
        await Navigation.PopModalAsync();
    }

    private void OnPresetChipTapped(object? sender, TappedEventArgs e)
    {
        if (e.Parameter is not string preset) return;
        switch (preset)
        {
            case "Muro":
                EtapaEntry.Text = "Albañilería";
                PartidaEntry.Text = "Muro";
                if (UnidadPicker.SelectedIndex != 1) UnidadPicker.SelectedIndex = 1;
                if (string.IsNullOrWhiteSpace(AnchoEntry.Text) || AnchoEntry.Text == "1") AnchoEntry.Text = "2.50";
                DeduccionSwitch.IsToggled = false;
                break;
            case "Piso":
                EtapaEntry.Text = "Acabados";
                PartidaEntry.Text = "Piso / Losa";
                UnidadPicker.SelectedIndex = 1;
                DeduccionSwitch.IsToggled = false;
                break;
            case "Pintura":
                EtapaEntry.Text = "Acabados";
                PartidaEntry.Text = "Pintura muro";
                UnidadPicker.SelectedIndex = 1;
                if (string.IsNullOrWhiteSpace(AnchoEntry.Text) || AnchoEntry.Text == "1") AnchoEntry.Text = "2.50";
                DeduccionSwitch.IsToggled = false;
                break;
            case "Vano":
                EtapaEntry.Text = "Carpintería";
                PartidaEntry.Text = "Descuento vano";
                UnidadPicker.SelectedIndex = 1;
                DeduccionSwitch.IsToggled = true;
                break;
            case "Altura":
                EtapaEntry.Text = "Estructura";
                PartidaEntry.Text = "Altura libre";
                UnidadPicker.SelectedIndex = 0;
                DeduccionSwitch.IsToggled = false;
                break;
        }
        CalculateTotal();
    }

    private void OnUnidadChanged(object? sender, EventArgs e)
    {
        if (UnidadPicker.SelectedIndex == 3) // U
        {
            LargoEntry.IsEnabled = false;
            AnchoContainer.IsVisible = false;
            AltoContainer.IsVisible = false;
        }
        else if (UnidadPicker.SelectedIndex == 2) // m³
        {
            LargoEntry.IsEnabled = true;
            AnchoContainer.IsVisible = true;
            AltoContainer.IsVisible = true;
        }
        else if (UnidadPicker.SelectedIndex == 1) // m²
        {
            LargoEntry.IsEnabled = true;
            AnchoContainer.IsVisible = true;
            AltoContainer.IsVisible = false;
        }
        else // m
        {
            LargoEntry.IsEnabled = true;
            AnchoContainer.IsVisible = false;
            AltoContainer.IsVisible = false;
        }

        CalculateTotal();
    }

    private void OnDeduccionToggled(object? sender, ToggledEventArgs e)
    {
        _esDeduccion = e.Value;
        CalculateTotal();
    }

    private void OnValuesChanged(object? sender, TextChangedEventArgs e) => CalculateTotal();

    private void CalculateTotal()
    {
        if (VecesEntry == null) return;

        int veces = 1;
        if (!string.IsNullOrWhiteSpace(VecesEntry.Text))
            int.TryParse(VecesEntry.Text, out veces);
        if (veces <= 0) veces = 1;

        decimal largo = 1m;
        if (LargoEntry != null && LargoEntry.IsEnabled)
            largo = UiHelper.ParseDecimal(LargoEntry.Text, 0m);

        decimal ancho = 1m;
        if (AnchoContainer != null && AnchoContainer.IsVisible)
            ancho = UiHelper.ParseDecimal(AnchoEntry.Text, 0m);

        decimal alto = 1m;
        if (AltoContainer != null && AltoContainer.IsVisible)
            alto = UiHelper.ParseDecimal(AltoEntry.Text, 0m);

        _total = veces * largo * ancho * alto;
        if (_esDeduccion) _total *= -1;

        TotalLabel.Text = _total.ToString("0.00", CultureInfo.InvariantCulture);
    }

    private async void OnSaveClicked(object? sender, EventArgs e)
    {
        if (UserSession.ActiveProject == null)
        {
            await AlertService.ShowAlertAsync("Aviso", "No hay un proyecto activo.", "OK");
            return;
        }

        int veces = 1;
        if (!string.IsNullOrWhiteSpace(VecesEntry.Text))
            int.TryParse(VecesEntry.Text, out veces);
        if (veces <= 0) veces = 1;

        decimal largo = 1m;
        if (LargoEntry.IsEnabled)
        {
            largo = UiHelper.ParseDecimal(LargoEntry.Text, 0m);
            if (largo <= 0m)
            {
                await AlertService.ShowAlertAsync("Medida requerida", "Ingresa un largo mayor a 0 metros.", "Entendido");
                return;
            }
        }

        decimal ancho = 1m;
        if (AnchoContainer.IsVisible)
        {
            ancho = UiHelper.ParseDecimal(AnchoEntry.Text, 0m);
            if (ancho <= 0m)
            {
                await AlertService.ShowAlertAsync("Ancho requerido", "Ingresa un ancho mayor a 0 metros.", "Entendido");
                return;
            }
        }

        decimal alto = _arResult.Alto > 0 ? _arResult.Alto : 1m;
        if (AltoContainer.IsVisible)
        {
            alto = UiHelper.ParseDecimal(AltoEntry.Text, 0m);
            if (alto <= 0m)
            {
                await AlertService.ShowAlertAsync("Alto requerido", "Ingresa un alto mayor a 0 metros.", "Entendido");
                return;
            }
        }

        _total = veces * largo * ancho * (AltoContainer.IsVisible ? alto : 1m);
        if (_esDeduccion) _total *= -1;

        BtnGuardarComputo.IsEnabled = false;
        try
        {
            var req = new CrearMedicionRequest
            {
                Idproyecto = UserSession.ActiveProject.Idproyecto,
                Distancia = largo,
                Puntoinicial = !string.IsNullOrWhiteSpace(_arResult.PuntoInicialJson)
                    ? _arResult.PuntoInicialJson
                    : "{\"x\":0, \"y\":0, \"z\":0}",
                Puntofinal = !string.IsNullOrWhiteSpace(_arResult.PuntoFinalJson)
                    ? _arResult.PuntoFinalJson
                    : "{\"x\":0, \"y\":0, \"z\":0}",
                Fechamedicion = DateTime.UtcNow,
                Etapa = string.IsNullOrWhiteSpace(EtapaEntry.Text) ? "General" : EtapaEntry.Text.Trim(),
                Partida = string.IsNullOrWhiteSpace(PartidaEntry.Text) ? "Medición" : PartidaEntry.Text.Trim(),
                Descripcion = string.IsNullOrWhiteSpace(DescEntry.Text) ? null : DescEntry.Text.Trim(),
                Veces = veces,
                Largo = largo,
                Ancho = ancho,
                Alto = alto,
                Unidad = UnidadPicker.SelectedItem?.ToString() ?? "m",
                Totalparcial = _total
            };

            var (success, msg) = await ApiService.GuardarMedicionAsync(req);
            if (success)
            {
                OnMedicionGuardadaLocal?.Invoke();
                await Navigation.PopModalAsync();
            }
            else
            {
                await AlertService.ShowAlertAsync("Error", $"No se pudo guardar: {msg}", "OK");
            }
        }
        finally
        {
            BtnGuardarComputo.IsEnabled = true;
        }
    }
}
