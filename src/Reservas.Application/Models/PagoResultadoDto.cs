namespace Reservas.Application.Models;

public class PagoResultadoDto
{
    public string EstadoPago { get; set; } = "Pendiente";
    public string MetodoPago { get; set; } = string.Empty;
    public string ReferenciaPago { get; set; } = string.Empty;
    public string? ReferenciaRelacionada { get; set; }
    public string? ReferenciaTransaccion { get; set; }
    public string ObservacionPago { get; set; } = string.Empty;
    public DateTime FechaProcesoUtc { get; set; } = DateTime.UtcNow;
    public bool RequiereRedireccion { get; set; }
    public string? UrlRedireccion { get; set; }
}
