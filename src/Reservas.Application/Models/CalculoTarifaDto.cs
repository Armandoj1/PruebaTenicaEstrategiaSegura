namespace Reservas.Application.Models;

public class CalculoTarifaDto
{
    public int Noches { get; set; }
    public decimal ValorNocheUnitario { get; set; }
    public bool AplicaTarifaEspecial { get; set; }
    public int PersonasIncluidas { get; set; }
    public int PersonasAdicionales { get; set; }
    public decimal SubtotalPersonasAdicionales { get; set; }
    public decimal SubtotalLavanderia { get; set; }
    public decimal SubtotalVisitaDia { get; set; }
    public decimal ValorTotal { get; set; }
}
