using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Reservas.Application.Contracts;
using Reservas.Application.Models;
using Reservas.Domain.Auth;
using Reservas.Web.ViewModels.Perfil;
using Reservas.Web.ViewModels.Reservas;
using System.Text.RegularExpressions;

namespace Reservas.Web.Controllers;

[Authorize]
public class PerfilController(IPerfilService perfilService, UserManager<ApplicationUser> userManager) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var user = await userManager.GetUserAsync(User);
        if (user is null) return Challenge();

        var perfil = await perfilService.ObtenerAsync(user.Id);
        if (perfil is null) return Challenge();

        var model = Mapear(perfil);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Index(PerfilViewModel model)
    {
        var user = await userManager.GetUserAsync(User);
        if (user is null) return Challenge();

        model.NumeroDocumento = NormalizeDigits(model.NumeroDocumento, 12);
        if (!string.IsNullOrWhiteSpace(model.Celular))
        {
            model.Celular = NormalizeDigits(model.Celular, 10);
        }

        if (!ModelState.IsValid)
        {
            await CompletarEstadisticasAsync(user.Id, model);
            return View(model);
        }

        var existeDoc = await perfilService.ExisteDocumentoEnOtroUsuarioAsync(user.Id, model.NumeroDocumento);
        if (existeDoc)
        {
            ModelState.AddModelError(nameof(model.NumeroDocumento), "La identificacion ya esta registrada por otro usuario.");
            await CompletarEstadisticasAsync(user.Id, model);
            return View(model);
        }

        try
        {
            await perfilService.ActualizarAsync(user.Id, model.NumeroDocumento, model.NombreCompleto, model.Email, model.Celular);
        }
        catch (InvalidOperationException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            await CompletarEstadisticasAsync(user.Id, model);
            return View(model);
        }

        TempData["ok"] = "Tus datos fueron actualizados correctamente.";
        return RedirectToAction(nameof(Index));
    }

    private async Task CompletarEstadisticasAsync(string usuarioId, PerfilViewModel model)
    {
        var perfil = await perfilService.ObtenerAsync(usuarioId);
        if (perfil is null) return;
        model.TotalReservas = perfil.TotalReservas;
        model.UltimaReserva = perfil.UltimaReserva;
        model.TotalGastado = perfil.TotalGastado;
        model.Reservas = perfil.Reservas.Select(MapearReserva).ToList();
    }

    private static PerfilViewModel Mapear(PerfilDto perfil)
    {
        return new PerfilViewModel
        {
            NumeroDocumento = perfil.NumeroDocumento,
            NombreCompleto = perfil.NombreCompleto,
            Email = perfil.Email,
            Celular = perfil.Celular,
            TotalReservas = perfil.TotalReservas,
            UltimaReserva = perfil.UltimaReserva,
            TotalGastado = perfil.TotalGastado,
            Reservas = perfil.Reservas.Select(MapearReserva).ToList()
        };
    }

    private static MisReservaItemViewModel MapearReserva(MisReservaDto reserva)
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

    private static string NormalizeDigits(string? value, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value)) return string.Empty;
        var digits = Regex.Replace(value, "\\D", string.Empty);
        return digits.Length > maxLength ? digits[..maxLength] : digits;
    }
}
