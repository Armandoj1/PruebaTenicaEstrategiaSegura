namespace Reservas.Domain.Entities;

public class Tarifa
{
    public int TarifaId { get; set; }
    public int SitioId { get; set; }
    public int TemporadaId { get; set; }
    public int TipoAlojamientoId { get; set; }
    public int PersonasMin { get; set; }
    public int PersonasMax { get; set; }
    public decimal ValorNoche { get; set; }
}
