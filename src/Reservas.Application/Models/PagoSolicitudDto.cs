namespace Reservas.Application.Models;

public class PagoSolicitudDto
{
    public int ReservaId { get; set; }
    public string MetodoPago { get; set; } = string.Empty;
    public string Operacion { get; set; } = "Aprobar";
    public bool ConfirmarPago { get; set; }
    public string UrlRetorno { get; set; } = string.Empty;
}
