using ArchiSpace3D.Views;

namespace ArchiSpace3D.Services;

public static class AlertService
{
    public static Task<bool> ShowAlertAsync(string title, string message, string acceptText = "OK", string? cancelText = null)
    {
        var tcs = new TaskCompletionSource<bool>();

        MainThread.BeginInvokeOnMainThread(async () =>
        {
            try
            {
                var current = Application.Current?.Windows.FirstOrDefault()?.Page;
                if (current == null)
                {
                    tcs.TrySetResult(false);
                    return;
                }

                var alertPage = new CustomAlertPage(title, message, acceptText, cancelText, tcs);
                await current.Navigation.PushModalAsync(alertPage, false);
            }
            catch
            {
                tcs.TrySetResult(false);
            }
        });

        return tcs.Task;
    }
}
