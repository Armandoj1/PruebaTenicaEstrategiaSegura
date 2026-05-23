namespace Reservas.Application.Models;

public class AuthForgotPasswordRequestDto
{
    public string NumeroDocumento { get; set; } = string.Empty;
    public string RecaptchaToken { get; set; } = string.Empty;
    public string CallbackUrl { get; set; } = string.Empty;
}
