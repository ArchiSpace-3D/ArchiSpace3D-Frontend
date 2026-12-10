using ArchiSpace3D.Models;

namespace ArchiSpace3D.Services
{
    public static partial class ApiService
    {
        // ─── Invitaciones ──────────────────────────────────────────────────

        public static Task<(bool Success, string Message, InvitacionDto? Data)> CrearInvitacionAsync(
            int idProyecto,
            string codigo,
            DateTime? fechaExpiracion = null) =>
            SendAsync<InvitacionDto>(
                HttpMethod.Post,
                "invitacion",
                new CrearInvitacionRequest
                {
                    Idproyecto = idProyecto,
                    Idarquitecto = UserSession.Idusuario,
                    Codigo = codigo.Trim().ToUpperInvariant(),
                    Fechaexpiracion = fechaExpiracion
                });

        public static Task<(bool Success, string Message)> UsarInvitacionAsync(string codigo) =>
            SendAsync(
                HttpMethod.Put,
                $"invitacion/codigo/{Uri.EscapeDataString(codigo.Trim().ToUpperInvariant())}/usar",
                new UsarInvitacionRequest { IdClienteUsado = UserSession.Idusuario });

        // ─── Mediciones ────────────────────────────────────────────────────

        public static async Task<List<MedicionDto>> GetMedicionesByProyectoAsync(int idProyecto)
        {
            var (reachable, _, list) = await GetWithStatusAsync<List<MedicionDto>>($"Medicion/proyecto/{idProyecto}");
            if (reachable && list != null)
            {
                try
                {
                    await LocalCacheService.SaveMeasurementsJsonAsync(
                        UserSession.Idusuario,
                        idProyecto,
                        System.Text.Json.JsonSerializer.Serialize(list));
                }
                catch { }
                return list;
            }

            try
            {
                var cachedJson = await LocalCacheService.LoadMeasurementsJsonAsync(UserSession.Idusuario, idProyecto);
                if (!string.IsNullOrWhiteSpace(cachedJson))
                    return System.Text.Json.JsonSerializer.Deserialize<List<MedicionDto>>(cachedJson, _jsonOptions)
                           ?? new List<MedicionDto>();
            }
            catch { }

            return new List<MedicionDto>();
        }

        public static Task<(bool Success, string Message)> GuardarMedicionAsync(CrearMedicionRequest request) =>
            SendAsync(HttpMethod.Post, "Medicion", request);

        public static Task<(bool Success, string Message)> EliminarMedicionAsync(int id) =>
            SendAsync(HttpMethod.Delete, $"Medicion/{id}");

        // ─── Notificaciones ────────────────────────────────────────────────

        public static Task<List<NotificacionDto>> GetNotificacionesAsync() =>
            GetListAsync<NotificacionDto>("notificacion/mis-notificaciones");

        public static Task<(bool Success, string Message)> MarcarNotificacionLeidaAsync(int idNotificacion) =>
            SendAsync(HttpMethod.Put, $"notificacion/{idNotificacion}/leer");

        public static Task<(bool Success, string Message)> MarcarTodasNotificacionesLeidasAsync() =>
            SendAsync(HttpMethod.Put, "notificacion/leer-todas");

        public static Task<(bool Success, string Message)> EliminarNotificacionAsync(int id) =>
            SendAsync(HttpMethod.Delete, $"notificacion/{id}");

        // ─── Sugerencias ───────────────────────────────────────────────────

        public static Task<List<SugerenciaDto>> GetSugerenciasByProyectoAsync(int idProyecto) =>
            GetListAsync<SugerenciaDto>($"Sugerencia/proyecto/{idProyecto}");

        public static Task<(bool Success, string Message, SugerenciaDto? Data)> CrearSugerenciaAsync(CrearSugerenciaRequest request) =>
            SendAsync<SugerenciaDto>(HttpMethod.Post, "Sugerencia", request);

        public static Task<(bool Success, string Message, string? Url)> SubirImagenSugerenciaAsync(int idSugerencia, FileResult fileResult) =>
            UploadImageAsync($"Sugerencia/{idSugerencia}/imagen", fileResult);

        public static Task<(bool Success, string Message)> ActualizarEstadoSugerenciaAsync(int idSugerencia, string nuevoEstado) =>
            SendAsync(HttpMethod.Put, $"Sugerencia/{idSugerencia}/estado", nuevoEstado);

        public static Task<(bool Success, string Message)> EliminarSugerenciaAsync(int idSugerencia) =>
            SendAsync(HttpMethod.Delete, $"Sugerencia/{idSugerencia}");
    }
}
