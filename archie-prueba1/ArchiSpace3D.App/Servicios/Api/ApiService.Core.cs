using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using ArchiSpace3D.Models;

namespace ArchiSpace3D.Services
{
    public static partial class ApiService
    {
        private static HttpClient _http = CreateDefaultHttpClient();
        private static ResilientHttpHelper _resilient = new(_http);

        private static readonly JsonSerializerOptions _jsonOptions = new()
        {
            PropertyNameCaseInsensitive = true
        };

        private static int _sessionExpiredSignaled;
        public static event Action? SessionExpired;

        private static HttpClient CreateDefaultHttpClient() => new()
        {
            Timeout = TimeSpan.FromSeconds(40)
        };

        internal static void ConfigureHttpClientForTests(HttpClient? client)
        {
            _http = client ?? CreateDefaultHttpClient();
            _resilient = new ResilientHttpHelper(_http);
        }

        private static string ApiRoot => $"{UserSession.BaseUrl.TrimEnd('/')}/api";

        public static void ResetSessionExpiryGuard() =>
            Interlocked.Exchange(ref _sessionExpiredSignaled, 0);

        public static void ClearAuthHeader() =>
            _http.DefaultRequestHeaders.Authorization = null;

        public static async Task WarmUpServerAsync()
        {
            try
            {
                using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(15));
                await _http.GetAsync(UserSession.BaseUrl.TrimEnd('/'), cts.Token);
            }
            catch { }
        }

        private static void CheckUnauthorized(HttpStatusCode statusCode, bool requiresAuth)
        {
            if (!requiresAuth || statusCode != HttpStatusCode.Unauthorized || !UserSession.IsAuthenticated)
                return;

            if (Interlocked.CompareExchange(ref _sessionExpiredSignaled, 1, 0) == 0)
            {
                MainThread.BeginInvokeOnMainThread(() => SessionExpired?.Invoke());
            }
        }

        private static void AttachAuth(HttpRequestMessage request)
        {
            if (!string.IsNullOrEmpty(UserSession.Token))
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", UserSession.Token);
        }

        private static Task<HttpResponseMessage> ExecuteResilientAsync(
            Func<HttpRequestMessage> buildRequest,
            bool requiresAuth,
            bool allowRetry) =>
            _resilient.SendWithResilienceAsync(
                buildRequest,
                () => UserSession.Token,
                TryRefreshSessionAsync,
                requiresAuth,
                allowRetry);

        private static async Task<bool> TryRefreshSessionAsync()
        {
            var currentRefresh = UserSession.RefreshToken;
            if (string.IsNullOrWhiteSpace(currentRefresh))
                return false;

            try
            {
                using var req = new HttpRequestMessage(HttpMethod.Post, $"{ApiRoot}/usuario/refresh")
                {
                    Content = new StringContent(
                        JsonSerializer.Serialize(new { refreshToken = currentRefresh }),
                        Encoding.UTF8,
                        "application/json")
                };

                using var resp = await _http.SendAsync(req);
                if (!resp.IsSuccessStatusCode) return false;

                var body = await resp.Content.ReadAsStringAsync();
                var data = JsonSerializer.Deserialize<LoginResponse>(body, _jsonOptions);
                if (data == null || string.IsNullOrWhiteSpace(data.Token)) return false;

                await UserSession.SetSessionAsync(data, UserSession.BaseUrl);
                ResetSessionExpiryGuard();
                return true;
            }
            catch
            {
                return false;
            }
        }

        private static string ExtractErrorMessage(string rawBody, int statusCode)
        {
            if (string.IsNullOrWhiteSpace(rawBody))
                return $"Error del servidor (HTTP {statusCode}).";

            try
            {
                using var doc = JsonDocument.Parse(rawBody);
                var root = doc.RootElement;
                if (root.ValueKind == JsonValueKind.Object)
                {
                    if (root.TryGetProperty("message", out var msg) && msg.ValueKind == JsonValueKind.String)
                        return msg.GetString() ?? rawBody;
                    if (root.TryGetProperty("title", out var title) && title.ValueKind == JsonValueKind.String)
                        return title.GetString() ?? rawBody;
                }
            }
            catch { }

            return rawBody.Trim('"');
        }

        private static async Task<(bool Reachable, bool Unauthorized, T? Data)> GetWithStatusAsync<T>(string endpoint, bool requiresAuth = true)
        {
            try
            {
                using var response = await ExecuteResilientAsync(
                    () => new HttpRequestMessage(HttpMethod.Get, $"{ApiRoot}/{endpoint}"),
                    requiresAuth,
                    allowRetry: true);

                if (!response.IsSuccessStatusCode)
                {
                    bool unauth = response.StatusCode == HttpStatusCode.Unauthorized;
                    CheckUnauthorized(response.StatusCode, requiresAuth);
                    return (true, unauth, default);
                }

                var json = await response.Content.ReadAsStringAsync();
                return (true, false, JsonSerializer.Deserialize<T>(json, _jsonOptions));
            }
            catch
            {
                return (false, false, default);
            }
        }

        private static async Task<T?> GetAsync<T>(string endpoint, bool requiresAuth = true)
        {
            var (_, _, data) = await GetWithStatusAsync<T>(endpoint, requiresAuth);
            return data;
        }

        private static async Task<List<T>> GetListAsync<T>(string endpoint) =>
            await GetAsync<List<T>>(endpoint) ?? new List<T>();

        private static async Task<(bool Success, string Message)> SendAsync(
            HttpMethod method,
            string endpoint,
            object? body = null,
            bool requiresAuth = true)
        {
            try
            {
                string? payload = body != null ? JsonSerializer.Serialize(body) : null;
                using var response = await ExecuteResilientAsync(() =>
                {
                    var req = new HttpRequestMessage(method, $"{ApiRoot}/{endpoint}");
                    if (payload != null)
                        req.Content = new StringContent(payload, Encoding.UTF8, "application/json");
                    return req;
                }, requiresAuth, allowRetry: method == HttpMethod.Get);

                var responseText = await response.Content.ReadAsStringAsync();

                if (!response.IsSuccessStatusCode)
                {
                    CheckUnauthorized(response.StatusCode, requiresAuth);
                    return (false, ExtractErrorMessage(responseText, (int)response.StatusCode));
                }

                return (true, "OK");
            }
            catch (TaskCanceledException)
            {
                return (false, "El servidor tardó demasiado en responder. Intenta de nuevo.");
            }
            catch (Exception ex)
            {
                return (false, $"Error de conexión: {ex.Message}");
            }
        }

        private static async Task<(bool Success, string Message, TResponse? Data)> SendAsync<TResponse>(
            HttpMethod method,
            string endpoint,
            object? body = null,
            bool requiresAuth = true)
        {
            try
            {
                string? payload = body != null ? JsonSerializer.Serialize(body) : null;
                using var response = await ExecuteResilientAsync(() =>
                {
                    var req = new HttpRequestMessage(method, $"{ApiRoot}/{endpoint}");
                    if (payload != null)
                        req.Content = new StringContent(payload, Encoding.UTF8, "application/json");
                    return req;
                }, requiresAuth, allowRetry: method == HttpMethod.Get);

                var responseText = await response.Content.ReadAsStringAsync();

                if (!response.IsSuccessStatusCode)
                {
                    CheckUnauthorized(response.StatusCode, requiresAuth);
                    return (false, ExtractErrorMessage(responseText, (int)response.StatusCode), default);
                }

                if (string.IsNullOrWhiteSpace(responseText))
                    return (true, "OK", default);

                var data = JsonSerializer.Deserialize<TResponse>(responseText, _jsonOptions);
                return (true, "OK", data);
            }
            catch (TaskCanceledException)
            {
                return (false, "El servidor tardó demasiado en responder. Intenta de nuevo.", default);
            }
            catch (Exception ex)
            {
                return (false, $"Error de conexión: {ex.Message}", default);
            }
        }

        private static async Task<(bool Success, string Message, string? Url)> UploadImageAsync(string endpoint, FileResult fileResult)
        {
            try
            {
                await using var stream = await fileResult.OpenReadAsync();
                using var request = new HttpRequestMessage(HttpMethod.Post, $"{ApiRoot}/{endpoint}");
                AttachAuth(request);

                using var content = new MultipartFormDataContent();
                var fileContent = new StreamContent(stream);
                string ext = Path.GetExtension(fileResult.FileName).ToLowerInvariant();
                string mimeType = ext switch
                {
                    ".png" => "image/png",
                    ".webp" => "image/webp",
                    _ => "image/jpeg"
                };
                fileContent.Headers.ContentType = new MediaTypeHeaderValue(mimeType);
                content.Add(fileContent, "file", fileResult.FileName);
                request.Content = content;

                using var response = await _http.SendAsync(request);
                var body = await response.Content.ReadAsStringAsync();

                if (!response.IsSuccessStatusCode)
                {
                    CheckUnauthorized(response.StatusCode, requiresAuth: true);
                    return (false, ExtractErrorMessage(body, (int)response.StatusCode), null);
                }

                using var doc = JsonDocument.Parse(body);
                var url = doc.RootElement.TryGetProperty("url", out var prop) ? prop.GetString() : null;
                return (true, "Imagen actualizada.", url);
            }
            catch (Exception ex)
            {
                return (false, $"Error subiendo imagen: {ex.Message}", null);
            }
        }
    }
}
