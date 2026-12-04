using System.Globalization;
using System.Runtime.CompilerServices;

namespace ArchiSpace3D.Services
{
    public static class UiHelper
    {
        private static readonly HashSet<string> AllowedImageExtensions = new(StringComparer.OrdinalIgnoreCase)
        {
            ".jpg", ".jpeg", ".png", ".webp"
        };

        private static readonly ConditionalWeakTable<VisualElement, CancellationTokenSource> ToastTokens = new();
        private static readonly object ToastLock = new();

        public static bool IsDarkTheme()
        {
            var app = Application.Current;
            if (app == null) return false;
            var theme = app.UserAppTheme != AppTheme.Unspecified ? app.UserAppTheme : app.RequestedTheme;
            return theme == AppTheme.Dark;
        }

        public static void SetAppDarkMode(bool isDark)
        {
            Preferences.Default.Set("dark_mode", isDark);
            if (Application.Current != null)
                Application.Current.UserAppTheme = isDark ? AppTheme.Dark : AppTheme.Light;
        }

        public static void HapticClick()
        {
            try { HapticFeedback.Default.Perform(HapticFeedbackType.Click); } catch { }
        }

        public static void UpdateSegmentedControl(
            string activeKey,
            params (Border Segment, Label Label, string Key)[] items)
        {
            bool isDark = IsDarkTheme();
            Color activeBg = isDark ? Color.FromArgb("#3A3A3C") : Color.FromArgb("#FFFFFF");
            Color activeText = isDark ? Color.FromArgb("#FFFFFF") : Color.FromArgb("#000000");
            Color inactiveText = isDark ? Color.FromArgb("#AEAEB2") : Color.FromArgb("#6E6E73");

            foreach (var (segment, label, key) in items)
            {
                bool active = string.Equals(activeKey, key, StringComparison.OrdinalIgnoreCase);
                segment.BackgroundColor = active ? activeBg : Colors.Transparent;
                label.TextColor = active ? activeText : inactiveText;
            }
        }

        public static async Task OpenSheetAsync(BoxView backdrop, VisualElement sheet)
        {
            backdrop.IsVisible = true;
            sheet.IsVisible = true;

            await Task.WhenAll(
                backdrop.FadeToAsync(1, 200, Easing.CubicOut),
                sheet.FadeToAsync(1, 250, Easing.CubicOut),
                sheet.TranslateToAsync(0, 0, 280, Easing.CubicOut)
            );
        }

        public static async Task CloseSheetAsync(BoxView backdrop, VisualElement sheet, double translateY = 500)
        {
            await Task.WhenAll(
                backdrop.FadeToAsync(0, 180, Easing.CubicIn),
                sheet.FadeToAsync(0, 200, Easing.CubicIn),
                sheet.TranslateToAsync(0, translateY, 240, Easing.CubicIn)
            );

            backdrop.IsVisible = false;
            sheet.IsVisible = false;
        }

        public static async Task ShowToastAsync(VisualElement toast, Label label, string message, int durationMs = 2500)
        {
            CancellationTokenSource cts;
            lock (ToastLock)
            {
                if (ToastTokens.TryGetValue(toast, out var previous))
                {
                    try { previous.Cancel(); } catch { }
                    previous.Dispose();
                    ToastTokens.Remove(toast);
                }

                cts = new CancellationTokenSource();
                ToastTokens.Add(toast, cts);
            }

            try
            {
                label.Text = message;
                toast.Opacity = 0;
                toast.IsVisible = true;

                await toast.FadeToAsync(1, 200, Easing.CubicOut);
                await Task.Delay(durationMs, cts.Token);

                if (cts.IsCancellationRequested) return;
                await toast.FadeToAsync(0, 220, Easing.CubicIn);

                if (!cts.IsCancellationRequested)
                    toast.IsVisible = false;
            }
            catch (TaskCanceledException)
            {
                // Un nuevo toast reemplazó al anterior; no ocultar el nuevo.
            }
            catch { }
        }

        public static async Task<FileResult?> PickValidatedImageAsync(string pickerTitle)
        {
            var result = await FilePicker.Default.PickAsync(new PickOptions
            {
                PickerTitle = pickerTitle,
                FileTypes = FilePickerFileType.Images
            });

            if (result == null) return null;

            string ext = Path.GetExtension(result.FileName);
            if (!AllowedImageExtensions.Contains(ext))
            {
                await AlertService.ShowAlertAsync("Formato no válido", "Solo se permiten imágenes JPG, PNG o WEBP.", "OK");
                return null;
            }

            return result;
        }

        public static decimal ParseDecimal(string? raw, decimal fallback = 0m)
        {
            if (string.IsNullOrWhiteSpace(raw)) return fallback;
            var clean = raw.Replace("$", "").Trim().Replace(',', '.');
            if (decimal.TryParse(clean, NumberStyles.Any, CultureInfo.InvariantCulture, out var val))
                return val;
            if (decimal.TryParse(clean, NumberStyles.Any, CultureInfo.CurrentCulture, out val))
                return val;
            return fallback;
        }
    }
}
