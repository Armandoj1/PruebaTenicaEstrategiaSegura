namespace Reservas.Web.ViewModels.Reservas;

public class ComprobanteReservaViewModel
{
    public int ReservaId { get; set; }
    public string Sitio { get; set; } = string.Empty;
    public DateOnly FechaIngreso { get; set; }
    public DateOnly FechaSalida { get; set; }
    public int NumeroPersonas { get; set; }
    public int NumeroHabitaciones { get; set; }
    public decimal ValorTotal { get; set; }
    public string EstadoPago { get; set; } = string.Empty;
    public string MetodoPago { get; set; } = string.Empty;
    public string ReferenciaPago { get; set; } = string.Empty;
    public string? ObservacionPago { get; set; }
    public DateTime FechaCreacion { get; set; }
    public DateTime? FechaPago { get; set; }
    public string UsuarioNombre { get; set; } = string.Empty;
    public string UsuarioDocumento { get; set; } = string.Empty;
}
