namespace Reservas.Application.Models;

public class PerfilDto
{
    public string NumeroDocumento { get; set; } = string.Empty;
    public string NombreCompleto { get; set; } = string.Empty;
    public string? Email { get; set; }
    public string? Celular { get; set; }
    public int TotalReservas { get; set; }
    public DateTime? UltimaReserva { get; set; }
    public decimal TotalGastado { get; set; }
    public IReadOnlyList<MisReservaDto> Reservas { get; set; } = Array.Empty<MisReservaDto>();
}
