using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Reservas.Application.Contracts;
using Reservas.Application.Models;
using System.Data;

namespace Reservas.Infrastructure.Services;

public class ReservaQueryService(IConfiguration configuration) : IReservaQueryService
{
    private readonly string _connectionString = configuration.GetConnectionString("DefaultConnection")
        ?? throw new InvalidOperationException("Connection string DefaultConnection no configurada.");

    public async Task<IReadOnlyList<DisponibilidadDto>> BuscarDisponiblesAsync(DateOnly ingreso, DateOnly salida, CancellationToken ct = default)
    {
        using var cn = new SqlConnection(_connectionString);
        using var cmd = new SqlCommand("dbo.sp_HabitacionesDisponibles", cn) { CommandType = CommandType.StoredProcedure };
        cmd.Parameters.AddWithValue("@FechaIngreso", ingreso.ToDateTime(TimeOnly.MinValue));
        cmd.Parameters.AddWithValue("@FechaSalida", salida.ToDateTime(TimeOnly.MinValue));
        await cn.OpenAsync(ct);
        using var rd = await cmd.ExecuteReaderAsync(ct);
        var result = new List<DisponibilidadDto>();
        while (await rd.ReadAsync(ct))
        {
            result.Add(new DisponibilidadDto
            {
                HabitacionId = rd.GetInt32(rd.GetOrdinal("HabitacionId")),
                SitioId = rd.GetInt32(rd.GetOrdinal("SitioId")),
                TipoAlojamientoId = rd.GetInt32(rd.GetOrdinal("TipoAlojamientoId")),
                Sitio = rd.GetString(rd.GetOrdinal("Sitio")),
                TipoAlojamiento = rd.GetString(rd.GetOrdinal("TipoAlojamiento")),
                CodigoHabitacion = rd.GetString(rd.GetOrdinal("Codigo")),
                Capacidad = rd.GetInt32(rd.GetOrdinal("Capacidad"))
            });
        }
        return result;
    }

    public async Task<IReadOnlyList<DisponibilidadDto>> BuscarDisponiblesPorPersonasAsync(DateOnly ingreso, DateOnly salida, int personas, CancellationToken ct = default)
    {
        using var cn = new SqlConnection(_connectionString);
        using var cmd = new SqlCommand("dbo.sp_HabitacionesDisponiblesPorPersonas", cn) { CommandType = CommandType.StoredProcedure };
        cmd.Parameters.AddWithValue("@FechaIngreso", ingreso.ToDateTime(TimeOnly.MinValue));
        cmd.Parameters.AddWithValue("@FechaSalida", salida.ToDateTime(TimeOnly.MinValue));
        cmd.Parameters.AddWithValue("@NumeroPersonas", personas);
        await cn.OpenAsync(ct);
        using var rd = await cmd.ExecuteReaderAsync(ct);
        var result = new List<DisponibilidadDto>();
        while (await rd.ReadAsync(ct))
        {
            result.Add(new DisponibilidadDto
            {
                HabitacionId = rd.GetInt32(rd.GetOrdinal("HabitacionId")),
                SitioId = rd.GetInt32(rd.GetOrdinal("SitioId")),
                TipoAlojamientoId = rd.GetInt32(rd.GetOrdinal("TipoAlojamientoId")),
                Sitio = rd.GetString(rd.GetOrdinal("Sitio")),
                TipoAlojamiento = rd.GetString(rd.GetOrdinal("TipoAlojamiento")),
                CodigoHabitacion = rd.GetString(rd.GetOrdinal("Codigo")),
                Capacidad = rd.GetInt32(rd.GetOrdinal("Capacidad"))
            });
        }
        return result;
    }

    public async Task<IReadOnlyList<TarifaConsultaDto>> ConsultarTarifasAsync(int sitioId, int temporadaId, int personas, int tipoAlojamientoId, CancellationToken ct = default)
    {
        using var cn = new SqlConnection(_connectionString);
        using var cmd = new SqlCommand("dbo.sp_ConsultarTarifas", cn) { CommandType = CommandType.StoredProcedure };
        cmd.Parameters.AddWithValue("@SitioId", sitioId);
        cmd.Parameters.AddWithValue("@TemporadaId", temporadaId);
        cmd.Parameters.AddWithValue("@NumeroPersonas", personas);
        cmd.Parameters.AddWithValue("@TipoAlojamientoId", tipoAlojamientoId);
        await cn.OpenAsync(ct);
        using var rd = await cmd.ExecuteReaderAsync(ct);
        var result = new List<TarifaConsultaDto>();
        while (await rd.ReadAsync(ct))
        {
            result.Add(new TarifaConsultaDto
            {
                TarifaId = rd.GetInt32(rd.GetOrdinal("TarifaId")),
                Sitio = rd.GetString(rd.GetOrdinal("Sitio")),
                Temporada = rd.GetString(rd.GetOrdinal("Temporada")),
                TipoAlojamiento = rd.GetString(rd.GetOrdinal("TipoAlojamiento")),
                ValorNoche = rd.GetDecimal(rd.GetOrdinal("ValorNoche"))
            });
        }
        return result;
    }

    public async Task<CalculoTarifaDto?> CalcularTarifaAsync(int sitioId, int temporadaId, int personas, int tipoAlojamientoId, int habitaciones, DateOnly ingreso, DateOnly salida, bool incluyeLavanderia = false, int acompanantesVisitaDia = 0, CancellationToken ct = default)
    {
        using var cn = new SqlConnection(_connectionString);
        using var cmd = new SqlCommand("dbo.sp_CalcularTarifaReserva", cn) { CommandType = CommandType.StoredProcedure };
        cmd.Parameters.AddWithValue("@SitioId", sitioId);
        cmd.Parameters.AddWithValue("@TemporadaId", temporadaId);
        cmd.Parameters.AddWithValue("@NumeroPersonas", personas);
        cmd.Parameters.AddWithValue("@TipoAlojamientoId", tipoAlojamientoId);
        cmd.Parameters.AddWithValue("@NumeroHabitaciones", habitaciones);
        cmd.Parameters.AddWithValue("@FechaIngreso", ingreso.ToDateTime(TimeOnly.MinValue));
        cmd.Parameters.AddWithValue("@FechaSalida", salida.ToDateTime(TimeOnly.MinValue));
        cmd.Parameters.AddWithValue("@IncluyeLavanderia", incluyeLavanderia);
        cmd.Parameters.AddWithValue("@AcompanantesVisitaDia", acompanantesVisitaDia);
        await cn.OpenAsync(ct);
        using var rd = await cmd.ExecuteReaderAsync(ct);
        if (!await rd.ReadAsync(ct)) return null;

        return new CalculoTarifaDto
        {
            Noches = rd.GetInt32(rd.GetOrdinal("Noches")),
            ValorNocheUnitario = rd.GetDecimal(rd.GetOrdinal("ValorNocheUnitario")),
            AplicaTarifaEspecial = rd.GetBoolean(rd.GetOrdinal("AplicaTarifaEspecial")),
            PersonasIncluidas = rd.GetInt32(rd.GetOrdinal("PersonasIncluidas")),
            PersonasAdicionales = rd.GetInt32(rd.GetOrdinal("PersonasAdicionales")),
            SubtotalPersonasAdicionales = rd.GetDecimal(rd.GetOrdinal("SubtotalPersonasAdicionales")),
            SubtotalLavanderia = rd.GetDecimal(rd.GetOrdinal("SubtotalLavanderia")),
            SubtotalVisitaDia = rd.GetDecimal(rd.GetOrdinal("SubtotalVisitaDia")),
            ValorTotal = rd.GetDecimal(rd.GetOrdinal("ValorTotal"))
        };
    }
}
