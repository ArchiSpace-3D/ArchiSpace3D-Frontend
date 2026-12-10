using System.Text.Json.Serialization;

namespace ArchiSpace3D.Models
{
    public class LoginRequest
    {
        [JsonPropertyName("email")]
        public string Email { get; set; } = string.Empty;

        [JsonPropertyName("contrasena")]
        public string Contrasena { get; set; } = string.Empty;
    }

    public class LoginResponse
    {
        [JsonPropertyName("token")]
        public string Token { get; set; } = string.Empty;

        [JsonPropertyName("refreshToken")]
        public string? RefreshToken { get; set; }

        [JsonPropertyName("idusuario")]
        public int Idusuario { get; set; }

        [JsonPropertyName("nombre")]
        public string Nombre { get; set; } = string.Empty;

        [JsonPropertyName("apellido")]
        public string Apellido { get; set; } = string.Empty;

        [JsonPropertyName("email")]
        public string Email { get; set; } = string.Empty;

        [JsonPropertyName("rol")]
        public string Rol { get; set; } = string.Empty;

        [JsonPropertyName("telefono")]
        public string? Telefono { get; set; }

        [JsonPropertyName("direccion")]
        public string? Direccion { get; set; }

        [JsonPropertyName("tipodocumento")]
        public string? Tipodocumento { get; set; }

        [JsonPropertyName("numerodocumento")]
        public string? Numerodocumento { get; set; }

        [JsonPropertyName("avatarurl")]
        public string? Avatarurl { get; set; }
    }

    public class UsuarioRegistroRequest
    {
        [JsonPropertyName("nombre")]
        public string Nombre { get; set; } = string.Empty;

        [JsonPropertyName("apellido")]
        public string Apellido { get; set; } = string.Empty;

        [JsonPropertyName("email")]
        public string Email { get; set; } = string.Empty;

        [JsonPropertyName("contrasena")]
        public string Contrasena { get; set; } = string.Empty;

        [JsonPropertyName("rol")]
        public string Rol { get; set; } = "Arquitecto";

        [JsonPropertyName("telefono")]
        public string? Telefono { get; set; }

        [JsonPropertyName("direccion")]
        public string? Direccion { get; set; }

        [JsonPropertyName("tipodocumento")]
        public string? Tipodocumento { get; set; }

        [JsonPropertyName("numerodocumento")]
        public string? Numerodocumento { get; set; }

        [JsonPropertyName("avatarurl")]
        public string? Avatarurl { get; set; }
    }

    public class UsuarioDto
    {
        [JsonPropertyName("idusuario")]
        public int Idusuario { get; set; }

        [JsonPropertyName("nombre")]
        public string Nombre { get; set; } = string.Empty;

        [JsonPropertyName("apellido")]
        public string Apellido { get; set; } = string.Empty;

        [JsonPropertyName("email")]
        public string Email { get; set; } = string.Empty;

        [JsonPropertyName("rol")]
        public string Rol { get; set; } = string.Empty;

        [JsonPropertyName("telefono")]
        public string? Telefono { get; set; }

        [JsonPropertyName("direccion")]
        public string? Direccion { get; set; }

        [JsonPropertyName("tipodocumento")]
        public string? Tipodocumento { get; set; }

        [JsonPropertyName("numerodocumento")]
        public string? Numerodocumento { get; set; }

        [JsonPropertyName("avatarurl")]
        public string? Avatarurl { get; set; }

        [JsonPropertyName("activo")]
        [JsonConverter(typeof(NullableBoolAsTrueConverter))]
        public bool Activo { get; set; } = true;

        public string NombreCompleto => $"{Nombre} {Apellido}".Trim();

        public string PrimeraLetra => string.IsNullOrWhiteSpace(Nombre)
            ? "?"
            : Nombre[..1].ToUpperInvariant();

        public string EstadoTexto => Activo ? "Activo" : "Inactivo";

        [JsonIgnore]
        public string ContactoResumen => !string.IsNullOrWhiteSpace(Email)
            ? Email
            : (string.IsNullOrWhiteSpace(Telefono) ? "Sin contacto" : Telefono);

        [JsonIgnore]
        public int ProyectosCount { get; set; }

        [JsonIgnore]
        public string ProyectosTexto => ProyectosCount switch
        {
            <= 0 => "Sin proyectos",
            1 => "1 proyecto",
            _ => $"{ProyectosCount} proyectos"
        };
    }

    public class ActualizarUsuarioRequest
    {
        [JsonPropertyName("idusuario")]
        public int Idusuario { get; set; }

        [JsonPropertyName("nombre")]
        public string Nombre { get; set; } = string.Empty;

        [JsonPropertyName("apellido")]
        public string Apellido { get; set; } = string.Empty;

        [JsonPropertyName("email")]
        public string Email { get; set; } = string.Empty;

        [JsonPropertyName("contrasena")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? Contrasena { get; set; }

        [JsonPropertyName("rol")]
        public string Rol { get; set; } = string.Empty;

        [JsonPropertyName("telefono")]
        public string? Telefono { get; set; }

        [JsonPropertyName("direccion")]
        public string? Direccion { get; set; }

        [JsonPropertyName("tipodocumento")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? Tipodocumento { get; set; }

        [JsonPropertyName("numerodocumento")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? Numerodocumento { get; set; }

        [JsonPropertyName("avatarurl")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? Avatarurl { get; set; }

        [JsonPropertyName("activo")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public bool? Activo { get; set; }
    }
}
