namespace Reservas.Domain.Entities;

public class Reserva
{
    public int ReservaId { get; set; }
    public string UsuarioId { get; set; } = string.Empty;
    public int SitioId { get; set; }
    public DateOnly FechaIngreso { get; set; }
    public DateOnly FechaSalida { get; set; }
    public int NumeroPersonas { get; set; }
    public int NumeroHabitaciones { get; set; }
    public decimal ValorTotal { get; set; }
    public string EstadoPago { get; set; } = "Pendiente";
    public string? MetodoPago { get; set; }
    public string? ReferenciaPago { get; set; }
    public string? ObservacionPago { get; set; }
    public DateTime? FechaPago { get; set; }
    public DateTime FechaCreacion { get; set; } = DateTime.UtcNow;
}
