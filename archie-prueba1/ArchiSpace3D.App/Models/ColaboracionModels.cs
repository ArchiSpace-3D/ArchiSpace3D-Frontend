using System.ComponentModel;
using System.Globalization;
using System.Text.Json.Serialization;

namespace ArchiSpace3D.Models
{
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
