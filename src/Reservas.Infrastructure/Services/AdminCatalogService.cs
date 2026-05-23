using Microsoft.EntityFrameworkCore;
using Reservas.Application.Contracts;
using Reservas.Application.Models;
using Reservas.Domain.Entities;
using Reservas.Infrastructure.Data;

namespace Reservas.Infrastructure.Services;

public class AdminCatalogService(ApplicationDbContext db) : IAdminCatalogService
{
    public Task<IReadOnlyList<Sitio>> ObtenerSitiosAsync(CancellationToken ct = default) =>
        db.Sitios.OrderBy(x => x.Nombre).ToListAsync(ct).ContinueWith(t => (IReadOnlyList<Sitio>)t.Result, ct);

    public Task<Sitio?> ObtenerSitioAsync(int id, CancellationToken ct = default) =>
        db.Sitios.FirstOrDefaultAsync(x => x.SitioId == id, ct);

    public async Task CrearSitioAsync(Sitio sitio, CancellationToken ct = default)
    {
        db.Sitios.Add(sitio);
        await db.SaveChangesAsync(ct);
    }

    public async Task ActualizarSitioAsync(Sitio sitio, CancellationToken ct = default)
    {
        db.Sitios.Update(sitio);
        await db.SaveChangesAsync(ct);
    }

    public async Task EliminarSitioAsync(int id, CancellationToken ct = default)
    {
        var item = await db.Sitios.FindAsync([id], ct);
        if (item is null) return;
        db.Sitios.Remove(item);
        await db.SaveChangesAsync(ct);
    }

    public Task<IReadOnlyList<Habitacion>> ObtenerHabitacionesAsync(CancellationToken ct = default) =>
        db.Habitaciones.OrderBy(x => x.Codigo).ToListAsync(ct).ContinueWith(t => (IReadOnlyList<Habitacion>)t.Result, ct);

    public Task<Habitacion?> ObtenerHabitacionAsync(int id, CancellationToken ct = default) =>
        db.Habitaciones.FirstOrDefaultAsync(x => x.HabitacionId == id, ct);

    public async Task CrearHabitacionAsync(Habitacion habitacion, CancellationToken ct = default)
    {
        db.Habitaciones.Add(habitacion);
        await db.SaveChangesAsync(ct);
    }

    public async Task ActualizarHabitacionAsync(Habitacion habitacion, CancellationToken ct = default)
    {
        db.Habitaciones.Update(habitacion);
        await db.SaveChangesAsync(ct);
    }

    public async Task EliminarHabitacionAsync(int id, CancellationToken ct = default)
    {
        var item = await db.Habitaciones.FindAsync([id], ct);
        if (item is null) return;
        db.Habitaciones.Remove(item);
        await db.SaveChangesAsync(ct);
    }

    public Task<IReadOnlyList<Tarifa>> ObtenerTarifasAsync(CancellationToken ct = default) =>
        db.Tarifas.OrderBy(x => x.SitioId).ThenBy(x => x.TemporadaId).ThenBy(x => x.TipoAlojamientoId)
            .ToListAsync(ct).ContinueWith(t => (IReadOnlyList<Tarifa>)t.Result, ct);

    public Task<Tarifa?> ObtenerTarifaAsync(int id, CancellationToken ct = default) =>
        db.Tarifas.FirstOrDefaultAsync(x => x.TarifaId == id, ct);

    public async Task CrearTarifaAsync(Tarifa tarifa, CancellationToken ct = default)
    {
        db.Tarifas.Add(tarifa);
        await db.SaveChangesAsync(ct);
    }

    public async Task ActualizarTarifaAsync(Tarifa tarifa, CancellationToken ct = default)
    {
        db.Tarifas.Update(tarifa);
        await db.SaveChangesAsync(ct);
    }

    public async Task EliminarTarifaAsync(int id, CancellationToken ct = default)
    {
        var item = await db.Tarifas.FindAsync([id], ct);
        if (item is null) return;
        db.Tarifas.Remove(item);
        await db.SaveChangesAsync(ct);
    }

    public Task<IReadOnlyList<Temporada>> ObtenerTemporadasAsync(CancellationToken ct = default) =>
        db.Temporadas.OrderBy(x => x.Nombre).ToListAsync(ct).ContinueWith(t => (IReadOnlyList<Temporada>)t.Result, ct);

    public Task<Temporada?> ObtenerTemporadaAsync(int id, CancellationToken ct = default) =>
        db.Temporadas.FirstOrDefaultAsync(x => x.TemporadaId == id, ct);

    public async Task CrearTemporadaAsync(Temporada temporada, CancellationToken ct = default)
    {
        db.Temporadas.Add(temporada);
        await db.SaveChangesAsync(ct);
    }

    public async Task ActualizarTemporadaAsync(Temporada temporada, CancellationToken ct = default)
    {
        db.Temporadas.Update(temporada);
        await db.SaveChangesAsync(ct);
    }

    public async Task EliminarTemporadaAsync(int id, CancellationToken ct = default)
    {
        var item = await db.Temporadas.FindAsync([id], ct);
        if (item is null) return;
        db.Temporadas.Remove(item);
        await db.SaveChangesAsync(ct);
    }

    public async Task<IReadOnlyList<OpcionDto>> ObtenerSitiosActivosOpcionesAsync(CancellationToken ct = default)
    {
        return await db.Sitios.Where(x => x.Activo)
            .OrderBy(x => x.Nombre)
            .Select(x => new OpcionDto { Valor = x.SitioId, Texto = x.Nombre })
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyList<OpcionDto>> ObtenerTemporadasOpcionesAsync(CancellationToken ct = default)
    {
        return await db.Temporadas.OrderBy(x => x.Nombre)
            .Select(x => new OpcionDto { Valor = x.TemporadaId, Texto = x.Nombre })
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyList<OpcionDto>> ObtenerTiposAlojamientoActivosOpcionesAsync(CancellationToken ct = default)
    {
        return await db.TiposAlojamiento.Where(x => x.Activo)
            .OrderBy(x => x.Nombre)
            .Select(x => new OpcionDto { Valor = x.TipoAlojamientoId, Texto = x.Nombre })
            .ToListAsync(ct);
    }
}
