namespace Reservas.Application.Models;

public class ReservaConsultaRequestDto
{
    public DateOnly FechaIngreso { get; set; }
    public DateOnly FechaSalida { get; set; }
    public int NumeroPersonas { get; set; }
    public int NumeroHabitaciones { get; set; }
    public int SitioId { get; set; }
    public int TemporadaId { get; set; }
    public int TipoAlojamientoId { get; set; }
    public bool IncluyeLavanderia { get; set; }
    public int AcompanantesVisitaDia { get; set; }
    public List<int> HabitacionesSeleccionadasIds { get; set; } = [];
}
