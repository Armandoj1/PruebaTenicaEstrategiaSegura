using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Reservas.Web.Controllers.Admin;

[Authorize(Roles = "Administrador")]
public class AdminController : Controller
{
    public IActionResult Index() => View("~/Views/Admin/Index.cshtml");
}
