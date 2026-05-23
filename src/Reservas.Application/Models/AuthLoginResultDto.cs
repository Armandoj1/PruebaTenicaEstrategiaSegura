namespace Reservas.Application.Models;

public class AuthLoginResultDto
{
    public bool Exito { get; set; }
    public bool RequiereActivacion { get; set; }
    public string? NumeroDocumento { get; set; }
    public string? ReturnUrl { get; set; }
    public List<ValidationIssueDto> Errores { get; set; } = [];
}
