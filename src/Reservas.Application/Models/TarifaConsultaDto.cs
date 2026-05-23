namespace Reservas.Application.Models;

public class TarifaConsultaDto
{
    public int TarifaId { get; set; }
    public string Sitio { get; set; } = string.Empty;
    public string Temporada { get; set; } = string.Empty;
    public string TipoAlojamiento { get; set; } = string.Empty;
    public decimal ValorNoche { get; set; }
}
