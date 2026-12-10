using System.Text.Json;
using ArchiSpace3D.Helpers;
using ArchiSpace3D.Models;

namespace ArchiSpace3D.Services
{
    public static partial class ApiService
    {
        // ─── Proyectos ─────────────────────────────────────────────────────

        public static Task<List<ProyectoDto>> GetProyectosAsync() =>
            GetListAsync<ProyectoDto>("proyecto");

        public static Task<List<ProyectoResumenDto>?> GetProyectosResumenAsync() =>
            GetAsync<List<ProyectoResumenDto>>("proyecto/resumen");

        public static async Task<(bool Success, List<ProyectoDto> Data)> TryGetProyectosByArquitectoAsync(int idArquitecto)
        {
            var data = await GetAsync<List<ProyectoDto>>($"proyecto/arquitecto/{idArquitecto}");
            return data != null ? (true, data) : (false, new List<ProyectoDto>());
        }

        public static async Task<(bool Success, List<ProyectoDto> Data)> TryGetProyectosByClienteAsync(int idCliente)
        {
            var data = await GetAsync<List<ProyectoDto>>($"proyecto/cliente/{idCliente}");
            return data != null ? (true, data) : (false, new List<ProyectoDto>());
        }

        public static Task<ProyectoDto?> GetProyectoByIdAsync(int idProyecto) =>
            GetAsync<ProyectoDto>($"proyecto/{idProyecto}");

        public static Task<List<ProyectoDto>> GetProyectosByArquitectoAsync(int idArquitecto) =>
            GetListAsync<ProyectoDto>($"proyecto/arquitecto/{idArquitecto}");

        public static Task<List<ProyectoDto>> GetProyectosByClienteAsync(int idCliente) =>
            GetListAsync<ProyectoDto>($"proyecto/cliente/{idCliente}");

        public static Task<(bool Success, string Message, ProyectoDto? Data)> CrearProyectoAsync(CrearProyectoRequest request) =>
            SendAsync<ProyectoDto>(HttpMethod.Post, "proyecto", request);

        public static Task<(bool Success, string Message)> ActualizarProyectoAsync(int id, ActualizarProyectoRequest request) =>
            SendAsync(HttpMethod.Put, $"proyecto/{id}", request);

        public static Task<(bool Success, string Message)> EliminarProyectoAsync(int idProyecto) =>
            SendAsync(HttpMethod.Delete, $"proyecto/{idProyecto}");

        public static async Task<(bool Success, string? Codigo)> ActivarSalaAsync(int idProyecto)
        {
            var (ok, _, doc) = await SendAsync<JsonElement>(HttpMethod.Post, $"proyecto/{idProyecto}/activar-sala");
            if (!ok || doc.ValueKind != JsonValueKind.Object) return (false, null);
            var codigo = doc.TryGetProperty("codigo", out var prop) ? prop.GetString() : null;
            return (!string.IsNullOrWhiteSpace(codigo), codigo);
        }

        public static Task<(bool Success, string Message, string? Url)> SubirImagenProyectoAsync(int idProyecto, FileResult fileResult) =>
            UploadImageAsync($"proyecto/{idProyecto}/imagen", fileResult);

        // ─── Espacios Físicos ──────────────────────────────────────────────

        public static Task<EspacioFisicoDto?> GetEspacioFisicoByProyectoAsync(int idProyecto) =>
            GetAsync<EspacioFisicoDto>($"espacioFisico/proyecto/{idProyecto}");

        public static async Task<List<EspacioFisicoDto>> GetEspaciosPorProyectoListaAsync(int idProyecto)
        {
            var lista = await GetAsync<List<EspacioFisicoDto>>($"espacioFisico/proyecto/{idProyecto}/lista");
            if (lista != null) return lista;

            var unico = await GetEspacioFisicoByProyectoAsync(idProyecto);
            return unico != null ? new List<EspacioFisicoDto> { unico } : new List<EspacioFisicoDto>();
        }

        public static Task<(bool Success, string Message, EspacioFisicoDto? Data)> GuardarEspacioFisicoAsync(CrearEspacioFisicoRequest request) =>
            SendAsync<EspacioFisicoDto>(HttpMethod.Post, "espacioFisico", request);

        public static Task<(bool Success, string Message)> ActualizarEspacioFisicoAsync(int id, EspacioFisicoDto espacio) =>
            SendAsync(HttpMethod.Put, $"espacioFisico/{id}", espacio);

        public static Task<(bool Success, string Message)> EliminarEspacioFisicoAsync(int id) =>
            SendAsync(HttpMethod.Delete, $"espacioFisico/{id}");

        // ─── Versiones de Diseño y Plano CAD ───────────────────────────────

        public static Task<List<VersionDisenoDto>> GetVersionesByProyectoAsync(int idProyecto) =>
            GetListAsync<VersionDisenoDto>($"versionDiseno/proyecto/{idProyecto}");

        public static Task<VersionDisenoDto?> GetVersionActualAsync(int idProyecto) =>
            GetAsync<VersionDisenoDto>($"versionDiseno/proyecto/{idProyecto}/actual");

        public static Task<(bool Success, string Message, VersionDisenoDto? Data)> GuardarVersionAsync(CrearVersionDisenoRequest request) =>
            SendAsync<VersionDisenoDto>(HttpMethod.Post, "versionDiseno", request);

        public static Task<(bool Success, string Message)> MarcarVersionComoActualAsync(int idVersion, int idProyecto) =>
            SendAsync(HttpMethod.Put, $"versionDiseno/{idVersion}/actual", new MarcarActualRequest { IdProyecto = idProyecto });

        public static Task<(bool Success, string Message)> EliminarVersionAsync(int id) =>
            SendAsync(HttpMethod.Delete, $"versionDiseno/{id}");

        public static bool EsJsonPlanoValido(string? raw) =>
            ValidacionArchie.EsJsonPlanoValido(raw);

        public static async Task<string?> ObtenerPlanoProyectoAsync(int idProyecto)
        {
            var versiones = await GetVersionesByProyectoAsync(idProyecto);
            if (versiones.Count > 0)
            {
                var candidata = versiones
                    .OrderByDescending(v => v.Esactual == true)
                    .ThenByDescending(v => v.Numeroversion)
                    .FirstOrDefault(v => EsJsonPlanoValido(v.Puntosreferencia));

                if (candidata != null)
                {
                    await LocalCacheService.SavePlanJsonAsync(UserSession.Idusuario, idProyecto, candidata.Puntosreferencia!);
                    return candidata.Puntosreferencia;
                }
            }

            var espacio = await GetEspacioFisicoByProyectoAsync(idProyecto);
            if (EsJsonPlanoValido(espacio?.Puntosreferencia))
            {
                await LocalCacheService.SavePlanJsonAsync(UserSession.Idusuario, idProyecto, espacio!.Puntosreferencia!);
                return espacio.Puntosreferencia;
            }

            var cachedPlan = await LocalCacheService.LoadPlanJsonAsync(UserSession.Idusuario, idProyecto);
            return EsJsonPlanoValido(cachedPlan) ? cachedPlan : null;
        }

        public static async Task<(bool Success, string Message, int NumeroVersion)> GuardarPlanoProyectoAsync(
            int idProyecto,
            string planJson)
        {
            await LocalCacheService.SavePlanJsonAsync(UserSession.Idusuario, idProyecto, planJson);

            var (okAtomico, _, dataAtomico) = await SendAsync<GuardarPlanoResponseDto>(
                HttpMethod.Post,
                $"proyecto/{idProyecto}/plano",
                new { puntosreferencia = planJson });

            if (okAtomico && dataAtomico != null)
                return (true, "OK", dataAtomico.Numeroversion);

            var versiones = await GetVersionesByProyectoAsync(idProyecto);
            int nextVersion = versiones.Count > 0 ? versiones.Max(v => v.Numeroversion) + 1 : 1;

            var nuevaVersion = new CrearVersionDisenoRequest
            {
                Idproyecto = idProyecto,
                Numeroversion = nextVersion,
                Esactual = true,
                Fechacreacion = DateTime.UtcNow,
                Puntosreferencia = planJson
            };
            var (verOk, verMsg, nuevaVer) = await GuardarVersionAsync(nuevaVersion);

            if (verOk && nuevaVer != null && nuevaVer.Idversiondiseno > 0)
                await MarcarVersionComoActualAsync(nuevaVer.Idversiondiseno, idProyecto);

            var existente = await GetEspacioFisicoByProyectoAsync(idProyecto);
            bool espOk;
            string espMsg;

            if (existente != null && (existente.Descripcion == "__PLANO_CAD__" || string.IsNullOrWhiteSpace(existente.Descripcion)))
            {
                existente.Descripcion = "__PLANO_CAD__";
                existente.Puntosreferencia = planJson;
                (espOk, espMsg) = await ActualizarEspacioFisicoAsync(existente.Idespaciofisico, existente);
            }
            else
            {
                var req = new CrearEspacioFisicoRequest
                {
                    Idproyecto = idProyecto,
                    Descripcion = "__PLANO_CAD__",
                    Puntosreferencia = planJson
                };
                var (okCrear, msgCrear, _) = await GuardarEspacioFisicoAsync(req);
                if (!okCrear && existente != null)
                {
                    existente.Puntosreferencia = planJson;
                    (espOk, espMsg) = await ActualizarEspacioFisicoAsync(existente.Idespaciofisico, existente);
                }
                else
                {
                    espOk = okCrear;
                    espMsg = msgCrear;
                }
            }

            bool ok = verOk || espOk;
            return (ok, ok ? "OK" : $"{verMsg} / {espMsg}", nextVersion);
        }

        // ─── Modelos 3D Importados (.glb / .gltf) ──────────────────────────

        public static Task<List<ModeloImportadoDto>> GetModelosImportadosByVersionAsync(int idVersionDiseno) =>
            GetListAsync<ModeloImportadoDto>($"modeloImportado/version/{idVersionDiseno}");

        public static Task<(bool Success, string Message, ModeloImportadoDto? Data)> CrearModeloImportadoAsync(CrearModeloImportadoRequest request) =>
            SendAsync<ModeloImportadoDto>(HttpMethod.Post, "modeloImportado", request);

        public static Task<(bool Success, string Message)> ActualizarTransformModeloAsync(int id, ActualizarTransformModeloRequest request) =>
            SendAsync(HttpMethod.Put, $"modeloImportado/{id}/transform", request);

        public static Task<(bool Success, string Message)> EliminarModeloImportadoAsync(int id) =>
            SendAsync(HttpMethod.Delete, $"modeloImportado/{id}");
    }
}
