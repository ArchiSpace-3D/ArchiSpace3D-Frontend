using System;
using System.Threading.Tasks;
using ArchiSpace3D.Models;
using ArchiSpace3D.Services;
using Microsoft.Maui.Controls;

namespace ArchiSpace3D.Views
{
    public partial class RegisterPage : ContentPage
    {
        public RegisterPage()
        {
            InitializeComponent();
            RegRolPicker.SelectedIndex = 0; // Cliente por defecto
        }

        protected override void OnSizeAllocated(double width, double height)
        {
            base.OnSizeAllocated(width, height);

            if (width > height)
            {
                RootGrid.ColumnDefinitions.Clear();
                RootGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(4.5, GridUnitType.Star) });
                RootGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(5.5, GridUnitType.Star) });

                Grid.SetColumn(BgImage, 1);
                Grid.SetColumnSpan(BgImage, 1);
                HeroFadeOverlay.IsVisible = false;

                Grid.SetColumn(FormCard, 0);
                Grid.SetColumnSpan(FormCard, 1);
                FormCard.VerticalOptions = LayoutOptions.Fill;
                FormCard.BackgroundColor = Color.FromArgb("#F5060B16");
                FormCard.Margin = new Thickness(0);
                FormCard.StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = new CornerRadius(0) };
                MainLayout.VerticalOptions = LayoutOptions.Center;
            }
            else
            {
                RootGrid.ColumnDefinitions.Clear();
                RootGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

                Grid.SetColumn(BgImage, 0);
                Grid.SetColumnSpan(BgImage, 1);
                HeroFadeOverlay.IsVisible = true;

                Grid.SetColumn(FormCard, 0);
                Grid.SetColumnSpan(FormCard, 1);
                double available = RootGrid.Height > 0 ? RootGrid.Height : Math.Max(360, height - 76);
                double topMargin = Math.Max(16, available - 556);
                FormCard.VerticalOptions = LayoutOptions.Fill;
                FormCard.BackgroundColor = Colors.Transparent;
                FormCard.Margin = new Thickness(0, topMargin, 0, 0);
                FormCard.StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = new CornerRadius(0) };
                MainLayout.VerticalOptions = LayoutOptions.Start;
            }
        }

        protected override async void OnAppearing()
        {
            base.OnAppearing();
            MainLayout.Opacity = 0;
            MainLayout.TranslationY = 30;
            await Task.WhenAll(
                MainLayout.FadeToAsync(1, 600, Easing.CubicOut),
                MainLayout.TranslateToAsync(0, 0, 600, Easing.CubicOut)
            );
        }

        private async void OnBackClicked(object? sender, EventArgs e)
        {
            await Navigation.PopModalAsync();
        }

        private void OnToggleRegPasswordVisibility(object? sender, EventArgs e)
        {
            RegPasswordEntry.IsPassword = !RegPasswordEntry.IsPassword;
            RegPasswordToggleIcon.Source = RegPasswordEntry.IsPassword
                ? "ic_eye_off_white.svg"
                : "ic_eye_on_white.svg";
        }

        private async void OnSubmitRegisterClicked(object? sender, EventArgs e)
        {
            string nombre = RegNombreEntry.Text?.Trim() ?? string.Empty;
            string apellido = RegApellidoEntry.Text?.Trim() ?? string.Empty;
            string email = RegEmailEntry.Text?.Trim() ?? string.Empty;
            string password = RegPasswordEntry.Text?.Trim() ?? string.Empty;
            string? rol = RegRolPicker.SelectedItem as string;

            if (string.IsNullOrWhiteSpace(nombre) || string.IsNullOrWhiteSpace(apellido))
            {
                await AlertService.ShowAlertAsync("Datos incompletos", "Ingresa tu nombre y apellido.", "Entendido");
                return;
            }

            if (string.IsNullOrWhiteSpace(email) || !email.Contains('@') || !email.Contains('.'))
            {
                await AlertService.ShowAlertAsync("Correo inválido", "Ingresa una dirección de correo electrónico válida.", "Entendido");
                return;
            }

            if (password.Length < 6)
            {
                await AlertService.ShowAlertAsync("Contraseña corta", "La contraseña debe tener al menos 6 caracteres.", "Entendido");
                return;
            }

            if (string.IsNullOrWhiteSpace(rol))
            {
                await AlertService.ShowAlertAsync("Rol requerido", "Selecciona si te registras como Cliente o Arquitecto.", "Entendido");
                return;
            }

            BtnSubmitRegister.IsEnabled = false;
            BtnSubmitRegister.Text = "Creando cuenta...";

            try
            {
                var nuevoUsuario = new UsuarioRegistroRequest
                {
                    Nombre = nombre,
                    Apellido = apellido,
                    Email = email,
                    Contrasena = password,
                    Rol = rol
                };

                var (regOk, regMsg) = await ApiService.RegistrarUsuarioAsync(nuevoUsuario);
                if (!regOk)
                {
                    await AlertService.ShowAlertAsync("No se pudo registrar", regMsg, "Cerrar");
                    return;
                }

                // Iniciar sesión automáticamente tras el registro exitoso
                var (loginOk, _, loginData) = await ApiService.LoginAsync(email, password);
                if (loginOk && loginData != null)
                {
                    _ = SignalRService.ConnectAsync();
                    _ = FirebasePushService.InicializarYRegistrarAsync();
                    App.SetRootPage(App.CreateShellForCurrentRole());
                    return;
                }

                await AlertService.ShowAlertAsync("Cuenta creada", "Tu cuenta fue registrada con éxito. Ahora puedes iniciar sesión.", "Continuar");
                await Navigation.PopModalAsync();
            }
            catch (Exception ex)
            {
                await AlertService.ShowAlertAsync("Error de conexión", $"No fue posible completar el registro: {ex.Message}", "Cerrar");
            }
            finally
            {
                BtnSubmitRegister.IsEnabled = true;
                BtnSubmitRegister.Text = "Crear Cuenta";
            }
        }
    }
}
