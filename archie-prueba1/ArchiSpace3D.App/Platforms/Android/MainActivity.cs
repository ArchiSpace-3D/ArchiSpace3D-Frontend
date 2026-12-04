using Android.App;
using Android.Content;
using Android.Content.PM;
using Android.OS;
using ArchiSpace3D.Services;
using Plugin.Firebase.CloudMessaging;

namespace ArchiSpace3D
{
    [Activity(Label = "Archie", Theme = "@style/Maui.SplashTheme", MainLauncher = true, LaunchMode = LaunchMode.SingleTop, ConfigurationChanges = ConfigChanges.ScreenSize | ConfigChanges.Orientation | ConfigChanges.UiMode | ConfigChanges.ScreenLayout | ConfigChanges.SmallestScreenSize | ConfigChanges.Density)]
    public class MainActivity : MauiAppCompatActivity
    {
        protected override void OnCreate(Bundle? savedInstanceState)
        {
            base.OnCreate(savedInstanceState);
            FirebaseCloudMessagingImplementation.OnNewIntent(Intent);
            ProcesarIntentNotificacionLocal(Intent);
        }

        protected override void OnNewIntent(Intent? intent)
        {
            base.OnNewIntent(intent);
            FirebaseCloudMessagingImplementation.OnNewIntent(intent);
            ProcesarIntentNotificacionLocal(intent);
        }

        private static void ProcesarIntentNotificacionLocal(Intent? intent)
        {
            if (intent == null) return;
            if (!intent.GetBooleanExtra(SystemNotificationService.ExtraFromSystemNotif, false)) return;

            int idProyecto = intent.GetIntExtra(SystemNotificationService.ExtraProjectId, 0);
            string? tipo = intent.GetStringExtra(SystemNotificationService.ExtraNotifTipo);
            intent.RemoveExtra(SystemNotificationService.ExtraFromSystemNotif);

            if (idProyecto > 0)
            {
                _ = SystemNotificationService.HandleNotificationTapAsync(idProyecto, tipo);
            }
        }
    }
}
