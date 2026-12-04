using Android.App;
using Android.Content;
using Android.Runtime;
using ArchiSpace3D.Services;
using Plugin.Firebase.CloudMessaging;

namespace ArchiSpace3D
{
    [Application]
    public class MainApplication : MauiApplication
    {
        public MainApplication(IntPtr handle, JniHandleOwnership ownership)
            : base(handle, ownership)
        {
        }

        protected override MauiApp CreateMauiApp() => MauiProgram.CreateMauiApp();

        public override void OnCreate()
        {
            base.OnCreate();
            CrearCanalDeNotificaciones();
        }

        private void CrearCanalDeNotificaciones()
        {
            const string channelId = SystemNotificationService.AndroidChannelId;
            FirebaseCloudMessagingImplementation.ChannelId = channelId;

            if (OperatingSystem.IsAndroidVersionAtLeast(26))
            {
                var notificationManager = (NotificationManager?)GetSystemService(Context.NotificationService);
                if (notificationManager == null) return;

                var channel = new NotificationChannel(channelId, "Alertas de ArchiSpace", NotificationImportance.High)
                {
                    Description = "Notificaciones de sugerencias, planos y cambios en proyectos",
                    LockscreenVisibility = NotificationVisibility.Public
                };
                channel.EnableVibration(true);
                channel.EnableLights(true);
                channel.SetShowBadge(true);

                notificationManager.CreateNotificationChannel(channel);
            }
        }
    }
}
