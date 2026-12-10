using ArchiSpace3D.Models;

namespace ArchiSpace3D.Services
{
    public sealed class StudioActivitySnapshot
    {
        public int TotalMediciones { get; init; }
        public int TotalSugerencias { get; init; }
        public int SugerenciasPendientes { get; init; }
        public List<MedicionDto> Mediciones { get; init; } = new();
        public List<SugerenciaDto> Sugerencias { get; init; } = new();
    }

    public static class StudioDataService
    {
        public static bool IsLastLoadOffline { get; private set; }

        /// <summary>
        /// Carga proyectos en 1 sola llamada con fallback al endpoint clásico y caché local offline.
        /// </summary>
        public static async Task<(bool Success, List<ProyectoDto> Proyectos, int SugerenciasPendientes, bool UsedSummaryEndpoint)> LoadProjectsFastAsync(bool architectStyle)
        {
            var resumenes = await ApiService.GetProyectosResumenAsync();
            if (resumenes != null)
            {
                IsLastLoadOffline = false;
                var proyectos = resumenes.Select(r => r.ToProyectoDto(architectStyle)).ToList();
                int pendientes = resumenes.Sum(r => r.SugerenciasPendientes);
                await LocalCacheService.SaveProjectsAsync(UserSession.Idusuario, proyectos);
                return (true, proyectos, pendientes, true);
            }

            var (ok, lista) = architectStyle
                ? await ApiService.TryGetProyectosByArquitectoAsync(UserSession.Idusuario)
                : await ApiService.TryGetProyectosByClienteAsync(UserSession.Idusuario);

            if (ok)
            {
                IsLastLoadOffline = false;
                var ordenados = lista.OrderByDescending(p => p.Idproyecto).ToList();
                await LocalCacheService.SaveProjectsAsync(UserSession.Idusuario, ordenados);
                return (true, ordenados, 0, false);
            }

            var (hasCached, cached, _) = await LocalCacheService.LoadProjectsAsync(UserSession.Idusuario);
            if (hasCached)
            {
                IsLastLoadOffline = true;
                return (true, cached, 0, false);
            }

            IsLastLoadOffline = true;
            return (false, new List<ProyectoDto>(), 0, false);
        }

        /// <summary>
        /// Carga mediciones y sugerencias de múltiples proyectos en paralelo (máximo 4 solicitudes simultáneas)
        /// y actualiza ResumenActividad en cada ProyectoDto.
        /// </summary>
        public static async Task<StudioActivitySnapshot> EnrichProjectsActivityAsync(
            IEnumerable<ProyectoDto> proyectos,
            bool architectSummaryStyle)
        {
            var list = proyectos.ToList();
            if (list.Count == 0) return new StudioActivitySnapshot();

            using var throttle = new SemaphoreSlim(4, 4);
            var results = await Task.WhenAll(list.Select(async prj =>
            {
                await throttle.WaitAsync();
                try
                {
                    var medsTask = ApiService.GetMedicionesByProyectoAsync(prj.Idproyecto);
                    var sugsTask = ApiService.GetSugerenciasByProyectoAsync(prj.Idproyecto);
                    await Task.WhenAll(medsTask, sugsTask);

                    var meds = medsTask.Result ?? new List<MedicionDto>();
                    var sugs = sugsTask.Result ?? new List<SugerenciaDto>();
                    int pendientes = sugs.Count(EsPendiente);
                    int aprobadas = sugs.Count(EsAprobada);

                    string resumen = ConstruirResumenActividad(meds.Count, sugs.Count, pendientes, aprobadas, architectSummaryStyle);
                    MainThread.BeginInvokeOnMainThread(() => prj.ResumenActividad = resumen);

                    return (Meds: meds, Sugs: sugs, Pendientes: pendientes);
                }
                catch
                {
                    MainThread.BeginInvokeOnMainThread(() =>
                        prj.ResumenActividad = architectSummaryStyle ? "Sincronizado" : "Proyecto sincronizado");
                    return (Meds: new List<MedicionDto>(), Sugs: new List<SugerenciaDto>(), Pendientes: 0);
                }
                finally
                {
                    throttle.Release();
                }
            }));

            var allMeds = new List<MedicionDto>();
            var allSugs = new List<SugerenciaDto>();
            int totalPendientes = 0;

            foreach (var r in results)
            {
                allMeds.AddRange(r.Meds);
                allSugs.AddRange(r.Sugs);
                totalPendientes += r.Pendientes;
            }

            return new StudioActivitySnapshot
            {
                TotalMediciones = allMeds.Count,
                TotalSugerencias = allSugs.Count,
                SugerenciasPendientes = totalPendientes,
                Mediciones = allMeds,
                Sugerencias = allSugs
            };
        }

        public static async Task<(bool Success, string CodeOrError)> ActivarYCopiarSalaAsync(ProyectoDto proyecto)
        {
            var (okSala, codSala) = await ApiService.ActivarSalaAsync(proyecto.Idproyecto);
            string codigoFinal = okSala && !string.IsNullOrWhiteSpace(codSala)
                ? codSala
                : $"SALA-{Guid.NewGuid().ToString()[..6].ToUpperInvariant()}";

            if (!okSala)
            {
                var (okInv, msgInv, data) = await ApiService.CrearInvitacionAsync(proyecto.Idproyecto, codigoFinal);
                if (!okInv)
                    return (false, msgInv);
                codigoFinal = data?.Codigo ?? codigoFinal;
            }

            await Clipboard.Default.SetTextAsync(codigoFinal);
            return (true, codigoFinal);
        }

        public static async Task<(bool Success, string Message)> ActualizarPerfilActualAsync(
            string nombreRaw,
            string? apellidoRaw,
            string? telefonoRaw,
            string? direccionRaw,
            string? documentoRaw,
            string? nuevaContrasenaRaw)
        {
            string nombre = nombreRaw.Trim();
            if (string.IsNullOrWhiteSpace(nombre))
                return (false, "El nombre no puede estar vacío.");

            string? nuevaPass = string.IsNullOrWhiteSpace(nuevaContrasenaRaw)
                ? null
                : nuevaContrasenaRaw.Trim();

            if (nuevaPass != null && nuevaPass.Length < 6)
                return (false, "La nueva contraseña debe tener al menos 6 caracteres.");

            var req = new ActualizarUsuarioRequest
            {
                Idusuario = UserSession.Idusuario,
                Nombre = nombre,
                Apellido = apellidoRaw?.Trim() ?? string.Empty,
                Email = UserSession.Email ?? string.Empty,
                Contrasena = nuevaPass,
                Rol = string.IsNullOrWhiteSpace(UserSession.Rol) ? "Cliente" : UserSession.Rol,
                Telefono = string.IsNullOrWhiteSpace(telefonoRaw) ? null : telefonoRaw.Trim(),
                Direccion = string.IsNullOrWhiteSpace(direccionRaw) ? null : direccionRaw.Trim(),
                Tipodocumento = UserSession.Tipodocumento,
                Numerodocumento = string.IsNullOrWhiteSpace(documentoRaw) ? null : documentoRaw.Trim(),
                Avatarurl = UserSession.Avatarurl
            };

            var res = await ApiService.ActualizarUsuarioAsync(UserSession.Idusuario, req);
            if (!res.Success)
                return (false, res.Message);

            UserSession.Nombre = req.Nombre;
            UserSession.Apellido = req.Apellido;
            UserSession.Telefono = req.Telefono;
            UserSession.Direccion = req.Direccion;
            UserSession.Numerodocumento = req.Numerodocumento;
            await UserSession.PersistCurrentFieldsAsync();

            return (true, "Perfil actualizado");
        }

        public static async Task<(bool Success, bool Cancelled, string Message)> SubirAvatarActualAsync(
            Image profileImage,
            Label initialsLabel)
        {
            var photos = await MediaPicker.Default.PickPhotosAsync(new MediaPickerOptions
            {
                Title = "Selecciona tu foto de perfil"
            });
            var photo = photos?.FirstOrDefault();
            if (photo == null) return (false, true, string.Empty);

            byte[] previewBytes;
            using (var src = await photo.OpenReadAsync())
            using (var ms = new MemoryStream())
            {
                await src.CopyToAsync(ms);
                previewBytes = ms.ToArray();
            }

            initialsLabel.IsVisible = false;
            profileImage.IsVisible = true;
            profileImage.Source = ImageSource.FromStream(() => new MemoryStream(previewBytes));

            var (ok, msg) = await ApiService.SubirAvatarUsuarioAsync(UserSession.Idusuario, photo);
            return (ok, false, ok ? "Foto actualizada" : msg);
        }

        private static bool EsAprobada(SugerenciaDto s) =>
            string.Equals(s.Estado, "Aprobada", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(s.Estado, "Aprobado", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(s.Estado, "Implementado", StringComparison.OrdinalIgnoreCase);

        private static bool EsPendiente(SugerenciaDto s) =>
            !EsAprobada(s) &&
            !string.Equals(s.Estado, "Rechazada", StringComparison.OrdinalIgnoreCase);

        private static string ConstruirResumenActividad(
            int nMeds,
            int nSugs,
            int pendientes,
            int aprobadas,
            bool architectStyle)
        {
            if (nMeds == 0 && nSugs == 0)
                return architectStyle ? "Sin mediciones ni sugerencias" : "Sin mediciones ni sugerencias registradas";

            var partes = new List<string>();
            if (nMeds > 0) partes.Add($"{nMeds} {(nMeds == 1 ? "medición" : "mediciones")}");
            if (nSugs > 0) partes.Add($"{nSugs} {(nSugs == 1 ? "sugerencia" : "sugerencias")}");

            if (architectStyle && pendientes > 0)
                partes.Add($"{pendientes} por revisar");
            else if (!architectStyle && aprobadas > 0)
                partes.Add($"{aprobadas} {(aprobadas == 1 ? "aprobada" : "aprobadas")}");

            return string.Join(" · ", partes);
        }
    }
}
