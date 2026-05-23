using Reservas.Application.Models;

namespace Reservas.Application.Contracts;

public interface IPerfilService
{
    Task<PerfilDto?> ObtenerAsync(string usuarioId, CancellationToken ct = default);
    Task<bool> ExisteDocumentoEnOtroUsuarioAsync(string usuarioId, string numeroDocumento, CancellationToken ct = default);
    Task<PerfilDto?> ActualizarAsync(string usuarioId, string numeroDocumento, string nombreCompleto, string? email, string? celular, CancellationToken ct = default);
}
