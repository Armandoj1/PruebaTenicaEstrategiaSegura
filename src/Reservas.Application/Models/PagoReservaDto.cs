namespace Reservas.Application.Models;

public class PagoReservaDto
{
    public int ReservaId { get; set; }
    public string Sitio { get; set; } = string.Empty;
    public DateOnly FechaIngreso { get; set; }
    public DateOnly FechaSalida { get; set; }
    public int NumeroPersonas { get; set; }
    public int NumeroHabitaciones { get; set; }
    public decimal ValorTotal { get; set; }
    public string EstadoPago { get; set; } = "Pendiente";
    public string MetodoPago { get; set; } = "PSE";
    public bool UsaPasarelaExterna { get; set; }
    public string NombrePasarela { get; set; } = string.Empty;
    public string MensajePasarela { get; set; } = string.Empty;
    public string ReferenciaPago { get; set; } = string.Empty;
    public string ObservacionPago { get; set; } = string.Empty;
}
