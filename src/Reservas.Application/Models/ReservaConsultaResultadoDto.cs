namespace Reservas.Application.Models;

public class ReservaConsultaResultadoDto
{
    public IReadOnlyList<DisponibilidadDto> Disponibilidad { get; set; } = [];
    public CalculoTarifaDto? Calculo { get; set; }
    public int CapacidadSeleccionada { get; set; }
    public int TipoAlojamientoId { get; set; }
    public List<int> HabitacionesSeleccionadasIds { get; set; } = [];
}
