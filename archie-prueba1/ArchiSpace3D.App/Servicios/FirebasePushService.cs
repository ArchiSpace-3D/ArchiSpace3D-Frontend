#if ANDROID
using Plugin.Firebase.CloudMessaging;
#endif
using System.Diagnostics;

namespace ArchiSpace3D.Services
{
    public static class FirebasePushService
    {
#if ANDROID
        private static bool _listenersRegistrados = false;
#endif

        public static async Task InicializarYRegistrarAsync(bool requestPermission = true)
        {
            try
            {
                if (requestPermission)
                {
                    bool granted = await SystemNotificationService.EnsurePermissionAsync();
                    if (!granted) return;
                }

#if ANDROID
                await CrossFirebaseCloudMessaging.Current.CheckIfValidAsync();
                var token = await CrossFirebaseCloudMessaging.Current.GetTokenAsync();

                if (!string.IsNullOrEmpty(token) && UserSession.Idusuario > 0)
                {
                    await ApiService.RegistrarFcmTokenAsync(UserSession.Idusuario, token);
                }

                RegistrarListeners();
#else
                await Task.CompletedTask;
#endif
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"FirebasePushService no disponible en este entorno: {ex.Message}");
            }
        }

#if ANDROID
        private static void RegistrarListeners()
        {
            if (_listenersRegistrados) return;
            _listenersRegistrados = true;

            CrossFirebaseCloudMessaging.Current.TokenChanged += async (_, e) =>
            {
                if (UserSession.Idusuario > 0 && !string.IsNullOrEmpty(e.Token))
                {
                    await ApiService.RegistrarFcmTokenAsync(UserSession.Idusuario, e.Token);
                }
            };

            CrossFirebaseCloudMessaging.Current.NotificationReceived += (_, e) =>
            {
                int idProyecto = 0;
                if (e.Notification.Data.TryGetValue("idProyecto", out var idStr))
                    int.TryParse(idStr, out idProyecto);

                e.Notification.Data.TryGetValue("tipo", out var tipo);

                string title = !string.IsNullOrWhiteSpace(e.Notification.Title)
                    ? e.Notification.Title
                    : (e.Notification.Data.TryGetValue("titulo", out var t) ? t : "ArchiSpace");

                string body = !string.IsNullOrWhiteSpace(e.Notification.Body)
                    ? e.Notification.Body
                    : (e.Notification.Data.TryGetValue("cuerpo", out var b) ? b : string.Empty);

                SystemNotificationService.Show(title, body, idProyecto, tipo);
            };

            CrossFirebaseCloudMessaging.Current.NotificationTapped += (_, e) =>
            {
                if (e.Notification.Data.TryGetValue("idProyecto", out var idProyectoStr) &&
                    int.TryParse(idProyectoStr, out var idProyecto))
                {
                    e.Notification.Data.TryGetValue("tipo", out var tipo);
                    _ = SystemNotificationService.HandleNotificationTapAsync(idProyecto, tipo);
                }
            };
        }
#endif
    }
}
