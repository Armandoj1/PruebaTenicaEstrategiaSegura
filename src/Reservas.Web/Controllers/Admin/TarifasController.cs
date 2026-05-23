using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Reservas.Application.Contracts;
using Reservas.Domain.Entities;

namespace Reservas.Web.Controllers.Admin;

[Authorize(Roles = "Administrador")]
public class TarifasController(IAdminCatalogService adminCatalogService) : Controller
{
    public async Task<IActionResult> Index()
    {
        var list = await adminCatalogService.ObtenerTarifasAsync();
        return View("~/Views/Admin/Tarifas/Index.cshtml", list);
    }

    public async Task<IActionResult> Create()
    {
        await LoadCombosAsync();
        return View("~/Views/Admin/Tarifas/Create.cshtml", new Tarifa());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Tarifa model)
    {
        if (!ModelState.IsValid)
        {
            await LoadCombosAsync();
            return View("~/Views/Admin/Tarifas/Create.cshtml", model);
        }

        await adminCatalogService.CrearTarifaAsync(model);
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int id)
    {
        var item = await adminCatalogService.ObtenerTarifaAsync(id);
        if (item is null) return NotFound();
        await LoadCombosAsync();
        return View("~/Views/Admin/Tarifas/Edit.cshtml", item);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(Tarifa model)
    {
        if (!ModelState.IsValid)
        {
            await LoadCombosAsync();
            return View("~/Views/Admin/Tarifas/Edit.cshtml", model);
        }

        await adminCatalogService.ActualizarTarifaAsync(model);
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        await adminCatalogService.EliminarTarifaAsync(id);
        return RedirectToAction(nameof(Index));
    }

    private async Task LoadCombosAsync()
    {
        ViewBag.Sitios = new SelectList(await adminCatalogService.ObtenerSitiosActivosOpcionesAsync(), "Valor", "Texto");
        ViewBag.Temporadas = new SelectList(await adminCatalogService.ObtenerTemporadasOpcionesAsync(), "Valor", "Texto");
        ViewBag.TiposAlojamiento = new SelectList(await adminCatalogService.ObtenerTiposAlojamientoActivosOpcionesAsync(), "Valor", "Texto");
    }
}

