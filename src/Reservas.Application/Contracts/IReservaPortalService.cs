using Reservas.Application.Models;

namespace Reservas.Application.Contracts;

public interface IReservaPortalService
{
    Task<ReservaPaginaDto> ObtenerPaginaAsync(int sitioId, int temporadaId, int tipoAlojamientoId, CancellationToken ct = default);
    Task<int> ObtenerCapacidadMaximaSitioAsync(int sitioId, CancellationToken ct = default);
    Task<ReservaConsultaResultadoDto> ConsultarAsync(ReservaConsultaRequestDto solicitud, CancellationToken ct = default);
    Task<ReservaRecalculoResultadoDto> RecalcularAsync(ReservaConsultaRequestDto solicitud, CancellationToken ct = default);
    Task<ReservaCreadaDto> CrearReservaAsync(string usuarioId, ReservaConsultaRequestDto solicitud, CancellationToken ct = default);
    Task<PagoReservaDto?> ObtenerPagoAsync(string usuarioId, int reservaId, CancellationToken ct = default);
    Task<PagoResultadoDto?> ProcesarPagoAsync(string usuarioId, PagoSolicitudDto solicitud, CancellationToken ct = default);
    Task<PagoResultadoDto?> VerificarPagoUsuarioAsync(string usuarioId, int reservaId, string referenciaExterna, CancellationToken ct = default);
    Task<PagoResultadoDto?> ConfirmarPagoExternoAsync(int reservaId, string referenciaExterna, CancellationToken ct = default);
    Task ProcesarEventoPagoAsync(string payload, string? checksumHeader, CancellationToken ct = default);
    Task<bool> AnularAsync(string usuarioId, int reservaId, CancellationToken ct = default);
    Task<IReadOnlyList<MisReservaDto>> ObtenerMisReservasAsync(string usuarioId, CancellationToken ct = default);
    Task<ComprobanteReservaDto?> ObtenerComprobanteAsync(string usuarioId, int reservaId, CancellationToken ct = default);
}
