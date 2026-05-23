namespace Reservas.Application.Models;

public class DisponibilidadDto
{
    public int HabitacionId { get; set; }
    public int SitioId { get; set; }
    public int TipoAlojamientoId { get; set; }
    public string Sitio { get; set; } = string.Empty;
    public string TipoAlojamiento { get; set; } = string.Empty;
    public string CodigoHabitacion { get; set; } = string.Empty;
    public int Capacidad { get; set; }
}
