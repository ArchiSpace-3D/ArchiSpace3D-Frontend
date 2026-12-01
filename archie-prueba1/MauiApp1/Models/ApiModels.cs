using System.ComponentModel;
using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace MauiApp1.Models
{
    public sealed class NullableDecimalAsZeroConverter : JsonConverter<decimal>
    {
        public override decimal Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            if (reader.TokenType == JsonTokenType.Null) return 0m;
            if (reader.TokenType == JsonTokenType.Number && reader.TryGetDecimal(out var d)) return d;
            if (reader.TokenType == JsonTokenType.String &&
                decimal.TryParse(reader.GetString(), NumberStyles.Any, CultureInfo.InvariantCulture, out var parsed))
                return parsed;
            return 0m;
        }

        public override void Write(Utf8JsonWriter writer, decimal value, JsonSerializerOptions options) =>
            writer.WriteNumberValue(value);
    }

    public sealed class NullableBoolAsTrueConverter : JsonConverter<bool>
    {
        public override bool Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            if (reader.TokenType == JsonTokenType.Null) return true;
            if (reader.TokenType == JsonTokenType.True) return true;
            if (reader.TokenType == JsonTokenType.False) return false;
            return true;
        }

        public override void Write(Utf8JsonWriter writer, bool value, JsonSerializerOptions options) =>
            writer.WriteBooleanValue(value);
    }

    // ─── Autenticación y Usuarios ──────────────────────────────────────────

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

    // ─── Proyectos ─────────────────────────────────────────────────────────

    public class ProyectoDto : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler? PropertyChanged;
        private void OnPropertyChanged(string propName) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propName));

        [JsonPropertyName("idproyecto")]
        public int Idproyecto { get; set; }

        [JsonPropertyName("idarquitecto")]
        public int? Idarquitecto { get; set; }

        [JsonPropertyName("idcliente")]
        public int? Idcliente { get; set; }

        [JsonPropertyName("nombre")]
        public string Nombre { get; set; } = string.Empty;

        [JsonPropertyName("descripcion")]
        public string? Descripcion { get; set; }

        [JsonPropertyName("ubicacion")]
        public string? Ubicacion { get; set; }

        [JsonPropertyName("estado")]
        public string? Estado { get; set; }

        [JsonPropertyName("presupuesto")]
        public decimal? Presupuesto { get; set; }

        [JsonPropertyName("imagenurl")]
        public string? Imagenurl { get; set; }

        [JsonPropertyName("codigosalaactiva")]
        public string? Codigosalaactiva { get; set; }

        [JsonPropertyName("fechaaperturasala")]
        public DateTime? Fechaaperturasala { get; set; }

        [JsonPropertyName("fechacreacion")]
        public DateTime? Fechacreacion { get; set; }

        private string _resumenActividad = "Cargando actividad técnica...";
        [JsonIgnore]
        public string ResumenActividad
        {
            get => _resumenActividad;
            set
            {
                if (_resumenActividad != value)
                {
                    _resumenActividad = value;
                    OnPropertyChanged(nameof(ResumenActividad));
                }
            }
        }

        private bool _esDestacado;
        [JsonIgnore]
        public bool EsDestacado
        {
            get => _esDestacado;
            set
            {
                if (_esDestacado != value)
                {
                    _esDestacado = value;
                    OnPropertyChanged(nameof(EsDestacado));
                }
            }
        }

        public string FechaFormateada => Fechacreacion?.ToString("dd/MM/yyyy") ?? "Reciente";

        public string PrimeraLetra => string.IsNullOrWhiteSpace(Nombre)
            ? "?"
            : Nombre[..1].ToUpperInvariant();

        [JsonIgnore]
        public string EstadoNormalizado => string.IsNullOrWhiteSpace(Estado) ? "Borrador" : Estado.Trim();

        [JsonIgnore]
        public string UbicacionTexto => string.IsNullOrWhiteSpace(Ubicacion) ? "Sin ubicación" : Ubicacion.Trim();

        [JsonIgnore]
        public string PresupuestoFormateado => (Presupuesto ?? 0m) > 0m
            ? (Presupuesto ?? 0m).ToString("C0")
            : "Sin presupuesto";

        [JsonIgnore]
        public bool TieneSala => !string.IsNullOrWhiteSpace(Codigosalaactiva);

        [JsonIgnore]
        public Color EstadoColor => EstadoNormalizado.ToLowerInvariant() switch
        {
            "finalizado" => Color.FromArgb("#34C759"),
            "en proceso" => Color.FromArgb("#007AFF"),
            _ => Color.FromArgb("#FF9500")
        };

        [JsonIgnore]
        public Color EstadoBgColor => EstadoNormalizado.ToLowerInvariant() switch
        {
            "finalizado" => Color.FromArgb("#1F34C759"),
            "en proceso" => Color.FromArgb("#1F007AFF"),
            _ => Color.FromArgb("#1FFF9500")
        };
    }

    public class CrearProyectoRequest
    {
        [JsonPropertyName("idarquitecto")]
        public int? Idarquitecto { get; set; }

        [JsonPropertyName("idcliente")]
        public int? Idcliente { get; set; }

        [JsonPropertyName("nombre")]
        public string Nombre { get; set; } = string.Empty;

        [JsonPropertyName("descripcion")]
        public string? Descripcion { get; set; }

        [JsonPropertyName("ubicacion")]
        public string? Ubicacion { get; set; }

        [JsonPropertyName("estado")]
        public string? Estado { get; set; }

        [JsonPropertyName("presupuesto")]
        public decimal? Presupuesto { get; set; }
    }

    public class ActualizarProyectoRequest
    {
        [JsonPropertyName("idproyecto")]
        public int Idproyecto { get; set; }

        [JsonPropertyName("idcliente")]
        public int? Idcliente { get; set; }

        [JsonPropertyName("nombre")]
        public string Nombre { get; set; } = string.Empty;

        [JsonPropertyName("descripcion")]
        public string? Descripcion { get; set; }

        [JsonPropertyName("ubicacion")]
        public string? Ubicacion { get; set; }

        [JsonPropertyName("estado")]
        public string? Estado { get; set; }

        [JsonPropertyName("presupuesto")]
        public decimal? Presupuesto { get; set; }
    }

    // ─── Sugerencias ───────────────────────────────────────────────────────

    public class SugerenciaDto
    {
        [JsonPropertyName("idsugerencia")]
        public int Idsugerencia { get; set; }

        [JsonPropertyName("idproyecto")]
        public int Idproyecto { get; set; }

        [JsonPropertyName("idusuario")]
        public int Idusuario { get; set; }

        [JsonPropertyName("titulo")]
        public string Titulo { get; set; } = string.Empty;

        [JsonPropertyName("descripcion")]
        public string Descripcion { get; set; } = string.Empty;

        [JsonPropertyName("estado")]
        public string? Estado { get; set; }

        [JsonPropertyName("imagenurl")]
        public string? Imagenurl { get; set; }

        [JsonPropertyName("fechacreacion")]
        public DateTime? Fechacreacion { get; set; }

        [JsonIgnore]
        public bool TieneImagen => !string.IsNullOrWhiteSpace(Imagenurl);
    }

    public class CrearSugerenciaRequest
    {
        [JsonPropertyName("idproyecto")]
        public int Idproyecto { get; set; }

        [JsonPropertyName("idusuario")]
        public int Idusuario { get; set; }

        [JsonPropertyName("titulo")]
        public string Titulo { get; set; } = string.Empty;

        [JsonPropertyName("descripcion")]
        public string Descripcion { get; set; } = string.Empty;
    }

    // ─── Espacios Físicos ──────────────────────────────────────────────────

    public class EspacioFisicoDto
    {
        [JsonPropertyName("idespaciofisico")]
        public int Idespaciofisico { get; set; }

        [JsonPropertyName("idproyecto")]
        public int Idproyecto { get; set; }

        [JsonPropertyName("descripcion")]
        public string? Descripcion { get; set; }

        [JsonPropertyName("anchoaproximado")]
        public decimal? Anchoaproximado { get; set; }

        [JsonPropertyName("largoaproximado")]
        public decimal? Largoaproximado { get; set; }

        [JsonPropertyName("altoaproximado")]
        public decimal? Altoaproximado { get; set; }

        [JsonPropertyName("puntosreferencia")]
        public string? Puntosreferencia { get; set; }

        [JsonPropertyName("orientacionazimuth")]
        public decimal? Orientacionazimuth { get; set; }

        [JsonPropertyName("fechacaptura")]
        public DateTime? Fechacaptura { get; set; }

        [JsonIgnore]
        public bool PuedeEliminar => Services.UserSession.EsArquitecto;

        [JsonIgnore]
        public string DimensionesTexto =>
            $"{(Largoaproximado ?? 0m):0.##}m × {(Anchoaproximado ?? 0m):0.##}m × {(Altoaproximado ?? 2.5m):0.##}m";
    }

    public class CrearEspacioFisicoRequest
    {
        [JsonPropertyName("idproyecto")]
        public int Idproyecto { get; set; }

        [JsonPropertyName("descripcion")]
        public string? Descripcion { get; set; }

        [JsonPropertyName("anchoaproximado")]
        public decimal? Anchoaproximado { get; set; }

        [JsonPropertyName("largoaproximado")]
        public decimal? Largoaproximado { get; set; }

        [JsonPropertyName("altoaproximado")]
        public decimal? Altoaproximado { get; set; }

        [JsonPropertyName("puntosreferencia")]
        public string? Puntosreferencia { get; set; } = "[]";

        [JsonPropertyName("orientacionazimuth")]
        public decimal? Orientacionazimuth { get; set; }

        [JsonPropertyName("fechacaptura")]
        public DateTime? Fechacaptura { get; set; }
    }

    // ─── Versiones de Diseño y Elementos 3D ────────────────────────────────

    public class VersionDisenoDto
    {
        [JsonPropertyName("idversiondiseno")]
        public int Idversiondiseno { get; set; }

        [JsonPropertyName("idproyecto")]
        public int Idproyecto { get; set; }

        [JsonPropertyName("numeroversion")]
        public int Numeroversion { get; set; }

        [JsonPropertyName("esactual")]
        public bool? Esactual { get; set; }

        [JsonPropertyName("fechacreacion")]
        public DateTime? Fechacreacion { get; set; }

        [JsonPropertyName("puntosreferencia")]
        public string? Puntosreferencia { get; set; }

        public string TituloVersion => $"Versión {Numeroversion}" + (Esactual == true ? " (Activa)" : "");
        public string FechaFormateada => Fechacreacion?.ToString("dd/MM/yyyy HH:mm") ?? "Reciente";
    }

    public class CrearVersionDisenoRequest
    {
        [JsonPropertyName("idproyecto")]
        public int Idproyecto { get; set; }

        [JsonPropertyName("numeroversion")]
        public int Numeroversion { get; set; }

        [JsonPropertyName("esactual")]
        public bool? Esactual { get; set; } = true;

        [JsonPropertyName("fechacreacion")]
        public DateTime? Fechacreacion { get; set; } = DateTime.UtcNow;

        [JsonPropertyName("puntosreferencia")]
        public string? Puntosreferencia { get; set; }
    }

    public class MarcarActualRequest
    {
        [JsonPropertyName("idProyecto")]
        public int IdProyecto { get; set; }
    }

    public class ElementoEstructuralDto
    {
        [JsonPropertyName("idelementoestructural")]
        public int Idelementoestructural { get; set; }

        [JsonPropertyName("idversiondiseno")]
        public int Idversiondiseno { get; set; }

        [JsonPropertyName("tipo")]
        public string Tipo { get; set; } = string.Empty;

        [JsonPropertyName("material")]
        public string? Material { get; set; }

        [JsonPropertyName("posicionx")]
        public decimal? Posicionx { get; set; }

        [JsonPropertyName("posiciony")]
        public decimal? Posiciony { get; set; }

        [JsonPropertyName("posicionz")]
        public decimal? Posicionz { get; set; }

        [JsonPropertyName("dimensionancho")]
        public decimal? Dimensionancho { get; set; }

        [JsonPropertyName("dimensionalto")]
        public decimal? Dimensionalto { get; set; }

        [JsonPropertyName("dimensionprofundidad")]
        public decimal? Dimensionprofundidad { get; set; }
    }

    public class CrearElementoEstructuralRequest
    {
        [JsonPropertyName("idversiondiseno")]
        public int Idversiondiseno { get; set; }

        [JsonPropertyName("tipo")]
        public string Tipo { get; set; } = string.Empty;

        [JsonPropertyName("material")]
        public string? Material { get; set; }

        [JsonPropertyName("posicionx")]
        public decimal? Posicionx { get; set; } = 0;

        [JsonPropertyName("posiciony")]
        public decimal? Posiciony { get; set; } = 0;

        [JsonPropertyName("posicionz")]
        public decimal? Posicionz { get; set; } = 0;

        [JsonPropertyName("dimensionancho")]
        public decimal? Dimensionancho { get; set; } = 0;

        [JsonPropertyName("dimensionalto")]
        public decimal? Dimensionalto { get; set; } = 0;

        [JsonPropertyName("dimensionprofundidad")]
        public decimal? Dimensionprofundidad { get; set; } = 0;
    }

    public class CrearModeloImportadoRequest
    {
        [JsonPropertyName("idversiondiseno")]
        public int Idversiondiseno { get; set; }

        [JsonPropertyName("nombrearchivo")]
        public string Nombrearchivo { get; set; } = string.Empty;

        [JsonPropertyName("formato")]
        public string Formato { get; set; } = string.Empty;

        [JsonPropertyName("rutastorage")]
        public string Rutastorage { get; set; } = string.Empty;

        [JsonPropertyName("posicionx")]
        public decimal? Posicionx { get; set; } = 0;

        [JsonPropertyName("posiciony")]
        public decimal? Posiciony { get; set; } = 0;

        [JsonPropertyName("posicionz")]
        public decimal? Posicionz { get; set; } = 0;

        [JsonPropertyName("rotacionx")]
        public decimal? Rotacionx { get; set; } = 0;

        [JsonPropertyName("rotaciony")]
        public decimal? Rotaciony { get; set; } = 0;

        [JsonPropertyName("rotacionz")]
        public decimal? Rotacionz { get; set; } = 0;

        [JsonPropertyName("escalax")]
        public decimal? Escalax { get; set; } = 1;

        [JsonPropertyName("escalay")]
        public decimal? Escalay { get; set; } = 1;

        [JsonPropertyName("escalaz")]
        public decimal? Escalaz { get; set; } = 1;

        [JsonPropertyName("fechaimportacion")]
        public DateTime? Fechaimportacion { get; set; } = DateTime.UtcNow;
    }

    public class ModeloImportadoDto
    {
        [JsonPropertyName("idmodeloimportado")]
        public int Idmodeloimportado { get; set; }

        [JsonPropertyName("idversiondiseno")]
        public int Idversiondiseno { get; set; }

        [JsonPropertyName("nombrearchivo")]
        public string Nombrearchivo { get; set; } = string.Empty;

        [JsonPropertyName("formato")]
        public string Formato { get; set; } = string.Empty;

        [JsonPropertyName("rutastorage")]
        public string Rutastorage { get; set; } = string.Empty;

        [JsonPropertyName("posicionx")]
        public decimal? Posicionx { get; set; }

        [JsonPropertyName("posiciony")]
        public decimal? Posiciony { get; set; }

        [JsonPropertyName("posicionz")]
        public decimal? Posicionz { get; set; }

        [JsonPropertyName("rotacionx")]
        public decimal? Rotacionx { get; set; }

        [JsonPropertyName("rotaciony")]
        public decimal? Rotaciony { get; set; }

        [JsonPropertyName("rotacionz")]
        public decimal? Rotacionz { get; set; }

        [JsonPropertyName("escalax")]
        public decimal? Escalax { get; set; }

        [JsonPropertyName("escalay")]
        public decimal? Escalay { get; set; }

        [JsonPropertyName("escalaz")]
        public decimal? Escalaz { get; set; }

        [JsonPropertyName("fechaimportacion")]
        public DateTime? Fechaimportacion { get; set; }
    }

    // ─── Invitaciones ──────────────────────────────────────────────────────

    public class InvitacionDto
    {
        [JsonPropertyName("idinvitacion")]
        public int Idinvitacion { get; set; }

        [JsonPropertyName("idproyecto")]
        public int Idproyecto { get; set; }

        [JsonPropertyName("idarquitecto")]
        public int Idarquitecto { get; set; }

        [JsonPropertyName("idclienteusado")]
        public int? Idclienteusado { get; set; }

        [JsonPropertyName("codigo")]
        public string Codigo { get; set; } = string.Empty;

        [JsonPropertyName("usada")]
        public bool? Usada { get; set; }

        [JsonPropertyName("fechacreacion")]
        public DateTime? Fechacreacion { get; set; }

        [JsonPropertyName("fechaexpiracion")]
        public DateTime? Fechaexpiracion { get; set; }
    }

    public class CrearInvitacionRequest
    {
        [JsonPropertyName("idproyecto")]
        public int Idproyecto { get; set; }

        [JsonPropertyName("idarquitecto")]
        public int Idarquitecto { get; set; }

        [JsonPropertyName("codigo")]
        public string Codigo { get; set; } = string.Empty;

        [JsonPropertyName("fechaexpiracion")]
        public DateTime? Fechaexpiracion { get; set; }
    }

    public class UsarInvitacionRequest
    {
        [JsonPropertyName("idClienteUsado")]
        public int IdClienteUsado { get; set; }
    }

    // ─── Mediciones ────────────────────────────────────────────────────────

    public class MedicionDto
    {
        [JsonPropertyName("idmedicion")]
        public int Idmedicion { get; set; }

        [JsonPropertyName("idproyecto")]
        public int Idproyecto { get; set; }

        [JsonPropertyName("puntoinicial")]
        public string? Puntoinicial { get; set; }

        [JsonPropertyName("puntofinal")]
        public string? Puntofinal { get; set; }

        [JsonPropertyName("distancia")]
        [JsonConverter(typeof(NullableDecimalAsZeroConverter))]
        public decimal Distancia { get; set; }

        public string DistanciaFormateada => $"{Distancia.ToString("0.00", CultureInfo.InvariantCulture)} m";

        [JsonPropertyName("fechamedicion")]
        public DateTime? Fechamedicion { get; set; }

        public string FechaFormateada => Fechamedicion?.ToString("dd/MM/yyyy HH:mm") ?? "Reciente";

        [JsonPropertyName("etapa")]
        public string? Etapa { get; set; }

        [JsonPropertyName("partida")]
        public string? Partida { get; set; }

        [JsonPropertyName("descripcion")]
        public string? Descripcion { get; set; }

        [JsonPropertyName("veces")]
        public int? Veces { get; set; }

        [JsonPropertyName("largo")]
        public decimal? Largo { get; set; }

        [JsonPropertyName("ancho")]
        public decimal? Ancho { get; set; }

        [JsonPropertyName("alto")]
        public decimal? Alto { get; set; }

        [JsonPropertyName("unidad")]
        public string? Unidad { get; set; }

        [JsonPropertyName("totalparcial")]
        public decimal? Totalparcial { get; set; }

        [JsonIgnore]
        public bool PuedeEliminar => Services.UserSession.EsArquitecto;

        [JsonIgnore]
        public string DetalleResumen
        {
            get
            {
                if (!string.IsNullOrWhiteSpace(Descripcion)) return Descripcion;
                if (!string.IsNullOrWhiteSpace(Partida)) return Partida;
                if (Largo.HasValue || Ancho.HasValue)
                    return $"{(Largo ?? 0):0.##}m x {(Ancho ?? 0):0.##}m" + (Alto.HasValue && Alto > 0 ? $" x {Alto:0.##}m" : "");
                return FechaFormateada;
            }
        }
    }

    public class CrearMedicionRequest
    {
        [JsonPropertyName("idproyecto")]
        public int Idproyecto { get; set; }

        [JsonPropertyName("puntoinicial")]
        public string? Puntoinicial { get; set; }

        [JsonPropertyName("puntofinal")]
        public string? Puntofinal { get; set; }

        [JsonPropertyName("distancia")]
        public decimal Distancia { get; set; }

        [JsonPropertyName("fechamedicion")]
        public DateTime? Fechamedicion { get; set; }

        [JsonPropertyName("etapa")]
        public string? Etapa { get; set; }

        [JsonPropertyName("partida")]
        public string? Partida { get; set; }

        [JsonPropertyName("descripcion")]
        public string? Descripcion { get; set; }

        [JsonPropertyName("veces")]
        public int? Veces { get; set; }

        [JsonPropertyName("largo")]
        public decimal? Largo { get; set; }

        [JsonPropertyName("ancho")]
        public decimal? Ancho { get; set; }

        [JsonPropertyName("alto")]
        public decimal? Alto { get; set; }

        [JsonPropertyName("unidad")]
        public string? Unidad { get; set; }

        [JsonPropertyName("totalparcial")]
        public decimal? Totalparcial { get; set; }
    }

    public class ProyectoResumenDto
    {
        [JsonPropertyName("idproyecto")]
        public int Idproyecto { get; set; }

        [JsonPropertyName("idarquitecto")]
        public int? Idarquitecto { get; set; }

        [JsonPropertyName("idcliente")]
        public int? Idcliente { get; set; }

        [JsonPropertyName("nombre")]
        public string Nombre { get; set; } = string.Empty;

        [JsonPropertyName("descripcion")]
        public string? Descripcion { get; set; }

        [JsonPropertyName("ubicacion")]
        public string? Ubicacion { get; set; }

        [JsonPropertyName("estado")]
        public string? Estado { get; set; }

        [JsonPropertyName("presupuesto")]
        public decimal? Presupuesto { get; set; }

        [JsonPropertyName("codigosalaactiva")]
        public string? Codigosalaactiva { get; set; }

        [JsonPropertyName("fechaaperturasala")]
        public DateTime? Fechaaperturasala { get; set; }

        [JsonPropertyName("fechacreacion")]
        public DateTime? Fechacreacion { get; set; }

        [JsonPropertyName("imagenurl")]
        public string? Imagenurl { get; set; }

        [JsonPropertyName("medicionesCount")]
        public int MedicionesCount { get; set; }

        [JsonPropertyName("sugerenciasCount")]
        public int SugerenciasCount { get; set; }

        [JsonPropertyName("sugerenciasPendientes")]
        public int SugerenciasPendientes { get; set; }

        [JsonPropertyName("sugerenciasAprobadas")]
        public int SugerenciasAprobadas { get; set; }

        public ProyectoDto ToProyectoDto(bool architectStyle)
        {
            var dto = new ProyectoDto
            {
                Idproyecto = Idproyecto,
                Idarquitecto = Idarquitecto,
                Idcliente = Idcliente,
                Nombre = Nombre,
                Descripcion = Descripcion,
                Ubicacion = Ubicacion,
                Estado = Estado,
                Presupuesto = Presupuesto,
                Codigosalaactiva = Codigosalaactiva,
                Fechaaperturasala = Fechaaperturasala,
                Fechacreacion = Fechacreacion,
                Imagenurl = Imagenurl
            };

            if (MedicionesCount == 0 && SugerenciasCount == 0)
            {
                dto.ResumenActividad = architectStyle
                    ? "Sin mediciones ni sugerencias"
                    : "Sin mediciones ni sugerencias registradas";
            }
            else
            {
                var partes = new List<string>();
                if (MedicionesCount > 0) partes.Add($"{MedicionesCount} {(MedicionesCount == 1 ? "medición" : "mediciones")}");
                if (SugerenciasCount > 0) partes.Add($"{SugerenciasCount} {(SugerenciasCount == 1 ? "sugerencia" : "sugerencias")}");
                if (architectStyle && SugerenciasPendientes > 0) partes.Add($"{SugerenciasPendientes} por revisar");
                else if (!architectStyle && SugerenciasAprobadas > 0) partes.Add($"{SugerenciasAprobadas} {(SugerenciasAprobadas == 1 ? "aprobada" : "aprobadas")}");
                dto.ResumenActividad = string.Join(" · ", partes);
            }

            return dto;
        }
    }

    public class GuardarPlanoResponseDto
    {
        [JsonPropertyName("idversiondiseno")]
        public int Idversiondiseno { get; set; }

        [JsonPropertyName("numeroversion")]
        public int Numeroversion { get; set; }

        [JsonPropertyName("fechacreacion")]
        public DateTime? Fechacreacion { get; set; }
    }

    // ─── Notificaciones ────────────────────────────────────────────────────

    public class NotificacionDto : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler? PropertyChanged;
        private void OnPropertyChanged(string propName) =>
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propName));

        [JsonPropertyName("idnotificacion")]
        public int Idnotificacion { get; set; }

        [JsonPropertyName("idproyecto")]
        public int Idproyecto { get; set; }

        [JsonPropertyName("idversiondiseno")]
        public int? Idversiondiseno { get; set; }

        [JsonPropertyName("tipo")]
        public string? Tipo { get; set; }

        [JsonPropertyName("mensaje")]
        public string Mensaje { get; set; } = string.Empty;

        private bool? _leida;
        [JsonPropertyName("leida")]
        public bool? Leida
        {
            get => _leida;
            set
            {
                if (_leida != value)
                {
                    _leida = value;
                    OnPropertyChanged(nameof(Leida));
                    OnPropertyChanged(nameof(EsNoLeida));
                    OnPropertyChanged(nameof(CardOpacity));
                }
            }
        }

        [JsonPropertyName("fechaenvio")]
        public DateTime? Fechaenvio { get; set; }

        [JsonIgnore]
        public bool EsNoLeida => Leida != true;

        [JsonIgnore]
        public double CardOpacity => EsNoLeida ? 1.0 : 0.78;

        public string FechaFormateada => Fechaenvio?.ToString("dd/MM HH:mm") ?? "Reciente";

        [JsonIgnore]
        public string TiempoRelativo
        {
            get
            {
                if (Fechaenvio == null) return "Ahora";
                var diff = DateTime.UtcNow - DateTime.SpecifyKind(Fechaenvio.Value, DateTimeKind.Utc);
                if (diff.TotalMinutes < 1) return "Ahora";
                if (diff.TotalMinutes < 60) return $"Hace {(int)diff.TotalMinutes} min";
                if (diff.TotalHours < 24) return $"Hace {(int)diff.TotalHours} h";
                if (diff.TotalDays < 2) return "Ayer";
                if (diff.TotalDays < 7) return $"Hace {(int)diff.TotalDays} d";
                return Fechaenvio.Value.ToString("dd MMM", new CultureInfo("es-CO"));
            }
        }

        [JsonIgnore]
        public string TipoNormalizado => string.IsNullOrWhiteSpace(Tipo) ? "General" : Tipo.Trim();

        [JsonIgnore]
        public string TituloLegible => TipoNormalizado.ToLowerInvariant() switch
        {
            "nueva_sugerencia" => "Nueva sugerencia",
            "estado_sugerencia" => "Estado de sugerencia",
            "version_creada" => "Nueva versión del plano",
            "version_actual_cambiada" => "Versión activa actualizada",
            "edicion" => "Proyecto actualizado",
            _ => "Actividad del estudio"
        };

        [JsonIgnore]
        public string CategoriaKey => TipoNormalizado.ToLowerInvariant() switch
        {
            "nueva_sugerencia" or "estado_sugerencia" => "Sugerencias",
            "version_creada" or "version_actual_cambiada" => "Planos",
            _ => "General"
        };

        [JsonIgnore]
        public string IconoSvg => TipoNormalizado.ToLowerInvariant() switch
        {
            "nueva_sugerencia" => Services.UiHelper.IsDarkTheme() ? "ic_comment_white.svg" : "ic_comment.svg",
            "estado_sugerencia" => "ic_check.svg",
            "version_creada" or "version_actual_cambiada" => Services.UiHelper.IsDarkTheme() ? "ic_cad_history_white.svg" : "ic_cad_history.svg",
            "edicion" => Services.UiHelper.IsDarkTheme() ? "ic_edit_white.svg" : "ic_edit.svg",
            _ => Services.UiHelper.IsDarkTheme() ? "ic_bell_white.svg" : "ic_bell.svg"
        };

        [JsonIgnore]
        public Color IconoBgColor => TipoNormalizado.ToLowerInvariant() switch
        {
            "nueva_sugerencia" => Color.FromArgb("#22FF9500"),
            "estado_sugerencia" => Color.FromArgb("#2234C759"),
            "version_creada" or "version_actual_cambiada" => Color.FromArgb("#22007AFF"),
            "edicion" => Color.FromArgb("#225856D6"),
            _ => Color.FromArgb("#228E8E93")
        };
    }
}
