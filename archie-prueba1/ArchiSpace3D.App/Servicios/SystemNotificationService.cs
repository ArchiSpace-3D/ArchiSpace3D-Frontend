using System.Diagnostics;
using ArchiSpace3D.Views;
#if ANDROID
using Android.App;
using Android.Content;
using Android.Content.PM;
using AndroidX.Core.App;
using AndroidX.Core.Content;
#endif

namespace ArchiSpace3D.Services
{
    /// <summary>
    /// Muestra notificaciones reales en el panel de notificaciones del sistema (Android/iOS)
    /// con deduplicación automática entre SignalR y Firebase Cloud Messaging.
    /// </summary>
    public static class SystemNotificationService
    {
        public const string AndroidChannelId = "archispace_alerts_high";
        public const string ExtraFromSystemNotif = "archie_from_system_notif";
        public const string ExtraProjectId = "archie_project_id";
        public const string ExtraNotifTipo = "archie_notif_tipo";

        private static readonly object DedupLock = new();
        private static readonly Dictionary<string, DateTime> RecentKeys = new(StringComparer.OrdinalIgnoreCase);
        private static int _nextNotificationId = 1000;
        private static (int IdProyecto, string? Tipo)? _pendingTap;
        private static bool _permissionRequestedThisSession;

        public static bool AreNotificationsEnabled()
        {
#if ANDROID
            try
            {
                var context = Android.App.Application.Context;
                if (context == null) return false;

                if (OperatingSystem.IsAndroidVersionAtLeast(33) &&
                    ContextCompat.CheckSelfPermission(context, Android.Manifest.Permission.PostNotifications) != Permission.Granted)
                {
                    return false;
                }

                var manager = NotificationManagerCompat.From(context);
                return manager?.AreNotificationsEnabled() ?? false;
            }
            catch
            {
                return false;
            }
#else
            return true;
#endif
        }

        public static void OpenSystemNotificationSettings()
        {
#if ANDROID
            try
            {
                var context = Android.App.Application.Context;
                if (context == null) return;

                Intent intent;
                if (OperatingSystem.IsAndroidVersionAtLeast(26))
                {
                    intent = new Intent(Android.Provider.Settings.ActionAppNotificationSettings);
                    intent.PutExtra(Android.Provider.Settings.ExtraAppPackage, context.PackageName);
                }
                else
                {
                    intent = new Intent(Android.Provider.Settings.ActionApplicationDetailsSettings);
                    intent.SetData(Android.Net.Uri.Parse($"package:{context.PackageName}"));
                }

                intent.AddFlags(ActivityFlags.NewTask);
                context.StartActivity(intent);
            }
            catch { }
#endif
        }

        public static async Task<bool> EnsurePermissionAsync(bool forcePromptIfDenied = false)
        {
            try
            {
#if ANDROID
                if (OperatingSystem.IsAndroidVersionAtLeast(33))
                {
                    var status = await Permissions.CheckStatusAsync<Permissions.PostNotifications>();
                    if (status == PermissionStatus.Granted)
                        return AreNotificationsEnabled();

                    if (!forcePromptIfDenied && _permissionRequestedThisSession)
                        return false;

                    _permissionRequestedThisSession = true;
                    status = await MainThread.InvokeOnMainThreadAsync(() =>
                        Permissions.RequestAsync<Permissions.PostNotifications>());

                    if (status != PermissionStatus.Granted && forcePromptIfDenied)
                        OpenSystemNotificationSettings();

                    return status == PermissionStatus.Granted && AreNotificationsEnabled();
                }
                return AreNotificationsEnabled();
#else
                await Task.CompletedTask;
                return true;
#endif
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// Evita notificar al propio usuario sobre eventos que él mismo disparó en SignalR.
        /// </summary>
        public static bool ShouldNotifyCurrentUser(string? tipo)
        {
            if (string.IsNullOrWhiteSpace(tipo)) return true;
            string t = tipo.Trim().ToLowerInvariant();

            if (t == "nueva_sugerencia")
                return UserSession.EsArquitecto;

            if (t is "estado_sugerencia" or "version_creada" or "version_actual_cambiada" or "edicion")
                return UserSession.EsCliente;

            return true;
        }

        public static void Show(
            string title,
            string message,
            int idProyecto = 0,
            string? tipo = null,
            int? notificationId = null)
        {
            if (string.IsNullOrWhiteSpace(message)) return;
            string safeTitle = string.IsNullOrWhiteSpace(title) ? "ArchiSpace" : title.Trim();
            string safeBody = message.Trim();

            if (IsDuplicate(idProyecto, safeBody, notificationId))
                return;

#if ANDROID
            try
            {
                var context = Android.App.Application.Context;
                if (context == null) return;

                if (!AreNotificationsEnabled())
                {
                    return;
                }

                int notifId = notificationId is > 0
                    ? notificationId.Value
                    : Interlocked.Increment(ref _nextNotificationId);

                var launchIntent = new Intent(context, typeof(MainActivity));
                launchIntent.SetFlags(ActivityFlags.SingleTop | ActivityFlags.ClearTop);
                launchIntent.PutExtra(ExtraFromSystemNotif, true);
                launchIntent.PutExtra(ExtraProjectId, idProyecto);
                if (!string.IsNullOrWhiteSpace(tipo))
                    launchIntent.PutExtra(ExtraNotifTipo, tipo);

                var pendingFlags = PendingIntentFlags.UpdateCurrent;
                if (OperatingSystem.IsAndroidVersionAtLeast(23))
                    pendingFlags |= PendingIntentFlags.Immutable;

                var pendingIntent = PendingIntent.GetActivity(context, notifId, launchIntent, pendingFlags);

                int smallIcon = Resource.Drawable.ic_bell_white;
                if (smallIcon == 0)
                    smallIcon = context.ApplicationInfo?.Icon ?? Android.Resource.Drawable.IcDialogInfo;

                var builder = new NotificationCompat.Builder(context, AndroidChannelId);
                builder.SetSmallIcon(smallIcon);
                builder.SetColor(Android.Graphics.Color.ParseColor("#007AFF"));
                builder.SetContentTitle(safeTitle);
                builder.SetContentText(safeBody);

                var bigText = new NotificationCompat.BigTextStyle();
                bigText.BigText(safeBody);
                builder.SetStyle(bigText);

                builder.SetPriority(NotificationCompat.PriorityHigh);
                builder.SetCategory(NotificationCompat.CategoryMessage);
                builder.SetVisibility(NotificationCompat.VisibilityPublic);
                builder.SetDefaults(NotificationCompat.DefaultAll);
                builder.SetAutoCancel(true);

                if (pendingIntent != null)
                    builder.SetContentIntent(pendingIntent);

                var notification = builder.Build();
                var manager = NotificationManagerCompat.From(context);
                if (notification != null && manager != null)
                    manager.Notify(notifId, notification);
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Error mostrando notificación del sistema: {ex.Message}");
            }
#endif
        }

        public static async Task HandleNotificationTapAsync(int idProyecto, string? tipo)
        {
            if (idProyecto <= 0) return;

            if (!UserSession.IsAuthenticated || Shell.Current == null)
            {
                lock (DedupLock) { _pendingTap = (idProyecto, tipo); }
                return;
            }

            try
            {
                var proyecto = await ApiService.GetProyectoByIdAsync(idProyecto);
                if (proyecto != null)
                    UserSession.ActiveProject = proyecto;

                await MainThread.InvokeOnMainThreadAsync(async () =>
                {
                    string t = (tipo ?? string.Empty).Trim().ToLowerInvariant();
                    if (t is "nueva_sugerencia" or "estado_sugerencia")
                    {
                        var root = Microsoft.Maui.Controls.Application.Current?.Windows.FirstOrDefault()?.Page;
                        if (root != null)
                            await root.Navigation.PushModalAsync(new SuggestionsPage(idProyecto));
                        return;
                    }

                    if (Shell.Current != null)
                    {
                        string route = (t is "version_creada" or "version_actual_cambiada")
                            ? (UserSession.EsArquitecto ? "//ArchitectDesignPage" : "//DesignPage")
                            : App.HomeRoute;

                        await Shell.Current.GoToAsync(route);
                    }
                });
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Error al abrir notificación: {ex.Message}");
            }
        }

        public static async Task ConsumePendingNotificationTapAsync()
        {
            (int IdProyecto, string? Tipo)? pending;
            lock (DedupLock)
            {
                pending = _pendingTap;
                _pendingTap = null;
            }

            if (pending == null) return;
            await Task.Delay(350);
            await HandleNotificationTapAsync(pending.Value.IdProyecto, pending.Value.Tipo);
        }

        private static bool IsDuplicate(int idProyecto, string body, int? notificationId = null)
        {
            var now = DateTime.UtcNow;
            string key = $"{idProyecto}|{body}";

            lock (DedupLock)
            {
                var expired = RecentKeys
                    .Where(kv => (now - kv.Value).TotalSeconds > 20)
                    .Select(kv => kv.Key)
                    .ToList();
                foreach (var oldKey in expired) RecentKeys.Remove(oldKey);

                if (RecentKeys.ContainsKey(key))
                    return true;

                if (notificationId is > 0 && RecentKeys.ContainsKey($"id:{notificationId.Value}"))
                    return true;

                RecentKeys[key] = now;
                if (notificationId is > 0) RecentKeys[$"id:{notificationId.Value}"] = now;
                return false;
            }
        }
    }
}
