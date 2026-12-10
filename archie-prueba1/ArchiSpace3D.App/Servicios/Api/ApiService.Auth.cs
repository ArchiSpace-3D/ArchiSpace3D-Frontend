using ArchiSpace3D.Models;

namespace ArchiSpace3D.Services
{
    public static partial class ApiService
    {
        public static async Task<(bool Success, string Message, LoginResponse? Data)> LoginAsync(string email, string contrasena)
        {
            var result = await SendAsync<LoginResponse>(
                HttpMethod.Post,
                "usuario/login",
                new LoginRequest { Email = email, Contrasena = contrasena },
                requiresAuth: false);

            if (result.Success && result.Data != null)
            {
                await UserSession.SetSessionAsync(result.Data, UserSession.BaseUrl);
                ResetSessionExpiryGuard();
            }

            return result;
        }

        public static async Task<(bool Success, string Message, LoginResponse? Data)> GoogleLoginAsync(string accessToken)
        {
            var result = await SendAsync<LoginResponse>(
                HttpMethod.Post,
                "usuario/google-login",
                new { accessToken },
                requiresAuth: false);

            if (result.Success && result.Data != null)
            {
                await UserSession.SetSessionAsync(result.Data, UserSession.BaseUrl);
                ResetSessionExpiryGuard();
            }

            return result;
        }

        public static Task<(bool Success, string Message)> RegistrarUsuarioAsync(UsuarioRegistroRequest request) =>
            SendAsync(HttpMethod.Post, "usuario", request, requiresAuth: false);

        public static Task<UsuarioDto?> GetUsuarioByIdAsync(int idUsuario) =>
            GetAsync<UsuarioDto>($"usuario/{idUsuario}");

        public static Task<(bool Reachable, bool Unauthorized, UsuarioDto? User)> GetUsuarioWithStatusAsync(int idUsuario) =>
            GetWithStatusAsync<UsuarioDto>($"usuario/{idUsuario}");

        public static async Task<(bool Success, bool EmailSent, string Message)> SolicitarRecuperacionAsync(string email)
        {
            var (ok, msg, doc) = await SendAsync<System.Text.Json.JsonElement>(
                HttpMethod.Post,
                "usuario/forgot-password",
                new { email },
                requiresAuth: false);

            if (ok)
            {
                bool sent = doc.ValueKind == System.Text.Json.JsonValueKind.Object &&
                            doc.TryGetProperty("emailSent", out var es) && es.GetBoolean();
                string m = doc.ValueKind == System.Text.Json.JsonValueKind.Object &&
                           doc.TryGetProperty("message", out var mp) && mp.ValueKind == System.Text.Json.JsonValueKind.String
                    ? (mp.GetString() ?? "Instrucciones enviadas.")
                    : "Instrucciones de recuperación enviadas.";
                return (true, sent, m);
            }

            try
            {
                await SupabaseService.Client.Auth.ResetPasswordForEmail(email);
                return (true, true, "Enviamos un enlace de recuperación a tu correo.");
            }
            catch
            {
                return (false, false, msg);
            }
        }

        public static Task<(bool Success, string Message)> RestablecerContrasenaAsync(
            string email,
            string codigo,
            string nuevaContrasena) =>
            SendAsync(
                HttpMethod.Post,
                "usuario/reset-password",
                new { email, codigo, nuevaContrasena },
                requiresAuth: false);

        public static Task<List<UsuarioDto>> GetUsuariosAsync() =>
            GetListAsync<UsuarioDto>("usuario");

        public static Task<(bool Success, string Message)> ActualizarUsuarioAsync(int idUsuario, ActualizarUsuarioRequest request) =>
            SendAsync(HttpMethod.Put, $"usuario/{idUsuario}", request);

        public static Task<(bool Success, string Message)> EliminarUsuarioAsync(int idUsuario) =>
            SendAsync(HttpMethod.Delete, $"usuario/{idUsuario}");

        public static async Task<(bool Success, string Message)> SubirAvatarUsuarioAsync(int idUsuario, FileResult fileResult)
        {
            var (ok, msg, url) = await UploadImageAsync($"usuario/{idUsuario}/avatar", fileResult);
            if (ok && !string.IsNullOrEmpty(url) && idUsuario == UserSession.Idusuario)
            {
                UserSession.Avatarurl = url;
                await UserSession.PersistCurrentFieldsAsync();
            }
            return (ok, msg);
        }

        public static async Task<bool> RegistrarFcmTokenAsync(int idUsuario, string fcmToken)
        {
            var (ok, _) = await SendAsync(
                HttpMethod.Post,
                $"usuario/{idUsuario}/fcm-token",
                new { idusuario = idUsuario, token = fcmToken });
            return ok;
        }
    }
}
