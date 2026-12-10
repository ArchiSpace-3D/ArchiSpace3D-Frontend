using System.Text.Json.Serialization;

namespace ArchiSpace3D.Models
{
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

    public class ActualizarTransformModeloRequest
    {
        [JsonPropertyName("idmodeloimportado")]
        public int Idmodeloimportado { get; set; }

        [JsonPropertyName("idversiondiseno")]
        public int Idversiondiseno { get; set; }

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
    }
}
