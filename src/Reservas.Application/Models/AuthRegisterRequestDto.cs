namespace Reservas.Application.Models;

public class AuthRegisterRequestDto
{
    public string NumeroDocumento { get; set; } = string.Empty;
    public string NombreCompleto { get; set; } = string.Empty;
    public string? Email { get; set; }
    public string? Celular { get; set; }
    public string Password { get; set; } = string.Empty;
    public string CanalRegistro { get; set; } = string.Empty;
    public string RecaptchaToken { get; set; } = string.Empty;
}
