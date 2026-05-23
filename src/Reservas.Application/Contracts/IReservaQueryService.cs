using Reservas.Application.Models;

namespace Reservas.Application.Contracts;

public interface IReservaQueryService
{
    Task<IReadOnlyList<DisponibilidadDto>> BuscarDisponiblesAsync(DateOnly ingreso, DateOnly salida, CancellationToken ct = default);
    Task<IReadOnlyList<DisponibilidadDto>> BuscarDisponiblesPorPersonasAsync(DateOnly ingreso, DateOnly salida, int personas, CancellationToken ct = default);
    Task<IReadOnlyList<TarifaConsultaDto>> ConsultarTarifasAsync(int sitioId, int temporadaId, int personas, int tipoAlojamientoId, CancellationToken ct = default);
    Task<CalculoTarifaDto?> CalcularTarifaAsync(int sitioId, int temporadaId, int personas, int tipoAlojamientoId, int habitaciones, DateOnly ingreso, DateOnly salida, bool incluyeLavanderia = false, int acompanantesVisitaDia = 0, CancellationToken ct = default);
}
