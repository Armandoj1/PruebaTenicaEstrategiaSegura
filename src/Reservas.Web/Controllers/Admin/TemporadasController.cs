using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Reservas.Application.Contracts;
using Reservas.Domain.Entities;

namespace Reservas.Web.Controllers.Admin;

[Authorize(Roles = "Administrador")]
public class TemporadasController(IAdminCatalogService adminCatalogService) : Controller
{
    public async Task<IActionResult> Index() => View("~/Views/Admin/Temporadas/Index.cshtml", await adminCatalogService.ObtenerTemporadasAsync());
    public IActionResult Create() => View("~/Views/Admin/Temporadas/Create.cshtml", new Temporada());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Temporada model)
    {
        if (!ModelState.IsValid) return View("~/Views/Admin/Temporadas/Create.cshtml", model);
        await adminCatalogService.CrearTemporadaAsync(model);
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int id)
    {
        var item = await adminCatalogService.ObtenerTemporadaAsync(id);
        if (item is null) return NotFound();
        return View("~/Views/Admin/Temporadas/Edit.cshtml", item);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(Temporada model)
    {
        if (!ModelState.IsValid) return View("~/Views/Admin/Temporadas/Edit.cshtml", model);
        await adminCatalogService.ActualizarTemporadaAsync(model);
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        await adminCatalogService.EliminarTemporadaAsync(id);
        return RedirectToAction(nameof(Index));
    }
}


