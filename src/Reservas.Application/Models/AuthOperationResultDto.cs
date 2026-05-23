namespace Reservas.Application.Models;

public class AuthOperationResultDto
{
    public bool Exito { get; set; }
    public string? MensajeOk { get; set; }
    public string? MensajeAdvertencia { get; set; }
    public string? NumeroDocumento { get; set; }
    public List<ValidationIssueDto> Errores { get; set; } = [];
}
