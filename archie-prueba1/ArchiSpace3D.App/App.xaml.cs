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
                    var (reachable, unauthorized, usuario) = await ApiService.GetUsuarioWithStatusAsync(UserSession.Idusuario);
                    if (unauthorized || (reachable && usuario is not null && !usuario.Activo))
                    {
                        await UserSession.ClearSession();
                        return;
                    }

                    if (usuario != null)
                        await UserSession.UpdateProfileFieldsAsync(usuario);
                    if (reachable)
                        try { await SignalRService.ConnectAsync(); } catch { }

                    MainThread.BeginInvokeOnMainThread(() =>
                    {
                        window.Page = CreateShellForCurrentRole();
                        _ = NotificationSyncService.InitializeAfterShellAsync();
                        _ = SystemNotificationService.ConsumePendingNotificationTapAsync();
                    });
                }
            });

            window.Resumed += (_, _) =>
            {
                if (UserSession.IsAuthenticated)
                {
                    NotificationSyncService.StartForegroundPolling();
                    _ = NotificationSyncService.SyncUnreadToTrayAsync();
                    _ = SignalRService.UnirseASalasDelUsuarioAsync();
                }
            };

            window.Stopped += (_, _) => NotificationSyncService.StopForegroundPolling();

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
