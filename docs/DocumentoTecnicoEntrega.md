# Prueba Tecnica - Analista Desarrollador .NET - Sistema de Reservas Fondo XYZ

**Proyecto:** PruebaTecnicaEstrategiaSegura  
**Fecha de entrega:** 23 de mayo de 2026  
**Autor:** Jose Armando Rodriguez  
**Formato sugerido para exportacion:** PDF desde Markdown

---

## Tabla de contenido

1. [Resumen ejecutivo](#1-resumen-ejecutivo)
2. [Objetivo y alcance](#2-objetivo-y-alcance)
3. [Arquitectura y separacion en capas](#3-arquitectura-y-separacion-en-capas)
4. [Estructura real del codigo](#4-estructura-real-del-codigo)
5. [Modelo de datos](#5-modelo-de-datos)
6. [Stored procedures implementados](#6-stored-procedures-implementados)
7. [Flujos funcionales del sistema](#7-flujos-funcionales-del-sistema)
8. [Reglas de negocio implementadas](#8-reglas-de-negocio-implementadas)
9. [Autenticacion, roles y seguridad](#9-autenticacion-roles-y-seguridad)
10. [Pago y comprobantes](#10-pago-y-comprobantes)
11. [Cumplimiento frente a la prueba](#11-cumplimiento-frente-a-la-prueba)
12. [Instrucciones de ejecucion](#12-instrucciones-de-ejecucion)
13. [Archivos clave para sustentar](#13-archivos-clave-para-sustentar)
14. [Conclusion](#14-conclusion)

---

## 1. Resumen ejecutivo

Se implemento un sistema web de reservas para sedes recreativas y apartamentos del Fondo XYZ/FODUN sobre .NET 10 con ASP.NET Core MVC, Identity, EF Core SQL Server y procedimientos almacenados en SQL Server.

El sistema permite:

- registro y activacion de usuarios,
- inicio de sesion con credenciales numericas,
- recuperacion de contrasena por correo,
- consulta de disponibilidad por fechas y personas,
- calculo tarifario por stored procedures,
- creacion de reservas,
- pago con proveedor configurable (`Mock` o `Wompi Sandbox`),
- comprobante HTML descargable e imprimible,
- gestion de reservas propias,
- perfil de usuario,
- administracion de catalogos base mediante rol `Administrador`.

---

## 2. Objetivo y alcance

El objetivo de la solucion es cubrir el flujo funcional principal solicitado en la prueba tecnica:

- autenticacion de usuarios,
- activacion de cuenta,
- recuperacion de contrasena,
- consulta y reserva de alojamientos,
- calculo de tarifas,
- registro y control del pago,
- comprobante de la reserva,
- administracion de datos base del sistema.

El alcance actual cubre un entorno funcional de demostracion y validacion tecnica. No pretende ser una version productiva cerrada en temas como SMS real, envio automatico de comprobantes o pasarela real en produccion.

---

## 3. Arquitectura y separacion en capas

La solucion esta organizada en cuatro capas:

### `Reservas.Domain`

Responsabilidad:

- entidades del negocio,
- modelo de identidad de usuario `ApplicationUser`.

Estado verificado:

- no contiene referencias a EF Core,
- no contiene `HttpContext`,
- no contiene logica de aplicacion,
- no depende de `Infrastructure`.

### `Reservas.Application`

Responsabilidad:

- contratos e interfaces,
- DTOs y modelos de intercambio entre UI e infraestructura.

Estado verificado:

- no contiene implementaciones,
- no accede a base de datos,
- no referencia `Infrastructure`.

### `Reservas.Infrastructure`

Responsabilidad:

- `ApplicationDbContext`,
- migraciones,
- implementaciones de servicios,
- SMTP,
- proveedores de pago,
- consultas por ADO.NET a stored procedures,
- seeding del administrador.

Estado verificado:

- concentra el acceso a datos y servicios concretos,
- no contiene vistas ni logica de presentacion MVC.

### `Reservas.Web`

Responsabilidad:

- controllers,
- views,
- viewmodels,
- configuracion de arranque en `Program.cs`,
- `appsettings`.

Estado verificado:

- los controllers reciben, delegan y retornan,
- no hay SQL inline,
- no hay `SqlConnection` ni `SqlCommand` directos en la capa web,
- no se calculan tarifas en C# dentro de controllers,
- el acceso a datos y a pagos se hace por servicios de `Application`.

---

## 4. Estructura real del codigo

### `src/Reservas.Web`

- `Program.cs`: arranque, DI, cookies, EF Core, Identity, validacion de cookie contra usuario real, roles y seeding del administrador al iniciar.
- `Controllers/AuthController.cs`: login, registro, activacion, reenvio de codigo, recuperacion y reset.
- `Controllers/ReservasController.cs`: consulta, recalculo, creacion de reserva, pago, verificacion Wompi, retorno, webhook, anular, comprobante y mis reservas.
- `Controllers/PerfilController.cs`: actualizacion de datos del usuario y detalle reciente de reservas.
- `Controllers/Admin/*`: CRUD administrativos protegidos por rol `Administrador`.
- `Views/*`: interfaz Razor del sistema.
- `ViewModels/*`: modelos especificos de formulario.
- `wwwroot/css/site.css`: estilos del portal.

### `src/Reservas.Application`

- `Contracts/IReservaQueryService.cs`
- `Contracts/IAuthWorkflowService.cs`
- `Contracts/IReservaPortalService.cs`
- `Contracts/IPerfilService.cs`
- `Contracts/IHomeService.cs`
- `Contracts/IAdminCatalogService.cs`
- `Contracts/IPaymentService.cs`
- `Models/*`

### `src/Reservas.Domain`

- `Auth/ApplicationUser.cs`
- `Entities/*`

### `src/Reservas.Infrastructure`

- `Data/ApplicationDbContext.cs`
- `Data/Migrations/*`
- `Services/ReservaQueryService.cs`
- `Services/ReservaPortalService.cs`
- `Services/AuthWorkflowService.cs`
- `Services/ProfileService.cs`
- `Services/HomeService.cs`
- `Services/AdminCatalogService.cs`
- `Services/SmtpEmailSender.cs`
- `Services/MockPaymentService.cs`
- `Services/WompiPaymentService.cs`
- `Security/AdminIdentitySeeder.cs`
- `DependencyInjection/InfrastructureServices.cs`
- `Options/WompiOptions.cs`

### Base de datos

- `database/01_schema_and_sprocs.sql`

---

## 5. Modelo de datos

### Tablas de negocio

- `Sitios`
- `Temporadas`
- `TiposAlojamiento`
- `Habitaciones`
- `Tarifas`
- `FechasNoEspecial`
- `TarifaReglas`
- `Reservas`
- `ReservaHabitaciones`

### Campos relevantes de `Reservas`

- `ReservaId`
- `UsuarioId`
- `SitioId`
- `FechaIngreso`
- `FechaSalida`
- `NumeroPersonas`
- `NumeroHabitaciones`
- `ValorTotal`
- `EstadoPago`
- `MetodoPago`
- `ReferenciaPago`
- `ObservacionPago`
- `FechaPago`
- `FechaCreacion`

### Identity

- `AspNetUsers`
- `AspNetRoles`
- `AspNetUserRoles`
- tablas soporte de ASP.NET Core Identity

### Campos adicionales en `ApplicationUser`

- `NumeroDocumento`
- `NombreCompleto`
- `IsAccountActivated`
- `ActivationCode`
- `ActivationCodeExpiresAtUtc`

---

## 6. Stored procedures implementados

La solucion implementa y usa los cuatro procedimientos requeridos por la prueba:

### `sp_HabitacionesDisponibles`

- Entrada: `@FechaIngreso`, `@FechaSalida`
- Devuelve habitaciones disponibles por rango de fechas.
- Regla de bloqueo:
  - `Pagado` bloquea siempre.
  - `Pendiente` bloquea solo durante 15 minutos desde `FechaCreacion`.
  - `Fallido` y `Anulado` no bloquean disponibilidad.

### `sp_HabitacionesDisponiblesPorPersonas`

- Entrada: `@FechaIngreso`, `@FechaSalida`, `@NumeroPersonas`
- Devuelve habitaciones disponibles por rango y capacidad.
- Aplica la misma regla de bloqueo anterior.

### `sp_ConsultarTarifas`

- Entrada: `@SitioId`, `@TemporadaId`, `@NumeroPersonas`, `@TipoAlojamientoId`
- Consulta tarifas aplicables segun sitio, temporada, ocupacion y tipo de alojamiento.

### `sp_CalcularTarifaReserva`

- Entrada:
  - `@SitioId`
  - `@TemporadaId`
  - `@NumeroPersonas`
  - `@TipoAlojamientoId`
  - `@NumeroHabitaciones`
  - `@FechaIngreso`
  - `@FechaSalida`
  - `@IncluyeLavanderia`
  - `@AcompanantesVisitaDia`
- Devuelve noches, valor unitario, subtotales y valor total.

---

## 7. Flujos funcionales del sistema

### Registro y activacion

1. El usuario se registra desde `/Auth/Register`.
2. El sistema valida CAPTCHA y canal de contacto.
3. Se crea el usuario inactivo.
4. Se genera codigo de activacion.
5. Se envia por correo cuando existe email.
6. El usuario activa la cuenta desde `/Auth/ActivateAccount`.

### Login

1. El usuario ingresa documento y clave.
2. Si la cuenta no esta activada, el sistema redirige a activacion.
3. Si la clave es correcta, se inicia la sesion.
4. Si existe cookie de un usuario ya eliminado en base de datos, la cookie se invalida automaticamente.

### Consulta y reserva

1. El usuario entra a `/Reservas`.
2. Selecciona fechas, sede, temporada, personas y habitaciones.
3. El sistema valida capacidad fisica y reglas de ocupacion.
4. La disponibilidad y el calculo se obtienen desde stored procedures.
5. Se crea la reserva en estado `Pendiente`.
6. Se redirige a la pantalla de pago.

### Pago

1. Si el proveedor es `Mock`, se simula aprobacion o fallo.
2. Si el proveedor es `Wompi`, se abre checkout externo en sandbox.
3. El cierre del pago puede llegar por:
   - retorno de Wompi,
   - webhook,
   - verificacion manual por numero de transaccion.
4. El sistema actualiza estado, referencia, observacion y fecha del pago.

### Perfil y reservas propias

- El usuario puede consultar sus reservas en `/Reservas/MisReservas`.
- Tambien ve resumen y detalle reciente desde `/Perfil`.
- Puede pagar, reintentar, anular o ver comprobante segun el estado de la reserva.

### Administracion

- El modulo administrativo es exclusivo para usuarios con rol `Administrador`.
- Permite gestionar:
  - sitios,
  - habitaciones,
  - tarifas,
  - temporadas.

---

## 8. Reglas de negocio implementadas

- La fecha de salida debe ser mayor que la de ingreso.
- No se permiten personas menores o iguales a cero.
- No se permite superar la capacidad maxima real del sitio.
- La reserva no se puede confirmar si la capacidad seleccionada no cubre el numero de personas.
- `Pendiente` retiene disponibilidad por 15 minutos.
- `Fallido` y `Anulado` no retienen disponibilidad.
- Las sedes recreativas manejan base mas persona adicional.
- Medellin cobra por habitacion segun ocupacion.
- Santa Marta cobra por apartamento por noche.
- La tarifa especial aplica de lunes a jueves, excepto en temporada alta, festivos y semana escolar.
- La lavanderia solo aplica donde esta parametrizada.
- Solo reservas `Pendiente` o `Fallido` pueden anularse desde el portal.

---

## 9. Autenticacion, roles y seguridad

### Identity

Se usa ASP.NET Core Identity para:

- autenticacion,
- almacenamiento de usuarios,
- reseteo de contrasena,
- manejo de cookies.

### Administrador sembrado

Se implemento un seeder de Identity en `AdminIdentitySeeder.cs` que crea:

- rol: `Administrador`
- usuario/documento: `123456789`
- clave: `123456`

### Seguridad aplicada

- proteccion del modulo admin por `[Authorize(Roles = "Administrador")]`,
- validacion de cookie contra existencia real del usuario,
- `ValidateAntiForgeryToken` en formularios sensibles,
- reCAPTCHA en registro y recuperacion,
- validacion de firma en webhook de Wompi.

---

## 10. Pago y comprobantes

### Proveedores soportados

- `MockPaymentService`
- `WompiPaymentService`

### Flujo Wompi implementado

- apertura del checkout por endpoint dedicado,
- retorno por `/Reservas/RetornoWompi`,
- webhook por `/api/pagos/wompi/eventos`,
- verificacion manual por numero de transaccion.

### Comprobante

El sistema genera comprobante HTML para reservas pagadas, con opcion de:

- visualizar,
- imprimir,
- descargar.

---

## 11. Cumplimiento frente a la prueba

### Cumplido

- analisis funcional del modulo de reservas,
- base de datos relacional SQL Server,
- SP de disponibilidad por fechas,
- SP de disponibilidad por fechas y personas,
- SP de consulta de tarifas,
- SP de calculo de tarifa final,
- formularios principales,
- registro y autenticacion,
- recuperacion de contrasena por SMTP,
- CRUD administrativos,
- roles administrativos robustos,
- consulta de disponibilidad,
- guardado de reservas,
- pago funcional por proveedor configurable,
- comprobante HTML,
- documentacion tecnica.

### Cumplido parcialmente

- activacion por celular sin SMS real,
- cambio de contrasena como flujo visual y no como modulo persistente completo,
- dependencia de credenciales validas para SMTP,
- dependencia de claves correctas para reCAPTCHA,
- pago en linea sujeto a disponibilidad del entorno sandbox y webhook publico.

### Fuera de alcance actual

- pasarela real de produccion,
- envio automatico del comprobante por correo,
- SMS gateway real.

---

## 12. Instrucciones de ejecucion

1. Ejecutar `database/01_schema_and_sprocs.sql` en SQL Server.
2. Configurar `ConnectionStrings`, SMTP, reCAPTCHA y Wompi en entorno local seguro.
3. Ejecutar:

```bash
dotnet restore
dotnet build
dotnet run --project src/Reservas.Web
```

4. Probar acceso publico desde:
   - `/Auth/Register`
   - `/Auth/Login`
5. Probar flujo autenticado desde:
   - `/Reservas`
   - `/Reservas/MisReservas`
   - `/Perfil`
6. Probar administracion con el usuario sembrado del rol admin.

---

## 13. Archivos clave para sustentar

- `database/01_schema_and_sprocs.sql`
- `src/Reservas.Web/Program.cs`
- `src/Reservas.Web/Controllers/AuthController.cs`
- `src/Reservas.Web/Controllers/ReservasController.cs`
- `src/Reservas.Web/Controllers/PerfilController.cs`
- `src/Reservas.Web/Controllers/Admin/*`
- `src/Reservas.Infrastructure/Data/ApplicationDbContext.cs`
- `src/Reservas.Infrastructure/Services/ReservaQueryService.cs`
- `src/Reservas.Infrastructure/Services/ReservaPortalService.cs`
- `src/Reservas.Infrastructure/Services/AuthWorkflowService.cs`
- `src/Reservas.Infrastructure/Services/MockPaymentService.cs`
- `src/Reservas.Infrastructure/Services/WompiPaymentService.cs`
- `src/Reservas.Infrastructure/Security/AdminIdentitySeeder.cs`
- `src/Reservas.Domain/Auth/ApplicationUser.cs`
- `docs/MapaCompletoSistema.md`

---

## 14. Conclusion

La solucion cumple el nucleo de la prueba tecnica con una separacion en capas consistente, autenticacion funcional, disponibilidad basada en stored procedures, calculo tarifario, flujo de reservas, integracion de pagos de prueba, comprobante y administracion protegida por rol.

Para una evolucion a entorno productivo, los siguientes frentes quedan como pasos posteriores naturales:

- cierre de pasarela real,
- integracion SMS real,
- envio automatico de comprobantes,
- endurecimiento adicional de seguridad operativa y despliegue.
