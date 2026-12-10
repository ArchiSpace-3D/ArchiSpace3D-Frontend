using System.ComponentModel;
using System.Text.Json.Serialization;

namespace ArchiSpace3D.Models
{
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
        public string PresupuestoCompacto
        {
            get
            {
                decimal val = Presupuesto ?? 0m;
                if (val <= 0m) return "Sin presupuesto";
                if (val >= 1_000_000m) return $"${(val / 1_000_000m):0.#}M";
                if (val >= 1_000m) return $"${(val / 1_000m):0.#}K";
                return val.ToString("C0");
            }
        }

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
}
