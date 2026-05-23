using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.UI.Services;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Reservas.Application.Contracts;
using Reservas.Application.Models;
using Reservas.Domain.Auth;

namespace Reservas.Infrastructure.Services;

public class AuthWorkflowService(
    SignInManager<ApplicationUser> signInManager,
    UserManager<ApplicationUser> userManager,
    IConfiguration configuration,
    IHttpClientFactory httpClientFactory,
    IEmailSender emailSender) : IAuthWorkflowService
{
    public async Task<AuthLoginResultDto> IniciarSesionAsync(AuthLoginRequestDto solicitud)
    {
        solicitud.NumeroDocumento = NormalizeDigits(solicitud.NumeroDocumento, 12);
        var user = await userManager.Users.FirstOrDefaultAsync(x => x.UserName == solicitud.NumeroDocumento);
        if (user is null)
        {
            return ErrorLogin("", "Credenciales invalidas.");
        }

        if (!user.IsAccountActivated)
        {
            return new AuthLoginResultDto
            {
                RequiereActivacion = true,
                NumeroDocumento = user.NumeroDocumento
            };
        }

        var result = await signInManager.PasswordSignInAsync(user, solicitud.Password, solicitud.RememberMe, lockoutOnFailure: false);
        if (!result.Succeeded)
        {
            return ErrorLogin("", "Credenciales invalidas.");
        }

        return new AuthLoginResultDto
        {
            Exito = true,
            NumeroDocumento = user.NumeroDocumento,
            ReturnUrl = solicitud.ReturnUrl
        };
    }

    public async Task<AuthOperationResultDto> RegistrarAsync(AuthRegisterRequestDto solicitud)
    {
        solicitud.NumeroDocumento = NormalizeDigits(solicitud.NumeroDocumento, 12);
        if (!string.IsNullOrWhiteSpace(solicitud.Celular))
        {
            solicitud.Celular = NormalizeDigits(solicitud.Celular, 10);
        }

        var result = new AuthOperationResultDto();
        solicitud.CanalRegistro = (solicitud.CanalRegistro ?? string.Empty).Trim().ToLowerInvariant();
        if (solicitud.CanalRegistro is not ("email" or "celular"))
        {
            result.Errores.Add(new ValidationIssueDto { Campo = nameof(solicitud.CanalRegistro), Mensaje = "Selecciona un canal de registro valido." });
        }
        else if (solicitud.CanalRegistro == "email")
        {
            solicitud.Celular = null;
            if (string.IsNullOrWhiteSpace(solicitud.Email))
            {
                result.Errores.Add(new ValidationIssueDto { Campo = nameof(solicitud.Email), Mensaje = "El correo es obligatorio cuando el canal es Email." });
            }
        }
        else
        {
            solicitud.Email = null;
            if (string.IsNullOrWhiteSpace(solicitud.Celular))
            {
                result.Errores.Add(new ValidationIssueDto { Campo = nameof(solicitud.Celular), Mensaje = "El celular es obligatorio cuando el canal es Celular." });
            }
        }

        var recaptchaValido = await ValidarRecaptchaAsync(solicitud.RecaptchaToken);
        if (!recaptchaValido.Exito)
        {
            result.Errores.AddRange(recaptchaValido.Errores);
        }

        if (result.Errores.Count > 0)
        {
            return result;
        }

        var user = new ApplicationUser
        {
            UserName = solicitud.NumeroDocumento,
            NumeroDocumento = solicitud.NumeroDocumento,
            NombreCompleto = solicitud.NombreCompleto,
            Email = solicitud.Email,
            PhoneNumber = solicitud.Celular,
            IsAccountActivated = false
        };

        var creacion = await userManager.CreateAsync(user, solicitud.Password);
        if (!creacion.Succeeded)
        {
            result.Errores.AddRange(creacion.Errors.Select(x => new ValidationIssueDto { Campo = string.Empty, Mensaje = x.Description }));
            return result;
        }

        await GenerarYEnviarCodigoActivacionAsync(user);
        return new AuthOperationResultDto
        {
            Exito = true,
            MensajeOk = "Cuenta creada. Revisa tu canal de contacto para activar la cuenta.",
            MensajeAdvertencia = string.IsNullOrWhiteSpace(user.Email)
                ? "Canal celular sin SMS configurado. Codigo demo: " + (user.ActivationCode ?? string.Empty)
                : null,
            NumeroDocumento = user.NumeroDocumento
        };
    }

    public async Task<AuthOperationResultDto> ActivarCuentaAsync(AuthActivationRequestDto solicitud)
    {
        solicitud.NumeroDocumento = NormalizeDigits(solicitud.NumeroDocumento, 12);
        solicitud.CodigoActivacion = NormalizeDigits(solicitud.CodigoActivacion, 6);
        var user = await userManager.Users.FirstOrDefaultAsync(x => x.NumeroDocumento == solicitud.NumeroDocumento);
        if (user is null)
        {
            return ErrorOperacion("", "No existe una cuenta asociada a la identificacion.");
        }

        if (user.IsAccountActivated)
        {
            return new AuthOperationResultDto { Exito = true, MensajeOk = "Tu cuenta ya estaba activada. Puedes iniciar sesion." };
        }

        if (string.IsNullOrWhiteSpace(user.ActivationCode) || !user.ActivationCodeExpiresAtUtc.HasValue)
        {
            return ErrorOperacion("", "No hay un codigo activo. Solicita reenvio del codigo.");
        }

        if (user.ActivationCodeExpiresAtUtc.Value < DateTime.UtcNow)
        {
            return ErrorOperacion("", "El codigo de activacion ya expiro. Solicita uno nuevo.");
        }

        if (!string.Equals(user.ActivationCode, solicitud.CodigoActivacion, StringComparison.Ordinal))
        {
            return ErrorOperacion(nameof(solicitud.CodigoActivacion), "El codigo ingresado es invalido.");
        }

        user.IsAccountActivated = true;
        user.ActivationCode = null;
        user.ActivationCodeExpiresAtUtc = null;

        var update = await userManager.UpdateAsync(user);
        if (!update.Succeeded)
        {
            return new AuthOperationResultDto
            {
                Errores = update.Errors.Select(x => new ValidationIssueDto { Campo = string.Empty, Mensaje = x.Description }).ToList()
            };
        }

        return new AuthOperationResultDto { Exito = true, MensajeOk = "Cuenta activada correctamente. Ya puedes iniciar sesion." };
    }

    public async Task<AuthOperationResultDto> ReenviarCodigoAsync(string numeroDocumento)
    {
        numeroDocumento = NormalizeDigits(numeroDocumento, 12);
        var user = await userManager.Users.FirstOrDefaultAsync(x => x.NumeroDocumento == numeroDocumento);
        if (user is null)
        {
            return ErrorOperacion("", "No existe una cuenta asociada a la identificacion.");
        }

        if (user.IsAccountActivated)
        {
            return new AuthOperationResultDto { Exito = true, MensajeOk = "Tu cuenta ya esta activada. Puedes iniciar sesion." };
        }

        await GenerarYEnviarCodigoActivacionAsync(user);
        return new AuthOperationResultDto
        {
            Exito = true,
            MensajeOk = "Codigo de activacion reenviado.",
            MensajeAdvertencia = string.IsNullOrWhiteSpace(user.Email)
                ? "Canal celular sin SMS configurado. Codigo demo: " + (user.ActivationCode ?? string.Empty)
                : null,
            NumeroDocumento = user.NumeroDocumento
        };
    }

    public async Task<AuthOperationResultDto> RecuperarContrasenaAsync(AuthForgotPasswordRequestDto solicitud)
    {
        solicitud.NumeroDocumento = NormalizeDigits(solicitud.NumeroDocumento, 12);
        var recaptchaValido = await ValidarRecaptchaAsync(solicitud.RecaptchaToken);
        if (!recaptchaValido.Exito)
        {
            return recaptchaValido;
        }

        var user = await userManager.Users.FirstOrDefaultAsync(x => x.NumeroDocumento == solicitud.NumeroDocumento);
        if (user is not null && !string.IsNullOrWhiteSpace(user.Email) && !string.IsNullOrWhiteSpace(solicitud.CallbackUrl))
        {
            var token = await userManager.GeneratePasswordResetTokenAsync(user);
            var tokenEncoded = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(token));
            var callbackUrl = $"{solicitud.CallbackUrl}{(solicitud.CallbackUrl.Contains('?') ? "&" : "?")}userId={Uri.EscapeDataString(user.Id)}&token={Uri.EscapeDataString(tokenEncoded)}";

            await emailSender.SendEmailAsync(
                user.Email,
                "Recuperacion de contrasena - Sistema de Reservas",
                $"Para restablecer tu contrasena haz clic aqui: <a href='{callbackUrl}'>Restablecer contrasena</a>");
        }

        return new AuthOperationResultDto
        {
            Exito = true,
            MensajeOk = "Si la identificacion existe y tiene correo registrado, se enviara un enlace de recuperacion."
        };
    }

    public async Task<AuthOperationResultDto> RestablecerContrasenaAsync(AuthResetPasswordRequestDto solicitud)
    {
        solicitud.NumeroDocumento = NormalizeDigits(solicitud.NumeroDocumento, 12);
        var user = await userManager.FindByIdAsync(solicitud.UserId);
        if (user is null || user.NumeroDocumento != solicitud.NumeroDocumento)
        {
            return ErrorOperacion("", "Datos de recuperacion invalidos.");
        }

        var token = Encoding.UTF8.GetString(WebEncoders.Base64UrlDecode(solicitud.Token));
        var result = await userManager.ResetPasswordAsync(user, token, solicitud.NewPassword);
        if (!result.Succeeded)
        {
            return new AuthOperationResultDto
            {
                Errores = result.Errors.Select(x => new ValidationIssueDto { Campo = string.Empty, Mensaje = x.Description }).ToList()
            };
        }

        return new AuthOperationResultDto { Exito = true, MensajeOk = "Contrasena restablecida correctamente." };
    }

    public Task<AuthOperationResultDto> RegistrarCambioVisualAsync(AuthChangePasswordRequestDto solicitud)
    {
        solicitud.NumeroDocumento = NormalizeDigits(solicitud.NumeroDocumento, 12);
        return Task.FromResult(new AuthOperationResultDto
        {
            Exito = true,
            MensajeOk = "Cambio de contrasena registrado (demo visual)."
        });
    }

    private async Task<AuthOperationResultDto> ValidarRecaptchaAsync(string token)
    {
        var recaptchaEnabled = bool.TryParse(configuration["Recaptcha:Enabled"], out var enabled) && enabled;
        var siteKey = configuration["Recaptcha:SiteKey"];
        var secretKey = configuration["Recaptcha:SecretKey"];

        if (!recaptchaEnabled)
        {
            return new AuthOperationResultDto { Exito = true };
        }

        if (string.IsNullOrWhiteSpace(siteKey) || string.IsNullOrWhiteSpace(secretKey))
        {
            return ErrorOperacion("", "CAPTCHA no configurado correctamente en el servidor.");
        }

        if (!await VerifyRecaptchaAsync(token))
        {
            return ErrorOperacion("", "Valida el CAPTCHA antes de continuar.");
        }

        return new AuthOperationResultDto { Exito = true };
    }

    private async Task<bool> VerifyRecaptchaAsync(string token)
    {
        if (string.IsNullOrWhiteSpace(token)) return false;
        var secret = configuration["Recaptcha:SecretKey"];
        if (string.IsNullOrWhiteSpace(secret)) return false;

        var client = httpClientFactory.CreateClient();
        var form = new Dictionary<string, string>
        {
            ["secret"] = secret,
            ["response"] = token
        };

        using var response = await client.PostAsync("https://www.google.com/recaptcha/api/siteverify", new FormUrlEncodedContent(form));
        if (!response.IsSuccessStatusCode) return false;

        var content = await response.Content.ReadAsStringAsync();
        using var doc = JsonDocument.Parse(content);
        return doc.RootElement.TryGetProperty("success", out var success) && success.GetBoolean();
    }

    private async Task GenerarYEnviarCodigoActivacionAsync(ApplicationUser user)
    {
        user.ActivationCode = Random.Shared.Next(100000, 1000000).ToString();
        user.ActivationCodeExpiresAtUtc = DateTime.UtcNow.AddMinutes(30);

        var updateResult = await userManager.UpdateAsync(user);
        if (!updateResult.Succeeded)
        {
            throw new InvalidOperationException("No fue posible generar el codigo de activacion.");
        }

        if (!string.IsNullOrWhiteSpace(user.Email))
        {
            await emailSender.SendEmailAsync(
                user.Email,
                "Codigo de activacion - Sistema de Reservas",
                $"Tu codigo de activacion es: <strong>{user.ActivationCode}</strong>. Vigencia: 30 minutos.");
        }
    }

    private static string NormalizeDigits(string? value, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value)) return string.Empty;
        var digits = Regex.Replace(value, "\\D", string.Empty);
        return digits.Length > maxLength ? digits[..maxLength] : digits;
    }

    private static AuthLoginResultDto ErrorLogin(string campo, string mensaje)
    {
        return new AuthLoginResultDto
        {
            Errores = [new ValidationIssueDto { Campo = campo, Mensaje = mensaje }]
        };
    }

    private static AuthOperationResultDto ErrorOperacion(string campo, string mensaje)
    {
        return new AuthOperationResultDto
        {
            Errores = [new ValidationIssueDto { Campo = campo, Mensaje = mensaje }]
        };
    }
}
