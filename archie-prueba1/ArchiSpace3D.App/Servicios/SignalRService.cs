using ArchiSpace3D.Models;
using Microsoft.AspNetCore.SignalR.Client;

namespace ArchiSpace3D.Services
{
    public static class SignalRService
    {
        private static readonly SemaphoreSlim _connectionLock = new(1, 1);
        private static readonly object _salasLock = new();
        private static readonly HashSet<int> _salasUnidas = new();
        private static List<int> _proyectosUsuario = new();
        private static HubConnection? _connection;

        public static event Action<NotificacionDto>? NotificacionRecibida;

        public static bool IsConnected => _connection?.State == HubConnectionState.Connected;

        public static async Task ConnectAsync()
        {
            if (string.IsNullOrWhiteSpace(UserSession.Token))
                return;

            await _connectionLock.WaitAsync();
            try
            {
                if (_connection != null && _connection.State != HubConnectionState.Disconnected)
                    return;

                if (_connection != null)
                {
                    try { await _connection.DisposeAsync(); } catch { }
                    _connection = null;
                }

                var hub = new HubConnectionBuilder()
                    .WithUrl($"{UserSession.BaseUrl.TrimEnd('/')}/hubs/sala", options =>
                    {
                        options.AccessTokenProvider = () => Task.FromResult<string?>(UserSession.Token);
                    })
                    .WithAutomaticReconnect()
                    .Build();

                hub.On<NotificacionDto>("NuevaNotificacion", n =>
                {
                    NotificationSyncService.MarkShownUpTo(n.Idnotificacion);
                    if (SystemNotificationService.ShouldNotifyCurrentUser(n.Tipo))
                    {
                        SystemNotificationService.Show(
                            n.TituloLegible,
                            n.Mensaje,
                            n.Idproyecto,
                            n.Tipo,
                            n.Idnotificacion);
                    }

                    MainThread.BeginInvokeOnMainThread(() => NotificacionRecibida?.Invoke(n));
                });

                hub.Reconnected += async _ =>
                {
                    List<int> salas;
                    lock (_salasLock) { salas = _salasUnidas.ToList(); }

                    foreach (var id in salas)
                    {
                        try { await hub.InvokeAsync("UnirseASala", id); } catch { }
                    }
                };

                await hub.StartAsync();
                _connection = hub;
            }
            finally
            {
                _connectionLock.Release();
            }
        }

        public static void RegistrarProyectos(IEnumerable<int> ids)
        {
            lock (_salasLock)
            {
                _proyectosUsuario = ids.Distinct().ToList();
            }
        }

        public static async Task UnirseASalaAsync(int idProyecto)
        {
            var conn = _connection;
            if (conn?.State != HubConnectionState.Connected) return;

            lock (_salasLock)
            {
                if (_salasUnidas.Contains(idProyecto)) return;
            }

            try
            {
                await conn.InvokeAsync("UnirseASala", idProyecto);
                lock (_salasLock) { _salasUnidas.Add(idProyecto); }
            }
            catch { }
        }

        public static async Task UnirseASalasDelUsuarioAsync()
        {
            List<int> proyectos;
            lock (_salasLock) { proyectos = _proyectosUsuario.ToList(); }

            foreach (var id in proyectos)
                await UnirseASalaAsync(id);
        }

        public static async Task SyncUserProjectsAsync(IEnumerable<int> projectIds)
        {
            try
            {
                RegistrarProyectos(projectIds);
                if (!IsConnected)
                    await ConnectAsync();
                await UnirseASalasDelUsuarioAsync();
            }
            catch { }
        }

        public static async Task DisconnectAsync()
        {
            await _connectionLock.WaitAsync();
            try
            {
                if (_connection != null)
                {
                    try { await _connection.StopAsync(); } catch { }
                    try { await _connection.DisposeAsync(); } catch { }
                    _connection = null;
                }

                lock (_salasLock)
                {
                    _salasUnidas.Clear();
                    _proyectosUsuario.Clear();
                }
            }
            finally
            {
                _connectionLock.Release();
            }
        }
    }
}
