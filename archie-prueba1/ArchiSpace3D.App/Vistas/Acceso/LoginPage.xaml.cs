using System;
using System.Threading.Tasks;
using ArchiSpace3D.Services;
using Microsoft.Maui.Controls;

namespace ArchiSpace3D.Views;

public partial class LoginPage : ContentPage
{
    public LoginPage()
    {
        InitializeComponent();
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
            double topMargin = Math.Max(16, available - 510);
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
        _ = ApiService.WarmUpServerAsync();

        MainLayout.Opacity = 0;
        MainLayout.TranslationY = 30;
        await Task.WhenAll(
            MainLayout.FadeToAsync(1, 600, Easing.CubicOut),
            MainLayout.TranslateToAsync(0, 0, 600, Easing.CubicOut)
        );
    }

    private void OnTogglePasswordVisibility(object? sender, EventArgs e)
    {
        PasswordEntry.IsPassword = !PasswordEntry.IsPassword;
        PasswordToggleIcon.Source = PasswordEntry.IsPassword
            ? "ic_eye_off_white.svg"
            : "ic_eye_on_white.svg";
    }

    private async void OnForgotPasswordTapped(object? sender, EventArgs e)
    {
        string email = await DisplayPromptAsync(
            "Recuperar contraseña",
            "Ingresa tu correo registrado para recibir instrucciones o código de verificación:",
            "Enviar",
            "Cancelar",
            placeholder: "correo@ejemplo.com",
            initialValue: EmailEntry.Text?.Trim() ?? string.Empty,
            keyboard: Keyboard.Email);

        if (string.IsNullOrWhiteSpace(email))
            return;

        if (!Helpers.ValidacionArchie.EsEmailValido(email))
        {
            await ShowToastAsync("Ingresa un correo electrónico válido.");
            return;
        }

        LoadingLabel.Text = "Enviando recuperación...";
        LoadingOverlay.IsVisible = true;
        var (ok, emailSent, msg) = await ApiService.SolicitarRecuperacionAsync(email.Trim());
        LoadingOverlay.IsVisible = false;

        if (!ok)
        {
            await ShowToastAsync(msg);
            return;
        }

        if (!emailSent)
        {
            await AlertService.ShowAlertAsync("Recuperación de acceso", msg, "Entendido");
            return;
        }

        string codigo = await DisplayPromptAsync(
            "Código de verificación",
            "Ingresa el código de 6 dígitos enviado a tu correo:",
            "Continuar",
            "Cancelar",
            placeholder: "123456",
            maxLength: 8,
            keyboard: Keyboard.Numeric);

        if (string.IsNullOrWhiteSpace(codigo))
            return;

        string nuevaPass = await DisplayPromptAsync(
            "Nueva contraseña",
            "Escribe tu nueva contraseña (mínimo 6 caracteres):",
            "Guardar",
            "Cancelar",
            placeholder: "Mínimo 6 caracteres",
            maxLength: 64);

        if (string.IsNullOrWhiteSpace(nuevaPass))
            return;

        LoadingLabel.Text = "Actualizando contraseña...";
        LoadingOverlay.IsVisible = true;
        var (resetOk, resetMsg) = await ApiService.RestablecerContrasenaAsync(email.Trim(), codigo.Trim(), nuevaPass.Trim());
        LoadingOverlay.IsVisible = false;

        if (resetOk)
        {
            EmailEntry.Text = email.Trim();
            PasswordEntry.Text = string.Empty;
        }

        await AlertService.ShowAlertAsync(resetOk ? "Contraseña actualizada" : "No se pudo restablecer", resetMsg, "Entendido");
    }

    private async void OnGoogleLoginClicked(object? sender, EventArgs e)
    {
        await GoogleLoginButton.ScaleToAsync(0.95, 70);
        await GoogleLoginButton.ScaleToAsync(1.0, 70);

        try
        {
            LoadingLabel.Text = "Conectando con Google...";
            LoadingOverlay.IsVisible = true;
            await SignalRService.DisconnectAsync();

            var authState = await SupabaseService.Client.Auth.SignIn(
                Supabase.Gotrue.Constants.Provider.Google,
                new Supabase.Gotrue.SignInOptions
                {
                    RedirectTo = "com.archispace.archie://login-callback"
                });

            if (authState?.Uri == null)
            {
                LoadingOverlay.IsVisible = false;
                await ShowToastAsync("No se pudo iniciar la autenticación con Google.");
                return;
            }

            var result = await Microsoft.Maui.Authentication.WebAuthenticator.Default.AuthenticateAsync(
                new Microsoft.Maui.Authentication.WebAuthenticatorOptions
                {
                    Url = new Uri(authState.Uri.ToString()),
                    CallbackUrl = new Uri("com.archispace.archie://login-callback")
                });

            if (result.Properties.TryGetValue("access_token", out var accessToken) && !string.IsNullOrWhiteSpace(accessToken))
            {
                var (success, message, response) = await ApiService.GoogleLoginAsync(accessToken);
                LoadingOverlay.IsVisible = false;

                if (success && response != null)
                {
                    _ = SignalRService.ConnectAsync();
                    App.SetRootPage(App.CreateShellForCurrentRole());
                    _ = NotificationSyncService.InitializeAfterShellAsync();
                    _ = SystemNotificationService.ConsumePendingNotificationTapAsync();
                }
                else
                {
                    await ShowToastAsync(message);
                }
            }
            else
            {
                LoadingOverlay.IsVisible = false;
                await ShowToastAsync("No se recibió token de acceso de Google.");
            }
        }
        catch (TaskCanceledException)
        {
            LoadingOverlay.IsVisible = false;
        }
        catch (Exception ex)
        {
            LoadingOverlay.IsVisible = false;
            await ShowToastAsync("Error Google Auth: " + ex.Message);
        }
    }

    private async void OnLoginClicked(object? sender, EventArgs e)
    {
        await LoginButton.ScaleToAsync(0.95, 70);
        await LoginButton.ScaleToAsync(1.0, 70);

        string email = EmailEntry.Text?.Trim() ?? string.Empty;
        string password = PasswordEntry.Text?.Trim() ?? string.Empty;

        if (string.IsNullOrEmpty(email) || string.IsNullOrEmpty(password))
        {
            await ShowToastAsync("Ingresa correo y contraseña.");
            return;
        }

        LoginButton.IsEnabled = false;
        ShowLoadingWithTimeout();

        try
        {
            var (success, message, response) = await ApiService.LoginAsync(email, password);

            if (success && response != null)
            {
                LoadingOverlay.IsVisible = false;
                _ = SignalRService.ConnectAsync();
                App.SetRootPage(App.CreateShellForCurrentRole());
                _ = NotificationSyncService.InitializeAfterShellAsync();
                _ = SystemNotificationService.ConsumePendingNotificationTapAsync();
            }
            else
            {
                LoadingOverlay.IsVisible = false;
                await ShowToastAsync(message);
            }
        }
        catch (Exception)
        {
            LoadingOverlay.IsVisible = false;
            await ShowToastAsync("Error de conexión");
        }
        finally
        {
            LoginButton.IsEnabled = true;
        }
    }

    private void ShowLoadingWithTimeout()
    {
        LoadingLabel.Text = "Conectando...";
        LoadingOverlay.IsVisible = true;
        _ = Task.Delay(4000).ContinueWith(t =>
        {
            if (LoadingOverlay.IsVisible)
            {
                MainThread.BeginInvokeOnMainThread(() =>
                {
                    LoadingLabel.Text = "Despertando servidor,\nesto puede tomar hasta 30s...";
                });
            }
        });
    }

    private async void OnOpenRegisterSheetClicked(object? sender, EventArgs e)
    {
        await Navigation.PushModalAsync(new RegisterPage());
    }

    private async Task ShowToastAsync(string message)
    {
        AppleToastMessage.Text = message;
        AppleToast.IsVisible = true;
        await AppleToast.FadeToAsync(1, 300);
        await Task.Delay(3000);
        await AppleToast.FadeToAsync(0, 300);
        AppleToast.IsVisible = false;
    }
}
