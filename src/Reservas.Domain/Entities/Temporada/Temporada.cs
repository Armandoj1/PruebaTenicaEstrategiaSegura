namespace Reservas.Domain.Entities;

public class Temporada
{
    public int TemporadaId { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public DateOnly FechaInicio { get; set; }
    public DateOnly FechaFin { get; set; }
    public decimal Multiplicador { get; set; } = 1m;
}
