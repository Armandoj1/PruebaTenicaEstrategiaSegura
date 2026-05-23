using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Reservas.Application.Contracts;
using Reservas.Web.ViewModels;

namespace Reservas.Web.Controllers;

public class HomeController(IHomeService homeService) : Controller
{
    public async Task<IActionResult> Index()
    {
        var sitios = await homeService.ObtenerSitiosActivosAsync();
        return View(sitios);
    }

    public IActionResult Privacy()
    {
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}

