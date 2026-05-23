using Reservas.Application.Contracts;
using Reservas.Application.Models;

namespace Reservas.Infrastructure.Services;

public class MockPaymentService : IPaymentService
{
    public string NombrePasarela => "Mock";
    public bool UsaPasarelaExterna => false;

    public Task<PagoResultadoDto> ProcesarPagoAsync(int reservaId, decimal valorTotal, PagoSolicitudDto solicitud, CancellationToken ct = default)
    {
        var esFallo = string.Equals(solicitud.Operacion, "Fallar", StringComparison.OrdinalIgnoreCase);
        var referencia = $"MOCK-{reservaId}-{DateTimeOffset.UtcNow.ToUnixTimeSeconds()}";

        var resultado = new PagoResultadoDto
        {
            EstadoPago = esFallo ? "Fallido" : "Pagado",
            MetodoPago = string.IsNullOrWhiteSpace(solicitud.MetodoPago) ? "Mock" : solicitud.MetodoPago,
            ReferenciaPago = referencia,
            ObservacionPago = esFallo
                ? "El pago fue simulado como fallido."
                : "El pago fue registrado correctamente en el simulador.",
            FechaProcesoUtc = DateTime.UtcNow
        };

        return Task.FromResult(resultado);
    }

    public Task<PagoResultadoDto?> ConsultarEstadoAsync(string referenciaExterna, CancellationToken ct = default)
    {
        return Task.FromResult<PagoResultadoDto?>(null);
    }

    public Task<PagoResultadoDto?> InterpretarEventoAsync(string payload, string? checksumHeader, CancellationToken ct = default)
    {
        return Task.FromResult<PagoResultadoDto?>(null);
    }
}
