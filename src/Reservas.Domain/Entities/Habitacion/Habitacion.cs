namespace Reservas.Domain.Entities;

public class Habitacion
{
    public int HabitacionId { get; set; }
    public int SitioId { get; set; }
    public int TipoAlojamientoId { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public int Capacidad { get; set; }
    public bool Activo { get; set; } = true;
}
