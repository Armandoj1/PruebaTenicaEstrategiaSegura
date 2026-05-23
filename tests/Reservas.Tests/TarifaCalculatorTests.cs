using System;
using System.Collections.Generic;
using Xunit;

namespace Reservas.Tests;

public class TarifaCalculatorTests
{
    [Fact]
    public void SantaMarta_Ap301_Baja_1Persona_89000() =>
        Assert.Equal(89_000m, TarifaCalculator.Calcular(BaseSantaMarta(1, TipoAlojamientoReserva.Apartamento301_401, false)));

    [Fact]
    public void SantaMarta_Ap301_Baja_6Personas_89000() =>
        Assert.Equal(89_000m, TarifaCalculator.Calcular(BaseSantaMarta(6, TipoAlojamientoReserva.Apartamento301_401, false)));

    [Fact]
    public void SantaMarta_Ap202_Alta_1Persona_143000() =>
        Assert.Equal(143_000m, TarifaCalculator.Calcular(BaseSantaMarta(1, TipoAlojamientoReserva.Apartamento202, true)));

    [Fact]
    public void SantaMarta_Ap202_Alta_8Personas_143000() =>
        Assert.Equal(143_000m, TarifaCalculator.Calcular(BaseSantaMarta(8, TipoAlojamientoReserva.Apartamento202, true)));

    [Fact]
    public void SantaMarta_Ap301_Baja_ConLavanderia_107000() =>
        Assert.Equal(107_000m, TarifaCalculator.Calcular(BaseSantaMarta(1, TipoAlojamientoReserva.Apartamento301_401, false, true)));

    [Fact]
    public void SantaMarta_Ap301_7Personas_Error() =>
        Assert.Throws<InvalidOperationException>(() => TarifaCalculator.Calcular(BaseSantaMarta(7, TipoAlojamientoReserva.Apartamento301_401, false)));

    [Fact]
    public void Medellin_1Persona_1Hab_63000() =>
        Assert.Equal(63_000m, TarifaCalculator.Calcular(BaseMedellin(1, 1)));

    [Fact]
    public void Medellin_2Personas_1Hab_75000() =>
        Assert.Equal(75_000m, TarifaCalculator.Calcular(BaseMedellin(2, 1)));

    [Fact]
    public void Medellin_2Habs_1pPorHab_126000() =>
        Assert.Equal(126_000m, TarifaCalculator.Calcular(BaseMedellin(2, 2)));

    [Fact]
    public void Medellin_2Habs_2pPorHab_150000() =>
        Assert.Equal(150_000m, TarifaCalculator.Calcular(BaseMedellin(4, 2)));

    [Fact]
    public void Sede_Normal_1Hab_4P_70000() =>
        Assert.Equal(70_000m, TarifaCalculator.Calcular(BaseSede(4, TipoAlojamientoReserva.Sede1Habitacion, new DateOnly(2026, 5, 16), new DateOnly(2026, 5, 17))));

    [Fact]
    public void Sede_Normal_1Hab_5P_86000() =>
        Assert.Equal(86_000m, TarifaCalculator.Calcular(BaseSede(5, TipoAlojamientoReserva.Sede1Habitacion, new DateOnly(2026, 5, 16), new DateOnly(2026, 5, 17))));

    [Fact]
    public void Sede_Normal_1Hab_6P_102000() =>
        Assert.Equal(102_000m, TarifaCalculator.Calcular(BaseSede(6, TipoAlojamientoReserva.Sede1Habitacion, new DateOnly(2026, 5, 16), new DateOnly(2026, 5, 17))));

    [Fact]
    public void Sede_Normal_2Hab_4P_90000() =>
        Assert.Equal(90_000m, TarifaCalculator.Calcular(BaseSede(4, TipoAlojamientoReserva.Sede2Habitaciones, new DateOnly(2026, 5, 16), new DateOnly(2026, 5, 17))));

    [Fact]
    public void Sede_Normal_2Hab_5P_106000() =>
        Assert.Equal(106_000m, TarifaCalculator.Calcular(BaseSede(5, TipoAlojamientoReserva.Sede2Habitaciones, new DateOnly(2026, 5, 16), new DateOnly(2026, 5, 17))));

    [Fact]
    public void Sede_Normal_2Hab_8P_154000() =>
        Assert.Equal(154_000m, TarifaCalculator.Calcular(BaseSede(8, TipoAlojamientoReserva.Sede2Habitaciones, new DateOnly(2026, 5, 16), new DateOnly(2026, 5, 17))));

    [Fact]
    public void Sede_Especial_1Hab_4P_Martes_27000() =>
        Assert.Equal(27_000m, TarifaCalculator.Calcular(BaseSede(4, TipoAlojamientoReserva.Sede1Habitacion, new DateOnly(2026, 5, 19), new DateOnly(2026, 5, 20))));

    [Fact]
    public void Sede_Especial_1Hab_5P_Martes_38000() =>
        Assert.Equal(38_000m, TarifaCalculator.Calcular(BaseSede(5, TipoAlojamientoReserva.Sede1Habitacion, new DateOnly(2026, 5, 19), new DateOnly(2026, 5, 20))));

    [Fact]
    public void Sede_Especial_2Hab_4P_Miercoles_37000() =>
        Assert.Equal(37_000m, TarifaCalculator.Calcular(BaseSede(4, TipoAlojamientoReserva.Sede2Habitaciones, new DateOnly(2026, 5, 20), new DateOnly(2026, 5, 21))));

    [Fact]
    public void Sede_Especial_2Hab_6P_Miercoles_59000() =>
        Assert.Equal(59_000m, TarifaCalculator.Calcular(BaseSede(6, TipoAlojamientoReserva.Sede2Habitaciones, new DateOnly(2026, 5, 20), new DateOnly(2026, 5, 21))));

    [Fact]
    public void Sede_LunesFestivo_AnulaEspecial_90000() =>
        Assert.Equal(90_000m, TarifaCalculator.Calcular(BaseSede(4, TipoAlojamientoReserva.Sede2Habitaciones, new DateOnly(2026, 5, 18), new DateOnly(2026, 5, 19), [new DateOnly(2026, 5, 18)])));

    [Fact]
    public void Sede_JuevesSemanaEscolar_AnulaEspecial_90000() =>
        Assert.Equal(90_000m, TarifaCalculator.Calcular(BaseSede(4, TipoAlojamientoReserva.Sede2Habitaciones, new DateOnly(2026, 3, 26), new DateOnly(2026, 3, 27), [new DateOnly(2026, 3, 26)])));

    [Fact]
    public void Sede_Multinoches_202000() =>
        Assert.Equal(202_000m, TarifaCalculator.Calcular(BaseSede(5, TipoAlojamientoReserva.Sede2Habitaciones, new DateOnly(2026, 5, 20), new DateOnly(2026, 5, 23))));

    [Theory]
    [InlineData(0, 0)]
    [InlineData(4, 0)]
    [InlineData(5, 5500)]
    [InlineData(6, 11000)]
    [InlineData(10, 33000)]
    public void VisitaDia_Calculo(int acompanantes, decimal esperado)
    {
        var input = BaseSede(4, TipoAlojamientoReserva.Sede1Habitacion, new DateOnly(2026, 5, 16), new DateOnly(2026, 5, 17), acompanantesVisitaDia: acompanantes);
        var total = TarifaCalculator.Calcular(input);
        Assert.Equal(70_000m + esperado, total);
    }

    [Fact]
    public void VisitaDia_11_Error()
    {
        var input = BaseSede(4, TipoAlojamientoReserva.Sede1Habitacion, new DateOnly(2026, 5, 16), new DateOnly(2026, 5, 17), acompanantesVisitaDia: 11);
        Assert.Throws<InvalidOperationException>(() => TarifaCalculator.Calcular(input));
    }

    private static TarifaInput BaseSantaMarta(int personas, TipoAlojamientoReserva tipo, bool alta, bool lavanderia = false) => new()
    {
        Destino = DestinoReserva.SantaMartaRodadero,
        Tipo = tipo,
        Personas = personas,
        Habitaciones = 1,
        FechaIngreso = new DateOnly(2026, 5, 20),
        FechaSalida = new DateOnly(2026, 5, 21),
        EsAltaTemporada = alta,
        IncluyeLavanderia = lavanderia
    };

    private static TarifaInput BaseMedellin(int personas, int habs) => new()
    {
        Destino = DestinoReserva.MedellinSuramericana,
        Tipo = TipoAlojamientoReserva.HabitacionMedellin,
        Personas = personas,
        Habitaciones = habs,
        FechaIngreso = new DateOnly(2026, 5, 20),
        FechaSalida = new DateOnly(2026, 5, 21)
    };

    private static TarifaInput BaseSede(int personas, TipoAlojamientoReserva tipo, DateOnly ingreso, DateOnly salida, HashSet<DateOnly>? noEspecial = null, int acompanantesVisitaDia = 0) => new()
    {
        Destino = DestinoReserva.SedeRecreativa,
        Tipo = tipo,
        Personas = personas,
        Habitaciones = tipo == TipoAlojamientoReserva.Sede2Habitaciones ? 2 : 1,
        FechaIngreso = ingreso,
        FechaSalida = salida,
        FechasNoEspecial = noEspecial ?? [],
        AcompanantesVisitaDia = acompanantesVisitaDia
    };
}
