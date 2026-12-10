using System.Net;
using System.Net.Http.Headers;

namespace ArchiSpace3D.Services;

/// <summary>
/// Ejecutor HTTP resiliente con reintentos exponenciales en GETs idempotentes
/// y renovación atómica de JWT (single-flight) ante respuestas 401.
/// </summary>
public sealed class ResilientHttpHelper
{
    private readonly HttpClient _http;
    private readonly SemaphoreSlim _refreshLock = new(1, 1);
    private readonly int[] _retryDelaysMs;

    public ResilientHttpHelper(HttpClient http, int[]? retryDelaysMs = null)
    {
        _http = http;
        _retryDelaysMs = retryDelaysMs ?? [700, 1600];
    }

    public static bool IsTransientStatus(HttpStatusCode code) =>
        code is HttpStatusCode.RequestTimeout
            or HttpStatusCode.BadGateway
            or HttpStatusCode.ServiceUnavailable
            or HttpStatusCode.GatewayTimeout;

    public async Task<HttpResponseMessage> SendWithResilienceAsync(
        Func<HttpRequestMessage> buildRequest,
        Func<string?> getToken,
        Func<Task<bool>>? tryRefreshTokenAsync,
        bool requiresAuth,
        bool allowRetry)
    {
        int maxAttempts = allowRetry ? _retryDelaysMs.Length + 1 : 1;
        HttpResponseMessage? response = null;

        for (int attempt = 0; attempt < maxAttempts; attempt++)
        {
            try
            {
                using var req = buildRequest();
                AttachBearer(req, requiresAuth, getToken);

                response?.Dispose();
                response = await _http.SendAsync(req);

                if (response.StatusCode == HttpStatusCode.Unauthorized &&
                    requiresAuth &&
                    tryRefreshTokenAsync != null)
                {
                    bool refreshed = await ExecuteSingleFlightRefreshAsync(getToken, tryRefreshTokenAsync);
                    if (refreshed)
                    {
                        using var replay = buildRequest();
                        AttachBearer(replay, requiresAuth: true, getToken);
                        response.Dispose();
                        response = await _http.SendAsync(replay);
                        return response;
                    }
                }

                if (!allowRetry || !IsTransientStatus(response.StatusCode) || attempt >= maxAttempts - 1)
                    return response;
            }
            catch (Exception ex) when (allowRetry && attempt < maxAttempts - 1 && ex is HttpRequestException or TaskCanceledException)
            {
                response?.Dispose();
                response = null;
            }

            int delayMs = _retryDelaysMs[Math.Min(attempt, _retryDelaysMs.Length - 1)];
            if (delayMs > 0)
                await Task.Delay(delayMs);
        }

        return response ?? throw new HttpRequestException("No se pudo conectar con el servidor.");
    }

    private async Task<bool> ExecuteSingleFlightRefreshAsync(
        Func<string?> getToken,
        Func<Task<bool>> tryRefreshTokenAsync)
    {
        string? tokenBeforeLock = getToken();
        await _refreshLock.WaitAsync();
        try
        {
            // Si otro hilo ya refrescó mientras esperábamos, reutilizar nuevo token sin duplicar llamada HTTP
            string? current = getToken();
            if (!string.IsNullOrWhiteSpace(current) && !string.Equals(current, tokenBeforeLock, StringComparison.Ordinal))
                return true;

            return await tryRefreshTokenAsync();
        }
        finally
        {
            _refreshLock.Release();
        }
    }

    private static void AttachBearer(HttpRequestMessage req, bool requiresAuth, Func<string?> getToken)
    {
        if (!requiresAuth) return;
        string? token = getToken();
        if (!string.IsNullOrWhiteSpace(token))
            req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
    }
}
