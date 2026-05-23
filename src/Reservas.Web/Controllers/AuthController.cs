using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Reservas.Application.Contracts;
using Reservas.Application.Models;
using Reservas.Domain.Auth;
using Reservas.Web.ViewModels.Auth;
using System.Text.RegularExpressions;

namespace Reservas.Web.Controllers;

public class AuthController(
    IAuthWorkflowService authWorkflowService,
    SignInManager<ApplicationUser> signInManager,
    IConfiguration configuration) : Controller
{
    [HttpGet]
    public IActionResult Login(string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;
        return View(new LoginViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model, string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;
        model.NumeroDocumento = NormalizeDigits(model.NumeroDocumento, 12);
        if (!ModelState.IsValid) return View(model);

        var resultado = await authWorkflowService.IniciarSesionAsync(new AuthLoginRequestDto
        {
            NumeroDocumento = model.NumeroDocumento,
            Password = model.Password,
            RememberMe = model.RememberMe,
            ReturnUrl = returnUrl
        });

        if (resultado.RequiereActivacion)
        {
            TempData["warn"] = "Tu cuenta aun no esta activada. Ingresa o solicita tu codigo de activacion.";
            return RedirectToAction(nameof(ActivateAccount), new { numeroDocumento = resultado.NumeroDocumento });
        }

        if (!resultado.Exito)
        {
            AgregarErrores(resultado.Errores);
            return View(model);
        }

        if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl)) return Redirect(returnUrl);
        return RedirectToAction("Index", "Home");
    }

    [HttpGet]
    public IActionResult Register()
    {
        ViewBag.RecaptchaSiteKey = ObtenerRecaptchaSiteKeySiEstaHabilitado();
        return View(new RegisterViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterViewModel model)
    {
        if (!ModelState.IsValid)
        {
            ViewBag.RecaptchaSiteKey = ObtenerRecaptchaSiteKeySiEstaHabilitado();
            return View(model);
        }

        var resultado = await authWorkflowService.RegistrarAsync(new AuthRegisterRequestDto
        {
            NumeroDocumento = model.NumeroDocumento,
            NombreCompleto = model.NombreCompleto,
            Email = model.Email,
            Celular = model.Celular,
            Password = model.Password,
            CanalRegistro = model.CanalRegistro,
            RecaptchaToken = Request.Form["g-recaptcha-response"].ToString()
        });

        if (!resultado.Exito)
        {
            AgregarErrores(resultado.Errores);
            ViewBag.RecaptchaSiteKey = ObtenerRecaptchaSiteKeySiEstaHabilitado();
            return View(model);
        }

        TempData["ok"] = resultado.MensajeOk;
        if (!string.IsNullOrWhiteSpace(resultado.MensajeAdvertencia))
        {
            TempData["warn"] = resultado.MensajeAdvertencia;
        }

        return RedirectToAction(nameof(ActivateAccount), new { numeroDocumento = resultado.NumeroDocumento });
    }

    [HttpGet]
    public IActionResult ActivateAccount(string? numeroDocumento = null)
    {
        return View(new ActivateAccountViewModel
        {
            NumeroDocumento = NormalizeDigits(numeroDocumento, 12)
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ActivateAccount(ActivateAccountViewModel model)
    {
        model.NumeroDocumento = NormalizeDigits(model.NumeroDocumento, 12);
        model.CodigoActivacion = NormalizeDigits(model.CodigoActivacion, 6);
        if (!ModelState.IsValid) return View(model);

        var resultado = await authWorkflowService.ActivarCuentaAsync(new AuthActivationRequestDto
        {
            NumeroDocumento = model.NumeroDocumento,
            CodigoActivacion = model.CodigoActivacion
        });

        if (!resultado.Exito)
        {
            AgregarErrores(resultado.Errores);
            return View(model);
        }

        TempData["ok"] = resultado.MensajeOk;
        return RedirectToAction(nameof(Login));
    }

    [HttpGet]
    public IActionResult ResendActivationCode(string? numeroDocumento = null)
    {
        return View(new ResendActivationCodeViewModel
        {
            NumeroDocumento = NormalizeDigits(numeroDocumento, 12)
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ResendActivationCode(ResendActivationCodeViewModel model)
    {
        model.NumeroDocumento = NormalizeDigits(model.NumeroDocumento, 12);
        if (!ModelState.IsValid) return View(model);

        var resultado = await authWorkflowService.ReenviarCodigoAsync(model.NumeroDocumento);
        if (!resultado.Exito)
        {
            AgregarErrores(resultado.Errores);
            return View(model);
        }

        TempData["ok"] = resultado.MensajeOk;
        if (!string.IsNullOrWhiteSpace(resultado.MensajeAdvertencia))
        {
            TempData["warn"] = resultado.MensajeAdvertencia;
        }

        return RedirectToAction(nameof(ActivateAccount), new { numeroDocumento = model.NumeroDocumento });
    }

    [HttpGet]
    public IActionResult ForgotPassword()
    {
        ViewBag.RecaptchaSiteKey = ObtenerRecaptchaSiteKeySiEstaHabilitado();
        return View(new ForgotPasswordViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ForgotPassword(ForgotPasswordViewModel model)
    {
        model.NumeroDocumento = NormalizeDigits(model.NumeroDocumento, 12);
        if (!ModelState.IsValid)
        {
            ViewBag.RecaptchaSiteKey = ObtenerRecaptchaSiteKeySiEstaHabilitado();
            return View(model);
        }

        var callbackUrl = Url.Action(nameof(ResetPassword), "Auth", null, Request.Scheme) ?? string.Empty;
        var resultado = await authWorkflowService.RecuperarContrasenaAsync(new AuthForgotPasswordRequestDto
        {
            NumeroDocumento = model.NumeroDocumento,
            RecaptchaToken = Request.Form["g-recaptcha-response"].ToString(),
            CallbackUrl = callbackUrl
        });

        if (!resultado.Exito)
        {
            AgregarErrores(resultado.Errores);
            ViewBag.RecaptchaSiteKey = ObtenerRecaptchaSiteKeySiEstaHabilitado();
            return View(model);
        }

        TempData["ok"] = resultado.MensajeOk;
        return RedirectToAction(nameof(Login));
    }

    [HttpGet]
    public IActionResult ResetPassword(string userId, string token)
    {
        if (string.IsNullOrWhiteSpace(userId) || string.IsNullOrWhiteSpace(token))
        {
            TempData["ok"] = "Enlace de recuperacion invalido.";
            return RedirectToAction(nameof(Login));
        }

        return View(new ResetPasswordViewModel
        {
            UserId = userId,
            Token = token
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ResetPassword(ResetPasswordViewModel model)
    {
        model.NumeroDocumento = NormalizeDigits(model.NumeroDocumento, 12);
        if (!ModelState.IsValid) return View(model);

        var resultado = await authWorkflowService.RestablecerContrasenaAsync(new AuthResetPasswordRequestDto
        {
            UserId = model.UserId,
            NumeroDocumento = model.NumeroDocumento,
            Token = model.Token,
            NewPassword = model.NewPassword
        });

        if (!resultado.Exito)
        {
            AgregarErrores(resultado.Errores);
            return View(model);
        }

        TempData["ok"] = resultado.MensajeOk;
        return RedirectToAction(nameof(Login));
    }

    [HttpGet]
    public IActionResult ChangePassword() => View(new ChangePasswordViewModel());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangePassword(ChangePasswordViewModel model)
    {
        model.NumeroDocumento = NormalizeDigits(model.NumeroDocumento, 12);
        if (!ModelState.IsValid) return View(model);

        var resultado = await authWorkflowService.RegistrarCambioVisualAsync(new AuthChangePasswordRequestDto
        {
            NumeroDocumento = model.NumeroDocumento
        });

        TempData["ok"] = resultado.MensajeOk;
        return RedirectToAction(nameof(Login));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await signInManager.SignOutAsync();
        return RedirectToAction("Index", "Home");
    }

    private void AgregarErrores(IEnumerable<ValidationIssueDto> errores)
    {
        foreach (var error in errores)
        {
            ModelState.AddModelError(error.Campo, error.Mensaje);
        }
    }

    private static string NormalizeDigits(string? value, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value)) return string.Empty;
        var digits = Regex.Replace(value, "\\D", string.Empty);
        return digits.Length > maxLength ? digits[..maxLength] : digits;
    }

    private string ObtenerRecaptchaSiteKeySiEstaHabilitado()
    {
        var enabled = bool.TryParse(configuration["Recaptcha:Enabled"], out var recaptchaEnabled) && recaptchaEnabled;
        return enabled ? configuration["Recaptcha:SiteKey"] ?? string.Empty : string.Empty;
    }
}
