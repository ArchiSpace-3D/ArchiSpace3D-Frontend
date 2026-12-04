using ArchiSpace3D.Services;

namespace ArchiSpace3D
{
    public partial class App : Application
    {
        public App()
        {
            InitializeComponent();
            bool isDark = Preferences.Get("dark_mode", false);
            UserAppTheme = isDark ? AppTheme.Dark : AppTheme.Light;

            ApiService.SessionExpired += OnSessionExpired;
            _ = SupabaseService.InitializeAsync();
        }

        private static async void OnSessionExpired()
        {
            var currentPage = Current?.Windows.FirstOrDefault()?.Page;
            if (currentPage is LoginPage) return;

            await UserSession.ClearSession();
            SetRootPage(new LoginPage());
            await AlertService.ShowAlertAsync(
                "Sesión expirada",
                "Tu sesión ha caducado por seguridad. Inicia sesión nuevamente para continuar.",
                "Entendido");
        }

        public static Page CreateShellForCurrentRole() =>
            UserSession.EsArquitecto ? new ArchitectShell() : new AppShell();

        public static string HomeRoute =>
            UserSession.EsArquitecto ? "//ArchitectDashboardPage" : "//DashboardPage";

        protected override Window CreateWindow(IActivationState? activationState)
        {
            var window = new Window(new LoginPage());

            Task.Run(async () =>
            {
                bool hasSession = await UserSession.LoadSessionAsync();
                if (hasSession)
                {
                    ApiService.ResetSessionExpiryGuard();
                    var usuario = await ApiService.GetUsuarioByIdAsync(UserSession.Idusuario);
                    if (usuario is null || !usuario.Activo)
                    {
                        await UserSession.ClearSession();
                        return;
                    }

                    await UserSession.UpdateProfileFieldsAsync(usuario);
                    try { await SignalRService.ConnectAsync(); } catch { }

                    MainThread.BeginInvokeOnMainThread(() =>
                    {
                        _ = FirebasePushService.InicializarYRegistrarAsync();
                        window.Page = CreateShellForCurrentRole();
                        _ = SystemNotificationService.ConsumePendingNotificationTapAsync();
                    });
                }
            });

            return window;
        }

        public static void SetRootPage(Page page)
        {
            var window = Current?.Windows.FirstOrDefault();
            if (window != null)
            {
                window.Page = page;
            }
        }
    }
}
