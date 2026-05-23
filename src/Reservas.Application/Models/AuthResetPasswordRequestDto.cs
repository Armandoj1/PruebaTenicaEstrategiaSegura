namespace Reservas.Application.Models;

public class AuthResetPasswordRequestDto
{
    public string UserId { get; set; } = string.Empty;
    public string NumeroDocumento { get; set; } = string.Empty;
    public string Token { get; set; } = string.Empty;
    public string NewPassword { get; set; } = string.Empty;
}
