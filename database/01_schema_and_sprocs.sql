IF DB_ID('ReservasPruebaTecnicaDB') IS NULL
    CREATE DATABASE ReservasPruebaTecnicaDB;
GO
USE ReservasPruebaTecnicaDB;
GO

/* Limpieza para reinstalar */
IF OBJECT_ID('dbo.sp_CalcularTarifaReserva', 'P') IS NOT NULL DROP PROCEDURE dbo.sp_CalcularTarifaReserva;
IF OBJECT_ID('dbo.sp_ConsultarTarifas', 'P') IS NOT NULL DROP PROCEDURE dbo.sp_ConsultarTarifas;
IF OBJECT_ID('dbo.sp_HabitacionesDisponiblesPorPersonas', 'P') IS NOT NULL DROP PROCEDURE dbo.sp_HabitacionesDisponiblesPorPersonas;
IF OBJECT_ID('dbo.sp_HabitacionesDisponibles', 'P') IS NOT NULL DROP PROCEDURE dbo.sp_HabitacionesDisponibles;
GO

IF OBJECT_ID('dbo.ReservaHabitaciones', 'U') IS NOT NULL DROP TABLE dbo.ReservaHabitaciones;
IF OBJECT_ID('dbo.Reservas', 'U') IS NOT NULL DROP TABLE dbo.Reservas;
IF OBJECT_ID('dbo.TarifaReglas', 'U') IS NOT NULL DROP TABLE dbo.TarifaReglas;
IF OBJECT_ID('dbo.FechasNoEspecial', 'U') IS NOT NULL DROP TABLE dbo.FechasNoEspecial;
IF OBJECT_ID('dbo.Tarifas', 'U') IS NOT NULL DROP TABLE dbo.Tarifas;
IF OBJECT_ID('dbo.Habitaciones', 'U') IS NOT NULL DROP TABLE dbo.Habitaciones;
IF OBJECT_ID('dbo.TiposAlojamiento', 'U') IS NOT NULL DROP TABLE dbo.TiposAlojamiento;
IF OBJECT_ID('dbo.Temporadas', 'U') IS NOT NULL DROP TABLE dbo.Temporadas;
IF OBJECT_ID('dbo.Sitios', 'U') IS NOT NULL DROP TABLE dbo.Sitios;
GO

CREATE TABLE Sitios(
    SitioId INT IDENTITY PRIMARY KEY,
    Nombre NVARCHAR(120) NOT NULL,
    Ciudad NVARCHAR(120) NOT NULL,
    TipoSitio NVARCHAR(30) NOT NULL, -- SedeRecreativa / Apartamento
    CapacidadMaximaTotal INT NULL,
    Activo BIT NOT NULL DEFAULT 1
);

CREATE TABLE Temporadas(
    TemporadaId INT IDENTITY PRIMARY KEY,
    Nombre NVARCHAR(80) NOT NULL UNIQUE,
    FechaInicio DATE NOT NULL,
    FechaFin DATE NOT NULL,
    Multiplicador DECIMAL(10,2) NOT NULL DEFAULT 1
);

CREATE TABLE TiposAlojamiento(
    TipoAlojamientoId INT IDENTITY PRIMARY KEY,
    Nombre NVARCHAR(120) NOT NULL,
    CapacidadMaxima INT NOT NULL,
    HabitacionesInternas INT NOT NULL DEFAULT 1,
    Activo BIT NOT NULL DEFAULT 1
);

CREATE TABLE Habitaciones(
    HabitacionId INT IDENTITY PRIMARY KEY,
    SitioId INT NOT NULL,
    TipoAlojamientoId INT NOT NULL,
    Codigo NVARCHAR(30) NOT NULL UNIQUE,
    NombreUnidad NVARCHAR(120) NULL,
    Capacidad INT NOT NULL,
    Descripcion NVARCHAR(1000) NULL,
    Activo BIT NOT NULL DEFAULT 1,
    CONSTRAINT FK_Habitaciones_Sitios FOREIGN KEY (SitioId) REFERENCES Sitios(SitioId),
    CONSTRAINT FK_Habitaciones_Tipos FOREIGN KEY (TipoAlojamientoId) REFERENCES TiposAlojamiento(TipoAlojamientoId)
);

CREATE TABLE Tarifas(
    TarifaId INT IDENTITY PRIMARY KEY,
    SitioId INT NOT NULL,
    TemporadaId INT NOT NULL,
    TipoAlojamientoId INT NOT NULL,
    PersonasMin INT NOT NULL,
    PersonasMax INT NOT NULL,
    ValorNoche DECIMAL(18,2) NOT NULL,
    EsTarifaEspecial BIT NOT NULL DEFAULT 0,
    CONSTRAINT FK_Tarifas_Sitios FOREIGN KEY (SitioId) REFERENCES Sitios(SitioId),
    CONSTRAINT FK_Tarifas_Temporadas FOREIGN KEY (TemporadaId) REFERENCES Temporadas(TemporadaId),
    CONSTRAINT FK_Tarifas_Tipos FOREIGN KEY (TipoAlojamientoId) REFERENCES TiposAlojamiento(TipoAlojamientoId)
);

CREATE TABLE FechasNoEspecial(
    Fecha DATE PRIMARY KEY,
    Tipo NVARCHAR(50) NOT NULL -- Festivo / SemanaEscolar
);

CREATE TABLE TarifaReglas(
    TarifaReglaId INT IDENTITY PRIMARY KEY,
    SitioId INT NOT NULL,
    TipoAlojamientoId INT NULL,
    PersonasBasePorUnidad INT NOT NULL DEFAULT 4,
    ValorPersonaAdicionalBase DECIMAL(18,2) NOT NULL DEFAULT 0,
    ValorPersonaAdicionalEspecial DECIMAL(18,2) NOT NULL DEFAULT 0,
    ValorLavanderia DECIMAL(18,2) NOT NULL DEFAULT 0,
    MaxAcompanantesVisitaDia INT NOT NULL DEFAULT 10,
    PrecioAcompananteVisitaDia DECIMAL(18,2) NOT NULL DEFAULT 0,
    AplicaTarifaEspecial BIT NOT NULL DEFAULT 0,
    CONSTRAINT FK_TarifaReglas_Sitios FOREIGN KEY (SitioId) REFERENCES Sitios(SitioId),
    CONSTRAINT FK_TarifaReglas_Tipos FOREIGN KEY (TipoAlojamientoId) REFERENCES TiposAlojamiento(TipoAlojamientoId)
);

CREATE TABLE Reservas(
    ReservaId INT IDENTITY PRIMARY KEY,
    UsuarioId NVARCHAR(450) NOT NULL,
    SitioId INT NOT NULL,
    FechaIngreso DATE NOT NULL,
    FechaSalida DATE NOT NULL,
    NumeroPersonas INT NOT NULL,
    NumeroHabitaciones INT NOT NULL,
    ValorTotal DECIMAL(18,2) NOT NULL,
    EstadoPago NVARCHAR(30) NOT NULL DEFAULT 'Pendiente',
    MetodoPago NVARCHAR(50) NULL,
    ReferenciaPago NVARCHAR(80) NULL,
    ObservacionPago NVARCHAR(300) NULL,
    FechaPago DATETIME2 NULL,
    FechaCreacion DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    CONSTRAINT FK_Reservas_Sitios FOREIGN KEY (SitioId) REFERENCES Sitios(SitioId)
);

CREATE TABLE ReservaHabitaciones(
    ReservaHabitacionId INT IDENTITY PRIMARY KEY,
    ReservaId INT NOT NULL,
    HabitacionId INT NOT NULL,
    ValorNoche DECIMAL(18,2) NOT NULL,
    CONSTRAINT FK_ReservaHabitaciones_Reservas FOREIGN KEY (ReservaId) REFERENCES Reservas(ReservaId),
    CONSTRAINT FK_ReservaHabitaciones_Habitaciones FOREIGN KEY (HabitacionId) REFERENCES Habitaciones(HabitacionId)
);
GO

/* ==========================
   Procedimientos almacenados
   ========================== */
CREATE OR ALTER PROCEDURE dbo.sp_HabitacionesDisponibles
    @FechaIngreso DATE,
    @FechaSalida DATE
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @VigenciaPendienteMinutos INT = 15;

    IF @FechaIngreso IS NULL OR @FechaSalida IS NULL OR @FechaSalida <= @FechaIngreso
    BEGIN
        RAISERROR('Rango de fechas inválido.', 16, 1);
        RETURN;
    END

    SELECT h.HabitacionId,
           h.SitioId,
           h.TipoAlojamientoId,
           s.Nombre AS Sitio,
           t.Nombre AS TipoAlojamiento,
           h.Codigo,
           h.Capacidad
    FROM Habitaciones h
    INNER JOIN Sitios s ON s.SitioId = h.SitioId
    INNER JOIN TiposAlojamiento t ON t.TipoAlojamientoId = h.TipoAlojamientoId
    WHERE h.Activo = 1
      AND s.Activo = 1
      AND NOT EXISTS (
        SELECT 1
        FROM Reservas r
        INNER JOIN ReservaHabitaciones rh ON rh.ReservaId = r.ReservaId
        WHERE rh.HabitacionId = h.HabitacionId
          AND (
                r.EstadoPago = 'Pagado'
                OR (
                    r.EstadoPago = 'Pendiente'
                    AND r.FechaCreacion >= DATEADD(MINUTE, -@VigenciaPendienteMinutos, SYSUTCDATETIME())
                )
              )
          AND @FechaIngreso < r.FechaSalida
          AND @FechaSalida > r.FechaIngreso
      )
    ORDER BY s.Nombre, h.Codigo;
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_HabitacionesDisponiblesPorPersonas
    @FechaIngreso DATE,
    @FechaSalida DATE,
    @NumeroPersonas INT
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @VigenciaPendienteMinutos INT = 15;

    IF @NumeroPersonas <= 0
    BEGIN
        RAISERROR('El número de personas debe ser mayor a cero.', 16, 1);
        RETURN;
    END

    IF @FechaIngreso IS NULL OR @FechaSalida IS NULL OR @FechaSalida <= @FechaIngreso
    BEGIN
        RAISERROR('Rango de fechas inválido.', 16, 1);
        RETURN;
    END

    SELECT h.HabitacionId,
           h.SitioId,
           h.TipoAlojamientoId,
           s.Nombre AS Sitio,
           t.Nombre AS TipoAlojamiento,
           h.Codigo,
           h.Capacidad
    FROM Habitaciones h
    INNER JOIN Sitios s ON s.SitioId = h.SitioId
    INNER JOIN TiposAlojamiento t ON t.TipoAlojamientoId = h.TipoAlojamientoId
    WHERE h.Activo = 1
      AND s.Activo = 1
      AND h.Capacidad >= @NumeroPersonas
      AND NOT EXISTS (
        SELECT 1
        FROM Reservas r
        INNER JOIN ReservaHabitaciones rh ON rh.ReservaId = r.ReservaId
        WHERE rh.HabitacionId = h.HabitacionId
          AND (
                r.EstadoPago = 'Pagado'
                OR (
                    r.EstadoPago = 'Pendiente'
                    AND r.FechaCreacion >= DATEADD(MINUTE, -@VigenciaPendienteMinutos, SYSUTCDATETIME())
                )
              )
          AND @FechaIngreso < r.FechaSalida
          AND @FechaSalida > r.FechaIngreso
      )
    ORDER BY s.Nombre, h.Codigo;
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_ConsultarTarifas
    @SitioId INT,
    @TemporadaId INT,
    @NumeroPersonas INT,
    @TipoAlojamientoId INT
AS
BEGIN
    SET NOCOUNT ON;

    SELECT tr.TarifaId,
           s.Nombre AS Sitio,
           tp.Nombre AS Temporada,
           ta.Nombre AS TipoAlojamiento,
           tr.ValorNoche,
           tr.EsTarifaEspecial
    FROM Tarifas tr
    INNER JOIN Sitios s ON s.SitioId = tr.SitioId
    INNER JOIN Temporadas tp ON tp.TemporadaId = tr.TemporadaId
    INNER JOIN TiposAlojamiento ta ON ta.TipoAlojamientoId = tr.TipoAlojamientoId
    WHERE tr.SitioId = @SitioId
      AND tr.TemporadaId = @TemporadaId
      AND tr.TipoAlojamientoId = @TipoAlojamientoId
      AND @NumeroPersonas BETWEEN tr.PersonasMin AND tr.PersonasMax
    ORDER BY tr.EsTarifaEspecial;
END;
GO

CREATE OR ALTER PROCEDURE dbo.sp_CalcularTarifaReserva
    @SitioId INT,
    @TemporadaId INT,
    @NumeroPersonas INT,
    @TipoAlojamientoId INT,
    @NumeroHabitaciones INT,
    @FechaIngreso DATE,
    @FechaSalida DATE,
    @IncluyeLavanderia BIT = 0,
    @AcompanantesVisitaDia INT = 0
AS
BEGIN
    SET NOCOUNT ON;

    IF @NumeroPersonas <= 0 OR @NumeroHabitaciones <= 0
    BEGIN
        RAISERROR('Personas y habitaciones deben ser mayores a cero.', 16, 1);
        RETURN;
    END

    IF @FechaIngreso IS NULL OR @FechaSalida IS NULL OR @FechaSalida <= @FechaIngreso
    BEGIN
        RAISERROR('Rango de fechas inválido.', 16, 1);
        RETURN;
    END

    DECLARE @Noches INT = DATEDIFF(DAY, @FechaIngreso, @FechaSalida);

    DECLARE @AplicaEspecial BIT = 0;
    DECLARE @TipoSitio NVARCHAR(30);
    SELECT @TipoSitio = TipoSitio FROM Sitios WHERE SitioId = @SitioId;

    DECLARE @TemporadaNombre NVARCHAR(80);
    SELECT @TemporadaNombre = Nombre FROM Temporadas WHERE TemporadaId = @TemporadaId;

    IF @TipoSitio = 'SedeRecreativa' AND @TemporadaNombre <> 'Alta'
    BEGIN
        ;WITH Dias AS (
            SELECT @FechaIngreso AS Dia
            UNION ALL
            SELECT DATEADD(DAY, 1, Dia)
            FROM Dias
            WHERE DATEADD(DAY, 1, Dia) < @FechaSalida
        ),
        DiasEvaluados AS (
            SELECT
                d.Dia,
                CASE WHEN DATEPART(WEEKDAY, d.Dia) IN (2,3,4,5) THEN 1 ELSE 0 END AS EsLunesAJueves,
                CASE WHEN f.Fecha IS NULL THEN 0 ELSE 1 END AS EsNoEspecial
            FROM Dias d
            LEFT JOIN FechasNoEspecial f ON f.Fecha = d.Dia
        )
        SELECT @AplicaEspecial = CASE
            WHEN COUNT(1) = 0 THEN 0
            WHEN SUM(EsLunesAJueves) = COUNT(1)
                 AND SUM(EsNoEspecial) = 0
            THEN 1 ELSE 0 END
        FROM DiasEvaluados
        OPTION (MAXRECURSION 366);
    END

    DECLARE @ValorNoche DECIMAL(18,2);
    SELECT TOP 1 @ValorNoche = tr.ValorNoche
    FROM Tarifas tr
    WHERE tr.SitioId = @SitioId
      AND tr.TemporadaId = @TemporadaId
      AND tr.TipoAlojamientoId = @TipoAlojamientoId
      AND @NumeroPersonas BETWEEN tr.PersonasMin AND tr.PersonasMax
      AND tr.EsTarifaEspecial = CASE WHEN @AplicaEspecial = 1 THEN 1 ELSE 0 END
    ORDER BY tr.PersonasMax;

    IF @ValorNoche IS NULL
    BEGIN
        SELECT TOP 1 @ValorNoche = tr.ValorNoche
        FROM Tarifas tr
        WHERE tr.SitioId = @SitioId
          AND tr.TemporadaId = @TemporadaId
          AND tr.TipoAlojamientoId = @TipoAlojamientoId
          AND tr.PersonasMin = 1
          AND tr.PersonasMax = 4
          AND tr.EsTarifaEspecial = CASE WHEN @AplicaEspecial = 1 THEN 1 ELSE 0 END;
    END

    IF @ValorNoche IS NULL
    BEGIN
        RAISERROR('No existe tarifa configurada para los criterios seleccionados.', 16, 1);
        RETURN;
    END

    DECLARE @PersonasBasePorUnidad INT = 0,
            @ValorPersonaAdicional DECIMAL(18,2) = 0,
            @ValorLavanderia DECIMAL(18,2) = 0,
            @MaxAcompanantes INT = 10,
            @PrecioAcompanante DECIMAL(18,2) = 0;

    SELECT TOP 1
        @PersonasBasePorUnidad = tr.PersonasBasePorUnidad,
        @ValorPersonaAdicional = CASE WHEN @AplicaEspecial = 1 THEN tr.ValorPersonaAdicionalEspecial ELSE tr.ValorPersonaAdicionalBase END,
        @ValorLavanderia = tr.ValorLavanderia,
        @MaxAcompanantes = tr.MaxAcompanantesVisitaDia,
        @PrecioAcompanante = tr.PrecioAcompananteVisitaDia
    FROM TarifaReglas tr
    WHERE tr.SitioId = @SitioId
      AND (tr.TipoAlojamientoId = @TipoAlojamientoId OR tr.TipoAlojamientoId IS NULL)
    ORDER BY CASE WHEN tr.TipoAlojamientoId = @TipoAlojamientoId THEN 0 ELSE 1 END;

    -- Apartamentos (incluido Rodadero) se cobran por unidad/noche, sin persona adicional.
    IF @TipoSitio = 'Apartamento'
    BEGIN
        SET @PersonasBasePorUnidad = 0;
        SET @ValorPersonaAdicional = 0;
    END

    DECLARE @PersonasIncluidas INT = CASE WHEN @PersonasBasePorUnidad > 0 THEN @PersonasBasePorUnidad * @NumeroHabitaciones ELSE @NumeroPersonas END;
    DECLARE @PersonasAdicionales INT = CASE WHEN @NumeroPersonas > @PersonasIncluidas THEN @NumeroPersonas - @PersonasIncluidas ELSE 0 END;

    DECLARE @SubtotalBase DECIMAL(18,2) = @Noches * @ValorNoche * @NumeroHabitaciones;
    DECLARE @SubtotalPersonasAdicionales DECIMAL(18,2) = @Noches * @ValorPersonaAdicional * @PersonasAdicionales;
    DECLARE @SubtotalLavanderia DECIMAL(18,2) = CASE WHEN @IncluyeLavanderia = 1 THEN @ValorLavanderia ELSE 0 END;

    DECLARE @AcompanantesFacturables INT = CASE
        WHEN @AcompanantesVisitaDia < 5 THEN 0
        WHEN @AcompanantesVisitaDia > @MaxAcompanantes THEN @MaxAcompanantes - 4
        ELSE @AcompanantesVisitaDia - 4
    END;

    DECLARE @SubtotalVisitaDia DECIMAL(18,2) = @AcompanantesFacturables * @PrecioAcompanante;
    DECLARE @ValorTotal DECIMAL(18,2) = @SubtotalBase + @SubtotalPersonasAdicionales + @SubtotalLavanderia + @SubtotalVisitaDia;

    SELECT @Noches AS Noches,
           @ValorNoche AS ValorNocheUnitario,
           @AplicaEspecial AS AplicaTarifaEspecial,
           @PersonasIncluidas AS PersonasIncluidas,
           @PersonasAdicionales AS PersonasAdicionales,
           @SubtotalBase AS SubtotalBase,
           @SubtotalPersonasAdicionales AS SubtotalPersonasAdicionales,
           @SubtotalLavanderia AS SubtotalLavanderia,
           @SubtotalVisitaDia AS SubtotalVisitaDia,
           @ValorTotal AS ValorTotal;
END;
GO

/* ===========
   Datos base
   =========== */
INSERT INTO Sitios (Nombre, Ciudad, TipoSitio, CapacidadMaximaTotal) VALUES
('Villeta', 'Villeta', 'SedeRecreativa', 32),
('El Placer', 'Fusagasugá', 'SedeRecreativa', 34),
('Gonzalo Morante', 'Chinchiná', 'SedeRecreativa', 30),
('Tablones', 'Palmira', 'SedeRecreativa', 24),
('Manguruma', 'Santa Fe de Antioquia', 'SedeRecreativa', 46),
('Federman', 'Bogotá', 'SedeRecreativa', 16),
('Suramericana', 'Medellín', 'Apartamento', 9),
('El Rodadero', 'Santa Marta', 'Apartamento', 20);

INSERT INTO Temporadas (Nombre, FechaInicio, FechaFin, Multiplicador) VALUES
('Baja', '2026-01-15', '2026-06-15', 1.00),
('Alta', '2026-06-16', '2026-12-20', 1.35);

INSERT INTO TiposAlojamiento (Nombre, CapacidadMaxima, HabitacionesInternas) VALUES
('Sede 1 Habitación', 4, 1),
('Sede 2 Habitaciones', 8, 2),
('Apartamento 6 Personas', 6, 2),
('Apartamento 8 Personas', 8, 3),
('Habitación Medellín', 2, 1),
('Habitación Federman', 4, 1);

/* Villeta - 8 habitaciones */
INSERT INTO Habitaciones (SitioId, TipoAlojamientoId, Codigo, NombreUnidad, Capacidad, Descripcion) VALUES
(1, 1, 'VIL-01', 'Habitación 1', 4, 'Cama doble, camarote, baño, nevera, televisor y terraza cubierta.'),
(1, 1, 'VIL-02', 'Habitación 2', 4, 'Cama doble, camarote, baño, nevera, televisor y terraza cubierta.'),
(1, 1, 'VIL-03', 'Habitación 3', 4, 'Cama doble, camarote, baño, nevera, televisor y terraza cubierta.'),
(1, 1, 'VIL-04', 'Habitación 4', 4, 'Cama doble, camarote, baño, nevera, televisor y terraza cubierta.'),
(1, 1, 'VIL-05', 'Habitación 5', 4, 'Cama doble, camarote, baño, nevera, televisor y terraza cubierta.'),
(1, 1, 'VIL-06', 'Habitación 6', 4, 'Cama doble, camarote, baño, nevera, televisor y terraza cubierta.'),
(1, 1, 'VIL-07', 'Habitación 7', 4, 'Cama doble, camarote, baño, nevera, televisor y terraza cubierta.'),
(1, 1, 'VIL-08', 'Habitación 8', 4, 'Cama doble, camarote, baño, nevera, televisor y terraza cubierta.');

/* El Placer - alojamientos 1-4 + cabañas 5-8 */
INSERT INTO Habitaciones (SitioId, TipoAlojamientoId, Codigo, NombreUnidad, Capacidad, Descripcion) VALUES
(2, 2, 'PLA-01', 'Alojamiento 1', 4, 'Dos habitaciones, baño, televisor. Una cama doble y dos sencillas.'),
(2, 2, 'PLA-02', 'Alojamiento 2', 6, 'Dos habitaciones, baño, televisor. Una doble y cuatro sencillas.'),
(2, 1, 'PLA-03', 'Alojamiento 3', 4, 'Una habitación con cama doble y dos camas sencillas, baño y televisor.'),
(2, 2, 'PLA-04', 'Alojamiento 4', 4, 'Dos habitaciones, baño y televisor.'),
(2, 2, 'PLA-05', 'Cabaña 5', 4, 'Sala de estar con sofá cama, televisor, baño, habitación, cocineta y terraza comedor.'),
(2, 2, 'PLA-06', 'Cabaña 6', 4, 'Sala de estar con sofá cama, televisor, baño, habitación, cocineta y terraza comedor.'),
(2, 2, 'PLA-07', 'Cabaña 7', 4, 'Sala de estar con sofá cama, televisor, baño, habitación, cocineta y terraza comedor.'),
(2, 2, 'PLA-08', 'Cabaña 8', 4, 'Sala de estar con sofá cama, televisor, baño, habitación, cocineta y terraza comedor.');

/* Gonzalo Morante - alojamientos/cabañas */
INSERT INTO Habitaciones (SitioId, TipoAlojamientoId, Codigo, NombreUnidad, Capacidad, Descripcion) VALUES
(3, 2, 'CHI-01', 'Alojamiento 1', 6, 'Cocineta, baño, TV, dos habitaciones.'),
(3, 2, 'CHI-02', 'Alojamiento 2', 8, 'Cocineta, baño, TV, dos habitaciones.'),
(3, 1, 'CHI-04', 'Alojamiento 4', 3, 'Cocineta, baño, TV, una habitación.'),
(3, 2, 'CHI-03A', 'Alojamiento 3 Tipo A', 6, 'Cocineta, dos baños, sala comedor, TV, dos habitaciones.'),
(3, 1, 'CHI-05B', 'Alojamiento 5 Tipo B', 4, 'Cocineta, baño, sala con sofá, TV, una habitación.'),
(3, 1, 'CHI-06B', 'Alojamiento 6 Tipo B', 4, 'Cocineta, baño, sala con sofá, TV, una habitación.');

/* Tablones */
INSERT INTO Habitaciones (SitioId, TipoAlojamientoId, Codigo, NombreUnidad, Capacidad, Descripcion) VALUES
(4, 1, 'TAB-01', 'Alojamiento 1', 4, 'Una habitación con cama doble y camarote, TV, baño, cocineta.'),
(4, 1, 'TAB-02', 'Alojamiento 2', 4, 'Una habitación con cama doble y camarote, TV, baño, cocineta.'),
(4, 2, 'TAB-03', 'Alojamiento 3', 6, 'Dos habitaciones, sala de estar, TV, baño y cocineta.'),
(4, 2, 'TAB-04', 'Alojamiento 4', 6, 'Dos habitaciones, sala de estar, TV, baño y cocineta.');

/* Manguruma */
INSERT INTO Habitaciones (SitioId, TipoAlojamientoId, Codigo, NombreUnidad, Capacidad, Descripcion) VALUES
(5, 1, 'MAN-01', 'Alojamiento 1', 4, 'Una cama doble y un camarote. Baño, terraza y televisor.'),
(5, 2, 'MAN-02', 'Alojamiento 2', 5, 'Una cama doble, camarote y sofá cama. Baño, terraza y televisor.'),
(5, 2, 'MAN-03', 'Alojamiento 3', 5, 'Una cama doble, camarote y sofá cama. Baño, terraza y televisor.'),
(5, 2, 'MAN-04', 'Bloque Nuevo 1', 4, 'Dos camas gemelas y camarote; baño, terraza-comedor y cocina.'),
(5, 2, 'MAN-05', 'Bloque Nuevo 2', 4, 'Dos camas gemelas y camarote; baño, terraza-comedor y cocina.'),
(5, 2, 'MAN-06', 'Bloque Nuevo 3', 4, 'Dos camas gemelas y camarote; baño, terraza-comedor y cocina.'),
(5, 2, 'MAN-07', 'Bloque Nuevo 4', 4, 'Dos camas gemelas y camarote; baño, terraza-comedor y cocina.'),
(5, 2, 'MAN-08', 'Bloque Nuevo 5', 4, 'Dos camas gemelas y camarote; baño, terraza-comedor y cocina.'),
(5, 2, 'MAN-09', 'Bloque Nuevo 6', 4, 'Dos camas gemelas y camarote; baño, terraza-comedor y cocina.'),
(5, 2, 'MAN-10', 'Bloque Nuevo 7', 4, 'Dos camas gemelas y camarote; baño, terraza-comedor y cocina.'),
(5, 2, 'MAN-11', 'Bloque Nuevo 8', 4, 'Dos camas gemelas y camarote; baño, terraza-comedor y cocina.');

/* Federman - 4 habitaciones para hospedaje */
INSERT INTO Habitaciones (SitioId, TipoAlojamientoId, Codigo, NombreUnidad, Capacidad, Descripcion) VALUES
(6, 6, 'FED-01', 'Habitación 1', 4, 'Habitación de hospedaje en sede Federman.'),
(6, 6, 'FED-02', 'Habitación 2', 4, 'Habitación de hospedaje en sede Federman.'),
(6, 6, 'FED-03', 'Habitación 3', 4, 'Habitación de hospedaje en sede Federman.'),
(6, 6, 'FED-04', 'Habitación 4', 4, 'Habitación de hospedaje en sede Federman.');

/* Suramericana Medellín - habitaciones */
INSERT INTO Habitaciones (SitioId, TipoAlojamientoId, Codigo, NombreUnidad, Capacidad, Descripcion) VALUES
(7, 5, 'SUR-H1', 'Habitación 1', 2, 'Dos camas sencillas y baño privado.'),
(7, 5, 'SUR-H2', 'Habitación 2', 2, 'Dos camas sencillas.'),
(7, 5, 'SUR-H3', 'Habitación 3', 2, 'Dos camas sencillas.'),
(7, 5, 'SUR-H4', 'Habitación 4', 2, 'Dos camas sencillas.'),
(7, 5, 'SUR-H5', 'Habitación 5', 1, 'Una cama sencilla y baño privado.');

/* Rodadero Santa Marta */
INSERT INTO Habitaciones (SitioId, TipoAlojamientoId, Codigo, NombreUnidad, Capacidad, Descripcion) VALUES
(8, 4, 'ROD-202', 'Apartamento 202', 8, 'Sala comedor, cocina, 2 baños, 3 habitaciones y parqueadero.'),
(8, 3, 'ROD-301', 'Apartamento 301', 6, 'Sala comedor, cocina, 1 baño, 2 habitaciones y parqueadero.'),
(8, 3, 'ROD-401', 'Apartamento 401', 6, 'Sala comedor, cocina, 1 baño, 2 habitaciones y parqueadero.');

DECLARE @TempBaja INT = (SELECT TemporadaId FROM Temporadas WHERE Nombre = 'Baja');
DECLARE @TempAlta INT = (SELECT TemporadaId FROM Temporadas WHERE Nombre = 'Alta');

/* Tarifas sedes recreativas: base 1-4 personas + persona adicional */
INSERT INTO Tarifas (SitioId, TemporadaId, TipoAlojamientoId, PersonasMin, PersonasMax, ValorNoche, EsTarifaEspecial)
SELECT s.SitioId, t.TemporadaId, 1, 1, 4, 70000, 0
FROM Sitios s CROSS JOIN Temporadas t
WHERE s.TipoSitio = 'SedeRecreativa';

INSERT INTO Tarifas (SitioId, TemporadaId, TipoAlojamientoId, PersonasMin, PersonasMax, ValorNoche, EsTarifaEspecial)
SELECT s.SitioId, t.TemporadaId, 2, 1, 4, 90000, 0
FROM Sitios s CROSS JOIN Temporadas t
WHERE s.TipoSitio = 'SedeRecreativa';

/* Tarifa especial sedes recreativas (lunes a jueves, sin festivo, sin semana escolar y no alta) */
INSERT INTO Tarifas (SitioId, TemporadaId, TipoAlojamientoId, PersonasMin, PersonasMax, ValorNoche, EsTarifaEspecial)
SELECT s.SitioId, t.TemporadaId, 1, 1, 4, 27000, 1
FROM Sitios s CROSS JOIN Temporadas t
WHERE s.TipoSitio = 'SedeRecreativa';

INSERT INTO Tarifas (SitioId, TemporadaId, TipoAlojamientoId, PersonasMin, PersonasMax, ValorNoche, EsTarifaEspecial)
SELECT s.SitioId, t.TemporadaId, 2, 1, 4, 37000, 1
FROM Sitios s CROSS JOIN Temporadas t
WHERE s.TipoSitio = 'SedeRecreativa';

/* Tarifas apartamentos Medellín */
INSERT INTO Tarifas (SitioId, TemporadaId, TipoAlojamientoId, PersonasMin, PersonasMax, ValorNoche, EsTarifaEspecial)
SELECT 7, t.TemporadaId, 5, 1, 1, 63000, 0 FROM Temporadas t;

INSERT INTO Tarifas (SitioId, TemporadaId, TipoAlojamientoId, PersonasMin, PersonasMax, ValorNoche, EsTarifaEspecial)
SELECT 7, t.TemporadaId, 5, 2, 2, 75000, 0 FROM Temporadas t;

/* Tarifas Rodadero Santa Marta */
INSERT INTO Tarifas (SitioId, TemporadaId, TipoAlojamientoId, PersonasMin, PersonasMax, ValorNoche, EsTarifaEspecial) VALUES
(8, @TempBaja, 3, 1, 6, 89000, 0),
(8, @TempAlta, 3, 1, 6, 124000, 0),
(8, @TempBaja, 4, 1, 8, 103000, 0),
(8, @TempAlta, 4, 1, 8, 143000, 0);

/* Reglas de negocio */
INSERT INTO TarifaReglas
(SitioId, TipoAlojamientoId, PersonasBasePorUnidad, ValorPersonaAdicionalBase, ValorPersonaAdicionalEspecial, ValorLavanderia, MaxAcompanantesVisitaDia, PrecioAcompananteVisitaDia, AplicaTarifaEspecial)
SELECT s.SitioId, NULL, 4, 16000, 11000, 0, 10, 5500, 1
FROM Sitios s
WHERE s.TipoSitio = 'SedeRecreativa';

/* Lavandería para Rodadero */
INSERT INTO TarifaReglas
(SitioId, TipoAlojamientoId, PersonasBasePorUnidad, ValorPersonaAdicionalBase, ValorPersonaAdicionalEspecial, ValorLavanderia, MaxAcompanantesVisitaDia, PrecioAcompananteVisitaDia, AplicaTarifaEspecial)
VALUES
(8, NULL, 0, 0, 0, 18000, 0, 0, 0);

/* Fechas donde NO aplica tarifa especial (Colombia 2026 + semanas escolares configurables) */
/* Festivos nacionales Colombia 2026 (18) */
INSERT INTO FechasNoEspecial (Fecha, Tipo) VALUES
('2026-01-01', 'Festivo'),
('2026-01-12', 'Festivo'),
('2026-03-23', 'Festivo'),
('2026-04-02', 'Festivo'),
('2026-04-03', 'Festivo'),
('2026-05-01', 'Festivo'),
('2026-05-18', 'Festivo'),
('2026-06-08', 'Festivo'),
('2026-06-15', 'Festivo'),
('2026-06-29', 'Festivo'),
('2026-07-20', 'Festivo'),
('2026-08-07', 'Festivo'),
('2026-08-17', 'Festivo'),
('2026-10-12', 'Festivo'),
('2026-11-02', 'Festivo'),
('2026-11-16', 'Festivo'),
('2026-12-08', 'Festivo'),
('2026-12-25', 'Festivo');

/* Semanas escolares de referencia (ajustables por el negocio) */
INSERT INTO FechasNoEspecial (Fecha, Tipo) VALUES
('2026-01-13', 'SemanaEscolar'),
('2026-01-14', 'SemanaEscolar'),
('2026-01-15', 'SemanaEscolar'),
('2026-01-16', 'SemanaEscolar'),
('2026-03-24', 'SemanaEscolar'),
('2026-03-25', 'SemanaEscolar'),
('2026-03-26', 'SemanaEscolar'),
('2026-03-27', 'SemanaEscolar'),
('2026-06-30', 'SemanaEscolar'),
('2026-07-01', 'SemanaEscolar'),
('2026-07-02', 'SemanaEscolar'),
('2026-07-03', 'SemanaEscolar');
GO
