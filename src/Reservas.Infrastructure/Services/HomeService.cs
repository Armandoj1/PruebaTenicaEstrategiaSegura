using Microsoft.EntityFrameworkCore;
using Reservas.Application.Contracts;
using Reservas.Domain.Entities;
using Reservas.Infrastructure.Data;

namespace Reservas.Infrastructure.Services;

public class HomeService(ApplicationDbContext db) : IHomeService
{
    public async Task<IReadOnlyList<Sitio>> ObtenerSitiosActivosAsync(CancellationToken ct = default)
    {
        return await db.Sitios
            .Where(x => x.Activo)
            .OrderBy(x => x.TipoSitio)
            .ThenBy(x => x.Nombre)
            .ToListAsync(ct);
    }
}
