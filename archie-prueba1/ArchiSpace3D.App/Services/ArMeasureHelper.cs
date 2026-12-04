using System.Globalization;

namespace ArchiSpace3D.Services
{
    public static class ArMeasureHelper
    {
        public static async Task<bool> EnsureCameraPermissionAsync()
        {
            try
            {
                var status = await Permissions.CheckStatusAsync<Permissions.Camera>();
                if (status != PermissionStatus.Granted)
                    status = await Permissions.RequestAsync<Permissions.Camera>();
                return status == PermissionStatus.Granted;
            }
            catch
            {
                return false;
            }
        }

        public static UrlWebViewSource GetArViewerSource()
        {
#if ANDROID
            return new UrlWebViewSource { Url = "file:///android_asset/ar_viewer.html" };
#elif IOS || MACCATALYST
            return new UrlWebViewSource { Url = Foundation.NSBundle.MainBundle.BundlePath + "/ar_viewer.html" };
#else
            return new UrlWebViewSource { Url = "ar_viewer.html" };
#endif
        }

        /// <summary>
        /// Interpreta URLs del visor AR (archispace://medida?d=1.25 o ?valor=125cm) en metros.
        /// </summary>
        public static bool TryParseArMeasureUrl(string? url, out decimal meters)
        {
            meters = 0m;
            if (string.IsNullOrWhiteSpace(url) ||
                !url.StartsWith("archispace://medida", StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            try
            {
                var uri = new Uri(url);
                var query = uri.Query.TrimStart('?');
                foreach (var pair in query.Split('&', StringSplitOptions.RemoveEmptyEntries))
                {
                    var kv = pair.Split('=', 2);
                    if (kv.Length != 2) continue;
                    if (!kv[0].Equals("d", StringComparison.OrdinalIgnoreCase) &&
                        !kv[0].Equals("valor", StringComparison.OrdinalIgnoreCase))
                        continue;

                    string rawValue = Uri.UnescapeDataString(kv[1]);
                    return TryParseDistanceToMeters(rawValue, out meters);
                }
            }
            catch { }

            return false;
        }

        public static bool TryParseDistanceToMeters(string? rawDistance, out decimal meters)
        {
            meters = 0m;
            if (string.IsNullOrWhiteSpace(rawDistance)) return false;

            string clean = rawDistance.Replace(",", ".").Trim();
            if (clean.EndsWith("cm", StringComparison.OrdinalIgnoreCase))
            {
                if (decimal.TryParse(clean[..^2].Trim(), NumberStyles.Any, CultureInfo.InvariantCulture, out decimal cm) && cm > 0)
                {
                    meters = cm / 100m;
                    return true;
                }
                return false;
            }

            clean = clean.Replace("m", string.Empty, StringComparison.OrdinalIgnoreCase).Trim();
            if (decimal.TryParse(clean, NumberStyles.Any, CultureInfo.InvariantCulture, out decimal m) && m > 0)
            {
                meters = m;
                return true;
            }

            return false;
        }
    }
}
