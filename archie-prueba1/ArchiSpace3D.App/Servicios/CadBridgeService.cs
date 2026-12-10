using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using ArchiSpace3D.Models;

namespace ArchiSpace3D.Services
{
    public static class CadBridgeService
    {
        private static string? _cachedCadHtml;

        private static readonly Regex ZonePinRegex = new(
            @"^\[(?<zona>[^\]·]+?)\s*·\s*x:(?<x>-?\d+(?:[\.,]\d+)?)\s*m,\s*y:(?<y>-?\d+(?:[\.,]\d+)?)\s*m\]\s*(?<texto>.*)$",
            RegexOptions.Compiled | RegexOptions.Singleline);

        private static readonly Regex SafeFileNameRegex = new(@"[^a-zA-Z0-9_-]", RegexOptions.Compiled);

        public static async Task<HtmlWebViewSource> LoadCadEditorSourceAsync()
        {
            if (string.IsNullOrEmpty(_cachedCadHtml))
            {
                using var stream = await FileSystem.OpenAppPackageFileAsync("cad_editor.html");
                using var reader = new StreamReader(stream, Encoding.UTF8);
                _cachedCadHtml = await reader.ReadToEndAsync();
            }

            return new HtmlWebViewSource
            {
                Html = _cachedCadHtml,
#if ANDROID
                BaseUrl = "file:///android_asset/"
#elif IOS || MACCATALYST
                BaseUrl = Foundation.NSBundle.MainBundle.BundlePath + "/"
#elif WINDOWS
                BaseUrl = AppContext.BaseDirectory
#endif
            };
        }

        public static string ToUtf8Base64(string text) =>
            Convert.ToBase64String(Encoding.UTF8.GetBytes(text));

        /// <summary>
        /// Ejecuta JavaScript de forma segura usando EvaluateJavaScriptAsync (nunca loadUrl("javascript:..."))
        /// para evitar que Chromium reemplace el DOM cuando una función devuelve texto.
        /// </summary>
        public static void EvalSafe(this WebView webView, string script)
        {
            if (webView == null || string.IsNullOrWhiteSpace(script)) return;
            MainThread.BeginInvokeOnMainThread(async () =>
            {
                try
                {
                    await webView.EvaluateJavaScriptAsync($"void((function(){{ {script} }})());");
                }
                catch { }
            });
        }

        public static string UnwrapWebViewString(string raw)
        {
            string value = raw.Trim();
            if (value.StartsWith('{') || value.StartsWith('['))
            {
                try
                {
                    using var _ = JsonDocument.Parse(value);
                    return value;
                }
                catch { }
            }

            try
            {
                if (value.StartsWith('"') && value.EndsWith('"'))
                    value = JsonSerializer.Deserialize<string>(value) ?? value;
                else if (value.Contains("\\\""))
                    value = JsonSerializer.Deserialize<string>($"\"{value}\"")
                        ?? value.Replace("\\\"", "\"").Replace("\\\\", "\\");
            }
            catch
            {
                value = value.Trim('"').Replace("\\\"", "\"").Replace("\\\\", "\\");
            }

            return value;
        }

        public static string ExtractZonePinsBase64(IEnumerable<SugerenciaDto> sugerencias, out int pinCount)
        {
            var pins = new List<object>();

            foreach (var s in sugerencias)
            {
                var match = ZonePinRegex.Match((s.Descripcion ?? string.Empty).Trim());
                if (!match.Success) continue;

                string xs = match.Groups["x"].Value.Replace(',', '.');
                string ys = match.Groups["y"].Value.Replace(',', '.');
                if (double.TryParse(xs, NumberStyles.Any, CultureInfo.InvariantCulture, out double px) &&
                    double.TryParse(ys, NumberStyles.Any, CultureInfo.InvariantCulture, out double py))
                {
                    pins.Add(new
                    {
                        id = s.Idsugerencia,
                        zona = match.Groups["zona"].Value.Trim(),
                        texto = match.Groups["texto"].Value.Trim(),
                        estado = s.Estado ?? "Pendiente",
                        imagenUrl = s.Imagenurl ?? string.Empty,
                        x = px,
                        y = py
                    });
                }
            }

            pinCount = pins.Count;
            return ToUtf8Base64(JsonSerializer.Serialize(pins));
        }

        public static async Task<string?> PickDxfAsBase64Async()
        {
            var customFileType = new FilePickerFileType(new Dictionary<DevicePlatform, IEnumerable<string>>
            {
                { DevicePlatform.iOS, new[] { "public.data", "public.content" } },
                { DevicePlatform.Android, new[] { "*/*" } },
                { DevicePlatform.WinUI, new[] { ".dxf" } },
                { DevicePlatform.MacCatalyst, new[] { "public.data" } }
            });

            var result = await FilePicker.Default.PickAsync(new PickOptions
            {
                PickerTitle = "Selecciona un plano CAD (.dxf)",
                FileTypes = customFileType
            });

            if (result == null) return null;

            if (!result.FileName.EndsWith(".dxf", StringComparison.OrdinalIgnoreCase))
            {
                await AlertService.ShowAlertAsync("Formato Inválido", "Selecciona un archivo con extensión .dxf");
                return null;
            }

            using var stream = await result.OpenReadAsync();
            using var ms = new MemoryStream();
            await stream.CopyToAsync(ms);
            return Convert.ToBase64String(ms.ToArray());
        }

        public static async Task<(bool Loaded, int VersionNumber, string? PlanBase64)> SelectAndLoadVersionAsync(
            int idProyecto,
            bool markSelectedAsActive)
        {
            var versiones = await ApiService.GetVersionesByProyectoAsync(idProyecto);
            if (versiones.Count == 0)
            {
                await AlertService.ShowAlertAsync("Historial", "Aún no hay versiones guardadas para este proyecto.");
                return (false, 0, null);
            }

            var ordenadas = versiones.OrderByDescending(v => v.Numeroversion).ToList();
            var opciones = ordenadas
                .Select(v => $"Versión {v.Numeroversion}" + (v.Esactual == true ? " (Activa)" : $" - {v.FechaFormateada}"))
                .ToArray();

            var page = Application.Current?.Windows.FirstOrDefault()?.Page;
            if (page == null) return (false, 0, null);

            string? seleccion = await page.DisplayActionSheetAsync("Historial de Versiones", "Cancelar", null, opciones);
            if (string.IsNullOrEmpty(seleccion) || seleccion == "Cancelar")
                return (false, 0, null);

            int idx = Array.IndexOf(opciones, seleccion);
            if (idx < 0 || idx >= ordenadas.Count)
                return (false, 0, null);

            var elegida = ordenadas[idx];
            string? jsonPlano = elegida.Puntosreferencia;

            if (!ApiService.EsJsonPlanoValido(jsonPlano))
            {
                var espacio = await ApiService.GetEspacioFisicoByProyectoAsync(idProyecto);
                jsonPlano = espacio?.Puntosreferencia;
            }

            if (!ApiService.EsJsonPlanoValido(jsonPlano))
            {
                await AlertService.ShowAlertAsync("Aviso", $"La Versión {elegida.Numeroversion} no contiene trazos guardados.");
                return (false, 0, null);
            }

            if (markSelectedAsActive && elegida.Esactual != true)
                await ApiService.MarcarVersionComoActualAsync(elegida.Idversiondiseno, idProyecto);

            return (true, elegida.Numeroversion, ToUtf8Base64(jsonPlano!));
        }

        public static async Task<bool> SharePngSnapshotAsync(WebView webView, string? projectName, bool is3DMode)
        {
            string? raw = await webView.EvaluateJavaScriptAsync("window.exportSnapshotBase64()");
            if (string.IsNullOrWhiteSpace(raw) || raw == "null")
            {
                await AlertService.ShowAlertAsync("Aviso", "No se pudo capturar la imagen del lienzo.");
                return false;
            }

            string dataUrl = UnwrapWebViewString(raw);
            int commaIdx = dataUrl.IndexOf(',');
            if (commaIdx < 0) return false;

            byte[] pngBytes = Convert.FromBase64String(dataUrl[(commaIdx + 1)..]);
            string safeName = SafeFileNameRegex.Replace(projectName ?? "ArchiSpace_Plano", "_");
            string filePath = Path.Combine(FileSystem.CacheDirectory, $"{safeName}_{(is3DMode ? "3D" : "2D")}.png");
            await File.WriteAllBytesAsync(filePath, pngBytes);

            await Share.Default.RequestAsync(new ShareFileRequest
            {
                Title = $"Compartir {(is3DMode ? "Render 3D" : "Plano 2D")}",
                File = new ShareFile(filePath, "image/png")
            });

            return true;
        }

        private static readonly HttpClient _glbHttp = new() { Timeout = TimeSpan.FromSeconds(15) };

        public static async Task<(string? FileName, string? Format, byte[]? Bytes, string? StorageRoute)> PickGlbFileAsync()
        {
            var customType = new FilePickerFileType(new Dictionary<DevicePlatform, IEnumerable<string>>
            {
                { DevicePlatform.iOS, new[] { "public.data", "model/gltf-binary", "model/gltf+json" } },
                { DevicePlatform.Android, new[] { "*/*" } },
                { DevicePlatform.WinUI, new[] { ".glb", ".gltf" } },
                { DevicePlatform.MacCatalyst, new[] { "public.data" } }
            });

            var result = await FilePicker.Default.PickAsync(new PickOptions
            {
                PickerTitle = "Selecciona un modelo 3D (.glb o .gltf)",
                FileTypes = customType
            });
            if (result == null) return (null, null, null, null);

            string ext = Path.GetExtension(result.FileName).ToLowerInvariant();
            if (ext != ".glb" && ext != ".gltf")
            {
                await AlertService.ShowAlertAsync("Formato inválido", "Selecciona un archivo 3D con extensión .glb o .gltf");
                return (null, null, null, null);
            }

            await using var stream = await result.OpenReadAsync();
            using var ms = new MemoryStream();
            await stream.CopyToAsync(ms);
            byte[] data = ms.ToArray();
            if (data.Length == 0 || data.Length > 8 * 1024 * 1024)
            {
                await AlertService.ShowAlertAsync("Tamaño excedido", "El modelo 3D debe pesar menos de 8 MB.");
                return (null, null, null, null);
            }

            string cleanName = SafeFileNameRegex.Replace(Path.GetFileNameWithoutExtension(result.FileName), "_");
            if (string.IsNullOrWhiteSpace(cleanName)) cleanName = "modelo";
            string storageName = $"modelo_{cleanName}_{DateTime.UtcNow.Ticks}{ext}";

            string cacheDir = Path.Combine(FileSystem.AppDataDirectory, "glb_cache");
            Directory.CreateDirectory(cacheDir);
            string localPath = Path.Combine(cacheDir, storageName);
            await File.WriteAllBytesAsync(localPath, data);

            string route = $"localglb://{storageName}";
            try
            {
                await SupabaseService.InitializeAsync();
                await SupabaseService.Client.Storage.From("proyectos").Upload(data, storageName);
                route = $"https://ejxfilcbchzhmbblrvve.supabase.co/storage/v1/object/public/proyectos/{storageName}";
            }
            catch { }

            return (result.FileName, ext.TrimStart('.').ToLowerInvariant(), data, route);
        }

        public static async Task<string?> ResolveGlbBase64Async(string? storageRoute)
        {
            if (string.IsNullOrWhiteSpace(storageRoute)) return null;
            string route = storageRoute.Trim();

            try
            {
                string fileName = Path.GetFileName(route.Split('?')[0]);
                if (route.StartsWith("models/", StringComparison.OrdinalIgnoreCase) ||
                    fileName is "mesa_nordica.glb" or "luminaria_aro.glb" or "sillon_lounge.glb")
                {
                    await using var s = await FileSystem.OpenAppPackageFileAsync($"models/{fileName}");
                    using var ms = new MemoryStream();
                    await s.CopyToAsync(ms);
                    return Convert.ToBase64String(ms.ToArray());
                }

                if (route.StartsWith("localglb://", StringComparison.OrdinalIgnoreCase))
                {
                    string localFile = Path.Combine(FileSystem.AppDataDirectory, "glb_cache", fileName);
                    if (File.Exists(localFile))
                        return Convert.ToBase64String(await File.ReadAllBytesAsync(localFile));
                }

                string localMirror = Path.Combine(FileSystem.AppDataDirectory, "glb_cache", fileName);
                if (!string.IsNullOrEmpty(fileName) && File.Exists(localMirror))
                    return Convert.ToBase64String(await File.ReadAllBytesAsync(localMirror));

                if (Uri.TryCreate(route, UriKind.Absolute, out var uri) &&
                    (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps))
                {
                    byte[] bytes = await _glbHttp.GetByteArrayAsync(uri);
                    if (bytes.Length > 0)
                    {
                        string cacheDir = Path.Combine(FileSystem.AppDataDirectory, "glb_cache");
                        Directory.CreateDirectory(cacheDir);
                        await File.WriteAllBytesAsync(localMirror, bytes);
                        return Convert.ToBase64String(bytes);
                    }
                }
            }
            catch { }

            return null;
        }

        public static async Task<string> BuildGlbPayloadBase64Async(IEnumerable<ModeloImportadoDto> models)
        {
            var payload = new List<object>();
            foreach (var m in models)
            {
                string? b64 = await ResolveGlbBase64Async(m.Rutastorage);
                if (string.IsNullOrEmpty(b64)) continue;
                payload.Add(new
                {
                    id = m.Idmodeloimportado,
                    name = m.Nombrearchivo,
                    format = m.Formato,
                    b64,
                    px = (double)(m.Posicionx ?? 0m),
                    py = (double)(m.Posiciony ?? 0m),
                    pz = (double)(m.Posicionz ?? 0m),
                    ry = (double)(m.Rotaciony ?? 0m),
                    scale = (double)(m.Escalax ?? 1m)
                });
            }
            return ToUtf8Base64(JsonSerializer.Serialize(payload));
        }
    }
}
