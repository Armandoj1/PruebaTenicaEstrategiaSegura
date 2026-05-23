using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Reservas.Application.Contracts;
using Reservas.Domain.Entities;

namespace Reservas.Web.Controllers.Admin;

[Authorize(Roles = "Administrador")]
public class HabitacionesController(IAdminCatalogService adminCatalogService) : Controller
{
    public async Task<IActionResult> Index()
    {
        var list = await adminCatalogService.ObtenerHabitacionesAsync();
        return View("~/Views/Admin/Habitaciones/Index.cshtml", list);
    }

    public async Task<IActionResult> Create()
    {
        await LoadCombosAsync();
        return View("~/Views/Admin/Habitaciones/Create.cshtml", new Habitacion());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Habitacion model)
    {
        if (!ModelState.IsValid)
        {
            await LoadCombosAsync();
            return View("~/Views/Admin/Habitaciones/Create.cshtml", model);
        }

        await adminCatalogService.CrearHabitacionAsync(model);
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int id)
    {
        var item = await adminCatalogService.ObtenerHabitacionAsync(id);
        if (item is null) return NotFound();
        await LoadCombosAsync();
        return View("~/Views/Admin/Habitaciones/Edit.cshtml", item);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(Habitacion model)
    {
        if (!ModelState.IsValid)
        {
            await LoadCombosAsync();
            return View("~/Views/Admin/Habitaciones/Edit.cshtml", model);
        }

        await adminCatalogService.ActualizarHabitacionAsync(model);
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        await adminCatalogService.EliminarHabitacionAsync(id);
        return RedirectToAction(nameof(Index));
    }

    private async Task LoadCombosAsync()
    {
        ViewBag.Sitios = new SelectList(await adminCatalogService.ObtenerSitiosActivosOpcionesAsync(), "Valor", "Texto");
        ViewBag.TiposAlojamiento = new SelectList(await adminCatalogService.ObtenerTiposAlojamientoActivosOpcionesAsync(), "Valor", "Texto");
    }
}

