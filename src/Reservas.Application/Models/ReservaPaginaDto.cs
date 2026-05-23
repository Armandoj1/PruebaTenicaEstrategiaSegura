namespace Reservas.Application.Models;

public class ReservaPaginaDto
{
    public IReadOnlyList<OpcionDto> Sitios { get; set; } = [];
    public IReadOnlyList<OpcionDto> Temporadas { get; set; } = [];
    public IReadOnlyList<OpcionDto> TiposAlojamiento { get; set; } = [];
    public Dictionary<string, string> SitiosTipo { get; set; } = [];
    public Dictionary<string, int> SitiosCapacidad { get; set; } = [];
}
