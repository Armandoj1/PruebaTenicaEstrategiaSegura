using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Reservas.Application.Contracts;
using Reservas.Application.Models;
using Reservas.Domain.Auth;
using Reservas.Infrastructure.Data;

namespace Reservas.Infrastructure.Services;

public class ProfileService(
    ApplicationDbContext db,
    UserManager<ApplicationUser> userManager) : IPerfilService
{
    public async Task<PerfilDto?> ObtenerAsync(string usuarioId, CancellationToken ct = default)
    {
        var user = await userManager.FindByIdAsync(usuarioId);
        if (user is null)
        {
            return null;
        }

        var reservas = db.Reservas.Where(x => x.UsuarioId == usuarioId);
        return new PerfilDto
        {
            NumeroDocumento = user.NumeroDocumento,
            NombreCompleto = user.NombreCompleto,
            Email = user.Email,
            Celular = user.PhoneNumber,
            TotalReservas = await reservas.CountAsync(ct),
            UltimaReserva = await reservas.OrderByDescending(x => x.FechaCreacion)
                .Select(x => (DateTime?)x.FechaCreacion)
                .FirstOrDefaultAsync(ct),
            TotalGastado = await reservas.Select(x => (decimal?)x.ValorTotal).SumAsync(ct) ?? 0m,
            Reservas = await (
                from r in db.Reservas
                join s in db.Sitios on r.SitioId equals s.SitioId
                where r.UsuarioId == usuarioId
                orderby r.FechaCreacion descending
                select new MisReservaDto
                {
                    ReservaId = r.ReservaId,
                    Sitio = s.Nombre,
                    FechaCreacion = r.FechaCreacion,
                    FechaIngreso = r.FechaIngreso,
                    FechaSalida = r.FechaSalida,
                    NumeroPersonas = r.NumeroPersonas,
                    NumeroHabitaciones = r.NumeroHabitaciones,
                    ValorTotal = r.ValorTotal,
                    EstadoPago = r.EstadoPago,
                    MetodoPago = r.MetodoPago,
                    ReferenciaPago = r.ReferenciaPago,
                    FechaPago = r.FechaPago,
                    ObservacionPago = r.ObservacionPago
                }).Take(10).ToListAsync(ct)
        };
    }

    public Task<bool> ExisteDocumentoEnOtroUsuarioAsync(string usuarioId, string numeroDocumento, CancellationToken ct = default)
    {
        return userManager.Users.AnyAsync(x => x.Id != usuarioId && x.NumeroDocumento == numeroDocumento, ct);
    }

    public async Task<PerfilDto?> ActualizarAsync(string usuarioId, string numeroDocumento, string nombreCompleto, string? email, string? celular, CancellationToken ct = default)
    {
        var user = await userManager.FindByIdAsync(usuarioId);
        if (user is null)
        {
            return null;
        }

        user.NumeroDocumento = numeroDocumento;
        user.UserName = numeroDocumento;
        user.NombreCompleto = nombreCompleto.Trim();
        user.Email = string.IsNullOrWhiteSpace(email) ? null : email.Trim();
        user.PhoneNumber = string.IsNullOrWhiteSpace(celular) ? null : celular.Trim();

        var result = await userManager.UpdateAsync(user);
        if (!result.Succeeded)
        {
            throw new InvalidOperationException(string.Join(" | ", result.Errors.Select(x => x.Description)));
        }

        return await ObtenerAsync(usuarioId, ct);
    }
}
