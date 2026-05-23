namespace Reservas.Application.Models;

public class AuthLoginRequestDto
{
    public string NumeroDocumento { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public bool RememberMe { get; set; }
    public string? ReturnUrl { get; set; }
}
