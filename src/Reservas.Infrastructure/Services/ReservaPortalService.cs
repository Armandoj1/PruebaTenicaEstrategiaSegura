using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Reservas.Application.Contracts;
using Reservas.Application.Models;
using Reservas.Domain.Auth;
using Reservas.Domain.Entities;
using Reservas.Infrastructure.Data;

namespace Reservas.Infrastructure.Services;

public class ReservaPortalService(
    IReservaQueryService reservaQueryService,
    ApplicationDbContext db,
    IPaymentService paymentService) : IReservaPortalService
{
    public async Task<ReservaPaginaDto> ObtenerPaginaAsync(int sitioId, int temporadaId, int tipoAlojamientoId, CancellationToken ct = default)
    {
        var sitios = await db.Sitios
            .Where(x => x.Activo)
            .OrderBy(x => x.Nombre)
            .Select(x => new OpcionDto { Valor = x.SitioId, Texto = x.Nombre })
            .ToListAsync(ct);

        var temporadas = await db.Temporadas
            .OrderBy(x => x.Nombre)
            .Select(x => new OpcionDto { Valor = x.TemporadaId, Texto = x.Nombre })
            .ToListAsync(ct);

        var sitioSeleccionado = sitioId > 0 ? sitioId : sitios.Select(x => x.Valor).FirstOrDefault();
        var tipos = await (
            from ta in db.TiposAlojamiento
            join tr in db.Tarifas on ta.TipoAlojamientoId equals tr.TipoAlojamientoId
            where ta.Activo && tr.SitioId == sitioSeleccionado
            orderby ta.Nombre
            select new OpcionDto { Valor = ta.TipoAlojamientoId, Texto = ta.Nombre }
        ).Distinct().ToListAsync(ct);

        var capacidadesPorSitio = await db.Habitaciones
            .Where(x => x.Activo)
            .GroupBy(x => x.SitioId)
            .Select(x => new { x.Key, Capacidad = x.Sum(h => h.Capacidad) })
            .ToListAsync(ct);

        return new ReservaPaginaDto
        {
            Sitios = sitios,
            Temporadas = temporadas,
            TiposAlojamiento = tipos,
            SitiosTipo = await db.Sitios.ToDictionaryAsync(x => x.SitioId.ToString(), x => x.TipoSitio, ct),
            SitiosCapacidad = capacidadesPorSitio.ToDictionary(x => x.Key.ToString(), x => x.Capacidad)
        };
    }

    public async Task<int> ObtenerCapacidadMaximaSitioAsync(int sitioId, CancellationToken ct = default)
    {
        var capacidad = await db.Habitaciones
            .Where(x => x.Activo && x.SitioId == sitioId)
            .Select(x => (int?)x.Capacidad)
            .SumAsync(ct);

        return capacidad ?? 0;
    }

    public async Task<ReservaConsultaResultadoDto> ConsultarAsync(ReservaConsultaRequestDto solicitud, CancellationToken ct = default)
    {
        var disponibilidad = await ObtenerDisponibilidadFiltradaAsync(solicitud, ct);
        var idsDisponibles = disponibilidad.Select(x => x.HabitacionId).ToHashSet();
        var idsSeleccionados = solicitud.HabitacionesSeleccionadasIds
            .Where(idsDisponibles.Contains)
            .Distinct()
            .Take(solicitud.NumeroHabitaciones)
            .ToList();

        if (idsSeleccionados.Count < solicitud.NumeroHabitaciones)
        {
            var faltantes = disponibilidad
                .Where(x => !idsSeleccionados.Contains(x.HabitacionId))
                .Take(solicitud.NumeroHabitaciones - idsSeleccionados.Count)
                .Select(x => x.HabitacionId)
                .ToList();
            idsSeleccionados.AddRange(faltantes);
        }

        var tipoAlojamientoId = await ObtenerTipoAlojamientoSincronizadoAsync(solicitud.TipoAlojamientoId, idsSeleccionados, ct);
        solicitud.TipoAlojamientoId = tipoAlojamientoId;

        var capacidadSeleccionada = disponibilidad
            .Where(x => idsSeleccionados.Contains(x.HabitacionId))
            .Sum(x => x.Capacidad);

        var calculo = await reservaQueryService.CalcularTarifaAsync(
            solicitud.SitioId,
            solicitud.TemporadaId,
            solicitud.NumeroPersonas,
            solicitud.TipoAlojamientoId,
            solicitud.NumeroHabitaciones,
            solicitud.FechaIngreso,
            solicitud.FechaSalida,
            solicitud.IncluyeLavanderia,
            solicitud.AcompanantesVisitaDia,
            ct);

        return new ReservaConsultaResultadoDto
        {
            Disponibilidad = disponibilidad,
            Calculo = calculo,
            CapacidadSeleccionada = capacidadSeleccionada,
            TipoAlojamientoId = solicitud.TipoAlojamientoId,
            HabitacionesSeleccionadasIds = idsSeleccionados
        };
    }

    public async Task<ReservaRecalculoResultadoDto> RecalcularAsync(ReservaConsultaRequestDto solicitud, CancellationToken ct = default)
    {
        var disponibilidad = await ObtenerDisponibilidadFiltradaAsync(solicitud, ct);
        var seleccion = disponibilidad
            .Where(x => solicitud.HabitacionesSeleccionadasIds.Contains(x.HabitacionId))
            .ToList();

        var tipoAlojamientoId = await ObtenerTipoAlojamientoSincronizadoAsync(solicitud.TipoAlojamientoId, solicitud.HabitacionesSeleccionadasIds, ct);
        solicitud.TipoAlojamientoId = tipoAlojamientoId;

        var capacidadSeleccionada = seleccion.Sum(x => x.Capacidad);
        var cantidadSeleccionada = seleccion.Count;
        var cantidadEsperada = solicitud.NumeroHabitaciones;
        var capacidadOk = capacidadSeleccionada >= solicitud.NumeroPersonas;
        var cantidadOk = cantidadSeleccionada == cantidadEsperada;

        var calculo = await reservaQueryService.CalcularTarifaAsync(
            solicitud.SitioId,
            solicitud.TemporadaId,
            solicitud.NumeroPersonas,
            solicitud.TipoAlojamientoId,
            solicitud.NumeroHabitaciones,
            solicitud.FechaIngreso,
            solicitud.FechaSalida,
            solicitud.IncluyeLavanderia,
            solicitud.AcompanantesVisitaDia,
            ct) ?? throw new InvalidOperationException("No fue posible calcular la tarifa.");

        return new ReservaRecalculoResultadoDto
        {
            TipoAlojamientoId = tipoAlojamientoId,
            CapacidadSeleccionada = capacidadSeleccionada,
            CantidadSeleccionada = cantidadSeleccionada,
            CantidadEsperada = cantidadEsperada,
            CapacidadOk = capacidadOk,
            CantidadOk = cantidadOk,
            PuedeReservar = capacidadOk && cantidadOk,
            Calculo = calculo
        };
    }

    public async Task<ReservaCreadaDto> CrearReservaAsync(string usuarioId, ReservaConsultaRequestDto solicitud, CancellationToken ct = default)
    {
        var disponibilidad = await ObtenerDisponibilidadFiltradaAsync(solicitud, ct);
        var seleccion = disponibilidad
            .Where(x => solicitud.HabitacionesSeleccionadasIds.Contains(x.HabitacionId))
            .ToList();

        var tipoAlojamientoId = await ObtenerTipoAlojamientoSincronizadoAsync(solicitud.TipoAlojamientoId, solicitud.HabitacionesSeleccionadasIds, ct);
        solicitud.TipoAlojamientoId = tipoAlojamientoId;

        var calculo = await reservaQueryService.CalcularTarifaAsync(
            solicitud.SitioId,
            solicitud.TemporadaId,
            solicitud.NumeroPersonas,
            solicitud.TipoAlojamientoId,
            solicitud.NumeroHabitaciones,
            solicitud.FechaIngreso,
            solicitud.FechaSalida,
            solicitud.IncluyeLavanderia,
            solicitud.AcompanantesVisitaDia,
            ct) ?? throw new InvalidOperationException("No fue posible calcular la tarifa.");

        var reserva = new Reserva
        {
            UsuarioId = usuarioId,
            SitioId = solicitud.SitioId,
            FechaIngreso = solicitud.FechaIngreso,
            FechaSalida = solicitud.FechaSalida,
            NumeroPersonas = solicitud.NumeroPersonas,
            NumeroHabitaciones = solicitud.NumeroHabitaciones,
            ValorTotal = calculo.ValorTotal,
            EstadoPago = "Pendiente",
            ObservacionPago = "Reserva creada. Pendiente de pago."
        };

        db.Reservas.Add(reserva);
        await db.SaveChangesAsync(ct);

        foreach (var habitacion in seleccion)
        {
            db.ReservaHabitaciones.Add(new ReservaHabitacion
            {
                ReservaId = reserva.ReservaId,
                HabitacionId = habitacion.HabitacionId,
                ValorNoche = calculo.ValorNocheUnitario
            });
        }

        await db.SaveChangesAsync(ct);

        return new ReservaCreadaDto
        {
            ReservaId = reserva.ReservaId,
            ValorTotal = reserva.ValorTotal
        };
    }

    public async Task<PagoReservaDto?> ObtenerPagoAsync(string usuarioId, int reservaId, CancellationToken ct = default)
    {
        return await (
            from r in db.Reservas
            join s in db.Sitios on r.SitioId equals s.SitioId
            where r.ReservaId == reservaId && r.UsuarioId == usuarioId
            select new PagoReservaDto
            {
                ReservaId = r.ReservaId,
                Sitio = s.Nombre,
                FechaIngreso = r.FechaIngreso,
                FechaSalida = r.FechaSalida,
                NumeroPersonas = r.NumeroPersonas,
                NumeroHabitaciones = r.NumeroHabitaciones,
                ValorTotal = r.ValorTotal,
                EstadoPago = r.EstadoPago,
                MetodoPago = string.IsNullOrWhiteSpace(r.MetodoPago) ? "PSE" : r.MetodoPago,
                UsaPasarelaExterna = paymentService.UsaPasarelaExterna,
                NombrePasarela = paymentService.NombrePasarela,
                ReferenciaPago = r.ReferenciaPago ?? string.Empty,
                ObservacionPago = r.ObservacionPago ?? string.Empty,
                MensajePasarela = paymentService.UsaPasarelaExterna
                    ? "El pago se procesara por una pasarela externa. Se abrira Wompi Sandbox."
                    : "Simulador de pago: esta pantalla registra el pago en estado aprobado sin integracion con una pasarela real."
            }).FirstOrDefaultAsync(ct);
    }

    public async Task<PagoResultadoDto?> ProcesarPagoAsync(string usuarioId, PagoSolicitudDto solicitud, CancellationToken ct = default)
    {
        var reserva = await db.Reservas.FirstOrDefaultAsync(x => x.ReservaId == solicitud.ReservaId && x.UsuarioId == usuarioId, ct);
        if (reserva is null)
        {
            return null;
        }

        var resultado = await paymentService.ProcesarPagoAsync(reserva.ReservaId, reserva.ValorTotal, solicitud, ct);
        AplicarResultadoPago(reserva, resultado);
        await db.SaveChangesAsync(ct);
        return resultado;
    }

    public async Task<PagoResultadoDto?> VerificarPagoUsuarioAsync(string usuarioId, int reservaId, string referenciaExterna, CancellationToken ct = default)
    {
        var reserva = await db.Reservas.FirstOrDefaultAsync(x => x.ReservaId == reservaId && x.UsuarioId == usuarioId, ct);
        if (reserva is null)
        {
            return null;
        }

        return await ConfirmarPagoReservaAsync(reserva, referenciaExterna, ct);
    }

    public async Task<PagoResultadoDto?> ConfirmarPagoExternoAsync(int reservaId, string referenciaExterna, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(referenciaExterna))
        {
            return null;
        }

        var reserva = await db.Reservas.FirstOrDefaultAsync(x => x.ReservaId == reservaId, ct);
        if (reserva is null)
        {
            return null;
        }

        return await ConfirmarPagoReservaAsync(reserva, referenciaExterna, ct);
    }

    private async Task<PagoResultadoDto?> ConfirmarPagoReservaAsync(Reserva reserva, string referenciaExterna, CancellationToken ct)
    {
        PagoResultadoDto? resultado = null;
        for (var intento = 0; intento < 5; intento++)
        {
            resultado = await paymentService.ConsultarEstadoAsync(referenciaExterna, ct);
            if (resultado is null || !string.Equals(resultado.EstadoPago, "Pendiente", StringComparison.OrdinalIgnoreCase))
            {
                break;
            }

            if (intento < 4)
            {
                await Task.Delay(TimeSpan.FromSeconds(2), ct);
            }
        }

        if (resultado is null)
        {
            return null;
        }

        if (!string.IsNullOrWhiteSpace(resultado.ReferenciaRelacionada)
            && !string.IsNullOrWhiteSpace(reserva.ReferenciaPago)
            && !string.Equals(reserva.ReferenciaPago, resultado.ReferenciaRelacionada, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("La transaccion de Wompi no corresponde a la reserva consultada.");
        }

        if (!string.Equals(reserva.EstadoPago, "Anulado", StringComparison.OrdinalIgnoreCase))
        {
            AplicarResultadoPago(reserva, resultado);
            await db.SaveChangesAsync(ct);
        }

        return resultado;
    }

    public async Task ProcesarEventoPagoAsync(string payload, string? checksumHeader, CancellationToken ct = default)
    {
        var resultado = await paymentService.InterpretarEventoAsync(payload, checksumHeader, ct);
        if (resultado is null || string.IsNullOrWhiteSpace(resultado.ReferenciaRelacionada))
        {
            return;
        }

        var reserva = await db.Reservas.FirstOrDefaultAsync(
            x => x.ReferenciaPago == resultado.ReferenciaRelacionada && x.MetodoPago == "WompiSandbox",
            ct);

        if (reserva is null || string.Equals(reserva.EstadoPago, "Anulado", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        AplicarResultadoPago(reserva, resultado);
        await db.SaveChangesAsync(ct);
    }

    public async Task<bool> AnularAsync(string usuarioId, int reservaId, CancellationToken ct = default)
    {
        var reserva = await db.Reservas.FirstOrDefaultAsync(x => x.ReservaId == reservaId && x.UsuarioId == usuarioId, ct);
        if (reserva is null)
        {
            return false;
        }

        reserva.EstadoPago = "Anulado";
        reserva.ObservacionPago = "Reserva anulada por el usuario desde el portal.";
        await db.SaveChangesAsync(ct);
        return true;
    }

    public async Task<IReadOnlyList<MisReservaDto>> ObtenerMisReservasAsync(string usuarioId, CancellationToken ct = default)
    {
        return await (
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
            }).ToListAsync(ct);
    }

    public async Task<ComprobanteReservaDto?> ObtenerComprobanteAsync(string usuarioId, int reservaId, CancellationToken ct = default)
    {
        return await (
            from r in db.Reservas
            join s in db.Sitios on r.SitioId equals s.SitioId
            join u in db.Users on r.UsuarioId equals u.Id
            where r.ReservaId == reservaId && r.UsuarioId == usuarioId
            select new ComprobanteReservaDto
            {
                ReservaId = r.ReservaId,
                Sitio = s.Nombre,
                FechaIngreso = r.FechaIngreso,
                FechaSalida = r.FechaSalida,
                NumeroPersonas = r.NumeroPersonas,
                NumeroHabitaciones = r.NumeroHabitaciones,
                ValorTotal = r.ValorTotal,
                EstadoPago = r.EstadoPago,
                MetodoPago = r.MetodoPago ?? string.Empty,
                ReferenciaPago = r.ReferenciaPago ?? string.Empty,
                ObservacionPago = r.ObservacionPago,
                FechaCreacion = r.FechaCreacion,
                FechaPago = r.FechaPago,
                UsuarioNombre = u.NombreCompleto,
                UsuarioDocumento = u.NumeroDocumento
            }).FirstOrDefaultAsync(ct);
    }

    private async Task<IReadOnlyList<DisponibilidadDto>> ObtenerDisponibilidadFiltradaAsync(ReservaConsultaRequestDto solicitud, CancellationToken ct)
    {
        var esSantaMarta = await db.Sitios
            .AnyAsync(x => x.SitioId == solicitud.SitioId && x.Nombre == "El Rodadero", ct);

        IReadOnlyList<DisponibilidadDto> disponibilidad = solicitud.NumeroPersonas > 0
            ? await reservaQueryService.BuscarDisponiblesPorPersonasAsync(solicitud.FechaIngreso, solicitud.FechaSalida, solicitud.NumeroPersonas, ct)
            : await reservaQueryService.BuscarDisponiblesAsync(solicitud.FechaIngreso, solicitud.FechaSalida, ct);

        disponibilidad = disponibilidad
            .Where(x => x.SitioId == solicitud.SitioId)
            .ToList();

        if (esSantaMarta)
        {
            disponibilidad = disponibilidad
                .Where(x => x.Capacidad >= solicitud.NumeroPersonas)
                .OrderBy(x => x.Capacidad)
                .ToList();

            var tipoDetectado = disponibilidad
                .Select(x => x.TipoAlojamientoId)
                .FirstOrDefault();
            if (tipoDetectado > 0)
            {
                solicitud.TipoAlojamientoId = tipoDetectado;
            }
        }
        else
        {
            disponibilidad = disponibilidad
                .Where(x => x.TipoAlojamientoId == solicitud.TipoAlojamientoId)
                .ToList();
        }

        return disponibilidad;
    }

    private async Task<int> ObtenerTipoAlojamientoSincronizadoAsync(int tipoAlojamientoIdActual, IReadOnlyList<int> habitacionesSeleccionadasIds, CancellationToken ct)
    {
        if (habitacionesSeleccionadasIds.Count == 0)
        {
            return tipoAlojamientoIdActual;
        }

        var habitacionId = habitacionesSeleccionadasIds[0];
        var tipoAlojamientoId = await db.Habitaciones
            .Where(x => x.HabitacionId == habitacionId)
            .Select(x => x.TipoAlojamientoId)
            .FirstOrDefaultAsync(ct);

        return tipoAlojamientoId > 0 ? tipoAlojamientoId : tipoAlojamientoIdActual;
    }

    private static void AplicarResultadoPago(Reserva reserva, PagoResultadoDto resultado)
    {
        reserva.EstadoPago = resultado.EstadoPago;
        reserva.MetodoPago = resultado.MetodoPago;
        reserva.ReferenciaPago = !string.IsNullOrWhiteSpace(resultado.ReferenciaRelacionada)
            ? resultado.ReferenciaRelacionada
            : resultado.ReferenciaPago;
        reserva.FechaPago = resultado.FechaProcesoUtc;
        reserva.ObservacionPago = resultado.ObservacionPago;
    }
}
