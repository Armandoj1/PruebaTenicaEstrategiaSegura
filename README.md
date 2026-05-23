# Sistema de Reservas Fondo XYZ

Proyecto desarrollado como solucion para la **Prueba Tecnica - Analista Desarrollador .NET**. Implementa un portal de reservas para sedes recreativas y apartamentos, con autenticacion, disponibilidad, tarifas, reservas, pagos de prueba y administracion por roles.

## Alcance funcional

El sistema actualmente permite:

- registro de usuarios,
- activacion de cuenta por codigo,
- inicio de sesion con credenciales numericas,
- recuperacion de contrasena por correo,
- consulta de disponibilidad por fechas,
- consulta de disponibilidad por numero de personas,
- calculo de tarifas por stored procedures,
- creacion de reservas,
- pago por proveedor configurable:
  - `Mock`
  - `Wompi Sandbox`
- comprobante HTML imprimible y descargable,
- gestion de reservas propias,
- actualizacion de datos del usuario,
- administracion de sitios, habitaciones, tarifas y temporadas mediante rol `Administrador`.

## Arquitectura

La solucion esta organizada en cuatro capas:

- `src/Reservas.Domain`
  - entidades del negocio y `ApplicationUser`
- `src/Reservas.Application`
  - interfaces, contratos y DTOs
- `src/Reservas.Infrastructure`
  - implementaciones, `ApplicationDbContext`, migraciones, SMTP, pagos, ADO.NET y seeding
- `src/Reservas.Web`
  - controllers MVC, views Razor, viewmodels, `Program.cs` y configuracion web

### Verificacion de separacion en capas

Estado final validado:

- `Reservas.Domain` no depende de EF Core, `HttpContext` ni infraestructura.
- `Reservas.Application` solo contiene contratos y modelos, sin implementaciones.
- `Reservas.Infrastructure` concentra el acceso a datos, servicios concretos, pagos, SMTP y migraciones.
- `Reservas.Web` no contiene SQL inline ni ADO.NET directo en controllers y delega la logica a servicios.

## Tecnologias utilizadas

- .NET 10
- ASP.NET Core MVC
- Razor Views
- ASP.NET Core Identity
- EF Core SQL Server
- SQL Server / T-SQL
- MailKit SMTP
- Wompi Sandbox

## Estructura principal del repositorio

```text
src/
  Reservas.Domain/
  Reservas.Application/
  Reservas.Infrastructure/
  Reservas.Web/
tests/
  Reservas.Tests/
database/
  01_schema_and_sprocs.sql
docs/
  DocumentoTecnico.md
  DocumentoTecnicoEntrega.md
  MapaCompletoSistema.md
ReservasPruebaTecnica.slnx
```

## Base de datos

El modelo de negocio principal se encuentra en:

- `database/01_schema_and_sprocs.sql`

Ese script crea:

- tablas de negocio,
- procedimientos almacenados,
- datos base,
- reglas tarifarias y de temporadas.

### Stored procedures implementados

- `sp_HabitacionesDisponibles`
- `sp_HabitacionesDisponiblesPorPersonas`
- `sp_ConsultarTarifas`
- `sp_CalcularTarifaReserva`

### Regla de bloqueo de disponibilidad

- `Pagado` bloquea siempre.
- `Pendiente` bloquea solo durante 15 minutos desde `FechaCreacion`.
- `Fallido` y `Anulado` no bloquean disponibilidad.

## Ejecucion del proyecto

### 1. Crear base de datos de negocio

Ejecutar en SQL Server:

```sql
/database/01_schema_and_sprocs.sql
```

### 2. Configurar la aplicacion

Ajustar en entorno local:

- `ConnectionStrings:DefaultConnection`
- `Smtp:*`
- `Recaptcha:*`
- `Wompi:*`

Recomendado:

- `dotnet user-secrets`
- variables de entorno
- no versionar secretos reales en `appsettings*.json`

### 3. Compilar y ejecutar

```bash
dotnet restore
dotnet build
dotnet run --project src/Reservas.Web
```

## Usuario administrador sembrado

Al iniciar la aplicacion se ejecuta `AdminIdentitySeeder` y se crea:

- rol: `Administrador`
- usuario/documento: `123456789`
- clave: `123456`

El acceso al modulo admin esta protegido con:

```csharp
[Authorize(Roles = "Administrador")]
```

## Rutas funcionales principales

### Autenticacion

- `GET /Auth/Login`
- `GET /Auth/Register`
- `GET /Auth/ForgotPassword`
- `GET /Auth/ResetPassword`

### Reservas

- `GET /Reservas`
- `POST /Reservas/Consultar`
- `POST /Reservas/RecalcularSeleccion`
- `POST /Reservas/CrearReserva`
- `GET /Reservas/Pagar/{id}`
- `POST /Reservas/AbrirWompi`
- `POST /Reservas/ProcesarPago`
- `POST /Reservas/VerificarPagoWompi`
- `GET /Reservas/RetornoWompi`
- `POST /api/pagos/wompi/eventos`
- `GET /Reservas/MisReservas`
- `GET /Reservas/Comprobante/{id}`

### Perfil

- `GET /Perfil`
- `POST /Perfil`

### Administracion

- `GET /Admin`
- `GET /Sitios`
- `GET /Habitaciones`
- `GET /Tarifas`
- `GET /Temporadas`

## Estado de cumplimiento de la prueba

### Cumplido

- arquitectura en capas,
- autenticacion con Identity,
- registro y activacion,
- recuperacion por correo,
- disponibilidad por stored procedures,
- calculo tarifario por stored procedures,
- creacion y gestion de reservas,
- pago funcional de prueba,
- comprobante HTML,
- administracion protegida por roles,
- documentacion tecnica.

### Parcial o pendiente

- activacion real por SMS,
- pasarela real en produccion,
- envio automatico de comprobante por correo,
- despliegue publico para webhook real de Wompi.

## Documentos de soporte

- [docs/DocumentoTecnicoEntrega.md](docs/DocumentoTecnicoEntrega.md)
- [docs/DocumentoTecnico.md](docs/DocumentoTecnico.md)
- [docs/MapaCompletoSistema.md](docs/MapaCompletoSistema.md)
- `PruebaTecnica_Desarrollador_mayo2026.pdf`
- `RESERVAS_AnexoPruebaTecnica_mayo2026.pdf`

## Notas tecnicas relevantes

- La cookie de autenticacion se invalida automaticamente si el usuario ya no existe en base de datos.
- El modulo admin ya no es publico; exige rol `Administrador`.
- La capa web fue revisada para no depender de ADO.NET directo en controllers.
- La disponibilidad ya no queda bloqueada indefinidamente por reservas `Fallido` o `Anulado`.

## Compilacion validada

Ultima validacion ejecutada:

```bash
dotnet build ReservasPruebaTecnica.slnx
```

Resultado:

- `0 warnings`
- `0 errors`
