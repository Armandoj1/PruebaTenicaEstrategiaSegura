using Microsoft.AspNetCore.Identity;

namespace Reservas.Domain.Auth;

public class ApplicationUser : IdentityUser
{
    public string NumeroDocumento { get; set; } = string.Empty;
    public string NombreCompleto { get; set; } = string.Empty;
    public bool IsAccountActivated { get; set; }
    public string? ActivationCode { get; set; }
    public DateTime? ActivationCodeExpiresAtUtc { get; set; }
}

