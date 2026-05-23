namespace Reservas.Web.ViewModels.Reservas;

public class MisReservaItemViewModel
{
    public int ReservaId { get; set; }
    public string Sitio { get; set; } = string.Empty;
    public DateTime FechaCreacion { get; set; }
    public DateOnly FechaIngreso { get; set; }
    public DateOnly FechaSalida { get; set; }
    public int NumeroPersonas { get; set; }
    public int NumeroHabitaciones { get; set; }
    public decimal ValorTotal { get; set; }
    public string EstadoPago { get; set; } = "Pendiente";
    public string? MetodoPago { get; set; }
    public string? ReferenciaPago { get; set; }
    public DateTime? FechaPago { get; set; }
    public string? ObservacionPago { get; set; }
}
