using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Reservas.Application.Contracts;
using Reservas.Domain.Entities;

namespace Reservas.Web.Controllers.Admin;

[Authorize(Roles = "Administrador")]
public class SitiosController(IAdminCatalogService adminCatalogService) : Controller
{
    public async Task<IActionResult> Index() => View("~/Views/Admin/Sitios/Index.cshtml", await adminCatalogService.ObtenerSitiosAsync());
    public IActionResult Create() => View("~/Views/Admin/Sitios/Create.cshtml", new Sitio());
    [HttpPost] public async Task<IActionResult> Create(Sitio model) { if (!ModelState.IsValid) return View("~/Views/Admin/Sitios/Create.cshtml", model); await adminCatalogService.CrearSitioAsync(model); return RedirectToAction(nameof(Index)); }
    public async Task<IActionResult> Edit(int id) { var item = await adminCatalogService.ObtenerSitioAsync(id); return item is null ? NotFound() : View("~/Views/Admin/Sitios/Edit.cshtml", item); }
    [HttpPost] public async Task<IActionResult> Edit(Sitio model) { if (!ModelState.IsValid) return View("~/Views/Admin/Sitios/Edit.cshtml", model); await adminCatalogService.ActualizarSitioAsync(model); return RedirectToAction(nameof(Index)); }
    public async Task<IActionResult> Delete(int id) { var item = await adminCatalogService.ObtenerSitioAsync(id); if (item is null) return NotFound(); await adminCatalogService.EliminarSitioAsync(id); return RedirectToAction(nameof(Index)); }
}


