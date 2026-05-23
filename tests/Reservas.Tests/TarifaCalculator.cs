using System;
using System.Collections.Generic;

namespace Reservas.Tests;

public enum DestinoReserva
{
    SantaMartaRodadero,
    MedellinSuramericana,
    SedeRecreativa
}

public enum TipoAlojamientoReserva
{
    Apartamento301_401,
    Apartamento202,
    Sede1Habitacion,
    Sede2Habitaciones,
    HabitacionMedellin
}

public sealed class TarifaInput
{
    public DestinoReserva Destino { get; init; }
    public TipoAlojamientoReserva Tipo { get; init; }
    public int Personas { get; init; }
    public int Habitaciones { get; init; } = 1;
    public DateOnly FechaIngreso { get; init; }
    public DateOnly FechaSalida { get; init; }
    public bool EsAltaTemporada { get; init; }
    public bool IncluyeLavanderia { get; init; }
    public int AcompanantesVisitaDia { get; init; }
    public HashSet<DateOnly> FechasNoEspecial { get; init; } = [];
}

public static class TarifaCalculator
{
    public static decimal Calcular(TarifaInput input)
    {
        if (input.FechaSalida <= input.FechaIngreso)
            throw new InvalidOperationException("Rango de fechas inválido");

        if (input.AcompanantesVisitaDia < 0 || input.AcompanantesVisitaDia > 10)
            throw new InvalidOperationException("Acompañantes fuera de rango");

        var noches = input.FechaSalida.DayNumber - input.FechaIngreso.DayNumber;

        var total = input.Destino switch
        {
            DestinoReserva.SantaMartaRodadero => CalcularSantaMarta(input, noches),
            DestinoReserva.MedellinSuramericana => CalcularMedellin(input),
            DestinoReserva.SedeRecreativa => CalcularSede(input, noches),
            _ => throw new NotSupportedException()
        };

        return total + CalcularVisitaDia(input.AcompanantesVisitaDia);
    }

    private static decimal CalcularSantaMarta(TarifaInput input, int noches)
    {
        if (input.Tipo == TipoAlojamientoReserva.Apartamento301_401)
        {
            if (input.Personas < 1 || input.Personas > 6)
                throw new InvalidOperationException("No disponible para la capacidad solicitada");

            var tarifa = input.EsAltaTemporada ? 124_000m : 89_000m;
            var lavanderia = input.IncluyeLavanderia ? 18_000m : 0m;
            return tarifa * noches + lavanderia;
        }

        if (input.Tipo == TipoAlojamientoReserva.Apartamento202)
        {
            if (input.Personas < 1 || input.Personas > 8)
                throw new InvalidOperationException("No disponible para la capacidad solicitada");

            var tarifa = input.EsAltaTemporada ? 143_000m : 103_000m;
            var lavanderia = input.IncluyeLavanderia ? 18_000m : 0m;
            return tarifa * noches + lavanderia;
        }

        throw new InvalidOperationException("Tipo no válido para Santa Marta");
    }

    private static decimal CalcularMedellin(TarifaInput input)
    {
        if (input.Habitaciones <= 0)
            throw new InvalidOperationException("Habitaciones inválidas");

        if (input.Personas < 1 || input.Personas > input.Habitaciones * 2)
            throw new InvalidOperationException("Capacidad no disponible");

        var dobles = Math.Max(0, input.Personas - input.Habitaciones);
        var sencillas = input.Habitaciones - dobles;

        return (sencillas * 63_000m) + (dobles * 75_000m);
    }

    private static decimal CalcularSede(TarifaInput input, int noches)
    {
        if (input.Habitaciones <= 0)
            throw new InvalidOperationException("Habitaciones inválidas");

        if (input.Personas < 1)
            throw new InvalidOperationException("Personas inválidas");

        decimal total = 0m;
        for (var i = 0; i < noches; i++)
        {
            var dia = input.FechaIngreso.AddDays(i);
            var especial = EsTarifaEspecial(dia, input.EsAltaTemporada, input.FechasNoEspecial);

            var baseTarifa = input.Tipo == TipoAlojamientoReserva.Sede1Habitacion
                ? (especial ? 27_000m : 70_000m)
                : (especial ? 37_000m : 90_000m);

            var adicional = Math.Max(0, input.Personas - 4) * (especial ? 11_000m : 16_000m);
            total += baseTarifa + adicional;
        }

        return total;
    }

    private static bool EsTarifaEspecial(DateOnly fecha, bool esAlta, HashSet<DateOnly> noEspecial)
    {
        if (esAlta || noEspecial.Contains(fecha))
            return false;

        return fecha.DayOfWeek is DayOfWeek.Monday or DayOfWeek.Tuesday or DayOfWeek.Wednesday or DayOfWeek.Thursday;
    }

    private static decimal CalcularVisitaDia(int acompanantes)
    {
        if (acompanantes <= 4) return 0m;
        return (acompanantes - 4) * 5_500m;
    }
}
