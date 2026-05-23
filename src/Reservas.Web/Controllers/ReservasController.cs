using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Reservas.Application.Contracts;
using Reservas.Application.Models;
using Reservas.Domain.Auth;
using Reservas.Web.ViewModels.Reservas;
using System.Globalization;
using System.Text.Json;

namespace Reservas.Web.Controllers;

[Authorize]
public class ReservasController(
    IReservaPortalService reservaPortalService,
    UserManager<ApplicationUser> userManager) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(int? sitioId = null)
    {
        var model = new ReservaConsultaViewModel();
        if (sitioId.HasValue && sitioId.Value > 0)
        {
            model.SitioId = sitioId.Value;
        }

        await CargarCombosAsync(model);
        return View(model);
    }

    [HttpPost]
    public async Task<IActionResult> Consultar(ReservaConsultaViewModel model)
    {
        await CargarCombosAsync(model);
        if (!ModelState.IsValid)
        {
            return View("Index", model);
        }

        try
        {
            var capacidadMaximaSitio = await reservaPortalService.ObtenerCapacidadMaximaSitioAsync(model.SitioId);
            if (capacidadMaximaSitio > 0 && model.NumeroPersonas > capacidadMaximaSitio)
            {
                ModelState.AddModelError(nameof(model.NumeroPersonas), $"La sede seleccionada permite maximo {capacidadMaximaSitio} personas.");
                return View("Index", model);
            }

            var resultado = await reservaPortalService.ConsultarAsync(Mapear(model));
            model.TipoAlojamientoId = resultado.TipoAlojamientoId;
            model.HabitacionesSeleccionadasIds = resultado.HabitacionesSeleccionadasIds;

            if (resultado.Disponibilidad.Count < model.NumeroHabitaciones)
            {
                ModelState.AddModelError(string.Empty, "No hay suficientes habitaciones disponibles para la cantidad solicitada.");
            }

            if (resultado.CapacidadSeleccionada < model.NumeroPersonas)
            {
                ModelState.AddModelError(nameof(model.HabitacionesSeleccionadasIds), "La capacidad total de las habitaciones seleccionadas no cubre el numero de personas.");
            }

            ViewBag.Disponibilidad = resultado.Disponibilidad;
            ViewBag.Calculo = resultado.Calculo;
            ViewBag.CapacidadSeleccionada = resultado.CapacidadSeleccionada;
        }
        catch (Exception ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
        }

        await CargarCombosAsync(model);
        return View("Index", model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RecalcularSeleccion(ReservaConsultaViewModel model)
    {
        try
        {
            var capacidadMaximaSitio = await reservaPortalService.ObtenerCapacidadMaximaSitioAsync(model.SitioId);
            if (capacidadMaximaSitio > 0 && model.NumeroPersonas > capacidadMaximaSitio)
            {
                return BadRequest(new { error = $"La sede seleccionada permite maximo {capacidadMaximaSitio} personas." });
            }

            var resultado = await reservaPortalService.RecalcularAsync(Mapear(model));
            return Json(new
            {
                tipoAlojamientoId = resultado.TipoAlojamientoId,
                capacidadSeleccionada = resultado.CapacidadSeleccionada,
                cantidadSeleccionada = resultado.CantidadSeleccionada,
                cantidadEsperada = resultado.CantidadEsperada,
                capacidadOk = resultado.CapacidadOk,
                cantidadOk = resultado.CantidadOk,
                puedeReservar = resultado.PuedeReservar,
                calculo = new
                {
                    noches = resultado.Calculo.Noches,
                    valorNocheUnitario = Money(resultado.Calculo.ValorNocheUnitario),
                    personasIncluidas = resultado.Calculo.PersonasIncluidas,
                    personasAdicionales = resultado.Calculo.PersonasAdicionales,
                    subtotalPersonasAdicionales = Money(resultado.Calculo.SubtotalPersonasAdicionales),
                    subtotalLavanderia = Money(resultado.Calculo.SubtotalLavanderia),
                    subtotalVisitaDia = Money(resultado.Calculo.SubtotalVisitaDia),
                    valorTotal = Money(resultado.Calculo.ValorTotal)
                }
            });
        }
        catch (Exception ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CrearReserva(ReservaConsultaViewModel model)
    {
        await CargarCombosAsync(model);
        if (!ModelState.IsValid)
        {
            return View("Index", model);
        }

        try
        {
            var user = await userManager.GetUserAsync(User);
            if (user is null) return Challenge();

            var creada = await reservaPortalService.CrearReservaAsync(user.Id, Mapear(model));
            TempData["ok"] = $"Reserva #{creada.ReservaId} guardada. Falta registrar el pago. Total: {creada.ValorTotal:C}";
            return RedirectToAction(nameof(Pagar), new { id = creada.ReservaId });
        }
        catch (Exception ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
        }

        var resultado = await IntentarConsultarAsync(model);
        if (resultado is not null)
        {
            ViewBag.Disponibilidad = resultado.Disponibilidad;
            ViewBag.Calculo = resultado.Calculo;
            ViewBag.CapacidadSeleccionada = resultado.CapacidadSeleccionada;
        }

        return View("Index", model);
    }

    [HttpGet]
    public async Task<IActionResult> Pagar(int id)
    {
        var user = await userManager.GetUserAsync(User);
        if (user is null) return Challenge();

        var pago = await reservaPortalService.ObtenerPagoAsync(user.Id, id);
        if (pago is null)
        {
            return NotFound();
        }

        if (string.Equals(pago.EstadoPago, "Pagado", StringComparison.OrdinalIgnoreCase))
        {
            TempData["ok"] = $"La reserva #{pago.ReservaId} ya estaba pagada.";
            return RedirectToAction(nameof(MisReservas));
        }

        return View(Mapear(pago));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AbrirWompi([FromForm] PagoReservaViewModel model)
    {
        var user = await userManager.GetUserAsync(User);
        if (user is null)
        {
            return Unauthorized(new { error = "La sesion no es valida para abrir la pasarela." });
        }

        if (!model.UsaPasarelaExterna)
        {
            return BadRequest(new { error = "La reserva no usa pasarela externa." });
        }

        if (!model.ConfirmarPago)
        {
            return BadRequest(new { error = "Debes confirmar el pago para continuar." });
        }

        if (string.IsNullOrWhiteSpace(model.MetodoPago))
        {
            return BadRequest(new { error = "Selecciona un metodo de pago." });
        }

        var urlRetorno = Url.Action(nameof(RetornoWompi), "Reservas", new { reservaId = model.ReservaId }, Request.Scheme) ?? string.Empty;
        var resultado = await reservaPortalService.ProcesarPagoAsync(user.Id, new PagoSolicitudDto
        {
            ReservaId = model.ReservaId,
            MetodoPago = model.MetodoPago,
            Operacion = "Aprobar",
            ConfirmarPago = true,
            UrlRetorno = urlRetorno
        });

        if (resultado is null)
        {
            return NotFound(new { error = "No fue posible preparar la reserva para pago." });
        }

        if (!resultado.RequiereRedireccion || string.IsNullOrWhiteSpace(resultado.UrlRedireccion))
        {
            return BadRequest(new { error = "La pasarela no devolvio una URL valida." });
        }

        return Json(new
        {
            requiereRedireccion = true,
            urlRedireccion = resultado.UrlRedireccion,
            reservaId = model.ReservaId
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> VerificarPagoWompi(PagoReservaViewModel model)
    {
        var user = await userManager.GetUserAsync(User);
        if (user is null) return Challenge();

        if (!model.UsaPasarelaExterna)
        {
            TempData["warn"] = "La verificacion manual aplica solo para pagos externos.";
            return RedirectToAction(nameof(Pagar), new { id = model.ReservaId });
        }

        if (string.IsNullOrWhiteSpace(model.TransaccionWompiId))
        {
            TempData["warn"] = "Ingresa el numero de transaccion que Wompi muestra al final del checkout para verificar el estado.";
            return RedirectToAction(nameof(Pagar), new { id = model.ReservaId });
        }

        try
        {
            var resultado = await reservaPortalService.VerificarPagoUsuarioAsync(user.Id, model.ReservaId, model.TransaccionWompiId.Trim());
            if (resultado is null)
            {
                return NotFound();
            }

            if (string.Equals(resultado.EstadoPago, "Pagado", StringComparison.OrdinalIgnoreCase))
            {
                TempData["ok"] = $"Wompi confirmo el pago de la reserva #{model.ReservaId}.";
                return RedirectToAction(nameof(Comprobante), new { id = model.ReservaId });
            }

            TempData["warn"] = $"Wompi reporto la reserva #{model.ReservaId} en estado {resultado.EstadoPago}.";
            return RedirectToAction(nameof(Pagar), new { id = model.ReservaId });
        }
        catch (InvalidOperationException ex)
        {
            TempData["error"] = ex.Message;
            return RedirectToAction(nameof(Pagar), new { id = model.ReservaId });
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ProcesarPago(PagoReservaViewModel model)
    {
        var user = await userManager.GetUserAsync(User);
        if (user is null) return Challenge();

        if (!model.ConfirmarPago)
        {
            ModelState.AddModelError(nameof(model.ConfirmarPago), "Debes confirmar el pago para continuar.");
        }

        if (!ModelState.IsValid)
        {
            return View("Pagar", model);
        }

        var urlRetorno = Url.Action(nameof(RetornoWompi), "Reservas", new { reservaId = model.ReservaId }, Request.Scheme) ?? string.Empty;
        var resultado = await reservaPortalService.ProcesarPagoAsync(user.Id, new PagoSolicitudDto
        {
            ReservaId = model.ReservaId,
            MetodoPago = model.MetodoPago,
            Operacion = model.Operacion,
            ConfirmarPago = model.ConfirmarPago,
            UrlRetorno = urlRetorno
        });

        if (resultado is null)
        {
            return NotFound();
        }

        TempData["ok"] = string.Equals(resultado.EstadoPago, "Pagado", StringComparison.OrdinalIgnoreCase)
            ? $"Pago registrado para la reserva #{model.ReservaId}. Referencia: {resultado.ReferenciaPago}."
            : $"El pago de la reserva #{model.ReservaId} fue registrado con estado {resultado.EstadoPago}. Referencia: {resultado.ReferenciaPago}.";
        return RedirectToAction(nameof(MisReservas));
    }

    [AllowAnonymous]
    [HttpGet]
    public async Task<IActionResult> RetornoWompi(int reservaId, string? id = null)
    {
        if (string.IsNullOrWhiteSpace(id))
        {
            TempData["warn"] = $"Wompi redirigio sin id de transaccion para la reserva #{reservaId}. El pago sigue pendiente.";
            return RedirigirDespuesDeRetorno(reservaId, false);
        }

        try
        {
            var resultado = await reservaPortalService.ConfirmarPagoExternoAsync(reservaId, id);
            if (resultado is null)
            {
                return NotFound();
            }

            TempData["ok"] = string.Equals(resultado.EstadoPago, "Pagado", StringComparison.OrdinalIgnoreCase)
                ? $"Pago confirmado por Wompi para la reserva #{reservaId}."
                : $"Wompi reporto la reserva #{reservaId} en estado {resultado.EstadoPago}.";

            return RedirigirDespuesDeRetorno(reservaId, string.Equals(resultado.EstadoPago, "Pagado", StringComparison.OrdinalIgnoreCase));
        }
        catch (InvalidOperationException ex)
        {
            TempData["error"] = ex.Message;
            return RedirigirDespuesDeRetorno(reservaId, false);
        }
    }

    [AllowAnonymous]
    [IgnoreAntiforgeryToken]
    [HttpPost("/api/pagos/wompi/eventos")]
    public async Task<IActionResult> EventosWompi()
    {
        using var reader = new StreamReader(Request.Body);
        var payload = await reader.ReadToEndAsync();
        var checksum = Request.Headers["X-Event-Checksum"].ToString();

        try
        {
            await reservaPortalService.ProcesarEventoPagoAsync(payload, checksum, HttpContext.RequestAborted);
            return Ok(new { ok = true });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Anular(int id)
    {
        var user = await userManager.GetUserAsync(User);
        if (user is null) return Challenge();

        var ok = await reservaPortalService.AnularAsync(user.Id, id);
        if (!ok)
        {
            return NotFound();
        }

        TempData["ok"] = $"La reserva #{id} fue anulada.";
        return RedirectToAction(nameof(MisReservas));
    }

    [HttpGet]
    public async Task<IActionResult> Comprobante(int id)
    {
        var user = await userManager.GetUserAsync(User);
        if (user is null) return Challenge();

        var comprobante = await reservaPortalService.ObtenerComprobanteAsync(user.Id, id);
        if (comprobante is null) return NotFound();
        return View(Mapear(comprobante));
    }

    [HttpGet]
    public async Task<IActionResult> DescargarComprobanteHtml(int id)
    {
        var user = await userManager.GetUserAsync(User);
        if (user is null) return Challenge();

        var comprobante = await reservaPortalService.ObtenerComprobanteAsync(user.Id, id);
        if (comprobante is null) return NotFound();

        var html = $@"
<!DOCTYPE html>
<html lang=""es"">
<head>
    <meta charset=""utf-8"" />
    <title>Comprobante Reserva #{comprobante.ReservaId}</title>
    <style>
        body {{ font-family: Arial, sans-serif; margin: 24px; color: #222; }}
        h1 {{ color: #b5212f; }}
        table {{ border-collapse: collapse; width: 100%; }}
        th, td {{ border: 1px solid #ccc; padding: 8px; text-align: left; }}
        th {{ background: #efefef; width: 28%; }}
        .ok {{ color: #0f5f2a; font-weight: bold; }}
    </style>
</head>
<body>
    <h1>Comprobante de Pago - Reserva #{comprobante.ReservaId}</h1>
    <table>
        <tr><th>Usuario</th><td>{comprobante.UsuarioNombre}</td></tr>
        <tr><th>Documento</th><td>{comprobante.UsuarioDocumento}</td></tr>
        <tr><th>Sede</th><td>{comprobante.Sitio}</td></tr>
        <tr><th>Fecha llegada</th><td>{comprobante.FechaIngreso:dd-MM-yyyy}</td></tr>
        <tr><th>Fecha salida</th><td>{comprobante.FechaSalida:dd-MM-yyyy}</td></tr>
        <tr><th>Personas</th><td>{comprobante.NumeroPersonas}</td></tr>
        <tr><th>Habitaciones</th><td>{comprobante.NumeroHabitaciones}</td></tr>
        <tr><th>Valor total</th><td>{comprobante.ValorTotal.ToString("C", CultureInfo.CurrentCulture)}</td></tr>
        <tr><th>Estado pago</th><td class=""ok"">{comprobante.EstadoPago}</td></tr>
        <tr><th>Metodo pago</th><td>{comprobante.MetodoPago}</td></tr>
        <tr><th>Referencia</th><td>{comprobante.ReferenciaPago}</td></tr>
        <tr><th>Fecha pago</th><td>{comprobante.FechaPago?.ToLocalTime().ToString("dd-MM-yyyy HH:mm:ss")}</td></tr>
        <tr><th>Observacion</th><td>{comprobante.ObservacionPago}</td></tr>
    </table>
</body>
</html>";

        var bytes = System.Text.Encoding.UTF8.GetBytes(html);
        return File(bytes, "text/html; charset=utf-8", $"comprobante-reserva-{comprobante.ReservaId}.html");
    }

    public async Task<IActionResult> MisReservas()
    {
        var user = await userManager.GetUserAsync(User);
        if (user is null) return Challenge();

        var reservas = await reservaPortalService.ObtenerMisReservasAsync(user.Id);
        return View(reservas.Select(Mapear).ToList());
    }

    private async Task CargarCombosAsync(ReservaConsultaViewModel model)
    {
        var pagina = await reservaPortalService.ObtenerPaginaAsync(model.SitioId, model.TemporadaId, model.TipoAlojamientoId);
        if (model.SitioId <= 0) model.SitioId = pagina.Sitios.Select(x => x.Valor).FirstOrDefault();
        if (model.TemporadaId <= 0) model.TemporadaId = pagina.Temporadas.Select(x => x.Valor).FirstOrDefault();
        if (!pagina.TiposAlojamiento.Any(x => x.Valor == model.TipoAlojamientoId))
        {
            model.TipoAlojamientoId = pagina.TiposAlojamiento.Select(x => x.Valor).FirstOrDefault();
        }

        ViewBag.Sitios = new SelectList(pagina.Sitios, "Valor", "Texto", model.SitioId);
        ViewBag.Temporadas = new SelectList(pagina.Temporadas, "Valor", "Texto", model.TemporadaId);
        ViewBag.TiposAlojamiento = new SelectList(pagina.TiposAlojamiento, "Valor", "Texto", model.TipoAlojamientoId);
        ViewBag.SitiosTipoJson = JsonSerializer.Serialize(pagina.SitiosTipo);
        ViewBag.SitiosCapacidadJson = JsonSerializer.Serialize(pagina.SitiosCapacidad);
    }

    private async Task<ReservaConsultaResultadoDto?> IntentarConsultarAsync(ReservaConsultaViewModel model)
    {
        try
        {
            return await reservaPortalService.ConsultarAsync(Mapear(model));
        }
        catch
        {
            return null;
        }
    }

    private static ReservaConsultaRequestDto Mapear(ReservaConsultaViewModel model)
    {
        return new ReservaConsultaRequestDto
        {
            FechaIngreso = model.FechaIngreso,
            FechaSalida = model.FechaSalida,
            NumeroPersonas = model.NumeroPersonas,
            NumeroHabitaciones = model.NumeroHabitaciones,
            SitioId = model.SitioId,
            TemporadaId = model.TemporadaId,
            TipoAlojamientoId = model.TipoAlojamientoId,
            IncluyeLavanderia = model.IncluyeLavanderia,
            AcompanantesVisitaDia = model.AcompanantesVisitaDia,
            HabitacionesSeleccionadasIds = model.HabitacionesSeleccionadasIds
        };
    }

    private static PagoReservaViewModel Mapear(PagoReservaDto pago)
    {
        return new PagoReservaViewModel
        {
            ReservaId = pago.ReservaId,
            Sitio = pago.Sitio,
            FechaIngreso = pago.FechaIngreso,
            FechaSalida = pago.FechaSalida,
            NumeroPersonas = pago.NumeroPersonas,
            NumeroHabitaciones = pago.NumeroHabitaciones,
            ValorTotal = pago.ValorTotal,
            EstadoPago = pago.EstadoPago,
            MetodoPago = pago.MetodoPago,
            UsaPasarelaExterna = pago.UsaPasarelaExterna,
            NombrePasarela = pago.NombrePasarela,
            MensajePasarela = pago.MensajePasarela,
            ReferenciaPago = pago.ReferenciaPago,
            ObservacionPago = pago.ObservacionPago
        };
    }

    private static MisReservaItemViewModel Mapear(MisReservaDto reserva)
    {
        return new MisReservaItemViewModel
        {
            ReservaId = reserva.ReservaId,
            Sitio = reserva.Sitio,
            FechaCreacion = reserva.FechaCreacion,
            FechaIngreso = reserva.FechaIngreso,
            FechaSalida = reserva.FechaSalida,
            NumeroPersonas = reserva.NumeroPersonas,
            NumeroHabitaciones = reserva.NumeroHabitaciones,
            ValorTotal = reserva.ValorTotal,
            EstadoPago = reserva.EstadoPago,
            MetodoPago = reserva.MetodoPago,
            ReferenciaPago = reserva.ReferenciaPago,
            FechaPago = reserva.FechaPago,
            ObservacionPago = reserva.ObservacionPago
        };
    }

    private static ComprobanteReservaViewModel Mapear(ComprobanteReservaDto comprobante)
    {
        return new ComprobanteReservaViewModel
        {
            ReservaId = comprobante.ReservaId,
            Sitio = comprobante.Sitio,
            FechaIngreso = comprobante.FechaIngreso,
            FechaSalida = comprobante.FechaSalida,
            NumeroPersonas = comprobante.NumeroPersonas,
            NumeroHabitaciones = comprobante.NumeroHabitaciones,
            ValorTotal = comprobante.ValorTotal,
            EstadoPago = comprobante.EstadoPago,
            MetodoPago = comprobante.MetodoPago,
            ReferenciaPago = comprobante.ReferenciaPago,
            ObservacionPago = comprobante.ObservacionPago,
            FechaCreacion = comprobante.FechaCreacion,
            FechaPago = comprobante.FechaPago,
            UsuarioNombre = comprobante.UsuarioNombre,
            UsuarioDocumento = comprobante.UsuarioDocumento
        };
    }

    private static string Money(decimal value)
    {
        return value.ToString("C", CultureInfo.CurrentCulture);
    }

    private IActionResult RedirigirDespuesDeRetorno(int reservaId, bool pagado)
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return pagado
                ? RedirectToAction(nameof(Comprobante), new { id = reservaId })
                : RedirectToAction(nameof(Pagar), new { id = reservaId });
        }

        var returnUrl = pagado
            ? Url.Action(nameof(Comprobante), "Reservas", new { id = reservaId }) ?? "/Reservas/MisReservas"
            : Url.Action(nameof(Pagar), "Reservas", new { id = reservaId }) ?? "/Reservas/MisReservas";
        return RedirectToAction("Login", "Auth", new { returnUrl });
    }
}
