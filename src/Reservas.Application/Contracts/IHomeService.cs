using Reservas.Domain.Entities;

namespace Reservas.Application.Contracts;

public interface IHomeService
{
    Task<IReadOnlyList<Sitio>> ObtenerSitiosActivosAsync(CancellationToken ct = default);
}
