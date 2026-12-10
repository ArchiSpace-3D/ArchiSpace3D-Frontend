using ArchiSpace3D.Models;

namespace ArchiSpace3D.Services
{
    /// <summary>
    /// Sincroniza notificaciones no leídas con el panel nativo del dispositivo al iniciar sesión,
    /// volver del segundo plano o reconectar, complementando a FCM y SignalR.
    /// </summary>
    public static class NotificationSyncService
    {
        private static readonly SemaphoreSlim SyncLock = new(1, 1);
        private static CancellationTokenSource? _pollCts;
        private static bool _promptedAfterShell;

        public static int LastUnreadCount { get; private set; }
        public static event Action<int>? UnreadCountUpdated;

        private static string LastNotifiedKey => $"last_notified_id_{UserSession.Idusuario}";

        public static void MarkShownUpTo(int notificationId)
        {
            if (UserSession.Idusuario <= 0 || notificationId <= 0) return;
            int current = Preferences.Default.Get(LastNotifiedKey, 0);
            if (notificationId > current)
                Preferences.Default.Set(LastNotifiedKey, notificationId);
        }

        public static async Task InitializeAfterShellAsync()
        {
            if (!UserSession.IsAuthenticated) return;

            await Task.Delay(700);
            if (!UserSession.IsAuthenticated) return;

            if (!_promptedAfterShell)
            {
                _promptedAfterShell = true;
                await SystemNotificationService.EnsurePermissionAsync();
            }

            _ = FirebasePushService.InicializarYRegistrarAsync(requestPermission: false);
            await SyncUnreadToTrayAsync(maxInitialPopups: 2);
            StartForegroundPolling();
        }

        public static void StartForegroundPolling()
        {
            StopForegroundPolling();
            if (!UserSession.IsAuthenticated) return;

            var cts = new CancellationTokenSource();
            _pollCts = cts;

            _ = Task.Run(async () =>
            {
                while (!cts.IsCancellationRequested)
                {
                    try
                    {
                        await Task.Delay(TimeSpan.FromSeconds(25), cts.Token);
                        if (cts.IsCancellationRequested || !UserSession.IsAuthenticated) break;
                        await SyncUnreadToTrayAsync(maxInitialPopups: 3);
                    }
                    catch (OperationCanceledException)
                    {
                        break;
                    }
                    catch { }
                }
            }, cts.Token);
        }

        public static void StopForegroundPolling()
        {
            try
            {
                _pollCts?.Cancel();
                _pollCts?.Dispose();
            }
            catch { }
            _pollCts = null;
        }

        public static Task RefreshUnreadBadgeAsync() => SyncUnreadToTrayAsync(maxInitialPopups: 0);

        public static void SetUnreadCount(int unreadCount)
        {
            LastUnreadCount = Math.Max(0, unreadCount);
            MainThread.BeginInvokeOnMainThread(() => UnreadCountUpdated?.Invoke(LastUnreadCount));
        }

        public static async Task SyncUnreadToTrayAsync(int maxInitialPopups = 3)
        {
            if (!UserSession.IsAuthenticated || UserSession.Idusuario <= 0) return;
            if (!await SyncLock.WaitAsync(0)) return;

            try
            {
                var list = await ApiService.GetNotificacionesAsync();
                if (list == null) return;

                int unreadCount = list.Count(n => n.EsNoLeida);
                LastUnreadCount = unreadCount;
                MainThread.BeginInvokeOnMainThread(() => UnreadCountUpdated?.Invoke(unreadCount));

                if (list.Count == 0 || !SystemNotificationService.AreNotificationsEnabled())
                    return;

                int maxId = list.Max(n => n.Idnotificacion);
                int lastSeen = Preferences.Default.Get(LastNotifiedKey, 0);
                bool firstSync = lastSeen <= 0;

                var nuevas = list
                    .Where(n => n.EsNoLeida &&
                                n.Idnotificacion > lastSeen &&
                                SystemNotificationService.ShouldNotifyCurrentUser(n.Tipo))
                    .OrderByDescending(n => n.Idnotificacion)
                    .Take(firstSync ? Math.Min(2, maxInitialPopups) : maxInitialPopups)
                    .OrderBy(n => n.Idnotificacion)
                    .ToList();

                foreach (var n in nuevas)
                {
                    SystemNotificationService.Show(
                        n.TituloLegible,
                        n.Mensaje,
                        n.Idproyecto,
                        n.Tipo,
                        n.Idnotificacion);
                }

                if (maxId > lastSeen)
                    Preferences.Default.Set(LastNotifiedKey, maxId);
            }
            catch { }
            finally
            {
                SyncLock.Release();
            }
        }

        public static void ResetSessionState()
        {
            StopForegroundPolling();
            _promptedAfterShell = false;
            LastUnreadCount = 0;
        }
    }
}
