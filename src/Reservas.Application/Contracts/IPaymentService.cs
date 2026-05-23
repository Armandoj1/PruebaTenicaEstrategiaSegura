using Reservas.Application.Models;

namespace Reservas.Application.Contracts;

public interface IPaymentService
{
    string NombrePasarela { get; }
    bool UsaPasarelaExterna { get; }
    Task<PagoResultadoDto> ProcesarPagoAsync(int reservaId, decimal valorTotal, PagoSolicitudDto solicitud, CancellationToken ct = default);
    Task<PagoResultadoDto?> ConsultarEstadoAsync(string referenciaExterna, CancellationToken ct = default);
    Task<PagoResultadoDto?> InterpretarEventoAsync(string payload, string? checksumHeader, CancellationToken ct = default);
}
