using System.Globalization;
using System.Text.Json.Serialization;

namespace ArchiSpace3D.Models
{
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
}
