namespace Reservas.Domain.Entities;

public class TipoAlojamiento
{
    public int TipoAlojamientoId { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public int CapacidadMaxima { get; set; }
    public bool Activo { get; set; } = true;
}
