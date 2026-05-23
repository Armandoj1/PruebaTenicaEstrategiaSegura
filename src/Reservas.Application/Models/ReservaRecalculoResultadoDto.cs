namespace Reservas.Application.Models;

public class ReservaRecalculoResultadoDto
{
    public int TipoAlojamientoId { get; set; }
    public int CapacidadSeleccionada { get; set; }
    public int CantidadSeleccionada { get; set; }
    public int CantidadEsperada { get; set; }
    public bool CapacidadOk { get; set; }
    public bool CantidadOk { get; set; }
    public bool PuedeReservar { get; set; }
    public CalculoTarifaDto Calculo { get; set; } = new();
}
