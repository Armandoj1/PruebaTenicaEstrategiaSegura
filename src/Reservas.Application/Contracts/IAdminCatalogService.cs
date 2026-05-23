using Reservas.Application.Models;
using Reservas.Domain.Entities;

namespace Reservas.Application.Contracts;

public interface IAdminCatalogService
{
    Task<IReadOnlyList<Sitio>> ObtenerSitiosAsync(CancellationToken ct = default);
    Task<Sitio?> ObtenerSitioAsync(int id, CancellationToken ct = default);
    Task CrearSitioAsync(Sitio sitio, CancellationToken ct = default);
    Task ActualizarSitioAsync(Sitio sitio, CancellationToken ct = default);
    Task EliminarSitioAsync(int id, CancellationToken ct = default);

    Task<IReadOnlyList<Habitacion>> ObtenerHabitacionesAsync(CancellationToken ct = default);
    Task<Habitacion?> ObtenerHabitacionAsync(int id, CancellationToken ct = default);
    Task CrearHabitacionAsync(Habitacion habitacion, CancellationToken ct = default);
    Task ActualizarHabitacionAsync(Habitacion habitacion, CancellationToken ct = default);
    Task EliminarHabitacionAsync(int id, CancellationToken ct = default);

    Task<IReadOnlyList<Tarifa>> ObtenerTarifasAsync(CancellationToken ct = default);
    Task<Tarifa?> ObtenerTarifaAsync(int id, CancellationToken ct = default);
    Task CrearTarifaAsync(Tarifa tarifa, CancellationToken ct = default);
    Task ActualizarTarifaAsync(Tarifa tarifa, CancellationToken ct = default);
    Task EliminarTarifaAsync(int id, CancellationToken ct = default);

    Task<IReadOnlyList<Temporada>> ObtenerTemporadasAsync(CancellationToken ct = default);
    Task<Temporada?> ObtenerTemporadaAsync(int id, CancellationToken ct = default);
    Task CrearTemporadaAsync(Temporada temporada, CancellationToken ct = default);
    Task ActualizarTemporadaAsync(Temporada temporada, CancellationToken ct = default);
    Task EliminarTemporadaAsync(int id, CancellationToken ct = default);

    Task<IReadOnlyList<OpcionDto>> ObtenerSitiosActivosOpcionesAsync(CancellationToken ct = default);
    Task<IReadOnlyList<OpcionDto>> ObtenerTemporadasOpcionesAsync(CancellationToken ct = default);
    Task<IReadOnlyList<OpcionDto>> ObtenerTiposAlojamientoActivosOpcionesAsync(CancellationToken ct = default);
}
