namespace Reservas.Application.Models;

public class AuthActivationRequestDto
{
    public string NumeroDocumento { get; set; } = string.Empty;
    public string CodigoActivacion { get; set; } = string.Empty;
}
