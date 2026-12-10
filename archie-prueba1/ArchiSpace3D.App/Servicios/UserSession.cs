using ArchiSpace3D.Models;

namespace ArchiSpace3D.Services
{
    public static class UserSession
    {
        public static string? Token { get; set; }
        public static string? RefreshToken { get; set; }
        public static int Idusuario { get; set; }
        public static string Nombre { get; set; } = "Invitado";
        public static string Apellido { get; set; } = string.Empty;
        public static string Email { get; set; } = string.Empty;
        public static string Rol { get; set; } = "Arquitecto";
        public static string BaseUrl { get; set; } = "https://archispace3d-backend-production.up.railway.app";
        public static string? Telefono { get; set; }
        public static string? Direccion { get; set; }
        public static string? Tipodocumento { get; set; }
        public static string? Numerodocumento { get; set; }
        public static string? Avatarurl { get; set; }

        public static ProyectoDto? ActiveProject { get; set; }

        public static bool IsAuthenticated => !string.IsNullOrEmpty(Token);

        public static bool EsArquitecto =>
            string.Equals(Rol?.Trim(), "Arquitecto", StringComparison.OrdinalIgnoreCase);

        public static bool EsCliente => !EsArquitecto;

        public static string NombreCompleto => string.IsNullOrWhiteSpace(Apellido)
            ? Nombre
            : $"{Nombre} {Apellido}";

        public static async Task SetSessionAsync(LoginResponse loginResponse, string baseUrl)
        {
            Token = loginResponse.Token;
            if (!string.IsNullOrWhiteSpace(loginResponse.RefreshToken))
                RefreshToken = loginResponse.RefreshToken;
            Idusuario = loginResponse.Idusuario;
            Nombre = loginResponse.Nombre;
            Apellido = loginResponse.Apellido;
            Email = loginResponse.Email;
            Rol = string.IsNullOrWhiteSpace(loginResponse.Rol) ? "Cliente" : loginResponse.Rol.Trim();
            BaseUrl = baseUrl;
            Telefono = loginResponse.Telefono;
            Direccion = loginResponse.Direccion;
            Tipodocumento = loginResponse.Tipodocumento;
            Numerodocumento = loginResponse.Numerodocumento;
            Avatarurl = loginResponse.Avatarurl;

            await PersistCurrentFieldsAsync();
        }

        public static async Task UpdateProfileFieldsAsync(UsuarioDto usuario)
        {
            Nombre = usuario.Nombre;
            Apellido = usuario.Apellido;
            if (!string.IsNullOrWhiteSpace(usuario.Email)) Email = usuario.Email;
            if (!string.IsNullOrWhiteSpace(usuario.Rol)) Rol = usuario.Rol.Trim();
            Telefono = usuario.Telefono;
            Direccion = usuario.Direccion;
            Tipodocumento = usuario.Tipodocumento;
            Numerodocumento = usuario.Numerodocumento;
            if (!string.IsNullOrWhiteSpace(usuario.Avatarurl)) Avatarurl = usuario.Avatarurl;

            await PersistCurrentFieldsAsync();
        }

        public static async Task PersistCurrentFieldsAsync()
        {
            await SetOrRemoveSecureAsync("auth_token", Token);
            await SetOrRemoveSecureAsync("refresh_token", RefreshToken);
            await SecureStorage.SetAsync("user_id", Idusuario.ToString());
            await SecureStorage.SetAsync("user_nombre", Nombre ?? "");
            await SecureStorage.SetAsync("user_apellido", Apellido ?? "");
            await SecureStorage.SetAsync("user_email", Email ?? "");
            await SecureStorage.SetAsync("user_rol", Rol ?? "");
            await SetOrRemoveSecureAsync("user_telefono", Telefono);
            await SetOrRemoveSecureAsync("user_direccion", Direccion);
            await SetOrRemoveSecureAsync("user_tipodocumento", Tipodocumento);
            await SetOrRemoveSecureAsync("user_numerodocumento", Numerodocumento);
            await SetOrRemoveSecureAsync("user_avatarurl", Avatarurl);
        }

        private static async Task SetOrRemoveSecureAsync(string key, string? value)
        {
            if (string.IsNullOrEmpty(value))
                SecureStorage.Remove(key);
            else
                await SecureStorage.SetAsync(key, value);
        }

        public static async Task<bool> LoadSessionAsync()
        {
            var token = await SecureStorage.GetAsync("auth_token");
            if (string.IsNullOrEmpty(token))
                return false;

            Token = token;
            RefreshToken = await SecureStorage.GetAsync("refresh_token");

            var idStr = await SecureStorage.GetAsync("user_id");
            if (int.TryParse(idStr, out int id))
                Idusuario = id;

            Nombre = await SecureStorage.GetAsync("user_nombre") ?? "Invitado";
            Apellido = await SecureStorage.GetAsync("user_apellido") ?? "";
            Email = await SecureStorage.GetAsync("user_email") ?? "";
            Rol = await SecureStorage.GetAsync("user_rol") ?? "Cliente";
            Telefono = await SecureStorage.GetAsync("user_telefono");
            Direccion = await SecureStorage.GetAsync("user_direccion");
            Tipodocumento = await SecureStorage.GetAsync("user_tipodocumento");
            Numerodocumento = await SecureStorage.GetAsync("user_numerodocumento");
            Avatarurl = await SecureStorage.GetAsync("user_avatarurl");

            return true;
        }

        public static async Task ClearSession()
        {
            int oldUserId = Idusuario;
            NotificationSyncService.ResetSessionState();
            Helpers.UiListHelper.InvalidateDataCache();
            LocalCacheService.InvalidateUserCache(oldUserId);
            try { await SignalRService.DisconnectAsync(); } catch { }
            ApiService.ClearAuthHeader();

            Token = null;
            RefreshToken = null;
            Idusuario = 0;
            Nombre = "Invitado";
            Apellido = string.Empty;
            Email = string.Empty;
            Rol = "Cliente";
            Telefono = null;
            Direccion = null;
            Tipodocumento = null;
            Numerodocumento = null;
            Avatarurl = null;
            ActiveProject = null;

            SecureStorage.RemoveAll();
        }
    }
}
